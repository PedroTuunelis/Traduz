#if CONTA_TEST
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Json = System.Collections.Generic.Dictionary<string,object>;
using Campos = System.Collections.Generic.Dictionary<string,string>;

namespace Traduz {
  // Sem navegador, certificados ou serviço remoto. Só o retorno usa TCP, em 127.0.0.1.
  internal sealed class ContaTest : HttpMessageHandler {
    const string Origem="https://auth.openai.com";
    const string Completo="openid profile email offline_access resource.invoke chatgpt.tokens.use.direct";
    static readonly CancellationToken SemCancelamento=CancellationToken.None;
    static readonly JavaScriptSerializer Codec=new JavaScriptSerializer();
    static readonly HashSet<string> Unicos=new HashSet<string>();
    static RSACng chave;
    static long agora=1800000000;
    static string perfil="A", modo="", host, erroSimulacao;
    static int navegador, trocas, renovacoes, revogacoes, chamadas, verificacoes;
    static string renovado;
    static CancellationTokenSource cancelarDuranteTroca;
    static Campos consulta;
    static Task simulacao;

    static void Exigir(bool ok,string teste) {
      Interlocked.Increment(ref verificacoes);
      if (!ok) { erroSimulacao=teste; throw new Exception(teste); }
    }
    static void Erro(Action acao,string parte) {
      try { acao(); }
      catch (TraduzError ex) {
        Exigir(ex.Message.IndexOf(parte,StringComparison.OrdinalIgnoreCase)>=0,"aviso esperado para "+modo);
        Exigir(!ex.Message.Contains("sigilo") && !ex.Message.Contains("teste@example.invalid"),"erro sem dados");
        return;
      }
      throw new Exception("falha esperada para "+modo);
    }
    static string B64(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_'); }
    static string Json64(object obj) { return B64(Encoding.UTF8.GetBytes(Codec.Serialize(obj))); }
    static Campos Formulario(string texto) {
      var dados=new Campos();
      foreach (string par in texto.TrimStart('?').Split('&')) {
        var item=par.Split(new[]{'='},2);
        dados.Add(WebUtility.UrlDecode(item[0]),WebUtility.UrlDecode(item[1]));
      }
      return dados;
    }

    static string Jwt(string cliente,bool refresh) {
      string cab=Json64(new { kid=modo=="kid" ? "outra" : "local",alg=modo=="alg" ? "none" : "RS256" });
      var claims=new Json {{"iss",modo=="iss" ? "https://invalid.example" : Origem},
        {"sub",modo=="sub" ? "outro" : "mesma-pessoa"},{"email","teste@example.invalid"},
        {"iat",agora-100},{"exp",modo=="exp" ? agora-1 : agora+3600},
        {"aud",modo=="aud" ? "outra" : cliente}};
      if (!refresh) claims.Add("nonce",modo=="nonce" ? "errado" : consulta["nonce"]);
      if (modo=="azp") claims.Add("azp","outro");
      if (modo=="sem-sub") claims.Remove("sub");
      if (modo=="nbf") claims.Add("nbf",agora+500);
      if (modo=="aud-array") claims["aud"]=new[]{cliente};
      if (modo=="aud-extra") claims["aud"]=new[]{cliente,"estranho"};
      string dados=cab+"."+Json64(claims);
      var assinatura=chave.SignData(Encoding.ASCII.GetBytes(dados),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
      if (modo=="assinatura") assinatura[0]^=1;
      return dados+"."+B64(assinatura);
    }
    static Task<HttpResponseMessage> Resposta(object dados,int codigo=200) {
      string s=dados==null ? "" : Codec.Serialize(dados);
      return Task.FromResult(new HttpResponseMessage((HttpStatusCode)codigo) { Content=new StringContent(s,Encoding.UTF8,"application/json") });
    }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido,CancellationToken token) {
      Interlocked.Increment(ref chamadas);
      Exigir(pedido.RequestUri.GetLeftPart(UriPartial.Authority)==Origem,"origem OAuth fixa");
      if (pedido.Method==HttpMethod.Get) {
        if (pedido.RequestUri.AbsolutePath=="/.well-known/openid-configuration")
          return Resposta(new { issuer=Origem, authorization_endpoint=Origem+"/api/accounts/authorize",
            token_endpoint=modo=="destino" ? "https://invalid.example" : Origem+"/api/accounts/oauth/token",
            revocation_endpoint=Origem+"/api/accounts/oauth/revoke", jwks_uri=Origem+"/.well-known/jwks.json" });
        Exigir(pedido.RequestUri.AbsolutePath=="/.well-known/jwks.json","chaves do emissor");
        var p=chave.ExportParameters(false);
        return Resposta(new { keys=new[]{ new { kty="RSA",use="sig",alg="RS256",kid="local",n=B64(p.Modulus),e=B64(p.Exponent) }} });
      }
      Exigir(pedido.Method==HttpMethod.Post && pedido.Content.Headers.ContentType.MediaType=="application/x-www-form-urlencoded","formulário POST");
      var dados=Formulario(pedido.Content.ReadAsStringAsync().GetAwaiter().GetResult());
      string cliente=dados["client_id"];
      Exigir(cliente=="oaiapp_"+perfil && !dados.ContainsKey("client_secret"),"cliente emitido sem segredo");
      if (pedido.RequestUri.AbsolutePath=="/api/accounts/oauth/revoke") {
        revogacoes++;
        Exigir(dados.Count==3 && dados["token_type_hint"]=="refresh_token" && dados["token"].StartsWith("sigilo-renovar-"+perfil),"revogação da conta correta");
        return Resposta(null,modo=="revogacao" ? 503 : 200);
      }
      Exigir(pedido.RequestUri.AbsolutePath=="/api/accounts/oauth/token" && dados["resource"]=="https://api.openai.com/v1","endpoint e recurso");
      bool refresh=dados["grant_type"]=="refresh_token";
      if (refresh) {
        renovacoes++;
        Exigir(!dados.ContainsKey("scope") && dados["refresh_token"].StartsWith("sigilo-renovar-"+perfil),"renovação sem ampliar escopos");
        if (renovado!=null) Exigir(dados["refresh_token"]==renovado,"renovação rotativa");
        if (modo=="temporario") return Resposta(new {error="sigilo"},503);
        if (modo=="invalido") return Resposta(new {error=new {code="refresh_token_invalidated"}},401);
        if (modo=="rotacao") Thread.Sleep(100);
        if (modo=="cancelar-troca") {
          cancelarDuranteTroca.Cancel();
          token.ThrowIfCancellationRequested();
        }
      } else {
        trocas++;
        Exigir(dados["grant_type"]=="authorization_code" && dados["code"]=="sigilo-codigo" &&
          dados["redirect_uri"]==consulta["redirect_uri"],"código e URI idêntica");
        using (var sha=SHA256.Create()) {
          var hash=sha.ComputeHash(Encoding.ASCII.GetBytes(dados["code_verifier"]));
          Exigir(consulta["code_challenge_method"]=="S256" && consulta["code_challenge"]==B64(hash),"PKCE S256");
        }
        if (modo=="invalid_grant" && consulta["client_id"]=="dynamic_agent_client")
          return Resposta(new {error="invalid_grant"},400);
      }
      string rotativo="sigilo-renovar-"+perfil+"-"+(trocas+renovacoes);
      if (modo=="rotacao" || modo=="cancelar-troca") renovado=rotativo;
      var resposta=new Json {{"access_token","sigilo-acesso-"+perfil+"-"+(trocas+renovacoes)},
        {"refresh_token",rotativo},{"token_type","Bearer"},{"expires_in",3600},{"earliest_refresh_at",agora+3000},
        {"scope",modo=="permissao" ? "openid email offline_access resource.invoke" : Completo}};
      if (modo!="sem-id") resposta.Add("id_token",Jwt(cliente,refresh));
      if (modo=="sem-id") resposta.Remove("scope");
      return Resposta(resposta);
    }

    static string GetLocal(Uri uri,string caminho,string hostSolicitado=null) {
      Exigir(uri.Host=="127.0.0.1" && uri.Scheme=="http","TCP limitado ao loopback");
      using (var c=new TcpClient()) {
        c.ReceiveTimeout=c.SendTimeout=3000;
        c.Connect(IPAddress.Loopback,uri.Port);
        var s=c.GetStream();
        var pedido=Encoding.ASCII.GetBytes("GET "+caminho+" HTTP/1.1\r\nHost: "+(hostSolicitado ?? uri.Authority)+"\r\n\r\n");
        s.Write(pedido,0,pedido.Length);
        using (var leitor=new StreamReader(s)) return leitor.ReadToEnd();
      }
    }
    static void Navegador(string endereco) {
      if (simulacao!=null) simulacao.GetAwaiter().GetResult();
      navegador++;
      simulacao=Task.Run(()=>{
        var uri=new Uri(endereco);
        Exigir(uri.Query=="" && uri.AbsolutePath.StartsWith("/iniciar/") && !endereco.Contains("sigilo"),"processo sem credenciais");
        Exigir(File.Exists(Path.Combine(Conta.Pasta,"contas.dat")),"host persistido antes da autorização");
        string pagina=GetLocal(uri,uri.AbsolutePath);
        Exigir(pagina.StartsWith("HTTP/1.1 302") && pagina.Contains("Cache-Control: no-store"),"redirecionamento sem cache");
        string local=pagina.Split(new[]{"\r\n"},StringSplitOptions.None).Single(l=>l.StartsWith("Location: ")).Substring(10);
        var auth=new Uri(local);
        Exigir(auth.GetLeftPart(UriPartial.Path)==Origem+"/api/accounts/authorize","destino do navegador");
        consulta=Formulario(auth.Query);
        Exigir(consulta["redirect_uri"]=="http://"+uri.Authority+"/auth/callback","URI de retorno");
        Exigir(consulta["response_type"]=="code" && consulta["resource"]=="https://api.openai.com/v1" && consulta["scope"]==Completo,"escopos completos");
        if (host==null) host=consulta["ext_agent_host_id"];
        Exigir(host==consulta["ext_agent_host_id"] && Regex.IsMatch(host,@"^urn:uuid:[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$"),"UUIDv4 estável");
        foreach (var campo in new[]{"state","nonce","code_challenge"})
          Exigir(consulta[campo].Length==43 && Unicos.Add(consulta[campo]),"vínculo novo por tentativa");
        bool novo=consulta["client_id"]=="dynamic_agent_client";
        if (novo) Exigir(consulta["agent_name_hint"]=="Traduz" && !consulta.ContainsKey("id_token_hint"),"registro dinâmico");
        else Exigir(!consulta.ContainsKey("agent_name_hint") && consulta["client_id"]=="oaiapp_"+perfil,"registro reaproveitado");
        if (modo=="consentimento") Exigir(consulta["prompt"]=="consent" && consulta.ContainsKey("id_token_hint"),"consentimento solicitado pelo usuário");
        if (modo=="reentrar") Exigir(!consulta.ContainsKey("prompt") && !consulta.ContainsKey("id_token_hint"),"sem dica após sair");
        string rota="/auth/callback?state="+consulta["state"];
        string retorno=rota+"&code=sigilo-codigo&scope=chatgpt.tokens.use.direct&iss="+WebUtility.UrlEncode(Origem);
        if (modo=="cliente") retorno+="&client_id=oaiapp_errado";
        else if (novo && modo!="sem-cliente") retorno+="&client_id=oaiapp_"+perfil;
        if (modo=="recusa") retorno=rota+"&error=access_denied&code=sigilo";
        if (modo=="verificar") {
          Exigir(GetLocal(uri,uri.AbsolutePath).StartsWith("HTTP/1.1 400"),"início só uma vez");
          Exigir(GetLocal(uri,retorno,"localhost").StartsWith("HTTP/1.1 400"),"Host inválido");
          Exigir(GetLocal(uri,retorno.Replace("/auth/","/")).StartsWith("HTTP/1.1 400"),"caminho inválido");
          Exigir(GetLocal(uri,retorno.Replace(consulta["state"],"outro")).StartsWith("HTTP/1.1 400"),"state inválido");
          Exigir(GetLocal(uri,retorno+"&state=outro").StartsWith("HTTP/1.1 400"),"parâmetro repetido");
        }
        string mensagem=GetLocal(uri,retorno);
        Exigir(mensagem.StartsWith("HTTP/1.1 200") && !mensagem.Contains("sigilo") && !mensagem.Contains(consulta["state"]),"retorno sem segredos");
      });
    }
    static void Entrar(string conta=null) { Conta.Entrar(conta,SemCancelamento); }
    static string Acesso() { return Conta.Token(SemCancelamento,Conta.Ativa); }
    static void Sair() { Conta.Sair(Conta.Ativa,SemCancelamento); }
    static void Testar() {
      Exigir(!Conta.Conectada && Conta.Ativa==null && Conta.Listar().Count==0,"estado inicial");
      Erro(()=>Acesso(),"ChatGPT");
      Erro(()=>Entrar("ausente"),"conta");
      Exigir(chamadas==0 && navegador==0,"sem abrir navegador ou rede implicitamente");
      modo="destino";
      Erro(()=>Entrar(),"identidade");
      Exigir(navegador==0,"descoberta adulterada");
      modo="verificar";
      Entrar();
      var a=Conta.Ativa;
      var antes=Acesso();
      string identificador;
      Exigir(Conta.Consultar(out identificador) && identificador==a,"identidade e conexão da mesma leitura");
      Exigir(Conta.Conectada && Conta.Listar()[a]==Conta.Rotulo && antes.StartsWith("sigilo-acesso-A"),"primeira conta");
      var arquivo=Path.Combine(Conta.Pasta,"contas.dat");
      var bytes=File.ReadAllBytes(arquivo);
      string bruto=Encoding.UTF8.GetString(bytes);
      Exigir(!bruto.Contains("sigilo") && !bruto.Contains("teste@example.invalid") && !bruto.Contains(host),"sem texto em claro");
      Exigir(Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes,null,DataProtectionScope.CurrentUser)).Contains(antes),"DPAPI do usuário");
      Exigir(Directory.GetAccessControl(Conta.Pasta).AreAccessRulesProtected,"ACL privada");
      int n=navegador;
      Entrar(a);
      Exigir(n==navegador && Acesso()==antes,"sessão salva válida sem navegador");

      perfil="B";
      foreach (string falha in new[]{"recusa","sem-cliente","alg","kid","assinatura","iss","nonce","sub-inexistente","aud","azp","exp","nbf","aud-extra"}) {
        modo=falha=="sub-inexistente" ? "sem-sub" : falha;
        int post=trocas;
        Erro(()=>Entrar(),modo=="recusa" ? "recusada" : "identidade");
        if (modo=="recusa" || modo=="sem-cliente") Exigir(trocas==post,"sem troca indevida");
        Exigir(Conta.Ativa==a && Acesso()==antes && Conta.Listar().Count==1,"falha preserva sessão ativa");
      }
      modo="invalid_grant";
      n=navegador;
      Entrar();
      var b=Conta.Ativa;
      Exigir(navegador==n+2 && a!=b && Conta.Listar().Count==2 && Conta.Listar()[a]!=Conta.Listar()[b],"mesmo email e sub, registros distintos");
      Exigir(Acesso().StartsWith("sigilo-acesso-B"),"segunda conta");
      Erro(()=>Conta.Sair(a,SemCancelamento),"mudou");
      Conta.RecusarAcesso(a,antes,SemCancelamento);
      Exigir(Conta.Conectada && Conta.Ativa==b && revogacoes==0,"troca de conta preserva a sessão mais recente");
      using (Conta.ProtegerInsercao()) {
        Erro(()=>{using(Conta.ProtegerInsercao()){}}, "operação");
        Exigir(Conta.Ativa==b && Conta.Conectada,"guarda de escrita permite conferir a conta");
      }
      Sair();
      Exigir(Conta.Ativa==null && !Conta.Conectada && Conta.Listar().Count==2 && revogacoes==1,"sair mantém o registro");
      Entrar(a);
      modo="cliente";
      Erro(()=>Entrar(b),"identidade");
      modo="sub";
      Erro(()=>Entrar(b),"identidade");
      Exigir(Conta.Ativa==a && Acesso()==antes,"sem substituir identidade divergente");
      modo="reentrar";
      Entrar(b);
      Exigir(Conta.Ativa==b && Conta.Listar().Count==2,"reutilizar após sair");

      modo="rotacao";
      agora+=3550;
      int chamadasAntes=chamadas;
      Erro(()=>Conta.Token(SemCancelamento,a),"mudou");
      Exigir(chamadas==chamadasAntes && Conta.Ativa==b && renovacoes==0,
        "não renova nem entrega o token de outra conta");
      var t1=Task.Run((Func<string>)Acesso);
      var t2=Task.Run((Func<string>)Acesso);
      Task.WaitAll(t1,t2);
      Exigir(t1.Result==t2.Result && renovacoes==1,"renovação serializada");
      agora+=3600;
      modo="cancelar-troca";
      using (cancelarDuranteTroca=new CancellationTokenSource()) {
        try {
          Conta.Token(cancelarDuranteTroca.Token,b);
          throw new Exception("a tradução cancelada não deve receber o token");
        } catch (OperationCanceledException) {}
      }
      Exigir(Acesso()!=t1.Result && renovacoes==2,"cancelamento da tradução preserva renovação consumida");
      agora+=3600;
      modo="temporario";
      Erro(()=>Acesso(),"conexão");
      Exigir(Conta.Ativa==b && Conta.Conectada,"erro temporário preserva conta");
      modo="sem-id";
      Exigir(Acesso()!=t1.Result,"renovação sem ID ou escopo preserva grant");
      renovado=null;
      agora+=3600;
      modo="invalido";
      n=navegador;
      Erro(()=>Acesso(),"novamente");
      Exigir(Conta.Ativa==null && !Conta.Conectada && navegador==n,"sessão inválida não abre navegador");
      modo="permissao";
      Erro(()=>Entrar(b),"permissão");
      Exigir(!Conta.Conectada && Conta.Ativa==b,"login sem permissão");
      Exigir(!Conta.Consultar(out identificador) && identificador==b,"conta presente sem autorização");
      Erro(()=>Acesso(),"permissão");
      modo="consentimento";
      Entrar(b);
      Exigir(Conta.Conectada,"consentimento explícito");
      modo="revogacao";
      Erro(Sair,"revogação");
      Exigir(!Conta.Conectada && revogacoes==4 && Conta.Listar().Count==2,"revogação falhou, saída local");
      modo="aud-array";
      perfil="A";
      Entrar(a);
      Exigir(Conta.Conectada && Conta.Ativa==a && Acesso().StartsWith("sigilo-acesso-A"),"outra conta mantida");
      simulacao.GetAwaiter().GetResult();

      string acessoAtual=Acesso();
      Conta.RecusarAcesso(a,antes,SemCancelamento);
      Exigir(acessoAtual!=antes && Conta.Conectada && Acesso()==acessoAtual,"401 antigo preserva acesso renovado");
      n=navegador;
      Conta.RecusarAcesso(a,acessoAtual,SemCancelamento);
      Erro(()=>Acesso(),"novamente");
      Exigir(!Conta.Conectada && Conta.Ativa==a && navegador==n,"401 bloqueia reutilização sem abrir navegador");
      Entrar(a);
      simulacao.GetAwaiter().GetResult();
      Exigir(Conta.Conectada && navegador==n+1 && Acesso()!=acessoAtual,"nova autorização explícita após 401");

      var cancelamento=new CancellationTokenSource();
      Conta.Abrir=endereco=>cancelamento.Cancel();
      try { Conta.Entrar(null,cancelamento.Token); throw new Exception("cancelamento ignorado"); }
      catch (OperationCanceledException) { Exigir(Conta.Ativa==a,"cancelamento preserva conta"); }
      cancelamento.Dispose();
      Conta.Abrir=endereco=>{};
      Conta.Prazo=100;
      Erro(()=>Entrar(),"tempo");
      Exigir(Conta.Ativa==a,"timeout preserva conta");
      var corrompido=new byte[]{1,2,3};
      File.WriteAllBytes(arquivo,corrompido);
      Erro(()=>Entrar(),"protegidas");
      Exigir(File.ReadAllBytes(arquivo).SequenceEqual(corrompido),"arquivo ilegível não é substituído");
    }
    static int Main() {
      Conta.Pasta=Path.Combine(Path.GetTempPath(),"Traduz-conta-"+Guid.NewGuid().ToString("N"));
      Conta.Abrir=Navegador;
      Conta.Agora=()=>agora;
      try {
        using (chave=new RSACng(2048))
        using (Conta.Http=new HttpClient(new ContaTest())) Testar();
        Console.WriteLine("Contas simuladas OK ({0} verificações).",verificacoes);
        return 0;
      } catch (Exception ex) {
        Console.Error.WriteLine("Falha nos testes de conta. Cenário {0}, verificação {1}, erro {2}.",
          modo,erroSimulacao ?? verificacoes.ToString(),ex.GetType().Name);
        return 1;
      } finally {
        if (Directory.Exists(Conta.Pasta)) {
          foreach (string nome in new[]{"sessao.lock","contas.dat"}) File.Delete(Path.Combine(Conta.Pasta,nome));
          Directory.Delete(Conta.Pasta);
        }
      }
    }
  }
}
#endif
