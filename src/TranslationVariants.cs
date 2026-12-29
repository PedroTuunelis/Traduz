using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Traduz {
  // Cada conjunto é local e temporário. Nunca serializar o histórico.
  internal sealed class Versoes {
    internal readonly string Original,Idioma,Principal,IdiomaOrigem;
    internal readonly List<string> Textos=new List<string>(),Rotulos=new List<string>();
    internal int Atual;
    internal string Selecionada{get{return Textos[Atual];}}
    internal bool OriginalMantido;
    internal bool Correcao{get;set;}
    internal string OriginalCorrigido;
    internal bool InsercaoParcial {get;set;}
    readonly Dictionary<int,string> alertas=new Dictionary<int,string>();
    internal string Aviso{
      get{string texto;return alertas.TryGetValue(Atual,out texto)?texto:null;}
      set{if(value==null)alertas.Remove(Atual);else alertas[Atual]=value;}
    }
    internal readonly Dictionary<int,string> Conferencias=new Dictionary<int,string>();
    int alternativas;
    internal readonly string TomInicial;
    internal string Contexto;
    internal Versoes(string original,string inicial,string idioma,bool semTroca=false,string tom="Natural",string principal="PT",string idiomaOrigem=null){
      Original=original;Idioma=idioma;OriginalMantido=semTroca;Principal=principal;
      TomInicial=tom;
      IdiomaOrigem=idiomaOrigem??(idioma==principal?null:principal);
      Rotulos.Add("Inicial");Textos.Add(inicial);
    }
    // Preserve as chaves de estilo usadas pelo motor e pelo histórico.
    internal string Rotulo(int indice){
      string chave=Rotulos[indice];
      const string prefixo="Alternativa ";
      return chave.StartsWith(prefixo,StringComparison.Ordinal)?
        UI.F("Alternativa {0}",chave.Substring(prefixo.Length)):UI.T(chave);
    }
    // A tentativa nova não altera o tom nem o aviso de uma revisão ainda aberta.
    internal Versoes Reutilizar(){
      var nova=new Versoes(Original,Textos[0],Idioma,false,TomInicial,Principal,IdiomaOrigem);
      for(int i=1;i<Textos.Count;i++){nova.Textos.Add(Textos[i]);nova.Rotulos.Add(Rotulos[i]);}
      nova.Contexto=Contexto;nova.alternativas=alternativas;nova.OriginalCorrigido=OriginalCorrigido;
      foreach(var item in alertas)nova.alertas.Add(item.Key,item.Value);
      foreach(var item in Conferencias)nova.Conferencias.Add(item.Key,item.Value);
      return nova;
    }
    internal bool Escolher(string estilo){
      if(estilo==TomInicial){Atual=0;return true;}
      int i=Rotulos.IndexOf(estilo);
      if(i<0||estilo=="Alternativa")return false;
      Atual=i;return true;
    }
    internal bool Adicionar(string estilo,string texto){
      if(String.IsNullOrWhiteSpace(texto))return false;
      foreach(var x in Textos)if(Campo.Normal(x).Trim()==Campo.Normal(texto).Trim())return false;
      Textos.Add(texto);Rotulos.Add(estilo=="Alternativa"?"Alternativa "+(++alternativas):estilo);
      Atual=Textos.Count-1;return true;
    }
  }

  sealed partial class TraduzApp {
    readonly System.Windows.Forms.Timer validade=new System.Windows.Forms.Timer{Interval=300000};
    Versoes versoes;
    ToolStripItem rever;
    void ConfigurarVersoes(){
      rever=new ToolStripMenuItem(UI.T("Última tradução"),null,(s,e)=>{
        if(!busy&&!quit&&versoes!=null){
          bandeja.Fechar();
          SynchronizationContext.Current.Post(_=>Reabrir(null,false),null);
        }
      });
      rever.Available=false;
      validade.Tick+=(s,e)=>{if(!busy&&!configurando&&hint.Visible&&versoes!=null)hint.Clear();Esquecer();};
      hint.Ajustar+=()=>Reabrir(null,true);
      painel.Pedir+=Variar;
      painel.Interromper+=()=>{if(busy&&cancel!=null&&selection==null)cancel.Cancel();};
      painel.Fechou+=()=>{
        if(!quit&&versoes!=null){validade.Stop();validade.Start();}
      };
    }
    void Esquecer(){
      if(painel.Visible)painel.Limpar();
      validade.Stop();versoes=null;rever.Available=false;
      recentes.Limpar();historico.Available=false;
      if(!quit)AjustarMenu();
    }
    void Lembrar(Versoes resultado,string chave){
      // Só troque o painel quando o próximo resultado estiver pronto. Durante uma
      // falha ou cancelamento, Retomar ainda deve apontar para a revisão anterior.
      if(painel.Visible)painel.Limpar();
      validade.Stop();
      versoes=resultado;
      if(perfil.Historico)recentes.Guardar(chave,resultado);
      rever.Available=true;validade.Start();
    }
    void LerResultado(Versoes resultado,string chave,long tempo,bool semTroca=false){
      guard.Stop();hint.Clear();
      resultado.OriginalMantido=semTroca;
      Lembrar(resultado,chave);validade.Stop();
      painel.Mostrar(versoes,false,false);
      Registrar(tempo);
    }
    async void Variar(string estilo){
      var lista=versoes;
      if(busy||quit||lista==null||lista.Correcao||!painel.Visible)return;
      if(engine.ContaMudou){painel.Limpar();Esquecer();return;}
      bool reversa=estilo=="reversa",corrigir=estilo=="corrigir";
      int indice=lista.Atual;
      string revisao=null;
      if(corrigir){
        if(lista.OriginalCorrigido!=null){painel.MostrarCorrecao(lista.OriginalCorrigido);return;}
      }else if(reversa){
        if(lista.Idioma==lista.Principal||!Linguas.Valido(lista.Idioma)||!Linguas.Valido(lista.Principal))return;
        if(lista.Conferencias.TryGetValue(indice,out revisao)){painel.MostrarReversa(revisao);return;}
      }else if(lista.Escolher(estilo)){painel.Atualizar();return;}
      busy=true;ready.Reset();
      var fonte=cancel=new CancellationTokenSource();
      var token=fonte.Token;
      string erro=null;
      try{
        painel.Esperar(corrigir?"Corrigindo o original…":reversa?"Conferindo em {0}…":
          estilo=="Alternativa"?"Criando outra versão…":"Ajustando o tom…");
        UpdateTip();
        if(warming){
          var conexaoAtual=preparo;
          if(await Task.WhenAny(conexaoAtual,Task.Delay(10000,token))!=conexaoAtual){
            token.ThrowIfCancellationRequested();
            throw new TraduzError(ContaAtual("O ChatGPT está demorando para conectar."));
          }
          await conexaoAtual;
        }
        token.ThrowIfCancellationRequested();
        string[] anteriores=lista.Textos.GetRange(1,lista.Textos.Count-1).ToArray();
        string trecho=lista.Textos[indice];
        if(limiteUso)throw new TraduzError("Limite atingido. Abra Gerenciar uso no menu.");
        AplicarEstilo(lista.TomInicial,lista.Contexto);
        string texto=await Task.Run(()=>corrigir?engine.Especial(lista.Original,"corrigir",token):reversa?engine.Conferir(trecho,lista.Principal,token,lista.Idioma):
          engine.Variar(lista.Original,lista.Textos[0],anteriores,lista.Idioma,estilo,token,lista.IdiomaOrigem));
        if(!quit&&!token.IsCancellationRequested&&lista==versoes&&painel.Visible){
          if(corrigir){
            revisao=texto;
            if(!engine.Revisar)lista.OriginalCorrigido=texto;
          }else if(reversa&&indice==lista.Atual){
            revisao=texto;
            if(!engine.Revisar)lista.Conferencias[indice]=revisao;
          }else if(!reversa){
            if(!lista.Adicionar(estilo,texto))erro="Versão repetida. Tente outro tom.";
            else lista.Aviso=engine.MotivoRevisao;
          }
        }
      }catch(OperationCanceledException){}
      catch(Exception ex){if(!token.IsCancellationRequested)erro=Describe(ex);}
      finally{
        fonte.Dispose();cancel=null;busy=false;
        if(!quit){
          if(engine.ContaMudou){painel.Limpar();Esquecer();hint.Set(3,UI.T("A conta mudou. Reinicie o Traduz."),"");}
          if(lista==versoes&&painel.Visible){
            if(revisao!=null&&corrigir)painel.MostrarCorrecao(revisao,engine.MotivoRevisao);
            else if(revisao!=null&&reversa)painel.MostrarReversa(revisao,engine.MotivoRevisao);
            else painel.Atualizar(erro);
          }
          FinalizarPedido(false);
        }
      }
    }
  }
}
