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
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    static void TestarEdicao(Form janela,TextBox caixa,Action<Action<AutomationElement>> verificar){
      int pid;
      var h=caixa.Handle;
      uint tid=GetWindowThreadProcessId(h,out pid);
      if(pid!=Process.GetCurrentProcess().Id||caixa.Visible||caixa.Focused)throw new Exception("isolamento do Edit");
      // WM_CHAR é entregue apenas ao controle invisível deste processo. Não
      // usar a fila global de entrada, foco, clipboard ou aplicativos externos.
      Action<char> escrever=c=>SendMessage(h,0x102,new IntPtr(c),new IntPtr(1));
      foreach(string caso in new[]{"restaurar","cursor","digitou e apagou","seleção","limite","leitura"}){
        caixa.ReadOnly=false;caixa.MaxLength=64;caixa.Text="Hi Olá!";caixa.Select(3,3);
        Campo origem=null,atual=null;
        verificar(e=>origem=Campo.LerElemento(e,pid));
        using(var troca=Campo.Edicao.Observar(origem,pid,tid,janela.Handle,h,2)){
          if(troca==null)throw new Exception("Edit Unicode não reconhecido");
          escrever('H');escrever('i');
          verificar(e=>atual=origem.Conteudo(e));
          Application.DoEvents();
          if(!troca.Confirmar(atual,"Hi Hi!")||!troca.Disponivel)throw new Exception("Confirmação do Edit");
          if(caso=="cursor")caixa.Select(2,0);
          if(caso=="seleção")caixa.Select(3,2);
          if(caso=="limite")caixa.MaxLength=6;
          if(caso=="leitura")caixa.ReadOnly=true;
          if(caso=="digitou e apagou"){
            escrever('x');escrever('\b');Application.DoEvents();
            if(caixa.Text!="Hi Hi!"||caixa.SelectionStart!=5||troca.Disponivel)throw new Exception("Edição interveniente");
          }
          bool ok=troca.Reservar()&&troca.Restaurar(atual.Valor,"Hi","Olá",()=>true,CancellationToken.None);
          if(ok!=(caso=="restaurar")||caixa.Text!=(ok?"Hi Olá!":"Hi Hi!")||troca.Reservar())
            throw new Exception("Restaurar Edit · "+caso);
          Console.WriteLine("OK Edit Unicode invisível · "+caso);
        }
      }
    }
    [STAThread] static int Main(){
      try{
        using(var janela=new Form())
        using(var caixa=new TextBox()){
          janela.ShowInTaskbar=false;
          if(janela.Handle==IntPtr.Zero)throw new Exception("Janela de teste indisponível");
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
          TestarEdicao(janela,caixa,verificar);
          using(var rico=new RichTextBox()){
            janela.Controls.Add(rico);
            rico.Text="Oi!\nOi!";rico.Select(4,3);
            var campo=new Campo{Valor=rico.Text,Trecho="Oi!",Inicio=4,Editavel=true};
            if(!campo.ConfereRichEdit(rico.Handle))throw new Exception("seleção RichEdit");
            rico.Select(0,3);
            if(campo.ConfereRichEdit(rico.Handle))throw new Exception("outra ocorrência RichEdit");
            rico.Select(4,3);
            if(!campo.ConfereRichEdit(rico.Handle)||!Campo.TrocarRichEdit(rico.Handle,"Can we talk tomorrow? 😊")||
               rico.Text!="Oi!\nCan we talk tomorrow? 😊")throw new Exception("emoji RichEdit");
            rico.Undo();
            if(rico.Text!="Oi!\nOi!")throw new Exception("desfazer RichEdit");
            Console.WriteLine("OK RichEdit Unicode, segunda ocorrência, emoji e desfazer nativo");
          }
        }
        return 0;
      }catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
    }
  }
}
