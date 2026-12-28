using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace Traduz {
  internal class MenuTraduz:ContextMenuStrip {
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
      if(keyData==Keys.Escape && Visible){
        Close(ToolStripDropDownCloseReason.Keyboard);
        return true;
      }
      return base.ProcessCmdKey(ref msg,keyData);
    }
  }
  // O dono precisa ser uma janela de nível superior. A janela de mensagens
  // usada para o atalho não pode receber a ativação do menu da bandeja.
  internal sealed class Bandeja:NativeWindow,IDisposable {
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr SetActiveWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr p,IntPtr l);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    readonly ContextMenuStrip menu;
    readonly NotifyIcon tray;
    readonly Timer vigia=new Timer{Interval=45};
    Point ancora,origem;
    MouseButtons fecharAoSoltar;
    bool fechouNoIcone,mouseSolto,dispensado;
    int instante;
    public Bandeja(NotifyIcon icone,ContextMenuStrip lista){
      menu=lista;tray=icone;
      CreateHandle(new CreateParams{Caption=UI.T("Traduz · Menu"),Style=unchecked((int)0x80000000),ExStyle=0x80});
      menu.AutoClose=true;menu.Closed+=AoFechar;
      tray.MouseDown+=AoPressionar;tray.MouseUp+=AoSoltar;
      vigia.Tick+=Verificar;
    }
    static bool Botao(MouseButtons b){return b==MouseButtons.Left||b==MouseButtons.Right;}
    static bool Pressionada(int vk){return (GetAsyncKeyState(vk)&0x8000)!=0;}
    static bool Mouse(){return Pressionada(1)||Pressionada(2)||Pressionada(4);}
    void AoPressionar(object sender,MouseEventArgs e){Pressionar(e.Button);}
    void AoSoltar(object sender,MouseEventArgs e){Soltar(e.Button,Cursor.Position);}
    internal void Pressionar(MouseButtons b){
      if(!Botao(b)||dispensado)return;
      // O Explorer pode desativar o menu antes de notificar o clique no ícone.
      bool recente=fechouNoIcone && unchecked((uint)(Environment.TickCount-instante))<220;
      fecharAoSoltar=(menu.Visible||recente)?b:MouseButtons.None;
      fechouNoIcone=false;
      if(menu.Visible)Fechar();
    }
    internal void Soltar(MouseButtons b,Point p){
      if(!Botao(b)||dispensado)return;
      bool fechar=fecharAoSoltar==b||menu.Visible;
      fecharAoSoltar=MouseButtons.None;fechouNoIcone=false;
      if(fechar){Fechar();return;}
      ancora=p;menu.Tag=p;
      SetForegroundWindow(Handle);SetActiveWindow(Handle);
      var area=Screen.FromPoint(p).WorkingArea;
      bool acima=p.Y>area.Top+area.Height/2;
      bool esquerda=p.X>area.Left+area.Width/2;
      var sentido=acima?(esquerda?ToolStripDropDownDirection.AboveLeft:ToolStripDropDownDirection.AboveRight):
                        (esquerda?ToolStripDropDownDirection.BelowLeft:ToolStripDropDownDirection.BelowRight);
      // Deixe o ponteiro fora da primeira e da última ação, inclusive
      // se o ícone estiver no painel de ícones ocultos do Explorer.
      int espaco=(int)Math.Round(6*Visual.Zoom(p));
      int y=Math.Max(area.Top,Math.Min(p.Y,area.Bottom-1));
      origem=new Point(Math.Max(area.Left,Math.Min(p.X,area.Right-1)),y+(acima?-espaco:espaco));
      menu.Show(origem,sentido);
      if(!menu.Visible)return;
      Ajustar();
      mouseSolto=!Mouse();
      vigia.Start();
    }
    internal void Ajustar(){
      if(!menu.Visible)return;
      var a=Screen.FromPoint(ancora).WorkingArea;
      var p=Posicao(a,ancora,origem,menu.Size);
      if(menu.Location!=p)menu.Location=p;
    }
    internal static Point Posicao(Rectangle a,Point ancora,Point origem,Size tamanho){
      // Ao crescer um aviso, prefira o lado onde o menu inteiro cabe sem
      // cobrir o ícone. As coordenadas podem ser negativas em ambos os eixos.
      bool esquerda=ancora.X>a.Left+a.Width/2,acima=ancora.Y>a.Top+a.Height/2;
      int x=esquerda?origem.X-tamanho.Width:origem.X;
      int y=acima?origem.Y-tamanho.Height:origem.Y;
      x=Math.Max(a.Left,Math.Min(x,a.Right-tamanho.Width));
      y=Math.Max(a.Top,Math.Min(y,a.Bottom-tamanho.Height));
      if(new Rectangle(x,y,tamanho.Width,tamanho.Height).Contains(ancora)){
        int espaco=Math.Abs(origem.Y-ancora.Y);
        int lado=esquerda?ancora.X-espaco-tamanho.Width:ancora.X+espaco;
        if(lado>=a.Left&&lado+tamanho.Width<=a.Right)x=lado;
      }
      return new Point(x,y);
    }
    void AoFechar(object sender,ToolStripDropDownClosedEventArgs e){
      vigia.Stop();
      var p=Cursor.Position;
      int raio=SystemInformation.SmallIconSize.Width*2;
      fechouNoIcone=(e.CloseReason==ToolStripDropDownCloseReason.AppFocusChange||
        e.CloseReason==ToolStripDropDownCloseReason.AppClicked) && Mouse() &&
        Math.Abs(p.X-ancora.X)<=raio && Math.Abs(p.Y-ancora.Y)<=raio;
      instante=Environment.TickCount;
      if(Handle!=IntPtr.Zero)PostMessage(Handle,0,IntPtr.Zero,IntPtr.Zero);
    }
    // Salvaguarda para shells que não concedem o primeiro plano. Só enquanto aberto.
    void Verificar(object sender,EventArgs args){
      if(!menu.Visible){vigia.Stop();return;}
      bool mouse=Mouse();
      if(!mouse)mouseSolto=true;
      if(Pressionada(27)){menu.Close(ToolStripDropDownCloseReason.Keyboard);return;}
      if(mouseSolto && mouse && !menu.Bounds.Contains(Cursor.Position)){
        foreach(ToolStripItem item in menu.Items){
          var submenu=item as ToolStripDropDownItem;
          if(submenu!=null&&submenu.HasDropDownItems&&submenu.DropDown.Visible&&
             submenu.DropDown.Bounds.Contains(Cursor.Position))return;
        }
        menu.Close(ToolStripDropDownCloseReason.AppClicked);return;
      }
    }
    protected override void WndProc(ref Message m){
      if(m.Msg==0x1c && m.WParam==IntPtr.Zero && !dispensado && menu.Visible)
        menu.Close(ToolStripDropDownCloseReason.AppFocusChange);
      base.WndProc(ref m);
    }
    internal void Fechar(){if(menu.Visible)menu.Close(ToolStripDropDownCloseReason.CloseCalled);}
    public void Dispose(){
      if(dispensado)return;
      dispensado=true;vigia.Stop();tray.MouseDown-=AoPressionar;tray.MouseUp-=AoSoltar;
      menu.Closed-=AoFechar;Fechar();vigia.Dispose();DestroyHandle();
    }
  }
}
