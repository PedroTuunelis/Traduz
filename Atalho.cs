using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Traduz {
  internal sealed class Tecla {
    static readonly Tecla padrao=new Tecla(Keys.Insert);
    internal static Tecla Padrao {get{return padrao;}}
    readonly Keys combinacao;
    Tecla(Keys valor){combinacao=valor;}
    internal Keys Combinacao {get{return combinacao;}}
    internal int Virtual {get{return (int)(combinacao&Keys.KeyCode);}}
    internal static bool Tentar(Keys combinacao,out Tecla tecla,out string erro){
      tecla=null;
      // Só Insert pode ser usado sozinho. Preserve Ctrl+Insert e Shift+Insert.
      if(combinacao==Keys.Insert){tecla=new Tecla(combinacao);erro=null;return true;}
      Keys mod=combinacao&Keys.Modifiers,k=combinacao&Keys.KeyCode;
      if((mod&~(Keys.Control|Keys.Alt|Keys.Shift))!=0 || (mod&(Keys.Control|Keys.Alt))==0){
        erro="Use Insert sozinho ou combine uma tecla com Ctrl ou Alt.";return false;
      }
      if(!(k>=Keys.A&&k<=Keys.Z || k>=Keys.D0&&k<=Keys.D9 ||
           k>=Keys.NumPad0&&k<=Keys.NumPad9 || k>=Keys.F1&&k<=Keys.F24)){
        erro="Use uma letra, um número ou uma tecla de função.";return false;
      }
      // O Windows reserva F12 para o depurador, mesmo quando ele não está aberto.
      if(k==Keys.F12 || mod==Keys.Alt&&k==Keys.F4){
        erro="Atalho reservado pelo Windows. Escolha outro.";return false;
      }
      if(combinacao==(Keys.Control|Keys.R)||combinacao==(Keys.Control|Keys.S)){
        erro="Esse atalho já é usado no Traduz. Escolha outro.";return false;
      }
      if(mod==Keys.Control&&(k==Keys.A||k==Keys.C||k==Keys.V||k==Keys.X||k==Keys.Y||k==Keys.Z) ||
         mod==(Keys.Control|Keys.Shift)&&(k==Keys.C||k==Keys.V||k==Keys.Z)){
        erro="Esse atalho é usado para editar texto. Escolha outro.";return false;
      }
      tecla=new Tecla(combinacao);erro=null;return true;
    }
    public override string ToString(){
      Keys k=combinacao&Keys.KeyCode;
      string nome=k>=Keys.D0&&k<=Keys.D9?(k-Keys.D0).ToString():
        k>=Keys.NumPad0&&k<=Keys.NumPad9?"Num "+(k-Keys.NumPad0):k.ToString();
      return ((combinacao&Keys.Control)!=0?"Ctrl + ":"")+
        ((combinacao&Keys.Alt)!=0?"Alt + ":"")+((combinacao&Keys.Shift)!=0?"Shift + ":"")+nome;
    }
  }

  internal sealed class Atalho : NativeWindow,IDisposable {
#if FLUXO
    internal Func<IntPtr,int,uint,uint,bool> RegisterHotKey=(h,id,mod,vk)=>true;
    internal Func<IntPtr,int,bool> UnregisterHotKey=(h,id)=>true;
#else
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
#endif
    const uint SemRepetir=0x4000;
    static string Caminho {get{return Preferencia.Arquivo+".atalho";}}
    static Tecla Ler(){
      try{
        string caminho=Caminho;
        int valor;Tecla tecla;string erro;
        if(File.Exists(caminho)&&new FileInfo(caminho).Length<=16&&
           int.TryParse(File.ReadAllText(caminho).Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out valor)&&
           Tecla.Tentar((Keys)valor,out tecla,out erro))return tecla;
      }catch(IOException){}catch(UnauthorizedAccessException){}
      return Tecla.Padrao;
    }
    static uint Modificadores(Tecla tecla){
      Keys c=tecla.Combinacao;
      return ((c&Keys.Alt)!=0?1u:0u)|((c&Keys.Control)!=0?2u:0u)|((c&Keys.Shift)!=0?4u:0u);
    }
    public event Action Hit;
    int ativo,proximo=3911;
    public bool Registered {get{return ativo!=0;}}
    internal Tecla Atual {get;private set;}
    public Atalho(bool opcional=false){
      if(opcional)return;
      Atual=Ler();Abrir();
    }
    void Abrir(){
      CreateHandle(new CreateParams{Caption="Traduz · Atalho",Parent=new IntPtr(-3)});
    }
    int NovoId(){
      int id=proximo;
      proximo=id==0xbfff?1:id+1;
      return id;
    }
    int Reservar(Tecla tecla){
      // Um novo ID por registro descarta mensagens pendentes, mesmo ao retomar o mesmo atalho.
      if(encerrado)return 0;
      if(Handle==IntPtr.Zero)Abrir();
      if(Handle==IntPtr.Zero)return 0;
      int id=NovoId();
      return RegisterHotKey(Handle,id,SemRepetir|Modificadores(tecla),(uint)tecla.Virtual)?id:0;
    }
    public bool Register(){
      if(!Registered)ativo=Reservar(Atual);
      return Registered;
    }
    public void Pause(){
      if(!Registered)return;
      UnregisterHotKey(Handle,ativo);ativo=0;
    }
    internal bool Trocar(Tecla nova,bool pausado,out string erro,bool persistir=true){
      erro=null;
      if(nova==null){erro="Escolha um atalho.";return false;}
      if(Registered&&nova.Combinacao==Atual.Combinacao){
        if(pausado)Pause();
        return true;
      }
      // Mesmo em pausa, confira se o novo atalho está livre antes de gravar.
      int id=Reservar(nova);
      if(id==0){erro=UI.T("{atalho} está em uso ou indisponível.").Replace("{atalho}",nova.ToString());return false;}
      try{
        if(persistir&&!Preferencia.Gravar(Caminho,((int)nova.Combinacao).ToString(CultureInfo.InvariantCulture))){
          erro="Não consegui salvar o atalho.";return false;
        }
        if(ativo!=0){UnregisterHotKey(Handle,ativo);ativo=0;}
        Atual=nova;
        if(!pausado)ativo=id;
        return true;
      }finally{
        if(ativo!=id)UnregisterHotKey(Handle,id);
      }
    }
    protected override void WndProc(ref Message msg){
      if(msg.Msg==0x0312){
        if(Registered&&msg.WParam==(IntPtr)ativo&&
           (msg.LParam.ToInt64()&~(long)SemRepetir)==((Atual.Virtual<<16)|(int)Modificadores(Atual))&&Hit!=null)Hit();
        return;
      }
      base.WndProc(ref msg);
    }
    bool encerrado;
    public void Dispose(){encerrado=true;Pause();if(Handle!=IntPtr.Zero)DestroyHandle();}
  }
}
