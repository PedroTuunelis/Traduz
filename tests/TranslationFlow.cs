#if TEST && MOTOR_TEST && FLUXO
using System;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;

namespace Traduz {
  internal sealed partial class Selecao {
    internal static void SimularCopia(string caso,string texto="Mensagem 👋"){
      Simular(false);CopiaRecente.caso=caso;CopiaRecente.texto=texto;CopiaRecente.envios=CopiaRecente.fechou=0;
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
    internal static void SimularSaida(string caso){
      Simular(false);
      if(caso=="parcial")EventosAceitos=3;
      duranteEntrada=()=>{
        if(caso=="título")titulo="alterado";
        else hasFocus=false;
        if(caso=="conta")Conta.Ativa="outra-conta";
      };
    }
    internal static void Simular(bool ler,string trecho=null){
      hasFocus=true;titulo="documento";duranteEntrada=null;Campo.SimularDepois=null;
      CopiaRecente.caso=null;
      estilo=ler?0:0x40000000;
      string original=trecho??(ler?"¡Hola!":"Oi");
      f=new Campo{Id="abc",Editavel=!ler,Valor=original,Trecho=original,Inicio=0};
      Campo.Simular=()=>new Campo{Id="abc",Editavel=!ler,Valor=f.Valor,Inicio=0,Trecho=f.Trecho};
    }
  }
  sealed partial class TraduzApp {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr EstiloJanela(IntPtr h,int indice);
    void Exigir(bool ok,string caso){if(!ok)throw new Exception(caso+" "+status.Text+" "+hint.Text);Console.WriteLine("OK "+caso);}
    async System.Threading.Tasks.Task Aguardar(Func<bool> pronto,[System.Runtime.CompilerServices.CallerLineNumber] int linha=0){
      var sw=Stopwatch.StartNew();
      do{await System.Threading.Tasks.Task.Delay(10);}while(!pronto()&&sw.ElapsedMilliseconds<3400);
      if(!pronto())throw new Exception("Tempo de espera na linha "+linha+" de TranslationFlow.cs. "+status.Text+(hint.Visible?" "+hint.Text:""));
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
        painel.Limpar();Esquecer();
        perfil=new Perfil(historico:true,idiomas:new Linguas("PT","ES","EN"));
        AtualizarPerfil();
        engine.TestMode="bruto:DE>PT\nEm 2 horas.";
        Selecao.Simular(true);
        Campo.Simular=()=>new Campo{Id="abc",Editavel=false,Valor="In 2 Stunden.",Trecho="In 2 Stunden.",Inicio=0};
        Translate();await Aguardar(()=>!busy);
        chamadas=MotorTest.Pedidos;
        painel.Limpar();Translate();await Aguardar(()=>!busy);
        Exigir(versoes.IdiomaOrigem=="DE"&&MotorTest.Pedidos==chamadas,"histórico conserva a origem fora da bandeja");
        engine.TestMode="resultado:PT\nDaqui a 2 horas.";
        Variar("Profissional");await Aguardar(()=>!busy);
        Exigir(versoes.Aviso==null&&versoes.Selecionada=="Daqui a 2 horas."&&MotorTest.Pedidos==chamadas+1,
          "ajuste usa a origem alemã sem falso alerta de unidade");
      }finally{
        painel.Limpar();Esquecer();perfil=anterior;AtualizarPerfil();TrocarIdioma(lado);engine.TestMode=modo;
        System.IO.File.Delete(arquivo);
      }
    }
    void SimularPerfil(Perfil novo){
      var anterior=perfil;
      perfil=novo;notice.Visible=false;PerfilAlterado(anterior);AplicarIdioma();
      // MostrarPreferencias atualiza o estado da bandeja ao fechar o diálogo.
      UpdateTip();
    }
    bool CampoVisivel(string valor,string nome){
      foreach(Control c in painel.Controls)
        if(c is TextBoxBase&&c.Visible&&c.Text==valor&&c.AccessibleName==nome)return true;
      return false;
    }
    async System.Threading.Tasks.Task TestarIdiomaDaInterface(){
      var anterior=perfil;
      bool lado=segundo;
      string modo=engine.TestMode;
      int escritas=Selecao.Colagens,pedidos=MotorTest.Pedidos;
      var idiomas=new Linguas("FR","JA","DE");
      try{
        painel.Limpar();Esquecer();
        SimularPerfil(new Perfil(historico:true,idiomas:idiomas,idiomaInterface:"PT"));
        TrocarIdioma(true);
        // São dados do usuário e do motor, embora coincidam com chaves do catálogo.
        Selecao.Simular(true,"Preferências");
        engine.TestMode="bruto:FR>DE\nCancelar";Translate();await Aguardar(()=>!busy);
        engine.TestMode="resultado:DE\nSalvar";
        Clicar("Ajustes");Clicar("Informal");await Aguardar(()=>!busy);
        engine.TestMode="resultado:FR\nFechar";
        Clicar(UI.F("Conferir em {0}",Linguas.Texto("FR")));await Aguardar(()=>!busy);
        Exigir(MotorTest.Pedidos==pedidos+3&&versoes.Atual==1&&
          CampoVisivel("Fechar",UI.F("Conferência em {0}",Linguas.Texto("FR"))),
          "prepara uma comparação em francês com a segunda versão em alemão");
        pedidos=MotorTest.Pedidos;
        SimularPerfil(new Perfil(historico:true,idiomas:idiomas,idiomaInterface:"EN"));
        Exigir(UI.Codigo=="EN"&&painel.Text==UI.T("Traduz · Versões")&&
          CampoVisivel("Salvar",UI.F("Em {0}",Linguas.Texto("DE"))+" · "+UI.T("Informal"))&&
          CampoVisivel("Fechar",UI.F("Conferência em {0}",Linguas.Texto("FR")))&&
          versoes.Original=="Preferências"&&versoes.Textos[0]=="Cancelar"&&Selecao.Valor=="Preferências",
          "trocar a interface atualiza o painel aberto e preserva cada texto igual a uma chave");
        menu.Show(new System.Drawing.Point(40,40));
        Exigir(painel.Recolhida&&rever.Available&&rever.Enabled&&rever.Text==UI.T("Última tradução")&&
          historico.Available&&historico.Text==UI.T("Histórico temporário")&&
          preferencias.Text==UI.T("Preferências")&&status.Text==UI.T("Pronto para traduzir")&&
          toggle.Text==UI.F("Pausar {0}",hot.Atual)&&menu.Items[0].Text.Contains(hot.Atual.ToString())&&hot.Registered,
          "bandeja atualiza as ações e preserva o atalho ativo");
        var opcoes=((ToolStripControlHost)lang).Control.Controls;
        Exigir(segundo&&Preferencia.Ler(Preferencia.Arquivo)&&
          lang.AccessibleName==UI.F("Traduzir do {0} para",Linguas.Texto("FR"))&&
          opcoes[0].Text==Linguas.Nome("JA")&&!((RadioButton)opcoes[0]).Checked&&
          opcoes[1].Text==Linguas.Nome("DE")&&((RadioButton)opcoes[1]).Checked,
          "o seletor traduz os nomes e mantém o segundo destino marcado e salvo");
        rever.PerformClick();await Aguardar(()=>!busy&&!menu.Visible&&painel.Visible&&!painel.Recolhida);
        Exigir(versoes.Atual==1&&painel.Conteudo=="Salvar"&&
          CampoVisivel("Fechar",UI.F("Conferência em {0}",Linguas.Texto("FR")))&&
          MotorTest.Pedidos==pedidos&&Selecao.Colagens==escritas,
          "Última tradução retoma a comparação sem reenviar nem inserir");
        painel.Limpar();Selecao.Simular(true,"Bonjour!");engine.TestMode="directions";
        SendMessage(hot.Handle,0x0312,(IntPtr)3911,(IntPtr)((int)Keys.Insert<<16));
        await Aguardar(()=>!busy);
        Exigir(MotorTest.Pedidos==pedidos+1&&painel.Conteudo=="Hallo!"&&versoes.Principal=="FR"&&
          versoes.Idioma=="DE"&&Selecao.Valor=="Bonjour!"&&Selecao.Colagens==escritas,
          "Insert continua traduzindo do principal para o destino escolhido após a troca");
        painel.Limpar();menu.Show(new System.Drawing.Point(40,40));
        Exigir(historico.DropDownItems.Count==5&&historico.DropDownItems[3].Text==UI.T("Buscar no histórico")&&
          historico.DropDownItems[4].Text==UI.T("Limpar histórico")&&
          !historico.DropDownItems[1].Text.Contains("Preferências")&&!historico.DropDownItems[1].Text.Contains("Salvar"),
          "histórico mantém as duas entradas sem mostrar o texto no menu");
        historico.ShowDropDown();historico.DropDownItems[1].PerformClick();
        await Aguardar(()=>!busy&&!menu.Visible&&painel.Visible);
        Exigir(versoes.Original=="Preferências"&&painel.Conteudo=="Salvar"&&versoes.Atual==1,
          "histórico reabre a versão escolhida antes da troca de idioma");
        Clicar(UI.F("Conferir em {0}",Linguas.Texto("FR")));await Aguardar(()=>!busy);
        painel.Recolher();
        SimularPerfil(new Perfil(historico:true,idiomas:idiomas,idiomaInterface:"PT"));
        Exigir(UI.Codigo=="PT"&&rever.Text==UI.T("Última tradução")&&painel.Recolhida,
          "alterar o idioma com a comparação recolhida mantém o painel em Retomar");
        Clicar(UI.T("Retomar"));
        Exigir(!painel.Recolhida&&painel.Conteudo=="Salvar"&&
          CampoVisivel("Fechar",UI.F("Conferência em {0}",Linguas.Texto("FR")))&&
          MotorTest.Pedidos==pedidos+1&&Selecao.Colagens==escritas,
          "voltar a interface ao português preserva a conferência do histórico sem novo pedido ou escrita");
      }finally{
        bandeja.Fechar();painel.Limpar();Esquecer();SimularPerfil(anterior);
        TrocarIdioma(lado);engine.TestMode=modo;Selecao.Simular(true);
      }
    }
    async System.Threading.Tasks.Task TestarSaida(TextBox editor){
      string conta=Conta.Ativa;
      foreach(string caso in new[]{"título","foco","parcial","conta","releitura final"}){
        painel.Limpar();Esquecer();
        if(caso!="título"){
          Selecao.Simular(false);Translate();await Aguardar(()=>!busy);
          Exigir(recentes.Buscar("pt-es","Oi")!=null,"prepara o histórico · "+caso);
        }
        editor.Focus();await Aguardar(()=>editor.Focused);
        int escritas=Selecao.Colagens,pedidos=MotorTest.Pedidos,leituras=0;
        Selecao.SimularSaida(caso);
        if(caso=="releitura final"){
          var ler=Campo.Simular;
          Campo.Simular=()=>{if(++leituras==4)Conta.Ativa="outra-conta";return ler();};
        }
        try{
          Translate();await Aguardar(()=>!busy&&!warming);
          bool trocou=caso=="conta"||caso=="releitura final";
          Exigir(Selecao.Colagens==escritas+(caso=="releitura final"?0:1)&&!painel.Visible&&
            MotorTest.Pedidos==pedidos+(caso=="título"?1:0)&&editor.Focused&&!hint.ContainsFocus&&hint.BotaoAjustar.IsEmpty&&
            recentes.Buscar("pt-es","Oi")==null,"sem nova entrada, foco ou reuso · "+caso);
          if(trocou){
            Exigir(versoes==null&&!rever.Available&&recentes.Todos().Length==0&&
              (caso!="releitura final"||leituras==4),"conta trocada descarta a revisão · "+caso);
            continue;
          }
          Exigir(rever.Available&&versoes.InsercaoParcial&&versoes.Original=="Oi"&&versoes.Selecionada=="¡Hola!"&&
            versoes.Aviso.Contains("não confirmada")&&hint.Text.Contains("Última tradução")&&
            !hint.Text.Contains("Traduzido"),"aviso sem alegar sucesso · "+caso);
          Reabrir(null,false);await Aguardar(()=>!busy);
          bool original=false;
          foreach(Control c in painel.Controls)if(c.Visible&&c.AccessibleName=="Original"&&c.Text=="Oi")original=true;
          Exigir(original&&painel.Conteudo=="¡Hola!"&&painel.AccessibleDescription==versoes.Aviso&&Selecao.Colagens==escritas+1,
            "Última tradução mostra os dois textos sem reinserir · "+caso);
        }finally{Conta.Ativa=conta;Selecao.Simular(false);painel.Limpar();Esquecer();}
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
      await TestarIdiomaDaInterface();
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
      Exigir(historico.Available&&historico.Enabled&&historico.DropDownItems.Count==5&&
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
      Clicar("Ocultar conferência");
      versoes.Conferencias.Clear();
      engine.TestMode="resultado:PT\nNão diga oi.";
      Variar("reversa");await Aguardar(()=>!busy);
      string alerta=painel.AccessibleDescription;
      int pedidosRevisao=MotorTest.Pedidos;
      painel.Recolher();Reabrir(null,false);await Aguardar(()=>!busy&&!painel.Recolhida);
      Exigir(alerta!=null&&alerta.Contains("negação")&&painel.AccessibleDescription==alerta&&
        MotorTest.Pedidos==pedidosRevisao&&versoes.Conferencias.Count==0,
        "Última tradução preserva conferência sinalizada sem repetir nem guardar no cache");
      engine.TestMode="directions";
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
      engine.TestMode="401";
      int antesRecusa=MotorTest.Pedidos;
      Selecao.Simular(false);Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(!Conta.Conectada&&!ready.WaitOne(0)&&!status.Text.Contains("Pronto para traduzir")&&
        MotorTest.Pedidos==antesRecusa+1&&Selecao.Valor=="Oi","401 exige reconexão sem prontidão nem repetição");
      var perfilRecusado=perfil;
      try{
        SimularPerfil(new Perfil(historico:true,discreto:true,idiomaInterface:"EN"));
        Exigir(UI.Codigo=="EN"&&!Conta.Conectada&&!ready.WaitOne(0)&&status.Available&&
          status.Text==UI.T("Abra Conta ChatGPT para entrar")&&hot.Registered&&
          hot.Atual.Combinacao==(Keys.Control|Keys.Shift|Keys.Y)&&
          menu.Items[0].AccessibleName==UI.F("Alterar atalho global. Atual {0}",hot.Atual)&&
          MotorTest.Pedidos==antesRecusa+1&&Selecao.Valor=="Oi",
          "trocar a interface após 401 mantém o aviso de entrada e não repete o pedido");
      }finally{SimularPerfil(perfilRecusado);}
      Conta.Entrar(Conta.Ativa,CancellationToken.None);
      Preparar(false);await Aguardar(()=>ready.WaitOne(0));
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
      using(var janela=new Form()){
        var editor=new TextBox();
        janela.Controls.Add(editor);janela.Show();editor.Focus();
        await Aguardar(()=>editor.Focused);
        foreach(int tipo in new[]{3,1,4}){
          hint.Clear();
          hint.Set(tipo,tipo==3?"Falha na leitura.":tipo==1?"Traduzindo…":"Traduzido","");
          await Aguardar(()=>hint.Visible);
          long estilo=EstiloJanela(hint.Handle,-20).ToInt64();
          Exigir((estilo&0x08000008)==0x08000008&&editor.Focused&&!hint.ContainsFocus&&
            SendMessage(hint.Handle,0x21,IntPtr.Zero,IntPtr.Zero)==(IntPtr)3,
            "aviso preserva foco do editor · "+tipo);
        }
        hint.Clear();
        await TestarCopias(editor);
        await TestarSaida(editor);
      }
      await TestarIdiomas();
      await TestarExtras();
      await TestarRevisao();
    }
    async System.Threading.Tasks.Task TestarCopias(TextBox editor){
      int antesCopia=MotorTest.Pedidos,escritas=Selecao.Colagens;
      Selecao.SimularCopia("concorrente");Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.CopiasSolicitadas==1&&MotorTest.Pedidos==antesCopia&&!painel.Visible&&
        Selecao.Colagens==escritas,"cópia concorrente não é enviada nem inserida");
      Selecao.SimularCopia("outra janela");Translate();await Aguardar(()=>!busy&&!warming);
      Exigir(Selecao.CopiasSolicitadas==1&&!hint.AguardaConfirmacao&&MotorTest.Pedidos==antesCopia&&
        !painel.Visible,"outra janela do mesmo processo não expõe nem envia a cópia");
      string prefixo="Podemos revisar a mensagem que eu escrevi para a equipe até amanhã? ";
      foreach(string sufixo in new[]{"Sim.","Não.\nSó na sexta."}){
        editor.Focus();await Aguardar(()=>editor.Focused);
        string texto=prefixo+sufixo;
        Selecao.SimularCopia("válida",texto);Translate();await Aguardar(()=>hint.AguardaConfirmacao);
        Exigir(!hint.Text.Contains(prefixo)&&hint.AccessibleDescription.EndsWith("“"+texto+"”",StringComparison.Ordinal),
          "prévia inclui sufixo distinto e quebras");
        Exigir(MotorTest.Pedidos==antesCopia,"prévia sem chamada");
        Exigir(editor.Focused&&!hint.ContainsFocus&&SendMessage(hint.Handle,0x21,IntPtr.Zero,IntPtr.Zero)==(IntPtr)3,
          "prévia mantém foco no editor");
        Cancelar();await Aguardar(()=>!busy&&!warming);
        Exigir(!hint.AguardaConfirmacao&&!hint.AccessibleDescription.Contains(prefixo)&&
          MotorTest.Pedidos==antesCopia&&Selecao.Colagens==escritas&&!painel.Visible,"cancelar prévia não envia texto");
      }
      foreach(string sufixo in new[]{new string('W',400),new string('\n',250)+"oculto","\u202eoculto","a\tb"}){
        Selecao.SimularCopia("válida",prefixo+sufixo);Translate();await Aguardar(()=>!busy&&!warming);
        Exigir(!hint.AguardaConfirmacao&&hint.Text.Contains("trecho menor")&&!hint.AccessibleDescription.Contains(prefixo)&&
          MotorTest.Pedidos==antesCopia&&Selecao.Colagens==escritas&&!painel.Visible,"sem prévia íntegra, recusa com orientação");
      }
      Selecao.SimularCopia("válida");Translate();await Aguardar(()=>hint.AguardaConfirmacao);
      Exigir(Selecao.CopiasSolicitadas==1&&MotorTest.Pedidos==antesCopia&&!painel.Visible&&
        hint.AccessibleDescription.Contains("Mensagem 👋"),"só apresenta a nova cópia antes da confirmação");
      Translate();await Aguardar(()=>!busy&&!warming);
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
        string frase="“"+prefixo+"\nSim.”",outra="“"+prefixo+"\nNão.”";
        var limite=new System.Drawing.Size((int)(425*escala),(int)(320*escala));
        var tamanho=Aviso.MedirPrevia(escala,frase,limite);
        Exigir(!tamanho.IsEmpty&&Aviso.MedirPrevia(escala,new string('W',200),limite).IsEmpty&&
          Aviso.MedirPrevia(escala,frase,new System.Drawing.Size(limite.Width,(int)(60*escala))).IsEmpty&&
          Aviso.MedirPrevia(escala,frase,new System.Drawing.Size((int)(240*escala),limite.Height)).IsEmpty,
          "prévia recusa corte horizontal e vertical "+escala);
        using(var tela=new System.Drawing.Bitmap(tamanho.Width,tamanho.Height))
        using(var segunda=new System.Drawing.Bitmap(tamanho.Width,tamanho.Height)){
          var tema=Visual.Theme.Current();
          using(var g=System.Drawing.Graphics.FromImage(tela))Aviso.Draw(g,tamanho,escala,tema,7,frase,"Insert",0);
          using(var g=System.Drawing.Graphics.FromImage(segunda))Aviso.Draw(g,tamanho,escala,tema,7,outra,"Insert",0);
          int diferentes=0;
          for(int y=tamanho.Height-(int)(35*escala);y<tamanho.Height;y++)
            for(int x=(int)(57*escala);x<(int)(160*escala);x++)
              if(tela.GetPixel(x,y)!=segunda.GetPixel(x,y))diferentes++;
          Exigir(tamanho.Width<=425*escala&&tamanho.Height>=72*escala&&tamanho.Height<200*escala&&
            diferentes>15,"sufixos distintos desenhados na última linha "+escala);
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
    }
    async System.Threading.Tasks.Task TestarExtras(){
      var anterior=perfil;var ajustes=extras;var modo=engine.TestMode;bool lado=segundo;
      var arquivo=Extras.Caminho;
      try{
        painel.Limpar();Esquecer();hint.Clear();
        SimularPerfil(new Perfil(historico:true,idiomaInterface:"PT"));TrocarIdioma(false);
        engine.TestMode="directions";
        Exigir(Selecao.MesmoTitulo(" Nota","* Nota",true)&&!Selecao.MesmoTitulo(" Nota","* Nota",false)&&
          !Selecao.MesmoTitulo(" Nota","* Outra",true),"marcador de alteração só após troca direta no mesmo editor");
        Selecao.Simular(false);
        var alvo=new Selecao();await alvo.CapturarAutomatico();
        Campo.Simular=()=>new Campo{Id="abc",Trecho="Oi",Valor="Oi",Inicio=0,SolicitaCopia=true};
        bool bloqueou=false;
        try{await alvo.ValidarParaEnvio();}catch(TraduzError){bloqueou=true;}
        Exigir(bloqueou&&!alvo.Gravando,"seleção preservada por um grupo após perder o foco não autoriza envio");
        Tecla destino,copia;string erro;
        Tecla.Tentar(Keys.Control|Keys.Shift|Keys.F8,out destino,out erro);
        Tecla.Tentar(Keys.Control|Keys.Shift|Keys.F9,out copia,out erro);
        var novo=new Extras{Segunda=destino,Copia=copia,Revisar=true};
        Exigir(SalvarExtras(novo)==null&&copiaHot.Registered&&segundoHot.Registered,"dois atalhos extras ativados explicitamente");
        var conflito=novo.Clonar();conflito.Segunda=copia;
        Exigir(SalvarExtras(conflito)!=null&&extras==novo&&segundoHot.Registered&&copiaHot.Registered,
          "conflito entre extras preserva atalhos em uso");
        var bloqueado=novo.Clonar();bloqueado.Copia=hot.Atual;
        Exigir(SalvarExtras(bloqueado)!=null&&extras==novo&&hot.Registered,"atalho principal protegido");
        var ativo=copiaHot.RegisterHotKey;
        copiaHot.RegisterHotKey=(h,id,mod,key)=>false;
        Exigir(SalvarExtras(novo.Clonar())!=null&&!copiaHot.Registered&&!segundoHot.Registered&&hot.Registered,
          "conflito do Windows não deixa combinação parcial ativa");
        copiaHot.RegisterHotKey=ativo;AtivarExtras();
        toggle.PerformClick();Exigir(!hot.Registered&&!copiaHot.Registered&&!segundoHot.Registered,"pausa libera os três atalhos");
        toggle.PerformClick();Exigir(hot.Registered&&copiaHot.Registered&&segundoHot.Registered,"retomada recupera os três atalhos");
        int escritas=Selecao.Colagens;
        Selecao.Simular(false);Executar(null,true);await Aguardar(()=>hint.AguardaConfirmacao);
        Exigir(Selecao.Valor=="Oi"&&Selecao.Colagens==escritas&&hint.AccessibleDescription.Contains("Hi!"),"segundo destino só mostra prévia");
        Translate();Exigir(hint.AguardaConfirmacao,"atalho principal não confirma atalho secundário");
        Cancelar();await Aguardar(()=>!busy);
        Exigir(Selecao.Valor=="Oi"&&Selecao.Colagens==escritas,"cancelar a revisão mantém original");
        Selecao.Simular(false);Translate();await Aguardar(()=>hint.AguardaConfirmacao);
        Selecao.CampoAtual("Outro texto");Translate();await Aguardar(()=>!busy);
        Exigir(Selecao.Valor=="Outro texto"&&Selecao.Colagens==escritas,"edição durante a revisão impede substituição");
        Selecao.Simular(false);Translate();await Aguardar(()=>hint.AguardaConfirmacao);Translate();await Aguardar(()=>!busy);
        Exigir(Selecao.Valor=="¡Hola!"&&Selecao.Colagens==escritas+1&&!segundo,"revisão autorizada substitui uma vez sem mudar destino ativo");
        Reabrir(null,false);await Aguardar(()=>!busy&&painel.Visible);
        Retraduzir("PT","EN");await Aguardar(()=>!busy);
        Exigir(versoes.Idioma=="EN"&&painel.Conteudo=="Hi!"&&Selecao.Colagens==escritas+1&&
          recentes.Buscar("pt-es","Oi").Lista.Idioma=="ES","destino manual no painel não escreve nem contamina a rota automática");
        int pedidos=MotorTest.Pedidos;
        Retraduzir("EN","EN");await Aguardar(()=>!busy);
        Exigir(MotorTest.Pedidos==pedidos,"direção manual inválida não consulta o motor");
      }finally{
        PausarExtras();extras=ajustes;AtivarExtras();
        System.IO.File.Delete(arquivo);
        painel.Limpar();Esquecer();hint.Clear();SimularPerfil(anterior);TrocarIdioma(lado);
        engine.TestMode=modo;Selecao.Simular(false);
      }
    }
    async System.Threading.Tasks.Task TestarRevisao(){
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
