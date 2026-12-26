using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Traduz {
  internal sealed class Tecla {
    static readonly Tecla padrao=new Tecla(Keys.Alt|Keys.E);
    internal static Tecla Padrao {get{return padrao;}}
    readonly Keys combinacao;
    Tecla(Keys valor){combinacao=valor;}
    internal Keys Combinacao {get{return combinacao;}}
    internal int Virtual {get{return (int)(combinacao&Keys.KeyCode);}}
    internal static bool Tentar(Keys combinacao,out Tecla tecla,out string erro){
      tecla=null;
      Keys mod=combinacao&Keys.Modifiers,k=combinacao&Keys.KeyCode;
      if((mod&~(Keys.Control|Keys.Alt|Keys.Shift))!=0 || (mod&(Keys.Control|Keys.Alt))==0){
        erro="Inclua Ctrl ou Alt no atalho.";return false;
      }
      if(!(k>=Keys.A&&k<=Keys.Z || k>=Keys.D0&&k<=Keys.D9 ||
           k>=Keys.NumPad0&&k<=Keys.NumPad9 || k>=Keys.F1&&k<=Keys.F24)){
        erro="Use uma letra, um número ou uma tecla de função.";return false;
      }
      // O Windows reserva F12 para o depurador, mesmo quando ele não está aberto.
      if(k==Keys.F12 || mod==Keys.Alt&&k==Keys.F4){
        erro="Atalho reservado pelo Windows. Escolha outro.";return false;
      }
      if(combinacao==(Keys.Control|Keys.R)||combinacao==(Keys.Control|Keys.S)||
         combinacao==(Keys.Control|Keys.Alt|Keys.F6)){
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
    internal event Action FocarPainel;
    int focoPainel;
    internal bool AtivarFoco(bool visivel){
      if(!visivel||!Registered){
        if(focoPainel!=0)UnregisterHotKey(Handle,focoPainel);
        focoPainel=0;return false;
      }
      if(focoPainel!=0)return true;
      int id=NovoId();
      if(!RegisterHotKey(Handle,id,SemRepetir|3,(uint)Keys.F6))return false;
      focoPainel=id;return true;
    }
    internal event Action<string,int> Extra;
    static readonly string[] modos={"es","en","corrigir","desfazer"};
    readonly int[] extras=new int[4];
    internal bool ExtrasAtivos{get{return extras[0]!=0;}}
    internal string Extras(bool ligar){
      if(!ligar){
        for(int i=0;i<extras.Length;i++){
          if(extras[i]!=0)UnregisterHotKey(Handle,extras[i]);
          extras[i]=0;
        }
        return null;
      }
      if(ExtrasAtivos)return null;
      for(int i=0;i<extras.Length;i++){
        Tecla nova;string erro;
        if(!Tecla.Tentar(Keys.Control|Keys.Alt|(Keys)((int)Keys.F7+i),out nova,out erro)||
            nova.Combinacao==Atual.Combinacao||(extras[i]=Reservar(nova))==0){
          Extras(false);
          return "Ctrl + Alt + F"+(7+i)+" já está em uso. Desative os extras ou libere a tecla.";
        }
      }
      return null;
    }
    int ativo,proximo=3911;
    public bool Registered {get{return ativo!=0;}}
    internal Tecla Atual {get;private set;}
    public Atalho(){
      Atual=Ler();
      CreateHandle(new CreateParams{Caption="Traduz · Atalho",Parent=new IntPtr(-3)});
    }
    int NovoId(){
      int id=proximo;
      proximo=id==0xbfff?1:id+1;
      return id;
    }
    int Reservar(Tecla tecla){
      // Um novo ID por registro descarta mensagens pendentes, mesmo ao retomar o mesmo atalho.
      if(Handle==IntPtr.Zero)return 0;
      int id=NovoId();
      return RegisterHotKey(Handle,id,SemRepetir|Modificadores(tecla),(uint)tecla.Virtual)?id:0;
    }
    public bool Register(){
      if(!Registered)ativo=Reservar(Atual);
      return Registered;
    }
    public void Pause(){
      AtivarFoco(false);
      Extras(false);
      if(!Registered)return;
      UnregisterHotKey(Handle,ativo);ativo=0;
    }
    internal bool Trocar(Tecla nova,bool pausado,out string erro){
      erro=null;
      if(nova==null){erro="Escolha um atalho.";return false;}
      if(Registered&&nova.Combinacao==Atual.Combinacao){
        if(pausado)Pause();
        return true;
      }
      // Mesmo em pausa, confira se o novo atalho está livre antes de gravar.
      int id=Reservar(nova);
      if(id==0){erro=nova+" está em uso ou indisponível.";return false;}
      try{
        if(!Preferencia.Gravar(Caminho,((int)nova.Combinacao).ToString(CultureInfo.InvariantCulture))){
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
        if(Registered&&focoPainel!=0&&msg.WParam==(IntPtr)focoPainel&&
           (msg.LParam.ToInt64()&~(long)SemRepetir)==(((int)Keys.F6<<16)|3)){
          if(FocarPainel!=null)FocarPainel();
          return;
        }
        for(int i=0;Registered&&i<extras.Length;i++){
          int tecla=(int)Keys.F7+i;
          if(extras[i]!=0&&msg.WParam==(IntPtr)extras[i]&&
             (msg.LParam.ToInt64()&~(long)SemRepetir)==((tecla<<16)|3)){
            if(Extra!=null)Extra(modos[i],tecla);
            return;
          }
        }
        if(Registered&&msg.WParam==(IntPtr)ativo&&
           (msg.LParam.ToInt64()&~(long)SemRepetir)==((Atual.Virtual<<16)|(int)Modificadores(Atual))&&Hit!=null)Hit();
        return;
      }
      base.WndProc(ref msg);
    }
    public void Dispose(){Pause();if(Handle!=IntPtr.Zero)DestroyHandle();}
  }
}
