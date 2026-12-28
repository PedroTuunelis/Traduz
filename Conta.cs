#if !FLUXO && !MOTOR_TEST
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Json = System.Collections.Generic.Dictionary<string,object>;
using Campos = System.Collections.Generic.Dictionary<string,string>;

namespace Traduz {
  // Cliente público local. https://developers.openai.com/siwc/token-sharing-open-source/sign-in
  internal static partial class Conta {
    const string Emissor = "https://auth.openai.com";
    const string Recurso = "https://api.openai.com/v1";
    const string Dinamico = "dynamic_agent_client";
    const string Escopos = "openid profile email offline_access resource.invoke chatgpt.tokens.use.direct";
    const string Retorno = "/auth/callback";
    const string Invalida = "Não foi possível confirmar a identidade da conta do ChatGPT. Entre novamente.";
    const string SemPlano = "A conta foi conectada sem permissão para usar o plano do ChatGPT. Selecione a conta e autorize o uso do plano.";
    const string Reconectar = "Entre novamente na conta do ChatGPT para traduzir.";
    const string FalhaRede = "Não foi possível acessar a OpenAI. Confira a conexão e tente novamente.";
    const string FalhaDados = "Não foi possível acessar as contas protegidas do Traduz neste usuário do Windows.";
    const int Limite = 2097152;
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false,true);

#if CONTA_TEST
    // O executável de testes não tem rota para o navegador, a rede ou os dados do aplicativo.
    internal static string Pasta;
    internal static Action<string> Abrir;
    internal static HttpClient Http;
    internal static Func<long> Agora;
    internal static int Prazo = 10000;
#else
    static readonly string Pasta = Path.Combine(Environment.GetFolderPath(
      Environment.SpecialFolder.LocalApplicationData),"Tuunelis","Traduz","ChatGPT");
    static readonly HttpClient Http = new HttpClient(new HttpClientHandler {
      AllowAutoRedirect=false, UseCookies=false, UseDefaultCredentials=false
    }) { Timeout=TimeSpan.FromSeconds(15), MaxResponseContentBufferSize=Limite };
    const int Prazo = 600000;
    static long Agora() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }
    static void Abrir(string endereco) {
      try {
        using (Process.Start(new ProcessStartInfo(endereco) { UseShellExecute=true })) {}
      } catch (Exception) {
        throw new TraduzError("Não foi possível abrir o navegador padrão do Windows.");
      }
    }
#endif

    sealed class Registro {
      public string Id, Cliente, Iss, Sub, Nome;
      public string Acesso, Renovacao, Identidade, Nonce, Permissoes;
      public long Emissao, Validade, RenovarApos;
      internal bool Autorizada {
        get {
          var escopos = (Permissoes ?? "").Split(' ');
          return escopos.Contains("chatgpt.tokens.use.direct") && escopos.Contains("resource.invoke");
        }
      }
      internal void Limpar() {
        Acesso=Renovacao=Identidade=Nonce=Permissoes=null;
        Emissao=Validade=RenovarApos=0;
      }
    }

    sealed class Cofre {
      public string Host, Atual;
      public List<Registro> Contas = new List<Registro>();
      internal Registro Buscar(string id) { return id==null ? null : Contas.Find(c=>c.Id==id); }
      internal Registro Selecionada { get { return Buscar(Atual); } }
    }

    static string Arquivo { get { return Path.Combine(Pasta,"contas.dat"); } }
    static JavaScriptSerializer JsonCodec() {
      return new JavaScriptSerializer { MaxJsonLength=Limite, RecursionLimit=20 };
    }

    static Cofre Ler() {
      try {
        using (var f = new FileStream(Arquivo,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
        using (var r = new BinaryReader(f)) {
          if (f.Length<1 || f.Length>Limite) throw new InvalidDataException();
          var dados=ProtectedData.Unprotect(r.ReadBytes((int)f.Length),null,DataProtectionScope.CurrentUser);
          try {
            var cofre=JsonCodec().Deserialize<Cofre>(Utf8.GetString(dados));
            if (cofre==null || cofre.Contas==null || String.IsNullOrEmpty(cofre.Host) ||
                (cofre.Atual!=null && cofre.Selecionada==null)) throw new InvalidDataException();
            return cofre;
          } finally { Array.Clear(dados,0,dados.Length); }
        }
      } catch (FileNotFoundException) { return new Cofre(); }
        catch (DirectoryNotFoundException) { return new Cofre(); }
        catch (Exception) { throw new TraduzError(FalhaDados); }
    }

    // O arquivo inteiro é protegido por DPAPI antes de gravar. Cada registro tem seu próprio
    // cliente e identidade. A troca atômica publica os novos tokens e a validade de uma só vez.
    static void Salvar(Cofre cofre) {
      string temporario=Path.Combine(Pasta,Path.GetRandomFileName());
      try {
        var dados=Utf8.GetBytes(JsonCodec().Serialize(cofre));
        byte[] protegido;
        try { protegido=ProtectedData.Protect(dados,null,DataProtectionScope.CurrentUser); }
        finally { Array.Clear(dados,0,dados.Length); }
        if (protegido.Length>Limite) throw new InvalidDataException();
        using (var f=new FileStream(temporario,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
          f.Write(protegido,0,protegido.Length);
          f.Flush(true);
        }
        if (File.Exists(Arquivo)) File.Replace(temporario,Arquivo,null);
        else File.Move(temporario,Arquivo);
      } catch (Exception) { throw new TraduzError("O Windows não conseguiu salvar as contas protegidas do Traduz."); }
      finally { try { File.Delete(temporario); } catch (IOException) {} catch (UnauthorizedAccessException) {} }
    }

    // O bloqueio de arquivo funciona entre processos e sessões deste usuário do Windows.
    // Os getters da interface só consultam a última versão publicada e nunca fazem HTTP.
    static FileStream Bloquear(CancellationToken token,bool aguardar=true) {
      var acesso=new DirectorySecurity();
      acesso.SetAccessRuleProtection(true,false);
      using (var usuario=WindowsIdentity.GetCurrent()) {
        acesso.AddAccessRule(new FileSystemAccessRule(usuario.User,FileSystemRights.FullControl,
          InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));
      }
      var dir=Directory.CreateDirectory(Pasta,acesso);
      if ((dir.Attributes & FileAttributes.ReparsePoint)!=0) throw new TraduzError(FalhaDados);
      if (!dir.GetAccessControl().AreAccessRulesProtected) dir.SetAccessControl(acesso);
      var tempo=Stopwatch.StartNew();
      while (true) {
        token.ThrowIfCancellationRequested();
        try { return new FileStream(Path.Combine(Pasta,"sessao.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None); }
        catch (IOException ex) {
          if ((ex.HResult & 65535)!=32) throw;
          if (!aguardar || tempo.ElapsedMilliseconds>=30000) throw new TraduzError("Outra operação de conta está em andamento. Aguarde e tente novamente.");
          token.WaitHandle.WaitOne(60);
        }
      }
    }

    // A guarda cobre apenas a última validação e o envio da entrada Unicode.
    // Se outra operação estiver salvando a conta, preserve a seleção sem esperar.
    internal static IDisposable ProtegerInsercao() {
      try { return Bloquear(CancellationToken.None,false); }
      catch (TraduzError) { throw; }
      catch (Exception) { throw new TraduzError(FalhaDados); }
    }

    static string Executar(CancellationToken token, Func<Cofre,string> acao) {
      token.ThrowIfCancellationRequested();
      try {
        using (Bloquear(token)) return acao(Ler());
      } catch (TraduzError) { throw; }
        catch (OperationCanceledException) { token.ThrowIfCancellationRequested(); throw new TraduzError(FalhaRede); }
        catch (HttpRequestException) { throw new TraduzError(FalhaRede); }
        catch (IOException) { throw new TraduzError(FalhaDados); }
        catch (UnauthorizedAccessException) { throw new TraduzError(FalhaDados); }
        catch (Exception) { throw new TraduzError(Invalida); }
    }

    static Cofre Resumo() {
      try { return Ler(); }
      catch (TraduzError) { return new Cofre(); } // A ação explícita informa o erro sem substituir o arquivo.
    }
    internal static string Ativa { get { return Resumo().Atual; } }
    internal static string Rotulo {
      get { var conta=Resumo().Selecionada; return conta==null ? "Desconectado" : conta.Nome; }
    }
    // Cada consulta usa uma única versão do cofre, sem reter as credenciais em memória.
    internal static bool Consultar(out string ativa) {
      var cofre=Resumo();
      ativa=cofre.Atual;
      var conta=cofre.Selecionada;
      return conta!=null && conta.Autorizada && conta.Acesso!=null && (conta.Validade>Agora() || !String.IsNullOrEmpty(conta.Renovacao));
    }
    internal static bool Conectada { get { string ativa; return Consultar(out ativa); } }
    internal static Campos Listar() { return Resumo().Contas.ToDictionary(c=>c.Id,c=>c.Nome); }

    internal static string Token(CancellationToken token,string esperada) {
      return Executar(token,cofre=>{
        var conta=cofre.Selecionada;
        if (conta==null) throw new TraduzError("Abra Conta ChatGPT no menu do Traduz para entrar e traduzir.");
        // Outra instância pode ter trocado de conta enquanto o motor aguardava o bloqueio.
        if (conta.Id!=esperada) throw new TraduzError("A conta mudou. Confira a conexão com o ChatGPT.");
        if (!conta.Autorizada) throw new TraduzError(SemPlano);
        if (conta.Acesso==null || !Renovar(cofre,conta,token)) throw new TraduzError(Reconectar);
        if (!conta.Autorizada) throw new TraduzError(SemPlano);
        token.ThrowIfCancellationRequested();
        return conta.Acesso;
      });
    }

    internal static void Entrar(string id,CancellationToken token) {
      Executar(token,cofre=>{
        var conta=cofre.Buscar(id);
        if (id!=null && conta==null) throw new TraduzError("Escolha uma conta salva ou adicione outra conta.");
        if (cofre.Host==null) {
          cofre.Host="urn:uuid:"+Guid.NewGuid().ToString("D");
          Salvar(cofre);
        }
        if (conta!=null && conta.Acesso!=null && conta.Autorizada && Renovar(cofre,conta,token) && conta.Autorizada) {
          token.ThrowIfCancellationRequested();
          if (cofre.Atual!=id) { cofre.Atual=id; Salvar(cofre); }
          return null;
        }
        Autorizar(cofre,conta,token);
        if (!cofre.Selecionada.Autorizada) throw new TraduzError(SemPlano);
        return null;
      });
    }

    // Um 401 tardio não pode invalidar outra conta ou uma sessão já renovada.
    // Conserve o registro para reconectar pelo navegador ou revogar ao sair.
    internal static void RecusarAcesso(string esperada,string acesso,CancellationToken token) {
      Executar(token,cofre=>{
        var conta=cofre.Selecionada;
        if (conta!=null && conta.Id==esperada && conta.Acesso==acesso) {
          conta.Acesso=null;
          conta.Validade=0;
          Salvar(cofre);
        }
        return null;
      });
    }

    internal static void Sair(string esperada,CancellationToken token) {
      Executar(token,cofre=>{
        var conta=cofre.Selecionada;
        if (conta==null) return null;
        if (conta.Id!=esperada) throw new TraduzError("A conta mudou. Confira a conta selecionada antes de sair.");
        bool confirmado=String.IsNullOrEmpty(conta.Renovacao);
        if (!confirmado) {
          var dados=new Campos {{"token",conta.Renovacao},{"token_type_hint","refresh_token"},{"client_id",conta.Cliente}};
          for (int i=0;i<3 && !token.IsCancellationRequested;i++) {
            if (i>0 && token.WaitHandle.WaitOne(250*i*i)) break;
            try {
              var servidor=Descobrir(token);
              int status;
              Requisitar(Obrigatorio(servidor,"revocation_endpoint"),dados,token,out status);
              confirmado=status==200;
              if (status<500) break;
            } catch (HttpRequestException) {}
              catch (OperationCanceledException) {}
              catch (Exception) { break; }
          }
        }
        Desconectar(cofre,conta);
        if (!confirmado) throw new TraduzError("Você saiu do Traduz neste computador. Não foi possível confirmar a revogação na OpenAI. Desconecte o app nas configurações do ChatGPT.");
        return null;
      });
    }
    static void Desconectar(Cofre cofre,Registro conta) {
      conta.Limpar();
      if (cofre.Atual==conta.Id) cofre.Atual=null;
      Salvar(cofre);
    }

    static string Requisitar(string destino,Campos dados,CancellationToken token,out int status) {
      using (var pedido=new HttpRequestMessage(dados==null ? HttpMethod.Get : HttpMethod.Post,destino)) {
        if (dados!=null) pedido.Content=new FormUrlEncodedContent(dados);
        using (var resposta=Http.SendAsync(pedido,token).GetAwaiter().GetResult()) {
          status=(int)resposta.StatusCode;
          return resposta.Content==null ? "" : resposta.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        }
      }
    }
    static Json Obter(string destino,CancellationToken token) {
      int status;
      var texto=Requisitar(destino,null,token,out status);
      if (status!=200) throw new HttpRequestException();
      return JsonCodec().DeserializeObject(texto) as Json;
    }
    // Sonda explícita sem autorização, identificadores, arquivos ou envio de texto.
    internal static void VerificarServico(){
      using(var prazo=new CancellationTokenSource(15000)){
        var cfg=Descobrir(prazo.Token);
        var chaves=Obter(Obrigatorio(cfg,"jwks_uri"),prazo.Token);
        if(chaves==null||!chaves.ContainsKey("keys"))throw new TraduzError(Invalida);
      }
    }
    static Json Descobrir(CancellationToken token) {
      var cfg=Obter(Emissor+"/.well-known/openid-configuration",token);
      // Nunca encaminhar credenciais a URLs fornecidas por um token ou por redirecionamento.
      if (Texto(cfg,"issuer")!=Emissor || Texto(cfg,"authorization_endpoint")!=Emissor+"/api/accounts/authorize" ||
          Texto(cfg,"token_endpoint")!=Emissor+"/api/accounts/oauth/token" ||
          Texto(cfg,"revocation_endpoint")!=Emissor+"/api/accounts/oauth/revoke" ||
          Texto(cfg,"jwks_uri")!=Emissor+"/.well-known/jwks.json") throw new TraduzError(Invalida);
      return cfg;
    }
    static string Texto(Json dados,string chave) {
      object valor;
      return dados!=null && dados.TryGetValue(chave,out valor) ? valor as string : null;
    }
    static string Obrigatorio(Json dados,string chave) {
      var valor=Texto(dados,chave);
      if (String.IsNullOrWhiteSpace(valor)) throw new TraduzError(Invalida);
      return valor;
    }
    static long Numero(Json dados,string chave) {
      object valor;
      if (dados==null || !dados.TryGetValue(chave,out valor) || !(valor is int || valor is long))
        throw new TraduzError(Invalida);
      return Convert.ToInt64(valor);
    }
    static Json Trocar(Json servidor,Campos dados,CancellationToken token,out string erro) {
      int status;
      var texto=Requisitar(Obrigatorio(servidor,"token_endpoint"),dados,token,out status);
      if (status>=500 || status==429) throw new TraduzError(FalhaRede);
      var resultado=JsonCodec().DeserializeObject(texto) as Json;
      erro=Texto(resultado,"error");
      if (resultado!=null && resultado.ContainsKey("error") && erro==null) erro=Texto(resultado["error"] as Json,"code");
      if (status==200 && resultado!=null && !resultado.ContainsKey("error")) return resultado;
      if (erro=="invalid_client") throw new TraduzError("O registro do Traduz foi recusado pelo ChatGPT. Confira a conta selecionada.");
      if (status!=400 && status!=401 || erro==null) throw new TraduzError("O ChatGPT não autorizou a conexão. Tente novamente.");
      return null;
    }

    static bool Renovar(Cofre cofre,Registro conta,CancellationToken token) {
      long agora=Agora();
      if (conta.Validade>agora && (conta.Validade>agora+90 || conta.RenovarApos>agora || conta.Renovacao==null))
        return true;
      if (conta.Renovacao==null) { Desconectar(cofre,conta); return false; }
      var servidor=Descobrir(token);
      // Consulte as chaves antes de consumir um refresh token rotativo.
      var chaves=Obter(Obrigatorio(servidor,"jwks_uri"),token);
      var pedido=new Campos {{"grant_type","refresh_token"},{"client_id",conta.Cliente},
                             {"refresh_token",conta.Renovacao},{"resource",Recurso}};
      string erro;
      // Após o envio a OpenAI pode ter consumido o refresh token. Concluir essa única troca
      // dentro do timeout HTTP e persistir a rotação mesmo se a tradução tiver sido cancelada.
      token.ThrowIfCancellationRequested();
      var dados=Trocar(servidor,pedido,CancellationToken.None,out erro);
      if (dados==null) {
        switch (erro) {
          case "invalid_grant": case "invalid_refresh_token": case "token_expired":
          case "refresh_token_expired": case "refresh_token_invalidated": case "refresh_token_reused":
            Desconectar(cofre,conta);
            return false;
          default: throw new TraduzError("O ChatGPT não conseguiu renovar a sessão. Tente novamente.");
        }
      }
      if (dados.ContainsKey("id_token")) {
        var identidade=Verificar(Obrigatorio(dados,"id_token"),chaves,conta.Cliente,conta.Nonce,true);
        if (Texto(identidade,"sub")!=conta.Sub) throw new TraduzError(Invalida);
      }
      Atualizar(conta,dados,true);
      Salvar(cofre);
      return true;
    }
    static void Atualizar(Registro conta,Json dados,bool renovacao) {
      if (!String.Equals(Texto(dados,"token_type"),"Bearer",StringComparison.OrdinalIgnoreCase))
        throw new TraduzError(Invalida);
      long duracao=Numero(dados,"expires_in");
      if (duracao<=0 || duracao>86400) throw new TraduzError(Invalida);
      var acesso=Obrigatorio(dados,"access_token");
      if (!Regex.IsMatch(acesso,@"\A[A-Za-z0-9._~+/-]+=*\z")) throw new TraduzError(Invalida);
      var permissoes=renovacao && !dados.ContainsKey("scope") ? conta.Permissoes : Texto(dados,"scope") ?? "";
      var refresh=Texto(dados,"refresh_token");
      if (renovacao || permissoes.Split(' ').Contains("offline_access")) refresh=Obrigatorio(dados,"refresh_token");
      conta.Acesso=acesso;
      conta.Renovacao=String.IsNullOrWhiteSpace(refresh) ? null : refresh;
      conta.Identidade=Texto(dados,"id_token") ?? conta.Identidade;
      conta.Permissoes=permissoes;
      conta.Emissao=Agora();
      conta.Validade=conta.Emissao+duracao;
      conta.RenovarApos=dados.ContainsKey("earliest_refresh_at") && dados["earliest_refresh_at"]!=null
        ? Numero(dados,"earliest_refresh_at") : 0;
    }

    static string Base64Url(byte[] dados) {
      return Convert.ToBase64String(dados).TrimEnd('=').Replace('+','-').Replace('/','_');
    }
    static byte[] Decodificar(string texto) {
      if (texto.Length>65536 || !Regex.IsMatch(texto,@"\A[A-Za-z0-9_-]+\z")) throw new TraduzError(Invalida);
      var dados=Convert.FromBase64String(texto.Replace('-','+').Replace('_','/')+new string('=',(4-texto.Length%4)%4));
      if (Base64Url(dados)!=texto) throw new TraduzError(Invalida);
      return dados;
    }
    static string Aleatorio() {
      var dados=new byte[32];
      using (var rng=RandomNumberGenerator.Create()) rng.GetBytes(dados);
      return Base64Url(dados);
    }

    // OIDC Core 3.1.3.7 / 12.2. Apenas RS256 das chaves de assinatura publicadas pelo emissor.
    // O provedor CNG do Windows verifica a assinatura sobre os segmentos originais do JWS.
    static Json Verificar(string jwt,Json jwks,string cliente,string nonce,bool renovacao) {
      var partes=jwt.Split('.');
      if (partes.Length!=3) throw new TraduzError(Invalida);
      var cab=JsonCodec().DeserializeObject(Utf8.GetString(Decodificar(partes[0]))) as Json;
      string kid=Obrigatorio(cab,"kid");
      if (Texto(cab,"alg")!="RS256" || cab.ContainsKey("crit") || cab.ContainsKey("b64") ||
          cab.ContainsKey("jku") || cab.ContainsKey("jwk") || cab.ContainsKey("x5u")) throw new TraduzError(Invalida);
      var chave=((object[])jwks["keys"]).OfType<Json>().SingleOrDefault(k=>Texto(k,"kid")==kid);
      if (Texto(chave,"kty")!="RSA" || (chave.ContainsKey("use") && Texto(chave,"use")!="sig") ||
          (chave.ContainsKey("alg") && Texto(chave,"alg")!="RS256")) throw new TraduzError(Invalida);
      var assinatura=Decodificar(partes[2]);
      var conteudo=Encoding.ASCII.GetBytes(partes[0]+"."+partes[1]);
      using (var rsa=new RSACng()) {
        rsa.ImportParameters(new RSAParameters { Modulus=Decodificar(Obrigatorio(chave,"n")),
                                                  Exponent=Decodificar(Obrigatorio(chave,"e")) });
        if (rsa.KeySize<2048 || !rsa.VerifyData(conteudo,assinatura,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))
          throw new TraduzError(Invalida);
      }
      var claims=JsonCodec().DeserializeObject(Utf8.GetString(Decodificar(partes[1]))) as Json;
      if (Texto(claims,"iss")!=Emissor || Obrigatorio(claims,"sub").Length>255 ||
          ((!renovacao || claims.ContainsKey("nonce")) && Texto(claims,"nonce")!=nonce) ||
          (claims.ContainsKey("azp") && Texto(claims,"azp")!=cliente)) throw new TraduzError(Invalida);
      // A única audiência confiável é o cliente emitido para este registro.
      var aud=claims["aud"] as object[];
      if (Texto(claims,"aud")!=cliente && (aud==null || aud.Length!=1 || aud[0] as string!=cliente))
        throw new TraduzError(Invalida);
      long agora=Agora(), exp=Numero(claims,"exp"), iat=Numero(claims,"iat");
      if (exp<=agora || iat>agora+60 || iat>=exp || (claims.ContainsKey("nbf") && Numero(claims,"nbf")>agora+60))
        throw new TraduzError(Invalida);
      return claims;
    }

    static void Autorizar(Cofre cofre,Registro conta,CancellationToken token) {
      var servidor=Descobrir(token);
      string cliente=conta==null ? Dinamico : conta.Cliente;
      for (int tentativa=0;tentativa<2;tentativa++) {
        string estado=Aleatorio(), nonce=Aleatorio(), verificador=Aleatorio(), desafio;
        using (var sha=SHA256.Create()) desafio=Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verificador)));
        var pedido=new Campos {{"client_id",cliente},{"ext_agent_host_id",cofre.Host},{"response_type","code"},
          {"scope",Escopos},{"resource",Recurso},{"state",estado},{"nonce",nonce},
          {"code_challenge_method","S256"},{"code_challenge",desafio}};
        if (cliente==Dinamico) pedido.Add("agent_name_hint","Traduz");
        if (conta!=null && conta.Identidade!=null) {
          pedido.Add("id_token_hint",conta.Identidade);
          if (!conta.Autorizada) pedido.Add("prompt","consent");
        }
        var resposta=Navegar(Obrigatorio(servidor,"authorization_endpoint"),pedido,token);
        if (resposta.ContainsKey("error")) throw new TraduzError(resposta["error"]=="access_denied"
          ? "A autorização foi recusada. Você pode tentar novamente em Conta ChatGPT."
          : "O ChatGPT não concluiu a autorização. Tente novamente.");
        string emitido,codigo;
        if (!resposta.TryGetValue("client_id",out emitido)) emitido=cliente;
        if (emitido==Dinamico || !Regex.IsMatch(emitido,@"\A[A-Za-z0-9._~-]{1,256}\z") ||
            (cliente!=Dinamico && cliente!=emitido) || !resposta.TryGetValue("code",out codigo) ||
            String.IsNullOrWhiteSpace(codigo)) throw new TraduzError(Invalida);
        cliente=emitido;
        var anterior=cofre.Contas.Find(c=>c.Cliente==cliente);
        if (anterior!=conta) throw new TraduzError("Esse registro já existe. Selecione a conta correspondente no Traduz.");
        var troca=new Campos {{"client_id",cliente},{"grant_type","authorization_code"},{"code",codigo},
          {"code_verifier",verificador},{"redirect_uri",pedido["redirect_uri"]},{"resource",Recurso}};
        string erro;
        var dados=Trocar(servidor,troca,token,out erro);
        if (dados==null && erro=="invalid_grant" && tentativa==0) continue;
        if (dados==null) throw new TraduzError("O código de autorização foi recusado. Entre novamente.");
        var chaves=Obter(Obrigatorio(servidor,"jwks_uri"),token);
        var identidade=Verificar(Obrigatorio(dados,"id_token"),chaves,cliente,nonce,false);
        string sub=Obrigatorio(identidade,"sub");
        if (conta!=null && (conta.Iss!=Emissor || conta.Sub!=sub)) throw new TraduzError(Invalida);
        if (conta==null) {
          string nome=Regex.Replace(Texto(identidade,"email") ?? "",@"[\p{Cc}\p{Cf}\p{Zl}\p{Zp}]","").Trim();
          if (nome.Length==0 || nome.Length>254) nome="ChatGPT";
          conta=new Registro { Id=Guid.NewGuid().ToString("N"), Cliente=cliente, Iss=Emissor, Sub=sub,
                               Nome=nome+" · "+(cofre.Contas.Count+1) };
          cofre.Contas.Add(conta);
        }
        conta.Nonce=nonce;
        Atualizar(conta,dados,false);
        token.ThrowIfCancellationRequested();
        cofre.Atual=conta.Id;
        Salvar(cofre);
        return;
      }
    }

    // A linha de comando do navegador recebe apenas um endereço efêmero de loopback.
    // O redirecionamento único envia os parâmetros OAuth ao endpoint de autorização.
    static Campos Navegar(string destino,Campos pedido,CancellationToken token) {
      var servidor=new TcpListener(IPAddress.Loopback,0) { ExclusiveAddressUse=true };
      using (var prazo=CancellationTokenSource.CreateLinkedTokenSource(token)) {
        prazo.CancelAfter(Prazo);
        try {
          servidor.Start(8);
          string host="127.0.0.1:"+((IPEndPoint)servidor.LocalEndpoint).Port;
          string inicio="/iniciar/"+Aleatorio();
          pedido.Add("redirect_uri","http://"+host+Retorno);
          string link;
          using (var valores=new FormUrlEncodedContent(pedido))
            link=destino+"?"+valores.ReadAsStringAsync().GetAwaiter().GetResult();
          prazo.Token.ThrowIfCancellationRequested();
          using (prazo.Token.Register(servidor.Stop)) {
            Abrir("http://"+host+inicio);
            while (true) {
              prazo.Token.ThrowIfCancellationRequested();
              using (var cliente=servidor.AcceptTcpClient())
              using (prazo.Token.Register(cliente.Close)) {
                cliente.ReceiveTimeout=cliente.SendTimeout=2000;
                try {
                  var fluxo=cliente.GetStream();
                  string caminho=LerCaminho(fluxo,host);
                  if (inicio!=null && caminho==inicio) {
                    Responder(fluxo,"302 Found","",link);
                    inicio=null;
                    continue;
                  }
                  var args=inicio==null ? Parametros(caminho) : null;
                  if (args==null || !args.ContainsKey("state") || args["state"]!=pedido["state"] ||
                      (args.ContainsKey("iss") && args["iss"]!=Emissor)) {
                    Responder(fluxo,"400 Bad Request","Retorno inválido.",null);
                    continue;
                  }
                  try { Responder(fluxo,"200 OK","Volte ao Traduz para conferir o resultado. Pode fechar esta aba.",null); }
                  catch (IOException) {} // O código já foi recebido, mesmo se a aba tiver sido fechada.
                  return args;
                } catch (IOException) {} catch (SocketException) {}
              }
            }
          }
        } catch (TraduzError) { throw; }
          catch (Exception) {
            token.ThrowIfCancellationRequested();
            if (prazo.IsCancellationRequested) throw new TraduzError("O tempo para entrar no ChatGPT acabou. Tente novamente.");
            throw new TraduzError("Não foi possível receber o retorno do navegador neste computador.");
          }
          finally { servidor.Stop(); }
      }
    }

    static string LerCaminho(NetworkStream fluxo,string host) {
      var buffer=new byte[32768];
      int total=0;
      var tempo=Stopwatch.StartNew();
      while (total<buffer.Length && tempo.ElapsedMilliseconds<4000) {
        int n=fluxo.Read(buffer,total,buffer.Length-total);
        if (n==0) return null;
        total+=n;
        var texto=Encoding.ASCII.GetString(buffer,0,total);
        int fim=texto.IndexOf("\r\n\r\n",StringComparison.Ordinal);
        if (fim<0) continue;
        var linhas=texto.Substring(0,fim).Split(new[]{"\r\n"},StringSplitOptions.None);
        var linha=linhas[0].Split(' ');
        if (linha.Length!=3 || linha[0]!="GET" || linha[2]!="HTTP/1.1") return null;
        var hosts=linhas.Skip(1).Where(l=>l.StartsWith("Host:",StringComparison.OrdinalIgnoreCase)).ToArray();
        return hosts.Length==1 && hosts[0].Substring(5).Trim()==host ? linha[1] : null;
      }
      return null;
    }
    static Campos Parametros(string caminho) {
      if (caminho==null || !caminho.StartsWith(Retorno+"?",StringComparison.Ordinal)) return null;
      var args=new Campos();
      foreach (string par in caminho.Substring(Retorno.Length+1).Split('&')) {
        int i=par.IndexOf('=');
        if (i<1) return null;
        string chave=WebUtility.UrlDecode(par.Substring(0,i));
        if (args.ContainsKey(chave)) return null;
        args.Add(chave,WebUtility.UrlDecode(par.Substring(i+1)));
      }
      return args;
    }
    static partial void LocalizarRetorno(ref string mensagem);
    static void Responder(NetworkStream fluxo,string status,string mensagem,string local) {
      LocalizarRetorno(ref mensagem);
      byte[] texto=Utf8.GetBytes(mensagem);
      string cab="HTTP/1.1 "+status+"\r\nConnection: close\r\nContent-Type: text/plain; charset=utf-8\r\n"+
        "Content-Length: "+texto.Length+"\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\n"+
        "Content-Security-Policy: default-src 'none'; frame-ancestors 'none'\r\nX-Content-Type-Options: nosniff\r\n"+
        (local==null ? "" : "Location: "+local+"\r\n")+"\r\n";
      var bytes=Encoding.ASCII.GetBytes(cab);
      fluxo.Write(bytes,0,bytes.Length);
      if (texto.Length>0) fluxo.Write(texto,0,texto.Length);
    }
  }
}
#endif
