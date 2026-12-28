using System;
using System.Threading.Tasks;

namespace Traduz {
  internal sealed partial class Selecao {
    static async Task DesfazerEmUmClique(){
      foreach(string caso in new[]{"restaurar","duplo clique","ID","HWND","foco","título","outra ocorrência","cursor",
          "seleção","contexto","tradução","outra leitura","sem UIA","senha","somente leitura","limite","cancelado",
          "Esc","modificador","web","RichEdit","sem gancho","posição inicial","título truncado","evento extra","digitou e apagou",
          "foco voltou","cursor voltou","destruiu","cancelou na leitura","mudou na leitura","seleção recusada",
          "digitou ao selecionar","foco ao selecionar","cancelou ao selecionar","limite ao selecionar","conteúdo ao selecionar","troca recusada"}){
        PrepararCampo("Olá 👋");
        f.Inicio=3;f.Valor="Hi Olá 👋!";f.Controle=active;
        Campo.Edicao.Preparar(f);
        if(caso=="web")classe="Chrome_RenderWidgetHostHWND";
        if(caso=="RichEdit")classe="RichEdit50W";
        if(caso=="sem gancho")Campo.Edicao.negarGancho=true;
        if(caso=="posição inicial")Campo.Edicao.de=0;
        if(caso=="título truncado")titulo=new string('x',1023);
        if(caso=="evento extra")duranteEntrada=()=>Campo.Edicao.Evento();
        var s=new Selecao();await s.CapturarAutomatico();await s.ValidarParaEnvio();await s.Exchange("Hi");
        var r=s.Comprovante("Hi");
        bool semAcao=caso=="web"||caso=="RichEdit"||caso=="sem gancho"||caso=="posição inicial"||
          caso=="título truncado"||caso=="evento extra";
        if(r==null||s.Processo!=315||r.PodeDesfazer==semAcao||f.Valor!="Hi Hi!")throw new Exception("recibo · "+caso);
        using(var c=new System.Threading.CancellationTokenSource()){
          try{
            if(caso=="ID")f.Id="B";
            if(caso=="HWND")f.Controle=new IntPtr(78);
            if(caso=="foco")hasFocus=false;
            if(caso=="título")titulo="outra conversa";
            if(caso=="outra ocorrência")Campo.Edicao.de=Campo.Edicao.ate=2;
            if(caso=="cursor")Campo.Edicao.de=Campo.Edicao.ate=4;
            if(caso=="seleção")Campo.Edicao.de=3;
            if(caso=="contexto")f.Valor="Hi Hi?";
            if(caso=="tradução")f.Valor="Hi Ho!";
            if(caso=="outra leitura")Campo.SimularDepois=()=>{var atual=Foto();atual.ValorAlternativo="Hi Ho!";return atual;};
            if(caso=="sem UIA")Campo.SimularDepois=()=>null;
            if(caso=="senha")estilo|=0x20;
            if(caso=="somente leitura")estilo|=0x800;
            if(caso=="limite")Campo.LimiteSimulado=7;
            if(caso=="cancelado")c.Cancel();
            if(caso=="Esc")esc=true;
            if(caso=="modificador")segurando=true;
            if(caso=="digitou e apagou"){Campo.Edicao.Evento();Campo.Edicao.Evento();}
            if(caso=="foco voltou")Campo.Edicao.Evento(0x8005);
            if(caso=="cursor voltou")Campo.Edicao.Evento(0x800B,-8);
            if(caso=="destruiu")Campo.Edicao.Evento(0x8001,0);
            if(caso=="cancelou na leitura")Campo.SimularDepois=()=>{c.Cancel();return Foto();};
            if(caso=="mudou na leitura")Campo.SimularDepois=()=>{var antes=Foto();f.Valor="Hi Hi!?";return antes;};
            if(caso=="seleção recusada")Campo.Edicao.negarSelecao=true;
            if(caso=="digitou ao selecionar")Campo.Edicao.aoSelecionar=()=>Campo.Edicao.ultima++;
            if(caso=="foco ao selecionar")Campo.Edicao.aoSelecionar=()=>hasFocus=false;
            if(caso=="cancelou ao selecionar")Campo.Edicao.aoSelecionar=c.Cancel;
            if(caso=="limite ao selecionar")Campo.Edicao.aoSelecionar=()=>Campo.LimiteSimulado=6;
            if(caso=="conteúdo ao selecionar")Campo.Edicao.aoSelecionar=()=>f.Valor="Hi Hi!?";
            if(caso=="troca recusada")Campo.Edicao.negarTroca=true;
            string intacto=f.Valor;
            bool aceita=caso=="restaurar"||caso=="duplo clique";
            Task<bool> simultaneo=null;
            if(caso=="duplo clique")Campo.SimularDepois=()=>{simultaneo=r.Desfazer(c.Token);return Foto();};
            var primeiro=r.Desfazer(c.Token);
            bool repetiu=await s.Comprovante("Hi").Desfazer(c.Token);
            bool ok=await primeiro;
            if(caso=="duplo clique"&&(simultaneo==null||await simultaneo))throw new Exception("clique simultâneo");
            if((caso=="cancelou ao selecionar"||caso=="troca recusada")&&(Campo.Edicao.de!=5||Campo.Edicao.ate!=5))
              throw new Exception("cursor após recusa");
            if(caso=="conteúdo ao selecionar"||caso=="mudou na leitura")intacto="Hi Hi!?";
            Exigir(ok==aceita&&!r.PodeDesfazer&&!repetiu&&pasteCount==1&&r.Original=="Olá 👋"&&
              Campo.Edicao.substituicoes==(aceita||caso=="troca recusada"?1:0)&&f.Valor==(aceita?"Hi Olá 👋!":intacto),
              "desfazer com um clique · "+caso);
          }finally{Campo.LimiteSimulado=Int32.MaxValue;segurando=false;}
        }
      }
    }
    static async Task Captura(){
      PrepararCampo("Oi, tudo bem? Como foi seu final de semana?");
      f.Id="1/leitura/doc/mensagem";
      f.Editavel=false; f.Valor=null; f.Inicio=-1;
      var painel=new Selecao();
      bool leitura=await painel.CapturarAutomatico();
      await painel.ValidarParaEnvio();
      bool bloqueou=false;
      try{await painel.Exchange("Hola");}catch(TraduzError){bloqueou=true;}
      Exigir(leitura&&painel.SomenteLeitura&&painel.Text==f.Trecho&&bloqueou&&pasteCount==0,
        "mensagem selecionada com botão em foco fica só no painel");
      f.Id="1/leitura/outraPagina/mensagem";
      bool outraPagina=false;
      try{await painel.ValidarParaEnvio();}catch(TraduzError){outraPagina=true;}
      Exigir(outraPagina&&pasteCount==0,"mesmo texto em outra página bloqueia o envio");
      PrepararCampo("primeiro trecho");
      var capturado=new Selecao();
      segurando=true;
      try{await capturado.CapturarAutomatico();}finally{segurando=false;}
      f.Trecho=f.Valor="segundo trecho";
      bool mudouAntes=false;
      try{await capturado.ValidarParaEnvio();}catch(TraduzError){mudouAntes=true;}
      Exigir(mudouAntes&&capturado.Text=="primeiro trecho"&&pasteCount==0,"mudar a seleção com Alt pressionado bloqueia o envio");
      Exigir(!Campo.PodeEditar(false,true,true,false,false,false),"Chromium RootWebArea permanece em leitura");
      Exigir(!Campo.PodeEditar(false,true,false,false,null,false),"documento sem evidência de edição");
      Exigir(Campo.PodeEditar(true,false,false,false,false,false),"editor Chromium");
      Exigir(!Campo.PodeEditar(true,false,false,false,true,false),"atributo contraditório");
      Exigir(Campo.PodeEditar(false,true,false,true,null,false),"RichEdit editável");
      foreach(string caso in new[]{"sem UIA","sem trecho","cursor","Pesquisa","espaços","senha","senha UIA","terminal","longo",
          "metade inicial do emoji","metade final do emoji","cancelado"}){
        PrepararCampo();
        if(caso=="senha")estilo|=0x20;
        if(caso=="terminal")classe="CASCADIA_HOSTING_WINDOW_CLASS";
        if(caso=="sem UIA")Campo.Simular=()=>null;
        if(caso=="sem trecho")f.Trecho=null;
        if(caso=="cursor")f.Vazio=true;
        if(caso=="Pesquisa"){f.Trecho="";f.Valor="consulta inteira";f.Vazio=true;}
        if(caso=="espaços")f.Trecho=" \n ";
        if(caso=="senha UIA")Campo.Simular=()=>{throw new TraduzError("senha");};
        if(caso=="longo")f.Trecho=new string('x',5999)+"\r\n";
        if(caso=="metade inicial do emoji")f.Trecho="Oi \ud83d";
        if(caso=="metade final do emoji")f.Trecho="\udc4b Oi";
        Selecao s=null;
        bool recusou=false;
        try{
          s=new Selecao();
          if(caso=="cancelado")s.Cancel();
          await s.CapturarAutomatico();
        }catch(TraduzError){recusou=true;}
        Exigir(recusou && (s==null||s.Text==null) && pasteCount==0,"sem envio "+caso);
      }
      foreach(string caso in new[]{"mensagem","sem posição","sem ID","somente leitura","estilo incerto","contexto incompleto"}){
        PrepararCampo();
        if(caso=="mensagem")f.Editavel=false;
        if(caso=="sem posição")f.Inicio=-1;
        if(caso=="sem ID")f.Id=null;
        if(caso=="somente leitura")estilo|=0x800;
        if(caso=="estilo incerto")estilo=0;
        if(caso=="contexto incompleto")f.Valor=null;
        var s=new Selecao();
        bool ler=await s.CapturarAutomatico();
        await s.ValidarParaEnvio();
        bool recusou=false;
        try{await s.Exchange("Hola");}catch(TraduzError){recusou=true;}
        Exigir(ler && s.SomenteLeitura && recusou && s.Text=="Oi" && !s.Gravando && pasteCount==0,
          "somente painel "+caso);
      }
    }
    static async Task Recuperacao(){
      PrepararCampo();
      var lento=new Selecao();
      int leiturasLentas=0;
      Campo.Simular=()=>{leiturasLentas++;System.Threading.Thread.Sleep(850);return Foto();};
      await lento.CapturarAutomatico();
      Campo.Simular=Foto;
      await lento.ValidarParaEnvio();await lento.Exchange("Hola");
      Exigir(leiturasLentas==1&&lento.Confirmado&&pasteCount==1,"campo lento sem repetir a seleção ou a escrita");
      PrepararCampo();
      var tardio=new Selecao();
      var terminou=new TaskCompletionSource<bool>();
      Campo.Simular=()=>{
        var foto=Foto();
        System.Threading.Thread.Sleep(Campo.Consulta.PrazoMs+150);
        terminou.SetResult(true);return foto;
      };
      bool expirou=false;
      try{await tardio.CapturarAutomatico();}catch(TraduzError){expirou=true;}
      var resposta=await Task.WhenAny(terminou.Task,Task.Delay(3000));
      Exigir(resposta==terminou.Task&&expirou&&tardio.Text==null&&!tardio.Gravando&&pasteCount==0,
        "resposta fora do prazo não autoriza envio");
      var encerrada=new Campo.Consulta();encerrada.Encerrar();
      int consultasTardias=0;
      try{encerrada.Ler(()=>++consultasTardias);}catch(TraduzError){}
      Exigir(consultasTardias==0,"consulta encerrada não volta ao provedor");
      foreach(string etapa in new[]{"captura","envio","escrita","web"}){
        PrepararCampo();
        if(etapa=="web"){
          f.Id="1/leitura/doc/mensagem";f.Inicio=-1;f.Valor=null;f.Editavel=false;f.IntervaloSimulado=12;
        }
        var s=new Selecao();int consultas=0;
        Func<Campo> falha=()=>{
          if(++consultas==1)throw new TimeoutException();
          return Foto();
        };
        if(etapa=="captura")Campo.Simular=falha;
        await s.CapturarAutomatico();
        Campo.Simular=etapa=="envio"||etapa=="web"?falha:Foto;
        await s.ValidarParaEnvio();
        Campo.Simular=etapa=="escrita"?falha:Foto;
        Campo.SimularDepois=Foto;
        if(etapa!="web")await s.Exchange("Hola");
        Exigir(consultas==2&&s.Text=="Oi"&&!s.InsercaoParcial&&
          (etapa=="web"?s.SomenteLeitura&&pasteCount==0:s.Confirmado&&pasteCount==1),"UIA recupera "+etapa);
      }
      var consulta=new Campo.Consulta();int repeticoes=0;
      consulta.Ler(()=>{if(++repeticoes==1)throw new TimeoutException();return 0;});
      bool esgotou=false;
      try{consulta.Ler(()=>{if(++repeticoes==3)throw new TimeoutException();return 0;});}
      catch(TimeoutException){esgotou=true;}
      Exigir(esgotou&&repeticoes==3,"UIA permite só uma repetição no conjunto de consultas");
      foreach(string caso in new[]{"persistente","senha","recusa","vazio","outro campo","outro trecho","contexto",
          "repetição","senha nativa","foco","conversa","cancelou","web deslocado","web outro bloco","web senha"}){
        PrepararCampo();
        bool web=caso.StartsWith("web",StringComparison.Ordinal);
        if(web){
          f.Id="1/leitura/doc/mensagem";f.Inicio=-1;f.Valor=null;f.Editavel=false;f.IntervaloSimulado=12;
        }else{f.Valor="Oi Oi!";f.Inicio=3;}
        var s=new Selecao();await s.CapturarAutomatico();
        int consultas=0;
        Campo.Simular=()=>{
          consultas++;
          if(caso=="senha")throw new TraduzError("senha");
          if(caso=="recusa")throw new UnauthorizedAccessException();
          if(caso=="vazio")return new Campo{Vazio=true};
          if(consultas==1||caso=="persistente"){
            if(caso=="foco"||caso=="conversa"||caso=="cancelou"||caso=="senha nativa")Mudar(caso,s);
            throw new System.Runtime.InteropServices.COMException("UIA",unchecked((int)0x80040201));
          }
          if(caso=="web senha")throw new TraduzError("senha");
          if(caso=="web deslocado")f.IntervaloSimulado=15;
          if(caso=="web outro bloco")f.Id="1/leitura/doc/outra";
          Mudar(caso,s);
          return Foto();
        };
        bool recusou=false;
        try{await s.ValidarParaEnvio();}catch(TraduzError){recusou=true;}
        bool unica=caso=="senha"||caso=="recusa"||caso=="vazio"||caso=="foco"||caso=="conversa"||
          caso=="cancelou"||caso=="senha nativa";
        Exigir(recusou&&s.Text=="Oi"&&pasteCount==0&&consultas==(unica?1:2),"UIA bloqueia "+caso);
      }
    }
    static void Mudar(string caso,Selecao s){
      if(caso=="outro campo")f.Id="B";
      if(caso=="perdeu seleção")f.Vazio=true;
      if(caso=="outro trecho")f.Trecho="Oi?";
      if(caso=="repetição")f.Inicio=0;
      if(caso=="contexto")f.Valor="Ok Oi!";
      if(caso=="sem UIA")Campo.Simular=()=>null;
      if(caso=="foco")hasFocus=false;
      if(caso=="conversa")titulo="outra";
      if(caso=="Esc")esc=true;
      if(caso=="cancelou")s.Cancel();
      if(caso=="cancelou na leitura")Campo.Simular=()=>{s.Cancel();return Foto();};
      if(caso=="senha")Campo.Simular=()=>{throw new TraduzError("senha");};
      if(caso=="senha nativa")estilo|=0x20;
      if(caso=="edição desativada")f.Editavel=false;
      if(caso=="proteção nativa")estilo|=0x800;
      if(caso=="posição incerta")f.Inicio=-1;
    }
    static readonly string[] mudancas={"outro campo","perdeu seleção","outro trecho","repetição","contexto","sem UIA",
      "foco","conversa","Esc","cancelou","cancelou na leitura","senha","senha nativa","edição desativada","proteção nativa","posição incerta"};
    static async Task Revalidar(){
      foreach(string caso in mudancas){
        PrepararCampo();f.Valor="Oi Oi!";f.Inicio=3;
        var s=new Selecao();
        await s.CapturarAutomatico();
        Mudar(caso,s);
        bool chegouAoMotor=false;
        try{await s.ValidarParaEnvio();chegouAoMotor=true;}catch(TraduzError){}
        bool painel=caso=="edição desativada"||caso=="proteção nativa"||caso=="posição incerta";
        Exigir(chegouAoMotor==painel && (!painel||s.SomenteLeitura) && s.Text=="Oi" && pasteCount==0,
          "antes do envio "+caso);
      }
    }
    sealed class GuardaTeste:IDisposable {
      public bool Liberada;
      public void Dispose(){Liberada=true;}
    }
    static async Task ExtremosUnicode(){
      // O UIA pode expor posições entre os componentes de um caractere visível.
      foreach(var par in new[]{"e\u0301","👍🏽","👩‍💻","🇧🇷","❤️","1️⃣","한"}){
        int meio=char.IsSurrogatePair(par,0)?2:1;
        foreach(int lado in new[]{0,1,2}){
          string trecho=lado==0?par:lado==1?par.Substring(0,meio):par.Substring(meio);
          PrepararCampo(trecho);
          string antes=par+" e "+par+"!";
          f.Valor=antes;f.Inicio=par.Length+3+(lado==2?meio:0);
          var s=new Selecao();await s.CapturarAutomatico();await s.ValidarParaEnvio();
          try{await s.Exchange("sim");}catch(TraduzError){if(!s.OferecerLeitura)throw;}
          Exigir(lado==0?s.Confirmado&&pasteCount==1&&f.Valor==par+" e sim!":
            s.SomenteLeitura&&!s.Gravando&&pasteCount==0&&f.Valor==antes,
            "segunda ocorrência Unicode "+par+" · "+lado);
        }
      }
      foreach(string caso in new[]{"\u0301a","👩‍","a\u0301"}){
        PrepararCampo();f.Valor="aOi💻";f.Inicio=1;
        var s=new Selecao();await s.CapturarAutomatico();await s.ValidarParaEnvio();
        try{await s.Exchange(caso);}catch(TraduzError){if(!s.OferecerLeitura)throw;}
        Exigir(caso=="a\u0301"?s.Confirmado&&pasteCount==1&&f.Valor=="aa\u0301💻":
          s.OferecerLeitura&&!s.Gravando&&pasteCount==0&&f.Valor=="aOi💻",
          "tradução sem se juntar ao caractere vizinho "+caso);
      }
    }
    static async Task Escrita(){
      await ExtremosUnicode();
      // Uma validação demorada pode dar tempo para o formulário trocar o limite.
      foreach(int limite in new[]{4,3}){
        PrepararCampo();
        try{
          var s=new Selecao();await s.CapturarAutomatico();await s.ValidarParaEnvio();
          try{await s.Exchange("Hola",null,()=>{Campo.LimiteSimulado=limite;});}
          catch(TraduzError){if(!s.OferecerLeitura)throw;}
          Exigir(limite==4?s.Confirmado&&pasteCount==1&&f.Valor=="Hola":
            !s.Gravando&&pasteCount==0&&f.Valor=="Oi","limite alterado na conferência final "+limite);
        }finally{Campo.LimiteSimulado=Int32.MaxValue;}
      }
      foreach(string caso in new[]{"mesma seleção","outra ocorrência","cancelamento","conta recusada"}){
        PrepararCampo();f.Valor="Oi Oi";f.Inicio=3;
        var s=new Selecao();await s.CapturarAutomatico();await s.ValidarParaEnvio();
        int guardas=0;bool bloqueou=false,protegida=false;
        var guarda=new GuardaTeste();
        duranteEntrada=()=>{protegida=!guarda.Liberada;};
        Campo.SimularDepois=()=>guarda.Liberada?Foto():null;
        try{
          await s.Exchange("Hola",null,()=>{
            guardas++;
            if(caso=="outra ocorrência")f.Inicio=0;
            if(caso=="cancelamento")Campo.Simular=()=>{s.Cancel();return Foto();};
            if(caso=="conta recusada")throw new TraduzError("A conta mudou.");
          },()=>guarda);
        }catch(TraduzError){bloqueou=true;}
        bool aceita=caso=="mesma seleção";
        Exigir(guardas==1&&guarda.Liberada&&protegida==aceita&&bloqueou!=aceita&&
          s.Confirmado==aceita&&s.Gravando==aceita&&
          pasteCount==(aceita?1:0)&&f.Valor==(aceita?"Oi Hola":"Oi Oi"),"guarda antes de inserir · "+caso);
      }
      foreach(int limite in new[]{0,3,4}){
        PrepararCampo();Campo.LimiteSimulado=limite;
        try{
          var curto=new Selecao();await curto.CapturarAutomatico();await curto.ValidarParaEnvio();
          try{await curto.Exchange("Hola");}catch(TraduzError){if(!curto.OferecerLeitura)throw;}
          Exigir(limite<4?pasteCount==0&&f.Valor=="Oi":pasteCount==1&&f.Valor=="Hola","limite nativo "+limite);
        }finally{Campo.LimiteSimulado=Int32.MaxValue;}
      }
      foreach(string caso in mudancas){
        PrepararCampo();f.Valor="Oi Oi!";f.Inicio=3;
        var s=new Selecao();
        await s.CapturarAutomatico();await s.ValidarParaEnvio();
        Mudar(caso,s);
        var antes=f.Valor;
        bool bloqueou=false;
        try{await s.Exchange("Hola");}catch(TraduzError){bloqueou=true;}
        Exigir(bloqueou && !s.Gravando && !s.Aplicado && pasteCount==0 && antes==f.Valor,"antes da escrita "+caso);
      }
      PrepararCampo();f.Valor="Oi Oi!";f.Inicio=3;
      var d=new Selecao();
      await d.CapturarAutomatico();await d.ValidarParaEnvio();await d.Exchange("Hola");
      Exigir(pasteCount==1 && f.Valor=="Oi Hola!" && d.Confirmado && !d.Cancel(),"altera apenas a segunda ocorrência");
    }
    static async Task Conferencia(){
      foreach(string caso in new[]{"quebra extra","duas fontes","original com quebra","quebra removida","quebra duplicada",
          "contexto alterado","fontes discordam","edição posterior","quebra posterior","completo"}){
        PrepararCampo();
        string fim=caso=="original com quebra"||caso=="quebra removida"?"!\n":"!";
        f.Inicio=2;f.Valor="A Oi"+fim;
        var d=new Selecao();await d.CapturarAutomatico();await d.ValidarParaEnvio();
        int lidas=0;
        Campo.SimularDepois=()=>{
          string parcial="A Hol"+fim;
          var l=new Campo{Id=f.Id,Valor=parcial+"\r\n"};
          lidas++;
          if(caso=="duas fontes")l.ValorAlternativo=parcial;
          if(caso=="quebra removida")l.Valor=parcial.TrimEnd('\n');
          if(caso=="quebra duplicada")l.Valor+="\n";
          if(caso=="contexto alterado")l.Valor="A Hol?\r\n";
          if(caso=="fontes discordam")l.ValorAlternativo="A Ho!\n";
          if(caso=="edição posterior"&&lidas>3)l.Valor="A Hol! x\n";
          if(caso=="quebra posterior"&&lidas>3)l.Valor=parcial;
          if(caso=="completo")l.Valor=f.Valor+"\r\n";
          return l;
        };
        await d.Exchange("Hola");
        var esperado=caso=="quebra extra"||caso=="duas fontes"||caso=="original com quebra"?Resultado.Truncado:
          caso=="completo"?Resultado.Confirmado:Resultado.SemLeitura;
        Exigir(d.ResultadoFinal==esperado&&pasteCount==1&&
          (esperado!=Resultado.Truncado||lidas>=3),"corte no fim do documento · "+caso);
      }
      foreach(string caso in new[]{"original","troca","provedores discordam","contexto alterado","quebra removida"}){
        PrepararCampo("Oi amigo");
        if(caso=="contexto alterado")f.Valor+=" !";
        if(caso=="quebra removida")f.Valor+="\n";
        var d=new Selecao();
        await d.CapturarAutomatico();await d.ValidarParaEnvio();
        ignore=caso=="original";
        Campo.SimularDepois=()=>{
          var l=Foto();
          if(caso=="provedores discordam")l.ValorAlternativo="Oi amigo";
          if(caso=="contexto alterado")l.Valor=l.Valor.Replace(" !","\u00a0!");
          if(caso=="quebra removida")l.Valor=l.Valor.TrimEnd('\n');
          return l;
        };
        await d.Exchange("Oi\u00a0amigo");
        var esperado=caso=="troca"?Resultado.Confirmado:caso=="original"?Resultado.Inalterado:Resultado.SemLeitura;
        Exigir(d.ResultadoFinal==esperado&&(d.Comprovante("Oi\u00a0amigo")!=null)==(caso=="troca")&&
          pasteCount==1,"espaços e contexto · "+caso);
      }
      foreach(string caso in new[]{"cortado","cursor","atraso","quebra do editor","erro de leitura","edição posterior",
          "ignorado","prazo após três","prazo após duas","outro campo","padrões divergentes","convergência"}){
        PrepararCampo();int lidas=0;ignore=caso=="ignorado"||caso.StartsWith("prazo");
        Campo.SimularDepois=()=>{
          lidas++;
          if(caso=="prazo após três"&&lidas==3||caso=="prazo após duas"&&lidas==2)
            System.Threading.Thread.Sleep(860);
          if(caso=="erro de leitura"||caso=="atraso"&&lidas<3)return null;
          var l=new Campo{Id=f.Id,Valor=f.Valor,Vazio=true};
          if(caso=="cortado")l.Valor="Hol";
          if(caso=="outro campo")l.Id="B";
          if(caso=="edição posterior")l.Valor+="!";
          if(caso=="quebra do editor")l.Valor="Hola\u00a0amigo\r\n";
          if(caso=="padrões divergentes"||caso=="convergência"&&lidas<3)l.ValorAlternativo="Oi";
          return l;
        };
        var d=new Selecao();
        await d.CapturarAutomatico();await d.ValidarParaEnvio();await d.Exchange("Hola amigo");
        var esperado=caso=="cortado"?Resultado.Truncado:caso=="ignorado"||caso=="prazo após três"?Resultado.Inalterado:
          caso=="prazo após duas"||caso=="erro de leitura"||caso=="edição posterior"||caso=="outro campo"||caso=="padrões divergentes"
          ?Resultado.SemLeitura:Resultado.Confirmado;
        Exigir(d.ResultadoFinal==esperado && pasteCount==1 && lidas>0 &&
          (caso!="convergência"||lidas>=3),"conferência "+caso);
      }
      Campo.Simular=Campo.SimularDepois=null;
    }
  }
}
