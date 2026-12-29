using System;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Traduz {
  internal static class Preferencia {
    internal static string Arquivo {
      get {
#if FLUXO
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"teste-idioma-"+Process.GetCurrentProcess().Id+".txt");
#else
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tuunelis","Traduz","idioma.txt");
#endif
      }
    }
    internal static bool Ler(string caminho){
      try{
        if(!File.Exists(caminho)||new FileInfo(caminho).Length>16)return false;
        string salvo=File.ReadAllText(caminho).Trim();
        return salvo=="EN"||salvo=="2";
      }
      catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    internal static bool Salvar(string caminho,bool segundo,bool padrao=true){
      // A bandeja guarda o lado selecionado, inclusive ao trocar as duas opções.
      return Gravar(caminho,padrao?(segundo?"EN":"ES"):(segundo?"2":"1"));
    }
    internal static bool Gravar(string caminho,string valor){
      string temp=caminho+"."+Guid.NewGuid().ToString("N")+".tmp";
      try{
        Directory.CreateDirectory(Path.GetDirectoryName(caminho));
        File.WriteAllText(temp,valor);
        if(File.Exists(caminho))File.Replace(temp,caminho,null);
        else File.Move(temp,caminho);
        return true;
      }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
      finally{try{if(File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
  }
  static class Program {
    const string One=@"Local\Tuunelis.Traduz.App";
    internal const string Ready=@"Local\Tuunelis.Traduz.Ready";
    internal const string Hot=@"Local\Tuunelis.Traduz.AltE";
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [STAThread] public static int Main(string[] args) {
#if !FLUXO && !MOTOR_TEST
      if(args.Length==1 && args[0]=="--verificar-rede"){
        try{Conta.VerificarServico();return 0;}
        catch(TraduzError){return 7;}
        catch(Exception){return 8;}
      }
#endif
      if(args.Length==1 && args[0]=="--status"){
        if(!Exists(One))return 3;
        return !Exists(Hot)?2:Exists(Ready)?0:1;
      }
      bool first;
      using(var instance=new Mutex(false,One,out first)){
        if(!first)return 4;
        try {
          SetProcessDpiAwarenessContext(new IntPtr(-4));
          Application.EnableVisualStyles();
          Application.SetCompatibleTextRenderingDefault(false);
          UI.Definir(Perfil.Ler(Perfil.Caminho).Interface);
          if(args.Length==1&&args[0]=="--conectar"){
            using(var dialogo=new Acesso())dialogo.ShowDialog();
            return Conta.Conectada?0:6;
          }
          using(var ctx=new TraduzApp()){
            if(args.Length==0)ctx.PrimeiroUso();
            Application.Run(ctx);
          }
          return 0;
        }catch(Exception){return 5;}
      }
    }
    static bool Exists(string name){
      try{
        if(name==One){using(var m=Mutex.OpenExisting(name))return true;}
        using(var e=EventWaitHandle.OpenExisting(name))return e.WaitOne(0);
      }catch(WaitHandleCannotBeOpenedException){return false;}
    }
    internal static string Seconds(long ms){
      return (ms/1000.0).ToString("0.00",UI.Cultura)+" s";
    }
  }
  sealed partial class TraduzApp : ApplicationContext {
    readonly Motor engine=new Motor();
    readonly Atalho hot=new Atalho();
    readonly Aviso hint=new Aviso();
    readonly Leitura painel=new Leitura();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly MenuTraduz menu=new MenuTraduz();
    readonly Bandeja bandeja;
    readonly ToolStripItem reconnectItem,exitItem;
    readonly ToolStripMenuItem toggle=new ToolStripMenuItem("Pausar atalho");
    readonly ToolStripMenuItem status=new ToolStripMenuItem("Conectando ao ChatGPT…");
    readonly ToolStripMenuItem notice=new ToolStripMenuItem(){Enabled=false,Visible=false};
    string duracao;
    readonly System.Windows.Forms.Timer guard=new System.Windows.Forms.Timer{Interval=25};
#if FLUXO
    readonly EventWaitHandle ready=new EventWaitHandle(false,EventResetMode.ManualReset);
    readonly EventWaitHandle keyOK=new EventWaitHandle(false,EventResetMode.ManualReset);
#else
    readonly EventWaitHandle ready=new EventWaitHandle(false,EventResetMode.ManualReset,Program.Ready);
    readonly EventWaitHandle keyOK=new EventWaitHandle(false,EventResetMode.ManualReset,Program.Hot);
#endif
    bool busy,quit,warming,paused,conflict;
    Task preparo;
    CancellationTokenSource cancel,conexao;
    Stopwatch operacao;
    string etapa;
    long inicioEtapa;
    bool lendo,segundo=Preferencia.Ler(Preferencia.Arquivo);
    readonly ToolStripItem lang;
    Selecao selection;
    string startupError;
    public TraduzApp(){
      SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
      var title=new ToolStripMenuItem("Traduz    ·    "+hot.Atual);
      title.Font=new Font(SystemFonts.MenuFont,FontStyle.Bold);
      lang=Visual.Seletor(segundo,TrocarIdioma);
      title.Name="Titulo";status.Name="Estado";notice.Name="Aviso";
      status.Enabled=false;
      menu.ShowImageMargin=false;menu.Padding=new Padding(4);menu.Font=new Font("Segoe UI",10);
      menu.Items.Add(title);
      hint.Changed+=(kind,text)=>{
        bool alerta=(kind==3||kind==6)&&!text.StartsWith("Cancelado");
        if(alerta)notice.Text=UI.T(text);
        notice.Visible=alerta;
        AjustarMenu();
      };
      reconnectItem=menu.Items.Add("Reconectar ao ChatGPT",null,(o,e)=>{if(!quit&&!busy&&!warming){notice.Visible=false;Preparar(true);}});
      reconnectItem.Name="Reconectar";
      exitItem=new ToolStripMenuItem("Sair",null,(o,e)=>{if(!busy)ExitThread();});
      ConfigurarVersoes();InstalarExtras();
      toggle.Click+=(o,e)=>{
        if(busy||quit)return;
        hint.Clear();notice.Visible=false;
        if(hot.Registered){painel.Limpar();Esquecer();PausarExtras();hot.Pause();keyOK.Reset();paused=true;toggle.Text=UI.F("Retomar {0}",hot.Atual);}
        else Activate();
        UpdateTip();
      };
      menu.Opening+=(o,e)=>{if(!busy)hint.Clear();painel.Recolher();UpdateTip(false);};
      Visual.Menu(menu);
      bandeja=new Bandeja(tray,menu);
      InstalarPreferencias();
      InstalarConta();
      AplicarIdioma();
      ConferirInicio();
      Recursos();
      menu.Items.Insert(1,status);menu.Items.Insert(2,notice);
      menu.Items.AddRange(new ToolStripItem[]{lang,rever,historico,new ToolStripSeparator(),
        preferencias,contaMenu,usoMenu,aprender,diagnostico,sobre,new ToolStripSeparator(),toggle,exitItem});
#if FLUXO
      engine.TestMode="partial";
#else
      tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;
      tray.Text="Traduz • "+hot.Atual;tray.Visible=true;
#endif
      hot.Hit+=Translate;
      hint.Cancelar+=Cancelar;
      guard.Tick+=(o,e)=>Vigiar();
      Activate();Preparar(false);
#if !FLUXO
      AnteciparCatalogo();
#endif
    }
    CancellationTokenSource preCarga;
    async void AnteciparCatalogo(){
      if(quit||!Conta.Conectada||limiteUso||preCarga!=null)return;
      var fonte=preCarga=new CancellationTokenSource();
      try{await Task.Run(()=>Motor.ListarModelos(fonte.Token),fonte.Token);}
      catch(TraduzError ex){ConferirAcessoCatalogo(ex);}
      catch(Exception){ /* Consulta opcional. O próximo pedido pode consultar novamente. */ }
      finally{if(preCarga==fonte)preCarga=null;fonte.Dispose();}
    }
    void ConferirAcessoCatalogo(TraduzError ex){
      // O catálogo também pode ser consultado por um motor temporário.
      if(quit||ex.Status!=401||Conta.Conectada)return;
      startupError="Abra Conta ChatGPT para entrar";
      ready.Reset();UpdateTip();
    }
    void TrocarIdioma(bool novo){
      if(quit||novo==segundo)return;
      if(!Preferencia.Salvar(Preferencia.Arquivo,novo,perfil.Idiomas.PadraoOriginal)){
        Visual.DefinirIdioma(lang,segundo);
        notice.Text=UI.T("Não consegui salvar o idioma.");notice.Visible=true;AjustarMenu();return;
      }
      segundo=novo;
      // O idioma é um argumento de cada pedido. Trocar apenas o destino
      // não invalida conta, catálogo nem o preparo em andamento.
      Visual.DefinirIdioma(lang,segundo);
      UpdateTip();
    }
    void Cancelar(){
      if(quit||!busy||!enviandoCopia&&(selection==null||!selection.Cancel()))return;
      guard.Stop();cancel.Cancel();
      if(warming&&conexao!=null&&etapa=="Conectando…")conexao.Cancel();
      UpdateTip();
      hint.Set(3,"Cancelado. Texto preservado.","");
    }
    void Progresso(string texto){
      if(quit||!busy||cancel.IsCancellationRequested||etapa==texto)return;
      etapa=texto;inicioEtapa=operacao.ElapsedMilliseconds;
      hint.Set(1,texto,"",operacao);
    }
    void Vigiar(){
      if(quit||!busy)return;
      if(enviandoCopia){if(Selecao.Down(27))Cancelar();return;}
      if(selection==null)return;
      if(selection.Gravando){
        guard.Stop();
        // O botão deixa de estar disponível assim que a escrita começa.
        hint.Clear();return;
      }
      if(Selecao.Down(27)||!selection.SameTarget()){Cancelar();return;}
      long ms=operacao.ElapsedMilliseconds;
      if(etapa==null&&ms>=200)Progresso("Lendo seleção…");
      if(etapa=="Lendo seleção…"&&ms>650&&Selecao.KeysDown())Progresso("Solte as teclas");
      if(etapa=="Traduzindo…"&&ms-inicioEtapa>=3200)Progresso(ContaAtual("Aguardando o ChatGPT…"));
    }
    void Activate(){
      paused=false;conflict=!hot.Register();
      if(!conflict){
        toggle.Text=UI.F("Pausar {0}",hot.Atual);keyOK.Set();AtivarExtras();
      }
      else{toggle.Text=UI.F("Tentar ativar {0}",hot.Atual);hint.Set(3,UI.F("{0} já está em uso por outro aplicativo.",hot.Atual),"");}
    }
    void AjustarMenu(){
      if(!quit && menu.Visible){Visual.Reajustar(menu);bandeja.Ajustar();}
    }
    internal static string Estado(bool pausado,bool conflito,bool preparando,bool ocupado,bool cancelado,bool online,string erro){
      if(conflito)return "{atalho} em uso por outro aplicativo";
      if(pausado)return "Atalho pausado";
      if(cancelado)return "Cancelando…";
      if(preparando)return "Preparando o ChatGPT…";
      if(ocupado)return "Traduzindo…";
      return online?"Pronto para traduzir":erro??"Sem conexão com o ChatGPT";
    }
    void UpdateTip(bool ajustar=true){
      if(quit)return;
      bool online=!warming&&!busy&&startupError==null&&engine.ProntoLocal;
      string st=Estado(paused,conflict,warming,busy,cancel!=null&&cancel.IsCancellationRequested,online,startupError);
      status.Text=ContaAtual(UI.T(st));
      if(limiteUso&&!paused&&!conflict&&!busy&&!warming)status.Text=UI.T("Limite do plano atingido");
      Visual.Tray.EstadoNoTopo(menu);
      sobre.Enabled=toggle.Enabled=exitItem.Enabled=!busy&&!configurando;
      rever.Enabled=!busy&&!configurando;
      preferencias.Enabled=!busy&&!configurando&&!warming;
      menu.Items[0].Enabled=preferencias.Enabled;
      lang.Enabled=!configurando&&!busy;
      historico.Enabled=!busy&&!configurando&&!warming;
      contaMenu.Enabled=!busy&&!configurando&&!warming;
      aprender.Enabled=!busy&&!configurando;
      usoMenu.Available=limiteUso;
      usoMenu.Text=UI.T(limiteUso?"Limite atingido · Gerenciar uso":"Gerenciar uso");
      reconnectItem.Available=reconnectItem.Enabled=!online&&!warming&&!busy&&perfil.Valido&&Conta.Conectada&&!engine.ContaMudou;
      var idiomas=perfil.Idiomas;
      string dica=online&&!paused&&!conflict&&!limiteUso?
        idiomas.Principal+" → "+idiomas.Destino(segundo)+" · "+UI.T("Outros")+" → "+idiomas.Principal:status.Text;
      string tip="Traduz  ·  "+(conflict?UI.F("{0} ocupado",hot.Atual):dica.Length>38?UI.T("Confira o menu"):dica)+(hot.Registered?"  ·  "+hot.Atual:"");
      if(online&&!paused&&!conflict&&duracao!=null&&tip.Length+duracao.Length+3<64)tip+=" · "+duracao;
      tip=ContaAtual(tip);tray.Text=tip.Length<=63?tip:"Traduz  ·  "+hot.Atual;
      if(ajustar)AjustarMenu();
    }
    string Describe(Exception e){
      if(e is TraduzError){
        if(((TraduzError)e).LimiteUso)limiteUso=true;
        return ContaAtual(e.Message);
      }
      if(e is TimeoutException)return "Tempo esgotado. Texto preservado.";
      return ContaAtual("Falha na tradução. Confira o ChatGPT.");
    }
    void Preparar(bool reconnect){if(!quit&&!warming)preparo=Warm(reconnect);}
    async Task Warm(bool reconnect){
      if(quit||warming)return;
      if(!Conta.Conectada){startupError="Abra Conta ChatGPT para entrar";ready.Reset();UpdateTip();return;}
      if(engine.ContaMudou){Esquecer();startupError="A conta mudou. Reinicie o Traduz.";ready.Reset();UpdateTip();return;}
      if(!perfil.Valido){startupError=Perfil.AvisoInvalido;ready.Reset();UpdateTip();return;}
      warming=true;reconectarEm=0;startupError=null;ready.Reset();status.Text=UI.T("Preparando o ChatGPT…");UpdateTip();
      var fonte=conexao=new CancellationTokenSource();
      var token=fonte.Token;
      try{
        var modo=perfil;
        await Task.Run(()=>{
          if(reconnect)engine.Stop();
          engine.Configurar(modo.Conta,modo.Modelo,modo.Esforco,modo.Tom);
          engine.Personalizar(modo.Regiao,modo.Contexto,modo.Glossario,modo.Formalidade);
          engine.Prepare(token);
        });
        tentativas=0;
        if(!quit&&!busy)ready.Set();
      }catch(OperationCanceledException){
        if(!quit)startupError="Conexão interrompida. Use {atalho} para retomar.";
      }catch(Exception ex){
        if(!quit){
          if(engine.ContaMudou)Esquecer();
          var falha=ex as TraduzError;
          if(ex is TimeoutException||falha!=null&&falha.Disconnected)AgendarConexao();
          startupError=ex is TimeoutException?"ChatGPT indisponível. Use {atalho} para reconectar.":Describe(ex);
        }
      }finally{
        conexao=null;fonte.Dispose();warming=false;
        if(!quit){
          UpdateTip();
        }
      }
    }
    internal static string Mensagem(Resultado resultado){
      if(resultado==Resultado.Confirmado)return "Traduzido";
      if(resultado==Resultado.Inalterado)return "O texto original continua no campo.";
      return null;
    }
    void Registrar(long ms){
      duracao=Program.Seconds(ms);
      notice.Visible=false;
    }
    void Report(long ms,Resultado resultado){
      if(quit)return;
      var mensagem=Mensagem(resultado);
      if(resultado==Resultado.Inalterado){hint.Set(3,mensagem,"");return;}
      Registrar(ms);
      if(perfil.Discreto&&resultado==Resultado.Confirmado){hint.Clear();return;}
      hint.Set(4,mensagem??"Versões",Program.Seconds(ms));
    }
    void Translate(){
      // A demonstração também é um diálogo de configuração. Ela tem de
      // receber o atalho antes de a guarda geral dispensá-lo.
      if(pratica!=null){if(pratica.ContainsFocus)pratica.Avançar();return;}
      if(configurando){if(gravador!=null)gravador.ReceberAtalho(hot.Atual);return;}
      if(busy&&hint.AguardaConfirmacao){if(!usandoSegundo)hint.Confirmar();return;}
      Executar();
    }
    static bool Transitoria(Exception erro){
      var falha=erro as TraduzError;
      return erro is TimeoutException||falha!=null&&!falha.LimiteUso&&
        (falha.Disconnected||falha.Status==408||falha.Status==502||falha.Status==503||falha.Status==504);
    }
    bool ConferirAposInsercao(Selecao draft,Versoes resultado,string chave){
      if(!engine.Ready){
        Esquecer();
        throw new TraduzError("A conta mudou. Confira a conexão com o ChatGPT.");
      }
      if(draft.SameTarget())return true;
      // O editor pode mudar o título ao salvar. A entrada já foi enviada,
      // mas não é seguro abrir o painel sobre a nova janela nem repetir.
      guard.Stop();
      var revisao=new Versoes(resultado.Original,resultado.Textos[0],resultado.Idioma,false,
        resultado.TomInicial,resultado.Principal,resultado.IdiomaOrigem){
        Contexto=resultado.Contexto,InsercaoParcial=true,Aviso="Inserção não confirmada. Compare os textos antes de enviar."
      };
      Lembrar(revisao,chave);
      hint.Set(3,"Inserção não confirmada. Veja Última tradução no menu.","");
      return false;
    }
    bool usandoSegundo;
    async void Executar(Selecao repetir=null,bool segundoAtalho=false){
      if(quit||configurando||!hot.Registered)return;
      if(!busy&&!Conta.Conectada){AbrirConta();return;}
      if(!busy&&engine.ContaMudou){painel.Limpar();Esquecer();hint.Set(3,"A conta mudou. Reinicie o Traduz.","");return;}
      if(!perfil.Valido){hint.Set(3,Perfil.AvisoInvalido,"");return;}
      if(menu.Visible){bandeja.Fechar();return;}
      if(busy){
        if(selection!=null&&!selection.Gravando&&!cancel.IsCancellationRequested)
          hint.Set(1,"Em andamento. Esc cancela.","",operacao);
        return;
      }
      // Insert em uma tradução em foco não pode apagar a revisão.
      if(painel.Visible&&painel.ContainsFocus)return;
      if(painel.Visible)painel.Recolher();
      hint.Clear();notice.Visible=false;hint.Leitura=false;hint.IdiomaResultado=null;
      bool local=false;
      bool lado=segundo;
      usandoSegundo=segundoAtalho;
      var tecla=segundoAtalho?segundoHot.Atual:hot.Atual;
      Selecao.TeclaAtiva=tecla.Virtual;
      string principal=perfil.Idiomas.Principal,destino=perfil.Idiomas.Destino(segundoAtalho||lado);
      busy=true;ready.Reset();cancel=new CancellationTokenSource();
      var clock=operacao=Stopwatch.StartNew();etapa=null;
      var token=cancel.Token;
      bool restart=false;
      long captura=0,envio=0;
      long? fim=null; // Uma resposta em memória pode chegar no primeiro milissegundo.
      try{
        var draft=repetir??new Selecao();selection=draft;guard.Start();
        var regra=extras.Procurar(draft.Processo);
        if(regra!=null&&!segundoAtalho&&regra.Destino!=principal)destino=regra.Destino;
        string tom=regra==null?perfil.Tom:regra.Tom,contexto=regra==null?perfil.Contexto:regra.Contexto;
        string chave=Modo(principal,destino,regra);
        if(repetir!=null){
          await draft.ValidarParaEnvio();lendo=draft.SomenteLeitura;
        }else lendo=await draft.CapturarAutomatico();
        if(draft.PrecisaConfirmar){
          token.ThrowIfCancellationRequested();
          etapa="Confirmar seleção";
          hint.PedirConfirmacao(draft.Text,tecla.ToString());
          while(hint.AguardaConfirmacao)await Task.Delay(30,token);
          if(!hint.Confirmou){Cancelar();return;}
          var soltar=Stopwatch.StartNew();
          while(Selecao.KeysDown()&&soltar.ElapsedMilliseconds<1900)await Task.Delay(16,token);
          token.ThrowIfCancellationRequested();
          draft.AutorizarPrevia();
          Progresso("Conferindo seleção…");
          await draft.ValidarParaEnvio();
        }
        captura=clock.ElapsedMilliseconds;
        token.ThrowIfCancellationRequested();
        if(!warming&&(!engine.ProntoLocal||startupError!=null))Preparar(true);
        UpdateTip();
        while(Selecao.KeysDown()&&clock.ElapsedMilliseconds<2300)await Task.Delay(18,token);
        token.ThrowIfCancellationRequested();
        if(Selecao.KeysDown())throw new TraduzError("Solte o atalho e tente de novo.");
        hint.Leitura=lendo;
        if(warming){
          Progresso("Conectando…");
          var esperando=preparo;
          if(await Task.WhenAny(esperando,Task.Delay(10000,token))!=esperando){
            token.ThrowIfCancellationRequested();
            if(conexao!=null)conexao.Cancel();
            throw new TraduzError(ContaAtual("O ChatGPT está demorando para conectar."));
          }
          await esperando;
        }
        token.ThrowIfCancellationRequested();
        if(!engine.ProntoLocal||startupError!=null)throw new TraduzError(ContaAtual(UI.T(startupError??"ChatGPT indisponível. Confira a conexão.")));
        if(!draft.SameTarget()||Selecao.Down(27))throw new TraduzError("Cancelado. Texto preservado.");
        string translated,idioma,aviso;
        var anterior=perfil.Historico?recentes.Buscar(chave,draft.Text):null;
        envio=clock.ElapsedMilliseconds;
        try {
          // Não piscar o progresso a cada uso do histórico local.
          if(anterior==null)Progresso("Traduzindo…");
          if(anterior!=null){
            await draft.ValidarParaEnvio();
            await Task.Run(()=>engine.ConferirConta(token));
            token.ThrowIfCancellationRequested();
            if(recentes.Buscar(chave,draft.Text)!=anterior)
              throw new TraduzError("A tradução expirou. Tente novamente.");
            local=true;
            translated=anterior.Lista.Textos[0];idioma=anterior.Lista.Idioma;aviso=null;
          }else{
            if(limiteUso)throw new TraduzError("Limite atingido. Abra Gerenciar uso no menu.");
            Action conferir=()=>draft.ValidarParaEnvio().GetAwaiter().GetResult();
            AplicarEstilo(tom,contexto);
            var parcial=lendo?Parciais(cancel,draft):null;
            translated=await Task.Run(()=>engine.Translate(draft.Text,token,principal,destino,conferir,parcial));
            painel.LimparProgresso();
            idioma=engine.IdiomaResultado;aviso=engine.MotivoRevisao;
          }
        }
        catch(Exception erro){
          // Falhas locais, cancelamento e limite de uso não exigem reconexão.
          restart=!token.IsCancellationRequested&&Transitoria(erro);
          throw;
        }
        if(quit||token.IsCancellationRequested)return;
        lendo=draft.SomenteLeitura;
        hint.Leitura=lendo;
        if(!local)limiteUso=false;
        long finished=clock.ElapsedMilliseconds;
        fim=finished;
        if(!draft.SameTarget())throw new TraduzError("Cancelado. Texto preservado.");
        hint.IdiomaResultado=idioma;
        var resultado=local?anterior.Lista.Reutilizar():
          new Versoes(draft.Text,translated,idioma,false,tom,principal,engine.IdiomaOrigem){Aviso=aviso,Contexto=contexto};
        // Translate valida e prepara o motor internamente. Nada a reabrir aqui.
        if(lendo||aviso!=null){
          LerResultado(resultado,chave,finished,aviso!=null);return;
        }
        if(String.Equals(translated.Trim(),draft.Text.Trim(),StringComparison.Ordinal)){
          Lembrar(resultado,chave);
          hint.Set(4,"Sem alteração",Program.Seconds(finished));return;
        }
        if(extras.Revisar){
          etapa="Confirmar seleção";
          if(!hint.PedirRevisao(translated,tecla.ToString())){
            LerResultado(resultado,chave,finished,true);return;
          }
          while(hint.AguardaConfirmacao)await Task.Delay(30,token);
          if(!hint.Confirmou){Cancelar();return;}
          var soltar=Stopwatch.StartNew();
          while(Selecao.KeysDown()&&soltar.ElapsedMilliseconds<1900)await Task.Delay(16,token);
          token.ThrowIfCancellationRequested();
          if(Selecao.KeysDown())throw new TraduzError("Solte o atalho e tente de novo.");
          Progresso("Conferindo seleção…");
          await draft.ValidarParaEnvio();
          if(draft.SomenteLeitura){LerResultado(resultado,chave,finished,true);return;}
        }
        try{
          await draft.Exchange(translated,clock,()=>{
            token.ThrowIfCancellationRequested();
            if(!engine.Ready)throw new TraduzError("A conta mudou. Confira a conexão com o ChatGPT.");
          },Conta.ProtegerInsercao);
        }
        catch(TraduzError){
          if(!quit&&draft.InsercaoParcial){
            if(!ConferirAposInsercao(draft,resultado,chave))return;
            resultado=new Versoes(draft.Text,translated,idioma,false,tom,principal,resultado.IdiomaOrigem){Contexto=contexto};
            resultado.InsercaoParcial=true;
            resultado.Aviso="Inserção parcial. Compare os textos antes de enviar.";
            LerResultado(resultado,chave,finished);return;
          }
          if(quit||token.IsCancellationRequested||!draft.OferecerLeitura||draft.Gravando||
             !engine.Ready||!draft.SameTarget()||Selecao.Down(27)||Selecao.KeysDown())throw;
          LerResultado(resultado,chave,finished,true);return;
        }
        if(quit||token.IsCancellationRequested)return;
        if(!ConferirAposInsercao(draft,resultado,chave))return;
        if(draft.ResultadoFinal==Resultado.Truncado){
          resultado=new Versoes(draft.Text,translated,idioma,false,tom,principal,resultado.IdiomaOrigem){Contexto=contexto,InsercaoParcial=true};
          resultado.Aviso="O editor cortou o texto. Revise antes de enviar.";
          LerResultado(resultado,chave,finished);return;
        }
        if(draft.ResultadoFinal==Resultado.Inalterado&&!Selecao.Down(27)){
          // O controle manteve o original em várias leituras. Não tente escrever de novo.
          LerResultado(resultado,chave,draft.PasteMs,true);return;
        }
        Lembrar(resultado,chave);
        Report(clock.ElapsedMilliseconds,draft.ResultadoFinal);
        OferecerVolta(draft,resultado);
      }catch(Exception ex){
        fim=null;
        if(!quit&&!token.IsCancellationRequested){
          medidas.Falhas++;
          if(engine.ContaMudou)Esquecer();
          var anterior=selection;
          if(Transitoria(ex)&&anterior!=null&&!anterior.Recuperada&&anterior.Text!=null&&!anterior.Gravando&&anterior.SameTarget()){
            var ativo=perfil;
            hint.OferecerNovaTentativa(ex is TimeoutException?"Tempo esgotado":"Conexão interrompida",()=>{
              hint.Clear();
              if(ativo!=perfil||lado!=segundo||!anterior.SameTarget()||engine.ContaMudou){
                hint.Set(3,"Selecione o trecho novamente.","");return;
              }
              Executar(anterior,segundoAtalho);
            });
          }else hint.Set(3,Describe(ex),"");
        }
      }
      finally{
        if(token.IsCancellationRequested)medidas.Canceladas++;
        else if(fim.HasValue)medidas.Medir(captura,envio,fim.Value,clock.ElapsedMilliseconds,local,engine.CatalogoMs,engine.FirstTextMs);
        Selecao.TeclaAtiva=hot.Atual.Virtual;
        if(!quit)painel.LimparProgresso();
        usandoSegundo=false;busy=false;selection=null;etapa=null;operacao=null;
        cancel.Dispose();cancel=null;
        if(!quit){
          guard.Stop();
          FinalizarPedido(restart);
        }
      }
    }
    void FinalizarPedido(bool reiniciar){
      if(!warming&&(reiniciar||(!engine.ProntoLocal&&startupError==null))){
        Preparar(reiniciar);
        return;
      }
      if(!warming&&engine.ProntoLocal&&startupError==null)ready.Set();
      UpdateTip();
    }
    protected override void ExitThreadCore(){
      if(quit)return;quit=true;
      if(preCarga!=null)preCarga.Cancel();
      if(conexao!=null)conexao.Cancel();
      if(selection==null&&cancel!=null)cancel.Cancel();
      validade.Stop();validade.Dispose();versoes=null;
      manutencao.Stop();manutencao.Dispose();recentes.Limpar();
      if(selection!=null && selection.Cancel() && cancel!=null)cancel.Cancel();
      guard.Stop();segundoHot.Dispose();copiaHot.Dispose();hot.Dispose();keyOK.Reset();ready.Reset();tray.Visible=false;
      bandeja.Dispose();engine.Dispose();painel.Dispose();hint.Dispose();menu.Dispose();tray.Dispose();guard.Dispose();ready.Dispose();keyOK.Dispose();
      base.ExitThreadCore();
    }
  }
}
