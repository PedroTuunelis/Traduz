using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Traduz {
  // A fonte e a direção dos trechos independem do idioma da interface.
  internal static class Escrita {
    internal static RightToLeft Direcao(string idioma){
      return idioma=="AR"?RightToLeft.Yes:RightToLeft.No;
    }
    internal static Font Fonte(string idioma,float tamanho){
      switch(idioma){
        case "AR":return Visual.Face(tamanho,false);
        case "HI":return new Font("Nirmala UI",tamanho,GraphicsUnit.Pixel);
        case "JA":return new Font("Yu Gothic UI",tamanho,GraphicsUnit.Pixel);
        case "ZH":return new Font("Microsoft YaHei UI",tamanho,GraphicsUnit.Pixel);
        case "KO":return new Font("Malgun Gothic",tamanho,GraphicsUnit.Pixel);
        default:return Visual.Editorial(tamanho);
      }
    }
    // A correção e o original não têm destino declarado. Esta indicação serve
    // somente para desenhá-los, sem alterar o conteúdo ou a rota da tradução.
    internal static string Original(string texto){
      bool ideogramas=false;
      foreach(char c in texto){
        if(!Char.IsLetter(c))continue;
        if(c>='\u3040'&&c<='\u30ff')return "JA";
        if(c>='\uac00'&&c<='\ud7af')return "KO";
        // Uma frase japonesa também pode começar com ideogramas chineses.
        if(c>='\u4e00'&&c<='\u9fff'){ideogramas=true;continue;}
        if(ideogramas)continue;
        if(c>='\u0600'&&c<='\u06ff')return "AR";
        if(c>='\u0900'&&c<='\u097f')return "HI";
        break;
      }
      return ideogramas?"ZH":null;
    }
  }
  // A tradução automática e os botões preservam o foco do editor.
  // A abertura pelo menu permite navegar pelo teclado.
  internal sealed class Leitura:Form {
    const int LarguraCurta=432, LarguraTexto=468, LarguraComparacao=508;
    const int BotaoAjustes=88, BotaoCopiar=99, Intervalo=6;
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    readonly Timer vigia=new Timer{Interval=55},feedback=new Timer{Interval=1600},movimento=new Timer{Interval=16};
    Acao animada,retornoCopia;
    bool copiado;
    int inicioMovimento;
    float fase=1f;
    readonly RichTextBox texto=new RichTextBox{DetectUrls=false,RichTextShortcutsEnabled=false,ScrollBars=RichTextBoxScrollBars.Vertical};
    readonly TextBox comparado=new TextBox();
    readonly Acao fechar,recolher,anterior,proxima,comparacao,copiar,copiarOriginal,expandir,cancelar,retomar,conferir;
    readonly Acao corrigir,copiarCorrecao;
    readonly Acao de,para,retraduzir,voltar;
    readonly string[] idiomas=Linguas.Codigos;
    readonly Acao[] opcoes;
    Acao seletor;
    string idiomaDe,idiomaPara;
    Previa previa;
    internal bool Recolhida{get;private set;}

    int recolheu;
    readonly Acao[] tons=new Acao[4];
    readonly string[] estilos={"Profissional","Informal","Direto","Alternativa"};
    internal event Action<string> Pedir;
    internal event Action<string,string> TraduzirPara;
    internal event Action Fechou,Interromper,Reversa,Corrigir;
    internal string Conteudo{get;private set;}
    internal bool Esperando{get{return pendente;}}
    Versoes lista;
    IntPtr origem;
    string titulo,recado,progresso,erroAtual,avisoComparacao;
    string EstadoPedido{get{return UI.F(progresso,Linguas.Texto(lista.Principal));}}
    Visual.Theme cores;
    float escala;
    Ancora ancora;
    Rectangle area,mensagem,contador;
    bool Parcial{get{return lista!=null&&lista.InsercaoParcial;}}
    bool Reversivel{get{return lista!=null&&!Parcial&&!lista.Correcao&&lista.Idioma!=lista.Principal&&
      Linguas.Valido(lista.Idioma)&&Linguas.Valido(lista.Principal);}}
    string EscritaOriginal(string valor){
      if(!lista.Correcao&&Linguas.Valido(lista.IdiomaOrigem))return lista.IdiomaOrigem;
      return !lista.Correcao&&lista.Idioma!=lista.Principal&&Linguas.Valido(lista.Idioma)?
        lista.Principal:Escrita.Original(valor);
    }
    bool Comparando{get{return Parcial||comparado.TextLength!=0;}}
    int topoAcoes,referencia,cabecalho,larguraLegenda,ultimaVersao;
    int MargemLuz{get{return seletor!=null?topoAcoes:Math.Max(1,topoAcoes-(Comparando?comparado.Bottom:texto.Bottom));}}
    bool centralizada,abaixo;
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
    Font corpo,frase,compacta,rotulo,acao,pequena,destino,detalhe,fonteComparada;
    string escrita;
    static bool Down(int k){return (GetAsyncKeyState(k)&0x8000)!=0;}
    internal static string Titulo(string idioma){
      return Linguas.Valido(idioma)?UI.F("Em {0}",Linguas.Texto(idioma)):UI.T("Tradução");
    }
    protected override bool ShowWithoutActivation{get{return !peloMenu;}}
    protected override void SetVisibleCore(bool value){
      base.SetVisibleCore(value);
      // A quebra de linha definitiva do RichEdit só fica disponível quando
      // a janela aparece. Reavalie frases curtas que parecem ocupar duas linhas.
      if(value&&Visible&&lista!=null&&!Recolhida&&centralizada&&texto.TextLength>0&&texto.Height>texto.Font.Height+D(10)){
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
      Text=UI.T("Traduz · Versões");FormBorderStyle=FormBorderStyle.None;
      ShowInTaskbar=false;TopMost=true;AutoScaleMode=AutoScaleMode.None;
      StartPosition=FormStartPosition.Manual;DoubleBuffered=true;KeyPreview=true;
      foreach(var caixa in new TextBoxBase[]{texto,comparado}){
        caixa.Multiline=true;caixa.WordWrap=true;caixa.ReadOnly=true;
        caixa.BorderStyle=BorderStyle.None;caixa.MaxLength=0;
        caixa.TabStop=true;caixa.TabIndex=Controls.Count;Controls.Add(caixa);
        caixa.GotFocus+=(s,e)=>Invalidate();caixa.LostFocus+=(s,e)=>Invalidate();
      }
      comparado.Visible=false;
      fechar=Novo("Fechar",Limpar,1);
      recolher=Novo("Recolher",Recolher,5);
      anterior=Novo("Anterior",()=>Escolher((lista.Atual+lista.Textos.Count-1)%lista.Textos.Count),2);
      proxima=Novo("Próxima",()=>Escolher((lista.Atual+1)%lista.Textos.Count),3);
      comparacao=Novo("",()=>Escolher(lista.Atual==0?referencia:0),4);
      expandir=Novo("Ajustes",()=>{
        var ponto=new Point(Left+expandir.Left,Top+expandir.Top);
        bool teclado=peloMenu&&ContainsFocus;
        aberto=!aberto;Desenhar(ponto);
        if(teclado){if(aberto)tons[0].Focus();else expandir.Focus();}
      },0);
      for(int i=0;i<4;i++){
        int n=i;tons[i]=Novo(i==3?"Outra versão":estilos[i],()=>{
          if(!pendente&&Pedir!=null)Pedir(estilos[n]);
        },0);
      }
      conferir=Novo("Conferir",()=>{
        if(!Reversivel||pendente)return;
        if(Comparando){Atualizar();return;}
        if(Reversa!=null)Reversa();
      },0);
      corrigir=Novo("Corrigir original",()=>{
        if(corrigido)Atualizar();
        else if(!pendente&&Corrigir!=null)Corrigir();
      },0);
      copiarOriginal=Novo("Copiar original",()=>Copiar(copiarOriginal,Campo.Normal(lista.Original??"").Replace("\n","\r\n")),0);
      copiarCorrecao=Novo("Copiar correção",()=>Copiar(copiarCorrecao,comparado.Text),0);
      copiar=Novo("Copiar",()=>Copiar(copiar,Conteudo),0);
      copiar.AccessibleDescription=UI.T("Copia a versão selecionada.");
      copiar.Principal=true;
      recolher.TabIndex=99;fechar.TabIndex=100;
      cancelar=Novo("Cancelar",Cancelar,0);
      retomar=Novo("Retomar",Retomar,0);
      de=Novo("Idioma de origem",()=>AbrirIdiomas(de),0);
      para=Novo("Idioma de destino",()=>AbrirIdiomas(para),0);
      retraduzir=Novo("Traduzir novamente",()=>{
        if(!pendente&&idiomaDe!=idiomaPara&&TraduzirPara!=null)TraduzirPara(idiomaDe,idiomaPara);
      },0);
      voltar=Novo("Cancelar",()=>FecharIdiomas(null,false),0);
      opcoes=new Acao[idiomas.Length+1];
      for(int i=0;i<opcoes.Length;i++){
        string codigo=i==0?null:idiomas[i-1];
        opcoes[i]=Novo("",()=>FecharIdiomas(codigo,true),0);
        opcoes[i].TabIndex=30+i;
      }
      voltar.TabIndex=50;
      // O painel aberto pelo menu acompanha a ordem de leitura. No automático
      // nenhum botão precisa ativar a janela nem tirar o foco do editor.
      Ordenar(false);
      Deactivate+=(s,e)=>Recolher();
      feedback.Tick+=(s,e)=>{
        var botao=copiado?retornoCopia:null;
        RestaurarBotoes();
        Animar(botao);
      };
      movimento.Tick+=(s,e)=>{
        float falta=1-Math.Min(1f,unchecked((uint)(Environment.TickCount-inicioMovimento))/160f);
        fase=1-falta*falta*falta;
        if(animada!=null)animada.Invalidate();
        if(falta<=0||animada==null||!animada.Visible){movimento.Stop();animada=null;}
      };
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
    void Ordenar(bool ajustesAbaixo){
      int ordem=2;
      var botoes=ajustesAbaixo
        ?new[]{anterior,proxima,comparacao,expandir,conferir,copiar,tons[0],tons[1],tons[2],tons[3],
               corrigir,copiarOriginal,de,para,retraduzir,copiarCorrecao,cancelar,retomar}
        :new[]{anterior,proxima,comparacao,tons[0],tons[1],tons[2],tons[3],
               corrigir,copiarOriginal,de,para,retraduzir,copiarCorrecao,expandir,conferir,copiar,cancelar,retomar};
      foreach(var botao in botoes)botao.TabIndex=ordem++;
    }
    // Só mantém o relógio de pintura durante o traço de seleção ou de cópia.
    void Animar(Acao botao){
      movimento.Stop();
      var antes=animada;animada=null;
      if(antes!=null)antes.Invalidate();
      if(botao==null||!botao.Visible||!Visual.Movimento||SystemInformation.HighContrast)return;
      animada=botao;fase=0;inicioMovimento=Environment.TickCount;
      movimento.Start();botao.Invalidate();
    }
    void Escape(){
      escSolto=false;
      if(seletor!=null){FecharIdiomas(null,false);return;}
      if(pendente)Cancelar();else Limpar();
    }
    void Cancelar(){
      if(!pendente||cancelando||Interromper==null)return;
      cancelando=true;cancelar.Enabled=false;progresso="Cancelando…";
      AccessibleDescription=EstadoPedido;Invalidate();Interromper();
    }
    internal void Recolher(){
      if(Recolhida||lista==null||!Visible)return;
      seletor=null;Recolhida=true;recolheu=Environment.TickCount;vigia.Interval=180;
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
      var a=new Acao(this,tipo){Chave=nome,TabStop=true,TabIndex=Controls.Count};
      a.Traduzir();
      a.Click+=(s,e)=>{if(lista!=null&&a.Visible&&a.Enabled)click();};
      Controls.Add(a);return a;
    }
    sealed class Acao:Button {
      internal readonly int Tipo;
      internal bool Principal,Marcada;
      internal string Resumo,Rotulo,Chave;
      internal void Traduzir(){AccessibleName=Text=UI.T(Chave);}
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
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        bool tela=Tipo!=0&&!pai.Recolhida;
        if(tela)Visual.Cena(g,new Rectangle(-Left,-Top,pai.ClientSize.Width,pai.topoAcoes),t,pai.escala,pai.MargemLuz);
        else g.Clear(t.bg);

        bool alto=SystemInformation.HighContrast,aceso=Enabled&&(dentro||pressionado);
        int indice=Array.IndexOf(pai.tons,this);
        bool tom=indice>=0&&indice<3;
        bool secundario=tom&&!Marcada||this==pai.conferir||pai.aberto&&!pai.Comparando&&
          (this==pai.corrigir||this==pai.copiarOriginal);
        Color fg=tela?t.ink:secundario?t.sub:t.fg;
        Color bg=tela?t.screenHover:t.hover;
        if(Principal&&Enabled){
          fg=t.onMint;bg=aceso?Visual.Mix(t.mint,t.onMint,.1f):t.mint;
        }else if(!Enabled)fg=tela?t.muted:t.sub;
        if(alto){
          bool sel=Enabled&&(aceso||Principal||Marcada);
          bg=sel?SystemColors.Highlight:SystemColors.Menu;
          fg=!Enabled?SystemColors.GrayText:sel?SystemColors.HighlightText:SystemColors.MenuText;
        }
        bool idioma=this==pai.de||this==pai.para||this==pai.retraduzir;
        if(idioma&&!aceso&&!alto)bg=Visual.Mix(t.bg,t.tint,pai.animada==this?1-pai.fase:0);
        if(Principal||aceso||alto||idioma)
          Visual.Botao(g,ClientRectangle,bg,alto?fg:idioma?t.edge:Color.Transparent,pai.escala,pressionado,Principal);
        if(Tipo==4)Amostra(g,t,fg,alto);
        else if(Tipo!=0)Janela(g,fg);
        else{
          float fase=pai.animada==this?pai.fase:1;
          if(indice==3){
            int m=pai.D(6);
            using(var linha=new Pen(t.edge,pai.escala))g.DrawLine(linha,0,m,0,Height-m);
          }
          Legenda(g,fg,fase);
          if(Marcada){
            float w=Width*.66f,y=Height-pai.D(2);
            using(var linha=new Pen(alto?fg:t.blue,Math.Max(2,2*pai.escala)))
              g.DrawLine(linha,Width*.17f,y,Width*.17f+w*fase,y);
          }
        }
        if(Focused&&pai.peloMenu){
          if(Principal){
            int m=pai.D(4);
            using(var p=Visual.Round(m,m,Width-2*m,Height-2*m,(Height-2*m)*.5f))
            using(var caneta=new Pen(fg,2*pai.escala))g.DrawPath(caneta,p);
          }else Visual.Foco(g,ClientRectangle,alto?fg:tela?t.signal:t.focus,pai.escala);
        }
      }
      void Janela(Graphics g,Color fg){
        float x=Width*.5f,y=Height*.5f,r=4.6f*pai.escala;
        using(var pen=Visual.Stroke(fg,1.5f*pai.escala)){
          if(Tipo==1){g.DrawLine(pen,x-r,y-r,x+r,y+r);g.DrawLine(pen,x-r,y+r,x+r,y-r);}
          else if(Tipo==5)g.DrawLine(pen,x-r*1.12f,y+r*.5f,x+r*1.12f,y+r*.5f);
          else Seta(g,pen,x,y,Tipo==2?-r:r);
        }
      }
      static void Seta(Graphics g,Pen pen,float x,float y,float r){
        g.DrawLines(pen,new[]{new PointF(x-r*.45f,y-r),new PointF(x+r*.55f,y),new PointF(x-r*.45f,y+r)});
      }
      // A referência inteira é um único botão. O leitor de tela recebe também
      // o tom inicial e a íntegra do trecho, ainda que a prévia não caiba.
      void Amostra(Graphics g,Visual.Theme t,Color fg,bool alto){
        int m=pai.D(7),largura=Width-2*m;
        var flags=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
        using(var linha=new Pen(t.line,pai.escala))g.DrawLine(linha,m,0,Width-m,0);
        int titulo=Math.Min(largura/3,TextRenderer.MeasureText(g,Text,pai.pequena,Size.Empty,Visual.Flags|TextFormatFlags.SingleLine).Width+pai.D(2));
        Visual.Label(g,Text,pai.pequena,alto||!Enabled?fg:t.signal,new Rectangle(m,0,titulo,Height),flags);
        int x=m+titulo+pai.D(12);
        if(pai.texto.RightToLeft==RightToLeft.Yes)flags|=TextFormatFlags.RightToLeft|TextFormatFlags.Right;
        Visual.Label(g,Resumo,pai.rotulo,alto?fg:t.muted,new Rectangle(x,0,Width-m-x-pai.D(26),Height),flags);
        using(var pen=Visual.Stroke(alto?fg:t.muted,1.5f*pai.escala))
          Seta(g,pen,Width-m-pai.D(dentro?6:8),Height*.5f,4.5f*pai.escala);
      }
      void Legenda(Graphics g,Color fg,float fase){
        bool confirmado=this==pai.retornoCopia&&pai.copiado,seta=this==pai.expandir||this==pai.de||this==pai.para;
        bool outra=this==pai.tons[3],lapis=this==pai.corrigir&&!pai.corrigido;
        bool folhas=this!=pai.retornoCopia&&(this==pai.copiar||this==pai.copiarOriginal||this==pai.copiarCorrecao);
        var area=ClientRectangle;
        if(outra){area.X+=pai.D(9);area.Width-=pai.D(9);}
        var f=Font;
        int w=TextRenderer.MeasureText(g,Text,f,Size.Empty,Visual.Flags|TextFormatFlags.SingleLine).Width;
        if(w>area.Width-pai.D(6)){
          f=pai.pequena;
          w=TextRenderer.MeasureText(g,Text,f,Size.Empty,Visual.Flags|TextFormatFlags.SingleLine).Width;
        }
        if(pressionado)area.Y+=pai.D(1);
        int icone=pai.D(seta?21:24);
        if((seta||outra||lapis||folhas||confirmado)&&w+icone<=area.Width-pai.D(5)){
          float x=area.X+(area.Width-w-icone)*.5f,y=area.Y+Height*.5f;
          if(seta){x+=w+pai.D(8);area.Width-=icone;}
          else{area.X+=icone;area.Width-=icone;}
          var estado=g.Save();
          g.TranslateTransform(x,y);g.ScaleTransform(pai.escala,pai.escala);
          using(var pen=Visual.Stroke(fg,confirmado?2f:1.55f)){
            if(seta){
              float d=this==pai.expandir&&pai.aberto?1.9f:-1.9f;
              g.DrawLines(pen,new[]{new PointF(2,d),new PointF(6,-d),new PointF(10,d)});
            }else if(confirmado){
              float a=Math.Min(1,fase*3),b=Math.Max(0,(fase-.333f)*1.5f);
              g.DrawLine(pen,2.5f,.5f,2.5f+4*a,.5f+4*a);
              if(b>0)g.DrawLine(pen,6.5f,4.5f,6.5f+8*b,4.5f-8.5f*b);
            }else if(outra){
              g.DrawArc(pen,2,-6.5f,13,13,30,313);
              g.DrawLines(pen,new[]{new PointF(10.5f,-1.8f),new PointF(15,-1.8f),new PointF(15,-6.3f)});
            }else if(lapis){
              g.DrawPolygon(pen,new[]{new PointF(2,6),new PointF(3,2),new PointF(12,-7),new PointF(15,-4),new PointF(6,5)});
              g.DrawLine(pen,10,-5,13,-2);
            }else{
              // As folhas voltam a se sobrepor quando a confirmação termina.
              float dx=2.5f*(1-fase);
              using(var marco=Visual.Round(6+dx,-3,9,10,1.8f))g.DrawPath(pen,marco);
              g.DrawLines(pen,new[]{new PointF(3.5f,3),new PointF(2.5f,2),new PointF(2.5f,-5.5f),
                new PointF(4,-7),new PointF(10,-7),new PointF(11,-6)});
            }
          }
          g.Restore(estado);
        }
        Visual.Label(g,Text,f,fg,area,TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.HorizontalCenter);
      }
    }
    void TraduzirCopia(){
      copiar.Chave=Parcial||corrigido?(lista.Correcao?"Copiar correção":"Copiar tradução"):"Copiar";
      copiar.Traduzir();copiarOriginal.Traduzir();copiarCorrecao.Traduzir();
      if(retornoCopia!=null){
        retornoCopia.Text=copiado?UI.T("Copiado"):UI.T("Tente de novo");
        retornoCopia.AccessibleName+=" · "+retornoCopia.Text;
      }
    }
    void RestaurarBotoes(){
      feedback.Stop();Animar(null);retornoCopia=null;TraduzirCopia();
    }
    void Copiar(Acao botao,string trecho){
      if(String.IsNullOrEmpty(trecho))return;
      RestaurarBotoes();
      try{
        Clipboard.SetText(trecho,TextDataFormat.UnicodeText);
        copiado=true;
      }catch(ExternalException){copiado=false;}
      retornoCopia=botao;TraduzirCopia();feedback.Start();
      if(copiado)Animar(botao);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
      if(key==Keys.Escape){if(escSolto)Escape();return true;}
      if(seletor!=null){
        int passo=key==Keys.Up?-3:key==Keys.Down?3:key==Keys.Left?-1:key==Keys.Right?1:0;
        int i=Array.IndexOf(opcoes,ActiveControl as Acao);
        if(passo!=0&&i>=0){
          for(int k=i+passo;k>=0&&k<opcoes.Length;k+=passo)
            if(opcoes[k].CanSelect){opcoes[k].Focus();break;}
          return true;
        }
      }
      if(lista!=null&&!Recolhida&&(key==(Keys.Control|Keys.C)||key==(Keys.Control|Keys.Insert))){
        // Preserve a seleção e copie só texto simples, inclusive no RichEdit.
        TextBoxBase campo=texto.Focused?(TextBoxBase)texto:comparado.Focused?comparado:null;
        if(campo!=null){
          var botao=campo==texto?copiar:corrigido?copiarCorrecao:Parcial?copiarOriginal:copiar;
          string valor=campo.SelectionLength>0?campo.SelectedText:campo.Text;
          Copiar(botao,Campo.Normal(valor).Replace("\n","\r\n"));return true;
        }
      }
      return base.ProcessCmdKey(ref msg,key);
    }
    // A primeira resposta ainda não passou pelas verificações finais. Ela não
    // entra em Versoes, no RichEdit nem no conteúdo que os botões podem copiar.
    internal void Progresso(string texto){
      if(String.IsNullOrWhiteSpace(texto)){LimparProgresso();return;}
      if(previa==null)previa=new Previa(Ancora.Capturar());
      previa.Atualizar(texto);
    }
    internal void LimparProgresso(){
      if(previa==null)return;
      previa.Dispose();previa=null;
    }
    sealed class Previa:Form {
      readonly Visual.Theme cores=Visual.Theme.Current();
      readonly float escala;
      readonly Font rotulo;
      Font corpo;
      string trecho,idioma;
      int D(int x){return (int)Math.Round(x*escala);}
      internal Previa(Ancora local){
        ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
        AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
        DoubleBuffered=true;Opacity=.996;SetStyle(ControlStyles.Selectable,false);
        var a=local.Area;
        escala=Math.Min(Visual.Zoom(a.Location),Math.Min(a.Width/420f,a.Height/360f));
        rotulo=Visual.Face(D(14),true);
        // Reserve as duas bordas para que o aviso de cancelamento continue
        // à vista, inclusive se estiver no canto superior do monitor.
        local.Area.Inflate(0,-D(108));
        int margem=D(14),w=Math.Min(D(LarguraCurta),local.Area.Width-2*margem);
        int h=Math.Min(D(116),local.Area.Height-2*margem);
        Bounds=local.Posicionar(w,h,margem);
        using(var p=Visual.Round(0,0,w,h,D(14)))Region=new Region(p);
      }
      protected override bool ShowWithoutActivation{get{return true;}}
      protected override CreateParams CreateParams{
        get{var p=base.CreateParams;p.ExStyle|=0x080000A8;return p;}
      }
      protected override void WndProc(ref Message m){
        if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
        base.WndProc(ref m);
      }
      internal void Atualizar(string valor){
        if(trecho==valor)return;
        trecho=valor;
        string atual=Escrita.Original(valor);
        if(corpo==null||atual!=idioma){
          if(corpo!=null)corpo.Dispose();
          idioma=atual;corpo=Escrita.Fonte(idioma,D(18));
        }
        if(!Visible)Show();
        Invalidate();
      }
      protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        Visual.Cena(g,ClientRectangle,cores,escala);
        int x=D(24),w=Width-2*x;
        Visual.Label(g,UI.T("Traduzindo…"),rotulo,cores.signal,new Rectangle(x,D(12),w,D(22)),TextFormatFlags.SingleLine);
        var flags=Visual.Flags|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|TextFormatFlags.TextBoxControl;
        if(Escrita.Direcao(idioma)==RightToLeft.Yes)flags|=TextFormatFlags.RightToLeft|TextFormatFlags.Right;
        TextRenderer.DrawText(g,trecho,corpo,new Rectangle(x,D(41),w,Height-D(53)),cores.ink,flags);
      }
      protected override void Dispose(bool disposing){
        if(disposing){trecho=null;rotulo.Dispose();if(corpo!=null)corpo.Dispose();}
        base.Dispose(disposing);
      }
    }
    internal void Limpar(){
      LimparProgresso();seletor=null;
      if(lista==null)return;
      Recolhida=false;Cancelar();vigia.Stop();feedback.Stop();Animar(null);
      lista=null;Conteudo=null;pendente=corrigido=false;recado=progresso=erroAtual=avisoComparacao=null;retornoCopia=null;
      Hide();texto.Clear();texto.ClearUndo();comparado.Clear();comparado.ClearUndo();
      AccessibleDescription=texto.AccessibleName=texto.AccessibleDescription=null;
      comparado.AccessibleName=comparado.AccessibleDescription=null;
      comparacao.Resumo=comparacao.Rotulo=null;comparacao.AccessibleName="";comparacao.Text="";
      if(Fechou!=null)Fechou();
    }
    internal void Mostrar(Versoes dados,bool ajustes,bool proteger){
      LimparProgresso();
      // A conta já foi conferida em Reabrir. Retome a comparação em andamento
      // sem reconstruir os campos nem reutilizá-la para outra versão.
      if(ajustes&&!proteger&&Visible&&lista==dados&&ultimaVersao==dados.Atual&&Comparando&&!Parcial&&!pendente){
        veioDoAviso=false;ultimaAcao=null;Focar();return;
      }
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
      seletor=null;
      idiomaDe=Linguas.Valido(dados.IdiomaOrigem)&&dados.IdiomaOrigem!=dados.Idioma?dados.IdiomaOrigem:null;
      idiomaPara=dados.Idioma;
      lista=dados;area=a;aberto=ajustes&&!dados.Correcao&&!Parcial;
      referencia=1;ultimaVersao=dados.Atual;abaixo=false;
      int k=0;
      foreach(var tom in new[]{"Profissional","Informal","Direto","Natural"}){
        if(tom==dados.TomInicial||k==3)continue;
        estilos[k]=tons[k].Chave=tom;tons[k].Traduzir();k++;
      }
      ancora=local??new Ancora{Area=a};
      // O Windows pode limitar o tamanho da janela antes do fim da área de trabalho.
      // Dimensione o conteúdo para o mesmo limite e preserve a âncora no monitor.
      var maximo=SystemInformation.MaxWindowTrackSize;
      area.Width=Math.Min(a.Width,maximo.Width);area.Height=Math.Min(a.Height,maximo.Height);
      zoom=Math.Min(zoom,Math.Min(area.Width/540f,area.Height/340f));
      string idioma=dados.Correcao?Escrita.Original(dados.Selecionada):dados.Idioma;
      var direcao=Escrita.Direcao(idioma);
      if(texto.RightToLeft!=direcao){
        // A troca de direção recria o RichEdit. Não restaure o RTF da frase anterior.
        texto.Clear();texto.ClearUndo();texto.RightToLeft=direcao;
      }
      if(corpo==null||escala!=zoom||idioma!=escrita){
        escrita=idioma;
        escala=zoom;
        var antigas=new[]{corpo,frase,compacta,rotulo,acao,pequena,destino,detalhe};
        corpo=Escrita.Fonte(idioma,D(17));frase=Escrita.Fonte(idioma,D(22));compacta=Escrita.Fonte(idioma,D(20));
        destino=Visual.Titulo(D(15));rotulo=Visual.Face(D(14),false);detalhe=Visual.Face(D(13),false);
        acao=Visual.Face(D(14),true);pequena=Visual.Face(D(13),true);
        // O WinForms pode reter a instância antiga se dois fatores de escala
        // arredondarem para o mesmo tamanho. Solte-a antes de liberar as fontes.
        foreach(Control c in Controls){
          if(antigas[0]!=null)c.ResetFont();
          c.Font=c==texto||c==comparado?corpo:acao;
        }
        foreach(var f in antigas)if(f!=null)f.Dispose();
      }
      cores=Visual.Theme.Current();BackColor=cores.bg;
      comparado.BackColor=texto.BackColor=cores.screen;
      comparado.ForeColor=cores.muted;texto.ForeColor=cores.ink;
      Atualizar();
    }
    internal void Esperar(string rotuloProgresso){
      seletor=null;
      pendente=true;cancelando=false;cancelar.Enabled=true;
      progresso=rotuloProgresso;recado=null;Desenhar();
    }
    string Rotulo(int pos){
      return lista.Rotulo(pos)+(pos==0&&!lista.Correcao?" · "+UI.T(lista.TomInicial):"");
    }
    // Nenhum campo de leitura é preenchido de novo ao mudar o idioma.
    internal void AtualizarIdioma(){
      Text=UI.T("Traduz · Versões");
      foreach(Control c in Controls){
        var botao=c as Acao;
        if(botao!=null&&botao!=comparacao)botao.Traduzir();
      }
      copiar.AccessibleDescription=UI.T("Copia a versão selecionada.");
      TraduzirCopia();
      Desenhar();
    }
    void TraduzirMensagens(){
      titulo=lista.Correcao?UI.T("Correção"):Titulo(lista.Idioma);
      texto.AccessibleName=titulo+" · "+Rotulo(lista.Atual)+(lista.OriginalMantido&&!Parcial?" · "+UI.T("Original mantido"):"");
      string aviso=String.IsNullOrEmpty(lista.Aviso)?null:UI.T(lista.Aviso);
      texto.AccessibleDescription=aviso;
      if(Comparando&&!Parcial){
        comparado.AccessibleName=corrigido?UI.T("Original corrigido"):UI.F("Conferência em {0}",Linguas.Texto(lista.Principal));
        recado=aviso==null?null:UI.F("Tradução · {0}",aviso);
        string motivo=String.IsNullOrEmpty(avisoComparacao)?null:UI.T(avisoComparacao);
        comparado.AccessibleDescription=motivo;
        if(motivo!=null)recado=(recado==null?"":recado+"\r\n")+
          (corrigido?UI.F("Correção · {0}",motivo):UI.F("Conferência · {0}",motivo));
      }else{
        recado=erroAtual==null?aviso:UI.T(erroAtual);
        if(Parcial){
          comparado.AccessibleName=UI.T("Original");
          if(String.IsNullOrEmpty(recado))recado=UI.T("Inserção parcial. Compare os textos antes de enviar.");
        }
      }
      if(pendente)recado=null;
      AccessibleDescription=pendente?EstadoPedido:recado;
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
      var destaque=cores.highlight;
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
    internal void Atualizar(string erro=null){
      pendente=corrigido=false;progresso=null;
      comparado.Clear();comparado.ClearUndo();
      comparado.AccessibleName=comparado.AccessibleDescription=null;
      if(lista==null)return;
      erroAtual=erro;avisoComparacao=null;
      if(Parcial)CompararTexto(lista.Original,EscritaOriginal(lista.Original));
      RestaurarBotoes();
      var atual=Campo.Normal(lista.Selecionada);
      Conteudo=atual.Replace("\n","\r\n");
      Compor(atual);
      // Ocultar uma conferência não requer um novo EM_STREAMIN no mesmo controle.
      if(Campo.Normal(texto.Text)!=atual)texto.Text=atual;
      texto.SelectAll();texto.SelectionBackColor=Color.Empty;
      texto.SelectionAlignment=centralizada?HorizontalAlignment.Center:
        texto.RightToLeft==RightToLeft.Yes?HorizontalAlignment.Right:HorizontalAlignment.Left;
      if(lista.Atual!=0)referencia=lista.Atual;
      realce=lista.Textos.Count>1&&!Parcial&&Realcar(lista.Textos[lista.Atual==0?referencia:0],atual);
      texto.Select(0,0);texto.ScrollToCaret();texto.ClearUndo();
      Desenhar();
      if(ultimaVersao!=lista.Atual){
        foreach(var tom in tons)if(tom.Marcada)Animar(tom);
        ultimaVersao=lista.Atual;
      }
    }
    internal void MostrarReversa(string resultado,string motivo=null){
      if(!Reversivel)return;
      SegundoTexto(resultado,motivo,false);
    }
    internal void MostrarCorrecao(string resultado,string motivo=null){
      if(lista==null||Parcial||lista.Correcao)return;
      SegundoTexto(resultado,motivo,true);
    }
    void SegundoTexto(string resultado,string motivo,bool correcao){
      if(String.IsNullOrWhiteSpace(resultado)){
        Atualizar(correcao?"Não consegui corrigir o original.":"Não consegui conferir esta versão.");return;
      }
      pendente=false;progresso=null;corrigido=correcao;
      avisoComparacao=motivo;erroAtual=null;
      CompararTexto(resultado,correcao?EscritaOriginal(resultado):lista.Principal);
      RestaurarBotoes();
      Desenhar();
    }
    void CompararTexto(string valor,string idioma){
      comparado.RightToLeft=Escrita.Direcao(idioma);
      comparado.ResetFont();
      if(fonteComparada!=null)fonteComparada.Dispose();
      comparado.Font=fonteComparada=Escrita.Fonte(idioma,D(17));
      comparado.Text=Campo.Normal(valor).Replace("\n","\r\n");
      comparado.Select(0,0);comparado.ClearUndo();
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
    // Meça com a fonte final e a largura do monitor. Para legendas curtas,
    // procure a coluna mais estreita que mantém o número de linhas. O texto
    // selecionável permanece intacto, inclusive os parágrafos do original.
    static Size Medida(string valor,Font fonte,int largura){
      return TextRenderer.MeasureText(valor,fonte,new Size(Math.Max(20,largura),999999),
        Visual.Flags|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl);
    }
    void Compor(string valor){
      int maximo=Math.Min(D(LarguraTexto),area.Width-D(32))-D(44);
      centralizada=false;larguraLegenda=0;
      if(valor.Length<=384){
        foreach(var fonte in new[]{frase,compacta}){
          if(fonte==frase&&area.Height<D(456))continue;
          var bloco=Medida(valor,fonte,maximo);
          if(bloco.Width>maximo||bloco.Height>fonte.Height*3)continue;
          centralizada=true;texto.Font=fonte;
          int a=maximo/2,b=maximo;
          if(bloco.Height>fonte.Height&&valor.IndexOf('\n')<0){
            while(b-a>Math.Max(1,D(3))){
              int metade=(a+b)/2;
              var tentativa=Medida(valor,fonte,metade);
              if(tentativa.Width<=metade&&tentativa.Height<=bloco.Height)b=metade;else a=metade;
            }
          }
          larguraLegenda=Math.Min(maximo,(bloco.Height<=fonte.Height?bloco.Width:b)+D(15));
          return;
        }
      }
      texto.Font=corpo;
    }
    int Medir(TextBoxBase campo,int largura){
      return Medida(campo.Text,campo.Font,largura-D(5)).Height+D(8);
    }
    void Dimensionar(TextBox campo,Rectangle local,int medido){
      campo.ScrollBars=medido>local.Height?ScrollBars.Vertical:ScrollBars.None;
      campo.Bounds=local;
      // O TextBox também quebra URLs extensas sem espaços.
      if(campo.ScrollBars==ScrollBars.None&&campo.TextLength!=0&&
         (campo.GetLineFromCharIndex(campo.TextLength-1)+1)*campo.Font.Height>local.Height)
        campo.ScrollBars=ScrollBars.Vertical;
    }
    void Navegacao(int w,int margem,bool comparar){
      int lado=D(34),y=(cabecalho-lado)/2+D(3);
      fechar.Bounds=new Rectangle(w-margem+D(8)-lado,y,lado,lado);
      recolher.Visible=true;recolher.Bounds=new Rectangle(fechar.Left-lado,y,lado,lado);
      proxima.Bounds=new Rectangle(recolher.Left-D(9)-lado,y,lado,lado);
      int espaco=D(lista.Textos.Count>9?61:44);
      contador=new Rectangle(proxima.Left-espaco,y,espaco,lado);
      anterior.Bounds=new Rectangle(contador.Left-lado,y,lado,lado);
      anterior.Visible=proxima.Visible=comparar;
      anterior.Enabled=proxima.Enabled=!pendente;
      anterior.AccessibleDescription=proxima.AccessibleDescription=UI.F("Versão {0} de {1}",lista.Atual+1,lista.Textos.Count);
    }
    // A escolha acontece na própria janela. Um ComboBox que abre uma lista
    // nativa poderia tirar o foco do editor no modo automático.
    void AbrirIdiomas(Acao botao){
      seletor=botao;
      Desenhar();
      if(peloMenu)foreach(var item in opcoes)if(item.Marcada){item.Focus();break;}
    }
    void FecharIdiomas(string codigo,bool confirmar){
      var botao=seletor;
      if(botao==null)return;
      if(confirmar){
        if(botao==de){
          if(codigo==idiomaPara)idiomaPara=idiomaDe;
          idiomaDe=codigo;
        }else{
          if(codigo==idiomaDe)idiomaDe=idiomaPara;
          idiomaPara=codigo;
        }
      }
      seletor=null;Desenhar();
      if(peloMenu)botao.Focus();
      if(confirmar)Animar(botao);
    }
    void MostrarIdiomas(int w,int margem,int x,int altura){
      foreach(Control c in Controls)if(c.Visible)c.Visible=false;
      int intervalo=D(5),coluna=(w-2*x+intervalo)/3;
      int inicio=topoAcoes=cabecalho+D(4);
      string atual=seletor==de?idiomaDe:idiomaPara;
      int n=0;
      for(int i=seletor==de?0:1;i<opcoes.Length;i++){
        string codigo=i==0?null:idiomas[i-1];
        var item=opcoes[i];
        item.Text=item.AccessibleName=i==0?UI.T("Detectar idioma"):Linguas.Nome(codigo);
        item.Marcada=codigo==atual;
        item.Enabled=!(seletor==de&&idiomaDe==null&&codigo==idiomaPara);
        item.Bounds=new Rectangle(x+(n%3)*coluna,inicio+D(8)+(n/3)*(altura+intervalo),coluna-intervalo,altura);
        item.Visible=true;n++;
      }
      voltar.Bounds=new Rectangle(w-x-coluna+intervalo,inicio+D(8)+((n-1)/3)*(altura+intervalo),coluna-intervalo,altura);
      voltar.Visible=true;
      int h=voltar.Bottom+D(12);
      Bounds=ancora.Posicionar(w,h,margem);
      using(var p=Visual.Round(0,0,w,h,D(14)))Region=new Region(p);
      Invalidate(true);
    }
    void Ajustes(int margem,int largura,int y,int altura,int alturaOriginal,bool visivel){
      int intervalo=D(4),outro=D(137),espaco=largura-outro-D(10),soma=0;
      var medidas=new int[3];
      for(int i=0;i<3;i++){
        medidas[i]=TextRenderer.MeasureText(tons[i].Text,acao,Size.Empty,Visual.Flags|TextFormatFlags.SingleLine).Width;
        soma+=medidas[i];
      }
      int x=margem;
      for(int i=0;i<tons.Length;i++){
        var botao=tons[i];botao.Visible=visivel;
        botao.Marcada=i<3&&(lista.Atual==0?lista.TomInicial:lista.Rotulos[lista.Atual])==estilos[i];
        botao.AccessibleDescription=botao.Marcada?UI.T("Tom atual"):i==3?UI.T("Cria uma nova versão da tradução."):null;
        if(i==3){botao.Bounds=new Rectangle(margem+largura-outro,y,outro,altura);continue;}
        int w=i==2?margem+espaco-x:medidas[i]+(espaco-soma-2*intervalo)/3;
        botao.Bounds=new Rectangle(x,y,w,altura);
        x+=w+intervalo;
      }
      de.Visible=para.Visible=retraduzir.Visible=visivel&&alturaOriginal!=0&&Linguas.Valido(idiomaPara);
      if(visivel&&alturaOriginal!=0){
        y+=altura+D(3);
        int bloco=Math.Min(D(168),(largura-D(10))/2);
        corrigir.Font=copiarOriginal.Font=pequena;
        corrigir.Bounds=new Rectangle(margem+largura/2-bloco-D(5),y,bloco,alturaOriginal);
        copiarOriginal.Bounds=new Rectangle(margem+largura/2+D(5),y,bloco,alturaOriginal);
        de.Text=idiomaDe==null?UI.T("Detectar idioma"):Linguas.Nome(idiomaDe);
        para.Text=Linguas.Nome(idiomaPara);
        de.AccessibleName=UI.T("Idioma de origem")+" · "+de.Text;
        para.AccessibleName=UI.T("Idioma de destino")+" · "+para.Text;
        de.Font=para.Font=retraduzir.Font=pequena;
        int mudar=Math.Max(D(134),TextRenderer.MeasureText(retraduzir.Text,pequena,Size.Empty,Visual.Flags).Width+D(18));
        mudar=Math.Min(mudar,largura-D(252));
        int campo=(largura-mudar-D(36))/2;
        y=copiarOriginal.Bottom+D(3);
        de.Bounds=new Rectangle(margem,y,campo,alturaOriginal);
        para.Bounds=new Rectangle(de.Right+D(26),y,campo,alturaOriginal);
        retraduzir.Bounds=new Rectangle(margem+largura-mudar,y,mudar,alturaOriginal);
      }
    }
    void Rodape(int margem,int largura,int altura,int fim,bool ajustes){
      bool ajustar=!lista.Correcao&&!pendente&&!Comparando;
      bool verificar=Reversivel&&!pendente&&!corrigido;
      bool original=!String.IsNullOrEmpty(lista.Original);
      expandir.Visible=ajustar;
      expandir.AccessibleDescription=aberto?UI.T("Ocultar tons e ações do original"):UI.T("Mostrar tons e ações do original");
      conferir.Visible=verificar;
      string principal=Linguas.Texto(lista.Principal);
      conferir.Text=conferir.AccessibleName=Comparando?UI.T("Ocultar conferência"):UI.F("Conferir em {0}",principal);
      conferir.AccessibleDescription=Comparando?null:UI.F("Traduz a versão selecionada de volta para o {0}.",principal);
      corrigir.Visible=corrigido||ajustes&&original;
      corrigir.Text=corrigir.AccessibleName=corrigido?UI.T("Ocultar correção"):UI.T("Corrigir original");
      corrigir.AccessibleDescription=corrigido?null:UI.T("Mostra uma correção do original sem alterar o campo.");
      copiarOriginal.Visible=Parcial||original&&(ajustes||lista.Correcao);
      if(!ajustes)corrigir.Font=copiarOriginal.Font=acao;
      copiarCorrecao.Visible=corrigido;
      copiar.Enabled=copiar.Visible=!pendente;
      cancelar.Visible=pendente;
      if(pendente)cancelar.Bounds=new Rectangle(margem+largura-D(112),fim,D(112),altura);

      int intervalo=D(Intervalo),x=margem,metade=(largura-intervalo)/2;
      if(corrigido){
        int terco=(largura-2*intervalo)/3;
        corrigir.Bounds=new Rectangle(x,fim,terco,altura);
        copiarCorrecao.Bounds=new Rectangle(corrigir.Right+intervalo,fim,terco,altura);
        x=copiarCorrecao.Right+intervalo;
      }else if(Parcial||lista.Correcao&&original){
        copiarOriginal.Bounds=new Rectangle(x,fim,metade,altura);
        x=copiarOriginal.Right+intervalo;
      }else{
        x=margem+largura-D(BotaoCopiar);
        if(ajustar)expandir.Bounds=new Rectangle(margem,fim,D(BotaoAjustes),altura);
        if(verificar){
          int inicio=ajustar?expandir.Right+intervalo:margem;
          conferir.Bounds=new Rectangle(inicio,fim,x-intervalo-inicio,altura);
        }
      }
      copiar.Bounds=new Rectangle(x,fim,margem+largura-x,altura);
    }
    // O botão Ajustes permanece sob o ponteiro nos dois cantos do monitor.
    // Se faltar espaço acima, a fileira de tons abre para baixo.
    void Posicionar(int w,int margem,int recuo,int altura,int alturaOriginal,int topo,int baseRodape,
                    int extraAjustes,bool ajustes,Point? fixar){
      int h=topoAcoes+topo+altura+baseRodape+extraAjustes;
      int y=topoAcoes+topo;
      // MaxWindowTrackSize limita o tamanho, não a posição no monitor.
      Rectangle monitor=ancora.Area;
      if(fixar.HasValue)abaixo=ajustes&&fixar.Value.Y-y-extraAjustes<monitor.Top+margem;
      if((expandir.TabIndex<tons[0].TabIndex)!=(ajustes&&abaixo))Ordenar(ajustes&&abaixo);
      int acoes=y+(ajustes&&!abaixo?extraAjustes:0);
      Rodape(recuo,w-2*recuo,altura,acoes,ajustes);
      int tonsY=abaixo?y+altura+D(4):y;
      Ajustes(recuo,w-2*recuo,tonsY,altura,alturaOriginal,ajustes);
      var pos=ancora.Posicionar(w,h,margem);
      if(fixar.HasValue){
        pos.X=Math.Max(monitor.Left+margem,Math.Min(monitor.Right-margem-w,fixar.Value.X-expandir.Left));
        pos.Y=Math.Max(monitor.Top+margem,Math.Min(monitor.Bottom-margem-h,fixar.Value.Y-acoes));
      }
      Bounds=pos;
      using(var p=Visual.Round(0,0,w,h,D(14)))Region=new Region(p);
    }
    void Desenhar(Point? fixar=null){
      if(lista==null)return;
      SuspendLayout();
      try{
        TraduzirMensagens();
        if(Recolhida){Minimizar();return;}
        if(seletor==null){
          voltar.Visible=false;
          foreach(var item in opcoes)item.Visible=false;
        }
        retomar.Visible=false;texto.Visible=fechar.Visible=true;
        bool compacto=area.Height<D(String.IsNullOrEmpty(recado)?456:520),comparar=lista.Textos.Count>1;
        bool amostra=comparar&&!Comparando,ajustes=aberto&&!pendente&&!Comparando;
        comparado.Visible=Comparando;
        int margem=D(compacto?8:16),x=D(16);
        // Uma frase curta ocupa só a largura das ações. Uma comparação, um
        // rótulo longo ou os controles de idioma podem pedir mais espaço.
        int w=seletor!=null||corrigido?D(LarguraComparacao):
          !centralizada||Comparando||comparar?D(LarguraTexto):Math.Max(D(LarguraCurta),larguraLegenda+D(44));
        if(Reversivel&&!Comparando){
          var legenda=UI.F("Conferir em {0}",Linguas.Texto(lista.Principal));
          w=Math.Max(w,TextRenderer.MeasureText(legenda,acao).Width+
            D(BotaoAjustes)+D(BotaoCopiar)+2*(D(Intervalo)+x)+D(6));
        }
        w=Math.Min(w,area.Width-2*margem);
        int largura=w-2*x;
        int altura=D(compacto?34:36),piso=D(compacto?6:10),topo=D(compacto?5:7);
        int alturaOriginal=ajustes&&!String.IsNullOrEmpty(lista.Original)?D(compacto?29:31):0;
        int extras=alturaOriginal==0?0:(Linguas.Valido(idiomaPara)?2:1)*(alturaOriginal+D(3));
        int extraAjustes=ajustes?altura+D(compacto?4:6)+extras:0;
        int rodape=topo+altura+piso+extraAjustes;
        cabecalho=D(compacto?44:46);Navegacao(w,x,comparar);
        if(seletor!=null){MostrarIdiomas(w,margem,x,altura);return;}

        int aviso=String.IsNullOrEmpty(recado)?0:
          Math.Min(D(compacto&&!Comparando?46:88),Medida(recado,rotulo,largura).Height+D(compacto?7:14));
        int resumo=amostra?D(compacto?34:39):0;
        int entrada=D(compacto?6:10);
        // A luz junto ao rodapé precisa terminar fora dos dois campos opacos.
        int saida=D(compacto?8:amostra||aviso!=0?12:18);
        int divisao=Comparando?D(32):0;
        int livre=area.Height-2*margem-cabecalho-rodape-aviso-resumo-entrada-saida-divisao;
        int necessario=Comparando?Medir(comparado,largura):0;
        int limite=Math.Min(livre-Math.Min(livre/2,necessario),D(Comparando?168:230));

        int coluna=centralizada?Math.Min(largura,Math.Max(larguraLegenda,D(200))):largura;
        int medido=Medir(texto,coluna);
        int y=cabecalho+entrada;
        texto.Bounds=new Rectangle((w-coluna)/2,y,coluna,Math.Min(limite,Math.Max(texto.Font.Height+D(8),medido)));
        // RichEdit conhece a quebra final de palavras sem espaços, de emoji e
        // de alfabetos que recorrem a outras fontes instaladas no Windows.
        if(texto.TextLength>0&&Conteudo[Conteudo.Length-1]!='\n'){
          int linhas=texto.GetLineFromCharIndex(texto.TextLength-1)+1;
          if(linhas==1)texto.Height=Math.Min(limite,texto.Font.Height+D(9));
          else if(linhas>1&&texto.Height<limite)
            texto.Height=Math.Min(limite,Math.Max(texto.Height,linhas*texto.Font.Height+D(8)));
        }
        y=texto.Bottom+saida;
        comparacao.Visible=amostra;comparacao.Enabled=!pendente;
        if(amostra){
          int pos=lista.Atual==0?referencia:0;
          comparacao.Text=lista.Rotulo(pos);comparacao.Rotulo=Rotulo(pos);
          comparacao.Resumo=Campo.Normal(lista.Textos[pos]).Replace('\n',' ').Trim();
          comparacao.AccessibleName=comparacao.Rotulo+" · "+comparacao.Resumo;
          comparacao.AccessibleDescription=realce?UI.T("Abrir esta versão. Mudanças em destaque."):UI.T("Abrir esta versão.");
          comparacao.Bounds=new Rectangle(x-D(7),y,largura+2*D(7),resumo);
          y=comparacao.Bottom;
        }
        if(Comparando){
          int ht=Math.Min(Math.Min(livre-texto.Height,D(174)),Math.Max(comparado.Font.Height+D(8),necessario));
          Dimensionar(comparado,new Rectangle(x,texto.Bottom+divisao,largura,ht),necessario);
          y=comparado.Bottom+saida;
        }
        mensagem=new Rectangle(x,y,largura,aviso);
        topoAcoes=y+aviso;
        Posicionar(w,margem,x,altura,alturaOriginal,topo,piso,extraAjustes,ajustes,fixar);
      }finally{ResumeLayout(true);}
      Invalidate(true);
    }
    void Cabecalho(Graphics g,TextFormatFlags flags){
      int margem=D(16),meio=fechar.Top+fechar.Height/2;
      Visual.Selo(g,margem,meio-D(14),D(30));
      int x=margem+D(39),fim=(anterior.Visible?anterior.Left:recolher.Left)-D(6);
      string detalheTom=lista.Correcao?"":lista.Atual==0?UI.T(lista.TomInicial):Rotulo(lista.Atual);
      if(lista.OriginalMantido&&!Parcial)
        detalheTom+=(detalheTom==""?"":" · ")+UI.T("Original mantido");
      var medir=Visual.Flags|TextFormatFlags.SingleLine;
      int idioma=TextRenderer.MeasureText(g,titulo,destino,Size.Empty,medir).Width;
      int restante=fim-x-idioma-D(8);
      string inline="·  "+detalheTom;
      bool dividir=detalheTom!=""&&TextRenderer.MeasureText(g,inline,detalhe,Size.Empty,medir).Width>restante;
      int linha=D(20);
      Visual.Label(g,titulo,destino,cores.ink,new Rectangle(x,meio-(dividir?linha:linha/2),fim-x,linha),flags);
      if(detalheTom!="")
        Visual.Label(g,dividir?detalheTom:inline,detalhe,cores.muted,
          dividir?new Rectangle(x,meio,fim-x,linha):new Rectangle(x+idioma+D(8),meio-linha/2+D(1),restante,linha),flags);
      if(anterior.Visible){
        int centro=contador.Left+contador.Width/2,m=D(6);
        Visual.Label(g,(lista.Atual+1).ToString(UI.Cultura),pequena,cores.ink,
          new Rectangle(contador.X,contador.Y,centro-m-contador.X,contador.Height),flags|TextFormatFlags.Right);
        Visual.Label(g,"/",detalhe,cores.muted,contador,flags|TextFormatFlags.HorizontalCenter);
        Visual.Label(g,lista.Textos.Count.ToString(UI.Cultura),detalhe,cores.muted,
          new Rectangle(centro+m,contador.Y,contador.Right-centro-m,contador.Height),flags);
      }
    }
    protected override void OnPaint(PaintEventArgs e){
      if(lista==null||cores==null)return;
      var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
      var flags=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
      if(!Recolhida)Visual.Cena(g,new Rectangle(0,0,Width,topoAcoes),cores,escala,MargemLuz);
      using(var p=Visual.Round(escala/2,escala/2,Width-escala,Height-escala,D(Recolhida?12:14)))
      using(var pen=new Pen(Recolhida?cores.edge:cores.line,escala)){
        g.DrawPath(pen,p);
        if(!Recolhida){
          var estado=g.Save();
          g.SetClip(new Rectangle(0,topoAcoes,Width,Height-topoAcoes),CombineMode.Intersect);
          pen.Color=cores.edge;g.DrawPath(pen,p);
          g.Restore(estado);
        }
      }
      if(Recolhida){
        Visual.Selo(g,D(13),(Height-D(26))/2,D(26));
        string label=pendente?(cancelando?UI.T("Cancelando…"):UI.T("Aguarde…")):
          !String.IsNullOrEmpty(recado)?UI.T("Ver aviso"):lista.Textos.Count==1?UI.T("1 versão"):UI.F("{0} versões",lista.Textos.Count);
        Visual.Label(g,label,acao,pendente||String.IsNullOrEmpty(recado)?cores.fg:cores.gold,new Rectangle(D(48),0,D(112),Height),flags);
        return;
      }
      if(seletor!=null){
        Visual.Selo(g,D(22),(topoAcoes-D(30))/2,D(30));
        Visual.Label(g,UI.T(seletor.Chave),destino,cores.ink,new Rectangle(D(64),0,Width-D(83),topoAcoes),flags);
        return;
      }
      Cabecalho(g,flags);
      if(de.Visible){
        int y=de.Top+de.Height/2,x=de.Right+D(6);
        using(var pen=Visual.Stroke(cores.sub,1.5f*escala)){
          g.DrawLine(pen,x,y,x+D(14),y);
          g.DrawLines(pen,new[]{new Point(x+D(10),y-D(4)),new Point(x+D(14),y),new Point(x+D(10),y+D(4))});
        }
      }
      if(peloMenu&&(texto.Focused||comparado.Focused)){
        var foco=Rectangle.Inflate((texto.Focused?texto.Bounds:comparado.Bounds),D(5),D(3));
        using(var p=Visual.Round(foco.Left,foco.Top,foco.Width,foco.Height,D(5)))
        using(var pen=new Pen(cores.signal,2*escala))g.DrawPath(pen,p);
      }
      if(Comparando){
        int linha=texto.Bottom+D(5);
        using(var pen=new Pen(cores.line,escala))g.DrawLine(pen,comparado.Left,linha,comparado.Right,linha);
        Visual.Label(g,comparado.AccessibleName,pequena,cores.signal,
          new Rectangle(comparado.Left,linha,comparado.Width,comparado.Top-linha),flags);
      }
      if(!String.IsNullOrEmpty(recado))
        Visual.Label(g,recado,rotulo,cores.signal,mensagem,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
      if(pendente)Visual.Label(g,EstadoPedido,acao,cores.blue,
        new Rectangle(mensagem.Left,cancelar.Top,cancelar.Left-mensagem.Left-D(8),cancelar.Height),flags);
    }
    protected override void Dispose(bool disposing){
      if(disposing){
        LimparProgresso();vigia.Dispose();feedback.Dispose();movimento.Dispose();
        foreach(var f in new[]{corpo,frase,compacta,rotulo,acao,pequena,destino,detalhe,fonteComparada})if(f!=null)f.Dispose();
      }
      base.Dispose(disposing);
    }
  }
}
