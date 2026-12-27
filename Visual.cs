using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Traduz {
  static class Visual {
    internal static Color Ink(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
    internal sealed class Theme {
      public Color bg,edge,fg,sub,hover,mint,blue,gold,tint,onMint,focus;
      public Theme(bool light){
        bg=Ink(light?0xFCFDFD:0x151C20);edge=Ink(light?0xD0DBDC:0x38474E);
        fg=Ink(light?0x14262A:0xF3F8F8);sub=Ink(light?0x506469:0xABBDC2);
        hover=Ink(light?0xEBF1F2:0x243036);mint=Ink(light?0x006754:0x76E4C4);
        blue=Ink(light?0x195DA0:0x8AC8FF);gold=Ink(light?0x8D480D:0xFFC380);
        tint=Ink(light?0xD9F5EC:0x183D37);onMint=bg;focus=blue;
        if(SystemInformation.HighContrast){
          bg=SystemColors.Menu;edge=fg=sub=mint=blue=gold=SystemColors.MenuText;hover=SystemColors.Highlight;
          tint=bg;onMint=bg;focus=SystemColors.Highlight;
        }
      }
      public static Theme Current(){
        bool light=false;
        try{light=Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0),1);}
        catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}catch(System.IO.IOException){}
        return new Theme(light);
      }
    }
    internal static GraphicsPath Round(float x,float y,float w,float h,float r){
      var p=new GraphicsPath();float d=r*2;
      p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
      p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    internal static Pen Stroke(Color c,float width){
      return new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
    }
    // O mesmo desenho em unidades de 32 px gera o ícone da bandeja e a marca das janelas.
    internal static void Mark(Graphics g,float x,float y,float side){
      var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(side/32,side/32);
      g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var frente=new GraphicsPath())
      using(var tinta=new SolidBrush(Ink(0x062C30)))
      using(var jade=new LinearGradientBrush(new Point(5,2),new Point(23,29),Ink(0x94F3C6),Ink(0x2DD4C4)))
      using(var contorno=new Pen(Color.FromArgb(100,8,81,78),.8f)){
        frente.AddArc(1,1,14,14,180,90);frente.AddArc(17,1,14,14,270,90);
        frente.AddArc(17,13,14,14,0,90);frente.AddLine(18,27,10,31);
        frente.AddBezier(10,31,8,32,8,31,8,30);frente.AddLine(8,30,8,27);
        frente.AddArc(1,13,14,14,90,90);frente.CloseFigure();
        g.FillPath(jade,frente);g.DrawPath(contorno,frente);
        // A seta é a barra do T. Os terminais retos mantêm a silhueta em 16 px.
        g.FillPolygon(tinta,new PointF[]{new PointF(6,10),new PointF(20,10),new PointF(17,7),
          new PointF(20,4.5f),new PointF(27.5f,12),new PointF(20,19.5f),new PointF(17,17),
          new PointF(20,14),new PointF(15,14),new PointF(15,22),new PointF(11,22),new PointF(11,14),new PointF(6,14)});
      }
      g.Restore(save);
    }
    internal static void Foco(Graphics g,Rectangle r,Color cor,float z){
      int recuo=(int)Math.Ceiling(3*z);
      r.Inflate(-recuo,-recuo);
      if(r.Width<8||r.Height<8)return;
      using(var p=Round(r.Left,r.Top,r.Width-1,r.Height-1,4*z))
      using(var borda=new Pen(cor,Math.Max(1.5f,1.65f*z)))g.DrawPath(borda,p);
    }
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr janela,int atributo,ref int valor,int tamanho);
    internal static void Moldura(Form dialogo,Theme tema){
      dialogo.HandleCreated+=(s,e)=>{
        if(SystemInformation.HighContrast)return;
        int escuro=tema.bg.GetBrightness()<.5f?1:0;
        // Em versões antigas o DWM pode recusar o atributo. Preserve a moldura nativa.
        try{DwmSetWindowAttribute(dialogo.Handle,20,ref escuro,sizeof(int));}
        catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
      };
    }
    internal static Font Face(float size,bool strong){
      return new Font(strong?"Segoe UI Semibold":"Segoe UI",size,GraphicsUnit.Pixel);
    }
    internal const TextFormatFlags Flags=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsClipping|TextFormatFlags.PreserveGraphicsTranslateTransform;
    internal static void Label(Graphics g,string s,Font f,Color color,Rectangle rect,TextFormatFlags extra){
      // DT_VCENTER só tem efeito em uma linha. Centralize o bloco completo
      // quando o texto precisar quebrar, com a mesma largura usada no desenho.
      if((extra&TextFormatFlags.WordBreak)!=0){
        int height=TextRenderer.MeasureText(g,s,f,new Size(Math.Max(1,rect.Width),10000),Flags|extra).Height;
        int dy=Math.Max(0,(rect.Height-height)/2);
        rect.Y+=dy;rect.Height-=dy;
        TextRenderer.DrawText(g,s,f,rect,color,Flags|extra);
        return;
      }
      TextRenderer.DrawText(g,s,f,rect,color,Flags|TextFormatFlags.VerticalCenter|extra);
    }
    [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(Point pt,int flags);
    [DllImport("shcore.dll")]static extern int GetDpiForMonitor(IntPtr monitor,int kind,out uint dx,out uint dy);
    internal static float Zoom(Point pt){
      uint x,y;return GetDpiForMonitor(MonitorFromPoint(pt,2),0,out x,out y)==0 && x>=96?x/96f:1f;
    }
    internal static void Reajustar(ContextMenuStrip menu){
      var r=menu.Renderer as Tray;
      if(r!=null){r.Fit(menu);menu.Invalidate();}
    }
    internal static void Menu(ContextMenuStrip menu){
      menu.Items[0].Enabled=false;
      var r=new Tray();menu.Renderer=r;
      menu.Opening+=(sender,e)=>r.Fit(menu);
      menu.Disposed+=(sender,e)=>r.Release();
    }
    internal static ToolStripItem Seletor(bool ingles,Action<bool> aoMudar){
      return new IdiomaHost(new Idiomas(ingles,aoMudar));
    }
    internal static void DefinirIdioma(ToolStripItem item,bool ingles){
      ((IdiomaHost)item).Grupo.Definir(ingles);
    }
    sealed class IdiomaHost:ToolStripControlHost {
      internal readonly Idiomas Grupo;
      internal IdiomaHost(Idiomas grupo):base(grupo){
        Grupo=grupo;AutoSize=false;Margin=Padding.Empty;Padding=Padding.Empty;
        AccessibleName=grupo.AccessibleName;AccessibleDescription=grupo.AccessibleDescription;AccessibleRole=AccessibleRole.Grouping;
      }
      protected override bool ProcessCmdKey(ref Message m,Keys k){
        if(Enabled&&(Selected||Grupo.ContainsFocus)&&Grupo.Tecla(k))return true;
        return base.ProcessCmdKey(ref m,k);
      }
    }
    sealed class Idiomas:UserControl {
      readonly Opcao espanhol=new Opcao("Espanhol",0),ingles=new Opcao("Inglês",1);
      bool ajustando;
      Theme tema;
      float z;
      int larguraMenu;
      int D(int n){return (int)Math.Round(n*z);}
      internal Idiomas(bool en,Action<bool> mudou){
        AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;TabStop=true;
        AccessibleName="Traduzir do português para";AccessibleRole=AccessibleRole.Grouping;
        AccessibleDescription="Textos em outros idiomas são traduzidos para o português.";
        Controls.Add(espanhol);Controls.Add(ingles);
        Definir(en);
        foreach(var botao in new[]{espanhol,ingles}){
          botao.CheckedChanged+=(s,e)=>{
            if(!ajustando&&botao.Checked&&mudou!=null)mudou(botao==ingles);
          };
        }
      }
      // Restaurar a opção anterior se a gravação falhar não deve tentar salvá-la.
      internal void Definir(bool en){
        ajustando=true;
        try{(en?ingles:espanhol).Checked=true;}
        finally{ajustando=false;}
      }
      internal bool Tecla(Keys k){
        if(k!=Keys.Left&&k!=Keys.Right)return false;
        var alvo=k==Keys.Right?ingles:espanhol;
        alvo.Checked=true;
        if(ContainsFocus)(ingles.Checked?ingles:espanhol).Focus();
        return true;
      }
      protected override bool ProcessCmdKey(ref Message m,Keys k){
        return Tecla(k)||base.ProcessCmdKey(ref m,k);
      }
      internal void Ajustar(Theme t,float scale,Font f,int largura){
        tema=t;z=scale;larguraMenu=largura;BackColor=t.bg;ForeColor=t.fg;
        Alinhar();
        foreach(var b in new[]{espanhol,ingles}){
          b.Tema=t;b.Escala=z;b.Font=f;b.BackColor=t.bg;b.ForeColor=t.fg;
        }
        Invalidate(true);
      }
      // O recuo reservado pelo ContextMenuStrip varia com o DPI e o tema.
      void Alinhar(){
        if(tema==null)return;
        int x=Math.Max(0,D(16)-Left),gap=D(6),largura=(Math.Min(Width-x,larguraMenu-2*D(16))-gap)/2;
        espanhol.Bounds=new Rectangle(x,D(30),largura,D(40));
        ingles.Bounds=new Rectangle(x+largura+gap,D(30),largura,D(40));
      }
      protected override void OnLocationChanged(EventArgs e){base.OnLocationChanged(e);Alinhar();}
      protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Alinhar();}
      protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        if(tema==null)return;
        var g=e.Graphics;
        int x=espanhol.Left,w=ingles.Right-x;
        Label(g,"Do português para",Font,tema.fg,new Rectangle(x,D(1),w,D(25)),TextFormatFlags.SingleLine);
        using(var detalhe=Face(13*z,false))
          Label(g,"Demais idiomas   →   Português",detalhe,tema.sub,new Rectangle(x,D(72),w,D(26)),TextFormatFlags.SingleLine);
      }
    }
    sealed class Opcao:RadioButton {
      internal Theme Tema;
      internal float Escala;
      bool sobre;
      internal Opcao(string nome,int indice){
        Text=AccessibleName=nome;TabIndex=indice;AutoSize=false;Appearance=Appearance.Button;
        DoubleBuffered=true;UseVisualStyleBackColor=false;Cursor=Cursors.Hand;
      }
      protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
      protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;Invalidate();}
      protected override void OnPaint(PaintEventArgs e){
        var t=Tema;if(t==null)return;
        bool hc=SystemInformation.HighContrast;
        bool hit=sobre&&Enabled&&MouseButtons==MouseButtons.Left;
        Color fundo=Checked?(hc?SystemColors.Highlight:Enabled?t.tint:t.hover):sobre&&Enabled&&!hc?t.hover:t.bg;
        Color tinta=Checked?(hc?SystemColors.HighlightText:Enabled?t.mint:t.sub):Enabled?t.fg:t.sub;
        var g=e.Graphics;g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
        float z=Escala;
        using(var path=Round(1,1,Width-3,Height-3,9*z))
        using(var b=new SolidBrush(fundo))
        using(var edge=new Pen(hit?t.focus:Checked?tinta:sobre?t.sub:t.edge,(hit?2:1)*z)){
          g.FillPath(b,path);g.DrawPath(edge,path);
        }
        if(Checked){
          float y=Height*.5f;
          using(var pen=Stroke(tinta,1.8f*z))
            g.DrawLines(pen,new[]{new PointF(13*z,y),new PointF(16*z,y+3*z),new PointF(22*z,y-4*z)});
        }
        // A legenda continua no mesmo ponto ao trocar o idioma.
        Label(g,Text,Font,tinta,ClientRectangle,TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine);
        if(Focused&&ShowFocusCues)Foco(g,ClientRectangle,hc?tinta:t.focus,z);
      }
    }
    internal sealed class Tray:ToolStripRenderer {
      Theme t=Theme.Current();
      Font body,detail,title,emphasis,key;
      float z;
      int D(int n){return (int)Math.Round(n*z);}
      public void Release(){foreach(var font in new[]{body,detail,title,emphasis,key})if(font!=null)font.Dispose();}
      public void Fit(ContextMenuStrip m){
        var here=m.Tag is Point?(Point)m.Tag:Cursor.Position;
        Ajustar(m,Zoom(here),Screen.FromPoint(here).WorkingArea.Size,Theme.Current());
      }
      // O conteúdo disponível muda com a conexão. Dimensione também avisos
      // com várias linhas antes de posicionar o menu junto ao relógio.
      internal void Ajustar(ContextMenuStrip m,float escala,Size area,Theme tema){
        int altura=Layout(m,escala,area,tema,false);
        // Em telas muito baixas, retire primeiro o espaço entre comandos.
        // Se ainda não couber, o próprio menu do Windows oferece rolagem.
        for(int i=0;i<3&&altura>area.Height;i++){
          float ajuste=escala*(area.Height-12)/altura;
          bool compacto=ajuste<1f;
          escala=Math.Max(.85f,compacto?Math.Min(1f,ajuste*1.10f):ajuste);
          altura=Layout(m,escala,area,tema,compacto);
        }
      }
      static bool Mensagem(ToolStripItem it){return it.Name=="Estado"||it.Name=="Aviso";}
      internal static void EstadoNoTopo(ContextMenuStrip m){
        var st=m.Items["Estado"];
        if(st==null)return;
        // O estado normal cabe sob o nome. Erros e conflitos precisam de largura inteira.
        bool pronto=st.Text=="Pronto para traduzir";
        st.Available=!pronto;
        m.Items[0].AccessibleDescription=pronto?st.Text+" · "+m.Items[0].Tag:st.Text;
      }
      static string Atalho(string texto){
        int i=texto.IndexOf('·');
        return i<0?Tecla.Padrao.ToString():texto.Substring(i+1).Trim();
      }
      int Layout(ContextMenuStrip m,float scale,Size area,Theme theme,bool compacto){
        t=theme;m.BackColor=t.bg;m.ForeColor=t.fg;
        m.SuspendLayout();
        try{
          EstadoNoTopo(m);
          if(z!=scale){
            Release();z=scale;
            body=Face(14*z,false);detail=Face(13*z,false);title=Face(18*z,true);
            emphasis=Face(14*z,true);key=Face(13*z,true);
            m.Font=body;m.Padding=new Padding(D(6));
          }
          int width=D(324),limit=Math.Min(D(490),area.Width-D(24));
          foreach(ToolStripItem it in m.Items){
            it.AutoSize=false;
            it.Font=it.Name=="Titulo"?title:it.Name=="Estado"?emphasis:it.Name=="Aviso"?detail:body;
            if(!it.Available||Mensagem(it)||it is IdiomaHost||it is ToolStripSeparator)continue;
            if(it.Name=="Titulo"){
              int nome=TextRenderer.MeasureText(it.Tag as string??"",detail,Size.Empty,Flags).Width;
              int tecla=TextRenderer.MeasureText(Atalho(it.Text),key,Size.Empty,Flags).Width;
              width=Math.Max(width,Math.Min(D(184),nome)+tecla+D(130));
            }else width=Math.Max(width,TextRenderer.MeasureText(it.Text,it.Font).Width+D(66));
          }
          width=Math.Min(width,limit);
          foreach(ToolStripItem it in m.Items){
            var host=it as IdiomaHost;
            var ramo=it as ToolStripDropDownItem;
            if(ramo!=null&&ramo.HasDropDownItems){
              var sub=ramo.DropDown;
              sub.Renderer=this;sub.Font=body;sub.BackColor=t.bg;sub.ForeColor=t.fg;
              foreach(ToolStripItem item in sub.Items)if(!(item is ToolStripSeparator)){
                item.Font=body;item.Padding=new Padding(D(11),D(7),D(11),D(7));
              }
            }
            if(host!=null){
              host.Size=new Size(width-D(16),D(102));
              host.Grupo.Ajustar(t,z,emphasis,width);
              continue;
            }
            int h=D(it.Name=="Titulo"?(compacto?56:64):it is ToolStripSeparator?(compacto?6:11):(compacto?27:37));
            if(Mensagem(it)&&it.Available){
              int need=TextRenderer.MeasureText(it.Text,it.Font,new Size(Math.Max(1,width-D(68)),10000),Flags|TextFormatFlags.WordBreak).Height;
              h=Math.Max(D(26),need+D(6));
            }
            it.Size=new Size(width,h);
          }
          m.MaximumSize=new Size(width,area.Height-D(8));m.MinimumSize=new Size(width,0);
        }finally{m.ResumeLayout(true);}
        int height=m.Padding.Vertical+D(10);
        foreach(ToolStripItem item in m.Items)if(item.Available)height+=item.Height+item.Margin.Vertical;
        return height;
      }
      protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(t.bg);}
      protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
        using(var pen=new Pen(t.edge))e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
      }
      protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
        int y=e.Item.Height/2;
        using(var pen=new Pen(t.edge))e.Graphics.DrawLine(pen,D(16)-e.Item.Bounds.X,y,e.ToolStrip.Width-D(16)-e.Item.Bounds.X,y);
      }
      void Cabecalho(Graphics g,ToolStripItem it,int w,int h,Color fg,bool selected){
        var label=Atalho(it.Text);
        bool hc=SystemInformation.HighContrast;
        int largura=TextRenderer.MeasureText(label,key,Size.Empty,Flags).Width+D(40);
        largura=Math.Min(largura,w-D(130));
        int x=w-largura-D(16),y=(h-D(32))/2;
        Mark(g,D(16),(h-D(36))/2,D(36));
        Label(g,"Traduz",title,fg,new Rectangle(D(62),h/2-D(24),x-D(65),D(25)),TextFormatFlags.SingleLine);
        var estadoMenu=it.Owner.Items["Estado"];
        bool pronto=estadoMenu!=null&&!estadoMenu.Available&&estadoMenu.Text=="Pronto para traduzir";
        int subX=D(62);
        if(pronto){
          using(var b=new SolidBrush(selected&&hc?fg:t.mint))
            g.FillEllipse(b,D(63),h/2+D(8),D(7),D(7));
          subX=D(76);
        }
        Label(g,pronto?"Pronto para traduzir":it.Tag as string??"",detail,selected&&hc?fg:t.sub,
          new Rectangle(subX,h/2+D(1),Math.Max(1,x-subX-D(4)),D(20)),TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        Color tinta=selected?fg:it.Enabled?t.fg:t.sub;
        using(var path=Round(x,y,largura,D(32),D(8)))
        using(var fill=new SolidBrush(selected||hc?t.bg:t.hover))
        using(var pen=new Pen(selected?t.focus:t.edge,z)){
          if(!hc)g.FillPath(fill,path);
          g.DrawPath(pen,path);
        }
        Label(g,label,key,tinta,new Rectangle(x+D(10),y,largura-D(31),D(32)),TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        var estado=g.Save();g.TranslateTransform(x+largura-D(23),y+D(7));g.ScaleTransform(z,z);
        using(var pen=Stroke(tinta,1.45f)){
          g.DrawPolygon(pen,new[]{new Point(3,10),new Point(11,2),new Point(14,5),new Point(6,13),new Point(2,14)});
          g.DrawLine(pen,9,4,12,7);
        }
        g.Restore(estado);
      }
      void Simbolo(Graphics g,ToolStripItem it,Color fg){
        var texto=it.Text;
        var saved=g.Save();g.TranslateTransform(D(16),it.Height/2-D(9));g.ScaleTransform(z,z);
        using(var p=Stroke(fg,1.55f)){
          if(it.Name=="Estado"||it.Name=="Aviso"){
            bool aviso=it.Name=="Aviso",pronto=!aviso&&texto.StartsWith("Pronto"),ocupado=!aviso&&texto.EndsWith("…");
            p.Color=pronto?t.mint:ocupado?t.blue:t.gold;
            if(pronto)using(var b=new SolidBrush(p.Color))g.FillEllipse(b,5,5,8,8);
            else if(ocupado)g.DrawArc(p,4,4,10,10,-90,250);
            else if(texto.StartsWith("Atalho pausado")){g.DrawLine(p,6,4,6,14);g.DrawLine(p,12,4,12,14);}
            else{g.DrawEllipse(p,2,2,14,14);g.DrawLine(p,9,5,9,9);g.DrawLine(p,9,12,9,12.5f);}
          }else if(it.Name=="Reconectar"){
            g.DrawArc(p,3,3,12,12,-14,338);g.DrawLines(p,new[]{new Point(10,5),new Point(14,5),new Point(14,1)});
          }else if(texto=="Preferências"){
            g.DrawLine(p,2,5,16,5);g.DrawLine(p,2,13,16,13);
            g.DrawLine(p,6,2,6,8);g.DrawLine(p,12,10,12,16);
          }else if(texto=="Última tradução"){
            g.DrawLines(p,new[]{new Point(2,5),new Point(15,5),new Point(12,2)});
            g.DrawLines(p,new[]{new Point(16,13),new Point(3,13),new Point(6,16)});
          }else if(texto.StartsWith("Histórico")){
            g.DrawArc(p,2,2,14,14,185,345);g.DrawLines(p,new[]{new Point(9,5),new Point(9,9),new Point(12,11)});
          }else if(texto.StartsWith("Conta")){
            g.DrawEllipse(p,6,2,6,6);g.DrawArc(p,3,10,12,10,180,180);
          }else if(texto.StartsWith("Praticar")){
            g.DrawRectangle(p,1,3,16,12);g.DrawLine(p,6,12,12,12);
            foreach(int x in new[]{4,7,10,13})foreach(int y in new[]{6,9})g.DrawLine(p,x,y,x+.35f,y);
          }else if(texto=="Diagnóstico"){
            g.DrawLines(p,new[]{new Point(1,10),new Point(5,10),new Point(8,3),new Point(11,15),new Point(14,9),new Point(17,9)});
          }else if(texto.StartsWith("Pausar")){p.Width=2.4f;g.DrawLine(p,6,4,6,14);g.DrawLine(p,12,4,12,14);}
          else if(texto.StartsWith("Retomar")||texto.StartsWith("Tentar"))g.DrawPolygon(p,new[]{new Point(5,3),new Point(14,9),new Point(5,15)});
          else if(texto=="Sair"){g.DrawArc(p,3,3,12,12,-48,276);g.DrawLine(p,9,2,9,8);}
          else{g.DrawLine(p,3,15,3,10);g.DrawLine(p,9,15,9,3);g.DrawLine(p,15,15,15,6);}
        }
        g.Restore(saved);
      }
      protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
        // A seta é desenhada junto do texto para acompanhar os recuos do menu.
      }
      protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
        var it=e.Item;var g=e.Graphics;
        int x=it.Bounds.X,w=e.ToolStrip.Width,h=it.Height;
        var pintura=g.Save();
        g.TranslateTransform(-x,0);g.SmoothingMode=SmoothingMode.AntiAlias;
        bool selected=it.Selected&&it.Enabled;
        Color fg=it.Name=="Aviso"?t.gold:it.Enabled||it.Name=="Estado"||it.Name=="Titulo"?t.fg:t.sub;
        if(selected){
          using(var path=Round(D(6),D(1),w-D(12),h-D(2),D(7)))
          using(var b=new SolidBrush(t.hover))g.FillPath(b,path);
          if(SystemInformation.HighContrast)fg=SystemColors.HighlightText;
        }
        if(!(e.ToolStrip is ContextMenuStrip)){
          Label(g,it.Text,body,it.Enabled?fg:t.fg,new Rectangle(D(14),0,Math.Max(1,w-D(28)),h),TextFormatFlags.SingleLine);
          g.Restore(pintura);return;
        }
        if(it.Name=="Titulo"){Cabecalho(g,it,w,h,fg,selected);g.Restore(pintura);return;}
        Simbolo(g,it,!selected&&it.Enabled?t.sub:fg);
        int end=w-D(16);
        var ramo=it as ToolStripDropDownItem;
        if(ramo!=null&&ramo.HasDropDownItems){
          using(var p=Stroke(selected?fg:t.sub,1.55f*z)){
            int a=end-D(9),b=h/2;
            g.DrawLines(p,new[]{new Point(a,b-D(4)),new Point(a+D(4),b),new Point(a,b+D(4))});
          }
          end-=D(18);
        }
        if(it.Text=="Preferências"&&it.Tag is string){
          Label(g,(string)it.Tag,detail,selected?fg:t.sub,new Rectangle(end-D(118),0,D(118),h),TextFormatFlags.Right|TextFormatFlags.SingleLine);
          end-=D(120);
        }
        Label(g,it.Text,it.Font,fg,new Rectangle(D(46),0,end-D(46),h),
          Mensagem(it)?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        g.Restore(pintura);
      }
    }
  }
  // Escolha uma vez por operação. Mover o mouse até Cancelar não desloca o botão.
  internal struct Ancora {
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern bool GetGUIThreadInfo(uint tid,ref GuiInfo info);
    [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr hwnd,ref Point p);
    [StructLayout(LayoutKind.Sequential)]struct GuiInfo {
      public int size,flags;public IntPtr active,focus,capture,menu,move,caret;public int left,top,right,bottom;
    }
    internal Rectangle Area;
    Point mouse,ponto;
    bool peloAviso;
    internal static Ancora Capturar(bool peloAviso=false){
      Point cursor=Cursor.Position;
      if(peloAviso)return new Ancora{Area=Screen.FromPoint(cursor).WorkingArea,peloAviso=true,mouse=cursor};
      var info=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
      if(GetGUIThreadInfo(0,ref info)){
        var p=new Point(info.left,info.bottom);
        if(info.caret!=IntPtr.Zero&&ClientToScreen(info.caret,ref p))
          return new Ancora{Area=Screen.FromPoint(p).WorkingArea,ponto=p,mouse=cursor};
      }
      var tela=Screen.FromHandle(info.focus!=IntPtr.Zero?info.focus:GetForegroundWindow());
      return new Ancora{Area=tela.WorkingArea,ponto=cursor,mouse=cursor};
    }
    static double Distancia(Rectangle r,Point p){
      double x=Math.Max(0,Math.Max(r.Left-p.X,p.X-r.Right));
      double y=Math.Max(0,Math.Max(r.Top-p.Y,p.Y-r.Bottom));
      return x*x+y*y;
    }
    internal Rectangle Posicionar(int w,int h,int margem){
      // O painel que substitui o botão Ajustar cobre a área do clique duplo.
      if(peloAviso)return new Rectangle(mouse.X<Area.Left+Area.Width/2?Area.Left+margem:Area.Right-w-margem,
        mouse.Y<Area.Top+Area.Height/2?Area.Top+margem:Area.Bottom-h-margem,w,h);
      return Afastar(Area,w,h,margem,ponto,mouse);
    }
    internal static Rectangle Afastar(Rectangle area,int w,int h,int margem,Point ponto,Point mouse){
      Rectangle melhor=Rectangle.Empty;
      double maior=-1;
      for(int i=0;i<4;i++){
        var r=new Rectangle((i&1)==0?area.Right-w-margem:area.Left+margem,
          (i&2)==0?area.Bottom-h-margem:area.Top+margem,w,h);
        double livre=Distancia(r,ponto);
        if(area.Contains(mouse))livre=Math.Min(livre,Distancia(r,mouse));
        if(livre>maior){maior=livre;melhor=r;}
      }
      return melhor;
    }
  }
  // Mantém teclado, foco, diálogos e acessibilidade do botão nativo. A pintura
  // não depende de controles transparentes nem de animação contínua.
  internal sealed class Comando:Button{
    readonly Visual.Theme t;
    bool principal;
    readonly bool link;
    internal bool Principal{set{principal=value;Invalidate();}}
    bool sobre,pressionado;
    internal Comando(Visual.Theme tema,bool destaque=false,bool texto=false){
      t=tema;principal=destaque;link=texto;DoubleBuffered=true;
      Cursor=Cursors.Hand;UseMnemonic=false;UseVisualStyleBackColor=false;
      FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
      BackColor=t.bg;ForeColor=t.fg;
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;Invalidate();}
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);pressionado=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){
      base.OnMouseDown(e);pressionado=e.Button==MouseButtons.Left;Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){pressionado=false;base.OnMouseUp(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
      var g=e.Graphics;float z=Height/44f;
      g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
      bool ativo=Enabled&&sobre;
      Color fundo=!Enabled?t.hover:principal?ativo?t.fg:t.mint:ativo?t.edge:link?t.bg:t.hover;
      Color cor=!Enabled?t.sub:principal?t.onMint:link?t.blue:t.fg;
      if(SystemInformation.HighContrast){
        fundo=Enabled&&(principal||ativo)?SystemColors.Highlight:t.bg;
        cor=fundo==t.bg?t.fg:SystemColors.HighlightText;
      }
      using(var forma=Visual.Round(1,1,Width-3,Height-3,9*z))
      using(var b=new SolidBrush(fundo))
      using(var borda=new Pen(SystemInformation.HighContrast?t.fg:fundo)){
        g.FillPath(b,forma);g.DrawPath(borda,forma);
      }
      var r=ClientRectangle;if(ativo&&pressionado)r.Offset(0,1);
      Visual.Label(g,Text,Font,cor,r,TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
      if(Focused&&ShowFocusCues)Visual.Foco(g,ClientRectangle,principal||SystemInformation.HighContrast?cor:t.focus,z);
    }
  }
  internal sealed class ListaVisual:ComboBox{
    readonly Visual.Theme t;
    readonly float escala;
    float z{get{return escala>0?escala:DeviceDpi/96f;}}
    int D(int valor){return (int)Math.Round(valor*z);}
    internal ListaVisual(Visual.Theme tema,float zoom=0){
      t=tema;escala=zoom;
      var c=this;
      c.DropDownStyle=ComboBoxStyle.DropDownList;c.FlatStyle=FlatStyle.Flat;
      c.BackColor=SystemInformation.HighContrast?t.bg:t.hover;c.ForeColor=t.fg;c.DrawMode=DrawMode.OwnerDrawFixed;
      c.ItemHeight=D(28);
      c.SelectedIndexChanged+=(s,e)=>c.Invalidate();
      c.GotFocus+=(s,e)=>c.Invalidate();
      c.LostFocus+=(s,e)=>c.Invalidate();
      c.DrawItem+=(s,e)=>{
        bool ativo=(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0;
        var fundo=ativo?t.blue:t.hover;
        var tinta=ativo?t.bg:t.fg;
        if(SystemInformation.HighContrast){fundo=ativo?SystemColors.Highlight:t.bg;tinta=ativo?SystemColors.HighlightText:t.fg;}
        using(var b=new SolidBrush(fundo))e.Graphics.FillRectangle(b,e.Bounds);
        if(e.Index>=0&&e.Index<c.Items.Count)Visual.Label(e.Graphics,c.Items[e.Index].ToString(),Font,tinta,
          Rectangle.Inflate(e.Bounds,-D(8),0),TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        if((e.State&DrawItemState.Focus)!=0)ControlPaint.DrawFocusRectangle(e.Graphics,e.Bounds,tinta,fundo);
      };
    }
    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    static extern uint GetObjectType(IntPtr handle);
    protected override void WndProc(ref Message m){
      base.WndProc(ref m);
      if(t==null||SystemInformation.HighContrast||!IsHandleCreated||Width<20||Height<12)return;
      if(m.Msg!=0xf&&m.Msg!=0x318&&m.Msg!=0x317)return;
      // WM_PAINT pode chegar com um parâmetro interno do WinForms. Somente
      // WM_PRINT e WM_PRINTCLIENT fornecem um DC de destino ao chamador.
      bool imprimir=m.Msg!=0xf;
      if(imprimir&&GetObjectType(m.WParam)!=10&&GetObjectType(m.WParam)!=3)return;
      using(var g=imprimir?Graphics.FromHdc(m.WParam):CreateGraphics()){
        var tema=t;
        using(var fundo=new SolidBrush(tema.bg))g.FillRectangle(fundo,ClientRectangle);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=Visual.Round(1,1,Width-3,Height-3,D(7)))
        using(var b=new SolidBrush(tema.hover))
        using(var pen=new Pen(Focused?tema.blue:tema.edge,z)){
          g.FillPath(b,p);g.DrawPath(pen,p);
        }
        int x=Width-D(17),y=Height/2,r=D(4);
        using(var pen=Visual.Stroke(tema.sub,1.6f*z))
          g.DrawLines(pen,new[]{new Point(x-r,y-r/2),new Point(x,y+r/2),new Point(x+r,y-r/2)});
        string texto=SelectedIndex<0?(Enabled?"Selecione…":"—"):Text;
        Visual.Label(g,texto,Font,Enabled&&SelectedIndex>=0?tema.fg:tema.sub,new Rectangle(D(11),0,Width-D(38),Height),
          TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
      }
    }
  }
  sealed class Aviso:Form {
    Ancora ancora;
    public event Action<int,string> Changed;
    public event Action Cancelar;
    public event Action Ajustar;
    Action repetir;
    internal bool Confirmou {get;private set;}
    internal bool AguardaConfirmacao {get{return state==7&&Visible&&!Confirmou;}}
    internal void Confirmar(){if(AguardaConfirmacao)Confirmou=true;}
    internal void PedirConfirmacao(string trecho,string tecla){
      Confirmou=false;
      string amostra=trecho.Replace('\n',' ').Replace('\r',' ').Replace('\t',' ').Trim();
      var partes=new System.Globalization.StringInfo(amostra);
      if(partes.LengthInTextElements>56)amostra=partes.SubstringByTextElements(0,55)+"…";
      Set(7,"“"+amostra+"”",tecla);
    }
    internal void OferecerNovaTentativa(string texto,Action tentar){
      repetir=tentar;Set(6,texto,"");
    }
    public bool Leitura {get;set;}
    public string IdiomaResultado {get;set;}
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SystemParametersInfo(uint action,uint param,out uint value,uint flags);
    readonly Timer tick=new Timer();
    readonly Timer protegerClique=new Timer();
    readonly Stopwatch clock=new Stopwatch();
    Stopwatch operacao;
    Visual.Theme theme;
    int state;
    float z;
    string label="",value="";
    bool animate,hover,pressed,requested,entrando;
    Font body,small,num;
    int duracao;
    bool ComBotao{get{return state==1||state==4||state==6||state==7;}}
    internal Rectangle BotaoConfirmar{get{return state==7?BotaoAtual:Rectangle.Empty;}}
    internal Rectangle BotaoRepetir{get{return state==6?BotaoAtual:Rectangle.Empty;}}
    bool Interativo{get{return ComBotao||(protegerClique!=null&&protegerClique.Enabled);}}
    internal Rectangle BotaoCancelar{get{return state==1?BotaoAtual:Rectangle.Empty;}}
    internal Rectangle BotaoAjustar{get{return state==4?BotaoAtual:Rectangle.Empty;}}
    Rectangle BotaoAtual{get{return Botao(ClientSize,z,state);}}
    static Rectangle Botao(Size size,float z,int tipo){
      int largura=tipo==4?88:112;
      return new Rectangle(size.Width-(int)((largura+14)*z),(size.Height-(int)(36*z))/2,(int)(largura*z),(int)(36*z));
    }
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{
      get{var cp=base.CreateParams;cp.ExStyle|=0x08000080;if(!Interativo)cp.ExStyle|=0x20;else cp.ExStyle&=~0x20;return cp;}
    }
    public Aviso(){
      FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
      ShowInTaskbar=false;DoubleBuffered=true;TopMost=true;AutoScaleMode=AutoScaleMode.None;
      // Avisos passivos são janelas em camadas e usam WS_EX_TRANSPARENT.
      Opacity=.996;
      SetStyle(ControlStyles.Selectable,false);
      protegerClique.Tick+=(sender,e)=>{protegerClique.Stop();if(!IsDisposed)UpdateStyles();};
      tick.Tick+=(sender,e)=>{
        if(entrando){
          double etapa=Math.Min(1,clock.ElapsedMilliseconds/120d);
          Opacity=.84+.156*(1-Math.Pow(1-etapa,3));
          if(etapa>=1){entrando=false;tick.Interval=Intervalo;}
        }
        if(state==4||state==6||state==7){
          if(Selecao.Down(27)||clock.ElapsedMilliseconds>=duracao)Clear();
          return;
        }
        if(state!=1&&state!=5){Clear();return;}
        Invalidate();
      };
    }
    protected override void WndProc(ref Message m){
      if(m.Msg==0x21){m.Result=(IntPtr)3;return;} // WM_MOUSEACTIVATE, MA_NOACTIVATE
      // Não entregar o clique ao código de foco de Form. O aviso só reage
      // ao botão esquerdo, com pressão e soltura dentro do mesmo retângulo.
      if(m.Msg>=0x201&&m.Msg<=0x209){
        int xy=unchecked((int)m.LParam.ToInt64());
        bool hit=ComBotao&&!requested&&!protegerClique.Enabled&&BotaoAtual.Contains((short)xy,(short)(xy>>16));
        if(m.Msg==0x201&&hit){pressed=true;Invalidate(BotaoAtual);}
        if(m.Msg==0x202){
          bool acao=pressed&&hit;
          if(pressed){pressed=false;Invalidate(BotaoAtual);}
          if(acao){
            requested=true;hover=false;
            // A janela permanece sobre o ponto do clique até o fim da
            // janela de duplo clique, mesmo se a confirmação chegar já.
            protegerClique.Interval=SystemInformation.DoubleClickTime;protegerClique.Start();
            var acionar=state==4?Ajustar:state==6?repetir:state==7?(Action)Confirmar:Cancelar;
            Invalidate();if(acionar!=null)acionar();
          }
        }
        m.Result=IntPtr.Zero;return;
      }
      base.WndProc(ref m);
    }
    protected override void OnMouseMove(MouseEventArgs e){
      base.OnMouseMove(e);
      if(state==4||state==6)clock.Stop();
      bool inside=ComBotao&&!requested&&BotaoAtual.Contains(e.Location);
      if(inside!=hover){hover=inside;Invalidate(BotaoAtual);}
    }
    protected override void OnMouseLeave(EventArgs e){
      base.OnMouseLeave(e);hover=pressed=false;
      if((state==4||state==6)&&Visible)clock.Start();
      Invalidate();
    }
    public void Clear(){
      tick.Stop();clock.Stop();operacao=null;repetir=null;pressed=hover=entrando=false;Hide();
      if(state==7){label="";AccessibleDescription="";}
    }
    int Intervalo{get{return state==1||state==5?(animate?40:250):state==4||state==6||state==7?55:duracao;}}
    internal static Size Measure(float scale,string text,bool stamp,int limit){
      using(var f=Visual.Face(15*scale,true)){
        int margin=(int)(scale*(stamp?196:73));
        int width=Math.Min(limit,stamp?(int)(scale*382):Math.Max((int)(scale*288),TextRenderer.MeasureText(text,f).Width+margin));
        int y=TextRenderer.MeasureText(text,f,new Size(Math.Max(1,width-margin),1000),Visual.Flags|TextFormatFlags.WordBreak).Height;
        return new Size(width,Math.Max((int)(scale*72),y+(int)(scale*47)));
      }
    }
    public void Set(int type,string title,string timing){
      Set(type,title,timing,null);
    }
    public void Set(int type,string title,string timing,Stopwatch source){
      if(type!=6)repetir=null;
      bool novo=state!=1||!Visible||source!=operacao;
      tick.Stop();state=type;label=title;value=timing??"";clock.Restart();operacao=source;Text=type==7?"Traduz · Confirmar seleção":"Traduz · "+title;
      AccessibleName=Text;
      AccessibleDescription=type==6?"Tentar de novo com a mesma seleção. Esc para fechar.":type==1?"Pressione Esc para cancelar.":type==4?"Ajustar versões e tons. Esc para fechar.":value;
      if(novo||type!=1)requested=pressed=hover=false;
      if(IsHandleCreated)UpdateStyles();
      if(type==7)AccessibleDescription="Traduzir no painel com "+value+". Esc para cancelar. "+title;
      if(Changed!=null)Changed(type,type==7?"Confirmar seleção":title);
      if(!Visible||type==1&&novo)ancora=Ancora.Capturar();
      var a=ancora.Area;float scale=Visual.Zoom(new Point(a.Left+1,a.Top+1));
      if(z!=scale){
        DisposeFonts();z=scale;
        body=Visual.Face(15*z,true);small=Visual.Face(13*z,false);num=Visual.Face(14*z,true);
      }
      int margin=(int)(20*z);
      var size=Measure(z,label,ComBotao||value!="",Math.Min((int)(425*z),a.Width-2*margin));
      theme=Visual.Theme.Current();BackColor=theme.bg;
      Bounds=ancora.Posicionar(size.Width,size.Height,margin);
      if(Region==null||regionSize!=size){
        using(var p=Visual.Round(0,0,Width,Height,14*z)){Region=new Region(p);}regionSize=size;
      }
      uint motion,seconds,semTransparencia;
      animate=(type==1||type==5)&&!SystemInformation.HighContrast&&SystemParametersInfo(0x1042,0,out motion,0)&&motion!=0;
      entrando=!Visible&&animate&&SystemParametersInfo(0x1040,0,out semTransparencia,0)&&semTransparencia==0;
      Opacity=entrando?.84:.996;
      bool alerta=(type==3&&!title.StartsWith("Cancelado"))||title.StartsWith("Confira");
      duracao=type==7?15000:type==6?10000:type==4?7000:alerta?5000:2050;
      if(type!=1&&SystemParametersInfo(0x2016,0,out seconds,0)&&(seconds>5||alerta))
        duracao=Math.Max(duracao,(int)Math.Min(Int32.MaxValue,1000L*seconds));
      if(!Visible)Show();Invalidate();
      tick.Interval=entrando?24:Intervalo;tick.Start();
    }
    Size regionSize;
    protected override void OnPaint(PaintEventArgs e){
      long ms=(operacao??clock).ElapsedMilliseconds;
      if(theme!=null)PaintHud(e.Graphics,ClientSize,z,theme,state,label,state==1?Program.Seconds(ms):value,animate?ms:0,Leitura,hover,pressed,requested,body,small,num,IdiomaResultado);
    }
    internal static void Draw(Graphics g,Size size,float scale,Visual.Theme t,int kind,string text,string stamp,long ms){
      Draw(g,size,scale,t,kind,text,stamp,ms,false);
    }
    internal static void Draw(Graphics g,Size size,float scale,Visual.Theme t,int kind,string text,string stamp,long ms,bool leitura,string idioma=null){
      using(var f=Visual.Face(15*scale,true))
      using(var small=Visual.Face(13*scale,false))
      using(var num=Visual.Face(14*scale,true))
        PaintHud(g,size,scale,t,kind,text,stamp,ms,leitura,false,false,false,f,small,num,idioma);
    }
    static void PaintHud(Graphics g,Size size,float scale,Visual.Theme t,int kind,string text,string stamp,long ms,bool leitura,bool hover,bool pressed,bool requested,Font f,Font small,Font num,string idioma){
      int w=size.Width,h=size.Height;float z=scale;
      bool cancelado=kind==3&&text.StartsWith("Cancelado");
      bool warn=kind==3||kind==6||kind==7||text.StartsWith("Confira");
      bool versoes=kind==4&&text=="Versões";
      var accent=cancelado?t.sub:warn?t.gold:kind==5||versoes?t.blue:t.mint;
      g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var outline=Visual.Round(.5f,.5f,w-1,h-1,14*z))
      using(var edge=new Pen(t.edge))
      using(var bg=new SolidBrush(t.bg)){g.FillPath(bg,outline);g.DrawPath(edge,outline);}
      var save=g.Save();g.TranslateTransform(30*z,h*.5f);g.ScaleTransform(z,z);
      using(var pen=Visual.Stroke(accent,2.15f))
      using(var dot=new SolidBrush(accent))
      using(var faint=new SolidBrush(Color.FromArgb(28,accent))){
        g.FillEllipse(faint,-16,-16,32,32);
        if(kind==1||kind==5)g.DrawArc(pen,-9,-9,18,18,(ms%1000)*.36f-90,238);
        else if(cancelado){g.DrawLine(pen,-5,-5,5,5);g.DrawLine(pen,-5,5,5,-5);}
        else if(versoes){
          // O painel está disponível, mas a escrita pode não ter sido confirmada.
          g.DrawLine(pen,-6,-5,6,-5);g.DrawLine(pen,-6,0,6,0);g.DrawLine(pen,-6,5,2,5);
        }
        else if(!warn)g.DrawLines(pen,new[]{new Point(-7,0),new Point(-2,5),new Point(7,-5)});
        else{g.DrawLine(pen,0,-7,0,2);g.FillEllipse(dot,-1.4f,5,2.8f,2.8f);}
      }
      g.Restore(save);
      int x=(int)(57*z),right=w-(int)(16*z);
      var destino=kind==2||kind==4?(idioma=="PT"?"Português":idioma=="EN"?"Inglês":idioma=="ES"?"Espanhol":null):null;
      var caption=kind==7?"Confirmar · "+stamp:kind==5?"Preferências":destino??(leitura?"Leitura":"Traduz");
      var single=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
      int y=(int)(12*z),line=(int)(20*z);
      if(kind==1||kind==4||kind==6||kind==7){
        var b=Botao(size,z,kind);right=b.Left-(int)(12*z);
        bool hot=hover&&!requested,hc=SystemInformation.HighContrast;
        bool principal=(kind==6||kind==7)&&!requested;
        Color fundo=hc?(hot?SystemColors.Highlight:SystemColors.ButtonFace):
          principal?(hot?t.fg:t.mint):hot?t.edge:t.hover;
        Color tinta=hc?(hot?SystemColors.HighlightText:SystemColors.ControlText):requested?t.sub:principal?t.bg:t.fg;
        using(var path=Visual.Round(b.X,b.Y,b.Width-1,b.Height-1,7*z))
        using(var fill=new SolidBrush(fundo))
        using(var pen=new Pen(pressed?t.fg:principal?fundo:t.edge,pressed?2*z:z)){
          g.FillPath(fill,path);g.DrawPath(pen,path);
        }
        string acao=kind==7?"Traduzir":kind==6?"Tentar de novo":kind==4?"Ajustar":requested?"Cancelando…":"Cancelar";
        Visual.Label(g,acao,kind==6?small:num,tinta,b,TextFormatFlags.HorizontalCenter|single);
        int largura=Math.Max(1,right-x);
        if(kind==7&&TextRenderer.MeasureText(caption,small).Width>largura)caption="Confirmar seleção";
        if(kind!=7&&!String.IsNullOrEmpty(stamp))caption+="  ·  "+stamp;
        Visual.Label(g,caption,small,t.sub,new Rectangle(x,y,largura,line),single);
      }else{
        Visual.Label(g,caption,small,t.sub,new Rectangle(x,y,right-x,line),single);
        if(!String.IsNullOrEmpty(stamp)){
          int span=(int)(72*z);
          Visual.Label(g,stamp,num,accent,new Rectangle(right-span,0,span,h),TextFormatFlags.Right|TextFormatFlags.SingleLine);right-=span;
        }
      }
      Visual.Label(g,versoes?"Tradução disponível":text,f,t.fg,new Rectangle(x,(int)(32*z),Math.Max(1,right-x),h-(int)(45*z)),h<=(int)(72*z)?single:TextFormatFlags.WordBreak);
    }
    void DisposeFonts(){
      if(body!=null){body.Dispose();small.Dispose();num.Dispose();}
    }
    protected override void Dispose(bool disposing){
      if(disposing){tick.Dispose();protegerClique.Dispose();DisposeFonts();}
      base.Dispose(disposing);
    }
  }
}


