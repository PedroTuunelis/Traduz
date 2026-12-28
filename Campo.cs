using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
#if !TEST
using System.Windows.Automation;
using System.Windows.Automation.Text;
#endif

namespace Traduz {
  // Só a seleção é enviada. As posições e o valor local servem para conferir o destino.
  internal sealed partial class Campo {
#if TEST
    internal static int LimiteSimulado=Int32.MaxValue;
    internal static int Limite(IntPtr controle){return LimiteSimulado;}
#else
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageTimeoutW")]
    static extern IntPtr EnviarComPrazo(IntPtr controle,uint mensagem,IntPtr w,IntPtr l,uint flags,uint ms,out UIntPtr resultado);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool IsWindowUnicode(IntPtr controle);
    internal static int Limite(IntPtr controle){
      // EM_GETLIMITTEXT em Edit e RichEdit Unicode. Falha de consulta admite só prévia.
      UIntPtr valor;
      if(!IsWindowUnicode(controle)||EnviarComPrazo(controle,0x00D5,IntPtr.Zero,IntPtr.Zero,0x22,80,out valor)==IntPtr.Zero)return 0;
      return (int)Math.Min((ulong)Int32.MaxValue,valor.ToUInt64());
    }
#endif
#if !TEST
    [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode)]
    static extern IntPtr ConsultarTexto(IntPtr controle,uint msg,IntPtr w,System.Text.StringBuilder l,uint flags,uint ms,out UIntPtr r);
    [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode)]
    static extern IntPtr EnviarTexto(IntPtr controle,uint msg,IntPtr w,string l,uint flags,uint ms,out UIntPtr r);
    // RichEdit do Bloco de Notas pode corromper sequências VK_PACKET. Use uma
    // única edição Unicode desfeita pelo próprio editor. As mensagens são < WM_USER.
    internal bool ConfereRichEdit(IntPtr controle){
      if(!Editavel||!PosicaoValida||Valor.Length>MaxLocal||!IsWindowUnicode(controle))return false;
      UIntPtr resposta;
      var texto=new System.Text.StringBuilder(MaxLocal*2+2);
      if(ConsultarTexto(controle,0x0D,new IntPtr(texto.Capacity),texto,0x23,150,out resposta)==IntPtr.Zero||
         resposta.ToUInt64()>=(ulong)(texto.Capacity-1)||Normal(texto.ToString())!=Valor)return false;
      // RichEdit 2+ conta CR como uma posição, inclusive quando WM_GETTEXT usa CRLF.
      return EnviarComPrazo(controle,0xB0,IntPtr.Zero,IntPtr.Zero,0x23,100,out resposta)!=IntPtr.Zero&&
        resposta.ToUInt64()==(ulong)(Inicio|((Inicio+Trecho.Length)<<16));
    }
    internal static bool TrocarRichEdit(IntPtr controle,string texto){
      UIntPtr r;
      return EnviarTexto(controle,0xC2,new IntPtr(1),texto,0x23,400,out r)!=IntPtr.Zero;
    }
#endif
    internal static bool Nativo(string classe){
      return String.Equals(classe,"Edit",StringComparison.OrdinalIgnoreCase) ||
        classe!=null && classe.StartsWith("RichEdit",StringComparison.OrdinalIgnoreCase);
    }
    internal static bool PodeEditar(bool edit,bool doc,bool raizWeb,bool nativo,bool? valorLeitura,bool? trechoLeitura){
      if(raizWeb||valorLeitura==true||trechoLeitura==true)return false;
      if(edit)return valorLeitura==false||trechoLeitura==false||nativo;
      return doc && trechoLeitura==false && (valorLeitura==false||nativo);
    }
    const int MaxLocal=8192, MaxAposTroca=MaxLocal+512;
    // Uma alteração seguida de Backspace pode deixar o mesmo texto e o mesmo
    // cursor. Só ofereça a ação quando o próprio Edit notificou exatamente as
    // mudanças da entrada Unicode. Nenhuma tecla ou cópia é monitorada.
    internal sealed partial class Edicao : IDisposable {
#if !TEST
      [ThreadStatic]
#endif
      static Edicao vigente;
      readonly IntPtr janela,controle;
      readonly int inicio,fim,processo;
      readonly uint thread;
      readonly System.Diagnostics.Stopwatch idade=System.Diagnostics.Stopwatch.StartNew();
      int alteracoes,reservada;
      bool confirmada;
      Edicao(Campo origem,int pid,uint tid,IntPtr pai,int tamanho){
        processo=pid;thread=tid;janela=pai;controle=origem.Controle;
        inicio=origem.Inicio;fim=inicio+tamanho;
      }
      internal static Edicao Observar(Campo origem,int pid,uint tid,IntPtr pai,IntPtr foco,int tamanho){
        if(vigente!=null)vigente.Dispose();
        if(pid<=0||tid==0||pai==IntPtr.Zero||foco==IntPtr.Zero||origem.Controle!=foco||
           !origem.PosicaoValida||!origem.Editavel||origem.Valor.IndexOf('\n')>=0)return null;
        var e=new Edicao(origem,pid,tid,pai,tamanho);
        try{
          if(!e.Editavel()||!e.Selecao(e.inicio,e.inicio+origem.Trecho.Length)||!e.Conteudo(origem.Valor))return null;
          vigente=e;
          if(e.Instalar())return e;
        }catch(Exception){ /* Falha no recurso opcional não invalida a troca. */ }
        e.Dispose();return null;
      }
      public void Dispose(){
        if(vigente!=this)return;
        vigente=null;
        Remover();
      }
      void Mudanca(uint evento,IntPtr hwnd,int objeto){
        if(evento==0x8005|| // EVENT_OBJECT_FOCUS, inclusive ida e volta
           (hwnd==janela||hwnd==controle)&&(evento==0x8001&&objeto==0||evento==0x800C)||
           hwnd==controle&&(evento==0x800B||evento==0x8001)&&objeto==-8&&confirmada){
          Dispose();return;
        }
        if(hwnd==controle&&evento==0x800E&&objeto==-4&&++alteracoes>fim-inicio)Dispose();
      }
      bool Integra{get{return vigente==this&&idade.ElapsedMilliseconds<15000&&alteracoes==fim-inicio;}}
      internal bool Confirmar(Campo atual,string esperado){
        return confirmada=Integra&&atual.Controle==controle&&atual.Valor==esperado&&
          (atual.ValorAlternativo==null||atual.ValorAlternativo==esperado)&&
          Editavel()&&Selecao(fim,fim)&&Conteudo(esperado);
      }
      internal bool Disponivel{get{return confirmada&&Integra&&System.Threading.Volatile.Read(ref reservada)==0;}}
      internal bool Reservar(){return Disponivel&&System.Threading.Interlocked.Exchange(ref reservada,1)==0;}
      void RecolherSeIntacto(string valor,Func<bool> destino){
        // Se a troca foi recusada, não deixar o trecho sob a próxima tecla.
        if(Integra&&destino()&&Editavel()&&Conteudo(valor)&&Selecao(inicio,fim))Selecionar(fim,fim);
      }
      internal bool Restaurar(string valor,string traducao,string original,Func<bool> destino,System.Threading.CancellationToken token){
        if(!confirmada||!Integra||reservada!=1||fim>valor.Length||traducao.Length!=fim-inicio||
           String.CompareOrdinal(valor,inicio,traducao,0,traducao.Length)!=0)return false;
        string esperado=valor.Remove(inicio,traducao.Length).Insert(inicio,original);
        uint antes,agora;
        if(token.IsCancellationRequested||!destino()||!Editavel()||!UltimaEntrada(out antes)||esperado.Length>Limite(controle)||
           !Conteudo(valor)||!Selecao(fim,fim)||!destino()||!Integra||!UltimaEntrada(out agora)||agora!=antes||
           token.IsCancellationRequested)return false;
        // Endereçar unicamente o HWND verificado. Nenhum SendInput, Ctrl+Z ou
        // WM_SETTEXT. Mesmo após EM_SETSEL o intervalo pode ter sido recusado.
        if(!Selecionar(inicio,fim))return false;
        if(!Editavel()||esperado.Length>Limite(controle)||!Conteudo(valor)||!Selecao(inicio,fim)||!destino()||!Integra||
           !UltimaEntrada(out agora)||agora!=antes||token.IsCancellationRequested){
          RecolherSeIntacto(valor,destino);
          return false;
        }
        if(!Substituir(original))return false; // entrega incerta, nunca repetir
        if(Editavel()&&Conteudo(esperado)&&Selecao(inicio+original.Length,inicio+original.Length))return true;
        RecolherSeIntacto(valor,destino);
        return false;
      }
#if !TEST
      delegate void Notificacao(IntPtr gancho,uint evento,IntPtr hwnd,int objeto,int filho,uint tid,uint tempo);
      [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr modulo,Notificacao acao,int pid,uint tid,uint flags);
      [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr gancho);
      [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RealGetWindowClass(IntPtr hwnd,System.Text.StringBuilder nome,uint max);
      [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr Estilo(IntPtr hwnd,int indice);
      [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hwnd);
      [StructLayout(LayoutKind.Sequential)] struct Entrada {public uint tamanho,tempo;}
      [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Entrada entrada);
      [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode)]
      static extern IntPtr LerTexto(IntPtr hwnd,uint msg,IntPtr w,System.Text.StringBuilder texto,uint flags,uint ms,out UIntPtr resultado);
      [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode)]
      static extern IntPtr TrocarTexto(IntPtr hwnd,uint msg,IntPtr w,string texto,uint flags,uint ms,out UIntPtr resultado);
      static readonly Notificacao receber=(gancho,evento,hwnd,objeto,filho,tid,tempo)=>{
        var e=vigente;
        if(e!=null&&e.gancho==gancho)e.Mudanca(evento,hwnd,objeto);
      };
      IntPtr gancho;
      System.Windows.Forms.Timer prazo;
      bool Instalar(){
        // WINEVENT_OUTOFCONTEXT, na thread com a fila de mensagens da bandeja.
        gancho=SetWinEventHook(0x8001,0x800E,IntPtr.Zero,receber,processo,thread,0);
        if(gancho==IntPtr.Zero)return false;
        prazo=new System.Windows.Forms.Timer{Interval=15000};
        prazo.Tick+=(sender,args)=>Dispose();
        prazo.Start();return true;
      }
      void Remover(){
        if(gancho!=IntPtr.Zero)UnhookWinEvent(gancho);
        if(prazo!=null)prazo.Dispose();
      }
      bool Editavel(){
        int pid;
        UIntPtr mascara;
        var nome=new System.Text.StringBuilder(64);
        long estilo=Estilo(controle,-16).ToInt64();
        return estilo!=0&&(estilo&(0x08000000|0x800|0x20|0x2000|0x18))==0&&
          GetWindowThreadProcessId(controle,out pid)==thread&&pid==processo&&GetAncestor(controle,2)==janela&&
          IsWindowEnabled(controle)&&IsWindowUnicode(controle)&&RealGetWindowClass(controle,nome,64)>0&&
          String.Equals(nome.ToString(),"Edit",StringComparison.OrdinalIgnoreCase)&&
          EnviarComPrazo(controle,0xD2,IntPtr.Zero,IntPtr.Zero,0x23,80,out mascara)!=IntPtr.Zero&&mascara==UIntPtr.Zero;
      }
      static bool UltimaEntrada(out uint tempo){
        var e=new Entrada{tamanho=8};
        bool ok=GetLastInputInfo(ref e);tempo=e.tempo;return ok;
      }
      bool Selecao(int de,int ate){
        UIntPtr r;
        // EM_GETSEL devolve duas posições de 16 bits. Todo o campo cabe no limite local.
        return EnviarComPrazo(controle,0xB0,IntPtr.Zero,IntPtr.Zero,0x23,80,out r)!=IntPtr.Zero&&
          r.ToUInt64()==(ulong)(de|(ate<<16));
      }
      bool Conteudo(string esperado){
        UIntPtr r;
        var texto=new System.Text.StringBuilder(esperado.Length+2);
        return LerTexto(controle,0xD,new IntPtr(texto.Capacity),texto,0x23,80,out r)!=IntPtr.Zero&&
          r.ToUInt64()==(ulong)esperado.Length&&texto.ToString()==esperado;
      }
      bool Selecionar(int de,int ate){
        UIntPtr r;
        return EnviarComPrazo(controle,0xB1,new IntPtr(de),new IntPtr(ate),0x23,80,out r)!=IntPtr.Zero;
      }
      bool Substituir(string original){
        UIntPtr r;
        return TrocarTexto(controle,0xC2,new IntPtr(1),original,0x23,80,out r)!=IntPtr.Zero;
      }
#endif
    }
    // Uma única segunda tentativa por leitura, no mesmo objeto de UIA.
    // Nunca reiniciar a captura depois de observar um intervalo ou uma recusa.
    internal sealed class Consulta {
      // O primeiro acesso pode ativar a árvore de acessibilidade do Chromium.
      // O prazo cobre a consulta inteira e não é reiniciado em cada chamada.
      internal const int PrazoMs=1500;
      readonly Action conferir;
      readonly System.Diagnostics.Stopwatch tempo=System.Diagnostics.Stopwatch.StartNew();
      bool repetiu;
      volatile bool encerrada;
      long proximaConferencia;
      internal void Encerrar(){encerrada=true;}
      internal void Verificar(){
        long ms=tempo.ElapsedMilliseconds;
        if(encerrada||ms>=PrazoMs)throw Demora();
        // O provedor pode devolver o controle após uma troca de janela.
        // Confira o destino antes de continuar buscando partes do documento.
        if(conferir!=null&&ms>=proximaConferencia){
          conferir();proximaConferencia=ms+100;
        }
      }
      internal static TraduzError Demora(){return new TraduzError("O campo demorou para responder. Tente de novo.");}
      internal bool Recusada {get;set;}
#if !TEST
      // Um editor confirmado pelo documento ainda não é uma seleção autorizada.
      internal Campo Candidato;
#endif
      internal bool AguardarPonte(){
        Verificar();
        if(tempo.ElapsedMilliseconds>PrazoMs-110)return false;
        System.Threading.Thread.Sleep(55);
        if(conferir!=null)conferir();
        return tempo.ElapsedMilliseconds<PrazoMs;
      }
      internal readonly bool Desfazer;
      internal int Limite {get{return Desfazer?MaxAposTroca:MaxLocal;}}
      internal Consulta(bool desfazer=false,Action verificar=null){Desfazer=desfazer;conferir=verificar;}
      internal T Ler<T>(Func<T> obter){
        Verificar();
        T valor;
        try{valor=obter();}
        catch(Exception ex){
          // UIA_E_ELEMENTNOTAVAILABLE, UIA_E_TIMEOUT, RPC_E_SERVERCALL_RETRYLATER.
          uint erro=unchecked((uint)ex.HResult);
          if(repetiu||tempo.ElapsedMilliseconds>=PrazoMs-60||
             (erro!=0x80040201&&erro!=0x80131505&&erro!=0x8001010A))throw;
          repetiu=true;
          System.Threading.Thread.Sleep(35);
          if(tempo.ElapsedMilliseconds>=PrazoMs)throw;
          if(conferir!=null)conferir();
          Verificar();
          valor=obter();
        }
        Verificar();
        return valor;
      }
    }
    internal string Id, Trecho, Valor, ValorAlternativo;
    internal IntPtr Controle;
    internal bool SolicitaCopia {get;set;}
    internal int Inicio=-1;
    internal bool Editavel, Vazio;
    internal static string Normal(string s){return s==null?null:s.Replace("\r\n","\n").Replace('\r','\n');}
    internal static string SelecaoNormal(string bruto){
      // GetText pode ter truncado no limite, antes de converter CRLF para LF.
      if(bruto!=null && bruto.Length>6000)throw new TraduzError("Selecione até 6.000 caracteres.");
      for(int i=0;bruto!=null&&i<bruto.Length;i++){
        if(!Char.IsSurrogate(bruto[i]))continue;
        if(!Char.IsSurrogatePair(bruto,i))
          throw new TraduzError("Não consegui confirmar a seleção. Selecione um trecho de texto.");
        i++;
      }
      return Normal(bruto);
    }
    internal bool PosicaoValida {
      get {
        return Inicio>=0 && Valor!=null && !String.IsNullOrEmpty(Trecho) &&
          Inicio<=Valor.Length-Trecho.Length && String.CompareOrdinal(Valor,Inicio,Trecho,0,Trecho.Length)==0;
      }
    }
    internal bool Mesmo(Campo b){
      return MesmaSelecao(b)&&Editavel==b.Editavel;
    }
    bool MesmaSelecao(Campo b){
      return b!=null && !String.IsNullOrWhiteSpace(Id) && Id==b.Id && !Vazio && !b.Vazio &&
        PosicaoValida && b.PosicaoValida && Trecho==b.Trecho && Inicio==b.Inicio &&
        Valor==b.Valor;
    }
    internal void Localizar(string antes,string depois,string documento,string valorSimples,bool desfazer=false){
      Inicio=-1;Valor=null;
      int limite=desfazer?MaxAposTroca:MaxLocal;
      // Amostras ou âncoras parciais não distinguem duas ocorrências iguais.
      if(antes==null||depois==null||documento==null||Trecho==null||
          antes.Length>limite||depois.Length>limite||documento.Length>limite)return;
      antes=Normal(antes);depois=Normal(depois);documento=Normal(documento);
      string partes=antes+Trecho+depois;
      // Só descarte uma quebra externa à seleção, corroborada pelas partes
      // do intervalo ou pelo valor do controle. Preserve quebras selecionadas.
      if(documento!=partes && documento!=partes+"\n" &&
          !(depois.EndsWith("\n",StringComparison.Ordinal) && partes==documento+"\n"))return;
      if(valorSimples!=null){
        if(valorSimples.Length>limite)return;
        string simples=Normal(valorSimples);
        if(simples==partes || (depois.EndsWith("\n",StringComparison.Ordinal) && partes==simples+"\n"))
          partes=simples;
        else return;
      }
      Inicio=antes.Length;Valor=partes;
    }
    internal string Esperado(string nova){
      if(Valor==null||!PosicaoValida)return null;
      return Valor.Remove(Inicio,Trecho.Length).Insert(Inicio,Normal(nova));
    }
    // O StringInfo do .NET Framework separa modificadores, bandeiras e sequências
    // com ZWJ. O ICU do Windows reconhece os limites dos grafemas em UTF-16.
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("icu.dll")] static extern IntPtr ubrk_open(int tipo,IntPtr cultura,IntPtr texto,int tamanho,ref int erro);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("icu.dll")] static extern byte ubrk_isBoundary(IntPtr iterador,int indice);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("icu.dll")] static extern void ubrk_close(IntPtr iterador);
    static bool LimiteSimples(string s,int i){
      // O contexto já tem finais de linha normalizados. Antes de U+0300 não há
      // marcas combinantes. Preserve textos latinos em sistemas sem ICU.
      return i==0||i==s.Length||s[i-1]<'\u0300'&&s[i]<'\u0300';
    }
    internal bool ExtremosInteiros(string trecho){
      if(!PosicaoValida)return false;
      string valor=trecho==Trecho?Valor:Esperado(trecho);
      int fim=Inicio+trecho.Length;
      if(LimiteSimples(valor,Inicio)&&LimiteSimples(valor,fim))return true;
      var texto=GCHandle.Alloc(valor,GCHandleType.Pinned);
      try{
        int erro=0;
        var iterador=ubrk_open(0,IntPtr.Zero,texto.AddrOfPinnedObject(),valor.Length,ref erro);
        if(iterador==IntPtr.Zero)return false;
        try{
          return erro<=0&&ubrk_isBoundary(iterador,Inicio)!=0&&ubrk_isBoundary(iterador,fim)!=0;
        }finally{ubrk_close(iterador);}
      }catch(DllNotFoundException){return false;}
      catch(EntryPointNotFoundException){return false;}
      finally{texto.Free();}
    }
    // Alguns provedores incluem uma quebra extra no fim do documento.
    // Uma quebra que já existia no campo, porém, não pode desaparecer.
    internal static bool Equivalente(string lido,string esperado){
      if(lido==null||esperado==null)return false;
      lido=Normal(lido);esperado=Normal(esperado);
      return lido==esperado || lido==esperado+"\n";
    }
    // A tolerância a espaços inseparáveis vale só dentro da troca. Se o
    // provedor ainda devolve o original, isso não comprova uma inserção.
    internal string TrechoGravado(string lido,string enviado){
      lido=Normal(lido);
      if(lido==null||!PosicaoValida||lido.Length<Inicio+enviado.Length||Equivalente(lido,Valor))return null;
      string trecho=lido.Substring(Inicio,enviado.Length);
      return trecho.Replace('\u00a0',' ')==enviado.Replace('\u00a0',' ')&&
        Equivalente(lido,Esperado(trecho))?trecho:null;
    }
#if TEST
    internal static Func<Campo> Simular;
    internal static Func<Campo> SimularDepois;
    internal bool ConfirmarOrigem(int pid,IntPtr janela,IntPtr nativo){
      var outro=Simular==null?null:Simular();
      return outro!=null&&outro.SolicitaCopia&&outro.Id==Id&&!outro.Vazio;
    }
    internal Task<Campo> DepoisDaEscrita(){
      var ler=SimularDepois??Simular;
      return Task.FromResult(ler==null?null:ler());
    }
    internal int? IntervaloSimulado;
    static Campo LerAgora(int pid,IntPtr janela,IntPtr nativo,Consulta consulta){
      return Simular==null?null:consulta.Ler(Simular);
    }
    internal bool MesmoIntervalo(Campo atual,Consulta consulta=null){
      if(!IntervaloSimulado.HasValue)return atual!=null&&!atual.IntervaloSimulado.HasValue;
      return atual!=null&&Id==atual.Id&&Trecho==atual.Trecho&&
        IntervaloSimulado==atual.IntervaloSimulado;
    }
#else
    // Após a substituição o cursor costuma estar recolhido. O editor pode
    // deixar de expor GetSelection e continuar expondo o valor acessível.
    internal Campo Conteudo(AutomationElement e){
      if(e==null||String.IsNullOrEmpty(Id))return null;
      var a=e.Current;
      if(a.IsPassword||!a.IsEnabled)return null;
      int[] rt=e.GetRuntimeId();
      if(rt==null||rt.Length==0)return null;
      var atual=new Campo{Id=a.ProcessId+"/"+String.Join(".",rt)};
      if(atual.Id!=Id)return atual;
      object o;
      // Inclui o contexto local e a possível expansão da tradução.
      const int limite=MaxAposTroca;
      if(a.ControlType!=ControlType.Document && e.TryGetCurrentPattern(ValuePattern.Pattern,out o)){
        var padrao=((ValuePattern)o).Current;
        var v=padrao.Value;
        if(v!=null && v.Length<=limite)atual.Valor=Normal(v);
        try{
          if(a.ControlType==ControlType.Edit&&!padrao.IsReadOnly)atual.Controle=new IntPtr(a.NativeWindowHandle);
        }catch(Exception){ /* A ausência do HWND impede só o desfazer imediato. */ }
      }
      // Alguns editores atualizam TextPattern antes de ValuePattern. Não
      // conclua que a edição foi ignorada se as fontes estiverem divergindo.
      if(e.TryGetCurrentPattern(TextPattern.Pattern,out o)){
        var v=((TextPattern)o).DocumentRange.GetText(limite+1);
        if(v!=null && v.Length<=limite){
          if(atual.Valor==null)atual.Valor=Normal(v);
          else atual.ValorAlternativo=Normal(v);
        }
      }
      return atual;
    }
    internal Task<Campo> DepoisDaEscrita(){
      return Task.Run(()=>{
        try{
          var e=AutomationElement.FocusedElement;
          if(e==null||!e.Current.HasKeyboardFocus)return null;
          return Conteudo(e);
        }catch(Exception){return null;}
      });
    }
    static TextPattern PadraoTexto(AutomationElement e,Consulta consulta){
      return consulta.Ler(()=>{
        object padrao;
        return e.TryGetCurrentPattern(TextPattern.Pattern,out padrao)?(TextPattern)padrao:null;
      });
    }
    // O Chromium pode expor zero filhos para uma seleção dentro de um link
    // ou para um parágrafo com menção não editável. Não achate vários nós
    // de texto numa única inserção. Um trecho simples vizinho continua válido.
    static bool TextoWebSimples(AutomationElement editor,TextPatternRange r,Consulta consulta){
      var elemento=consulta.Ler(r.GetEnclosingElement);
      var walker=TreeWalker.RawViewWalker;
      for(int i=0;elemento!=null&&i<8;i++){
        var tipo=elemento.Current.ControlType;
        if(tipo==ControlType.Text)return true;
        if(tipo!=ControlType.Group&&(tipo!=ControlType.Edit||!Automation.Compare(elemento,editor)))return false;
        var filho=consulta.Ler(()=>walker.GetFirstChild(elemento));
        if(filho==null)return tipo==ControlType.Edit;
        if(consulta.Ler(()=>walker.GetNextSibling(filho))!=null)return false;
        elemento=filho;
      }
      return false;
    }
    bool SobrepoeMencao(){
      // Uma menção isolada pode aparecer como um único nó de texto comum.
      foreach(System.Text.RegularExpressions.Match m in
          System.Text.RegularExpressions.Regex.Matches(Valor,@"(?<![\w.+-])@[\w-]+(?:\.[\w-]+)*")){
        if(m.Index<Inicio+Trecho.Length&&m.Index+m.Length>Inicio)return true;
      }
      return false;
    }
    internal static Campo LerElemento(AutomationElement e,int pid,Consulta consulta=null){
      if(consulta==null)consulta=new Consulta();
      var a=e.Current;
      if(a.IsPassword)throw new TraduzError("Campos de senha são protegidos.");
      if(a.ProcessId!=pid)return null;
      var tp=PadraoTexto(e,consulta);
      if(tp==null||consulta.Ler(()=>tp.SupportedTextSelection)==SupportedTextSelection.None)return null;
      var selecoes=consulta.Ler(tp.GetSelection);
      if(selecoes==null)return null;
      if(selecoes.Length==0)return new Campo{Vazio=true};
      if(selecoes.Length!=1)throw new TraduzError("Selecione apenas um trecho.");
      var r=selecoes[0];
      // Um cursor recolhido não autoriza ler a linha ou a consulta, nem na Pesquisa.
      if(consulta.Ler(()=>r.CompareEndpoints(TextPatternRangeEndpoint.Start,r,TextPatternRangeEndpoint.End))>=0)
        return new Campo{Vazio=true};
      string texto=SelecaoNormal(consulta.Ler(()=>r.GetText(6001)));
      if(String.IsNullOrWhiteSpace(texto))return new Campo{Vazio=true};
      var f=new Campo{Trecho=texto};
      try{
        int[] rt=consulta.Ler(e.GetRuntimeId);
        if(rt==null||rt.Length==0)return f;
        f.Id=a.ProcessId+"/"+String.Join(".",rt);
        var tipo=a.ControlType;
        bool edit=tipo==ControlType.Edit,doc=tipo==ControlType.Document;
        // Em leitura, o intervalo basta. Não consultar o restante da página.
        if(!a.IsEnabled||(!edit&&!doc)||a.AutomationId=="RootWebArea"||texto.Length>512)return f;
        bool nativo=a.NativeWindowHandle!=0 && Nativo(a.ClassName);
        object o;
        ValuePattern valor=e.TryGetCurrentPattern(ValuePattern.Pattern,out o)?(ValuePattern)o:null;
        bool? valorLeitura=valor==null?(bool?)null:valor.Current.IsReadOnly;
        if(valorLeitura==true)return f;
        var atributo=r.GetAttributeValue(TextPattern.IsReadOnlyAttribute);
        if(atributo==TextPattern.MixedAttributeValue ||
            !PodeEditar(edit,doc,false,nativo,valorLeitura,atributo as bool?))return f;
        // Não substituir menções, objetos ou trechos com formatação mista identificável.
        if(r.GetChildren().Length!=0 || r.GetAttributeValue(TextPattern.FontWeightAttribute)==TextPattern.MixedAttributeValue ||
            r.GetAttributeValue(TextPattern.IsItalicAttribute)==TextPattern.MixedAttributeValue)return f;
        bool web=a.FrameworkId=="Chrome";
        if(web&&!TextoWebSimples(e,r,consulta))return f;
        int limite=consulta.Limite;
        var raiz=consulta.Ler(()=>tp.DocumentRange);
        string local=consulta.Ler(()=>raiz.GetText(limite+1));
        if(local==null||local.Length>limite)return f;
        var prefixo=raiz.Clone();
        prefixo.MoveEndpointByRange(TextPatternRangeEndpoint.End,r,TextPatternRangeEndpoint.Start);
        var sufixo=raiz.Clone();
        sufixo.MoveEndpointByRange(TextPatternRangeEndpoint.Start,r,TextPatternRangeEndpoint.End);
        f.Localizar(consulta.Ler(()=>prefixo.GetText(limite+1)),consulta.Ler(()=>sufixo.GetText(limite+1)),local,
          valor==null?null:consulta.Ler(()=>valor.Current.Value),consulta.Desfazer);
        f.Editavel=f.PosicaoValida&&(!web||!f.SobrepoeMencao());
        if(f.Editavel&&edit&&!web&&valorLeitura==false)f.Controle=new IntPtr(a.NativeWindowHandle);
      }catch(TraduzError){throw;}
      catch(Exception){
        // Falha ao obter contexto: preservar somente a leitura positiva da seleção.
        f.Editavel=false;
      }
      finally{
        // Inclusive nas saídas antecipadas para prévia. Guarde os extremos no
        // provedor local do editor, nunca no documento que contém a conversa.
        var fim=consulta.Ler(tp.GetSelection);
        if(fim==null||fim.Length!=1||!consulta.Ler(()=>MesmosExtremos(r,fim[0]))||
           SelecaoNormal(consulta.Ler(()=>fim[0].GetText(6001)))!=texto||e.Current.IsPassword)
          throw new TraduzError("A seleção mudou. Selecione de novo.");
        if(!f.PosicaoValida&&a.ControlType==ControlType.Edit&&a.FrameworkId=="Chrome")f.intervalo=fim[0];
      }
      return f;
    }
    static string Identificar(AutomationElement e){
      var id=e.GetRuntimeId();
      return id==null||id.Length==0?null:String.Join(".",id);
    }
    // Procure apenas no ramo do foco e no ramo do intervalo selecionado.
    // Não pesquise em outras janelas, conversas, irmãos ou frames.
    static AutomationElement Documento(AutomationElement e,int pid){
      AutomationElement ignorado;
      bool dentro;
      return Documento(e,pid,null,out ignorado,out dentro);
    }
    static AutomationElement Documento(AutomationElement e,int pid,AutomationElement grupo,out AutomationElement editor,out bool dentro){
      editor=null;
      dentro=false;
      // Uma mensagem formatada pode ficar dezenas de grupos abaixo da raiz.
      // Cada passo busca as propriedades de segurança numa só consulta ao provedor.
      var cache=new CacheRequest{TreeScope=TreeScope.Element,TreeFilter=Automation.RawViewCondition};
      cache.Add(AutomationElement.ProcessIdProperty);
      cache.Add(AutomationElement.IsPasswordProperty);
      cache.Add(AutomationElement.IsEnabledProperty);
      cache.Add(AutomationElement.ControlTypeProperty);
      for(int i=0;e!=null&&i<96;i++,e=TreeWalker.RawViewWalker.GetParent(e,cache)){
        var a=i==0?e.Current:e.Cached;
        if(a.ProcessId!=pid||a.IsPassword||!a.IsEnabled)return null;
        var tipo=a.ControlType;
        if(editor!=null&&!dentro&&tipo==ControlType.Group)dentro=Automation.Compare(e,grupo);
        if(tipo==ControlType.ComboBox)return null;
        if(tipo==ControlType.Edit){
          if(grupo==null||editor!=null)return null;
          editor=e;
        }
        if(tipo==ControlType.Document)
          return e.Current.FrameworkId=="Chrome"&&e.Current.AutomationId=="RootWebArea"?e:null;
      }
      return null;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsChild(IntPtr pai,IntPtr filho);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    // Em WebView2, o processo que expõe o texto pode não ser o dono da janela.
    // Só aceitar em leitura se a janela nativa do documento contém o foco (ou vice-versa).
    static bool Hospedado(AutomationElement doc,int pid,int host,IntPtr janela,IntPtr foco){
      int dono;
      if(janela==IntPtr.Zero||foco==IntPtr.Zero||GetWindowThreadProcessId(janela,out dono)==0||
         dono!=host||GetAncestor(foco,2)!=janela)return false;
      for(int i=0;doc!=null&&i<8;i++,doc=TreeWalker.RawViewWalker.GetParent(doc)){
        var a=doc.Current;
        if(a.ProcessId!=pid||a.IsPassword||!a.IsEnabled)return false;
        var h=new IntPtr(a.NativeWindowHandle);
        if(h!=IntPtr.Zero)return h!=janela&&GetWindowThreadProcessId(h,out dono)!=0&&dono==pid&&
          GetAncestor(h,2)==janela&&(foco==h||IsChild(h,foco)||IsChild(foco,h));
      }
      return false;
    }
    // Se o Windows expuser somente o contêiner do Chromium, confira a raiz
    // única ligada diretamente ao HWND nativo que recebeu o atalho.
    internal static Campo LerRender(int host,IntPtr janela,IntPtr nativo,AutomationElement referencia=null,Consulta consulta=null){
      if(nativo==IntPtr.Zero||janela==IntPtr.Zero||nativo==janela)return null;
      if(consulta==null)consulta=new Consulta();
      var render=consulta.Ler(()=>AutomationElement.FromHandle(nativo));
      var a=render.Current;
      if(a.ClassName!="Chrome_RenderWidgetHostHWND"||a.ControlType!=ControlType.Pane||
         a.NativeWindowHandle!=nativo.ToInt32()||!a.IsEnabled||a.IsPassword||a.IsOffscreen)return null;
      var walker=TreeWalker.RawViewWalker;
      var doc=consulta.Ler(()=>walker.GetFirstChild(render));
      if(doc==null||doc.Current.ControlType!=ControlType.Document||doc.Current.IsOffscreen||
         Documento(doc,a.ProcessId)==null||walker.GetNextSibling(doc)!=null||
         !Hospedado(doc,a.ProcessId,host,janela,nativo))return null;
      if(referencia!=null&&!Automation.Compare(referencia,doc)&&!Automation.Compare(referencia,render))return null;
      return MensagemWeb(render,doc,a.ProcessId,consulta,nativo);
    }
    // O foco da barra flutuante não identifica o texto. Guarde os extremos do
    // intervalo para distinguir inclusive duas ocorrências iguais no mesmo bloco.
    TextPatternRange intervalo;
    static bool MesmosExtremos(TextPatternRange a,TextPatternRange b){
      return a.CompareEndpoints(TextPatternRangeEndpoint.Start,b,TextPatternRangeEndpoint.Start)==0&&
        a.CompareEndpoints(TextPatternRangeEndpoint.End,b,TextPatternRangeEndpoint.End)==0;
    }
    internal bool MesmoIntervalo(Campo atual,Consulta consulta=null){
      if(grupo!=null&&atual!=null&&atual.grupo!=null&&grupo!=atual.grupo)return false;
      if(intervalo==null)return atual!=null&&atual.intervalo==null;
      if(atual==null||atual.intervalo==null||Id!=atual.Id||Trecho!=atual.Trecho)return false;
      try{return (consulta??new Consulta()).Ler(()=>MesmosExtremos(intervalo,atual.intervalo));}
      catch(Exception){return false;}
    }
    // O Chromium às vezes informa apenas o grupo da caixa no momento do atalho.
    // O documento e o editor têm provedores de texto distintos. Compare somente
    // intervalos do mesmo provedor. Nunca procure outro editor na página.
    string grupo,origemGrupo;
    static Campo Rascunho(AutomationElement foco,AutomationElement editor,int pid,Consulta consulta,
        TextPattern tp,TextPatternRange r,bool dentro){
      var a=foco.Current;
      var b=editor.Current;
      object padrao;
      if(a.ControlType!=ControlType.Group||a.FrameworkId!="Chrome"||a.IsOffscreen||!a.IsKeyboardFocusable||
         foco.TryGetCurrentPattern(TextPattern.Pattern,out padrao)||foco.TryGetCurrentPattern(ValuePattern.Pattern,out padrao)||
         b.FrameworkId!="Chrome"||!b.IsKeyboardFocusable||b.IsOffscreen||b.IsPassword||!b.IsEnabled||
         b.ProcessId!=pid||!Object.Equals(r.GetAttributeValue(TextPattern.IsReadOnlyAttribute),false)||
         r.GetChildren().Length!=0)return null;
      var id=Identificar(foco);
      if(id==null)return null;
      // GetEnclosingElement incluiu o editor no ramo da seleção. No fim de
      // um parágrafo, o Chromium pode usar extremos distintos para os mesmos
      // caracteres. Confirme os retângulos da ocorrência nos dois provedores.
      var area=b.BoundingRectangle;
      var retangulos=consulta.Ler(r.GetBoundingRectangles);
      if(area.IsEmpty||!Array.Exists(retangulos,
          x=>!x.IsEmpty&&x.Width>0&&x.Height>0&&area.IntersectsWith(x)))return null;
      var texto=SelecaoNormal(consulta.Ler(()=>r.GetText(6001)));
      if(String.IsNullOrWhiteSpace(texto))return null;
      var local=LerElemento(editor,pid,consulta);
      if(local==null||local.Id==null||local.Trecho!=texto)return null;
      var padraoLocal=PadraoTexto(editor,consulta);
      var selecoes=padraoLocal==null?null:consulta.Ler(padraoLocal.GetSelection);
      if(selecoes==null||selecoes.Length!=1||SelecaoNormal(consulta.Ler(()=>selecoes[0].GetText(6001)))!=texto)return null;
      var caixas=consulta.Ler(selecoes[0].GetBoundingRectangles);
      if(caixas.Length!=retangulos.Length)return null;
      for(int i=0;i<caixas.Length;i++)if(caixas[i]!=retangulos[i])return null;
      var fim=consulta.Ler(tp.GetSelection);
      if(fim==null||fim.Length!=1||!MesmosExtremos(r,fim[0])||
         SelecaoNormal(consulta.Ler(()=>fim[0].GetText(6001)))!=texto||editor.Current.IsPassword)
        throw new TraduzError("A seleção mudou. Selecione de novo.");
      local.Editavel=false;
      local.grupo=id;
      if(!dentro){
        // Uma seleção retida por um grupo irmão não autoriza envio. A única
        // saída automática é confirmar o Edit ou uma cópia nova e idêntica.
        consulta.Candidato=local;
        return null;
      }
      return local;
    }
    static Campo MensagemWeb(AutomationElement foco,AutomationElement doc,int pid,Consulta consulta,
        IntPtr render=default(IntPtr),bool mesmoProcesso=false){
      string pagina=consulta.Ler(()=>Identificar(doc));
      var tp=pagina==null?null:PadraoTexto(doc,consulta);
      if(tp==null)return null;
      if(consulta.Ler(()=>tp.SupportedTextSelection)==SupportedTextSelection.None)return null;
      var lista=consulta.Ler(tp.GetSelection);
      if(lista==null||lista.Length==0)return new Campo{Vazio=true};
      if(lista.Length!=1)throw new TraduzError("Selecione apenas um trecho.");
      var r=lista[0];
      if(consulta.Ler(()=>r.CompareEndpoints(TextPatternRangeEndpoint.Start,r,TextPatternRangeEndpoint.End))>=0)
        return new Campo{Vazio=true};
      // Uma seleção já observada e recusada não autoriza tentar outra via.
      consulta.Recusada=true;
      var bloco=consulta.Ler(r.GetEnclosingElement);
      AutomationElement editor=null;
      bool dentro=false;
      var grupoAtivo=mesmoProcesso&&foco.Current.ControlType==ControlType.Group?foco:null;
      var local=consulta.Ler(()=>Documento(bloco,pid,grupoAtivo,out editor,out dentro));
      if(local==null||Identificar(local)!=pagina)return null;
      if(editor!=null)return Rascunho(foco,editor,pid,consulta,tp,r,dentro);
      if(bloco.Current.IsOffscreen){
        // Contêineres virtuais ou parcialmente visíveis podem constar como
        // fora da tela. Exigir uma parte visível do próprio intervalo.
        var area=doc.Current.BoundingRectangle;
        if(doc.Current.IsOffscreen||area.IsEmpty||
           !Array.Exists(consulta.Ler(r.GetBoundingRectangles),b=>!b.IsEmpty&&b.Width>0&&b.Height>0&&area.IntersectsWith(b)))
          return null;
      }
      string trechoId=Identificar(bloco);
      if(trechoId==null)return null;
      // Não usar a seleção interna de um editor ou senha retida pelo documento.
      var filhos=consulta.Ler(r.GetChildren);
      if(filhos.Length>96)return null;
      foreach(var filho in filhos){
        var a=filho.Current;
        if(a.ProcessId!=pid||a.IsPassword||a.ControlType==ControlType.Edit||
            a.ControlType==ControlType.ComboBox||a.ControlType==ControlType.Document)return null;
      }
      string texto=SelecaoNormal(consulta.Ler(()=>r.GetText(6001)));
      if(String.IsNullOrWhiteSpace(texto))return new Campo{Vazio=true};
      var fim=consulta.Ler(tp.GetSelection);
      if(fim==null||fim.Length!=1||!consulta.Ler(()=>MesmosExtremos(r,fim[0]))||
          SelecaoNormal(consulta.Ler(()=>fim[0].GetText(6001)))!=texto||
          (render!=IntPtr.Zero&&foco.Current.NativeWindowHandle!=render.ToInt32())||
          Identificar(doc)!=pagina||Identificar(fim[0].GetEnclosingElement())!=trechoId)
        throw new TraduzError("A seleção mudou. Selecione de novo.");
      return new Campo{Id=pid+"/leitura/"+pagina+"/"+trechoId,Trecho=texto,Editavel=false,intervalo=fim[0]};
    }
    internal static Campo LerFoco(AutomationElement foco,int pid,IntPtr janela=default(IntPtr),IntPtr nativo=default(IntPtr),Consulta consulta=null){
      if(foco==null)return null;
      if(consulta==null)consulta=new Consulta();
      var a=foco.Current;
      if(!a.HasKeyboardFocus)return null;
      if(a.IsPassword)throw new TraduzError("Campos de senha são protegidos.");
      if(a.ControlType==ControlType.Pane&&a.ClassName=="Chrome_RenderWidgetHostHWND"&&a.NativeWindowHandle!=0){
        var render=new IntPtr(a.NativeWindowHandle);
        if(render==nativo||janela==nativo&&pid==a.ProcessId&&IsChild(janela,render))
          return LerRender(pid,janela,render,foco,consulta);
        return null;
      }
      if(a.ControlType!=ControlType.Edit&&a.ControlType!=ControlType.ComboBox&&
         (a.FrameworkId=="Chrome"||a.NativeWindowHandle==0)){
        int provedor=a.ProcessId;
        var doc=consulta.Ler(()=>Documento(foco,provedor));
        if(doc!=null){
          if(provedor!=pid&&!Hospedado(doc,provedor,pid,janela,nativo))return null;
          return MensagemWeb(foco,doc,provedor,consulta,mesmoProcesso:provedor==pid);
        }
      }
      if(a.ProcessId!=pid)return null;
      return LerElemento(foco,pid,consulta);
    }
    static bool AindaEmFoco(AutomationElement e){
      try{return e.Current.HasKeyboardFocus;}
      catch(ElementNotAvailableException){return false;}
    }
    static bool Ponte(string classe){
      return classe!=null&&(classe.StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)||
        classe=="Chrome_RenderWidgetHostHWND"||classe=="MozillaWindowClass");
    }
    // O Electron pode indicar o HWND da janela inteira. Procure apenas o
    // controle de teclado nesse HWND, sem buscar texto em outros ramos.
    internal static AutomationElement ResolverFoco(AutomationElement e,int pid,IntPtr janela,IntPtr nativo,Consulta consulta){
      if(janela==IntPtr.Zero||nativo==IntPtr.Zero||GetAncestor(nativo,2)!=janela)return e;
      var raiz=e??consulta.Ler(()=>AutomationElement.FromHandle(nativo));
      if(raiz==null)return e;
      var a=raiz.Current;
      int dono;
      if(GetWindowThreadProcessId(janela,out dono)==0||dono!=pid||
         GetWindowThreadProcessId(nativo,out dono)==0||dono!=a.ProcessId||
         (a.ProcessId!=pid&&a.ClassName!="Chrome_RenderWidgetHostHWND")||
         !Ponte(a.ClassName)||a.IsPassword||!a.IsEnabled||a.IsOffscreen||
         (a.ControlType!=ControlType.Window&&a.ControlType!=ControlType.Pane)||
         new IntPtr(a.NativeWindowHandle)!=nativo)return e;
      var condicao=new PropertyCondition(AutomationElement.HasKeyboardFocusProperty,true);
      for(int i=0;i<2;i++){
        if(i!=0&&!consulta.AguardarPonte())break;
        var filho=consulta.Ler(()=>raiz.FindFirst(TreeScope.Descendants,condicao));
        if(filho==null)continue;
        var info=filho.Current;
        if(info.IsPassword)throw new TraduzError("Campos de senha são protegidos.");
        if(!info.IsEnabled||!info.HasKeyboardFocus||info.ProcessId!=a.ProcessId)break;
        return filho;
      }
      return e;
    }
    // Identidade efêmera do foco, sem conteúdo, para a rota de cópia.
    static string OrigemCopia(AutomationElement e,int pid,IntPtr janela,IntPtr nativo){
      if(e==null||janela==IntPtr.Zero||nativo==IntPtr.Zero||GetAncestor(nativo,2)!=janela)return null;
      var a=e.Current;
      if(!a.HasKeyboardFocus||a.IsPassword||!a.IsEnabled||a.IsOffscreen||a.ProcessId!=pid)return null;
      var tipo=a.ControlType;
      bool texto=tipo==ControlType.Text||tipo==ControlType.Document||tipo==ControlType.Hyperlink;
      if(!texto&&tipo!=ControlType.Pane&&tipo!=ControlType.Window&&tipo!=ControlType.Group&&
         tipo!=ControlType.Button&&tipo!=ControlType.Custom)return null;
      string id=Identificar(e),doc="";
      if(String.IsNullOrEmpty(id))return null;
      for(int i=0;e!=null&&i<48;i++,e=TreeWalker.RawViewWalker.GetParent(e)){
        var p=e.Current;
        if(p.ProcessId!=pid||p.IsPassword||!p.IsEnabled||p.ControlType==ControlType.Edit||
           p.ControlType==ControlType.ComboBox||p.ControlType==ControlType.MenuItem)return null;
        if(p.ControlType==ControlType.Document){
          if(doc!="")return null;
          doc=Identificar(e);if(String.IsNullOrEmpty(doc))return null;
        }
        var h=new IntPtr(p.NativeWindowHandle);
        if(h==IntPtr.Zero)continue;
        int dono;
        if(GetWindowThreadProcessId(h,out dono)==0||dono!=pid||GetAncestor(h,2)!=janela||
           (h!=nativo&&!IsChild(nativo,h)&&!(h!=janela&&IsChild(h,nativo))))return null;
        if(!Ponte(p.ClassName)&&!texto)return null;
        return pid+"/copia/"+h+"/"+doc+"/"+id;
      }
      return null;
    }
    internal bool ConfirmarOrigem(int pid,IntPtr janela,IntPtr nativo){
      if(!SolicitaCopia||String.IsNullOrEmpty(Id))return false;
      try{
        var e=ResolverFoco(AutomationElement.FocusedElement,pid,janela,nativo,new Consulta());
        return (origemGrupo??Id)==OrigemCopia(e,pid,janela,nativo);
      }catch(Exception){return false;}
    }
    static Campo LerAgora(int pid,IntPtr janela,IntPtr nativo,Consulta consulta){
      return LerOrigem(()=>AutomationElement.FocusedElement,pid,janela,nativo,consulta);
    }
    internal static Campo LerOrigem(Func<AutomationElement> atual,int pid,IntPtr janela,IntPtr nativo,Consulta consulta){
      try{
        var e=ResolverFoco(consulta.Ler(atual),pid,janela,nativo,consulta);
        if(e==null||!e.Current.HasKeyboardFocus){
          if(e!=null&&e.Current.IsPassword)throw new TraduzError("Campos de senha são protegidos.");
          var leitura=LerRender(pid,janela,nativo,e,consulta);
          if(leitura==null)throw new TraduzError("O Windows não confirmou o foco da página.");
          if(leitura.Vazio)throw new TraduzError("A página não informou um trecho selecionado.");
          return leitura;
        }
        var f=LerFoco(e,pid,janela,nativo,consulta)??consulta.Candidato;
        if(f!=null&&f.grupo!=null){
          // Uma passagem do grupo para o próprio editor é comum na ativação da
          // acessibilidade. Só uma leitura direta e idêntica permite substituição.
          if(AindaEmFoco(e))consulta.AguardarPonte();
          var confirmado=ResolverFoco(consulta.Ler(atual),pid,janela,nativo,consulta);
          if(confirmado!=null&&AindaEmFoco(confirmado)&&!confirmado.Current.IsPassword){
            if(Automation.Compare(e,confirmado)){
              if(consulta.Candidato==null)return f;
              f.origemGrupo=consulta.Desfazer?null:OrigemCopia(confirmado,pid,janela,nativo);
              if(f.origemGrupo==null)throw new TraduzError("A caixa de texto não está ativa. Clique nela e selecione o trecho.");
              f.SolicitaCopia=true;
              return f;
            }
            if(confirmado.Current.ControlType==ControlType.Edit&&confirmado.Current.ProcessId==pid&&
               f.Id==pid+"/"+Identificar(confirmado)){
              var direto=LerElemento(confirmado,pid,consulta);
              if(f.ConfereEditor(direto)&&AindaEmFoco(confirmado)&&!confirmado.Current.IsPassword)return direto;
            }
          }
          throw new TraduzError("O foco mudou durante a leitura.");
        }
        if(!AindaEmFoco(e)){
          // Uma troca durante a consulta exige nova confirmação. Nunca reiniciar
          // com o texto novo nem deixar o ramo de leitura virar uma edição.
          if(f==null||f.intervalo==null)throw new TraduzError("O foco mudou durante a leitura.");
          var novo=ResolverFoco(consulta.Ler(atual),pid,janela,nativo,consulta);
          if(novo!=null&&(novo.Current.IsPassword||novo.Current.ControlType==ControlType.Edit||
             novo.Current.ControlType==ControlType.ComboBox))throw new TraduzError("O foco mudou durante a leitura.");
          bool peloControle=novo!=null&&AindaEmFoco(novo);
          var outra=peloControle?LerFoco(novo,pid,janela,nativo,consulta):LerRender(pid,janela,nativo,novo,consulta);
          if(!f.MesmoIntervalo(outra,consulta)||peloControle&&(!AindaEmFoco(novo)||novo.Current.IsPassword))
            throw new TraduzError("O foco mudou durante a leitura.");
          return outra;
        }
        if(e.Current.IsPassword)throw new TraduzError("Campos de senha são protegidos.");
        if(f==null){
          if(!consulta.Desfazer&&!consulta.Recusada){
            var origem=OrigemCopia(e,pid,janela,nativo);
            if(origem!=null)return new Campo{Id=origem,SolicitaCopia=true};
          }
          if(e.Current.ControlType==ControlType.Document)
            throw new TraduzError("Não reconheci o trecho na página. Selecione só o texto.");
          if(e.Current.ControlType==ControlType.Edit)
            throw new TraduzError("O editor não informou o trecho selecionado.");
          throw new TraduzError("O controle em foco não informou a seleção.");
        }
        if(f.Vazio&&e.Current.ControlType!=ControlType.Edit)
          throw new TraduzError("A página informou uma seleção vazia. Marque o trecho novamente.");
        return f;
      }catch(TraduzError){throw;}
      catch(ElementNotAvailableException){throw new TraduzError("A página mudou durante a leitura. Tente de novo.");}
      catch(Exception){throw new TraduzError("O Windows não conseguiu ler o controle em foco.");}
    }
#endif
    internal bool ConfereEditor(Campo atual){
      return atual!=null&&Id!=null&&Id==atual.Id&&Trecho!=null&&Trecho==atual.Trecho&&
        !atual.Vazio&&MesmoIntervalo(atual)&&
        ((!PosicaoValida&&!atual.PosicaoValida)||MesmaSelecao(atual));
    }
    static void EncerrarLeitura(Consulta consulta,Task tarefa){
      consulta.Encerrar();
      tarefa.ContinueWith(t=>{var erro=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
    }
    internal static async Task<Campo> Ler(int pid,IntPtr janela,IntPtr foco,Campo anterior,bool desfazer=false,Action conferir=null){
      // UI Automation roda fora da thread da bandeja. Nenhuma escrita em tarefas com timeout.
      var consulta=new Consulta(desfazer,conferir);
      var tarefa=Task.Run(()=>{
        try{
          var atual=LerAgora(pid,janela,foco,consulta);
          if(anterior!=null&&!anterior.MesmoIntervalo(atual,consulta))
            throw new TraduzError("A seleção mudou. Selecione de novo.");
          consulta.Verificar();
          if(atual!=null&&atual.Valor!=null&&atual.Valor.Length>consulta.Limite)atual.Editavel=false;
          return atual;
        }catch(TraduzError){throw;}
        catch(Exception){throw new TraduzError("O Windows não conseguiu ler o controle em foco.");}
      });
      if(await Task.WhenAny(tarefa,Task.Delay(Consulta.PrazoMs))!=tarefa){
        EncerrarLeitura(consulta,tarefa);
        throw Consulta.Demora();
      }
      return await tarefa;
    }
  }
}
