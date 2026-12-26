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
      public Color bg,edge,fg,sub,hover,mint,blue,gold;
      public Theme(bool light){
        bg=Ink(light?0xFAFBFD:0x191E29);edge=Ink(light?0xD6DBE3:0x3A4252);
        fg=Ink(light?0x152337:0xF5F7FC);sub=Ink(light?0x516079:0xB2BED2);
        hover=Ink(light?0xE9EEF6:0x2A3343);mint=Ink(light?0x00735E:0x6EE9C9);
        blue=Ink(light?0x195BB9:0x8BBFFF);gold=Ink(light?0x924600:0xFFC17B);
        if(SystemInformation.HighContrast){
          bg=SystemColors.Menu;edge=fg=sub=mint=blue=gold=SystemColors.MenuText;hover=SystemColors.Highlight;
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
    // A speech bubble and a T whose crossbar points to the target language.
    internal static void Mark(Graphics g,float x,float y,float side){
      var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(side/32,side/32);g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var bubble=new GraphicsPath())
      using(var fill=new LinearGradientBrush(new Point(7,2),new Point(25,29),Ink(0x86F6CB),Ink(0x40C1FA)))
      using(var edge=new Pen(Color.FromArgb(95,10,71,103),.85f))
      using(var pen=Stroke(Ink(0x102642),3.35f)){
        bubble.AddArc(1,1,14,14,180,90);bubble.AddArc(17,1,14,14,270,90);bubble.AddArc(17,13,14,14,0,90);
        bubble.AddLine(24,27,15,27);bubble.AddLine(15,27,8.5f,31);bubble.AddBezier(8.5f,31,7.6f,31.6f,7,31,7,30);
        bubble.AddLine(7,30,7,27);bubble.AddBezier(7,27,3,26.3f,1,24,1,20);bubble.CloseFigure();
        g.FillPath(fill,bubble);g.DrawPath(edge,bubble);
        g.DrawLine(pen,7,11,24,11);g.DrawLine(pen,14,11,14,21);
        g.DrawLines(pen,new[]{new Point(21,7),new Point(25,11),new Point(21,15)});
      }
      g.Restore(save);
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
        AccessibleName=grupo.AccessibleName;AccessibleRole=AccessibleRole.Grouping;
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
        AccessibleName="Para textos em português";AccessibleRole=AccessibleRole.Grouping;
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
        espanhol.Bounds=new Rectangle(x,D(28),largura,D(34));
        ingles.Bounds=new Rectangle(x+largura+gap,D(28),largura,D(34));
      }
      protected override void OnLocationChanged(EventArgs e){base.OnLocationChanged(e);Alinhar();}
      protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Alinhar();}
      protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        if(tema!=null)Label(e.Graphics,AccessibleName,Font,tema.fg,new Rectangle(espanhol.Left,0,Width-espanhol.Left,D(24)),TextFormatFlags.SingleLine);
      }
    }
    sealed class Opcao:RadioButton {
      internal Theme Tema;
      internal float Escala;
      bool sobre;
      internal Opcao(string nome,int indice){
        Text=AccessibleName=nome;TabIndex=indice;AutoSize=false;Appearance=Appearance.Button;
        DoubleBuffered=true;UseVisualStyleBackColor=false;
      }
      protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
      protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;Invalidate();}
      protected override void OnPaint(PaintEventArgs e){
        var t=Tema;if(t==null)return;
        bool hc=SystemInformation.HighContrast;
        Color fundo=Checked?(hc?SystemColors.Highlight:t.blue):sobre&&!hc?t.hover:t.bg;
        Color tinta=Checked?(hc?SystemColors.HighlightText:t.bg):t.fg;
        var g=e.Graphics;g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
        float z=Escala;
        using(var path=Round(1,1,Width-3,Height-3,7*z))
        using(var b=new SolidBrush(fundo))
        using(var edge=new Pen(Checked?fundo:sobre?t.blue:t.edge,z)){
          g.FillPath(b,path);g.DrawPath(edge,path);
        }
        if(Checked){
          float y=Height*.5f;
          using(var pen=Stroke(tinta,1.8f*z))
            g.DrawLines(pen,new[]{new PointF(13*z,y),new PointF(16*z,y+3*z),new PointF(22*z,y-4*z)});
        }
        // A legenda continua no mesmo ponto ao trocar o idioma.
        Label(g,Text,Font,tinta,ClientRectangle,TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine);
        int inset=(int)Math.Round(5*z);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-inset,-inset),tinta,fundo);
      }
    }
    sealed class Tray:ToolStripRenderer {
      Theme t=Theme.Current();
      Font body,detail,title,emphasis;
      float z;
      int D(int n){return (int)Math.Round(n*z);}
      public void Release(){foreach(var font in new[]{body,detail,title,emphasis})if(font!=null)font.Dispose();}
      public void Fit(ContextMenuStrip m){
        var here=m.Tag is Point?(Point)m.Tag:Cursor.Position;
        var area=Screen.FromPoint(here).WorkingArea;
        var theme=Theme.Current();
        float scale=Zoom(here);
        // Reserve espaço para o ponto do clique e as margens do menu.
        // Em telas baixas, considere também os avisos de várias linhas.
        int height=Layout(m,scale,area.Width,theme);
        if(height>area.Height&&scale>1f)
          Layout(m,Math.Max(1f,scale*(area.Height-12)/height),area.Width,theme);
      }
      int Layout(ContextMenuStrip m,float scale,int screenWidth,Theme theme){
        t=theme;m.BackColor=t.bg;m.ForeColor=t.fg;
        m.SuspendLayout();
        try{
        if(z!=scale){
          Release();z=scale;body=Face(14*z,false);detail=Face(13*z,false);title=Face(18*z,true);emphasis=Face(14*z,true);
          m.Font=body;m.Padding=new Padding(D(6),D(6),D(6),D(6));
        }
        int width=D(298),limit=Math.Min(D(390),screenWidth-D(34));
        for(int i=0;i<m.Items.Count;i++){
          var it=m.Items[i];it.AutoSize=false;
          it.Font=i==0?title:i==4?emphasis:i==1||i==2||i>=7?body:detail;
          // O texto de estado quebra em linhas sem deslocar o seletor
          // horizontalmente a cada atualização da conexão.
          if(it.Available&&i!=0&&(i<4||i>=7)&&!(it is IdiomaHost)){
            var parts=it.Text.Split('\t');
            int extra=parts.Length>1?130:i>=7?60:34;
            width=Math.Max(width,TextRenderer.MeasureText(parts[0],it.Font).Width+D(extra));
          }
        }
        width=Math.Min(width,limit);
        for(int i=0;i<m.Items.Count;i++){
          var it=m.Items[i];int h=D(i==0?62:i==1||i==2?26:i==4?30:i>=7?36:it is ToolStripSeparator?15:22);
          var host=it as IdiomaHost;
          if(host!=null){
            host.Size=new Size(width-D(16),D(68));
            host.Grupo.Ajustar(t,z,emphasis,width);
            continue;
          }
          if(i>=4&&i<=5&&it.Available){
            int need=TextRenderer.MeasureText(it.Text,it.Font,new Size(Math.Max(1,width-D(i==4?60:32)),10000),Flags|TextFormatFlags.WordBreak).Height;
            h=Math.Max(h,need+D(5));
          }
          it.Size=new Size(width,h);
        }
        // O WinForms inclui as tabulações no cálculo de PreferredSize.
        // O desenho já calculou as duas colunas, inclusive a escala atual.
        m.MaximumSize=new Size(width,0);m.MinimumSize=new Size(width,0);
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
        int y=e.Item.Height/2;using(var pen=new Pen(t.edge))e.Graphics.DrawLine(pen,D(16)-e.Item.Bounds.X,y,e.ToolStrip.Width-D(16)-e.Item.Bounds.X,y);
      }
      protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
        var it=e.Item;var g=e.Graphics;int i=e.ToolStrip.Items.IndexOf(it),w=it.Width,h=it.Height,left=16;
        bool selected=it.Selected && it.Enabled;
        Color fg=i>=7&&!it.Enabled?t.sub:i==5?t.gold:t.fg;
        string text=it.Text;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        if(selected){
          using(var path=Round(D(6),D(1),w-D(12),h-D(2),D(6)))
          using(var b=new SolidBrush(t.hover))g.FillPath(b,path);
          if(SystemInformation.HighContrast)fg=SystemColors.HighlightText;
          else using(var pen=Stroke(t.blue,2.5f*z))g.DrawLine(pen,D(7),h/2-D(6),D(7),h/2+D(6));
        }
        if(i==0){
          Mark(g,D(15),(h-D(32))/2,D(32));left=56;
          using(var key=Face(12*z,true)){
            string atalho=text.Contains("·")?text.Substring(text.IndexOf('·')+1).Trim():"Alt + E";
            int largura=Math.Max(D(62),Math.Min(D(145),TextRenderer.MeasureText(atalho,key).Width+D(17)));
            int x=Math.Min(w,e.ToolStrip.Width)-largura-D(16),y=(h-D(27))/2;
            Label(g,"Traduz",title,fg,new Rectangle(D(left),D(8),x-D(left+5),D(24)),TextFormatFlags.SingleLine);
            Label(g,it.Tag as string??"GPT-6.2 Sol · Baixo",detail,selected&&SystemInformation.HighContrast?fg:t.sub,new Rectangle(D(left),D(32),x-D(left+5),D(20)),TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
            using(var path=Round(x,y,largura,D(27),D(6)))
            using(var pen=new Pen(selected?t.blue:t.edge))g.DrawPath(pen,path);
            Label(g,atalho,key,selected?fg:t.blue,new Rectangle(x,y,largura,D(27)),TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
          }
          return;
        }else if((i==1||i==2)&&text.Contains("\t")){
          var parts=text.Split('\t');text=parts[0];
          Label(g,"→",body,t.sub,new Rectangle(w-D(116),0,D(22),h),TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine);
          Label(g,parts[1],emphasis,t.fg,new Rectangle(w-D(90),0,D(74),h),TextFormatFlags.SingleLine);
          w-=D(108);fg=t.sub;
        }else if(i==4){
          bool ready=it.Text.StartsWith("Pronto"),paused=it.Text.StartsWith("Atalho pausado"),busy=it.Text.EndsWith("…");
          Color c=ready?t.mint:busy?t.blue:t.gold;
          var saved=g.Save();g.TranslateTransform(D(22),h*.5f);g.ScaleTransform(z,z);
          using(var pen=Stroke(c,2f))
          using(var b=new SolidBrush(c)){
            if(paused){g.DrawLine(pen,-2.5f,-4,-2.5f,4);g.DrawLine(pen,2.5f,-4,2.5f,4);}
            else if(busy)g.DrawArc(pen,-4.5f,-4.5f,9,9,-90,250);
            else if(ready)g.FillEllipse(b,-4,-4,8,8);
            else{g.DrawLine(pen,0,-5,0,0);g.FillEllipse(b,-1.2f,3,2.4f,2.4f);}
          }
          g.Restore(saved);left=44;
        }else if(i>=7){
          var saved=g.Save();g.TranslateTransform(D(15),h/2-D(9));g.ScaleTransform(z,z);
          using(var pen=Stroke(fg,1.55f)){
            if(i==7 && it.Text.StartsWith("Pausar")){g.DrawLine(pen,6,4,6,14);g.DrawLine(pen,12,4,12,14);}
            else if(i==7)g.DrawPolygon(pen,new[]{new Point(5,3),new Point(14,9),new Point(5,15)});
            else if(i==8){g.DrawArc(pen,3,3,12,12,-14,338);g.DrawLines(pen,new[]{new Point(10,5),new Point(14,5),new Point(14,1)});}
            else if(it.Text=="Preferências"){
              g.DrawLine(pen,2,5,16,5);g.DrawLine(pen,2,13,16,13);
              g.DrawLine(pen,6,2,6,8);g.DrawLine(pen,12,10,12,16);
            }else if(it.Text=="Última tradução"){
              g.DrawArc(pen,2,2,14,14,185,345);g.DrawLines(pen,new[]{new Point(9,5),new Point(9,9),new Point(12,11)});
            }else if(it.Text=="Sair"){g.DrawArc(pen,3,3,12,12,-48,276);g.DrawLine(pen,9,2,9,8);}
            else if(it.Text.StartsWith("Desfazer")){
              g.DrawLines(pen,new[]{new Point(7,3),new Point(3,7),new Point(7,11)});
              g.DrawLine(pen,3,7,11,7);g.DrawArc(pen,7,7,8,8,-90,180);
            }else if(it.Text.StartsWith("Histórico")){
              g.DrawArc(pen,2,2,14,14,185,345);g.DrawLines(pen,new[]{new Point(9,5),new Point(9,9),new Point(12,11)});
            }else{
              g.DrawLine(pen,3,5,15,5);g.DrawLine(pen,3,9,15,9);g.DrawLine(pen,3,13,11,13);
            }
          }
          g.Restore(saved);left=44;
          if(it.Text=="Preferências"){
            Label(g,(it.Tag as string)+"  ›",detail,selected?fg:t.blue,new Rectangle(w-D(135),0,D(118),h),TextFormatFlags.Right|TextFormatFlags.SingleLine);
            w-=D(106);
          }
        }
        Label(g,text,it.Font,fg,new Rectangle(D(left),0,w-D(left+16),h),
          i>=4&&i<=5?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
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
          Opacity=.84+.156*etapa;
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
      if(state==4||state==6||state==7)clock.Stop();
      bool inside=ComBotao&&!requested&&BotaoAtual.Contains(e.Location);
      if(inside!=hover){hover=inside;Invalidate(BotaoAtual);}
    }
    protected override void OnMouseLeave(EventArgs e){
      base.OnMouseLeave(e);hover=pressed=false;
      if((state==4||state==6||state==7)&&Visible)clock.Start();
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
      var accent=cancelado?t.sub:warn?t.gold:kind==1||kind==5||versoes?t.blue:t.mint;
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
        Color fundo=hc?(hot?SystemColors.Highlight:SystemColors.ButtonFace):hot?t.blue:t.hover;
        Color tinta=hc?(hot?SystemColors.HighlightText:SystemColors.ControlText):requested?t.sub:hot?t.bg:t.fg;
        using(var path=Visual.Round(b.X,b.Y,b.Width-1,b.Height-1,7*z))
        using(var fill=new SolidBrush(fundo))
        using(var pen=new Pen(pressed?t.fg:t.edge,pressed?2*z:z)){
          g.FillPath(fill,path);g.DrawPath(pen,path);
        }
        if(kind==7)Visual.Label(g,"Traduzir",num,tinta,b,TextFormatFlags.HorizontalCenter|single);
        else if(kind==6)Visual.Label(g,"Tentar de novo",small,tinta,b,TextFormatFlags.HorizontalCenter|single);
        else if(kind==4)Visual.Label(g,"Ajustar",num,tinta,b,TextFormatFlags.HorizontalCenter|single);
        else if(requested)Visual.Label(g,"Cancelando…",num,tinta,b,TextFormatFlags.HorizontalCenter|single);
        else{
          int key=(int)(37*z);
          Visual.Label(g,"Cancelar",num,tinta,new Rectangle(b.X,b.Y,b.Width-key,b.Height),TextFormatFlags.HorizontalCenter|single);
          Visual.Label(g,"Esc",small,hot||hc?tinta:t.sub,new Rectangle(b.Right-key,b.Y,key-(int)(6*z),b.Height),TextFormatFlags.HorizontalCenter|single);
        }
        int span=kind!=7&&right-x>(int)(138*z)?(int)(56*z):0;
        Visual.Label(g,caption,small,t.sub,new Rectangle(x,y,Math.Max(1,right-x-span),line),single);
        if(span>0)Visual.Label(g,stamp,small,t.blue,new Rectangle(right-span,y,span,line),TextFormatFlags.Right|single);
      }else{
        Visual.Label(g,caption,small,t.sub,new Rectangle(x,y,right-x,line),single);
        if(!String.IsNullOrEmpty(stamp)){
          int span=(int)(72*z);
          Visual.Label(g,stamp,num,accent,new Rectangle(right-span,0,span,h),TextFormatFlags.Right|TextFormatFlags.SingleLine);right-=span;
        }
      }
      Visual.Label(g,text,f,t.fg,new Rectangle(x,(int)(32*z),Math.Max(1,right-x),h-(int)(45*z)),h<=(int)(72*z)?single:TextFormatFlags.WordBreak);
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


