using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Traduz {
  // A tradução automática e os botões preservam o foco do editor.
  // A abertura explícita pelo menu permite navegar pelo teclado.
  internal sealed class Leitura:Form {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    readonly Timer vigia=new Timer{Interval=55},feedback=new Timer{Interval=1600};
    readonly TextBox texto=new TextBox(),portugues=new TextBox();
    readonly Acao fechar,anterior,proxima,copiar,expandir,cancelar,retomar,conferir;
    internal bool Recolhida{get;private set;}
    
    int recolheu;
    readonly Acao[] tons=new Acao[4],linhas=new Acao[3];
    static readonly string[] estilos={"Profissional","Informal","Direto","Alternativa"};
    internal event Action<string> Pedir;
    internal event Action Fechou,Interromper,Reversa;
    internal string Conteudo{get;private set;}
    internal bool Esperando{get{return pendente;}}
    Versoes lista;
    IntPtr origem;
    string titulo,recado,progresso;
    Visual.Theme cores;
    float escala;
    Ancora ancora;
    Rectangle area,cartao,mensagem,contador;
    bool Reversivel{get{return lista!=null&&!lista.Correcao&&(lista.Idioma=="ES"||lista.Idioma=="EN");}}
    bool Comparando{get{return portugues.TextLength!=0;}}
    int topoAcoes,primeira;
    bool soltou,aberto,pendente,escSolto;
    bool veioDoAviso,peloMenu,cancelando;
    Point ultimoPonto;
    int ultimoClique;
    Acao ultimaAcao;
    bool AceitarClique(Acao botao,Point local){
      if((!veioDoAviso&&(ultimaAcao==null||botao==ultimaAcao))||
          unchecked((uint)(Environment.TickCount-ultimoClique))>SystemInformation.DoubleClickTime)return true;
      var areaClique=new Rectangle(ultimoPonto,Size.Empty);
      areaClique.Inflate(SystemInformation.DoubleClickSize);
      return !areaClique.Contains(botao.PointToScreen(local));
    }
    int D(int x){return (int)Math.Round(x*escala);}
    Font corpo,rotulo,acao,pequena;
    static bool Down(int k){return (GetAsyncKeyState(k)&0x8000)!=0;}
    internal static string Titulo(string idioma){
      return idioma=="EN"?"Em inglês":idioma=="ES"?"Em espanhol":idioma=="PT"?"Em português":"Tradução";
    }
    protected override bool ShowWithoutActivation{get{return !peloMenu;}}
    protected override void OnFormClosing(FormClosingEventArgs e){
      if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Limpar();return;}
      base.OnFormClosing(e);
    }
    protected override CreateParams CreateParams{
      get{var p=base.CreateParams;p.ExStyle|=0x80;return p;}
    }
    protected override void WndProc(ref Message m){
      if(m.Msg==0x21&&!peloMenu){m.Result=(IntPtr)3;return;}
      if(m.Msg==0x10&&!Disposing){Limpar();m.Result=IntPtr.Zero;return;}
      base.WndProc(ref m);
    }
    internal Leitura(){
      Text="Traduz · Versões";FormBorderStyle=FormBorderStyle.None;
      ShowInTaskbar=false;TopMost=true;AutoScaleMode=AutoScaleMode.None;
      StartPosition=FormStartPosition.Manual;DoubleBuffered=true;KeyPreview=true;
      foreach(var caixa in new[]{texto,portugues}){
        caixa.Multiline=true;caixa.WordWrap=true;caixa.ReadOnly=true;
        caixa.BorderStyle=BorderStyle.None;caixa.MaxLength=0;
        caixa.TabStop=true;caixa.TabIndex=Controls.Count;Controls.Add(caixa);
      }
      portugues.AccessibleName="Conferência em português";portugues.Visible=false;
      fechar=Novo("Fechar",()=>Limpar(),1);
      anterior=Novo("Anterior",()=>Escolher((lista.Atual+lista.Textos.Count-1)%lista.Textos.Count),2);
      proxima=Novo("Próxima",()=>Escolher((lista.Atual+1)%lista.Textos.Count),3);
      anterior.AccessibleDescription="Alt + seta para a esquerda";
      proxima.AccessibleDescription="Alt + seta para a direita";
      for(int i=0;i<3;i++){
        int n=i;linhas[i]=Novo("",()=>Escolher(primeira+n),4);
      }
      for(int i=0;i<4;i++){
        int n=i;tons[i]=Novo(i==3?"Outra versão":estilos[i],()=>{
          if(!pendente&&Pedir!=null)Pedir(estilos[n]);
        },0);
      }
      expandir=Novo("Ajustar",()=>{aberto=true;Atualizar();},0);
      conferir=Novo("Conferir em português",()=>{
        if(!Reversivel||pendente)return;
        if(Comparando){Atualizar();return;}
        if(Reversa!=null)Reversa();
      },0);
      conferir.AccessibleDescription="Ctrl + R. Traduz a versão selecionada de volta para o português.";
      copiar=Novo("Copiar",Copiar,0);
      copiar.AccessibleDescription="Ctrl + Shift + C. Copia a versão selecionada.";
      fechar.TabIndex=100;
      cancelar=Novo("Cancelar",Cancelar,0);
      retomar=Novo("Retomar",Retomar,0);
      Deactivate+=(s,e)=>Recolher();
      feedback.Tick+=(s,e)=>{feedback.Stop();copiar.AccessibleName=copiar.Text="Copiar";};
      vigia.Tick+=(s,e)=>{
        var atual=GetForegroundWindow();
        bool baixo=Down(1)||Down(2)||Down(4);
        if(!baixo)soltou=true;
        if(Recolhida){
          if(unchecked((uint)(Environment.TickCount-recolheu))>=300000)Limpar();
          return;
        }
        if((atual!=IntPtr.Zero&&atual!=origem&&atual!=Handle)||
          (soltou&&baixo&&!Bounds.Contains(Cursor.Position))){Recolher();return;}
        // Esc em outro aplicativo não dispensa a faixa Retomar.
        if(!Down(27))escSolto=true;
        else if(escSolto&&atual!=IntPtr.Zero)Escape();
      };
    }
    void Escape(){
      escSolto=false;
      if(pendente)Cancelar();else Limpar();
    }
    void Cancelar(){
      if(!pendente||cancelando||Interromper==null)return;
      cancelando=true;cancelar.Enabled=false;progresso="Cancelando…";
      Invalidate();Interromper();
    }
    internal void Recolher(){
      if(Recolhida||lista==null||!Visible)return;
      Recolhida=true;recolheu=Environment.TickCount;vigia.Interval=180;
      Desenhar();
    }
    void Retomar(){
      Recolhida=false;origem=GetForegroundWindow();soltou=false;escSolto=!Down(27);
      vigia.Interval=55;Desenhar();
    }
    Acao Novo(string nome,Action click,int tipo){
      var a=new Acao(this,tipo){Text=nome,AccessibleName=nome,TabStop=true,TabIndex=Controls.Count};
      a.Click+=(s,e)=>{if(lista!=null&&a.Visible&&a.Enabled)click();};
      Controls.Add(a);return a;
    }
    sealed class Acao:Button {
      internal readonly int Tipo;
      internal bool Principal,Marcada;
      internal string Resumo;
      bool dentro,pressionado;
      readonly Leitura pai;
      internal Acao(Leitura p,int tipo){
        pai=p;Tipo=tipo;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        Cursor=Cursors.Hand;UseVisualStyleBackColor=false;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
      }
      protected override void WndProc(ref Message m){
        if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
        if(m.Msg==0x201||m.Msg==0x203||m.Msg==0x202){
          int ponto=unchecked((int)m.LParam.ToInt64());
          bool executar=pressionado&&m.Msg==0x202&&ClientRectangle.Contains((short)ponto,(short)(ponto>>16));
          var local=new Point((short)ponto,(short)(ponto>>16));
          pressionado=m.Msg==0x201&&pai.AceitarClique(this,local);
          Capture=pressionado;
          Invalidate();m.Result=IntPtr.Zero;
          if(executar&&Enabled){
            pai.veioDoAviso=false;pai.ultimoPonto=PointToScreen(local);pai.ultimoClique=Environment.TickCount;pai.ultimaAcao=this;
            OnClick(EventArgs.Empty);
          }
          return;
        }
        base.WndProc(ref m);
      }
      protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);dentro=true;Invalidate();}
      protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);dentro=false;Invalidate();}
      protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)pressionado=false;}
      protected override void OnPaint(PaintEventArgs e){
        var t=pai.cores;if(t==null)return;
        var g=e.Graphics;g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
        bool aceso=Enabled&&(dentro||pressionado||Focused&&ShowFocusCues);
        Color bg=!Enabled?t.hover:Principal?t.mint:Marcada?t.blue:Tipo>=1&&!aceso?t.bg:t.hover;
        Color fg=!Enabled?t.sub:Principal||Marcada?(bg.GetBrightness()>.55f?Visual.Ink(0x0E2234):Color.White):t.fg;
        if(aceso)bg=Mistura(bg,fg,pressionado?.20f:.10f);
        if(SystemInformation.HighContrast){
          bool sel=Enabled&&(aceso||Principal||Marcada);
          bg=sel?SystemColors.Highlight:SystemColors.Menu;
          fg=!Enabled?SystemColors.GrayText:sel?SystemColors.HighlightText:SystemColors.MenuText;
        }
        using(var p=Visual.Round(.5f,.5f,Width-1,Height-1,pai.D(8)))
        using(var b=new SolidBrush(bg)){
          g.FillPath(b,p);
          if(Tipo==4||Focused&&ShowFocusCues)
            using(var pen=new Pen(Focused?fg:t.edge))g.DrawPath(pen,p);
        }
        var f=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
        if(Tipo==4){
          int x=pai.D(12),y=pai.D(22);
          Visual.Label(g,Text,pai.pequena,SystemInformation.HighContrast?fg:t.sub,new Rectangle(x,pai.D(2),Width-2*x,y),f);
          bool duas=Height>=pai.D(64);
          Visual.Label(g,Resumo,pai.rotulo,fg,new Rectangle(x,y,Width-2*x,Height-y-pai.D(4)),
            duas?TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis:f);
        }else if(Tipo>0){
          float x=Width*.5f,y=Height*.5f,r=pai.D(5);
          using(var pen=Visual.Stroke(fg,pai.escala*1.65f)){
            if(Tipo==1){g.DrawLine(pen,x-r,y-r,x+r,y+r);g.DrawLine(pen,x-r,y+r,x+r,y-r);}
            else{float d=Tipo==2?-r:r;g.DrawLines(pen,new[]{new PointF(x-d*.45f,y-r),new PointF(x+d*.55f,y),new PointF(x-d*.45f,y+r)});}
          }
        }else Visual.Label(g,Text,Font,fg,ClientRectangle,f|TextFormatFlags.HorizontalCenter);
        if(Focused&&ShowFocusCues)
          ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-pai.D(4),-pai.D(4)),fg,bg);
      }
      static Color Mistura(Color x,Color y,float p){
        return Color.FromArgb((int)(x.R*(1-p)+y.R*p),(int)(x.G*(1-p)+y.G*p),(int)(x.B*(1-p)+y.B*p));
      }
    }
    void Copiar(){
      feedback.Stop();
      try{
        if(String.IsNullOrEmpty(Conteudo))return;
        Clipboard.SetText(Conteudo,TextDataFormat.UnicodeText);
        copiar.Text="Copiado";
      }catch(ExternalException){copiar.Text="Tente de novo";}
      copiar.AccessibleName=copiar.Text;feedback.Start();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
      if(key==Keys.Escape){if(escSolto)Escape();return true;}
      if(lista!=null&&!pendente&&!Recolhida){
        if(key==(Keys.Alt|Keys.Left)||key==(Keys.Control|Keys.PageUp)){anterior.PerformClick();return true;}
        if(key==(Keys.Alt|Keys.Right)||key==(Keys.Control|Keys.PageDown)){proxima.PerformClick();return true;}
        if(key==(Keys.Control|Keys.R)&&conferir.Visible){conferir.PerformClick();return true;}
        if(key==(Keys.Control|Keys.Shift|Keys.C)){Copiar();return true;}
      }
      return base.ProcessCmdKey(ref msg,key);
    }
    internal void Limpar(){
      if(lista==null)return;
      Recolhida=false;Cancelar();vigia.Stop();feedback.Stop();
      lista=null;Conteudo=null;pendente=false;recado=progresso=null;
      Hide();texto.Clear();texto.ClearUndo();portugues.Clear();portugues.ClearUndo();
      AccessibleDescription=null;
      foreach(var l in linhas){l.Resumo=null;l.AccessibleName="";l.Text="";}
      if(Fechou!=null)Fechou();
    }
    internal void Mostrar(Versoes dados,bool ajustes,bool proteger){
      origem=GetForegroundWindow();
      var local=Ancora.Capturar(proteger);
      var a=local.Area;
      PrepararLista(dados,a,Visual.Zoom(new Point(a.Left+1,a.Top+1)),ajustes,local);
      veioDoAviso=proteger;ultimaAcao=null;
      if(proteger){ultimoPonto=Cursor.Position;ultimoClique=Environment.TickCount;}
      peloMenu=ajustes&&!proteger;
      soltou=false;escSolto=!Down(27);
      if(peloMenu)ActiveControl=texto;
      Show();Invalidate();vigia.Interval=55;vigia.Start();
    }
    internal void Preparar(string traducao,long ms,Rectangle a,float zoom,string idioma="PT"){
      PrepararLista(new Versoes("",traducao,idioma),a,zoom,false);
    }
    internal void PrepararLista(Versoes dados,Rectangle a,float zoom,bool ajustes,Ancora? local=null){
      Recolhida=false;
      lista=dados;area=a;aberto=ajustes&&!dados.Correcao;
      ancora=local??new Ancora{Area=a};
      zoom=Math.Min(zoom,Math.Min(a.Width/480f,a.Height/330f));
      if(corpo==null||escala!=zoom){
        escala=zoom;
        var antigas=new[]{corpo,rotulo,acao,pequena};
        corpo=Visual.Face(D(16),false);rotulo=Visual.Face(D(14),false);
        acao=Visual.Face(D(14),true);pequena=Visual.Face(D(13),true);
        foreach(Control c in Controls)c.Font=c==texto||c==portugues?corpo:acao;
        foreach(var f in antigas)if(f!=null)f.Dispose();
      }
      cores=Visual.Theme.Current();portugues.BackColor=BackColor=cores.bg;portugues.ForeColor=texto.ForeColor=cores.fg;
      titulo=(dados.Correcao?"Correção":Titulo(dados.Idioma))+(dados.OriginalMantido?" · Original mantido":"");
      Atualizar();
    }
    internal void Esperar(string rotuloProgresso){
      pendente=true;cancelando=false;cancelar.Enabled=true;
      progresso=rotuloProgresso;recado=null;Desenhar();
    }
    internal void Atualizar(string erro=null,bool conferir=false){
      pendente=false;progresso=null;
      portugues.Clear();portugues.ClearUndo();
      if(lista==null)return;
      recado=erro??(conferir?"Confira números e nomes.":lista.Aviso);
      feedback.Stop();copiar.AccessibleName=copiar.Text="Copiar";
      Conteudo=Campo.Normal(lista.Selecionada).Replace("\n","\r\n");
      texto.Text=Conteudo;texto.Select(0,0);texto.ClearUndo();
      texto.AccessibleName=titulo+" · "+lista.Rotulos[lista.Atual];
      Desenhar();
    }
    internal void MostrarReversa(string resultado,bool conferir=false){
      if(!Reversivel)return;
      if(String.IsNullOrWhiteSpace(resultado)){Atualizar("Não consegui conferir esta versão.");return;}
      pendente=false;progresso=null;
      recado=conferir?"Confira números e nomes.":lista.Aviso;
      portugues.Text=Campo.Normal(resultado).Replace("\n","\r\n");
      portugues.Select(0,0);portugues.ClearUndo();
      Desenhar();
    }
    internal void Escolher(int n){
      if(lista==null||pendente||n<0||n>=lista.Textos.Count||lista.Atual==n)return;
      lista.Atual=n;Atualizar();
    }
    void Minimizar(){
      int m=D(16),w=D(pendente?384:282),h=D(56);
      foreach(Control c in Controls)c.Visible=false;
      Bounds=ancora.Posicionar(w,h,m);
      fechar.Enabled=fechar.Visible=true;fechar.Bounds=new Rectangle(w-D(40),D(12),D(32),D(32));
      retomar.Visible=true;retomar.Principal=true;
      retomar.Bounds=new Rectangle(w-D(140),D(11),D(96),D(34));
      if(pendente){
        cancelar.Visible=true;
        cancelar.Bounds=new Rectangle(retomar.Left-D(102),D(11),D(96),D(34));
      }
      using(var p=Visual.Round(0,0,w,h,D(14)))Region=new Region(p);
      Invalidate(true);
    }
    int Medir(TextBox campo,int largura){
      return TextRenderer.MeasureText(campo.Text,corpo,new Size(Math.Max(20,largura-D(7)),999999),
        TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl).Height+D(8);
    }
    void Dimensionar(TextBox campo,Rectangle local,int medido){
      campo.ScrollBars=medido>local.Height?ScrollBars.Vertical:ScrollBars.None;
      campo.Bounds=local;
      // O TextBox também quebra URLs extensas sem espaços.
      if(campo.ScrollBars==ScrollBars.None&&campo.TextLength!=0&&
         (campo.GetLineFromCharIndex(campo.TextLength-1)+1)*corpo.Height>local.Height)
        campo.ScrollBars=ScrollBars.Vertical;
    }
    void Desenhar(){
      if(lista==null)return;
      SuspendLayout();
      try{
        AccessibleDescription=pendente?progresso:recado;
        if(Recolhida){Minimizar();return;}
        retomar.Visible=false;texto.Visible=fechar.Visible=copiar.Visible=true;
        bool compacto=area.Height<D(380),reversa=Comparando;
        portugues.Visible=reversa;
        int m=D(compacto?8:16),w=Math.Min(D(448),area.Width-2*m),largura=w-2*m;
        int y=D(54),n=lista.Textos.Count,atual=lista.Atual;
        int acoes=D(compacto?54:64),faixa=aberto&&!reversa||pendente?D(compacto?50:58):0;
        int extra=0;
        if(!String.IsNullOrEmpty(recado))
          extra=Math.Min(D(compacto?48:76),Math.Max(D(28),TextRenderer.MeasureText(recado,rotulo,new Size(largura,10000),Visual.Flags|TextFormatFlags.WordBreak).Height+D(10)));
        int disponivel=area.Height-2*m-acoes-faixa-y-extra;
        int linha=D(56);
        if(!reversa&&disponivel>=D(280)&&n>1){
          for(int j=Math.Max(0,atual-2);j<Math.Min(n,atual+3);j++)
            if(j!=atual&&TextRenderer.MeasureText(lista.Textos[j],rotulo).Width>largura-D(24)){linha=D(74);break;}
        }
        int vistos=reversa?1:Math.Min(n,Math.Max(1,Math.Min(3,1+(disponivel-D(120))/linha)));
        primeira=Math.Max(0,Math.Min(atual-(vistos>1?1:0),n-vistos));
        bool comparar=n>1;
        int pad=comparar?D(12):D(2),cabeca=comparar?D(31):D(8);
        int caixa=largura-2*pad;
        int medido=Medir(texto,caixa);
        int alturaLivre=disponivel-(vistos-1)*linha-cabeca-D(16);
        if(reversa)alturaLivre=(alturaLivre-D(36))/2;
        int h=Math.Min(Math.Max(D(25),alturaLivre),Math.Min(D(comparar||reversa?174:282),Math.Max(corpo.Height*2,medido)));
        texto.BackColor=comparar&&!SystemInformation.HighContrast?cores.hover:cores.bg;
        fechar.Bounds=new Rectangle(w-m-D(28),D(10),D(32),D(32));
        proxima.Bounds=new Rectangle(fechar.Left-D(40),D(10),D(32),D(32));
        contador=new Rectangle(proxima.Left-D(54),D(10),D(54),D(32));
        anterior.Bounds=new Rectangle(contador.Left-D(32),D(10),D(32),D(32));
        anterior.Visible=proxima.Visible=comparar;anterior.Enabled=proxima.Enabled=!pendente;
        for(int i=0;i<linhas.Length;i++){
          var l=linhas[i];int pos=primeira+i;
          l.Visible=i<vistos&&pos!=atual;l.Enabled=!pendente;
          if(i>=vistos)continue;
          if(pos==atual){
            cartao=new Rectangle(m,y,largura,cabeca+h+D(10));
            Dimensionar(texto,new Rectangle(m+pad,y+cabeca,caixa,h),medido);
            y=cartao.Bottom+D(6);
          }else{
            l.Text=lista.Rotulos[pos];l.Resumo=Campo.Normal(lista.Textos[pos]).Replace('\n',' ').Trim();
            l.AccessibleName=l.Text+" · "+l.Resumo;
            l.Bounds=new Rectangle(m,y,largura,linha-D(6));y+=linha;
          }
        }
        if(reversa){
          int necessario=Medir(portugues,caixa);
          int alturaPT=Math.Min(Math.Max(D(25),alturaLivre),Math.Min(D(174),Math.Max(corpo.Height*2,necessario)));
          Dimensionar(portugues,new Rectangle(m+pad,y+D(26),caixa,alturaPT),necessario);
          y=portugues.Bottom+D(10);
        }
        mensagem=new Rectangle(m,y,largura,extra);y+=extra;
        topoAcoes=y;
        int intervalo=D(6),topo=y+D(compacto?7:11);
        int[] partes={0,28,51,70,100};
        for(int i=0;i<4;i++){
          var botao=tons[i];botao.Visible=aberto&&!pendente&&!reversa;
          botao.Marcada=(atual==0?lista.TomInicial:lista.Rotulos[atual])==estilos[i];
          int e=(largura+intervalo)*partes[i]/100,r=(largura+intervalo)*partes[i+1]/100;
          botao.AccessibleDescription=botao.Marcada?"Tom atual":null;
          botao.Bounds=new Rectangle(m+e,topo,r-e-intervalo,D(35));
          botao.Font=botao.Width<D(100)?pequena:acao;
        }
        cancelar.Visible=pendente;
        cancelar.Bounds=new Rectangle(w-m-D(104),topo,D(104),D(35));
        y+=faixa;
        bool ajustar=!aberto&&!lista.Correcao&&!pendente&&!reversa;
        bool verificar=Reversivel&&!pendente;
        expandir.Visible=ajustar;conferir.Visible=verificar;
        conferir.Text=conferir.AccessibleName=reversa?"Ocultar conferência":"Conferir em português";
        int x=m,baseY=y+D(compacto?8:12),alturaBotao=D(36);
        if(ajustar){
          int ajuste=verificar?D(94):(largura-D(8))/2;
          expandir.Bounds=new Rectangle(x,baseY,ajuste,alturaBotao);
          x=expandir.Right+D(8);
        }
        if(verificar){
          conferir.Bounds=new Rectangle(x,baseY,ajustar?D(190):(largura-D(8))/2,alturaBotao);
          x=conferir.Right+D(8);
        }
        copiar.Principal=true;copiar.Enabled=!pendente;
        copiar.Bounds=new Rectangle(x,baseY,w-m-x,alturaBotao);
        int altura=y+acoes;
        Bounds=ancora.Posicionar(w,altura,m);
        using(var p=Visual.Round(0,0,w,altura,D(14)))Region=new Region(p);
      }finally{ResumeLayout(true);}
      Invalidate(true);
    }
    protected override void OnPaint(PaintEventArgs e){
      if(lista==null||cores==null)return;
      var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
      if(Recolhida){
        using(var p=Visual.Round(.5f,.5f,Width-1,Height-1,D(14)))
        using(var pen=new Pen(cores.edge))g.DrawPath(pen,p);
        Visual.Mark(g,D(13),(Height-D(26))/2,D(26));
        var linha=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
        {
          string label=pendente?(cancelando?"Cancelando…":"Ajustando…"):!String.IsNullOrEmpty(recado)?"Ver aviso":lista.Textos.Count==1?"1 versão":lista.Textos.Count+" versões";
          Visual.Label(g,label,acao,pendente||String.IsNullOrEmpty(recado)?cores.fg:cores.gold,new Rectangle(D(48),0,D(91),Height),linha);
        }
        return;
      }
      using(var p=Visual.Round(.5f,.5f,Width-1,Height-1,D(14)))
      using(var pen=new Pen(cores.edge)){
        g.DrawPath(pen,p);g.DrawLine(pen,D(16),D(49),Width-D(16),D(49));
        g.DrawLine(pen,D(16),topoAcoes,Width-D(16),topoAcoes);
      }
      Visual.Mark(g,D(16),D(12),D(26));
      var flags=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
      int fim=lista.Textos.Count>1?anterior.Left:fechar.Left;
      Visual.Label(g,titulo,acao,cores.fg,new Rectangle(D(51),0,fim-D(51),D(50)),flags);
      if(lista.Textos.Count>1){
        Visual.Label(g,(lista.Atual+1)+" / "+lista.Textos.Count,pequena,cores.sub,contador,flags|TextFormatFlags.HorizontalCenter);
        using(var path=Visual.Round(cartao.X+.5f,cartao.Y+.5f,cartao.Width-1,cartao.Height-1,D(9)))
        using(var bg=new SolidBrush(texto.BackColor))
        using(var edge=new Pen(cores.blue,escala)){
          g.FillPath(bg,path);g.DrawPath(edge,path);
        }
        Visual.Label(g,lista.Rotulos[lista.Atual],pequena,cores.blue,
          new Rectangle(cartao.Left+D(12),cartao.Top+D(4),cartao.Width-D(24),D(23)),flags);
      }
      if(Comparando)
        Visual.Label(g,"Conferência em português",pequena,cores.blue,
          new Rectangle(portugues.Left,portugues.Top-D(26),portugues.Width,D(22)),flags);
      if(!String.IsNullOrEmpty(recado))
        Visual.Label(g,recado,rotulo,cores.gold,mensagem,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
      if(pendente)Visual.Label(g,progresso,acao,cores.blue,
        new Rectangle(D(18),cancelar.Top,cancelar.Left-D(25),cancelar.Height),flags);
    }
    protected override void Dispose(bool disposing){
      if(disposing){
        vigia.Dispose();feedback.Dispose();
        foreach(var f in new[]{corpo,rotulo,acao,pequena})if(f!=null)f.Dispose();
      }
      base.Dispose(disposing);
    }
  }
}
