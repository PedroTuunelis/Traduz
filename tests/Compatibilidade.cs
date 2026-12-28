using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;

namespace Traduz {
  // Sonda opcional. Só inspeciona descendentes do navegador de teste no desktop
  // criado por Isolado. A página escolhe a seleção, nunca produz o veredito.
  static class Compatibilidade {
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct SI {public int cb; public string reserved,desktop,title; public int x,y,w,h,cx,cy,f,flags; public short show,count; public IntPtr res,si,so,se;}
    [StructLayout(LayoutKind.Sequential)] struct PI {public IntPtr h,th; public int pid,tid;}
    [StructLayout(LayoutKind.Sequential)] struct GUI {public int cb,flags; public IntPtr active,focus,capture,menu,move,caret; public int l,t,r,b;}
    [StructLayout(LayoutKind.Explicit,Size=144)] struct JobLimits64 {[FieldOffset(16)] public uint flags;}
    delegate bool EnumProc(IntPtr hwnd,IntPtr arg);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateProcess(string exe,string cmd,IntPtr a,IntPtr b,bool c,int f,IntPtr env,string cwd,ref SI si,out PI pi);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll")] static extern IntPtr CreateJobObject(IntPtr attrs,string name);
    [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job,int kind,ref JobLimits64 info,int size);
    [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
    [DllImport("kernel32.dll")] static extern bool IsProcessInJob(IntPtr process,IntPtr job,out bool member);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h,int code);
    [DllImport("kernel32.dll")] static extern uint ResumeThread(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h,int n,StringBuilder b,int cb,out int size);
    [DllImport("user32.dll")] static extern bool EnumDesktopWindows(IntPtr desktop,EnumProc proc,IntPtr arg);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint tid,ref GUI info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder b,int cb);

    // Nenhum recurso remoto, formulário, tecla ou acesso à área de transferência.
    const string Pagina=@"<!doctype html><meta charset=utf-8>
<meta http-equiv=""Content-Security-Policy"" content=""default-src 'none'; script-src 'unsafe-inline'"">
<textarea id='box'>👋 Oi, Oi!</textarea><input id='pass' type='password' value='Amostra'>
<div id='rich' role='textbox' contenteditable='true'>Olá, <b>time</b>!</div>
<p id='msg' tabindex='0'>Olá, <b>time</b>! 👋</p>
<script>
let n=0;
function step(){
 const s=getSelection(), k=n++%7;
 s.removeAllRanges();
 box.readOnly=false;
 if(k===2 || k===3){
   const el=k===2?msg:rich;
   el.focus();
   s.setBaseAndExtent(el.firstChild,0,el.lastChild,el.lastChild.length);
 }else if(k===4){
   pass.focus(); pass.select();
 }else{
   box.readOnly=k===5; box.focus();
   box.setSelectionRange(k===1?3:7,k===6?7:k===1?5:9,'backward');
 }
 document.title='TOKEN'+k+'-'+n+'-';
}
step(); setInterval(step,2150);
</script>";
    static string Titulo(IntPtr h){
      var b=new StringBuilder(180);GetWindowText(h,b,b.Capacity);return b.ToString();
    }
    static void Iniciar(IntPtr job,string desktop,string dir,string exe,string args){
      var si=new SI{cb=Marshal.SizeOf(typeof(SI)),desktop=desktop};
      PI pi; IntPtr z=IntPtr.Zero;
      // CREATE_SUSPENDED. Não executar sequer a inicialização sem a garantia
      // de encerramento do grupo, inclusive ao expirar o prazo do supervisor.
      if(!CreateProcess(exe,"\""+exe+"\" "+args,z,z,false,4,z,dir,ref si,out pi))
        throw new Exception("CreateProcess "+Marshal.GetLastWin32Error());
      try{
        if(!AssignProcessToJobObject(job,pi.h)){
          TerminateProcess(pi.h,1);throw new Exception("Job indisponível");
        }
        if(ResumeThread(pi.th)==uint.MaxValue)throw new Exception("ResumeThread");
      }finally{CloseHandle(pi.th);CloseHandle(pi.h);}
    }
    static void Verificar(IntPtr desk,IntPtr job,string token){
      var ok=new HashSet<int>();
      var avisos=new HashSet<int>();
      string fase="janela da página";
      Campo segundo=null,primeiro=null;
      var tempo=Stopwatch.StartNew();
      while(tempo.ElapsedMilliseconds<39000&&ok.Count<7){
        Thread.Sleep(320);
        IntPtr hwnd=IntPtr.Zero;
        EnumDesktopWindows(desk,(h,a)=>{
          if(!Titulo(h).Contains(token))return true;
          hwnd=h;return false;
        },IntPtr.Zero);
        if(hwnd==IntPtr.Zero)continue;
        fase="foco da janela";
        string antes=Titulo(hwnd);
        int pos=antes.IndexOf(token,StringComparison.Ordinal);
        if(pos<0)continue;
        int k=antes[pos+token.Length]-'0';
        if(ok.Contains(k))continue;
        var gui=new GUI{cb=Marshal.SizeOf(typeof(GUI))};
        int pid;uint tid=GetWindowThreadProcessId(hwnd,out pid);
        if(tid==0||!GetGUIThreadInfo(tid,ref gui)||gui.focus==IntPtr.Zero||gui.active!=hwnd)continue;
        bool membro;
        using(var p=Process.GetProcessById(pid))
          if(!IsProcessInJob(p.Handle,job,out membro)||!membro)throw new Exception("Processo alheio");
        var raiz=AutomationElement.FromHandle(hwnd);
        fase="foco acessível";
        Func<AutomationElement> foco=()=>raiz.FindFirst(TreeScope.Descendants,
          new PropertyCondition(AutomationElement.HasKeyboardFocusProperty,true));
        var e=foco(); if(e==null)continue;
        fase="documento da amostra";
        if((e.Current.ClassName??"").Contains("TOU_ONBOARDING"))
          throw new Exception("Termos iniciais do Firefox em foco. Página não verificada.");
        // Um título que muda não comprova que o foco saiu de uma caixa de
        // diálogo do navegador. Exigir o documento sintético como ancestral.
        var doc=e;
        for(int i=0;doc!=null&&i<20&&doc.Current.ControlType!=ControlType.Document;i++)
          doc=TreeWalker.RawViewWalker.GetParent(doc);
        if(doc==null||doc.Current.ControlType!=ControlType.Document||!doc.Current.Name.Contains(token))continue;
        fase="leitura";
        Campo f=null;bool senha=e.Current.IsPassword;
        try{f=Campo.LerOrigem(foco,pid,hwnd,gui.focus,new Campo.Consulta());}
        catch(TraduzError ex){
          if(k!=4||!senha||!ex.Message.Contains("senha")){
            if(avisos.Add(k))Console.WriteLine("Recusa "+k+" "+ex.Message);
            continue;
          }
        }
        if(Titulo(hwnd)!=antes)continue;
        bool certo=false;
        switch(k){
          case 0:case 1:
            certo=f!=null&&f.Editavel&&f.Trecho=="Oi"&&f.Inicio==(k==0?7:3)&&
              f.Esperado("Olá")==(k==0?"👋 Oi, Olá!":"👋 Olá, Oi!");
            if(certo){if(k==0)segundo=f;else primeiro=f;}
            break;
          case 2:certo=f!=null&&!f.Editavel&&f.Trecho=="Olá, time! 👋";break;
          case 3:certo=f!=null&&!f.Editavel&&f.Trecho=="Olá, time!";break;
          case 4:certo=senha&&f==null;break;
          case 5:certo=f!=null&&!f.Editavel&&f.Trecho=="Oi";break;
          case 6:certo=f!=null&&f.Vazio&&!f.Editavel&&f.Trecho==null;break;
        }
        if(!certo)throw new Exception("Divergência "+k+" "+e.Current.ControlType.ProgrammaticName+
          " edit="+(f!=null&&f.Editavel)+" copia="+(f!=null&&f.SolicitaCopia)+" inicio="+(f==null?-1:f.Inicio));
        if(ok.Add(k))Console.WriteLine("OK "+k);
      }
      if(ok.Count!=7||primeiro.Mesmo(segundo))throw new Exception("Incompleto ou incorreto: "+ok.Count+"/7, "+fase);
      Console.WriteLine("OK ocorrências distintas");
    }
    static void Rodar(string app,string dir){
      var desk=GetThreadDesktop(GetCurrentThreadId());
      var nome=new StringBuilder(128);int size;
      if(IntPtr.Size!=8||!GetUserObjectInformation(desk,2,nome,256,out size)||
          !nome.ToString().StartsWith("TraduzTeste",StringComparison.Ordinal))throw new Exception("Desktop");
      string token="Lab"+Guid.NewGuid().ToString("N");
      string perfil=Directory.CreateDirectory(Path.Combine(dir,"perfil")).FullName;
      string html=Path.Combine(dir,"amostra.html");
      File.WriteAllText(html,Pagina.Replace("TOKEN",token),Encoding.UTF8);
      string url="\""+new Uri(html).AbsoluteUri+"\"";
      string exe,args;
      if(app=="Firefox"){
        exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Mozilla Firefox\firefox.exe");
        File.WriteAllText(Path.Combine(perfil,"user.js"),@"user_pref(""browser.shell.checkDefaultBrowser"", false);
user_pref(""browser.startup.homepage_override.mstone"", ""ignore"");
user_pref(""browser.aboutwelcome.enabled"", false);
user_pref(""network.proxy.type"", 1);
user_pref(""network.proxy.http"", ""127.0.0.1"");
user_pref(""network.proxy.http_port"", 1);
user_pref(""network.proxy.ssl"", ""127.0.0.1"");
user_pref(""network.proxy.ssl_port"", 1);
user_pref(""network.dns.disabled"", true);
user_pref(""network.captive-portal-service.enabled"", false);
user_pref(""network.connectivity-service.enabled"", false);
user_pref(""datareporting.policy.dataSubmissionEnabled"", false);
user_pref(""toolkit.telemetry.enabled"", false);
user_pref(""identity.fxaccounts.enabled"", false);
user_pref(""browser.newtabpage.enabled"", false);");
        args="-offline -no-remote -new-instance -profile \""+perfil+"\" "+url;
      }else{
        exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Microsoft\Edge\Application\msedge.exe");
        args="--user-data-dir=\""+perfil+"\" --inprivate --no-first-run --no-default-browser-check "+
          "--disable-background-networking --disable-component-update --disable-sync --disable-extensions "+
          "--disable-default-apps --disable-quic --disable-background-mode --disable-domain-reliability "+
          "--host-resolver-rules=\"MAP * ~NOTFOUND\" --proxy-server=http://127.0.0.1:1 "+
          "--disable-features=msEdgeFirstRunExperience,msImplicitSignin,msEdgeOnRampFRE,msImportOnLaunch "+
          "--force-renderer-accessibility "+url;
      }
      Console.WriteLine(app+" "+FileVersionInfo.GetVersionInfo(exe).ProductVersion);
      foreach(string s in new[]{"TEMP","TMP","APPDATA","LOCALAPPDATA","USERPROFILE"})
        Environment.SetEnvironmentVariable(s,Directory.CreateDirectory(Path.Combine(dir,s)).FullName);
      Environment.SetEnvironmentVariable("MOZ_CRASHREPORTER_DISABLE","1");
      IntPtr job=CreateJobObject(IntPtr.Zero,null);
      if(job==IntPtr.Zero)throw new Exception("CreateJobObject");
      try{
        var limite=new JobLimits64{flags=0x2000};
        if(!SetInformationJobObject(job,9,ref limite,Marshal.SizeOf(typeof(JobLimits64))))throw new Exception("Job");
        Iniciar(job,nome.ToString(),dir,exe,args);
        Verificar(desk,job,token);
      }finally{CloseHandle(job);}
    }
    static void Nativo(TextBoxBase box){
      using(var janela=new Form{ShowInTaskbar=false})
      using(box){
        janela.Controls.Add(box);
        box.Text="👋 Oi, Oi!";
        IntPtr h=box.Handle;
        box.Select(7,2);
        int pid=Process.GetCurrentProcess().Id;
        Func<Func<AutomationElement,Campo>,Campo> consultar=ler=>{
          var tarefa=Task.Run(()=>ler(AutomationElement.FromHandle(h)));
          var tempo=Stopwatch.StartNew();
          while(!tarefa.IsCompleted&&tempo.ElapsedMilliseconds<4000){Application.DoEvents();Thread.Sleep(5);}
          if(!tarefa.IsCompleted)throw new TimeoutException();
          return tarefa.GetAwaiter().GetResult();
        };
        Func<Campo> selecao=()=>consultar(e=>Campo.LerElemento(e,pid));
        var f=selecao();
        if(box is RichTextBox&&f!=null&&!f.Editavel&&f.Trecho=="Oi"){
          box.Select(0,0);
          var vazio=selecao();
          if(vazio==null||!vazio.Vazio||vazio.Trecho!=null||vazio.Editavel)throw new Exception("Cursor");
          Console.WriteLine("PARCIAL RichTextBox reconheceu o trecho e o cursor. Edição indisponível.");
          return;
        }
        if(f==null||!f.Editavel||f.Trecho!="Oi"||f.Inicio!=7||f.Esperado("Olá")!="👋 Oi, Olá!")
          throw new Exception("Seleção "+box.GetType().Name);
        box.Select(3,2);
        var outra=selecao();
        if(outra==null||outra.Inicio!=3||f.Mesmo(outra))throw new Exception("Outra ocorrência");
        box.Select(7,2);
        if(!f.Mesmo(selecao()))throw new Exception("Retorno à seleção");
        // O próprio controle faz a edição. O Traduz só verifica o resultado.
        box.SelectedText="Olá";
        var depois=consultar(f.Conteudo);
        if(depois==null||depois.Valor!="👋 Oi, Olá!"||f.TrechoGravado(depois.Valor,"Olá")!="Olá"||
           f.TrechoGravado(depois.Valor,"Ol")!=null)throw new Exception("Conferência após edição");
        box.ReadOnly=true;
        box.Select(7,3);
        var fixo=selecao();
        if(fixo==null||fixo.Editavel||fixo.Trecho!="Olá"||box.Visible||box.Focused)
          throw new Exception("Somente leitura");
        Console.WriteLine("OK "+box.GetType().Name+" seleção, alteração local, leitura e proteção");
      }
    }
    public static int Main(string[] args){
      if(args.Length==1&&args[0]=="Win32")return Isolado.Run(()=>{
        Nativo(new TextBox());Nativo(new RichTextBox());
      });
      if(args.Length!=1||(args[0]!="Edge"&&args[0]!="Firefox"))return 2;
      string dir=Directory.CreateDirectory(Path.Combine("resultados-prep-lab",Guid.NewGuid().ToString("N"))).FullName;
      return Isolado.Run(()=>Rodar(args[0],dir));
    }
  }
}
