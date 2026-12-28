using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using System.Threading.Tasks;
using System.Text;
// Teste opcional com WebView2, em um desktop separado e sem acesso ao provedor.
namespace Traduz{
class Lab{
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct SI {public int cb;public string reserved,desktop,title;public int x,y,w,h,cx,cy,f,flags;public short show,count;public IntPtr res,si,so,se;}
 [StructLayout(LayoutKind.Sequential)]struct PI {public IntPtr h,th;public int pid,tid;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateDesktop(string n,IntPtr a,IntPtr b,uint c,uint d,IntPtr e);
 [DllImport("user32.dll")]static extern bool CloseDesktop(IntPtr h);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcess(string exe,string cmd,IntPtr a,IntPtr b,bool c,int f,IntPtr env,string cwd,ref SI si,out PI pi);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformation(IntPtr h,int n,StringBuilder b,int l,out int size);
 static void Log(object msg){System.IO.File.AppendAllText("WebLeitura.log",msg+"\n");}
 [STAThread] static int Main(string[] args){
 if(args.Length==0){
   string d="LabTraduz"+Guid.NewGuid().ToString("N");var z=IntPtr.Zero;var desk=CreateDesktop(d,z,z,0,0x1ff,z);if(desk==z)throw new Exception("Desktop");
   try{var si=new SI{cb=Marshal.SizeOf(typeof(SI)),desktop=d};PI pi;var path=Application.ExecutablePath;
    if(!CreateProcess(path,"\""+path+"\" "+d,z,z,false,0x08000000,z,Environment.CurrentDirectory,ref si,out pi))throw new Exception("Process "+Marshal.GetLastWin32Error());
    // O processo cria um perfil a frio e executa todos os casos em sequência.
    // Com 4 GB, a guarda conjunta de 38 s encerrou o processo ainda em progresso.
    // Com a bateria de edição em input, textarea e conteúdo rico, o conjunto
    // chegou a 83 s sob carga. Cada leitura mantém o prazo do produto.
    using(var proc=Process.GetProcessById(pi.pid)){
      var opened=proc.Handle;CloseHandle(pi.th);CloseHandle(pi.h);
      if(!proc.WaitForExit(135000)){proc.Kill();return 2;}
      return proc.ExitCode;
    }
   }finally{CloseDesktop(desk);}
 }
 var b=new StringBuilder(100);int size;
 if(!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,b,200,out size)||b.ToString()!=args[0])return 3;
 System.IO.File.WriteAllText("WebLeitura.log","Desktop separado confirmado\n");
 using(var f=new Form{ShowInTaskbar=false,Width=720,Height=340})
 using(var w=new WebView2{Dock=DockStyle.Fill}){
   int ret=1;
   f.Controls.Add(w);
   f.Shown+=async (s,evento)=>{
    try{
     var env=await CoreWebView2Environment.CreateAsync(null,Environment.CurrentDirectory+@"\perfil-web-teste",new CoreWebView2EnvironmentOptions("--force-renderer-accessibility --disable-background-networking --disable-sync --host-resolver-rules=\"MAP * ~NOTFOUND\""));
     await w.EnsureCoreWebView2Async(env);
     var page=new TaskCompletionSource<bool>();w.NavigationCompleted+=(sender,ev)=>page.TrySetResult(ev.IsSuccess);
     w.NavigateToString("<!doctype html><meta charset='utf-8'><main><h1>Exemplos</h1><section id='deep'><blockquote id='msg'>Oi, tudo bem? Como foi seu final de semana?</blockquote></section><aside><button id='pop'>Ações da seleção</button></aside><div contenteditable='true' role='textbox' aria-label='LabTraduz' id='box'><p>Rascunho de controle</p></div><input type=password id='pass'></main>");
     await page.Task;w.Focus();
     var depth=await w.ExecuteScriptAsync("(()=>{const t=document.getElementById('msg');for(let i=0;i<30;i++){let g=document.createElement('section');g.setAttribute('role','group');g.setAttribute('aria-label','grupo');t.replaceWith(g);g.append(t);}return document.querySelectorAll('#deep [role=group]').length;})()");
     if(depth!="30")throw new Exception("Mensagem de teste não foi criada");
     var hwnd=f.Handle;
     await w.ExecuteScriptAsync("getSelection().selectAllChildren(msg)");
     var el=await Task.Run(async()=>{
       for(int i=0;i<24;i++){
         await Task.Delay(180);
         var x=AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"LabTraduz"));
         if(x!=null)return x;
       }return null;
     });
     if(el==null)throw new Exception("Editor ausente");
     foreach(var js in new[]{"getSelection().selectAllChildren(msg)","pop.focus();getSelection().selectAllChildren(msg)","getSelection().collapseToStart()","box.focus();getSelection().selectAllChildren(box)","pop.focus();getSelection().selectAllChildren(box)","pass.focus()"}){
       Log("caso "+js);
       await w.ExecuteScriptAsync(js);
       await Task.Delay(190);
       await Task.Run(()=>{
         var doc=el;
         for(int i=0;i<72&&doc.Current.ControlType!=ControlType.Document;i++)doc=TreeWalker.RawViewWalker.GetParent(doc);
         var focused=AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.HasKeyboardFocusProperty,true));
         if(focused==null)throw new Exception("foco");
         var handleRender=new IntPtr(TreeWalker.RawViewWalker.GetParent(doc).Current.NativeWindowHandle);
         var nativo=Campo.LerRender(Process.GetCurrentProcess().Id,hwnd,handleRender);
         if(js.Contains("selectAllChildren(msg)")){
           if(Campo.LerRender(Process.GetCurrentProcess().Id,hwnd,handleRender,doc)==null||
              Campo.LerRender(Process.GetCurrentProcess().Id,hwnd,handleRender,el)!=null)throw new Exception("origem não confirmada");
           if(nativo==null||nativo.Trecho!="Oi, tudo bem? Como foi seu final de semana?"||nativo.Editavel)throw new Exception("leitura nativa");
           if(Campo.LerRender(Process.GetCurrentProcess().Id+1,hwnd,handleRender)!=null)throw new Exception("PID inválido");
         }else if(nativo!=null&&!string.IsNullOrEmpty(nativo.Trecho))throw new Exception("leitura indevida por HWND");
         if(js.StartsWith("pass")){
           try{Campo.LerFoco(focused,focused.Current.ProcessId);throw new Exception("senha");}
           catch(TraduzError){Log("OK senha bloqueada");return;}
         }
         var f1=Campo.LerFoco(focused,focused.Current.ProcessId);
         var f2=Campo.LerFoco(focused,focused.Current.ProcessId);
         bool editor=js.StartsWith("box");
         bool msg=js.Contains("selectAllChildren(msg)");
         Log("recebido="+(f1==null?"null":f1.Trecho)+" editavel="+(f1!=null&&f1.Editavel));
         if(msg||editor){
            var render=new IntPtr(TreeWalker.RawViewWalker.GetParent(doc).Current.NativeWindowHandle);
            var host=Campo.LerFoco(focused,Process.GetCurrentProcess().Id,hwnd,render);
            if(msg){
              var ponte=AutomationElement.FromHandle(render);
              var lido=Campo.LerOrigem(()=>ponte,Process.GetCurrentProcess().Id,hwnd,render,new Campo.Consulta());
              if(lido==null||lido.Editavel||!f1.MesmoIntervalo(lido))throw new Exception("Foco interno do render");
              if(Campo.ResolverFoco(ponte,Process.GetCurrentProcess().Id+1,hwnd,render,new Campo.Consulta())!=ponte)
                throw new Exception("Janela de outro processo");
              Log("OK controle interno, mesmo intervalo e processo validado");
            }
            if(msg&&(host==null||host.Editavel||host.Trecho!=f1.Trecho))throw new Exception("WebView2 em outra PID");
            if(editor&&host!=null)throw new Exception("edição remota");
            if(Campo.LerFoco(focused,Process.GetCurrentProcess().Id,render,render)!=null)throw new Exception("janela inválida");
            if(Campo.LerFoco(focused,Process.GetCurrentProcess().Id,hwnd,new IntPtr(1))!=null)throw new Exception("foco inválido");
           if(f1==null||f2==null||f1.Trecho!=(editor?"Rascunho de controle":"Oi, tudo bem? Como foi seu final de semana?")||
             f1.Trecho!=f2.Trecho||f1.Id!=f2.Id||f1.Editavel!=editor||f2.Editavel!=editor)throw new Exception("Falha de leitura");
         }else if(f1!=null&&!string.IsNullOrEmpty(f1.Trecho))throw new Exception("Leitura indevida");
         if(Campo.LerFoco(focused,focused.Current.ProcessId+1)!=null)throw new Exception("PID diferente");
         Log("OK");
       });
     }
     await w.ExecuteScriptAsync("pop.insertAdjacentHTML('afterend','<button id=other>Outra ação</button>');msg.textContent='Hola Hola';");
     Func<Task<Campo>> ler=()=>Task.Run(()=>{
       var foco=AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants,
          new PropertyCondition(AutomationElement.HasKeyboardFocusProperty,true));
       return Campo.LerFoco(foco,foco.Current.ProcessId);
     });
     Campo primeiro=null;
     for(int i=0;i<10;i++){
       await w.ExecuteScriptAsync("pop.focus();getSelection().setBaseAndExtent(msg.firstChild,0,msg.firstChild,4)");
       await Task.Delay(75);
       primeiro=await ler();
       await w.ExecuteScriptAsync("other.focus()");
       await Task.Delay(75);
       var segundo=await ler();
       if(primeiro==null||segundo==null||primeiro.Editavel||segundo.Editavel||primeiro.Trecho!="Hola"||
          primeiro.Id!=segundo.Id||!await Task.Run(()=>primeiro.MesmoIntervalo(segundo)))
         throw new Exception("Falso positivo ao mudar o foco da barra");
     }
     Log("OK 10 trocas de foco com o trecho mantido");
     await w.ExecuteScriptAsync("getSelection().setBaseAndExtent(msg.firstChild,5,msg.firstChild,9)");
     await Task.Delay(120);
     var repetido=await ler();
     if(repetido==null||repetido.Trecho!="Hola"||await Task.Run(()=>primeiro.MesmoIntervalo(repetido)))
       throw new Exception("Outra ocorrência da mesma palavra não foi distinguida");
     Log("OK mudança real para ocorrência idêntica");
     // Fragmentos de texto e marcação, como em uma mensagem formatada.
     await w.ExecuteScriptAsync("msg.innerHTML='<span>Olá, </span><strong>time</strong><span>! 👋</span>'");
     for(int i=0;i<6;i++){
       await w.ExecuteScriptAsync("pop.focus();getSelection().setBaseAndExtent(msg.firstChild.firstChild,0,msg.lastChild.firstChild,msg.lastChild.firstChild.length)");
       await Task.Delay(125);
       var recebida=await ler();
       if(recebida==null||recebida.Editavel||recebida.Trecho!="Olá, time! 👋")throw new Exception("Leitura de mensagem formatada");
       await w.ExecuteScriptAsync("box.focus();getSelection().setBaseAndExtent(box.firstChild.firstChild,0,box.firstChild.firstChild,8)");
       await Task.Delay(125);
       var parcial=await ler();
       if(parcial==null||!parcial.Editavel||parcial.Trecho!="Rascunho"||parcial.Inicio!=0)
         throw new Exception("Seleção parcial de rascunho");
     }
     Log("OK 6 alternâncias entre mensagem formatada com emoji e seleção parcial editável");
     // O mesmo rascunho pode ter foco direto ou apenas no grupo que o contém.
     await w.ExecuteScriptAsync("box.insertAdjacentHTML('beforebegin','<div id=wrap tabindex=0></div>');wrap.append(box);box.className='ProseMirror';box.innerHTML='<p><span>Rascunho de controle</span></p>';wrap.insertAdjacentHTML('afterend','<div id=fora tabindex=0>Outro grupo</div>')");
     Func<AutomationElement> ativo=()=>AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants,
        new PropertyCondition(AutomationElement.HasKeyboardFocusProperty,true));
     foreach(var tamanho in new[]{8,20}){
       string selecionar="box.focus();getSelection().setBaseAndExtent(box.querySelector('span').firstChild,0,box.querySelector('span').firstChild,"+tamanho+")";
       await w.ExecuteScriptAsync(selecionar);
       await Task.Delay(125);
       var direto=await ler();
       if(direto==null||!direto.Editavel||direto.Trecho!="Rascunho de controle".Substring(0,tamanho))
          throw new Exception("Foco direto do rascunho");
       await w.ExecuteScriptAsync("wrap.focus()");
       await Task.Delay(125);
       await Task.Run(()=>{
         var grupo=ativo();
         if(grupo==null||grupo.Current.ControlType!=ControlType.Group)throw new Exception("Foco do grupo");
         var pid=grupo.Current.ProcessId;
         var painel=Campo.LerOrigem(ativo,pid,IntPtr.Zero,IntPtr.Zero,new Campo.Consulta());
         if(painel==null||painel.Editavel||painel.SolicitaCopia||painel.Id!=direto.Id||
            painel.Trecho!=direto.Trecho||painel.Inicio!=0||painel.Mesmo(direto))throw new Exception("Rascunho via grupo");
         if(Campo.LerFoco(grupo,pid+1)!=null)throw new Exception("Grupo em outro processo");
       });
       foreach(var destino in new[]{"fora","fora.style.cssText='position:fixed;inset:0';fora","pop"}){
         await w.ExecuteScriptAsync(destino+".focus()");
         await Task.Delay(100);
         var outro=await ler();
         if(outro!=null&&!outro.Vazio)throw new Exception("Seleção retida fora da caixa");
       }
       await w.ExecuteScriptAsync("fora.removeAttribute('style')");
     }
     Log("OK rascunho inteiro e parcial, grupo só no painel, outro grupo e botão bloqueados");
     if(await w.ExecuteScriptAsync("box.textContent")!="\"Rascunho de controle\"")
       throw new Exception("Rascunho mudou");
     // O grupo fora da caixa pode ser transitório. Antes de aceitar, exigir
     // o mesmo editor e os mesmos extremos mesmo para palavras repetidas.
     foreach(string caso in new[]{"mesmo","mudou","longo"}){
       string texto=caso=="longo"?new string('a',520):"Oi Oi";
       int tamanho=caso=="longo"?520:2;
       await w.ExecuteScriptAsync("box.textContent='"+texto+"';box.focus();getSelection().setBaseAndExtent(box.firstChild,0,box.firstChild,"+tamanho+");fora.focus()");
       await Task.Delay(120);
       var visto=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
       var continuar=new TaskCompletionSource<bool>();
       var tarefa=Task.Run(()=>{
         var grupo=ativo();
         int chamadas=0;
         try{
           return Campo.LerOrigem(()=>{
             if(++chamadas==1)return grupo;
             visto.TrySetResult(true);
             if(!continuar.Task.Wait(2500))throw new Exception("Demora da página");
             return ativo();
           },grupo.Current.ProcessId,IntPtr.Zero,IntPtr.Zero,new Campo.Consulta());
         }finally{visto.TrySetResult(false);}
       });
       if(!await visto.Task){await tarefa;throw new Exception("Editor descartado antes da nova leitura");}
       int inicio=caso=="mudou"?3:0;
       await w.ExecuteScriptAsync("box.focus();getSelection().setBaseAndExtent(box.firstChild,"+inicio+",box.firstChild,"+(inicio+tamanho)+")");
       await Task.Delay(100);
       continuar.SetResult(true);
       try{
         var retorno=await tarefa;
         if(caso=="mudou"||retorno==null||retorno.SolicitaCopia||retorno.Editavel!=(caso=="mesmo")||
            retorno.Trecho!=texto.Substring(0,tamanho))throw new Exception("Editor inesperado "+caso);
       }catch(TraduzError){if(caso!="mudou")throw;}
       Log("OK grupo externo para editor "+caso);
     }
     // Mesmo editor e valor aparente. A seleção pode atravessar formatação,
     // conter uma menção protegida ou abranger só o texto vizinho.
     // O DOM pode adiantar-se à árvore de acessibilidade. Aguarde o rótulo
     // atualizado na mesma etapa, sem repetir a leitura do campo sob teste.
     var sinal=await Task.Run(()=>AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants,
       new PropertyCondition(AutomationElement.NameProperty,"Ações da seleção")));
     if(sinal==null)throw new Exception("Marcador de acessibilidade ausente");
     int sequencia=0;
     Func<string,Task> executar=async js=>{
       string marca="etapa "+(++sequencia);
       if(await w.ExecuteScriptAsync("(()=>{"+js+";pop.setAttribute('aria-label','"+marca+"');return true;})()")!="true")
         throw new Exception("DOM "+marca);
       var espera=Stopwatch.StartNew();
       while(await Task.Run(()=>sinal.Current.Name)!=marca){
         if(espera.ElapsedMilliseconds>3000)throw new Exception("Acessibilidade "+marca);
         await Task.Delay(35);
       }
     };
     Func<string,Task<Campo>> selecionarELer=async js=>{
       await executar(js);
       return await ler();
     };
     foreach(string miolo in new[]{"<u>Maria</u>","<s>Maria</s>","<span style=color:red>Maria</span>",
         "<span style=font-size:22px>Maria</span>","<span contenteditable=false>@Maria</span>",
         "<span aria-hidden=true>oculto</span>","<a href=#>Maria</a>"}){
       string montar="box.innerHTML='<p>Oi "+miolo+", tudo bem?</p>';box.focus();";
       var rico=await selecionarELer(montar+"getSelection().selectAllChildren(box.firstChild)");
       if(rico==null||rico.Editavel||rico.SolicitaCopia||!rico.Trecho.StartsWith("Oi ")||!rico.Trecho.EndsWith(", tudo bem?"))
         throw new Exception("Conteúdo misto "+miolo);
       var vizinho=await selecionarELer("getSelection().setBaseAndExtent(box.firstChild.firstChild,2,box.firstChild.firstChild,0)");
       if(vizinho==null||!vizinho.Editavel||vizinho.Trecho!="Oi"||vizinho.Inicio!=0)
         throw new Exception("Texto comum antes de "+miolo);
       Log("OK seleção mista protegida e texto vizinho editável "+miolo);
     }
     foreach(string miolo in new[]{"<a href=#>Maria</a>","<span contenteditable=false>@Maria</span>"}){
       var interno=await selecionarELer("box.innerHTML='<p>Oi "+miolo+", tudo bem?</p>';box.focus();"+
         "const t=box.firstChild.children[0].firstChild;getSelection().setBaseAndExtent(t,1,t,4)");
       if(interno==null||interno.Editavel||interno.Trecho!=(miolo.StartsWith("<a")?"ari":"Mar"))
         throw new Exception("Seleção interna "+miolo);
       Log("OK trecho dentro de link ou menção protegido "+miolo);
     }
     foreach(var par in new[]{"e\u0301","👩🏽‍💻","🇧🇷"}){
       string antes="Oi "+par+" e Oi ";
       string montar="box.textContent='"+antes+par+"!';box.focus();";
       int inicio=antes.Length,meio=inicio+(char.IsSurrogatePair(par,0)?2:1),fim=inicio+par.Length;
       var parcial=await selecionarELer(montar+"getSelection().setBaseAndExtent(box.firstChild,"+inicio+",box.firstChild,"+meio+")");
       var completo=await selecionarELer("getSelection().setBaseAndExtent(box.firstChild,"+fim+",box.firstChild,"+inicio+")");
       if(parcial==null||parcial.Inicio!=inicio||parcial.Trecho!=par.Substring(0,meio-inicio)||parcial.ExtremosInteiros(parcial.Trecho)||
         completo==null||!completo.Editavel||completo.Inicio!=inicio||completo.Trecho!=par||!completo.ExtremosInteiros(par)||
         completo.Esperado("sim")!=antes+"sim!")throw new Exception("Grafema repetido "+par);
       Log("OK grafema inteiro e parcial na segunda ocorrência "+par);
     }
     foreach(string tag in new[]{"input","textarea"}){
       string montar="const campo=document.createElement('"+tag+"');box.after(campo);campo.id='rasc';"+
         "campo.value='👋 Oi, Oi!';campo.focus();campo.setSelectionRange(7,9,'backward')";
       var normal=await selecionarELer(montar);
       var outro=await selecionarELer("rasc.setSelectionRange(3,5)");
       var mudou=await selecionarELer("rasc.value='👋 Ol, Oi!';rasc.setSelectionRange(7,9)");
       var fixo=await selecionarELer("rasc.readOnly=true;rasc.setSelectionRange(7,9)");
       if(normal==null||!normal.Editavel||normal.Trecho!="Oi"||normal.Inicio!=7||normal.Esperado("Olá")!="👋 Oi, Olá!"||
          outro==null||!outro.Editavel||outro.Inicio!=3||normal.Mesmo(outro)||
          mudou==null||!mudou.Editavel||mudou.Inicio!=7||normal.Mesmo(mudou)||
          fixo==null||fixo.Editavel||fixo.Trecho!="Oi")throw new Exception("Mudança de seleção, contexto ou proteção em "+tag);
       // Entrada restrita a esta instância local do Chromium, sem teclado
       // do sistema. Confira no DOM e pela leitura real do provedor do editor.
       foreach(int limite in new[]{11,10}){
         var origem=await selecionarELer("rasc.readOnly=false;rasc.maxLength="+limite+";rasc.value='👋 Oi, Oi!';"+
           "rasc.focus();rasc.setSelectionRange(7,9,'backward');window.edicoes=0;rasc.oninput=()=>edicoes++");
         if(!normal.Mesmo(origem))throw new Exception("Origem antes da edição "+tag);
         await w.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.insertText","{\"text\":\"Olá\"}");
         string esperado=limite==11?"👋 Oi, Olá!":"👋 Oi, Ol!";
         if(await w.ExecuteScriptAsync("edicoes===1&&rasc.value==='"+esperado+"'")!="true")
           throw new Exception("Edição no DOM "+tag+" "+limite);
         await executar("");
         var lido=await Task.Run(()=>origem.Conteudo(ativo()));
         if(lido==null||lido.Valor!=esperado||origem.TrechoGravado(lido.Valor,"Olá")!=(limite==11?"Olá":null))
           throw new Exception("Comprovação da troca "+tag+" "+limite);
         Log("OK "+tag+" edição da segunda ocorrência e conferência do limite "+limite);
       }
       await w.ExecuteScriptAsync("rasc.remove()");
       Log("OK "+tag+" com emoji, seleção inversa, repetição, alteração ao lado e somente leitura");
     }
     ret=0;
    }catch(Exception ex){Log(ex);}finally{f.Close();}
   };
   Application.Run(f);return ret;
 }
 }
}}
