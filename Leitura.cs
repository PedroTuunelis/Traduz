using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Traduz {
  // A tradução automática e os botões preservam o foco do editor.
  // O menu e o atalho de foco permitem navegar pelo teclado.
  internal sealed class Leitura:Form {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    readonly Timer vigia=new Timer{Interval=55},feedback=new Timer{Interval=1600};
    readonly RichTextBox texto=new RichTextBox{DetectUrls=false,RichTextShortcutsEnabled=false,ScrollBars=RichTextBoxScrollBars.Vertical};
    readonly TextBox portugues=new TextBox();
    readonly Acao fechar,anterior,proxima,copiar,copiarOriginal,expandir,cancelar,retomar,conferir;
    internal bool Recolhida{get;private set;}
    internal bool AtalhoFoco{get;set;}
    
    int recolheu;
    readonly Acao[] tons=new Acao[4],linhas=new Acao[3];
    readonly string[] estilos={"Profissional","Informal","Direto","Alternativa"};
    readonly int[] posicoes=new int[3];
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
    bool Parcial{get{return lista!=null&&lista.InsercaoParcial;}}
    bool Reversivel{get{return lista!=null&&!Parcial&&!lista.Correcao&&(lista.Idioma=="ES"||lista.Idioma=="EN");}}
    bool Comparando{get{return Parcial||portugues.TextLength!=0;}}
    int topoAcoes,referencia;
    bool realce;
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
      foreach(var caixa in new TextBoxBase[]{texto,portugues}){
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
        int n=i;linhas[i]=Novo("",()=>Escolher(posicoes[n]),4);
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
      copiarOriginal=Novo("Copiar original",()=>Copiar(copiarOriginal,portugues.Text),0);
      copiar=Novo("Copiar",()=>Copiar(copiar,Conteudo),0);
      copiar.AccessibleDescription="Ctrl + Shift + C. Copia a versão selecionada.";
      fechar.TabIndex=100;
      cancelar=Novo("Cancelar",Cancelar,0);
      retomar=Novo("Retomar",Retomar,0);
      Deactivate+=(s,e)=>Recolher();
      feedback.Tick+=(s,e)=>RestaurarBotoes();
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
    internal void Focar(){
      if(lista==null||!Visible)return;
      peloMenu=true;
      if(Recolhida)Retomar();
      Activate();ActiveControl=texto;texto.Focus();
    }
    Acao Novo(string nome,Action click,int tipo){
      var a=new Acao(this,tipo){Text=nome,AccessibleName=nome,TabStop=true,TabIndex=Controls.Count};
      a.Click+=(s,e)=>{if(lista!=null&&a.Visible&&a.Enabled)click();};
      Controls.Add(a);return a;
    }
    sealed class Acao:Button {
      internal readonly int Tipo;
      internal bool Principal,Marcada;
      internal string Resumo,Rotulo;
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
          Visual.Label(g,Rotulo,pai.pequena,SystemInformation.HighContrast?fg:t.sub,new Rectangle(x,pai.D(2),Width-2*x,y),f);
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
    void RestaurarBotoes(){
      feedback.Stop();
      copiar.AccessibleName=copiar.Text=Parcial?(lista.Correcao?"Copiar correção":"Copiar tradução"):"Copiar";
      copiarOriginal.AccessibleName=copiarOriginal.Text="Copiar original";
    }
    void Copiar(Acao botao,string trecho){
      if(String.IsNullOrEmpty(trecho))return;
      RestaurarBotoes();
      try{
        Clipboard.SetText(trecho,TextDataFormat.UnicodeText);
        botao.Text="Copiado";
      }catch(ExternalException){botao.Text="Tente de novo";}
      botao.AccessibleName=botao.Text;feedback.Start();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
      if(key==Keys.Escape){if(escSolto)Escape();return true;}
      if(lista!=null&&!pendente&&!Recolhida){
        if(key==(Keys.Alt|Keys.Left)||key==(Keys.Control|Keys.PageUp)){anterior.PerformClick();return true;}
        if(key==(Keys.Alt|Keys.Right)||key==(Keys.Control|Keys.PageDown)){proxima.PerformClick();return true;}
        if(key==(Keys.Control|Keys.R)&&conferir.Visible){conferir.PerformClick();return true;}
        if(key==(Keys.Control|Keys.Shift|Keys.C)){Copiar(copiar,Conteudo);return true;}
        // O RichEdit não deve levar as cores da comparação para o editor.
        if(texto.Focused&&(key==(Keys.Control|Keys.C)||key==(Keys.Control|Keys.Insert))){
          Copiar(copiar,Campo.Normal(texto.SelectedText).Replace("\n","\r\n"));return true;
        }
      }
      return base.ProcessCmdKey(ref msg,key);
    }
    internal void Limpar(){
      if(lista==null)return;
      Recolhida=false;Cancelar();vigia.Stop();feedback.Stop();
      lista=null;Conteudo=null;pendente=false;recado=progresso=null;
      Hide();texto.Clear();texto.ClearUndo();portugues.Clear();portugues.ClearUndo();
      AccessibleDescription=texto.AccessibleName=null;
      foreach(var l in linhas){l.Resumo=l.Rotulo=null;l.AccessibleName="";l.Text="";}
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
      if(!Visible)Show();
      // O menu pode estar reabrindo o mesmo painel, ainda visível como Retomar.
      if(peloMenu)Focar();
      Invalidate();vigia.Interval=55;vigia.Start();
    }
    internal void Preparar(string traducao,long ms,Rectangle a,float zoom,string idioma="PT"){
      PrepararLista(new Versoes("",traducao,idioma),a,zoom,false);
    }
    internal void PrepararLista(Versoes dados,Rectangle a,float zoom,bool ajustes,Ancora? local=null){
      Recolhida=false;
      lista=dados;area=a;aberto=ajustes&&!dados.Correcao&&!Parcial;
      referencia=1;
      int k=0;
      foreach(var tom in new[]{"Profissional","Informal","Direto","Natural"}){
        if(tom==dados.TomInicial||k==3)continue;
        estilos[k]=tons[k].Text=tons[k].AccessibleName=tom;k++;
      }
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
      titulo=(dados.Correcao?"Correção":Titulo(dados.Idioma))+(dados.OriginalMantido&&!Parcial?" · Original mantido":"");
      Atualizar();
    }
    internal void Esperar(string rotuloProgresso){
      pendente=true;cancelando=false;cancelar.Enabled=true;
      progresso=rotuloProgresso;recado=null;Desenhar();
    }
    string Rotulo(int pos){
      return lista.Rotulos[pos]+(pos==0&&!lista.Correcao?" · "+lista.TomInicial:"");
    }
    // Maior subsequência comum por palavras, com limite fixo de memória e trabalho.
    // O índice no RichEdit conta \n uma vez. Conteudo conserva CRLF para a cópia.
    static readonly Regex palavra=new Regex(@"\w+(?:['’-]\w+)*|[^\s\w]+");
    bool Realcar(string baseTexto,string atual){
      if(SystemInformation.HighContrast||baseTexto.Length>4096||atual.Length>4096)return false;
      var a=palavra.Matches(baseTexto);var b=palavra.Matches(atual);
      if(a.Count>384||b.Count>384)return false;
      var comuns=new int[a.Count+1,b.Count+1];
      var tokens=new string[b.Count];
      for(int j=0;j<b.Count;j++)tokens[j]=b[j].Value;
      for(int i=a.Count-1;i>=0;i--){
        var termo=a[i].Value;
        for(int j=b.Count-1;j>=0;j--)
          comuns[i,j]=termo==tokens[j]?1+comuns[i+1,j+1]:Math.Max(comuns[i+1,j],comuns[i,j+1]);
      }
      int x=0,inicio=-1;
      bool mudou=false;
      var destaque=cores.bg.GetBrightness()>.5f?Visual.Ink(0xBAE8DE):Visual.Ink(0x245555);
      for(int y=0;y<=b.Count;y++){
        if(y<b.Count){
          while(x<a.Count&&a[x].Value!=tokens[y]&&comuns[x+1,y]>=comuns[x,y+1])x++;
          if(x==a.Count||a[x].Value!=tokens[y]){
            if(inicio<0)inicio=b[y].Index;
            continue;
          }
          x++;
        }
        if(inicio>=0){
          texto.Select(inicio,b[y-1].Index+b[y-1].Length-inicio);
          texto.SelectionBackColor=destaque;mudou=true;inicio=-1;
        }
      }
      return mudou;
    }
    internal void Atualizar(string erro=null,bool conferir=false){
      pendente=false;progresso=null;
      portugues.Clear();portugues.ClearUndo();
      if(lista==null)return;
      recado=erro??(conferir?"Confira números e nomes.":lista.Aviso);
      portugues.AccessibleName=Parcial?"Original":"Conferência em português";
      if(Parcial){
        if(String.IsNullOrEmpty(recado))recado="Inserção parcial. Compare os textos antes de enviar.";
        portugues.Text=Campo.Normal(lista.Original).Replace("\n","\r\n");
        portugues.Select(0,0);portugues.ClearUndo();
      }
      RestaurarBotoes();
      var atual=Campo.Normal(lista.Selecionada);
      Conteudo=atual.Replace("\n","\r\n");
      texto.Text=atual;
      texto.SelectAll();texto.SelectionBackColor=Color.Empty;
      if(lista.Atual!=0)referencia=lista.Atual;
      realce=lista.Textos.Count>1&&!Parcial&&Realcar(lista.Textos[lista.Atual==0?referencia:0],atual);
      texto.Select(0,0);texto.ScrollToCaret();texto.ClearUndo();
      texto.AccessibleName=titulo+" · "+Rotulo(lista.Atual);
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
    int Medir(TextBoxBase campo,int largura){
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
        int y=D(56),n=lista.Textos.Count,atual=lista.Atual;
        int acoes=D(compacto?54:64),faixa=aberto&&!reversa||pendente?D(compacto?50:58):0;
        int extra=0;
        if(!String.IsNullOrEmpty(recado))
          extra=Math.Min(D(compacto?48:76),Math.Max(D(28),TextRenderer.MeasureText(recado,rotulo,new Size(largura,10000),Visual.Flags|TextFormatFlags.WordBreak).Height+D(10)));
        int disponivel=area.Height-2*m-acoes-faixa-y-extra;
        int linha=D(56);
        if(!reversa&&disponivel>=D(280)&&n>1){
          if(atual!=0&&TextRenderer.MeasureText(lista.Textos[0],rotulo).Width>largura-D(24))linha=D(74);
          for(int j=Math.Max(1,atual-1);j<Math.Min(n,atual+3);j++)
            if(j!=atual&&TextRenderer.MeasureText(lista.Textos[j],rotulo).Width>largura-D(24)){linha=D(74);break;}
        }
        int vistos=reversa?1:Math.Min(n,Math.Max(1,Math.Min(3,1+(disponivel-D(120))/linha)));
        // Fixe a inicial e mantenha a versão em comparação mesmo no fim da lista.
        posicoes[0]=vistos==1?atual:0;
        if(vistos>1){
          int variante=atual==0?referencia:atual;
          posicoes[1]=Math.Min(variante,n-vistos+1);
          posicoes[2]=posicoes[1]+1;
        }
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
          var l=linhas[i];int pos=posicoes[i];
          l.Visible=i<vistos&&pos!=atual;l.Enabled=!pendente;
          if(i>=vistos)continue;
          if(pos==atual){
            cartao=new Rectangle(m,y,largura,cabeca+h+D(10));
            texto.Bounds=new Rectangle(m+pad,y+cabeca,caixa,h);
            y=cartao.Bottom+D(6);
          }else{
            l.Text=lista.Rotulos[pos];l.Rotulo=Rotulo(pos);
            l.Resumo=Campo.Normal(lista.Textos[pos]).Replace('\n',' ').Trim();
            l.AccessibleName=l.Rotulo+" · "+l.Resumo;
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
        if(estilos[1]=="Direto")partes[2]=47;
        if(estilos[0]=="Informal"){partes[1]=24;partes[2]=45;partes[3]=69;}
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
        copiarOriginal.Visible=Parcial;
        if(Parcial){
          copiarOriginal.Bounds=new Rectangle(x,baseY,(largura-D(8))/2,alturaBotao);
          x=copiarOriginal.Right+D(8);
        }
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
      string cabecalho=titulo;
      if(lista.Textos.Count==1&&!lista.Correcao)cabecalho+=" · "+lista.TomInicial;
      if(AtalhoFoco&&TextRenderer.MeasureText(g,cabecalho,acao,Size.Empty,Visual.Flags|flags).Width<fim-D(159)){
        fim-=D(108);
        Visual.Label(g,"Ctrl + Alt + F6",pequena,cores.sub,new Rectangle(fim,0,D(104),D(50)),
          flags|TextFormatFlags.HorizontalCenter);
      }
      Visual.Label(g,cabecalho,acao,cores.fg,new Rectangle(D(51),0,fim-D(51),D(50)),flags);
      if(lista.Textos.Count>1){
        Visual.Label(g,(lista.Atual+1)+" / "+lista.Textos.Count,pequena,cores.sub,contador,flags|TextFormatFlags.HorizontalCenter);
        using(var path=Visual.Round(cartao.X+.5f,cartao.Y+.5f,cartao.Width-1,cartao.Height-1,D(9)))
        using(var bg=new SolidBrush(texto.BackColor))
        using(var edge=new Pen(cores.blue,escala)){
          g.FillPath(bg,path);g.DrawPath(edge,path);
        }
        Visual.Label(g,Rotulo(lista.Atual),pequena,cores.blue,
          new Rectangle(cartao.Left+D(12),cartao.Top+D(4),cartao.Width-D(24),D(23)),flags);
        if(realce){
          string mudancas=lista.Atual==0?"Comparação · "+lista.Rotulos[referencia]:"Mudanças desde a inicial";
          Visual.Label(g,mudancas,pequena,cores.sub,
            new Rectangle(cartao.Left+D(185),cartao.Top+D(4),cartao.Width-D(197),D(23)),flags|TextFormatFlags.Right);
        }
      }
      if(Comparando)
        Visual.Label(g,portugues.AccessibleName,pequena,cores.blue,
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
