using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Traduz {
  // A tradução automática e os botões preservam o foco do editor.
  // A abertura pelo menu permite navegar pelo teclado.
  internal sealed class Leitura:Form {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    readonly Timer vigia=new Timer{Interval=55},feedback=new Timer{Interval=1600};
    readonly RichTextBox texto=new RichTextBox{DetectUrls=false,RichTextShortcutsEnabled=false,ScrollBars=RichTextBoxScrollBars.Vertical};
    readonly TextBox portugues=new TextBox();
    readonly Acao fechar,recolher,anterior,proxima,comparacao,copiar,copiarOriginal,expandir,cancelar,retomar,conferir;
    readonly Acao corrigir,copiarCorrecao;
    internal bool Recolhida{get;private set;}
    
    int recolheu;
    readonly Acao[] tons=new Acao[4];
    readonly string[] estilos={"Profissional","Informal","Direto","Alternativa"};
    internal event Action<string> Pedir;
    internal event Action Fechou,Interromper,Reversa,Corrigir;
    internal string Conteudo{get;private set;}
    internal bool Esperando{get{return pendente;}}
    Versoes lista;
    IntPtr origem;
    string titulo,recado,progresso;
    Visual.Theme cores;
    float escala;
    Ancora ancora;
    Rectangle area,mensagem,contador;
    bool Parcial{get{return lista!=null&&lista.InsercaoParcial;}}
    bool Reversivel{get{return lista!=null&&!Parcial&&!lista.Correcao&&(lista.Idioma=="ES"||lista.Idioma=="EN");}}
    bool Comparando{get{return Parcial||portugues.TextLength!=0;}}
    int topoAcoes,referencia,cabecalho;
    bool realce,corrigido;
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
    Font corpo,frase,rotulo,acao,pequena,destino;
    static bool Down(int k){return (GetAsyncKeyState(k)&0x8000)!=0;}
    internal static string Titulo(string idioma){
      return idioma=="EN"?"Em inglês":idioma=="ES"?"Em espanhol":idioma=="PT"?"Em português":"Tradução";
    }
    protected override bool ShowWithoutActivation{get{return !peloMenu;}}
    protected override void SetVisibleCore(bool value){
      base.SetVisibleCore(value);
      // A quebra de linha definitiva do RichEdit só fica disponível quando
      // a janela aparece. Reavalie frases curtas que parecem ocupar duas linhas.
      if(value&&Visible&&lista!=null&&!Recolhida&&texto.TextLength>0&&texto.TextLength<=120&&texto.Height>texto.Font.Height+D(10)){
        texto.Update();
        if(texto.GetLineFromCharIndex(texto.TextLength-1)==0)Desenhar();
      }
    }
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
        caixa.GotFocus+=(s,e)=>Invalidate();caixa.LostFocus+=(s,e)=>Invalidate();
      }
      portugues.AccessibleName="Conferência em português";portugues.Visible=false;
      fechar=Novo("Fechar",Limpar,1);
      recolher=Novo("Recolher",Recolher,5);
      anterior=Novo("Anterior",()=>Escolher((lista.Atual+lista.Textos.Count-1)%lista.Textos.Count),2);
      proxima=Novo("Próxima",()=>Escolher((lista.Atual+1)%lista.Textos.Count),3);
      comparacao=Novo("",()=>Escolher(lista.Atual==0?referencia:0),4);
      expandir=Novo("Ajustes",()=>{
        aberto=!aberto;Desenhar();
        if(aberto&&peloMenu&&ContainsFocus)tons[0].Focus();
      },0);
      for(int i=0;i<4;i++){
        int n=i;tons[i]=Novo(i==3?"Outra versão":estilos[i],()=>{
          if(!pendente&&Pedir!=null)Pedir(estilos[n]);
        },0);
      }
      conferir=Novo("Conferir em português",()=>{
        if(!Reversivel||pendente)return;
        if(Comparando){Atualizar();return;}
        if(Reversa!=null)Reversa();
      },0);
      corrigir=Novo("Corrigir original",()=>{
        if(corrigido)Atualizar();
        else if(!pendente&&Corrigir!=null)Corrigir();
      },0);
      copiarOriginal=Novo("Copiar original",()=>Copiar(copiarOriginal,Campo.Normal(lista.Original??"").Replace("\n","\r\n")),0);
      copiarCorrecao=Novo("Copiar correção",()=>Copiar(copiarCorrecao,portugues.Text),0);
      copiar=Novo("Copiar",()=>Copiar(copiar,Conteudo),0);
      copiar.AccessibleDescription="Copia a versão selecionada.";
      copiar.Principal=true;
      recolher.TabIndex=99;fechar.TabIndex=100;
      cancelar=Novo("Cancelar",Cancelar,0);
      retomar=Novo("Retomar",Retomar,0);
      // O painel aberto pelo menu acompanha a ordem de leitura. No automático
      // nenhum botão precisa ativar a janela nem tirar o foco do editor.
      int ordem=2;
      foreach(var botao in new[]{anterior,proxima,comparacao,tons[0],tons[1],tons[2],tons[3],
        corrigir,copiarOriginal,copiarCorrecao,expandir,conferir,copiar,cancelar,retomar})
        botao.TabIndex=ordem++;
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
      AccessibleDescription=progresso;Invalidate();Interromper();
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
        bool aceso=Enabled&&(dentro||pressionado);
        bool alto=SystemInformation.HighContrast;
        bool tom=Array.IndexOf(pai.tons,this)>=0;
        bool original=pai.aberto&&!pai.Comparando&&(this==pai.corrigir||this==pai.copiarOriginal);
        Color bg=Tipo==4||tom||this==pai.expandir||this==pai.cancelar?t.hover:t.bg;
        Color fg=original||Tipo!=0&&Tipo!=4?t.sub:t.fg;
        if(Principal&&Enabled){
          bg=t.mint;fg=t.onMint;
        }else if(Marcada||this==pai.expandir&&pai.aberto){
          fg=t.mint;bg=t.tint;
        }else if(!Enabled){fg=t.sub;bg=t.hover;}
        if(aceso)bg=Mistura(bg,fg,pressionado?.18f:.08f);
        if(alto){
          bool sel=Enabled&&(aceso||Principal||Marcada);
          bg=sel?SystemColors.Highlight:SystemColors.Menu;
          fg=!Enabled?SystemColors.GrayText:sel?SystemColors.HighlightText:SystemColors.MenuText;
        }
        using(var p=Visual.Round(.5f,.5f,Width-1,Height-1,pai.D(8)))
        using(var b=new SolidBrush(bg)){
          g.FillPath(b,p);
          if(alto)using(var pen=new Pen(fg,pai.escala))g.DrawPath(pen,p);
        }
        var f=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
        float x=Width*.5f,y=Height*.5f,r=pai.D(5);
        using(var pen=Visual.Stroke(fg,pai.escala*1.65f)){
          if(Tipo==4){
            int margem=pai.D(12),fim=Width-margem-pai.D(24);
            bool curta=Height<pai.D(50);
            var nome=new Rectangle(margem,curta?0:pai.D(5),fim-margem,curta?Height:pai.D(22));
            Visual.Label(g,Rotulo,pai.pequena,alto||!Enabled?fg:t.mint,nome,f);
            if(pai.realce){
              var nota=nome;nota.X+=pai.D(190);nota.Width-=pai.D(190);
              Visual.Label(g,"Mudanças em destaque",pai.rotulo,alto?fg:t.sub,nota,f|TextFormatFlags.Right);
            }
            if(!curta)Visual.Label(g,Resumo,pai.rotulo,fg,
              new Rectangle(margem,nome.Bottom,fim-margem,Height-nome.Bottom-pai.D(7)),f);
          }
          if(Tipo==1){g.DrawLine(pen,x-r,y-r,x+r,y+r);g.DrawLine(pen,x-r,y+r,x+r,y-r);}
          else if(Tipo==5)g.DrawLine(pen,x-r,y+r*.5f,x+r,y+r*.5f);
          else if(Tipo>0){
            if(Tipo==4)x=Width-pai.D(18);
            float d=Tipo==2?-r:r;
            g.DrawLines(pen,new[]{new PointF(x-d*.45f,y-r),new PointF(x+d*.55f,y),new PointF(x-d*.45f,y+r)});
          }else{
            var area=ClientRectangle;
            if(this==pai.expandir){
              area.Width-=pai.D(20);x=Width-pai.D(17);
              float d=pai.aberto?r*.45f:-r*.45f;
              g.DrawLines(pen,new[]{new PointF(x-r,y+d),new PointF(x,y-d),new PointF(x+r,y+d)});
            }else if(Marcada||Text=="Copiado"||Text=="Copiar"||original&&Text!="Tente de novo"){
              int largura=TextRenderer.MeasureText(g,Text,Font,Size.Empty,Visual.Flags|TextFormatFlags.SingleLine).Width;
              int icone=pai.D(Marcada?17:22);
              if(largura+icone<=Width-pai.D(5)){
                area.X+=icone;area.Width-=icone;x=(Width-largura-icone)/2f+r;
                if(Marcada||Text=="Copiado"){
                  g.DrawLines(pen,new[]{new PointF(x-r,y),new PointF(x-r*.3f,y+r*.6f),new PointF(x+r,y-r*.8f)});
                }else if(this==pai.corrigir){
                  g.DrawPolygon(pen,new[]{new PointF(x-r,y+r),new PointF(x-r*.8f,y+r*.2f),
                    new PointF(x+r*.75f,y-r*1.35f),new PointF(x+r*1.35f,y-r*.75f),new PointF(x-r*.2f,y+r*.8f)});
                  g.DrawLine(pen,x+r*.3f,y-r*.9f,x+r*.9f,y-r*.3f);
                }else{
                  using(var marco=Visual.Round(x-r*.4f,y-r*.6f,2*r,2*r,pai.D(2)))g.DrawPath(pen,marco);
                  g.DrawLines(pen,new[]{new PointF(x-r*1.15f,y+r*.55f),new PointF(x-r*1.15f,y-r*1.4f),new PointF(x+r*.65f,y-r*1.4f)});
                }
              }
            }
            Visual.Label(g,Text,Font,fg,area,f|TextFormatFlags.HorizontalCenter);
          }
        }
        if(Focused&&pai.peloMenu){
          int m=pai.D(3);
          using(var foco=Visual.Round(m,m,Width-2*m,Height-2*m,pai.D(5)))
          using(var pen=new Pen(alto||Principal?fg:t.focus,2*pai.escala))g.DrawPath(pen,foco);
        }
      }
      static Color Mistura(Color x,Color y,float p){
        return Color.FromArgb((int)(x.R*(1-p)+y.R*p),(int)(x.G*(1-p)+y.G*p),(int)(x.B*(1-p)+y.B*p));
      }
    }
    void RestaurarBotoes(){
      feedback.Stop();
      copiar.AccessibleName=copiar.Text=Parcial||corrigido?(lista.Correcao?"Copiar correção":"Copiar tradução"):"Copiar";
      copiarOriginal.AccessibleName=copiarOriginal.Text="Copiar original";
      copiarCorrecao.AccessibleName=copiarCorrecao.Text="Copiar correção";
    }
    void Copiar(Acao botao,string trecho){
      if(String.IsNullOrEmpty(trecho))return;
      RestaurarBotoes();
      try{
        Clipboard.SetText(trecho,TextDataFormat.UnicodeText);
        botao.Text="Copiado";
      }catch(ExternalException){botao.Text="Tente de novo";}
      botao.AccessibleName=botao.AccessibleName+" · "+botao.Text;feedback.Start();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
      if(key==Keys.Escape){if(escSolto)Escape();return true;}
      if(lista!=null&&!Recolhida){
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
      comparacao.Resumo=comparacao.Rotulo=null;comparacao.AccessibleName="";comparacao.Text="";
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
      // O Windows pode limitar o tamanho da janela antes do fim da área de trabalho.
      // Dimensione o conteúdo para o mesmo limite e preserve a âncora no monitor.
      var maximo=SystemInformation.MaxWindowTrackSize;
      area.Width=Math.Min(a.Width,maximo.Width);area.Height=Math.Min(a.Height,maximo.Height);
      zoom=Math.Min(zoom,Math.Min(area.Width/516f,area.Height/340f));
      if(corpo==null||escala!=zoom){
        escala=zoom;
        var antigas=new[]{corpo,frase,rotulo,acao,pequena,destino};
        corpo=Visual.Face(D(17),false);frase=Visual.Face(D(20),false);
        destino=Visual.Face(D(15),true);rotulo=Visual.Face(D(14),false);
        acao=Visual.Face(D(14),true);pequena=Visual.Face(D(13),true);
        foreach(Control c in Controls)c.Font=c==texto||c==portugues?corpo:acao;
        foreach(var f in antigas)if(f!=null)f.Dispose();
      }
      cores=Visual.Theme.Current();portugues.BackColor=texto.BackColor=BackColor=cores.bg;
      portugues.ForeColor=texto.ForeColor=cores.fg;
      titulo=dados.Correcao?"Correção":Titulo(dados.Idioma);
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
      pendente=corrigido=false;progresso=null;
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
      texto.Font=atual.Length<=120&&area.Height>=D(390)?frase:corpo;
      texto.Text=atual;
      texto.SelectAll();texto.SelectionBackColor=Color.Empty;
      if(lista.Atual!=0)referencia=lista.Atual;
      realce=lista.Textos.Count>1&&!Parcial&&Realcar(lista.Textos[lista.Atual==0?referencia:0],atual);
      texto.Select(0,0);texto.ScrollToCaret();texto.ClearUndo();
      texto.AccessibleName=titulo+" · "+Rotulo(lista.Atual)+(lista.OriginalMantido&&!Parcial?" · Original mantido":"");
      Desenhar();
    }
    internal void MostrarReversa(string resultado,bool conferir=false){
      if(!Reversivel)return;
      SegundoTexto(resultado,conferir,false);
    }
    internal void MostrarCorrecao(string resultado,bool revisar=false){
      if(lista==null||Parcial||lista.Correcao)return;
      SegundoTexto(resultado,revisar,true);
    }
    void SegundoTexto(string resultado,bool revisar,bool correcao){
      if(String.IsNullOrWhiteSpace(resultado)){
        Atualizar(correcao?"Não consegui corrigir o original.":"Não consegui conferir esta versão.");return;
      }
      pendente=false;progresso=null;corrigido=correcao;
      recado=revisar?"Confira números e nomes.":lista.Aviso;
      portugues.AccessibleName=correcao?"Original corrigido":"Conferência em português";
      portugues.Text=Campo.Normal(resultado).Replace("\n","\r\n");
      portugues.Select(0,0);portugues.ClearUndo();
      RestaurarBotoes();
      Desenhar();
    }
    internal void Escolher(int n){
      if(lista==null||pendente||n<0||n>=lista.Textos.Count||lista.Atual==n)return;
      lista.Atual=n;Atualizar();
    }
    void Minimizar(){
      int m=D(12),w=D(pendente?412:306),h=D(56);
      foreach(Control c in Controls)c.Visible=false;
      Bounds=ancora.Posicionar(w,h,m);
      fechar.Enabled=fechar.Visible=true;fechar.Bounds=new Rectangle(w-D(40),D(12),D(32),D(32));
      retomar.Visible=true;retomar.Principal=true;
      retomar.Bounds=new Rectangle(w-D(140),D(11),D(96),D(34));
      if(pendente){
        cancelar.Visible=true;
        cancelar.Bounds=new Rectangle(retomar.Left-D(102),D(11),D(96),D(34));
      }
      using(var p=Visual.Round(0,0,w,h,D(12)))Region=new Region(p);
      Invalidate(true);
    }
    int Medir(TextBoxBase campo,int largura){
      return TextRenderer.MeasureText(campo.Text,campo.Font,new Size(Math.Max(20,largura-D(5)),999999),
        Visual.Flags|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl).Height+D(8);
    }
    void Dimensionar(TextBox campo,Rectangle local,int medido){
      campo.ScrollBars=medido>local.Height?ScrollBars.Vertical:ScrollBars.None;
      campo.Bounds=local;
      // O TextBox também quebra URLs extensas sem espaços.
      if(campo.ScrollBars==ScrollBars.None&&campo.TextLength!=0&&
         (campo.GetLineFromCharIndex(campo.TextLength-1)+1)*corpo.Height>local.Height)
        campo.ScrollBars=ScrollBars.Vertical;
    }
    void Navegacao(int w,int margem,bool comparar){
      int lado=D(36),y=(cabecalho-lado)/2;
      fechar.Bounds=new Rectangle(w-margem+D(5)-lado,y,lado,lado);
      recolher.Visible=true;recolher.Bounds=new Rectangle(fechar.Left-lado,y,lado,lado);
      proxima.Bounds=new Rectangle(recolher.Left-D(8)-lado,y,lado,lado);
      contador=new Rectangle(proxima.Left-D(58),y,D(58),lado);
      anterior.Bounds=new Rectangle(contador.Left-lado,y,lado,lado);
      anterior.Visible=proxima.Visible=comparar;
      anterior.Enabled=proxima.Enabled=!pendente;
      string posicao=(lista.Atual+1)+" de "+lista.Textos.Count;
      anterior.AccessibleDescription=proxima.AccessibleDescription="Versão "+posicao;
    }
    void Ajustes(int margem,int largura,int altura,int intervalo,bool visivel){
      int topo=topoAcoes+intervalo;
      // Cada tom reserva espaço para o sinal de seleção, mesmo quando inativo.
      int x=margem,livre=largura-3*intervalo,total=0;
      var larguras=new int[4];
      for(int i=0;i<tons.Length;i++){
        larguras[i]=TextRenderer.MeasureText(tons[i].Text,acao,Size.Empty,Visual.Flags|TextFormatFlags.SingleLine).Width+D(24);
        total+=larguras[i];
      }
      for(int i=0;i<tons.Length;i++){
        var botao=tons[i];botao.Visible=visivel;
        botao.Marcada=(lista.Atual==0?lista.TomInicial:lista.Rotulos[lista.Atual])==estilos[i];
        int w=i==3?largura+margem-x:larguras[i]+(livre-total)/4;
        botao.AccessibleDescription=botao.Marcada?"Tom atual":null;
        botao.Bounds=new Rectangle(x,topo,w,altura);
        botao.Font=livre<total?pequena:acao;
        x+=w+intervalo;
      }
      if(visivel){
        int y=topo+altura+intervalo;
        corrigir.Bounds=new Rectangle(margem,y,D(150),altura);
        copiarOriginal.Bounds=new Rectangle(corrigir.Right+intervalo,y,D(150),altura);
      }
    }
    void Rodape(int margem,int largura,int altura,int intervalo,int fim,bool ajustes){
      bool ajustar=!lista.Correcao&&!pendente&&!Comparando;
      bool verificar=Reversivel&&!pendente&&!corrigido;
      bool original=!String.IsNullOrEmpty(lista.Original);
      expandir.Visible=ajustar;
      expandir.AccessibleDescription=aberto?"Ocultar tons e ações do original":"Mostrar tons e ações do original";
      conferir.Visible=verificar;
      conferir.Text=conferir.AccessibleName=Comparando?"Ocultar conferência":"Conferir em português";
      conferir.AccessibleDescription=Comparando?null:"Traduz a versão selecionada de volta para o português.";
      corrigir.Visible=corrigido||ajustes&&original;
      corrigir.Text=corrigir.AccessibleName=corrigido?"Ocultar correção":"Corrigir original";
      corrigir.AccessibleDescription=corrigido?null:"Mostra uma correção do original sem alterar o campo.";
      copiarOriginal.Visible=Parcial||original&&(ajustes||lista.Correcao);
      copiarCorrecao.Visible=corrigido;
      copiar.Enabled=copiar.Visible=!pendente;
      cancelar.Visible=pendente;
      if(pendente)cancelar.Bounds=new Rectangle(margem+largura-D(112),topoAcoes+intervalo,D(112),altura);
      Ajustes(margem,largura,altura,intervalo,ajustes);
      int x=margem,metade=(largura-intervalo)/2;
      if(corrigido){
        int terco=(largura-2*intervalo)/3;
        corrigir.Bounds=new Rectangle(x,fim,terco,altura);
        copiarCorrecao.Bounds=new Rectangle(corrigir.Right+intervalo,fim,terco,altura);
        x=copiarCorrecao.Right+intervalo;
      }else if(Parcial||lista.Correcao&&original){
        copiarOriginal.Bounds=new Rectangle(x,fim,metade,altura);
        x=copiarOriginal.Right+intervalo;
      }else{
        if(ajustar){
          expandir.Bounds=new Rectangle(x,fim,D(106),altura);
          x=expandir.Right+intervalo;
        }
        if(verificar){
          conferir.Bounds=new Rectangle(x,fim,ajustar?D(190):metade,altura);
          x=conferir.Right+intervalo;
        }
      }
      if(!verificar&&ajustar)x=margem+largura-D(132);
      copiar.Bounds=new Rectangle(x,fim,margem+largura-x,altura);
    }
    void Desenhar(){
      if(lista==null)return;
      SuspendLayout();
      try{
        AccessibleDescription=pendente?progresso:recado;
        if(Recolhida){Minimizar();return;}
        retomar.Visible=false;texto.Visible=fechar.Visible=true;
        bool compacto=area.Height<D(String.IsNullOrEmpty(recado)?390:480),comparar=lista.Textos.Count>1;
        bool amostra=comparar&&!Comparando,ajustes=aberto&&!pendente&&!Comparando;
        portugues.Visible=Comparando;
        int margem=D(compacto?8:16),w=Math.Min(D(488),area.Width-2*margem);
        int x=D(compacto?16:22),largura=w-2*x;
        int intervalo=D(compacto?6:8),altura=D(compacto?34:38);
        cabecalho=D(compacto?50:56);Navegacao(w,x,comparar);
        int linhas=ajustes?(String.IsNullOrEmpty(lista.Original)?2:3):1;
        int rodape=linhas*(altura+intervalo)+D(compacto?10:16);
        int extra=0;
        if(!String.IsNullOrEmpty(recado))
          extra=Math.Min(D(compacto?46:80),TextRenderer.MeasureText(recado,rotulo,new Size(largura,10000),
            Visual.Flags|TextFormatFlags.WordBreak).Height+intervalo);
        int espaco=D(compacto?8:14);
        int resumo=amostra?D(compacto?34:58)+intervalo:0;
        int y=cabecalho+D(compacto?2:4);
        int livre=area.Height-2*margem-y-rodape-extra-resumo-espaco;
        if(Comparando)livre=(livre-D(36))/2;
        int limite=Math.Min(livre,D(Comparando?184:280));
        int medido=Medir(texto,largura);
        texto.Bounds=new Rectangle(x,y,largura,Math.Min(limite,Math.Max(texto.Font.Height+D(8),medido)));
        // RichEdit e DrawText podem discordar na última palavra da linha.
        // Confira após definir a largura, inclusive em trechos sem espaços.
        if(texto.TextLength>0&&Conteudo[Conteudo.Length-1]!='\n'){
          int linhasReais=texto.GetLineFromCharIndex(texto.TextLength-1)+1;
          if(linhasReais==1)texto.Height=Math.Min(limite,texto.Font.Height+D(9));
          else if(linhasReais>1&&texto.Height<limite)
            texto.Height=Math.Min(limite,Math.Max(texto.Height,linhasReais*texto.Font.Height+D(8)));
        }
        y=texto.Bottom;
        comparacao.Visible=amostra;comparacao.Enabled=!pendente;
        if(amostra){
          int pos=lista.Atual==0?referencia:0;
          comparacao.Text=lista.Rotulos[pos];comparacao.Rotulo=Rotulo(pos);
          comparacao.Resumo=Campo.Normal(lista.Textos[pos]).Replace('\n',' ').Trim();
          comparacao.AccessibleName=comparacao.Rotulo+" · "+comparacao.Resumo;
          comparacao.AccessibleDescription="Abrir esta versão"+(realce?". Mudanças em destaque.":".");
          comparacao.Bounds=new Rectangle(x,y+intervalo,largura,resumo-intervalo);
          y=comparacao.Bottom;
        }
        if(Comparando){
          int necessario=Medir(portugues,largura);
          int ht=Math.Min(limite,Math.Max(corpo.Height+D(8),necessario));
          Dimensionar(portugues,new Rectangle(x,y+D(36),largura,ht),necessario);
          y=portugues.Bottom;
        }
        mensagem=new Rectangle(x,y+espaco/2,largura,extra);
        topoAcoes=y+espaco+extra;
        int h=topoAcoes+rodape;
        Rodape(x,largura,altura,intervalo,h-altura-D(compacto?10:16),ajustes);
        Bounds=ancora.Posicionar(w,h,margem);
        using(var p=Visual.Round(0,0,w,h,D(12)))Region=new Region(p);
      }finally{ResumeLayout(true);}
      Invalidate(true);
    }
    protected override void OnPaint(PaintEventArgs e){
      if(lista==null||cores==null)return;
      var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
      var flags=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
      using(var p=Visual.Round(.5f,.5f,Width-1,Height-1,D(12)))
      using(var pen=new Pen(cores.edge,escala)){
        g.DrawPath(pen,p);
        if(!Recolhida)g.DrawLine(pen,texto.Left,topoAcoes,texto.Right,topoAcoes);
      }
      if(Recolhida){
        Visual.Mark(g,D(13),(Height-D(26))/2,D(26));
        string label=pendente?(cancelando?"Cancelando…":"Aguarde…"):!String.IsNullOrEmpty(recado)?"Ver aviso":lista.Textos.Count==1?"1 versão":lista.Textos.Count+" versões";
        Visual.Label(g,label,acao,pendente||String.IsNullOrEmpty(recado)?cores.fg:cores.gold,new Rectangle(D(48),0,D(112),Height),flags);
        return;
      }
      Visual.Mark(g,texto.Left,(cabecalho-D(23))/2,D(23));
      int x=texto.Left+D(31),fim=anterior.Visible?anterior.Left:recolher.Left;
      string detalhe=lista.Correcao?"":lista.Atual==0?lista.TomInicial:Rotulo(lista.Atual);
      if(lista.Atual==0&&lista.Textos.Count>1&&!lista.OriginalMantido)detalhe=Rotulo(0);
      if(lista.OriginalMantido&&!Parcial)
        detalhe+=(detalhe==""?"":" · ")+"Original mantido";
      // EndEllipsis pertence só ao desenho. Na medição, a largura de
      // reticências pode substituir a largura real do idioma.
      var medir=Visual.Flags|TextFormatFlags.SingleLine;
      int idioma=TextRenderer.MeasureText(g,titulo,destino,Size.Empty,medir).Width;
      int restante=fim-x-idioma-D(8);
      string inline=" · "+detalhe;
      bool dividir=detalhe!=""&&TextRenderer.MeasureText(g,inline,pequena,Size.Empty,medir).Width>restante;
      int linha=D(20),meio=cabecalho/2;
      Visual.Label(g,titulo,destino,cores.fg,new Rectangle(x,meio-(dividir?linha:linha/2),fim-x,linha),flags);
      if(detalhe!="")
        Visual.Label(g,dividir?detalhe:inline,pequena,cores.sub,
          dividir?new Rectangle(x,meio,fim-x,linha):new Rectangle(x+idioma+D(3),meio-linha/2+D(1),restante,linha),flags);
      if(peloMenu&&(texto.Focused||portugues.Focused)){
        var foco=Rectangle.Inflate((texto.Focused?texto.Bounds:portugues.Bounds),D(5),D(3));
        using(var p=Visual.Round(foco.Left,foco.Top,foco.Width,foco.Height,D(5)))
        using(var pen=new Pen(cores.focus,2*escala))g.DrawPath(pen,p);
      }
      if(anterior.Visible)
        Visual.Label(g,(lista.Atual+1)+" de "+lista.Textos.Count,pequena,cores.sub,contador,flags|TextFormatFlags.HorizontalCenter);
      if(Comparando)
        Visual.Label(g,portugues.AccessibleName,pequena,cores.blue,
          new Rectangle(portugues.Left,portugues.Top-D(26),portugues.Width,D(22)),flags);
      if(!String.IsNullOrEmpty(recado))
        Visual.Label(g,recado,rotulo,cores.gold,mensagem,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
      if(pendente)Visual.Label(g,progresso,acao,cores.blue,
        new Rectangle(texto.Left,cancelar.Top,cancelar.Left-texto.Left-D(8),cancelar.Height),flags);
    }
    protected override void Dispose(bool disposing){
      if(disposing){
        vigia.Dispose();feedback.Dispose();
        foreach(var f in new[]{corpo,frase,rotulo,acao,pequena,destino})if(f!=null)f.Dispose();
      }
      base.Dispose(disposing);
    }
  }
}
