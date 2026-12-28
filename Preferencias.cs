using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Traduz {
  internal sealed class Perfil {
    internal const string AvisoInvalido="Perfil inválido. Abra Preferências.";
    internal readonly bool Valido;
    internal static readonly string[] Regioes={"Neutro","Argentina","México","Espanha"};
    internal static readonly string[] Contextos={"Geral","Tecnologia e produto","Atendimento","Negócios","Conversa","Jogos"};
    internal const int LimiteGlossario=600;
    internal readonly string Conta,Modelo,Esforco,Tom,Regiao,Contexto,Glossario;
    internal readonly Linguas Idiomas;
    internal readonly string Interface;
    internal readonly bool Formalidade,Discreto,Historico,Iniciar;
    static readonly Encoding utf8=new UTF8Encoding(false,true);
    internal Perfil(string conta="ChatGPT",string modelo="gpt-6.2-sol",string esforco="low",string tom="Natural",
                    string regiao="Neutro",string contexto="Geral",string glossario="",bool formalidade=false,
                    bool discreto=false,bool historico=false,bool iniciar=false,Linguas idiomas=null,string idiomaInterface="auto"){
      Interface=idiomaInterface;
      Idiomas=idiomas??Linguas.Padrao;
      Conta=conta;Modelo=modelo;Esforco=esforco;Tom=tom;
      Regiao=regiao;Contexto=contexto;Glossario=Normalizar(glossario);
      Formalidade=formalidade;Discreto=discreto;Historico=historico;Iniciar=iniciar;
      Valido=UI.Valido(Interface)&&conta=="ChatGPT"&&
        Array.IndexOf(Regioes,regiao)>=0&&Array.IndexOf(Contextos,contexto)>=0&&ErroGlossario(Glossario)==null&&
        Regex.IsMatch(modelo??"",@"\Agpt-[a-z0-9._-]{1,72}\z")&&
        Regex.IsMatch(esforco??"",@"\A(low|medium|high|xhigh|max|ultra|none|minimal|default)\z")&&
        Regex.IsMatch(tom??"",@"\A(Natural|Informal|Profissional|Direto)\z");
    }
    internal static string Normalizar(string texto){return (texto??"").Replace("\r\n","\n").Replace('\r','\n');}
    internal static string ErroGlossario(string texto){
      if(texto.Length>LimiteGlossario)return "Use no máximo 600 caracteres.";
      if(texto.Length==0)return null;
      if(Regex.IsMatch(texto,@"[^\P{Cc}\n]|\p{Cf}|\p{Zl}|\p{Zp}"))return "Remova os caracteres de controle.";
      try{utf8.GetByteCount(texto);}catch(EncoderFallbackException){return "Confira os caracteres do glossário.";}
      if(String.IsNullOrWhiteSpace(texto))return "Informe um termo ou limpe o glossário.";
      return null;
    }
    internal static string Caminho{get{return Preferencia.Arquivo+".perfil";}}
    internal static Perfil Ler(string arquivo){
      try{
        // File.Exists também retorna false em erros de acesso. Só a ausência é primeiro uso.
        using(var f=File.Open(arquivo,FileMode.Open,FileAccess.Read,FileShare.Read))
        using(var leitor=new StreamReader(f,utf8)){
          if(f.Length<=4096){
            var s=leitor.ReadToEnd().Split('|');
            if(s.Length==4&&f.Length<512){
              var p=new Perfil(s[0],s[1],s[2],s[3]);
              if(p.Valido)return p;
            }else if((s.Length==9&&s[0]=="v2"||s.Length==12&&s[0]=="v3"||s.Length==13&&s[0]=="v4")&&Regex.IsMatch(s[7],@"\A[01]{5}\z")){
              string b=s[7];
              var idiomas=s.Length==9?Linguas.Padrao:new Linguas(s[9],s[10],s[11]);
              var p=new Perfil(s[1],s[2],s[3],s[4],s[5],s[6],utf8.GetString(Convert.FromBase64String(s[8])),
                b[0]=='1',b[1]=='1',b[3]=='1',b[4]=='1',idiomas,s.Length==13?s[12]:"auto");
              if(p.Valido)return p;
            }
          }
        }
      }catch(FileNotFoundException){return new Perfil();}
      catch(DirectoryNotFoundException){return new Perfil();}
      catch(FormatException){}catch(ArgumentException){}
      catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
      return new Perfil("","","");
    }
    internal bool Salvar(string arquivo){
      if(!Valido)return false;
      string flags="";
      // O terceiro bit da versão 2 foi aposentado. Não deslocar histórico e início.
      foreach(bool ativo in new[]{Formalidade,Discreto,false,Historico,Iniciar})flags+=ativo?"1":"0";
      // Base64 delimita as linhas e o caractere | do glossário. O arquivo local não é cifrado.
      // O conjunto padrão continua legível nas versões anteriores.
      bool manual=Interface!="auto";
      string dados=String.Join("|",manual?"v4":Idiomas.PadraoOriginal?"v2":"v3",Conta,Modelo,Esforco,Tom,Regiao,Contexto,flags,
        Convert.ToBase64String(utf8.GetBytes(Glossario)));
      if(manual||!Idiomas.PadraoOriginal)dados+="|"+Idiomas.Principal+"|"+Idiomas.Primeiro+"|"+Idiomas.Segundo;
      if(manual)dados+="|"+Interface;
      return Preferencia.Gravar(arquivo,dados);
    }
    internal string Resumo(){
      if(!Valido)return UI.T("Revisar perfil");
      string nome=Modelo.Replace("gpt-","GPT-");
      nome=Regex.Replace(nome,"-([a-z])",m=>" "+m.Groups[1].Value.ToUpperInvariant());
      string nivel=Opcoes.Nome(Esforco);
      return nome+" · "+nivel;
    }
  }
  sealed partial class TraduzApp {
    partial void AplicarOpcoes(Perfil novo,ref string erro);
    partial void PerfilAlterado(Perfil anterior);
    Perfil perfil=Perfil.Ler(Perfil.Caminho);
    ToolStripMenuItem preferencias;
    bool configurando;
    Opcoes gravador;
    void InstalarPreferencias(){
      preferencias=new ToolStripMenuItem("Preferências",null,(s,e)=>{
        bandeja.Fechar();
        SynchronizationContext.Current.Post(_=>MostrarPreferencias(false),null);
      });
      menu.Items[0].Click+=(s,e)=>{
        bandeja.Fechar();
        SynchronizationContext.Current.Post(_=>MostrarPreferencias(true),null);
      };
      AtualizarPerfil();
    }
    void AplicarIdioma(){
      string anterior=UI.Codigo;
      UI.Definir(perfil.Interface);
      preferencias.Text=UI.T("Preferências");
      rever.Text=UI.T("Última tradução");
      aprender.Text=UI.T("Praticar atalho");
      contaMenu.Text=UI.T("Conta ChatGPT");
      historico.Text=UI.T("Histórico temporário");
      diagnostico.Text=UI.T("Diagnóstico");
      sobre.Text=UI.T("Sobre o Traduz");
      exitItem.Text=UI.T("Sair");
      toggle.Text=UI.F(paused?"Retomar {0}":conflict?"Tentar ativar {0}":"Pausar {0}",hot.Atual);
      AtualizarPerfil();
      if(anterior!=UI.Codigo)painel.AtualizarIdioma();
    }
    void AtualizarPerfil(){
      Visual.DefinirLinguas(lang,perfil.Idiomas);
      Visual.DefinirIdioma(lang,segundo);
      menu.Items[0].Tag=perfil.Resumo();
      menu.Items[0].Text="Traduz    ·    "+hot.Atual;
      menu.Items[0].AccessibleName=UI.F("Alterar atalho global. Atual {0}",hot.Atual);
      Selecao.TeclaAtiva=hot.Atual.Virtual;
      preferencias.Tag=UI.T(perfil.Valido?perfil.Tom:"Revisar perfil");
      preferencias.AccessibleName=perfil.Valido?UI.F("Preferências. Tom inicial {0}. Idiomas, conta, modelo e esforço.",UI.T(perfil.Tom)):UI.T("Preferências. Escolha conta, modelo e esforço.");
      reconnectItem.Text=UI.T("Reconectar ao ChatGPT");
    }
    async Task CarregarCatalogo(Opcoes janela,Perfil atual,CancellationToken token){
      string[][] modelos=null;string aviso=null;
      try{modelos=await Task.Run(()=>Motor.ListarModelos(token),token);}
      catch(OperationCanceledException){return;}
      catch(TraduzError ex){ConferirAcessoCatalogo(ex);aviso=ex.Message;}
      catch(Exception){aviso="Modelos indisponíveis. Você pode ajustar as outras opções.";}
      if(!quit&&!token.IsCancellationRequested&&!janela.IsDisposed&&janela.Visible)
        janela.ReceberModelos(modelos,aviso,atual);
    }
    string SalvarOpcoes(Perfil novo,Tecla nova){
      if(!novo.Valido)return "Confira a conta, o modelo e o esforço.";
      if(extras.Conflito(nova))return "Escolha atalhos diferentes.";
      var anterior=hot.Atual;
      string erro;
      if(!hot.Trocar(nova,paused,out erro))return erro??"Não foi possível registrar a combinação.";
      // Um conflito de atalho nunca pode substituir um perfil ainda não recuperado.
      string falha=null;
      AplicarOpcoes(novo,ref falha);
      bool gravou=falha==null&&novo.Salvar(Perfil.Caminho);
      if(!gravou&&falha==null){
        string retorno=null;
        AplicarOpcoes(perfil,ref retorno);
        falha=retorno==null?"Não consegui salvar as preferências.":UI.F("Falha ao reverter. {0}",UI.T(retorno));
      }
      bool reverteu=gravou||anterior.Combinacao==nova.Combinacao||hot.Trocar(anterior,paused,out erro);
      if(!gravou&&paused&&hot.Registered)hot.Pause();
      if(hot.Registered)keyOK.Set();else keyOK.Reset();
      conflict=!paused&&!hot.Registered;
      if(!gravou){
        AtualizarPerfil();
        return reverteu?falha:String.Format(UI.Cultura,ContaAtual(UI.T("{0} Atalho atual {atalho}.")),UI.T(falha));
      }
      if(novo.Conta!=perfil.Conta)Esquecer();
      var antigo=perfil;
      perfil=novo;notice.Visible=false;PerfilAlterado(antigo);AplicarIdioma();AtivarExtras();
      return null;
    }
    void MostrarPreferencias(bool gravar){
      if(quit||busy||configurando||warming)return;
      ConferirInicio();
      configurando=true;UpdateTip();
      try{
        bool carregar=Conta.Conectada;
        string aviso=carregar?"Consultando modelos…":"Conecte pelo menu Conta ChatGPT.";
        hint.Clear();
        Opcoes op=null;
        Func<Tecla,string> salvar=nova=>SalvarOpcoes(op.NovoPerfil(),nova);
        using(var busca=new CancellationTokenSource())
        using(op=new Opcoes(perfil.Tom,perfil.Conta,perfil.Modelo,perfil.Esforco,null,aviso,hot.Atual,salvar,perfil)){
          op.MaisOpcoes+=()=>MostrarExtras(op);
          if(gravar)op.Shown+=(s,e)=>op.GravarAtalho();
          if(carregar)op.Shown+=async (s,e)=>await CarregarCatalogo(op,perfil,busca.Token);
          gravador=op;
          try{if(op.ShowDialog()!=DialogResult.OK||quit)return;}
          finally{gravador=null;busca.Cancel();}
          Preparar(false);
        }
      }catch(Exception){if(!quit)hint.Set(3,"Não consegui abrir as preferências.","");}
      finally{configurando=false;if(!quit)UpdateTip();}
    }
    string ContaAtual(string texto){
      return texto.Replace("{atalho}",hot.Atual.ToString());
    }
  }
}
