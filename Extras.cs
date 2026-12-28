using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Traduz {
  internal sealed class Regra {
    internal static readonly string[] Tons={"Natural","Informal","Profissional","Direto"};
    internal readonly string Programa,Destino,Tom,Contexto;
    internal Regra(string exe,string destino,string tom,string contexto){
      Programa=(exe??"").Trim();Destino=destino;Tom=tom;Contexto=contexto;
    }
    internal bool Valida {
      get{return Regex.IsMatch(Programa,@"\A[\p{L}\p{N}_][\p{L}\p{M}\p{N} _.()+-]{0,119}\.exe\z",
                 RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)&&Linguas.Valido(Destino)&&
                 Array.IndexOf(Tons,Tom)>=0&&Array.IndexOf(Perfil.Contextos,Contexto)>=0;}
    }
  }

  // Só opções explicitamente escolhidas. Nunca salve conteúdo ou a janela ativa.
  internal sealed class Extras {
    internal readonly Dictionary<string,Regra> Regras=new Dictionary<string,Regra>(StringComparer.OrdinalIgnoreCase);
    internal bool Revisar,Automatico,Invalido;
    internal Tecla Segunda,Copia;
    internal static string Caminho{get{return Preferencia.Arquivo+".extra";}}
    internal Extras Clonar(){
      var novo=new Extras{Revisar=Revisar,Automatico=Automatico,Segunda=Segunda,Copia=Copia};
      foreach(var p in Regras)novo.Regras.Add(p.Key,p.Value);
      return novo;
    }
    internal Regra Procurar(string nome){
      Regra regra;
      return nome!=null&&Regras.TryGetValue(nome,out regra)?regra:null;
    }
    internal Regra Procurar(int processo){
      if(Regras.Count==0)return null;
      try{
        using(var p=Process.GetProcessById(processo))return Procurar(p.ProcessName+".exe");
      }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
      return null;
    }
    internal static bool Iguais(Tecla a,Tecla b){return a!=null&&b!=null&&a.Combinacao==b.Combinacao;}
    internal bool Conflito(Tecla principal){return Iguais(Segunda,Copia)||Iguais(Segunda,principal)||Iguais(Copia,principal);}
    static string Codigo(Tecla t){return t==null?"0":((int)t.Combinacao).ToString(CultureInfo.InvariantCulture);}
    static bool Decodificar(string texto,out Tecla t){
      t=null;int n;string erro;
      return texto=="0"||int.TryParse(texto,NumberStyles.None,CultureInfo.InvariantCulture,out n)&&
        Tecla.Tentar((Keys)n,out t,out erro);
    }
    internal bool Salvar(string arquivo){
      if(Invalido||Regras.Count>64||Iguais(Segunda,Copia))return false;
      var linhas=new List<string>();
      linhas.Add(String.Join("|","v1",Revisar?"1":"0",Automatico?"1":"0",Codigo(Segunda),Codigo(Copia)));
      foreach(var item in Regras){
        var r=item.Value;
        if(r==null||!r.Valida||!String.Equals(item.Key,r.Programa,StringComparison.OrdinalIgnoreCase))return false;
        linhas.Add(String.Join("|",r.Programa,r.Destino,r.Tom,r.Contexto));
      }
      return Preferencia.Gravar(arquivo,String.Join("\n",linhas));
    }
    internal static Extras Ler(string arquivo){
      var erro=new Extras{Invalido=true,Revisar=true};
      try{
        using(var f=File.Open(arquivo,FileMode.Open,FileAccess.Read,FileShare.Read))
        using(var fonte=new StreamReader(f,new UTF8Encoding(false,true))){
          if(f.Length>65536||f.Length==0)return erro;
          string linha=fonte.ReadLine();if(linha==null)return erro;
          var x=linha.Split('|');var e=new Extras();
          if(x.Length!=5||x[0]!="v1"||(x[1]!="1"&&x[1]!="0")||(x[2]!="1"&&x[2]!="0")||
             !Decodificar(x[3],out e.Segunda)||!Decodificar(x[4],out e.Copia)||Iguais(e.Segunda,e.Copia))return erro;
          e.Revisar=x[1]=="1";e.Automatico=x[2]=="1";
          while((linha=fonte.ReadLine())!=null){
            x=linha.Split('|');if(x.Length!=4||e.Regras.Count>=64)return erro;
            var r=new Regra(x[0],x[1],x[2],x[3]);
            if(!r.Valida||e.Regras.ContainsKey(r.Programa))return erro;
            e.Regras.Add(r.Programa,r);
          }
          return e;
        }
      }catch(FileNotFoundException){return new Extras();}catch(DirectoryNotFoundException){return new Extras();}
      catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(System.Security.SecurityException){}
      return erro;
    }
  }

  sealed partial class TraduzApp {
    Extras extras=Extras.Ler(Extras.Caminho);
    readonly Atalho segundoHot=new Atalho(true),copiaHot=new Atalho(true);
    readonly ToolStripMenuItem sobre=new ToolStripMenuItem();
    void InstalarExtras(){
      painel.TraduzirPara+=Retraduzir;
      sobre.Click+=(o,e)=>{bandeja.Fechar();SynchronizationContext.Current.Post(_=>MostrarSobre(),null);};
      segundoHot.Hit+=()=>{
        if(busy&&hint.AguardaConfirmacao&&usandoSegundo)hint.Confirmar();
        else if(!busy&&!configurando)Executar(null,true);
      };
      copiaHot.Hit+=AbrirCopia;
    }
    void PausarExtras(){segundoHot.Pause();copiaHot.Pause();}
    bool ReservarExtras(Extras novo,out string erro){
      erro=null;
      if(novo.Conflito(hot.Atual)){erro="Escolha atalhos diferentes.";return false;}
      PausarExtras();
      if(novo.Segunda!=null&&!segundoHot.Trocar(novo.Segunda,!hot.Registered,out erro,false)||
         novo.Copia!=null&&!copiaHot.Trocar(novo.Copia,!hot.Registered,out erro,false)){
        PausarExtras();return false;
      }
      return true;
    }
    void AtivarExtras(){
      string erro=null;
      if(extras.Invalido||!ReservarExtras(extras,out erro)){
        notice.Text=UI.T(erro??"Confira os perfis e atalhos em Mais opções.");notice.Visible=true;
      }
    }
    string SalvarExtras(Extras novo){
      string erro;
      if(!ReservarExtras(novo,out erro)||!novo.Salvar(Extras.Caminho)){
        AtivarExtras();return erro??"Não consegui salvar as preferências.";
      }
      extras=novo;notice.Visible=false;Esquecer();return null;
    }
    void MostrarExtras(Opcoes dona){
      var anterior=gravador;gravador=null;
      try{using(var tela=new Ajustes(extras,perfil,SalvarExtras))tela.ShowDialog(dona);}
      finally{gravador=anterior;}
    }
    void AplicarEstilo(string tom,string contexto){
      engine.Configurar(perfil.Conta,perfil.Modelo,perfil.Esforco,tom);
      engine.Personalizar(perfil.Regiao,contexto??perfil.Contexto,perfil.Glossario,perfil.Formalidade);
      engine.Automatico=extras.Automatico;
    }
    static string Modo(string principal,string destino,Regra regra){
      string chave=(principal+"-"+destino).ToLowerInvariant();
      return regra==null?chave:chave+"|"+regra.Tom+"|"+regra.Contexto;
    }
    void OferecerVolta(Selecao draft,Versoes lista){
      if(perfil.Discreto||!draft.Confirmado)return;
      var recibo=draft.Comprovante(lista.Textos[0],lista.Idioma);
      if(recibo!=null&&recibo.PodeDesfazer)hint.OferecerDesfazer(()=>Desfazer(recibo,lista));
    }
    async void Desfazer(Selecao.Recibo recibo,Versoes lista){
      if(quit||busy||configurando||paused||lista!=versoes)return;
      busy=true;ready.Reset();UpdateTip();
      var fonte=cancel=new System.Threading.CancellationTokenSource();
      bool restaurou=false;
      try{
        await System.Threading.Tasks.Task.Yield();
        if(!quit&&lista==versoes&&recibo.PodeDesfazer&&!engine.ContaMudou)
          restaurou=await recibo.Desfazer(fonte.Token);
      }catch(Exception){ /* Resultado incerto. Nunca repetir a escrita. */ }
      finally{
        fonte.Dispose();busy=false;cancel=null;
        if(!quit){
          if(restaurou){lista.OriginalMantido=true;hint.Set(4,"Texto original restaurado.","");}
          else if(engine.ContaMudou){Esquecer();hint.Set(3,"A conta mudou. Reinicie o Traduz.","");}
          else hint.Set(3,"Não foi seguro desfazer. Abra Última tradução para copiar o original.","");
          FinalizarPedido(false);
        }
      }
    }
  }
}
