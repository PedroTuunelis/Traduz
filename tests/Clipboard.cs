using System;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Traduz {
  internal sealed partial class Campo {
    internal sealed partial class Edicao {
      internal static Campo simulado;
      internal static int de,ate,substituicoes;
      internal static bool negarGancho,negarSelecao,negarTroca;
      internal static Action aoSelecionar;
      internal static uint ultima;
      internal static void Evento(uint evento=0x800E,int objeto=-4){
        if(vigente!=null)vigente.Mudanca(evento,vigente.controle,objeto);
      }
      internal static void Preparar(Campo c){
        if(vigente!=null)vigente.Dispose();
        simulado=c;de=c.Inicio;ate=de+c.Trecho.Length;
        substituicoes=0;ultima=1;aoSelecionar=null;
        negarGancho=negarSelecao=negarTroca=false;
      }
      bool Instalar(){return !negarGancho;}
      void Remover(){}
      bool Editavel(){
        return processo==315&&thread==22&&janela==new IntPtr(77)&&simulado!=null&&
          simulado.Editavel&&simulado.Controle==controle&&Traduz.Selecao.EditavelSimulado();
      }
      static bool UltimaEntrada(out uint tempo){tempo=ultima;return true;}
      bool Selecao(int a,int b){return de==a&&ate==b;}
      bool Conteudo(string esperado){return simulado.Valor==esperado;}
      bool Selecionar(int a,int b){
        if(!negarSelecao){de=a;ate=b;}
        if(aoSelecionar!=null)aoSelecionar();
        return true;
      }
      bool Substituir(string original){
        substituicoes++;
        if(!negarTroca){
          simulado.Valor=simulado.Valor.Remove(de,ate-de).Insert(de,original);
          de=ate=de+original.Length;
        }
        return true;
      }
    }
  }
  // Nenhuma chamada à área de transferência ou ao teclado do Windows nos testes.
  internal sealed partial class Selecao {
    static readonly IntPtr active=new IntPtr(77);
    static bool hasFocus=true,esc,ignore;
    static int pasteCount,estilo=0x40000000;
    static string classe="Edit",titulo="documento";
    static Campo f;
    internal static uint? EventosAceitos;
    static Action duranteEntrada;
    // Sombra local. Compilações de teste não podem acessar o clipboard real.
    sealed class CopiaRecente:IDisposable {
      public static string caso;
      public static int envios,fechou;
      public bool PodeRestaurar{get{return caso!="irrecuperável";}}
      public static bool restaurar;
      public static string texto="Mensagem 👋";
      public static CopiaRecente Preparar(int id,IntPtr janela){
        restaurar=false;
        return caso=="ocupada"||id!=315||janela!=active?null:new CopiaRecente();
      }
      public bool Pronta(){return caso!="outra cópia";}
      public bool Mudou{get{return envios==1&&caso!="sem cópia";}}
      public string Ler(){return caso=="vazia"?"  ":caso=="outra janela"?null:texto;}
      public bool Conferir(bool corroborada){
        restaurar=corroborada&&caso!="concorrente";return caso!="concorrente";
      }
      public void Dispose(){fechou++;}
    }
    static uint SendInput(uint n,KEY[] a,int size){
      if(CopiaRecente.caso!=null){
        if(n!=4||a.Length!=4||a[0].vk!=17||a[1].vk!=67||a[2].vk!=67||a[3].vk!=17||
           a[0].flags!=0||a[1].flags!=0||a[2].flags!=2||a[3].flags!=2)throw new Exception("Combinação imprevista");
        CopiaRecente.envios++;
        if(CopiaRecente.caso=="mudou")titulo="outra conversa";
        return 4;
      }
      if(size!=40||Marshal.OffsetOf(typeof(KEY),"vk").ToInt32()!=8||
          Marshal.OffsetOf(typeof(KEY),"extra").ToInt32()!=24||n!=a.Length||n==0||n>1024||n%2!=0)
        throw new Exception("Layout x64 inválido");
      var sb=new StringBuilder();
      for(int i=0;i<n;i+=2){
        if(a[i].type!=1||a[i+1].type!=1||a[i].vk!=0||a[i+1].vk!=0||
            a[i].flags!=4||a[i+1].flags!=6||a[i].scan!=a[i+1].scan||Char.IsControl((char)a[i].scan))
          throw new Exception("Atalho ou tecla de controle durante inserção");
        sb.Append((char)a[i].scan);
      }
      if(duranteEntrada!=null)duranteEntrada();
      uint aceitos=Math.Min(n,EventosAceitos??n);
      EventosAceitos=null;
      if(!ignore&&aceitos>0){
        int tamanho=(int)((aceitos+1)/2);
        f.Valor=f.Esperado(sb.ToString(0,tamanho));
        Campo.Edicao.de=Campo.Edicao.ate=f.Inicio+tamanho;
        for(int i=0;i<tamanho;i++)Campo.Edicao.Evento();
      }
      pasteCount++;return aceitos;
    }
    static bool segurando;
    static short GetAsyncKeyState(int key){return (short)(((key==27&&esc)||(key==18&&segurando))?-32768:0);}
    static IntPtr GetForegroundWindow(){return active;}
    static uint GetWindowThreadProcessId(IntPtr w,out int id){id=315;return 22;}
    static bool GetGUIThreadInfo(uint tid,ref GUI i){i.focus=hasFocus?active:IntPtr.Zero;return true;}
    static int GetWindowText(IntPtr w,StringBuilder b,int len){b.Append(titulo);return titulo.Length;}
    static int GetClassName(IntPtr w,StringBuilder b,int len){b.Append(classe);return classe.Length;}
    static IntPtr Style(IntPtr w,int n){return new IntPtr(estilo);}
    internal static bool EditavelSimulado(){return classe=="Edit"&&estilo==0x40000000;}
    static void Exigir(bool ok,string nome){
      if(!ok)throw new Exception(nome);
      Console.WriteLine("OK "+nome);
    }
    static Campo Foto(){
      return new Campo{Id=f.Id,Editavel=f.Editavel,Inicio=f.Inicio,Valor=f.Valor,Trecho=f.Trecho,Vazio=f.Vazio,
        IntervaloSimulado=f.IntervaloSimulado,Controle=f.Controle};
    }
    static void PrepararCampo(string texto="Oi"){
      hasFocus=true;esc=ignore=false;estilo=0x40000000;classe="Edit";titulo="documento";
      pasteCount=0;duranteEntrada=null;EventosAceitos=null;
      f=new Campo{Id="A",Editavel=true,Inicio=0,Valor=texto,Trecho=texto};
      Campo.Edicao.Preparar(f);
      Campo.Simular=Foto;Campo.SimularDepois=null;
    }
    static async Task Copias(){
      // Mudanças simultâneas nunca entram na seleção. O simulador só admite
      // entrada Unicode, falhando em qualquer tentativa de Ctrl+C, Ctrl+V ou Enter.
      foreach(string etapa in new[]{"captura","espera","releitura","entrada","conferência"}){
        PrepararCampo("Olá 👋");
        string copia="anterior";
        var d=new Selecao();
        if(etapa=="captura")Campo.Simular=()=>{copia="nova";return Foto();};
        await d.CapturarAutomatico();
        await d.ValidarParaEnvio();
        if(etapa=="espera")copia="nova";
        if(etapa=="releitura")Campo.Simular=()=>{copia="nova";return Foto();};
        if(etapa=="entrada")duranteEntrada=()=>{copia="nova";};
        if(etapa=="conferência")Campo.SimularDepois=()=>{copia="nova";return Foto();};
        await d.Exchange("¡Hola! 👋");
        bool repetiu=false;
        try{await d.Exchange("de novo");repetiu=true;}catch(TraduzError){}
        Exigir(d.Confirmado && !repetiu && pasteCount==1 && d.Text=="Olá 👋" &&
          f.Valor=="¡Hola! 👋" && copia=="nova","cópia concorrente simulada na "+etapa);
      }
    }
    static async Task Limites(){
      foreach(string texto in new[]{new string('a',510)+"👋",new string('a',511)+"👋",
          new string('a',6000),"Oi\r\nbem?","dois\u2028trechos","nome\ufffc","A\tB"}){
        bool curta=texto.Length==512;
        PrepararCampo(texto);
        var d=new Selecao();
        bool ler=await d.CapturarAutomatico();
        await d.ValidarParaEnvio();
        bool bloqueou=false;
        try{await d.Exchange("Hola");}catch(TraduzError){bloqueou=true;}
        Exigir(d.Text==Campo.Normal(texto)&&ler==!curta&&bloqueou==ler&&pasteCount==(curta?1:0)&&
          f.Valor==(curta?"Hola":texto),"origem UTF-16 "+texto.Length+" leitura "+ler);
      }
      foreach(string texto in new[]{new string('x',512),new string('x',513),"A\nB","A\rB","A\u2029B",
          "A\tB","A\u0000B","A\ufffcB","A\ud812","A\udc01","  ",""}){
        bool curta=texto.Length==512;
        PrepararCampo();
        var d=new Selecao();
        await d.CapturarAutomatico();await d.ValidarParaEnvio();
        bool bloqueou=false;
        try{await d.Exchange(texto);}catch(TraduzError){bloqueou=true;}
        Exigir(bloqueou==!curta && d.OferecerLeitura==bloqueou && pasteCount==(curta?1:0) &&
          f.Valor==(curta?texto:"Oi"),"resultado UTF-16 "+texto.Length+" painel "+bloqueou);
      }
    }
    static async Task EntradaIncompleta(){
      foreach(uint aceitos in new uint[]{0,1,3,4,7}){
        PrepararCampo();EventosAceitos=aceitos;
        var s=new Selecao();
        await s.CapturarAutomatico();await s.ValidarParaEnvio();
        int erros=0;
        for(int i=0;i<2;i++)try{await s.Exchange("Hola");}catch(TraduzError){erros++;}
        Exigir(erros==2&&s.Gravando&&!s.Aplicado&&!s.Confirmado&&s.Comprovante("Hola")==null&&
          s.InsercaoParcial==(aceitos>0)&&s.Text=="Oi"&&pasteCount==1&&
          f.Valor==(aceitos==0?"Oi":"Hola".Substring(0,(int)((aceitos+1)/2))),
          "SendInput sem repetição, eventos aceitos "+aceitos);
      }
    }
    static async Task CopiaAlternativa(){
      foreach(var caso in new[]{"válida","sem confirmar","outra janela","prévia cancelada","ocupada","irrecuperável","outra cópia","sem cópia","mudou","concorrente","vazia","senha","outro foco","desfazer","cancelada","tardio"}){
        PrepararCampo();
        CopiaRecente.caso=caso;CopiaRecente.envios=CopiaRecente.fechou=0;
        int consultas=0;
        Campo.Simular=()=>{
          consultas++;
          if(caso=="senha")throw new TraduzError("senha");
          string id=caso=="outro foco"&&consultas>1||caso=="tardio"&&consultas>=4?"B":"A";
          return new Campo{SolicitaCopia=true,Id=id};
        };
        try{
          var d=new Selecao();
          bool autorizado=false,leitura=false;
          try{
            if(caso=="cancelada")d.Cancel();
            leitura=await d.CapturarAutomatico(caso=="desfazer");
            Exigir(d.PrecisaConfirmar&&!CopiaRecente.restaurar,"cópia sem trecho exige prévia · "+caso);
            if(caso=="prévia cancelada")d.Cancel();
            if(caso!="sem confirmar")d.AutorizarPrevia();
            await d.ValidarParaEnvio();
            autorizado=true;
          }catch(TraduzError){}
          bool acionou=caso=="válida"||caso=="sem confirmar"||caso=="outra janela"||caso=="prévia cancelada"||
            caso=="sem cópia"||caso=="mudou"||caso=="concorrente"||caso=="vazia"||caso=="tardio";
          if(autorizado){
            Exigir(leitura&&d.SomenteLeitura&&d.Text=="Mensagem 👋","texto obtido da nova cópia");
            bool negou=false;
            try{await d.Exchange("¡Hola!");}catch(TraduzError){negou=true;}
            Exigir(negou,"cópia jamais permite escrever");
          }
          Exigir(autorizado==(caso=="válida")&&CopiaRecente.envios==(acionou?1:0)&&
            (!acionou||CopiaRecente.fechou==1)&&pasteCount==0,"cópia protegida · "+caso);
        }finally{CopiaRecente.caso=null;}
      }
      foreach(string trecho in new[]{"Mensagem 👋","Diferente"}){
        PrepararCampo();CopiaRecente.caso="válida";CopiaRecente.envios=0;
        Campo.Simular=()=>new Campo{SolicitaCopia=true,Id="A",Trecho=trecho,Valor=trecho,Inicio=0};
        try{
          var d=new Selecao();bool aceitou=false;
          try{await d.CapturarAutomatico();await d.ValidarParaEnvio();aceitou=true;}catch(TraduzError){}
          Exigir(aceitou==(trecho==CopiaRecente.texto)&&CopiaRecente.restaurar==aceitou&&
            !d.PrecisaConfirmar&&CopiaRecente.envios==1&&pasteCount==0,
            "só restaura cópia corroborada · "+(aceitou?"idêntica":"divergente"));
        }finally{CopiaRecente.caso=null;}
      }
    }
    static async Task Run(){
      await CopiaAlternativa();
      await Copias();await Limites();await Captura();await Recuperacao();await Revalidar();await Escrita();
      await EntradaIncompleta();await Conferencia();await DesfazerEmUmClique();
    }
    public static void Main(){Run().GetAwaiter().GetResult();}
  }
}
