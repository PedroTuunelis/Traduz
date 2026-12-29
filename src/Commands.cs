using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Traduz {
  sealed partial class TraduzApp {
    bool enviandoCopia;
    Action<string> Parciais(CancellationTokenSource fonte,Selecao alvo){
      var ui=SynchronizationContext.Current;
      return texto=>ui.Post(_=>{
        if(quit||cancel!=fonte||fonte.IsCancellationRequested||!busy||selection!=alvo||engine.ContaMudou)return;
        if(alvo!=null&&(!alvo.SameTarget()||!alvo.SomenteLeitura))return;
        painel.Progresso(texto);
      },null);
    }
    void MostrarSobre(){
      if(quit||busy||configurando)return;
      configurando=true;UpdateTip();
      try{using(var janela=Ferramentas.Sobre())janela.ShowDialog();}
      finally{configurando=false;if(!quit)UpdateTip();}
    }
    async void BuscarHistorico(){
      if(quit||busy||configurando||warming||paused||!perfil.Historico)return;
      configurando=true;UpdateTip();
      long? escolhido=null;
      try{
        await Task.Run(()=>engine.ConferirConta());
        if(quit||engine.ContaMudou)return;
        escolhido=Ferramentas.Buscar(recentes,()=>quit||engine.ContaMudou);
      }catch(Exception ex){if(!quit)hint.Set(3,Describe(ex),"");}
      finally{configurando=false;if(!quit)UpdateTip();}
      if(!quit&&escolhido.HasValue)Reabrir(escolhido,false);
    }
    async void Retraduzir(string origem,string destino){
      var anterior=versoes;
      if(quit||busy||configurando||paused||anterior==null||!painel.Visible||!Linguas.Valido(destino)||
         origem!=null&&!Linguas.Valido(origem)||origem==destino)return;
      if(engine.ContaMudou){Esquecer();return;}
      busy=true;ready.Reset();UpdateTip();
      var fonte=cancel=new CancellationTokenSource();
      var token=fonte.Token;
      string erro=null;
      try{
        painel.Esperar("Traduzindo…");
        if(warming)await preparo;
        token.ThrowIfCancellationRequested();
        if(limiteUso)throw new TraduzError("Limite atingido. Abra Gerenciar uso no menu.");
        AplicarEstilo(anterior.TomInicial,anterior.Contexto);
        string texto=await Task.Run(()=>engine.TraduzirPara(anterior.Original,origem,destino,token));
        if(quit||token.IsCancellationRequested||versoes!=anterior||!painel.Visible||engine.ContaMudou)return;
        var nova=new Versoes(anterior.Original,texto,engine.IdiomaResultado,true,anterior.TomInicial,
          anterior.Principal,engine.IdiomaOrigem){Aviso=engine.MotivoRevisao,Contexto=anterior.Contexto};
        // A troca manual nunca substitui o texto, nem contamina o cache automático.
        Lembrar(nova,"manual|"+origem+"|"+destino+"|"+nova.TomInicial+"|"+nova.Contexto);
        validade.Stop();painel.Mostrar(nova,true,false);
      }catch(OperationCanceledException){}
      catch(Exception ex){if(!fonte.IsCancellationRequested)erro=Describe(ex);}
      finally{
        fonte.Dispose();cancel=null;busy=false;
        if(!quit){
          if(engine.ContaMudou)Esquecer();
          else if(versoes==anterior&&painel.Visible)painel.Atualizar(erro);
          FinalizarPedido(false);
        }
      }
    }
    async void AbrirCopia(){
      if(quit||busy||configurando||paused||!hot.Registered||!copiaHot.Registered||!perfil.Valido)return;
      if(!Conta.Conectada){AbrirConta();return;}
      if(engine.ContaMudou){Esquecer();hint.Set(3,"A conta mudou. Reinicie o Traduz.","");return;}
      if(menu.Visible)bandeja.Fechar();
      hint.Clear();painel.Recolher();
      configurando=true;UpdateTip();
      string texto=null;uint seq=0;
      try{
        texto=CopiaRecente.Previa(out seq);
        if(texto==null){hint.Set(3,"Texto indisponível.","");return;}
        using(var tela=Ferramentas.Copia(texto)){
          if(tela.ShowDialog()!=DialogResult.OK||quit)return;
        }
      }catch(Exception){if(!quit)hint.Set(3,"Texto indisponível.","");return;}
      finally{configurando=false;if(!quit)UpdateTip();}
      await TraduzirCopia(texto,seq);
    }
    async Task TraduzirCopia(string texto,uint seq){
      if(quit||busy||configurando||paused)return;
      busy=true;enviandoCopia=true;ready.Reset();UpdateTip();
      var fonte=cancel=new CancellationTokenSource();
      var token=fonte.Token;
      var tempo=operacao=Stopwatch.StartNew();
      try{
        hint.Leitura=true;hint.IdiomaResultado=null;
        etapa=null;guard.Start();Progresso("Traduzindo…");
        if(warming)await preparo;
        token.ThrowIfCancellationRequested();
        if(limiteUso)throw new TraduzError("Limite atingido. Abra Gerenciar uso no menu.");
        AplicarEstilo(perfil.Tom,perfil.Contexto);
        string principal=perfil.Idiomas.Principal,destino=perfil.Idiomas.Destino(segundo);
        var parcial=Parciais(fonte,null);
        Action conferir=()=>{
          token.ThrowIfCancellationRequested();
          if(!CopiaRecente.Atual(seq))throw new TraduzError("O conteúdo copiado mudou. Tente novamente.");
        };
        conferir();
        string traducao=await Task.Run(()=>engine.Translate(texto,token,principal,destino,conferir,parcial));
        if(quit||token.IsCancellationRequested)return;
        if(engine.ContaMudou){Esquecer();throw new TraduzError("A conta mudou. Reinicie o Traduz.");}
        var nova=new Versoes(texto,traducao,engine.IdiomaResultado,false,perfil.Tom,principal,engine.IdiomaOrigem){
          Aviso=engine.MotivoRevisao,Contexto=perfil.Contexto
        };
        LerResultado(nova,"copia|"+Modo(principal,destino,null),tempo.ElapsedMilliseconds);
      }catch(OperationCanceledException){}
      catch(Exception ex){if(!quit&&!token.IsCancellationRequested)hint.Set(3,Describe(ex),"");}
      finally{
        fonte.Dispose();cancel=null;busy=enviandoCopia=false;operacao=null;etapa=null;
        if(!quit){guard.Stop();painel.LimparProgresso();FinalizarPedido(false);}
      }
    }
  }
}
