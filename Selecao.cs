using System;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Traduz {
  internal enum Resultado { SemLeitura, Confirmado, Inalterado, Truncado }
  internal sealed partial class Selecao {
    [StructLayout(LayoutKind.Sequential)] struct GUI {
      public int size,flags;
      public IntPtr active,focus,capture,menu,move,caret;
      public int left,top,right,bottom;
    }
    [StructLayout(LayoutKind.Sequential)] struct KEY {
      public uint type, unionAlignment; // INPUT's union begins at byte 8 on x64
      public ushort vk, scan;
      public uint flags, time;
      public UIntPtr extra;
      public long padding; // INPUT's union is the size of MOUSEINPUT on x64
    }
#if !TEST
    [DllImport("user32.dll")] static extern uint SendInput(uint n,KEY[] input,int size);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint tid,ref GUI info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr w,StringBuilder b,int len);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,StringBuilder b,int len);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr Style(IntPtr w,int n);
#endif
    internal static bool Down(int vk){return (GetAsyncKeyState(vk)&0x8000)!=0;}
    internal static int TeclaAtiva=0x2D; // VK_INSERT até carregar a preferência
    internal static bool KeysDown(){return Down(16)||Down(17)||Down(18)||Down(91)||Down(92)||Down(TeclaAtiva)||Down(1)||Down(2)||Down(13);}
    static string Caption(IntPtr hwnd){var s=new StringBuilder(1024);GetWindowText(hwnd,s,1024);return s.ToString();}
    static string ClassName(IntPtr hwnd){var s=new StringBuilder(128);GetClassName(hwnd,s,128);return s.ToString();}
    readonly IntPtr win,focus;
    readonly uint thread,threadDoCampo;
    readonly int pid;
    internal int Processo {get{return pid;}}
    readonly string title;
    volatile bool invalid;
    bool editouRichEdit;
    internal static bool MesmoTitulo(string original,string atual,bool editou){
      // Alguns editores prefixam o título com * ao receber a primeira alteração.
      // Só aceitar depois da escrita direta. O controle e o conteúdo são verificados à parte.
      return atual==original||editou&&original.Length>0&&original.Length<1022&&atual=="*"+original;
    }
    int fase; // 0 aguardando, 1 cancelado, 2 escrita iniciada
    public bool Gravando {get{return System.Threading.Volatile.Read(ref fase)==2;}}
    public bool SomenteLeitura {get;private set;}
    internal bool Recuperada {get{return campo!=null&&campo.SolicitaCopia;}}
    internal bool PrecisaConfirmar {get;private set;}
    internal void AutorizarPrevia(){
      Check();
      if(!PrecisaConfirmar||!Recuperada||!SomenteLeitura||String.IsNullOrWhiteSpace(Text)||
         campo.Trecho!=null&&campo.Trecho!=Text)
        throw CopiaIndisponivel();
      PrecisaConfirmar=false;
    }
    bool PermiteEscrita(){
      string classe=ClassName(focus);
      if(String.IsNullOrEmpty(classe))return false;
      if(!Campo.Nativo(classe))return true;
      long estilo=Style(focus,-16).ToInt64();
      return estilo!=0 && (estilo & (0x800|0x20|0x08000000))==0;
    }
    Campo campo;
    Campo.Edicao edicao;
    bool desfazendo;
    string enviada,gravada;
    internal bool InsercaoParcial {get;private set;}
    public bool Aplicado {get;private set;}
    public Resultado ResultadoFinal {get;private set;}
    public bool OferecerLeitura {get;private set;}
    TraduzError Incerto(string mensagem){
      OferecerLeitura=!Gravando;
      SomenteLeitura=true;
      return new TraduzError(mensagem);
    }
    public bool Confirmado {get{return ResultadoFinal==Resultado.Confirmado;}}
    // A recuperação manual exige nova seleção. Para um clique, exigimos também
    // a observação contínua do Edit original desde antes da entrada Unicode.
    // A assinatura do contexto fica em memória, sem guardar o restante do campo.
    internal sealed class Recibo {
      readonly int processo,posicao;
      readonly uint thread;
      readonly Campo.Edicao edicao;
      readonly IntPtr janela,controle;
      readonly string id,contexto,traducao;
      internal readonly string Original;
      internal readonly string Idioma;
      internal readonly bool Correcao;
      readonly Stopwatch idade=Stopwatch.StartNew();
      static string Contexto(string titulo,string valor){
        using(var hash=System.Security.Cryptography.SHA256.Create())
          return Convert.ToBase64String(hash.ComputeHash(Encoding.Unicode.GetBytes(titulo.Length+"|"+titulo+valor)));
      }
      internal Recibo(Selecao s,string traduzido,string idioma,bool correcao){
        Idioma=idioma;Correcao=correcao;
        thread=s.thread;edicao=s.edicao;
        processo=s.pid;janela=s.win;controle=s.focus;id=s.campo.Id;posicao=s.campo.Inicio;
        Original=s.Text;traducao=traduzido;contexto=Contexto(s.title,s.campo.Esperado(traduzido));
      }
      internal bool Expirou{get{return idade.ElapsedMilliseconds>=300000;}}
      internal bool PodeDesfazer{get{return edicao!=null&&edicao.Disponivel&&!Expirou;}}
      internal async Task<bool> Desfazer(CancellationToken token){
        if(!PodeDesfazer||!edicao.Reservar())return false;
        try{
          if(token.IsCancellationRequested)return false;
          var s=new Selecao();
          if(s.win!=janela||s.focus!=controle||s.pid!=processo||s.thread!=thread)return false;
          Func<bool> destino=()=>!Expirou&&s.SameTarget()&&
            !KeysDown()&&!Down(27)&&s.PermiteEscrita();
          if(!destino())return false;
          // O cursor recolhido não é uma seleção. Leia apenas o conteúdo do
          // mesmo elemento, sem a rota de captura que pode recorrer a Ctrl+C.
          var leitura=new Campo{Id=id}.DepoisDaEscrita();
          if(await Task.WhenAny(leitura,Task.Delay(650,token))!=leitura){
            ObservarFalha(leitura);return false;
          }
          var atual=await leitura;
          if(token.IsCancellationRequested||!destino()||atual==null||atual.Id!=id||atual.Controle!=controle||atual.Valor==null||
             atual.ValorAlternativo!=null&&atual.ValorAlternativo!=atual.Valor||
             Contexto(s.title,atual.Valor)!=contexto)return false;
          return edicao.Restaurar(atual.Valor,traducao,Original,destino,token);
        }catch(Exception){return false;}
        finally{edicao.Dispose();}
      }
      internal bool Confere(Selecao s){
        return !Expirou&&s.campo!=null&&!s.SomenteLeitura&&s.campo.PosicaoValida&&s.campo.Editavel&&
          s.pid==processo&&s.win==janela&&s.focus==controle&&s.campo.Id==id&&s.campo.Inicio==posicao&&
          s.Text==traducao&&s.SameTarget()&&Contexto(s.title,s.campo.Valor)==contexto;
      }
    }
    internal Recibo Comprovante(string traduzido,string idioma=null,bool correcao=false){
      return Confirmado&&Aplicado&&traduzido==enviada&&gravada!=null?new Recibo(this,gravada,idioma,correcao):null;
    }
    public string Text {get;private set;}
    // Este caminho nunca autoriza substituir, desfazer ou reusar o clipboard.
    // A única combinação emitida é Ctrl+C, uma vez, depois de soltar o atalho.
    static TraduzError CopiaIndisponivel(){
      return new TraduzError("Não consegui copiar o trecho com segurança. Confira a seleção.");
    }
    bool PermiteCopia(){
      if(!SameTarget()||Down(27)||KeysDown()||Down(0x43)||Down(0x12)||Gravando)return false;
#if !TEST
      try{
        using(var p=Process.GetProcessById(pid)){
          // Terminais interpretam Ctrl+C como interrupção. Alguns editores
          // copiam a linha inteira quando não há uma seleção.
          string nome=p.ProcessName.ToLowerInvariant();
          if(nome=="cmd"||nome=="pwsh"||nome=="powershell"||nome=="conhost"||
             nome=="code"||nome=="code - insiders"||nome=="cursor"||nome=="devenv"||
             nome=="wezterm-gui"||nome=="putty"||nome=="mintty"||nome=="alacritty"||
             nome.Contains("terminal")||nome.Contains("password")||nome.Contains("keepass"))return false;
        }
      }catch(Exception){return false;}
#endif
      return true;
    }
    bool SolicitarCopia(){
      var entrada=new[]{new KEY{type=1,vk=17},new KEY{type=1,vk=67},
        new KEY{type=1,vk=67,flags=2},new KEY{type=1,vk=17,flags=2}};
      int tamanho=Marshal.SizeOf(typeof(KEY));
      if(!PermiteCopia())return false;
      uint n=SendInput(4,entrada,tamanho);
      if(n>0&&n<4){
        // Se o Windows aceitou só parte dos eventos, solte apenas as teclas
        // já pressionadas. Nunca repita a combinação ou insira texto.
        var soltar=n==2?new[]{entrada[2],entrada[3]}:new[]{entrada[3]};
        SendInput((uint)soltar.Length,soltar,tamanho);
      }
      return n==4;
    }
    string CopiarAgora(Campo origem,Stopwatch tempo){
      if(!PermiteCopia())throw CopiaIndisponivel();
      using(var c=CopiaRecente.Preparar(pid,win)){
        if(c==null||!c.PodeRestaurar){
          if(origem.Trecho!=null)return null;
          if(c==null)throw CopiaIndisponivel();
          throw new TraduzError("Guarde a cópia anterior e copie um texto curto. Tente de novo.");
        }
        if(!origem.ConfirmarOrigem(pid,win,focus)||!c.Pronta()||
           tempo.ElapsedMilliseconds>=650||c.Mudou||!SolicitarCopia())throw CopiaIndisponivel();
        for(int i=0;i<42&&tempo.ElapsedMilliseconds<1000;i++){
          if(!SameTarget()||Down(27))throw CopiaIndisponivel();
          if(c.Mudou){
            var texto=c.Ler();
            if(texto!=null){
              string novo=Campo.SelecaoNormal(texto);
              if(String.IsNullOrWhiteSpace(novo)||origem.Trecho!=null&&origem.Trecho!=novo||
                 !origem.ConfirmarOrigem(pid,win,focus)||!SameTarget()||Down(27)||
                 !c.Conferir(origem.Trecho!=null))throw CopiaIndisponivel();
              return novo;
            }
          }
          System.Threading.Thread.Sleep(12);
        }
        if(origem.Trecho!=null&&!c.Mudou&&origem.ConfirmarOrigem(pid,win,focus))return null;
      }
      throw CopiaIndisponivel();
    }
    async Task<T> ComPrazo<T>(Func<T> obter,int prazo){
      var tarefa=Task.Run(obter);
      if(await Task.WhenAny(tarefa,Task.Delay(prazo))!=tarefa){
        invalid=true;
        ObservarFalha(tarefa);
        throw CopiaIndisponivel();
      }
      try{return await tarefa;}
      catch(TraduzError){throw;}
      catch(Exception){throw CopiaIndisponivel();}
    }
    static void ObservarFalha(Task tarefa){
      tarefa.ContinueWith(t=>{var erro=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
    }
    public Selecao() {
      win=GetForegroundWindow();
      thread=GetWindowThreadProcessId(win,out pid);
      GUI gui=new GUI{size=Marshal.SizeOf(typeof(GUI))};
      if(win==IntPtr.Zero||thread==0||!GetGUIThreadInfo(thread,ref gui)||gui.focus==IntPtr.Zero)
        throw new TraduzError("Clique no texto e selecione o trecho.");
      focus=gui.focus;title=Caption(win);
      int dono;
      // O RichEdit do Bloco de Notas moderno pode ter outra thread no mesmo processo.
      threadDoCampo=GetWindowThreadProcessId(focus,out dono);
      if(dono!=pid)threadDoCampo=0;
      string cls=ClassName(win), field=ClassName(focus);
      if(String.IsNullOrEmpty(cls)||String.IsNullOrEmpty(field)||cls=="ConsoleWindowClass"||cls=="CASCADIA_HOSTING_WINDOW_CLASS"||cls=="mintty"||cls=="Progman"||cls=="Shell_TrayWnd"||
        (field.IndexOf("edit",StringComparison.OrdinalIgnoreCase)>=0 && (Style(focus,-16).ToInt64() & 32)!=0))
        throw new TraduzError("Use um campo de texto editável e sem senha.");
    }
    public bool SameTarget() {
      if(invalid)return false;
      GUI gui=new GUI{size=Marshal.SizeOf(typeof(GUI))};int process;
      if(win!=GetForegroundWindow()||GetWindowThreadProcessId(win,out process)!=thread||pid!=process||
         !GetGUIThreadInfo(thread,ref gui)||gui.focus!=focus||!MesmoTitulo(title,Caption(win),editouRichEdit))
        invalid=true;
      return !invalid;
    }
    public bool Cancel(){
      if(System.Threading.Interlocked.CompareExchange(ref fase,1,0)!=0)return false;
      invalid=true;return true;
    }
    bool IniciarEscrita(){
      return PermiteEscrita()&&SameTarget()&&!KeysDown()&&!Down(27)&&
        System.Threading.Interlocked.CompareExchange(ref fase,2,0)==0;
    }
    void Check(bool capturando=false){
      if(!SameTarget()||Down(27)||(capturando?(Down(1)||Down(2)||Down(13)):KeysDown()))
        throw new TraduzError("Cancelado. Confira o foco e a seleção.");
      if(Campo.Nativo(ClassName(focus)) && (Style(focus,-16).ToInt64()&0x20)!=0)
        throw new TraduzError("Campos de senha são protegidos.");
    }
    internal static bool Linha(string s){
      if(String.IsNullOrWhiteSpace(s)||s.Length>512)return false;
      for(int i=0;i<s.Length;i++){
        char c=s[i];
        if(Char.IsControl(c)||c=='\u2028'||c=='\u2029'||c=='\ufffc')return false;
        if(Char.IsSurrogate(c)){
          if(!Char.IsSurrogatePair(s,i))return false;
          i++;
        }
      }
      return true;
    }
    void Inserir(string s){
#if !TEST
      if(ClassName(focus).StartsWith("RichEdit",StringComparison.OrdinalIgnoreCase)){
        int processo;
        if(threadDoCampo==0||GetWindowThreadProcessId(focus,out processo)!=threadDoCampo||processo!=pid||!campo.ConfereRichEdit(focus))
          throw Incerto("Não consegui confirmar o destino. Confira a tradução.");
        if(!IniciarEscrita())throw new TraduzError("Cancelado. Confira o foco e a seleção.");
        if(!Campo.TrocarRichEdit(focus,s)){
          InsercaoParcial=true;
          throw new TraduzError("Inserção não confirmada. Compare os textos antes de enviar.");
        }
        editouRichEdit=true;
        return;
      }
#endif
      KEY[] keys=new KEY[s.Length*2];
      for(int i=0;i<s.Length;i++){
        keys[2*i]=new KEY{type=1,scan=s[i],flags=4};
        keys[2*i+1]=new KEY{type=1,scan=s[i],flags=6};
      }
      if(!IniciarEscrita())throw new TraduzError("Cancelado. Confira o foco e a seleção.");
      uint count=SendInput((uint)keys.Length,keys,Marshal.SizeOf(typeof(KEY)));
      InsercaoParcial=count>0&&count<keys.Length;
      if(count!=keys.Length)throw new TraduzError(count==0?"O Windows bloqueou a inserção.":"Inserção parcial. Revise o texto.");
    }
    static string PrefixoGravado(Campo origem,string lido,string traducao,int contexto){
      lido=Campo.Normal(lido);
      // Teste o comprimento observado e, se necessário, desconte só a quebra
      // extra do provedor. TrechoGravado ainda exige todo o contexto original.
      int tamanho=lido.Length-contexto;
      for(int extra=0;extra<=(lido.EndsWith("\n",StringComparison.Ordinal)?1:0);extra++){
        int parte=tamanho-extra;
        if(parte<0||parte>=traducao.Length)continue;
        var trecho=origem.TrechoGravado(lido,traducao.Substring(0,parte));
        if(trecho!=null)return trecho;
      }
      return null;
    }
    async Task<Resultado> VerificarEscrita(Campo origem,string traducao){
      if(origem==null||String.IsNullOrEmpty(origem.Id))return Resultado.SemLeitura;
      string alvo=origem.Esperado(traducao);
      if(alvo==null)return Resultado.SemLeitura;
      // Só reler, nunca repetir a entrada. A confirmação independe de a
      // seleção continuar exposta pelo editor depois da substituição.
      var tempo=Stopwatch.StartNew();
      int originais=0,cortes=0,contexto=alvo.Length-traducao.Length;
      string ultimo=null;
      foreach(int instante in new[]{35,95,200,365,610}){
        // Não acumular latência do editor entre as verificações.
        int espera=Math.Max(12,instante-(int)tempo.ElapsedMilliseconds);
        await Task.Delay(espera);
        if(!SameTarget())return Resultado.SemLeitura;
        Campo atual;
        try{
          int restante=850-(int)tempo.ElapsedMilliseconds;
          // Um ciclo de UI lento pode esgotar o prazo após três leituras
          // idênticas. Preserve a evidência para oferecer o painel, sem reinserir.
          if(restante<=0)break;
          var leitura=origem.DepoisDaEscrita();
          if(!leitura.IsCompleted && await Task.WhenAny(leitura,Task.Delay(restante))!=leitura)break;
          atual=await leitura;
        }catch{return Resultado.SemLeitura;}
        if(!SameTarget())return Resultado.SemLeitura;
        if(atual!=null&&atual.Id!=origem.Id)return Resultado.SemLeitura;
        if(atual==null||atual.Valor==null){originais=cortes=0;ultimo=null;continue;}
        // Padrões divergentes não confirmam o resultado, mesmo após uma demora.
        string trecho=origem.TrechoGravado(atual.Valor,traducao);
        if(trecho!=null&&(atual.ValorAlternativo==null||
           origem.TrechoGravado(atual.ValorAlternativo,traducao)!=null)){
          gravada=trecho;
          if(edicao!=null&&!edicao.Confirmar(atual,alvo))edicao.Dispose();
          return Resultado.Confirmado;
        }
        originais=Campo.Equivalente(atual.Valor,origem.Valor) &&
          (atual.ValorAlternativo==null || Campo.Equivalente(atual.ValorAlternativo,origem.Valor))?originais+1:0;
        var parte=originais==0?PrefixoGravado(origem,atual.Valor,traducao,contexto):null;
        if(parte!=null&&(atual.ValorAlternativo==null||
           PrefixoGravado(origem,atual.ValorAlternativo,traducao,contexto)==parte)){
          cortes=ultimo==atual.Valor?cortes+1:1;ultimo=atual.Valor;
        }else{cortes=0;ultimo=null;}
      }
      if(cortes>=3)return Resultado.Truncado;
      return originais>=3?Resultado.Inalterado:Resultado.SemLeitura;
    }
    public long PasteMs { get; private set; }
    static string TextoSelecionado(Campo c){
      if(c==null||c.Vazio||String.IsNullOrWhiteSpace(c.Trecho))
        throw new TraduzError("Não consegui confirmar a seleção. Selecione um trecho de texto.");
      return Campo.SelecaoNormal(c.Trecho);
    }
    async Task<Campo> Ler(bool capturando=false){
      Check(capturando);
      var atual=await Campo.Ler(pid,win,focus,campo,desfazendo,()=>Check(capturando));
      Check(capturando);
      return atual;
    }
    public async Task<bool> CapturarAutomatico(bool desfazer=false){
      if(Gravando||campo!=null)throw new TraduzError("Selecione outra mensagem.");
      desfazendo=desfazer;
      // Registre a seleção antes de aguardar a soltura do atalho. A captura
      // não autoriza transmissão nem escrita sem nova conferência.
      var atual=await Ler(true);
      if(atual!=null&&atual.SolicitaCopia){
        if(desfazer||atual.Vazio||atual.Editavel||String.IsNullOrEmpty(atual.Id))
          throw CopiaIndisponivel();
        var tempo=Stopwatch.StartNew();
        while(KeysDown()&&tempo.ElapsedMilliseconds<1900){Check(true);await Task.Delay(15);}
        Check();
        if(atual.Trecho!=null){
          // O Alt pode manter o foco no grupo até soltar o atalho. Antes de
          // recorrer ao clipboard, dê preferência ao próprio editor.
          var depois=await Ler();
          if(!atual.ConfereEditor(depois))throw new TraduzError("O rascunho mudou. Texto preservado.");
          atual=depois;
        }
        if(atual.SolicitaCopia){
          tempo.Restart();
          string trecho=await ComPrazo(()=>CopiarAgora(atual,tempo),1150);
          Check();
          PrecisaConfirmar=trecho==null||atual.Trecho==null;
          campo=atual;SomenteLeitura=true;Text=trecho??TextoSelecionado(atual);
          return true;
        }
      }
      Text=TextoSelecionado(atual);
      campo=atual;
      SomenteLeitura=!campo.Editavel || String.IsNullOrWhiteSpace(campo.Id) ||
        !Linha(Text) || !campo.ExtremosInteiros(Text) || !PermiteEscrita();
      return SomenteLeitura;
    }
    // A conexão pode demorar. Nunca trocar o texto já capturado por uma leitura posterior.
    public async Task ValidarParaEnvio(){
      if(Gravando||campo==null)throw new TraduzError("Selecione outra mensagem.");
      if(Recuperada){
        Check();
        if(!SomenteLeitura||PrecisaConfirmar)throw CopiaIndisponivel();
        if(campo.Trecho!=null){
          if(!campo.ConfereEditor(await Ler()))throw new TraduzError("O rascunho mudou. Texto preservado.");
        }else if(!await ComPrazo(()=>campo.ConfirmarOrigem(pid,win,focus),650))
          throw new TraduzError("O foco mudou. Texto preservado.");
        Check();return;
      }
      var atual=await Ler();
      // No Chromium, um editor sem foco ainda pode expor a seleção antiga
      // pelo grupo. Depois de uma captura direta não aceite essa origem indireta.
      if(atual==null||atual.SolicitaCopia||TextoSelecionado(atual)!=Text || campo.Id!=atual.Id ||
         campo.PosicaoValida && atual.PosicaoValida &&
           (campo.Inicio!=atual.Inicio||campo.Valor!=atual.Valor))
        throw new TraduzError("A seleção mudou. Selecione de novo.");
      if(!campo.Mesmo(atual)||!PermiteEscrita())SomenteLeitura=true;
    }
    async Task ConferirDestino(){
      Campo atual;
      try{atual=await Ler();}
      catch(TraduzError){
        Check();
        throw Incerto("Não consegui confirmar o destino. Confira a tradução.");
      }
      if(!campo.Mesmo(atual)||!atual.Editavel||Text!=atual.Trecho||!PermiteEscrita())
        throw Incerto("O campo ou a seleção mudou. Confira a tradução.");
    }
    public async Task Exchange(string translation,Stopwatch clock=null,Action antesDeInserir=null,
        Func<IDisposable> protegerConta=null){
      Check();
      if(Gravando||campo==null)throw new TraduzError("Selecione outra mensagem.");
      if(SomenteLeitura||!Linha(translation)||!campo.ExtremosInteiros(translation))
        throw Incerto("Use o painel para revisar a tradução.");
      if(clock==null)clock=Stopwatch.StartNew();
      await ConferirDestino();
      // A validação do cofre pode demorar. Mantenha a conta estável só até
      // enviar os eventos e releia o intervalo após a consulta mais lenta.
      using(var guarda=protegerConta==null?null:protegerConta()){
        if(antesDeInserir!=null){
          antesDeInserir();
          await ConferirDestino();
          // Sem bloqueio real, a conta ainda pode ter mudado durante a leitura.
          if(protegerConta!=null&&guarda==null)antesDeInserir();
        }
        // O formulário pode ter reduzido o limite enquanto validávamos a conta.
        if(Campo.Nativo(ClassName(focus))){
          string final=campo.Esperado(translation);
          if(final==null||final.Replace("\n","\r\n").Length>Campo.Limite(focus))
            throw Incerto("O texto pode ultrapassar o limite do campo.");
        }
        // A fila WinForms recebe os eventos e libera a observação na mesma thread.
        // Um título possivelmente truncado não comprova o contexto da conversa.
        bool observar=title.Length<1023;
#if !TEST
        observar&=SynchronizationContext.Current is System.Windows.Forms.WindowsFormsSynchronizationContext;
#endif
        edicao=Campo.Edicao.Observar(campo,pid,thread,win,observar?focus:IntPtr.Zero,translation.Length);
        try{Inserir(translation);}
        catch{if(edicao!=null)edicao.Dispose();throw;}
      }
      enviada=translation;
      Aplicado=true;PasteMs=clock.ElapsedMilliseconds;
      try{ResultadoFinal=await VerificarEscrita(campo,translation);}
      finally{if(!Confirmado&&edicao!=null)edicao.Dispose();}
    }
  }
}
