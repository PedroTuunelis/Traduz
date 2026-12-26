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
    Selecao.Recibo recibo;
    long reconectarEm;
    int tentativas;
    readonly Stopwatch relogio=Stopwatch.StartNew();
    void Recursos(){
      aprender.Click+=(o,e)=>{bandeja.Fechar();SynchronizationContext.Current.Post(_=>MostrarPratica(),null);};
      menu.Items.Insert(menu.Items.IndexOf(exitItem),aprender);
      menu.Items.Insert(menu.Items.IndexOf(rever),historico);
      menu.Items.Insert(menu.Items.IndexOf(exitItem),diagnostico);
      historico.Available=false;
      foreach(var m in new[]{historico,diagnostico}){
        m.DropDown.RenderMode=ToolStripRenderMode.System;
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
      hot.Extra+=(modo,tecla)=>Executar(modo,tecla);
      painel.Reversa+=()=>Variar("reversa");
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
        var chave=dado.Criado;
        string rotulo=(i+1)+"    "+dado.Hora+"    "+(dado.Lista.Correcao?"Correção":dado.Lista.Idioma);
        historico.DropDownItems.Add(rotulo,null,(o,e)=>{
          bandeja.Fechar();
          SynchronizationContext.Current.Post(_=>Reabrir(chave,false),null);
        });
      }
      historico.DropDownItems.Add(new ToolStripSeparator());
      historico.DropDownItems.Add("Limpar histórico",null,(o,e)=>{if(!busy){painel.Limpar();Esquecer();}});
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
          var item=Array.Find(recentes.Todos(),x=>x.Criado==chave.Value);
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
      if(recibo!=null&&recibo.Expirou)recibo=null;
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
      bool anterior=hot.ExtrasAtivos;
      if(novo.Extras!=anterior){
        erro=hot.Extras(novo.Extras);
        if(paused&&novo.Extras)hot.Extras(false);
        if(erro!=null)return;
      }
      // O perfil antigo continua ativo até a confirmação da gravação.
      if(novo.Iniciar!=iniciarAtivo||novo.Iniciar&&!Inicializacao.Ativa()){
        erro=Inicializacao.Alterar(novo.Iniciar);
        if(erro!=null){hot.Extras(anterior);return;}
        iniciarAtivo=novo.Iniciar;
      }
    }
    bool iniciarAtivo;
    void ConferirInicio(){
      iniciarAtivo=Inicializacao.Ativa();
      if(perfil.Valido&&perfil.Iniciar!=iniciarAtivo)
        perfil=new Perfil(perfil.Conta,perfil.Modelo,perfil.Esforco,perfil.Tom,perfil.Regiao,perfil.Contexto,
          perfil.Glossario,perfil.Formalidade,perfil.Discreto,perfil.Extras,perfil.Historico,iniciarAtivo);
    }
    partial void PerfilAlterado(Perfil anterior){
      if(anterior.Conta!=perfil.Conta||anterior.Modelo!=perfil.Modelo||anterior.Esforco!=perfil.Esforco||
         anterior.Tom!=perfil.Tom||anterior.Contexto!=perfil.Contexto||anterior.Regiao!=perfil.Regiao||
         anterior.Formalidade!=perfil.Formalidade||anterior.Glossario!=perfil.Glossario||
         anterior.Historico&&!perfil.Historico){
        painel.Limpar();Esquecer();
      }
      if(!perfil.Extras)recibo=null;
      tentativas=0;reconectarEm=0;
    }
    internal static string Chave(string modo,bool ingles){
      return modo=="normal"?(ingles?"pt-en":"pt-es"):modo;
    }
    async Task Desfazer(Selecao atual,Stopwatch tempo,CancellationToken token){
      var ultimo=recibo;
      if(ultimo==null||!ultimo.Confere(atual))
        throw new TraduzError("Selecione a última tradução no campo original.");
      token.ThrowIfCancellationRequested();
      try{await atual.Exchange(ultimo.Original,tempo);}
      catch(TraduzError){
        if(!atual.InsercaoParcial||quit)throw;
      }
      recibo=null;
      if(!quit&&(atual.InsercaoParcial||atual.ResultadoFinal==Resultado.Truncado&&atual.SameTarget())){
        var dados=new Versoes(ultimo.Original,atual.Text,ultimo.Idioma){
          InsercaoParcial=true,Correcao=ultimo.Correcao,Aviso="Restauração parcial. Compare os textos antes de enviar."
        };
        LerResultado(dados,"desfazer",tempo.ElapsedMilliseconds);
        return;
      }
      if(quit||token.IsCancellationRequested||!atual.SameTarget())return;
      hint.Clear();
      if(atual.Confirmado){if(!perfil.Discreto)hint.Set(2,"Texto original restaurado.","");}
      else hint.Set(3,"Não consegui confirmar a restauração. Confira o texto.","");
    }
  }
}
