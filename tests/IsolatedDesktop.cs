using System;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Traduz {
  // Desktop temporário, sem SwitchDesktop, sem entrada simulada no sistema.
  internal static class Isolado {
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateDesktop(string name,IntPtr dev,IntPtr mode,uint flags,uint rights,IntPtr attrs);
    [DllImport("user32.dll",SetLastError=true)]static extern bool SetThreadDesktop(IntPtr h);
    [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
    [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformation(IntPtr h,int kind,StringBuilder buf,int cb,out int size);
    [DllImport("user32.dll")]static extern bool CloseDesktop(IntPtr h);
    static void EmDesktop(IntPtr h,string name,Action test) {
      if(!SetThreadDesktop(h))throw new Exception("SetThreadDesktop "+Marshal.GetLastWin32Error());
      var buf=new StringBuilder(128);int size;
      if(!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,buf,256,out size) || buf.ToString()!=name)
        throw new Exception("Isolamento indisponível.");
      // Os testes históricos verificam os textos em português, inclusive no CI em inglês.
      Thread.CurrentThread.CurrentUICulture=System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
      Console.WriteLine("Desktop isolado confirmado");
      test();
    }
    internal static int Run(Action test){
      string name="TraduzTeste"+Guid.NewGuid().ToString("N");IntPtr z=IntPtr.Zero;
      IntPtr d=CreateDesktop(name,z,z,0,0xc7,z);
      if(d==z){Console.WriteLine("CreateDesktop "+Marshal.GetLastWin32Error());return 2;}
      Exception error=null;
      var thread=new Thread(new ThreadStart(()=>{try{EmDesktop(d,name,test);}catch(Exception ex){error=ex;}}));
      thread.IsBackground=true;thread.Start();
      if(!thread.Join(45000))return 3;
      CloseDesktop(d);
      if(error!=null){Console.WriteLine(error);return 1;}return 0;
    }
#if PROBE
    public static int Main(){return Run(()=>Console.WriteLine("OK"));}
#endif
  }
}
