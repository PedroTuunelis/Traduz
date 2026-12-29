using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Traduz {
  static partial class Visual {
    internal static Color Ink(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
    internal sealed class Theme {
      public readonly Color bg,edge,fg,sub,hover,mint,blue,gold,tint,onMint,focus;
      public readonly Color screen,ink,muted,signal,line,screenHover,highlight;
      public Theme(bool light){
        // A leitura mantém a luz baixa nos dois modos. A mesa de comandos
        // acompanha a preferência do Windows, inclusive em alto contraste.
        screen=Ink(0x161215);ink=Ink(0xFFF3E0);muted=Ink(0xD3C4BB);
        signal=Ink(0xFF806D);line=Ink(0x48383B);screenHover=Ink(0x382B30);highlight=Ink(0x312124);
        bg=Ink(light?0xF5EBE1:0x231B1F);edge=Ink(light?0xCDBBB0:0x504145);
        fg=Ink(light?0x301C21:0xFFF0DA);sub=Ink(light?0x6D4C4A:0xCDBEB2);
        hover=Ink(light?0xEADCD0:0x372B30);mint=Ink(light?0x391F25:0xFFF0D9);
        blue=Ink(light?0x962E25:0xFF8E7D);gold=Ink(light?0x884619:0xFFC081);
        tint=Ink(light?0xF8D7C8:0x503032);onMint=Ink(light?0xFFEED9:0x2B171C);focus=blue;
        if(SystemInformation.HighContrast){
          bg=SystemColors.Menu;edge=fg=sub=mint=blue=gold=SystemColors.MenuText;hover=SystemColors.Highlight;
          tint=bg;onMint=bg;focus=SystemColors.Highlight;
          screen=highlight=screenHover=bg;ink=muted=signal=line=fg;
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
      var p=new GraphicsPath();float d=Math.Max(.1f,Math.Min(Math.Min(w,h),r*2));
      p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
      p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    internal static Pen Stroke(Color c,float width){
      return new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
    }
    internal static Color Mix(Color a,Color b,float t){
      if(t<=0)return a;if(t>=1)return b;
      return Color.FromArgb((int)(a.A+(b.A-a.A)*t+.5f),(int)(a.R+(b.R-a.R)*t+.5f),
        (int)(a.G+(b.G-a.G)*t+.5f),(int)(a.B+(b.B-a.B)*t+.5f));
    }
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW")]
    static extern bool Parametro(uint acao,uint ui,out uint resultado,uint opcoes);
    internal static bool Movimento{
      get{uint ativo;return !SystemInformation.HighContrast&&Parametro(0x1042,0,out ativo,0)&&ativo!=0;}
    }
    internal static Font Editorial(float size){return new Font("Constantia",size,GraphicsUnit.Pixel);}
    internal static Font Titulo(float size){return new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel);}
    internal static void Cena(Graphics g,Rectangle r,Theme t,float z,int margemInferior=Int32.MaxValue){
      if(r.Width<=0||r.Height<=0)return;
      using(var b=new SolidBrush(t.screen))g.FillRectangle(b,r);
      if(SystemInformation.HighContrast)return;
      // A luz termina antes da área de texto opaca dos controles RichEdit.
      var prev=g.Save();
      try{
        g.SetClip(r,CombineMode.Intersect);
        int penumbra=Math.Max(1,Math.Min(r.Height/2,(int)(35*z)));
        Luz(g,r.Right,r.Top,r.Width*.62f,penumbra,Ink(0x50202A));
        Luz(g,r.Left,r.Bottom,r.Width*.78f,Math.Min(penumbra,margemInferior),Ink(0x51221D));
      }finally{g.Restore(prev);}
    }
    static void Luz(Graphics g,float x,float y,float rx,float ry,Color quente){
      using(var recorte=new GraphicsPath()){
        recorte.AddEllipse(x-rx,y-ry,2*rx,2*ry);
        using(var b=new PathGradientBrush(recorte)){
          b.CenterPoint=new PointF(x,y);b.CenterColor=Color.FromArgb(155,quente);
          b.SurroundColors=new[]{Color.FromArgb(0,quente)};
          g.FillPath(b,recorte);
        }
      }
    }
    // O arquivo ICO permanece idêntico em qualquer tema do computador que o compilar.
    internal static void Mark(Graphics g,float x,float y,float side){
      DesenharMarca(g,x,y,side,false,0);
    }
    internal static void Selo(Graphics g,float x,float y,float side,float luz=0){
      DesenharMarca(g,x,y,side,SystemInformation.HighContrast,luz);
    }
    // Geometria original em 32 unidades. A haste e a seta do T são uma única peça.
    static void DesenharMarca(Graphics g,float x,float y,float side,bool altoContraste,float luz){
      var save=g.Save();
      try{
        g.TranslateTransform(x,y);g.ScaleTransform(side/32,side/32);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Color topo=altoContraste?SystemColors.MenuText:Mix(Ink(0xFF9B83),Ink(0xFFF3E0),luz);
        Color baseCoral=altoContraste?SystemColors.MenuText:Mix(Ink(0xFF6852),Ink(0xFF9B83),luz);
        using(var frente=new GraphicsPath())
        using(var tinta=new SolidBrush(altoContraste?SystemColors.Menu:Ink(0x2B171C)))
        using(var coral=new LinearGradientBrush(new Point(5,2),new Point(23,29),topo,baseCoral))
        using(var contorno=new Pen(altoContraste?SystemColors.MenuText:Color.FromArgb(100,150,46,37),.8f)){
          frente.AddArc(1,1,14,14,180,90);frente.AddArc(17,1,14,14,270,90);
          frente.AddArc(17,13,14,14,0,90);frente.AddLine(18,27,10,31);
          frente.AddBezier(10,31,8,32,8,31,8,30);frente.AddLine(8,30,8,27);
          frente.AddArc(1,13,14,14,90,90);frente.CloseFigure();
          g.FillPath(coral,frente);g.DrawPath(contorno,frente);
          g.FillPolygon(tinta,new PointF[]{new PointF(6,10),new PointF(20,10),new PointF(17,7),
            new PointF(20,4.5f),new PointF(27.5f,12),new PointF(20,19.5f),new PointF(17,17),
            new PointF(20,14),new PointF(15,14),new PointF(15,22),new PointF(11,22),new PointF(11,14),new PointF(6,14)});
        }
      }finally{g.Restore(save);}
    }
    internal static void Botao(Graphics g,Rectangle r,Color fill,Color edge,float z,bool down,bool forte){
      if(r.Width<3||r.Height<3)return;
      bool hc=SystemInformation.HighContrast;
      float pen=Math.Max(1,z),d=pen/2;
      var state=g.Save();
      try{
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var fundo=down&&!hc?Mix(fill,Color.Black,.09f):fill;
        using(var p=Round(r.X+d,r.Y+d,r.Width-pen,r.Height-pen,forte?r.Height/2f:6*z))
        using(var b=new SolidBrush(fundo))
        using(var line=new Pen(edge,pen)){
          g.FillPath(b,p);
          if(!hc&&forte){
            // Mantenha o contorno inteiro, inclusive na curva externa do botão.
            float margem=Math.Min(r.Width/2f,r.Height/2f);
            using(var luz=new Pen(Color.FromArgb(down?32:54,down?Color.Black:Color.White),pen))
              g.DrawLine(luz,r.Left+margem,r.Top+d,r.Right-margem,r.Top+d);
          }
          if(edge.A!=0)g.DrawPath(line,p);
        }
      }finally{g.Restore(state);}
    }
    internal static void Tecla(Graphics g,Rectangle r,Theme t,Font f,string text,float z,bool down){
      if(r.Width<3||r.Height<5)return;
      bool hc=SystemInformation.HighContrast;
      int degrau=Math.Max(1,(int)Math.Round(2*z));
      Color fill=hc?t.bg:Ink(0xF7EDE2),edge=hc?t.fg:Ink(0xBAA499);
      if(!hc)Botao(g,r,edge,edge,z,false,false);
      r.Height-=degrau;if(down)r.Y+=degrau;
      Botao(g,r,fill,edge,z,down,false);
      Label(g,text,f,hc?t.fg:Ink(0x321E23),r,TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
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
        int escuro=1,faixa=ColorTranslator.ToWin32(tema.screen),texto=ColorTranslator.ToWin32(tema.ink);
        // Em versões antigas o DWM pode recusar o atributo. Preserve a moldura nativa.
        try{
          DwmSetWindowAttribute(dialogo.Handle,20,ref escuro,sizeof(int));
          DwmSetWindowAttribute(dialogo.Handle,35,ref faixa,sizeof(int));
          DwmSetWindowAttribute(dialogo.Handle,36,ref texto,sizeof(int));
        }
        catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
      };
    }
    internal static Font Face(float size,bool strong){
      return new Font(strong?"Segoe UI Semibold":"Segoe UI",size,GraphicsUnit.Pixel);
    }
    internal const TextFormatFlags Flags=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsClipping|TextFormatFlags.PreserveGraphicsTranslateTransform;
    internal static void Label(Graphics g,string s,Font f,Color color,Rectangle rect,TextFormatFlags extra){
      // Respeite a direção dos rótulos em árabe sem inverter atalhos e números.
      if(UI.Codigo=="AR"&&!String.IsNullOrEmpty(s)){
        for(int i=0;i<s.Length;i++){
          if(!Char.IsLetter(s[i]))continue;
          if(s[i]>='\u0600'&&s[i]<='\u06ff')extra|=TextFormatFlags.RightToLeft;
          break;
        }
      }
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
    readonly Timer luz=new Timer{Interval=20};
    readonly Stopwatch tempo=new Stopwatch();
    float fase,origem;
    internal Comando(Visual.Theme tema,bool destaque=false,bool texto=false){
      t=tema;principal=destaque;link=texto;DoubleBuffered=true;
      Cursor=Cursors.Hand;UseMnemonic=false;UseVisualStyleBackColor=false;
      FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
      BackColor=t.bg;ForeColor=t.fg;
      luz.Tick+=MudarLuz;
    }
    void MudarLuz(object sender,EventArgs e){
      double x=Math.Min(1,tempo.ElapsedMilliseconds/(sobre?90d:115d));
      fase=origem+((sobre?1f:0f)-origem)*(float)(1-Math.Pow(1-x,3));
      if(x>=1||!Visible){luz.Stop();tempo.Stop();}
      Invalidate();
    }
    void Realcar(bool ativo){
      if(ativo==sobre)return;
      sobre=ativo;origem=fase;
      if(!Enabled||!Visual.Movimento){luz.Stop();fase=ativo?1f:0f;Invalidate();return;}
      tempo.Restart();luz.Start();
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Realcar(true);}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);Realcar(false);}
    protected override void Dispose(bool disposing){if(disposing)luz.Dispose();base.Dispose(disposing);}
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);pressionado=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){
      base.OnMouseDown(e);pressionado=e.Button==MouseButtons.Left;Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){pressionado=false;base.OnMouseUp(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
      var g=e.Graphics;float z=Height/44f;
      g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
      bool ativo=Enabled&&sobre;
      Color fundo=!Enabled?t.hover:principal?Visual.Mix(t.mint,t.onMint,.095f*fase):
          link?Visual.Mix(t.bg,t.hover,fase):Visual.Mix(t.hover,t.edge,.66f*fase);
      Color cor=!Enabled?t.sub:principal?t.onMint:link?t.blue:t.fg;
      if(SystemInformation.HighContrast){
        fundo=Enabled&&(principal||ativo)?SystemColors.Highlight:t.bg;
        cor=fundo==t.bg?t.fg:SystemColors.HighlightText;
      }
      Visual.Botao(g,Rectangle.Inflate(ClientRectangle,-1,-1),fundo,
        SystemInformation.HighContrast?t.fg:Color.Transparent,z,ativo&&pressionado,principal);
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
        using(var p=Visual.Round(1,1,Width-3,Height-3,D(6)))
        using(var b=new SolidBrush(tema.hover))
        using(var pen=new Pen(Focused||DroppedDown?tema.focus:tema.edge,Focused||DroppedDown?1.6f*z:z)){
          g.FillPath(b,p);g.DrawPath(pen,p);
        }
        int x=Width-D(17),y=Height/2,r=D(4);
        int sinal=DroppedDown?-1:1;
        using(var pen=Visual.Stroke(tema.sub,1.6f*z))
          g.DrawLines(pen,new[]{new Point(x-r,y-sinal*r/2),new Point(x,y+sinal*r/2),new Point(x+r,y-sinal*r/2)});
        string texto=SelectedIndex<0?(Enabled?UI.T("Selecione…"):"—"):Text;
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
    Action repetir,desfazer;
    int larguraDesfazer;
    bool sobreDesfazer,pressionouDesfazer,revisao;
    internal bool Confirmou {get;private set;}
    internal bool AguardaConfirmacao {get{return state==7&&Visible&&!Confirmou;}}
    internal void Confirmar(){if(AguardaConfirmacao)Confirmou=true;}
    internal void PedirConfirmacao(string trecho,string tecla){
      Confirmou=false;
      Set(7,"“"+trecho+"”",tecla);
    }
    internal bool PedirRevisao(string trecho,string tecla){
      Confirmou=false;
      if(String.IsNullOrWhiteSpace(trecho)){Clear();return false;}
      try{Set(7,"“"+Campo.Normal(trecho)+"”",tecla,null,true);return true;}
      catch(TraduzError){Clear();return false;}
    }
    internal static Size MedirPrevia(float escala,string texto,Size limite,bool revisar=false){
      // A confirmação vale para todo o trecho. Não omita quebras, sufixos ou
      // palavras largas. Recuse controles que o desenho não reproduz.
      for(int i=0;i<texto.Length;i++){
        var c=texto[i];
        if(Char.IsSurrogate(c)&&!Char.IsSurrogatePair(texto,i))return Size.Empty;
        if(Char.IsControl(c)&&c!='\n'||c=='\u2028'||c=='\u2029'||
          System.Globalization.CharUnicodeInfo.GetUnicodeCategory(texto,i)==System.Globalization.UnicodeCategory.Format&&
          c!='\u200c'&&c!='\u200d')return Size.Empty;
        if(Char.IsSurrogate(c))i++;
      }
      int largura=Math.Min(limite.Width,(int)(398*escala));
      int livre;
      using(var fonteAcao=Visual.Face(14*escala,true))
        livre=largura-Margem(escala,LarguraBotao(7,escala,fonteAcao,revisar));
      if(livre<(int)(125*escala))return Size.Empty;
      using(var fonte=Visual.Face(15*escala,true)){
        var bloco=TextRenderer.MeasureText(texto,fonte,new Size(livre,Int32.MaxValue),Visual.Flags|TextFormatFlags.WordBreak);
        int altura=Math.Max((int)(72*escala),bloco.Height+(int)(47*escala));
        if(bloco.Width>livre||bloco.Height<=0||altura>limite.Height)return Size.Empty;
        return new Size(largura,altura);
      }
    }
    internal void OferecerNovaTentativa(string texto,Action tentar){
      repetir=tentar;Set(6,texto,"");
    }
    internal void OferecerDesfazer(Action acao){
      if(state!=4||!Visible||requested||acao==null||desfazer!=null||clock.ElapsedMilliseconds>=duracao)return;
      desfazer=acao;
      duracao=15000;clock.Start();
      larguraDesfazer=Math.Max((int)(88*z),TextRenderer.MeasureText(UI.T("Desfazer"),num,Size.Empty,Visual.Flags).Width+(int)(16*z));
      // Não reinicie o prazo nem mude o destino de um clique já iniciado.
      pressed=hover=false;
      AccessibleDescription=UI.T("Desfazer")+" · "+AccessibleDescription;
      var limite=ancora.Area.Width-2*(int)(20*z);
      int espaco=larguraDesfazer+(int)(6*z);
      var tamanho=Measure(z,Mensagem(state,label),true,limite,larguraBotao+espaco,espaco);
      Posicionar(tamanho,(int)(20*z));Invalidate();
    }
    public bool Leitura {get;set;}
    public string IdiomaResultado {get;set;}
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SystemParametersInfo(uint action,uint param,out uint value,uint flags);
    readonly Timer tick=new Timer();
    readonly Timer protegerClique=new Timer();
    readonly Stopwatch clock=new Stopwatch();
    readonly Stopwatch confirmacao=new Stopwatch();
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
    internal Rectangle BotaoDesfazer{get{
      if(desfazer==null)return Rectangle.Empty;
      var b=BotaoAtual;
      return new Rectangle(b.Left-(int)(6*z)-larguraDesfazer,b.Top,larguraDesfazer,b.Height);
    }}
    int larguraBotao;
    Rectangle BotaoAtual{get{return Botao(ClientSize,z,larguraBotao);}}
    static string Acao(int tipo,bool solicitado,bool revisar=false){
      if(revisar)return UI.T("Substituir");
      return UI.T(tipo==7?"Traduzir":tipo==6?"Tentar de novo":tipo==4?"Ajustar":solicitado?"Cancelando…":"Cancelar");
    }
    static int LarguraBotao(int tipo,float z,Font fonte,bool revisar=false){
      int largura=TextRenderer.MeasureText(Acao(tipo,false,revisar),fonte,Size.Empty,Visual.Flags).Width;
      if(tipo==1)largura=Math.Max(largura,TextRenderer.MeasureText(Acao(tipo,true),fonte,Size.Empty,Visual.Flags).Width);
      return Math.Max((int)((tipo==4?88:112)*z),largura+(int)Math.Ceiling(12*z));
    }
    static int Margem(float z,int largura){
      return Math.Max((int)Math.Ceiling(202*z),largura+(int)Math.Ceiling(90*z));
    }
    static Rectangle Botao(Size size,float z,int largura){
      return new Rectangle(size.Width-largura-(int)(14*z),(size.Height-(int)(36*z))/2,largura,(int)(36*z));
    }
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{
      // O WinForms 4.8 chama SetFocus ao mostrar um Form com TopMost=true,
      // mesmo com ShowWithoutActivation. Crie o HWND já no topo e sem ativar.
      get{var cp=base.CreateParams;cp.ExStyle|=0x08000088;if(!Interativo)cp.ExStyle|=0x20;else cp.ExStyle&=~0x20;return cp;}
    }
    public Aviso(){
      FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
      ShowInTaskbar=false;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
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
          if(confirmacao.IsRunning){
            Invalidate(new Rectangle(0,0,(int)(58*z),Height));
            if(confirmacao.ElapsedMilliseconds>=155){confirmacao.Stop();tick.Interval=Intervalo;}
          }
          if(Selecao.Down(27)||clock.ElapsedMilliseconds>=duracao)Clear();
          return;
        }
        if(state!=1&&state!=5){Clear();return;}
        Invalidate(new Rectangle(0,0,Math.Max((int)(60*z),state==1?BotaoAtual.Left:0),Height));
      };
    }
    protected override void WndProc(ref Message m){
      if(m.Msg==0x21){m.Result=(IntPtr)3;return;} // WM_MOUSEACTIVATE, MA_NOACTIVATE
      // Não entregar o clique ao código de foco de Form. O aviso só reage
      // ao botão esquerdo, com pressão e soltura dentro do mesmo retângulo.
      if(m.Msg>=0x201&&m.Msg<=0x209){
        int xy=unchecked((int)m.LParam.ToInt64());
        var ponto=new Point((short)xy,(short)(xy>>16));
        bool valido=Visible&&ComBotao&&!requested&&!protegerClique.Enabled&&
          (state==1||clock.ElapsedMilliseconds<duracao);
        bool voltar=valido&&BotaoDesfazer.Contains(ponto);
        bool hit=valido&&(voltar||BotaoAtual.Contains(ponto));
        if(m.Msg==0x201){pressed=hit;pressionouDesfazer=voltar;Invalidate();}
        if(m.Msg==0x202){
          bool acao=pressed&&hit&&pressionouDesfazer==voltar;
          if(pressed){pressed=false;Invalidate();}
          if(acao){
            requested=true;hover=false;
            // A janela permanece sobre o ponto do clique até o fim da
            // janela de duplo clique, mesmo se a confirmação chegar já.
            protegerClique.Interval=SystemInformation.DoubleClickTime;protegerClique.Start();
            var acionar=voltar?desfazer:state==4?Ajustar:state==6?repetir:state==7?(Action)Confirmar:Cancelar;
            desfazer=null;sobreDesfazer=false;
            Invalidate();if(acionar!=null)acionar();
          }
        }
        m.Result=IntPtr.Zero;return;
      }
      base.WndProc(ref m);
    }
    protected override void OnMouseMove(MouseEventArgs e){
      base.OnMouseMove(e);
      if((state==4&&desfazer==null&&!requested)||state==6)clock.Stop();
      bool voltar=!requested&&BotaoDesfazer.Contains(e.Location);
      bool inside=ComBotao&&!requested&&(voltar||BotaoAtual.Contains(e.Location));
      if(inside!=hover||voltar!=sobreDesfazer){hover=inside;sobreDesfazer=voltar;Invalidate();}
    }
    protected override void OnMouseLeave(EventArgs e){
      base.OnMouseLeave(e);hover=pressed=sobreDesfazer=false;
      if((state==4||state==6)&&Visible)clock.Start();
      Invalidate();
    }
    public void Clear(){
      desfazer=null;larguraDesfazer=0;sobreDesfazer=pressionouDesfazer=false;
      tick.Stop();clock.Stop();confirmacao.Reset();operacao=null;repetir=null;pressed=hover=entrando=false;Hide();
      if(state==7){label="";AccessibleDescription="";AccessibleName=Text="Traduz";}
    }
    int Intervalo{get{return state==1||state==5?(animate?40:250):state==4||state==6||state==7?55:duracao;}}
    internal static Size Measure(float scale,string text,bool stamp,int limit,int largura=0,int extra=0){
      using(var f=Visual.Face(15*scale,true)){
        int margin=stamp?Margem(scale,largura):(int)Math.Ceiling(scale*77);
        int width=Math.Min(limit,stamp?(int)(scale*398)+extra:Math.Max((int)(scale*302),TextRenderer.MeasureText(text,f).Width+margin));
        int y=TextRenderer.MeasureText(text,f,new Size(Math.Max(1,width-margin),1000),Visual.Flags|TextFormatFlags.WordBreak).Height;
        return new Size(width,Math.Max((int)(scale*72),y+(int)(scale*47)));
      }
    }
    public void Set(int type,string title,string timing){
      Set(type,title,timing,null);
    }
    public void Set(int type,string title,string timing,Stopwatch source){
      Set(type,title,timing,source,false);
    }
    void Set(int type,string title,string timing,Stopwatch source,bool revisar){
      desfazer=null;larguraDesfazer=0;sobreDesfazer=pressionouDesfazer=false;
      if(type!=6)repetir=null;
      bool novo=state!=1||!Visible||source!=operacao;
      if(!Visible||type==1&&novo)ancora=Ancora.Capturar();
      var a=ancora.Area;float scale=Visual.Zoom(new Point(a.Left+1,a.Top+1));
      int margin=(int)(20*scale);
      var size=Size.Empty;
      if(type==7){
        size=MedirPrevia(scale,title,new Size(a.Width-2*margin,a.Height-2*margin),revisar);
        if(size.IsEmpty)
          throw new TraduzError("Não consigo mostrar a seleção inteira. Selecione um trecho menor ou mais simples.");
      }
      tick.Stop();state=type;label=title;value=timing??"";clock.Restart();operacao=source;
      revisao=revisar;
      Text="Traduz · "+(revisao?UI.T("Substituir"):type==7?UI.T("Confirmar seleção"):UI.T(title));
      AccessibleName=Text;
      AccessibleDescription=type==6?UI.T("Tentar de novo com a mesma seleção. Esc para fechar."):
        type==1?UI.T("Pressione Esc para cancelar."):type==4?UI.T("Ajustar versões e tons. Esc para fechar."):value;
      if(novo||type!=1)requested=pressed=hover=false;
      if(IsHandleCreated)UpdateStyles();
      if(type==7)AccessibleDescription=(revisao?UI.F("Substituir · {0}",value):UI.F("Traduzir no painel com {0}. Esc para cancelar.",value))+" "+title;
      if(Changed!=null)Changed(type,revisao?"Substituir":type==7?"Confirmar seleção":title);
      if(z!=scale){
        DisposeFonts();z=scale;
        body=Visual.Face(15*z,true);small=Visual.Face(13*z,false);num=Visual.Face(14*z,true);
      }
      larguraBotao=ComBotao?LarguraBotao(type,z,type==6?small:num,revisao):0;
      if(type!=7)size=Measure(z,Mensagem(type,label),ComBotao||value!="",Math.Min((int)(425*z),a.Width-2*margin),larguraBotao);
      theme=Visual.Theme.Current();BackColor=theme.screen;
      Posicionar(size,margin);
      uint seconds,semTransparencia;
      bool mover=Visual.Movimento;
      animate=(type==1||type==5)&&mover;
      confirmacao.Reset();
      if(type==4&&title=="Traduzido"&&mover)confirmacao.Start();
      entrando=!Visible&&animate&&SystemParametersInfo(0x1040,0,out semTransparencia,0)&&semTransparencia==0;
      Opacity=entrando?.84:.996;
      bool alerta=(type==3&&!title.StartsWith("Cancelado"))||title.StartsWith("Confira");
      duracao=type==7?15000:type==6?10000:type==4?7000:alerta?5000:2050;
      if(type!=1&&SystemParametersInfo(0x2016,0,out seconds,0)&&(seconds>5||alerta))
        duracao=Math.Max(duracao,(int)Math.Min(Int32.MaxValue,1000L*seconds));
      if(!Visible)Show();Invalidate();
      tick.Interval=entrando||confirmacao.IsRunning?24:Intervalo;tick.Start();
    }
    Size regionSize;
    void Posicionar(Size size,int margin){
      Bounds=ancora.Posicionar(size.Width,size.Height,margin);
      if(Region==null||regionSize!=size){
        using(var p=Visual.Round(0,0,Width,Height,14*z)){Region=new Region(p);}regionSize=size;
      }
    }
    protected override void OnPaint(PaintEventArgs e){
      long ms=(operacao??clock).ElapsedMilliseconds;
      float passo=confirmacao.IsRunning?Math.Min(1f,confirmacao.ElapsedMilliseconds/155f):1f;
      if(theme!=null)PaintHud(e.Graphics,ClientSize,z,theme,state,label,state==1?Program.Seconds(ms):value,animate?ms:0,Leitura,hover&&!sobreDesfazer,pressed&&!pressionouDesfazer,requested,body,small,num,IdiomaResultado,passo,larguraBotao,BotaoDesfazer,sobreDesfazer,pressed&&pressionouDesfazer,revisao);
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
    // A seleção deve permanecer idêntica à prévia medida, mesmo quando coincide com um rótulo.
    static string Mensagem(int tipo,string texto){
      if(tipo==7)return texto;
      return UI.T(tipo==4&&texto=="Versões"?"Tradução disponível":texto);
    }
    static void PaintHud(Graphics g,Size size,float scale,Visual.Theme t,int kind,string text,string stamp,long ms,bool leitura,bool hover,bool pressed,bool requested,Font f,Font small,Font num,string idioma,float passo=1f,int larguraBotao=0,Rectangle voltar=default(Rectangle),bool sobreVoltar=false,bool apertouVoltar=false,bool revisar=false){
      int w=size.Width,h=size.Height;float z=scale;
      bool cancelado=kind==3&&text.StartsWith("Cancelado");
      bool warn=kind==3||kind==6||kind==7||text.StartsWith("Confira");
      bool versoes=kind==4&&text=="Versões";
      bool sucesso=kind==4&&text=="Traduzido";
      bool hc=SystemInformation.HighContrast;
      var accent=cancelado?t.muted:warn&&!hc?Visual.Ink(0xFFBA8D):sucesso?t.ink:t.signal;
      g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var outline=Visual.Round(.5f,.5f,w-1,h-1,14*z))
      using(var edge=new Pen(t.line,z)){
        var area=g.Save();g.SetClip(outline,CombineMode.Intersect);
        Visual.Cena(g,new Rectangle(Point.Empty,size),t,z);
        g.Restore(area);g.DrawPath(edge,outline);
      }
      var save=g.Save();g.TranslateTransform(30*z,h*.5f);g.ScaleTransform(z,z);
      using(var pen=Visual.Stroke(accent,2.15f))
      using(var dot=new SolidBrush(accent)){
        if(kind==1||kind==5){
          // Durante a espera, apenas o brilho muda. Com animações desativadas, ms é zero.
          Visual.Selo(g,-14,-14,28,(float)(1-Math.Cos(ms*(Math.PI/700)))*.24f);
        }
        else if(cancelado){g.DrawLine(pen,-6,-6,6,6);g.DrawLine(pen,-6,6,6,-6);}
        else if(sucesso){
          float a=Math.Min(1,passo*3),b=Math.Max(0,(passo-1f/3)*1.5f);
          g.DrawLine(pen,-8,0,-8+6*a,6*a);
          if(b>0)g.DrawLine(pen,-2,6,-2+11*b,6-12*b);
        }
        else if(versoes){
          g.DrawLine(pen,-8,-6,8,-6);g.DrawLine(pen,-8,0,8,0);g.DrawLine(pen,-8,6,3,6);
        }else if(warn){
          using(var borda=Visual.Stroke(accent,1.6f))g.DrawEllipse(borda,-10,-10,20,20);
          g.DrawLine(pen,0,-5,0,1);g.FillEllipse(dot,-1.25f,3.8f,2.5f,2.5f);
        }else{
          g.DrawLine(pen,-7,-3,7,-3);g.DrawLine(pen,-7,3,7,3);
        }
      }
      g.Restore(save);
      int x=(int)(57*z),right=w-(int)(16*z);
      var destino=(kind==2||kind==4)&&Linguas.Valido(idioma)?Linguas.Nome(idioma):null;
      var caption=revisar?UI.F("Substituir · {0}",stamp):kind==7?UI.F("Confirmar · {0}",stamp):kind==5?UI.T("Preferências"):destino??(leitura?UI.T("Leitura"):"Traduz");
      var single=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
      int y=(int)(12*z),line=(int)(20*z);
      if(kind==1||kind==4||kind==6||kind==7){
        if(larguraBotao==0)larguraBotao=LarguraBotao(kind,z,kind==6?small:num);
        var b=Botao(size,z,larguraBotao);right=b.Left-(int)(12*z);
        bool hot=hover&&!requested;
        bool principal=(kind==6||kind==7)&&!requested;
        Color fundo=hc?(hot?SystemColors.Highlight:SystemColors.ButtonFace):
          principal?(hot?Visual.Mix(t.ink,t.signal,.18f):t.ink):hot?t.screenHover:t.screen;
        Color tinta=hc?(hot?SystemColors.HighlightText:SystemColors.ControlText):requested?t.muted:principal?t.screen:t.ink;
        Visual.Botao(g,b,fundo,hc?t.ink:principal?Color.Transparent:hot?t.muted:Visual.Mix(t.line,t.muted,.33f),z,pressed,true);
        string acao=Acao(kind,requested,revisar);
        Visual.Label(g,acao,kind==6?small:num,tinta,b,TextFormatFlags.HorizontalCenter|single);
        if(!voltar.IsEmpty){
          right=voltar.Left-(int)(12*z);
          Color fundoVoltar=hc?(sobreVoltar?SystemColors.Highlight:SystemColors.ButtonFace):sobreVoltar?t.screenHover:t.screen;
          Color tintaVoltar=hc?(sobreVoltar?SystemColors.HighlightText:SystemColors.ControlText):t.signal;
          Visual.Botao(g,voltar,fundoVoltar,hc?tintaVoltar:t.line,z,apertouVoltar,true);
          Visual.Label(g,UI.T("Desfazer"),num,tintaVoltar,voltar,TextFormatFlags.HorizontalCenter|single);
        }
        int largura=Math.Max(1,right-x);
        if(kind==7&&TextRenderer.MeasureText(caption,small).Width>largura)caption=revisar?UI.T("Substituir"):UI.T("Confirmar seleção");
        if(kind!=7&&!String.IsNullOrEmpty(stamp))caption+="  ·  "+stamp;
        Visual.Label(g,caption,small,t.muted,new Rectangle(x,y,largura,line),single);
      }else{
        Visual.Label(g,caption,small,t.muted,new Rectangle(x,y,right-x,line),single);
        if(!String.IsNullOrEmpty(stamp)){
          int span=(int)(72*z);
          Visual.Label(g,stamp,num,accent,new Rectangle(right-span,0,span,h),TextFormatFlags.Right|TextFormatFlags.SingleLine);right-=span;
        }
      }
      Visual.Label(g,Mensagem(kind,text),f,t.ink,new Rectangle(x,(int)(32*z),Math.Max(1,right-x),h-(int)(45*z)),kind!=7&&h<=(int)(72*z)?single:TextFormatFlags.WordBreak);
    }
    void DisposeFonts(){
      if(body!=null){body.Dispose();small.Dispose();num.Dispose();}
    }
    protected override void Dispose(bool disposing){
      if(disposing){desfazer=repetir=null;tick.Dispose();protegerClique.Dispose();DisposeFonts();}
      base.Dispose(disposing);
    }
  }
}


