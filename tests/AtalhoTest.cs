#if FLUXO
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Traduz {
  internal static class AtalhoTest {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    static void Exigir(bool ok,string caso){
      if(!ok)throw new Exception(caso);
      Console.WriteLine("OK "+caso);
    }
    static Tecla Criar(Keys valor){
      Tecla tecla;string erro;
      if(!Tecla.Tentar(valor,out tecla,out erro))throw new Exception(erro);
      return tecla;
    }
    static void Validar(){
      Exigir(Tecla.Padrao.ToString()=="Alt + E"&&Tecla.Padrao.Virtual==69,"padrão");
      Exigir(Criar(Keys.Control|Keys.Shift|Keys.D5).ToString()=="Ctrl + Shift + 5"&&
        Criar(Keys.Control|Keys.Alt|Keys.NumPad3).ToString()=="Ctrl + Alt + Num 3"&&
        Criar(Keys.Alt|Keys.F24).Virtual==(int)Keys.F24,"modificadores, números e funções");
      foreach(Keys k in new[]{Keys.None,Keys.Shift|Keys.A,Keys.E,Keys.F8,Keys.Alt|Keys.Menu,
        Keys.Control|Keys.C,Keys.Control|Keys.V,Keys.Control|Keys.Shift|Keys.V,
        Keys.Control|Keys.R,Keys.Control|Keys.S,Keys.Control|Keys.Alt|Keys.F6,
        Keys.Control|Keys.X,Keys.Alt|Keys.F4,Keys.Alt|Keys.F12,Keys.Alt|Keys.Tab,
        Keys.Control|Keys.LWin,Keys.Alt|Keys.E|(Keys)0x80000}){
        Tecla tecla;string erro;
        if(Tecla.Tentar(k,out tecla,out erro)||tecla!=null||String.IsNullOrEmpty(erro))
          throw new Exception("Atalho aceito indevidamente "+k);
      }
      Console.WriteLine("OK validação de atalhos");
    }
    static void Emitir(Atalho hot,int id,Keys tecla,int mod){
      SendMessage(hot.Handle,0x312,(IntPtr)id,(IntPtr)(((int)tecla<<16)|mod));
    }
    static void Testar(){
      Validar();
      string caminho=Preferencia.Arquivo+".atalho";
      if(File.Exists(caminho)||Directory.Exists(caminho))throw new Exception("Arquivo de teste já existe.");
      try{
        string erro;bool ocupado=false;
        int hits=0,ultimo=0;uint flags=0,virtualKey=0;
        var ids=new System.Collections.Generic.HashSet<int>();
        var nova=Criar(Keys.Control|Keys.Shift|Keys.F8);
        using(var hot=new Atalho()){
          hot.Hit+=()=>hits++;
          hot.RegisterHotKey=(h,id,mod,vk)=>{
            if(ocupado)return false;
            if(h!=hot.Handle||!ids.Add(id))throw new Exception("Registro inválido.");
            ultimo=id;flags=mod;virtualKey=vk;return true;
          };
          hot.UnregisterHotKey=(h,id)=>{
            if(!ids.Remove(id))throw new Exception("Liberação inválida.");
            return true;
          };
          Exigir(hot.Register()&&hot.Register()&&ids.Count==1&&flags==0x4001&&virtualKey==69,"registro único sem repetição");
          int original=ultimo;
          Emitir(hot,original,Keys.E,1);
          Exigir(hits==1&&hot.Trocar(Tecla.Padrao,false,out erro)&&ultimo==original,"atalho atual não conflita consigo mesmo");
          ocupado=true;
          Exigir(!hot.Trocar(nova,false,out erro)&&erro!=null&&!File.Exists(caminho)&&
            ids.SetEquals(new[]{original})&&hot.Registered,"conflito preserva registro anterior");
          ocupado=false;
          Directory.CreateDirectory(caminho);
          try{
            Exigir(!hot.Trocar(nova,false,out erro)&&erro!=null&&hot.Atual==Tecla.Padrao&&
              ids.SetEquals(new[]{original}),"falha de escrita libera apenas a reserva nova");
          }finally{Directory.Delete(caminho);}
          hot.UnregisterHotKey=(h,id)=>{
            if(id==original&&(!ids.Contains(ultimo)||ultimo==id||!File.Exists(caminho)))
              throw new Exception("Liberou o atalho anterior cedo demais.");
            return ids.Remove(id);
          };
          Exigir(hot.Trocar(nova,false,out erro)&&erro==null&&flags==0x4006&&virtualKey==(uint)Keys.F8&&
            ids.SetEquals(new[]{ultimo})&&hot.Registered,"troca registra e grava antes de liberar");
          Emitir(hot,original,Keys.E,1);Emitir(hot,ultimo,Keys.E,1);Emitir(hot,ultimo,Keys.F8,6);
          Exigir(hits==2,"filtra mensagens antigas ou incorretas");
          using(var outra=new Atalho())Exigir(outra.Atual.Combinacao==nova.Combinacao,"reabertura");
          int anterior=ultimo;
          hot.Pause();Emitir(hot,anterior,Keys.F8,6);
          Exigir(!hot.Registered&&ids.Count==0&&hits==2,"pausa");
          ocupado=true;
          Exigir(!hot.Trocar(Tecla.Padrao,true,out erro)&&!hot.Registered&&hot.Atual==nova,"conflito em pausa");
          ocupado=false;
          Exigir(hot.Trocar(Tecla.Padrao,true,out erro)&&!hot.Registered&&ids.Count==0,"troca em pausa");
          using(var outra=new Atalho())Exigir(outra.Atual.Combinacao==Tecla.Padrao.Combinacao,"substituição da preferência");
          Exigir(hot.Register()&&ultimo!=original,"retoma com novo ID");
          Emitir(hot,original,Keys.E,1);Emitir(hot,ultimo,Keys.E,1);
          Exigir(hits==3,"ignora mensagens da ativação anterior");
          int focos=0;hot.FocarPainel+=()=>focos++;
          ocupado=true;Exigir(!hot.AtivarFoco(true)&&hot.Registered,"conflito do painel preserva a tradução");
          ocupado=false;Exigir(hot.AtivarFoco(true)&&ids.Count==2&&flags==0x4003,"reserva temporária para o painel");
          int idFoco=ultimo;Emitir(hot,idFoco,Keys.F6,3);hot.AtivarFoco(false);Emitir(hot,idFoco,Keys.F6,3);
          Exigir(focos==1&&ids.Count==1&&hits==3,"fecha o painel e libera Ctrl + Alt + F6");
        }
        Exigir(ids.Count==0,"encerra sem reservas");
        foreach(string invalido in new[]{"inválido","69",((int)(Keys.Control|Keys.V)).ToString(),new string('2',18)}){
          File.WriteAllText(caminho,invalido);
          using(var hot=new Atalho())Exigir(hot.Atual==Tecla.Padrao,"preferência inválida volta ao padrão");
        }
      }finally{if(File.Exists(caminho))File.Delete(caminho);}
    }
    public static int Main(){return Isolado.Run(Testar);}
  }
}
#endif
