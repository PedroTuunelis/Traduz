using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Traduz {
  // Uma instância por tentativa, sem manter a área aberta entre chamadas.
  internal sealed partial class CopiaRecente : IDisposable {
    const uint Unicode=13;
    const int Limite=6000;
    const string Excluir="ExcludeClipboardContentFromMonitorProcessing";
    static volatile uint restaurada;
    readonly int pid;
    readonly IntPtr alvo;
    bool restaurar;
    uint inicio,recebida;
    IntPtr donoInicial,donoNovo;
    bool restauravel,vazia,pronta,tentou,encerrada;
    internal bool PodeRestaurar{get{return vazia||restauravel&&anterior!=null;}}
    char[] anterior,nova;
    CopiaRecente(int processo,IntPtr janela){pid=processo;alvo=janela;}

#if !COPIA_TEST
    [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr janela);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr janela,uint tipo);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr janela);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr janela,out int processo);
    [DllImport("kernel32.dll",EntryPoint="SetLastError")] static extern void DefinirErro(uint codigo);
    [DllImport("user32.dll",SetLastError=true)] static extern uint EnumClipboardFormats(uint anterior);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClipboardFormatName(uint formato,StringBuilder nome,int tamanho);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterClipboardFormat(string nome);
    [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint formato);
    [DllImport("user32.dll")] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint formato,IntPtr dados);
    [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr bloco);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr bloco);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr bloco);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags,UIntPtr tamanho);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr bloco);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex,string classe,string nome,
      int estilo,int x,int y,int w,int h,IntPtr pai,IntPtr menu,IntPtr modulo,IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr janela);
    static int Erro(){return Marshal.GetLastWin32Error();}
    static string Processo(int id){
      try{using(var p=Process.GetProcessById(id))return p.ProcessName;}
      catch{return null;}
    }
#endif
    static bool Protegido(string nome){
      if(String.IsNullOrEmpty(nome))return true;
      foreach(string marca in new[]{"password","keepass","bitwarden","lastpass","dashlane","enpass","roboform",
        "protonpass","nordpass","keepersecurity","passwarden","secret","sensitive","confidential",
        "Clipboard Viewer Ignore",Excluir,"CanIncludeInClipboardHistory","CanUploadToCloudClipboard"})
        if(nome.IndexOf(marca,StringComparison.OrdinalIgnoreCase)>=0)return true;
      return false;
    }
    // Não solicitar HTML, RTF, arquivos, objetos OLE, nem o valor de marcas de privacidade.
    static bool Formatos(bool propria,out bool texto,out bool restauravel,out bool vazia){
      texto=false;restauravel=true;vazia=true;
      uint f=0;
      for(int i=0;i<256;i++){
        // O .NET Framework pode conservar o último erro de outra chamada.
        DefinirErro(0);
        f=EnumClipboardFormats(f);
        if(f==0)return Erro()==0;
        vazia=false;
        if(f==Unicode){texto=true;continue;}
        if(f==1||f==7||f==16)continue; // CF_TEXT, CF_OEMTEXT e CF_LOCALE sintetizados pelo Windows
        if(f==2||f==3||f==8||f==14||f==15||f==17)return false; // imagem ou CF_HDROP
        if(f>=0xc000){
          var nome=new StringBuilder(256);
          if(GetClipboardFormatName(f,nome,nome.Capacity)<=0)return false;
          string tipo=nome.ToString();
          if(propria&&tipo==Excluir)continue;
          if(Protegido(tipo)||tipo.StartsWith("FileGroupDescriptor",StringComparison.OrdinalIgnoreCase)||
              tipo=="FileContents"||tipo=="PNG"||tipo=="JFIF"||tipo=="Shell IDList Array")return false;
          // Somente o Unicode é restaurado. O Chromium pode acrescentar
          // metadados de origem e de espaçamento à mesma cópia de texto.
          if(tipo=="HTML Format"||tipo=="Rich Text Format"||tipo=="Rich Text Format Without Objects"||
             tipo=="WebKit Smart Paste Format"||tipo=="Chromium internal source URL"||
             tipo=="text/plain"||tipo=="text/html")continue;
        }
        restauravel=false;
      }
      return false;
    }
    static void Apagar(char[] a){if(a!=null)Array.Clear(a,0,a.Length);}
    static bool Igual(char[] a,char[] b){
      if(a==null||b==null||a.Length!=b.Length)return false;
      for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
      return true;
    }
    static char[] Texto(bool selecao){
      IntPtr bloco=GetClipboardData(Unicode);
      if(bloco==IntPtr.Zero)return null;
      ulong bytes=GlobalSize(bloco).ToUInt64();
      if(bytes<2||bytes%2!=0)return null;
      int max=(int)Math.Min(bytes/2,(ulong)Limite+1);
      IntPtr p=GlobalLock(bloco);
      if(p==IntPtr.Zero)return null;
      try{
        int n=0;
        while(n<max&&Marshal.ReadInt16(p,n*2)!=0)n++;
        if(n==max)return null;
        var dados=new char[n];
        Marshal.Copy(p,dados,0,n);
        bool conteudo=false;
        for(int i=0;i<n;i++){
          char c=dados[i];
          if(!Char.IsWhiteSpace(c))conteudo=true;
          if(Char.IsSurrogate(c)){
            if(i+1>=n||!Char.IsSurrogatePair(c,dados[i+1])){Apagar(dados);return null;}
            i++;
          }else if(Char.IsControl(c)&&c!='\r'&&c!='\n'&&c!='\t'){Apagar(dados);return null;}
        }
        if(selecao&&!conteudo){Apagar(dados);return null;}
        return dados;
      }finally{GlobalUnlock(bloco);}
    }
    static int Dono(IntPtr janela){
      int id;
      return janela!=IntPtr.Zero&&GetWindowThreadProcessId(janela,out id)!=0?id:0;
    }
    static bool Estavel(uint seq,IntPtr dono){
      return seq!=0&&GetClipboardOwner()==dono&&GetClipboardSequenceNumber()==seq;
    }
    // Leitura pedida pelo atalho dedicado. Não copia, esvazia nem restaura nada.
    internal static string Previa(out uint sequencia){
      sequencia=0;
      if(!OpenClipboard(IntPtr.Zero))return null;
      char[] dados=null;
      try{
        uint versao=GetClipboardSequenceNumber();
        IntPtr dono=GetClipboardOwner();
        bool texto,restauravel,vazia;
        int processo=Dono(dono);
        if(versao==0||dono!=IntPtr.Zero&&(processo<=0||Protegido(Processo(processo)))||
           !Formatos(versao==restaurada,out texto,out restauravel,out vazia)||!texto)return null;
        dados=Texto(true);
        if(dados==null||!Estavel(versao,dono))return null;
        sequencia=versao;
        return new string(dados);
      }finally{Apagar(dados);CloseClipboard();}
    }
    internal static bool Atual(uint sequencia){
      return sequencia!=0&&sequencia==GetClipboardSequenceNumber();
    }
    internal static CopiaRecente Preparar(int pid,IntPtr janela){
      if(pid<=0||janela==IntPtr.Zero||Protegido(Processo(pid))||!OpenClipboard(IntPtr.Zero))return null;
      var c=new CopiaRecente(pid,janela);
      try{
        c.inicio=GetClipboardSequenceNumber();
        c.donoInicial=GetClipboardOwner();
        bool texto;
        int anterior=Dono(c.donoInicial);
        if(c.inicio==0||c.donoInicial!=IntPtr.Zero&&(anterior<=0||Protegido(Processo(anterior)))||
            !Formatos(c.inicio==restaurada,out texto,out c.restauravel,out c.vazia)||!texto&&!c.vazia)return null;
        if(c.restauravel&&texto)c.anterior=Texto(false);
        if(Estavel(c.inicio,c.donoInicial))return c;
        Apagar(c.anterior);
        return null;
      }finally{CloseClipboard();}
    }
    internal bool Pronta(){
      pronta=false;
      if(encerrada||tentou||!PodeRestaurar||!OpenClipboard(IntPtr.Zero))return false;
      try{
        bool texto,s,v;
        if(!Estavel(inicio,donoInicial)||!Formatos(inicio==restaurada,out texto,out s,out v)||
            s!=restauravel||v!=vazia||!texto&&!v)
          return false;
        if(anterior!=null){
          char[] atual=texto?Texto(false):null;
          try{if(!Igual(anterior,atual))return false;}finally{Apagar(atual);}
        }
        pronta=Estavel(inicio,donoInicial);
        return pronta;
      }finally{CloseClipboard();}
    }
    internal bool Mudou {get{return !encerrada&&GetClipboardSequenceNumber()!=inicio;}}
    bool JanelaCompativel(){
      if(donoNovo==alvo)return true;
      var raiz=GetAncestor(donoNovo,2); // GA_ROOT
      // Alguns aplicativos usam uma janela auxiliar oculta para Ctrl+C.
      // Uma janela visível diferente, mesmo do mesmo processo, é outra origem.
      if(raiz==alvo)return true;
      if(raiz!=donoNovo&&raiz!=IntPtr.Zero||IsWindowVisible(donoNovo))return false;
      var proprietaria=GetAncestor(donoNovo,3); // GA_ROOTOWNER de uma auxiliar
      return proprietaria==alvo||proprietaria==donoNovo||proprietaria==IntPtr.Zero;
    }
    bool Origem(){
      bool texto,s,v;
      return recebida!=inicio&&Estavel(recebida,donoNovo)&&Dono(donoNovo)==pid&&JanelaCompativel()&&
        Formatos(false,out texto,out s,out v)&&texto;
    }
    internal string Ler(){
      if(!pronta||tentou||!Mudou||!OpenClipboard(IntPtr.Zero))return null;
      try{
        tentou=true;
        recebida=GetClipboardSequenceNumber();
        donoNovo=GetClipboardOwner();
        if(!Origem())return null;
        var dados=Texto(true);
        if(dados==null)return null;
        if(!Origem()){Apagar(dados);return null;}
        nova=dados;
        return new string(nova);
      }finally{CloseClipboard();}
    }
    bool MesmaCopia(){
      if(nova==null||!Origem())return false;
      char[] atual=Texto(true);
      try{return Igual(nova,atual)&&Origem();}finally{Apagar(atual);}
    }
    internal bool Conferir(bool corroborada=false){
      restaurar=false;
      if(encerrada||nova==null||!OpenClipboard(IntPtr.Zero))return false;
      try{
        if(!MesmaCopia())return false;
        // Sem o trecho lido no editor, nem uma cópia estável prova autoria.
        // Preserve-a mesmo se a pessoa vier a confirmar a prévia.
        restaurar=corroborada;
        return true;
      }finally{CloseClipboard();}
    }
    // O Windows exige uma janela proprietária para SetClipboardData. HWND_MESSAGE
    // não recebe foco nem aparece na área de trabalho.
    void Restaurar(){
      IntPtr zero=IntPtr.Zero;
      IntPtr janela=CreateWindowEx(0,"STATIC",null,0,0,0,0,0,new IntPtr(-3),zero,zero,zero);
      if(janela==zero)return;
      IntPtr texto=zero,marca=zero;
      uint excluir=0;
      try{
        if(!vazia){
          excluir=RegisterClipboardFormat(Excluir);
          if(excluir==0)return;
          marca=GlobalAlloc(0x42,new UIntPtr(4u)); // GMEM_MOVEABLE | GMEM_ZEROINIT
          texto=GlobalAlloc(0x42,new UIntPtr((uint)(anterior.Length+1)*2));
          if(marca==zero||texto==zero)return;
          IntPtr p=GlobalLock(texto);
          if(p==zero)return;
          try{Marshal.Copy(anterior,0,p,anterior.Length);}finally{GlobalUnlock(texto);}
        }
        if(!OpenClipboard(janela))return;
        try{
          // Uma única abertura cobre a conferência e a restauração.
          if(!MesmaCopia()||!EmptyClipboard()||vazia)return;
          if(SetClipboardData(excluir,marca)==zero)return;
          marca=zero;
          if(SetClipboardData(Unicode,texto)==zero)return;
          texto=zero;
        }finally{CloseClipboard();}
        uint seq=GetClipboardSequenceNumber();
        if(GetClipboardOwner()==janela)restaurada=seq;
      }finally{
        if(texto!=zero){
          IntPtr p=GlobalLock(texto);
          if(p!=zero){
            try{Apagar(anterior);Marshal.Copy(anterior,0,p,anterior.Length);}finally{GlobalUnlock(texto);}
          }
          GlobalFree(texto);
        }
        if(marca!=zero)GlobalFree(marca);
        DestroyWindow(janela);
      }
    }
    public void Dispose(){
      if(encerrada)return;
      encerrada=true;
      try{if(restaurar&&nova!=null&&(vazia||anterior!=null))Restaurar();}
      finally{Apagar(anterior);Apagar(nova);anterior=nova=null;}
    }
  }
}
