using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Traduz {
  sealed partial class TraduzApp {
    readonly Recentes recentes=new Recentes();
    readonly Desempenho medidas=new Desempenho();
    readonly ToolStripMenuItem historico=new ToolStripMenuItem("Histórico temporário");
    readonly ToolStripMenuItem diagnostico=new ToolStripMenuItem("Diagnóstico");
    readonly System.Windows.Forms.Timer manutencao=new System.Windows.Forms.Timer{Interval=5000};
    long reconectarEm;
    int tentativas;
    readonly Stopwatch relogio=Stopwatch.StartNew();
    void Recursos(){
      aprender.Click+=(o,e)=>{bandeja.Fechar();SynchronizationContext.Current.Post(_=>MostrarPratica(),null);};
      historico.Available=false;
      foreach(var m in new[]{historico,diagnostico}){
        m.DropDown.Renderer=menu.Renderer;
        m.DropDown.Font=menu.Font;
        var suspenso=m.DropDown as ToolStripDropDownMenu;
        if(suspenso!=null)suspenso.ShowImageMargin=false;
      }
      menu.Opening+=(o,e)=>{
        recentes.Expirar();
        PreencherHistorico();
        LimparItens(diagnostico);
        foreach(var linha in medidas.Linhas())diagnostico.DropDownItems.Add(linha).Enabled=false;
        Visual.Reajustar(menu);
      };
      painel.Reversa+=()=>Variar("reversa");
      painel.Corrigir+=()=>Variar("corrigir");
      manutencao.Tick+=(o,e)=>Manter();
      manutencao.Start();
    }
    static void LimparItens(ToolStripMenuItem menu){
      while(menu.DropDownItems.Count>0)menu.DropDownItems[0].Dispose();
    }
    void PreencherHistorico(){
      LimparItens(historico);
      if(engine.ContaMudou){Esquecer();return;}
      var itens=recentes.Todos();
      historico.Available=perfil.Historico&&itens.Length>0;
      historico.Enabled=!busy&&!configurando&&!warming;
      if(!historico.Available)return;
      for(int i=0;i<itens.Length;i++){
        var dado=itens[i];
        // Não colocar trechos no menu, nem manter referências aos textos ao fechar.
        var chave=dado.Id;
        string rotulo=(i+1)+"    "+dado.Hora+"    "+(dado.Lista.Correcao?UI.T("Correção"):dado.Lista.Idioma);
        historico.DropDownItems.Add(rotulo,null,(o,e)=>{
          bandeja.Fechar();
          SynchronizationContext.Current.Post(_=>Reabrir(chave,false),null);
        });
      }
      historico.DropDownItems.Add(new ToolStripSeparator());
      historico.DropDownItems.Add(UI.T("Buscar no histórico"),null,(o,e)=>{
        bandeja.Fechar();SynchronizationContext.Current.Post(_=>BuscarHistorico(),null);
      });
      historico.DropDownItems.Add(UI.T("Limpar histórico"),null,(o,e)=>{if(!busy){painel.Limpar();Esquecer();}});
    }
    async void Reabrir(long? chave,bool peloAviso){
      if(quit||busy||configurando||paused||chave.HasValue&&!perfil.Historico)return;
      var anterior=versoes;
      if(!chave.HasValue&&anterior==null)return;
      busy=true;ready.Reset();UpdateTip();
      var fonte=cancel=new CancellationTokenSource();
      bool mostrar=false;
      try{
        if(warming)await preparo;
        fonte.Token.ThrowIfCancellationRequested();
        await Task.Run(()=>engine.ConferirConta(fonte.Token));
        if(quit||fonte.IsCancellationRequested)return;
        if(chave.HasValue){
          var item=Array.Find(recentes.Todos(),x=>x.Id==chave.Value);
          if(item==null){hint.Set(3,"A tradução expirou.","");return;}
          versoes=item.Lista;
        }else if(versoes!=anterior)return;
        rever.Available=true;mostrar=true;
      }catch(Exception ex){
        if(!quit){if(engine.ContaMudou)Esquecer();hint.Set(3,Describe(ex),"");}
      }finally{
        busy=false;fonte.Dispose();cancel=null;
        if(!quit){
          if(engine.Ready)ready.Set();
          UpdateTip();
          if(mostrar&&versoes!=null){
            hint.Clear();validade.Stop();
            painel.Mostrar(versoes,true,peloAviso);
          }
        }
      }
    }
    void Manter(){
      recentes.Expirar();
      if(quit||busy||warming||configurando||paused||!perfil.Valido)return;
      if(engine.ContaMudou){ready.Reset();painel.Limpar();Esquecer();return;}
      if(engine.Ready)return;
      ready.Reset();
      if(reconectarEm==0&&startupError==null)AgendarConexao();
      if(reconectarEm!=0&&relogio.ElapsedMilliseconds>=reconectarEm){
        reconectarEm=0;medidas.Conexoes++;Preparar(true);
      }
    }
    void AgendarConexao(){
      if(tentativas>=2||reconectarEm!=0||engine.ContaMudou)return;
      reconectarEm=relogio.ElapsedMilliseconds+(tentativas++==0?1500:10000);
    }
    partial void AplicarOpcoes(Perfil novo,ref string erro){
      // O perfil antigo continua ativo até a confirmação da gravação.
      if(novo.Iniciar!=iniciarAtivo||novo.Iniciar&&!Inicializacao.Ativa()){
        erro=Inicializacao.Alterar(novo.Iniciar);
        if(erro!=null)return;
        iniciarAtivo=novo.Iniciar;
      }
    }
    bool iniciarAtivo;
    void ConferirInicio(){
      iniciarAtivo=Inicializacao.Ativa();
      if(perfil.Valido&&perfil.Iniciar!=iniciarAtivo)
        perfil=new Perfil(perfil.Conta,perfil.Modelo,perfil.Esforco,perfil.Tom,perfil.Regiao,perfil.Contexto,
          perfil.Glossario,perfil.Formalidade,perfil.Discreto,perfil.Historico,iniciarAtivo,perfil.Idiomas,perfil.Interface);
    }
    partial void PerfilAlterado(Perfil anterior){
      if(anterior.Conta!=perfil.Conta||anterior.Modelo!=perfil.Modelo||anterior.Esforco!=perfil.Esforco||
         anterior.Tom!=perfil.Tom||anterior.Contexto!=perfil.Contexto||anterior.Regiao!=perfil.Regiao||
         anterior.Formalidade!=perfil.Formalidade||anterior.Glossario!=perfil.Glossario||
         anterior.Historico&&!perfil.Historico){
        painel.Limpar();Esquecer();
      }
      tentativas=0;reconectarEm=0;
    }
  }
}
