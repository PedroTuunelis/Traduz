#if TEST && MOTOR_TEST && FLUXO
using System;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;

namespace Traduz {
  internal sealed partial class Selecao {
    internal static void SimularCopia(string caso){
      Simular(false);CopiaRecente.caso=caso;CopiaRecente.envios=CopiaRecente.fechou=0;
      Campo.Simular=()=>new Campo{Id="copia",SolicitaCopia=true};
    }
    internal static void SimularGrupo(string caso,string texto){
      SimularCopia(caso);
      Campo.Simular=()=>new Campo{Id="editor",SolicitaCopia=true,Trecho=texto,Valor=texto,Inicio=0};
    }
    internal static int CopiasSolicitadas {get{return CopiaRecente.envios;}}
    internal static int Colagens{get{return pasteCount;}}
    internal static bool IgnorarEscrita{set{ignore=value;}}
    internal static string Valor{get{return f.Valor;}}
    internal static void CampoAtual(string valor){
      Simular(false);f.Valor=f.Trecho=valor;
    }
    internal static void Simular(bool ler){
      CopiaRecente.caso=null;
      estilo=ler?0:0x40000000;
      string original=ler?"¡Hola!":"Oi";
      f=new Campo{Id="abc",Editavel=!ler,Valor=original,Trecho=original,Inicio=0};
      Campo.Simular=()=>new Campo{Id="abc",Editavel=!ler,Valor=f.Valor,Inicio=0,Trecho=f.Trecho};
    }
  }
  sealed partial class TraduzApp {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    void Exigir(bool ok,string caso){if(!ok)throw new Exception(caso+" "+status.Text+" "+hint.Text);Console.WriteLine("OK "+caso);}
    async System.Threading.Tasks.Task Aguardar(Func<bool> pronto,[System.Runtime.CompilerServices.CallerLineNumber] int linha=0){
      var sw=Stopwatch.StartNew();
      do{await System.Threading.Tasks.Task.Delay(10);}while(!pronto()&&sw.ElapsedMilliseconds<3400);
      if(!pronto())throw new Exception("Tempo de espera na linha "+linha+" de Fluxo.cs. "+status.Text+(hint.Visible?" "+hint.Text:""));
    }
    void Clicar(string nome){
      foreach(Control c in painel.Controls)if(c.Visible&&c.Enabled&&c.Text==nome){
        IntPtr meio=(IntPtr)(c.Width/2|((c.Height/2)<<16));
        SendMessage(c.Handle,0x201,(IntPtr)1,meio);
        SendMessage(c.Handle,0x202,IntPtr.Zero,meio);return;
      }
      throw new Exception("Botão ausente "+nome);
    }
    void TentarNovamente(){
      var r=hint.BotaoRepetir;
      if(!hint.Visible||r.IsEmpty)throw new Exception("Nova tentativa indisponível "+hint.Text);
      var p=(IntPtr)((r.Left+r.Width/2)|((r.Top+r.Height/2)<<16));
      SendMessage(hint.Handle,0x201,(IntPtr)1,p);
      SendMessage(hint.Handle,0x202,IntPtr.Zero,p);
    }
    async System.Threading.Tasks.Task TestarIdiomas(){
      var anterior=perfil;
      bool lado=segundo;
      string modo=engine.TestMode;
      string arquivo=Preferencia.Arquivo+".teste-idiomas";
      try{
        var personalizados=new Perfil(historico:true,idiomas:new Linguas("FR","JA","DE"));
        Exigir(personalizados.Salvar(arquivo),"salva os três idiomas em um perfil");
        var salvo=Perfil.Ler(arquivo);
        Exigir(salvo.Valido&&salvo.Idiomas.Principal=="FR"&&salvo.Idiomas.Destino(false)=="JA"&&
          salvo.Idiomas.Destino(true)=="DE","restaura o principal e os dois secundários");
        foreach(string indevido in new[]{"FR|FR|DE","ZZ|JA|DE","FR|JA|JA","PT|JA","FR|JA|en"}){
          System.IO.File.WriteAllText(arquivo,"v3|ChatGPT|gpt-6.2-sol|low|Natural|Neutro|Geral|00000||"+indevido);
          Exigir(!Perfil.Ler(arquivo).Valido,"perfil com idiomas inválidos bloqueado "+indevido);
        }
        engine.TestMode="directions";
        painel.Limpar();Esquecer();perfil=salvo;AtualizarPerfil();TrocarIdioma(false);
        int escritas=Selecao.Colagens;
        Selecao.CampoAtual("Bonjour!");Translate();await Aguardar(()=>!busy);
        Exigir(Selecao.Valor=="こんにちは！"&&Selecao.Colagens==escritas+1&&versoes.Principal=="FR"&&
          versoes.Idioma=="JA","rascunho no principal usa o primeiro secundário");
        TrocarIdioma(true);
        Exigir(Preferencia.Ler(Preferencia.Arquivo),"posição do segundo destino persistida");
        Selecao.CampoAtual("Bonjour!");Translate();await Aguardar(()=>!busy);
        Exigir(Selecao.Valor=="Hallo!"&&Selecao.Colagens==escritas+2&&versoes.Idioma=="DE"&&recentes.Todos().Length==2,
          "mesmo rascunho usa o segundo secundário sem reaproveitar o primeiro");
        Selecao.Simular(true);Translate();await Aguardar(()=>!busy);
        Exigir(painel.Conteudo=="Bonjour!"&&versoes.Idioma=="FR"&&Selecao.Colagens==escritas+2,
          "mensagem em idioma alheio ao trio volta ao principal sem escrita");
        painel.Limpar();TrocarIdioma(false);
        int chamadas=MotorTest.Pedidos;
        Selecao.CampoAtual("Bonjour!");
        Campo.Simular=()=>new Campo{Id="abc",Editavel=false,Valor="Bonjour!",Trecho="Bonjour!",Inicio=0};
        Translate();await Aguardar(()=>!busy);
        Exigir(painel.Conteudo=="こんにちは！"&&versoes.Principal=="FR"&&MotorTest.Pedidos==chamadas,
          "histórico conserva o par de idiomas por versão");
        Clicar("Conferir em francês");await Aguardar(()=>!busy);
        Exigir(versoes.Conferencias.ContainsKey(0)&&versoes.Conferencias[0]=="Bonjour!"&&
          painel.Conteudo=="こんにちは！","conferência usa o principal do par correto");
        painel.Limpar();
        perfil=new Perfil(historico:true,idiomas:new Linguas("IT","JA","DE"));
        AtualizarPerfil();PerfilAlterado(salvo);
        Selecao.CampoAtual("Bonjour!");Translate();await Aguardar(()=>!busy);
        Exigir(Selecao.Valor=="Ciao!"&&versoes.Idioma=="IT"&&recentes.Buscar("it-ja","Bonjour!")!=null,
          "mudar só o principal não reutiliza uma tradução inválida");
      }finally{
        painel.Limpar();Esquecer();perfil=anterior;AtualizarPerfil();TrocarIdioma(lado);engine.TestMode=modo;
        System.IO.File.Delete(arquivo);
      }
    }
    async System.Threading.Tasks.Task Testar(){
      await Aguardar(()=>ready.WaitOne(0));
      int chamadasPratica=MotorTest.Pedidos;
      int etapaPratica=-1;
      using(var acionar=new System.Windows.Forms.Timer{Interval=65}){
        acionar.Tick+=(s,e)=>{
          if(pratica==null||!pratica.Visible)return;
          acionar.Stop();
          try{
            SendMessage(hot.Handle,0x0312,(IntPtr)3911,(IntPtr)((int)Keys.Insert<<16));
            etapaPratica=pratica.Etapa;
          }finally{pratica.Close();}
        };
        acionar.Start();MostrarPratica();
      }
      Exigir(etapaPratica==1&&MotorTest.Pedidos==chamadasPratica&&!busy,"Insert real da janela de atalho roteado à prática local");
      Selecao.Simular(false);Translate();
      await Aguardar(()=>busy&&hint.Visible&&etapa=="Traduzindo…");
      var r=hint.BotaoCancelar;
      var xy=(IntPtr)((r.Left+r.Width/2)|((r.Top+r.Height/2)<<16));
      engine.TestMode="directions";
      var sw=Stopwatch.StartNew();
      SendMessage(hint.Handle,0x201,(IntPtr)1,xy);
      SendMessage(hint.Handle,0x202,IntPtr.Zero,xy);
      await Aguardar(()=>!busy);
      Exigir(sw.ElapsedMilliseconds<1700 && Selecao.Colagens==0 && Selecao.Valor=="Oi" && hint.Text.Contains("Cancelado"),"botão cancela tradução bloqueada sem inserir");
      await Aguardar(()=>ready.WaitOne(0));
      Exigir(engine.Started==1&&engine.Ready,"cancelamento mantém a conexão utilizável sem reinício");
      Translate();Translate();await Aguardar(()=>!busy);
      Exigir(Selecao.Colagens==1 && Selecao.Valor=="¡Hola!" && !painel.Visible,"rascunho após cancelar sem colagem duplicada");
      Selecao.Simular(true);Translate();await Aguardar(()=>!busy);
      Exigir(Selecao.Colagens==1 && Selecao.Valor=="¡Hola!" && painel.Visible && !painel.InvokeRequired &&
        painel.Conteudo=="Olá!","mensagem recebida em português com original preservado");
      for(int i=0;i<10;i++){
        painel.Limpar();
        Selecao.Simular(true);
        SendMessage(hot.Handle,0x0312,(IntPtr)3911,(IntPtr)((int)Keys.Insert<<16));
        await Aguardar(()=>!busy);
        if(!painel.Visible||painel.Conteudo!="Olá!"||Selecao.Colagens!=1||Selecao.Valor!="¡Hola!")
          throw new Exception("Falha na leitura consecutiva "+i+" "+hint.Text);
      }
      Exigir(true,"10 acionamentos de Insert por WM_HOTKEY até o painel sem escrita");
      painel.Limpar();TrocarIdioma(true);await Aguardar(()=>ready.WaitOne(0));
      Exigir(segundo&&Preferencia.Ler(Preferencia.Arquivo),"salva inglês");
      Selecao.Simular(false);Translate();await Aguardar(()=>!busy);
      Exigir(Selecao.Colagens==2&&Selecao.Valor=="Hi!"&&engine.IdiomaResultado=="EN","português para inglês após troca");
      Selecao.Simular(true);Translate();await Aguardar(()=>!busy);
      Exigir(painel.Conteudo=="Olá!"&&engine.IdiomaResultado=="PT"&&Selecao.Colagens==2,"espanhol continua para português");
      painel.Limpar();TrocarIdioma(false);await Aguardar(()=>ready.WaitOne(0));
      Exigir(!segundo&&!Preferencia.Ler(Preferencia.Arquivo),"salva espanhol");
      Selecao.Simular(false);Selecao.IgnorarEscrita=true;Translate();await Aguardar(()=>!busy);
      Exigir(Selecao.Valor=="Oi"&&Selecao.Colagens==3&&painel.Visible&&painel.Conteudo=="¡Hola!",
        "campo ignorou a escrita, oferece cópia sem repetir a inserção");
      Selecao.IgnorarEscrita=false;painel.Limpar();
      Selecao.Simular(false);int consultas=0;
      Campo.Simular=()=>new Campo{Id="abc",Editavel=++consultas==1,Valor="Oi",Trecho="Oi",Inicio=0};
      Translate();await Aguardar(()=>!busy);
      Exigir(Selecao.Colagens==3&&painel.Visible&&painel.Conteudo=="¡Hola!",
        "sem confirmação de edição mostra a tradução sem colar");
      Clicar("Ajustes");Clicar("Informal");await Aguardar(()=>!busy);
      Exigir(versoes.Textos.Count==2&&painel.Conteudo=="¡Buenas!"&&Selecao.Colagens==3,"variação sem escrita");
      painel.Recolher();
      Exigir(painel.Recolhida&&painel.Visible&&painel.Conteudo=="¡Buenas!","clique externo preserva a escolha");
      Clicar("Retomar");
      Exigir(!painel.Recolhida&&painel.Conteudo=="¡Buenas!","retomar com o mesmo texto");
      Clicar("Inicial");Exigir(painel.Conteudo=="¡Hola!","volta à primeira");
      Clicar("Informal");Exigir(!busy&&painel.Conteudo=="¡Buenas!","reutiliza tom sem chamada");
      Clicar("Outra versão");await Aguardar(()=>!busy);
      Exigir(versoes.Textos.Count==2&&painel.Conteudo=="¡Buenas!","repetição rejeitada sem perder versões");
      painel.Limpar();
      Exigir(rever.Available,"última tradução disponível ao fechar");
      Reabrir(null,false);await Aguardar(()=>!busy);Exigir(painel.Conteudo=="¡Buenas!","reabrir com versão selecionada");
      SendMessage(painel.Handle,0x10,IntPtr.Zero,IntPtr.Zero);
      Exigir(!painel.IsDisposed&&!painel.Visible&&painel.Conteudo==null,"fechar sem descartar painel");
      Selecao.Simular(false);Translate();await Aguardar(()=>!busy);
      Exigir(versoes.Textos.Count==1,"novo rascunho com tradução automática");
      Reabrir(null,true);await Aguardar(()=>!busy);await System.Threading.Tasks.Task.Delay(380);
      Clicar("Profissional");await Aguardar(()=>!busy);
      Exigir(Selecao.Valor=="¡Hola!"&&painel.Conteudo=="¡Buenas!","ajustar só altera prévia");
      foreach(Control c in painel.Controls)if(c.Text=="Colar"||c.Text=="No campo")throw new Exception("Ação de colagem ainda presente");
      Exigir(Selecao.Colagens==4&&painel.Visible&&Selecao.Valor=="¡Hola!","versões sem colagem direta");
      Clicar("Inicial");Exigir(painel.Conteudo=="¡Hola!"&&Selecao.Colagens==4,"ver inicial preserva o rascunho");
      Clicar("Direto");Clicar("Cancelar");await Aguardar(()=>!busy);
      Exigir(versoes.Textos.Count==2&&painel.Visible&&!painel.Esperando,"cancelar preserva versões");
      for(int i=0;i<5;i++)versoes.Adicionar("Alternativa","Texto "+i);
      painel.Atualizar();Clicar("Próxima");
      Exigir(versoes.Atual==0&&painel.Conteudo=="¡Hola!","última volta à inicial");
      Clicar("Anterior");Exigir(versoes.Atual==6&&painel.Conteudo=="Texto 4","inicial volta à última");
      painel.Escolher(1);
      painel.Recolher();Clicar("Retomar");
      Exigir(Selecao.Colagens==4&&painel.Visible&&painel.Conteudo=="¡Buenas!","retomar versões não insere texto");
      Selecao.CampoAtual("texto que editei depois");painel.Escolher(0);
      Exigir(Selecao.Colagens==4&&Selecao.Valor=="texto que editei depois","preserva edição posterior");
      painel.Limpar();
      Reabrir(null,false);await Aguardar(()=>!busy);
      painel.Limpar();
      await Aguardar(()=>!warming);
      using(var agir=new System.Windows.Forms.Timer{Interval=80}){
        agir.Tick+=(s,e)=>{
          Opcoes op=null;
          foreach(Form f in Application.OpenForms)if(f is Opcoes)op=(Opcoes)f;
          if(op==null||!op.Visible)return;
          agir.Stop();
          if(op.AcceptButton==null||((Control)op.AcceptButton).Enabled)throw new Exception("O gravador não abriu pelo atalho.");
          Translate();
          if(!((Control)op.AcceptButton).Enabled||op.AtalhoEscolhido.Virtual!=45)throw new Exception("Insert não retornou ao gravador.");
          op.GravarAtalho();
          Message tecla=Message.Create(op.Handle,0x100,(IntPtr)Keys.Y,IntPtr.Zero);
          typeof(Opcoes).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
            .Invoke(op,new object[]{tecla,Keys.Control|Keys.Shift|Keys.Y});
          foreach(Control grupo in op.Controls)foreach(Control botao in grupo.Controls)
            if(botao is RadioButton&&botao.Text=="Informal")((RadioButton)botao).PerformClick();
          op.AcceptButton.PerformClick();
        };
        agir.Start();menu.Items[0].PerformClick();
        await Aguardar(()=>!configurando&&perfil.Tom=="Informal");
      }
      Exigir(Perfil.Ler(Perfil.Caminho).Tom=="Informal"&&preferencias.Tag.ToString()=="Informal","tom salvo e exibido no menu");
      Exigir(hot.Registered&&hot.Atual.Virtual==89&&Selecao.TeclaAtiva==89&&
        menu.Items[0].Text.Contains("Ctrl + Shift + Y"),"tecla gravada pelo menu e escuta atualizada");
      System.IO.File.Delete(Preferencia.Arquivo+".atalho");
      await Aguardar(()=>!warming);
      Selecao.Simular(false);Translate();await Aguardar(()=>!busy);
      Exigir(versoes!=null&&versoes.TomInicial=="Informal"&&Selecao.Valor=="¡Hola!",
        "próxima tradução usa o tom salvo");
      System.IO.File.Delete(Perfil.Caminho);
      painel.Limpar();
      await Aguardar(()=>!warming);
      perfil=new Perfil(historico:true,discreto:true);
      TrocarIdioma(true);await Aguardar(()=>!warming);
      int anteriores=Selecao.Colagens;
      Selecao.Simular(false);Translate();await Aguardar(()=>!busy);
      Exigir(Selecao.Valor=="Hi!"&&Selecao.Colagens==anteriores+1&&!hint.Visible,
        "inglês via seletor com modo discreto");
      TrocarIdioma(false);await Aguardar(()=>!warming);
      Selecao.Simular(true);Translate();await Aguardar(()=>!busy);
      painel.Limpar();Selecao.Simular(true);Translate();await Aguardar(()=>!busy);
      Exigir(medidas.Acertos==1&&painel.Conteudo=="Olá!"&&recentes.Todos().Length==2,
        "reutiliza a tradução inicial da mesma conta");
      versoes.Adicionar("Informal","Oi, amigo!");
      painel.Limpar();await Aguardar(()=>!warming);
      menu.Show(new System.Drawing.Point(40,40));
      Exigir(historico.Available&&historico.Enabled&&historico.DropDownItems.Count==4&&
        !historico.DropDownItems[0].Text.Contains("Hola")&&diagnostico.HasDropDownItems,"menu sem textos privados");
      historico.ShowDropDown();
      historico.DropDownItems[0].PerformClick();
      await Aguardar(()=>!busy&&painel.Visible&&!menu.Visible);
      Exigir(painel.Conteudo=="Oi, amigo!","ajuste após cache permanece no histórico");
      painel.Limpar();Selecao.Simular(false);
      Campo.Simular=()=>new Campo{Id="abc",Editavel=false,Valor="Oi",Trecho="Oi",Inicio=0};
      Translate();await Aguardar(()=>!busy);
      Exigir(painel.Conteudo=="¡Hola!","espanhol sob demanda");
      Variar("reversa");await Aguardar(()=>!busy);
      Exigir(versoes.Conferencias.ContainsKey(0)&&versoes.Conferencias[0]=="Olá!"&&painel.Conteudo=="¡Hola!",
        "conferir em português preserva a versão selecionada");
      Clicar("Ocultar conferência");Clicar("Ajustes");Clicar("Corrigir original");await Aguardar(()=>!busy);
      Exigir(versoes.OriginalCorrigido!=null&&painel.Visible&&Selecao.Colagens==anteriores+1,"correção de mensagem só aparece no painel");
      painel.Limpar();Selecao.CampoAtual("Oi 781");Translate();await Aguardar(()=>!busy);
      Exigir(Selecao.Valor=="Oi 781"&&painel.Visible&&versoes.Aviso!=null&&recentes.Buscar("pt-es","Oi 781")==null,
        "número removido impede substituição automática e cache");
      painel.Limpar();
      Esquecer();Exigir(!rever.Available&&versoes==null,"descarta versões");
      toggle.PerformClick();
      Exigir(paused&&!hot.Registered&&!painel.Visible,"pausar");
      toggle.PerformClick();
      Exigir(!paused&&hot.Registered,"retomar");
      await Aguardar(()=>!warming);
      engine.TestMode="limite";
      int insercoes=Selecao.Colagens;
      Selecao.Simular(false);Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(limiteUso&&usoMenu.Available&&usoMenu.Text.Contains("Gerenciar uso")&&
        insercoes==Selecao.Colagens&&Selecao.Valor=="Oi","limite oferece gerenciar uso sem inserir");
      engine.TestMode="directions";
      Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(insercoes==Selecao.Colagens&&limiteUso,"não repete pedidos com limite atingido");
      usoMenu.PerformClick();Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.Colagens==insercoes+1&&!limiteUso,"retoma após ação explícita");
      engine.LimparConta();Preparar(false);await Aguardar(()=>!warming);
      Esquecer();Selecao.Simular(false);
      int antes=MotorTest.Pedidos,conexoesAntes=engine.Started;
      MotorTest.DuranteCatalogo=()=>Selecao.CampoAtual("Nova seleção no mesmo editor");
      try{Translate();await Aguardar(()=>!busy&&!warming);}
      finally{MotorTest.DuranteCatalogo=null;}
      Exigir(MotorTest.Pedidos==antes&&Selecao.Valor=="Nova seleção no mesmo editor",
        "mudança durante a consulta do catálogo bloqueia envio e inserção");
      Exigir(engine.Started==conexoesAntes&&hint.BotaoRepetir.IsEmpty,
        "mudança local dispensa reconexão e repetição");
      Esquecer();painel.Limpar();Selecao.Simular(false);
      int gravacoes=Selecao.Colagens;Selecao.EventosAceitos=3;
      Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.Colagens==gravacoes+1&&painel.Visible&&versoes.InsercaoParcial&&
        versoes.Original=="Oi"&&painel.Conteudo=="¡Hola!","inserção parcial mantém os dois textos sem repetir");
      menu.Show(new System.Drawing.Point(40,40));bandeja.Fechar();
      Exigir(painel.Visible&&painel.Recolhida&&versoes.Original=="Oi","abrir e fechar o menu recolhe o resultado sem perder o original");
      painel.Limpar();Esquecer();Selecao.Simular(false);engine.TestMode="interrompida";
      int pedidos=MotorTest.Pedidos;
      Translate();await Aguardar(()=>!busy&&!warming);
      await System.Threading.Tasks.Task.Delay(SystemInformation.DoubleClickTime+30);
      Exigir(MotorTest.Pedidos==pedidos+1&&Selecao.Colagens==gravacoes+1,"interrupção sem segundo envio automático");
      Selecao.CampoAtual("Outro trecho");engine.TestMode="directions";
      TentarNovamente();await Aguardar(()=>!busy&&!warming);
      Exigir(MotorTest.Pedidos==pedidos+1&&Selecao.Valor=="Outro trecho","repetição bloqueada se a seleção mudou");
      Selecao.Simular(false);engine.TestMode="interrompida";Translate();
      await Aguardar(()=>!busy&&!warming);
      await System.Threading.Tasks.Task.Delay(SystemInformation.DoubleClickTime+30);
      engine.TestMode="directions";TentarNovamente();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.Colagens==gravacoes+2&&MotorTest.Pedidos==pedidos+3&&Selecao.Valor=="¡Hola!",
        "nova tentativa explícita produz uma substituição");
      Exigir(versoes.Original=="Oi"&&versoes.Textos[0]=="¡Hola!","original disponível para consulta após substituir");
      painel.Limpar();Esquecer();
      int antesCopia=MotorTest.Pedidos,escritas=Selecao.Colagens;
      Selecao.SimularCopia("concorrente");Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.CopiasSolicitadas==1&&MotorTest.Pedidos==antesCopia&&!painel.Visible&&
        Selecao.Colagens==escritas,"cópia concorrente não é enviada nem inserida");
      Selecao.SimularCopia("válida");Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.CopiasSolicitadas==1&&MotorTest.Pedidos==antesCopia+1&&painel.Visible&&
        versoes.Original=="Mensagem 👋"&&painel.Conteudo=="Olá!"&&Selecao.Colagens==escritas&&
        Selecao.Valor=="Oi","cópia nova traduzida uma vez e apenas no painel");
      painel.Limpar();Esquecer();
      Selecao.SimularGrupo("válida","Oi");Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.CopiasSolicitadas==1&&MotorTest.Pedidos==antesCopia+1&&!painel.Visible,
        "cópia divergente do editor nunca chega ao motor");
      Selecao.SimularGrupo("válida","Mensagem 👋");Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.CopiasSolicitadas==1&&MotorTest.Pedidos==antesCopia+2&&painel.Visible&&
        painel.Conteudo=="Olá!"&&Selecao.Colagens==escritas,"grupo externo só com cópia nova idêntica");
      painel.Limpar();Esquecer();
      foreach(var escala in new[]{1f,1.25f,1.5f,2f}){
        string frase="“Você consegue revisar essa demanda até amanhã?”";
        var tamanho=Aviso.Measure(escala,frase,true,(int)(425*escala));
        using(var tela=new System.Drawing.Bitmap(tamanho.Width,tamanho.Height))
        using(var desenho=System.Drawing.Graphics.FromImage(tela)){
          Aviso.Draw(desenho,tamanho,escala,Visual.Theme.Current(),7,frase,"Insert",0);
          Exigir(tamanho.Width<=425*escala&&tamanho.Height>=72*escala&&tamanho.Height<200*escala&&
            tela.GetPixel(tamanho.Width/2,tamanho.Height/2).A>0,"confirmação renderizada "+escala);
        }
      }
      foreach(string caso in new[]{"cancelar","mudança","atalho","botão"}){
        int pedidosAntes=MotorTest.Pedidos;
        Selecao.SimularGrupo(caso=="botão"?"irrecuperável":"ocupada","Oi");
        Translate();await Aguardar(()=>hint.AguardaConfirmacao);
        var botao=hint.BotaoConfirmar;
        Exigir(busy&&!botao.IsEmpty&&hint.ClientRectangle.Contains(botao)&&!hint.Text.Contains("Oi")&&
          Selecao.CopiasSolicitadas==0&&MotorTest.Pedidos==pedidosAntes,"confirmação local sem envio "+caso);
        if(caso=="cancelar")Cancelar();
        else if(caso=="botão"){
          await System.Threading.Tasks.Task.Delay(SystemInformation.DoubleClickTime+30);
          var ponto=(IntPtr)((botao.Left+botao.Width/2)|((botao.Top+botao.Height/2)<<16));
          SendMessage(hint.Handle,0x201,(IntPtr)1,ponto);
          SendMessage(hint.Handle,0x202,IntPtr.Zero,ponto);
        }else{
          if(caso=="mudança")Selecao.SimularGrupo("ocupada","outra");
          Translate();
        }
        await Aguardar(()=>!busy&&!warming);
        bool aceitou=caso=="atalho"||caso=="botão";
        Exigir(MotorTest.Pedidos==pedidosAntes+(aceitou?1:0)&&Selecao.Colagens==escritas&&
          painel.Visible==aceitou&&(!aceitou||painel.Conteudo=="¡Hola!"),"confirmação sem escrita "+caso);
        painel.Limpar();Esquecer();
      }
      await TestarIdiomas();
      Selecao.Simular(true);Translate();await Aguardar(()=>!busy);
      var revisao=versoes;painel.Recolher();
      using(var editorIsolado=new Form()){
        // A ativação de uma janela pode ser recusada no desktop isolado do CI.
        // Transfira o foco entre controles da própria thread e confirme quem o recebeu.
        var campoEditor=new TextBox();
        editorIsolado.Controls.Add(campoEditor);
        editorIsolado.Show();
        campoEditor.Focus();
        await Aguardar(()=>campoEditor.Focused&&!painel.ContainsFocus);
        Selecao.SimularGrupo("válida","Oi");Translate();await Aguardar(()=>!busy);
        Exigir(painel.Recolhida&&versoes==revisao&&painel.Conteudo=="Olá!","falha de captura mantém a revisão anterior");
        Selecao.Simular(false);Translate();await Aguardar(()=>!busy);
        Exigir(!painel.Visible&&painel.Conteudo==null&&versoes!=revisao&&versoes.Original=="Oi",
          "novo rascunho não deixa Retomar ligado ao conjunto antigo");
        Reabrir(null,false);await Aguardar(()=>!busy);
        Exigir(painel.Conteudo=="¡Hola!"&&versoes.Original=="Oi","reabre somente a tradução correspondente ao rascunho");
        campoEditor.Focus();
        await Aguardar(()=>campoEditor.Focused&&!painel.ContainsFocus);
        Exigir(painel.Visible&&painel.Conteudo=="¡Hola!"&&versoes!=null,
          "foco real no editor mantém a revisão até a troca de conta");
        var antesTroca=MotorTest.Pedidos;var escritasAntesTroca=Selecao.Colagens;
        Selecao.Simular(false);var padrao=Campo.Simular;int leituras=0;
        Campo.Simular=()=>{
          if(++leituras==3)Conta.Ativa="outra-conta";
          return padrao();
        };
        Translate();await Aguardar(()=>!busy);
        Exigir(leituras==3&&Selecao.Colagens==escritasAntesTroca&&MotorTest.Pedidos==antesTroca&&
          Selecao.Valor=="Oi"&&versoes==null&&!painel.Visible&&recentes.Todos().Length==0,
          "troca de conta na última leitura impede escrita e limpa a revisão");
      }
    }
    public static int Main(string[] args){
      return Isolado.Run(()=>{
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Application.EnableVisualStyles();
        Control.CheckForIllegalCrossThreadCalls=true;
        Exception erro=null;
        using(var app=new TraduzApp())
        using(var iniciar=new System.Windows.Forms.Timer{Interval=10}){
          iniciar.Tick+=async (s,e)=>{
            iniciar.Stop();
            try{await app.Testar();}catch(Exception x){Console.WriteLine(x);erro=x;}
            finally{app.ExitThread();}
          };
          iniciar.Start();Application.Run(app);
        }
        if(System.IO.File.Exists(Preferencia.Arquivo))System.IO.File.Delete(Preferencia.Arquivo);
        if(erro!=null)throw erro;
      });
    }
  }
}
#endif
