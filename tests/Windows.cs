using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Automation;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace Traduz {
  static class Integracao {
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
    [STAThread] static int Main(){
      try{
        using(var janela=new Form())
        using(var caixa=new TextBox()){
          janela.ShowInTaskbar=false;
          janela.Controls.Add(caixa);
          caixa.Text="Oi, tudo bem?";
          IntPtr hwnd=caixa.Handle;
          caixa.MaxLength=14;
          if(Campo.Limite(hwnd)!=14)throw new Exception("Limite Win32");
          Console.WriteLine("OK limite de texto do editor real");
          if(janela.Visible||caixa.Visible||caixa.Focused)throw new Exception("isolation");
          int pid=Process.GetCurrentProcess().Id;
          Action<Action<AutomationElement>> verificar=acao=>{
            var teste=Task.Run(()=>acao(AutomationElement.FromHandle(hwnd)));
            var sw=Stopwatch.StartNew();
            while(!teste.IsCompleted && sw.ElapsedMilliseconds<8000){Application.DoEvents();Thread.Sleep(5);}
            if(!teste.IsCompleted)throw new TimeoutException();
            teste.GetAwaiter().GetResult();
          };
          caixa.Select(3,0);
          verificar(e=>{
            var vazio=Campo.LerElemento(e,pid);
            if(vazio==null||!vazio.Vazio||vazio.Trecho!=null||vazio.Valor!=null||vazio.Editavel)
              throw new Exception("Cursor recolhido expôs conteúdo sem seleção.");
          });
          caixa.Select(4,4);
          verificar(e=>{
            var meio=Campo.LerElemento(e,pid);
            if(meio==null||!meio.Editavel||meio.Inicio!=4||meio.Trecho!="tudo"||
              meio.Esperado("todo")!="Oi, todo bem?")throw new Exception("trecho no meio");
          });
          caixa.SelectAll();
          verificar(e=>{
            var f=Campo.LerElemento(e,pid);
            if(f==null||!f.Editavel||f.Trecho!="Oi, tudo bem?"||f.Inicio!=0)
              throw new Exception("leitura UIA: "+(f==null?"sem campo":f.Inicio+" / "+f.Trecho));
            if(f.Esperado("Hola, ¿qué tal?")!="Hola, ¿qué tal?")throw new Exception("trecho");
            if(f.Conteudo(e).Valor!="Oi, tudo bem?")throw new Exception("leitura do valor do controle");
          });
          for(int i=0;i<12;i++){
            bool inicio=i%2==0;
            caixa.Select(inicio?0:4,inicio?2:4);
            verificar(e=>{
              var f=Campo.LerElemento(e,pid);
              if(f==null||!f.Editavel||f.Inicio!=(inicio?0:4)||f.Trecho!=(inicio?"Oi":"tudo"))
                throw new Exception("Seleção desatualizada no ciclo "+i);
            });
          }
          Console.WriteLine("OK 12 mudanças consecutivas da seleção Win32");
          int foreground;
          GetWindowThreadProcessId(GetForegroundWindow(),out foreground);
          if(caixa.Text!="Oi, tudo bem?"||foreground==pid||janela.Visible)throw new Exception("destino");
          Console.WriteLine("OK: cursor vazio, seleção parcial e seleção inteira via UI Automation em campo Win32 invisível.");
        }
        return 0;
      }catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
    }
  }
}
