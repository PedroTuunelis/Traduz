using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Traduz {
  // Uma demonstração em memória. Não lê outros aplicativos, histórico ou conta.
  internal sealed class Pratica : Form {
    readonly Visual.Theme tema=Visual.Theme.Current();
    readonly TextBox trecho;
    readonly Label titulo=new Label(),instrucao=new Label(),estado=new Label(),tipo=new Label(),passo=new Label();
    readonly Comando proximo;
    readonly Button sair;
    readonly Label atalho;
    readonly bool ingles;
    readonly string tecla;
    readonly float escala;
    readonly Font corpo,tituloFonte,legenda,frase,botao,traducao;
    const int largura=510,altura=356,tela=165;
    int etapa;
    int D(int n){return (int)Math.Round(n*escala);}
    Rectangle R(int x,int y,int w,int h){return Rectangle.FromLTRB(D(x),D(y),D(x+w),D(y+h));}
    internal int Etapa{get{return etapa;}}
    internal string Texto{get{return trecho.Text;}}
    internal Pratica(string tecla,bool ingles)
      :this(tecla,ingles,Screen.FromPoint(Cursor.Position).WorkingArea,Visual.Zoom(Cursor.Position)){}
    internal Pratica(string tecla,bool ingles,Rectangle area,float zoom){
      this.ingles=ingles;this.tecla=tecla;
      Text="Traduz · Praticar atalho";StartPosition=FormStartPosition.CenterScreen;
      DoubleBuffered=true;Visual.Moldura(this,tema);
      proximo=new Comando(tema,true);sair=new Comando(tema,false,true);
      trecho=new Amostra(tema);
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=ShowIcon=false;
      AutoScaleMode=AutoScaleMode.None;
      escala=Math.Min(zoom,Math.Min((area.Width-32)/(float)largura,(area.Height-65)/(float)altura));
      ClientSize=new Size(D(largura),D(altura));BackColor=tema.bg;ForeColor=tema.fg;KeyPreview=true;
      corpo=Visual.Face(15*escala,false);tituloFonte=Visual.Titulo(20*escala);
      legenda=Visual.Face(14*escala,true);frase=Visual.Editorial(25*escala);
      botao=Visual.Face(14.5f*escala,true);traducao=Visual.Editorial(22*escala);
      Font=corpo;
      Rotulo(titulo,R(64,12,316,39),tituloFonte,tema.ink,ContentAlignment.MiddleLeft);
      Rotulo(passo,R(386,12,100,32),legenda,tema.muted,ContentAlignment.MiddleRight);
      Rotulo(tipo,R(24,60,462,24),legenda,tema.muted,ContentAlignment.MiddleCenter);
      Rotulo(instrucao,R(24,180,462,50),corpo,tema.fg,ContentAlignment.MiddleLeft);
      Rotulo(estado,R(24,232,462,46),corpo,tema.sub,ContentAlignment.MiddleLeft);
      atalho=new Teclado(this){Text=tecla??"",AccessibleName="Atalho para traduzir",AccessibleDescription=tecla};
      int w=tecla==null?0:Combinacao.Largura(tecla,legenda,escala);
      Rotulo(atalho,new Rectangle(D(24),D(181),Math.Min(D(256),w+D(2)),D(44)),legenda,tema.fg,ContentAlignment.MiddleLeft);
      trecho.Multiline=true;trecho.ReadOnly=true;trecho.BorderStyle=BorderStyle.None;
      trecho.TextAlign=HorizontalAlignment.Center;trecho.WordWrap=false;
      trecho.BackColor=tema.screen;trecho.ForeColor=tema.ink;trecho.Font=frase;
      trecho.AccessibleName="Frase fictícia de demonstração";trecho.Bounds=R(24,92,462,37);
      Controls.Add(trecho);
      trecho.GotFocus+=(s,e)=>Invalidate();trecho.LostFocus+=(s,e)=>Invalidate();
      proximo.Font=sair.Font=botao;
      sair.Bounds=R(24,292,100,44);proximo.Bounds=R(274,292,212,44);
      Controls.Add(sair);Controls.Add(proximo);
      sair.Click+=(s,e)=>{
        if(etapa==0){DialogResult=DialogResult.Cancel;Close();return;}
        etapa=etapa==3?2:0;Atualizar();
      };
      trecho.TabIndex=0;sair.TabIndex=1;proximo.TabIndex=2;
      proximo.Click+=(s,e)=>Avançar();
      Shown+=(s,e)=>Atualizar();
      Atualizar();
    }
    void Rotulo(Label l,Rectangle r,Font f,Color cor,ContentAlignment alinhar){
      l.Font=f;l.UseMnemonic=false;l.ForeColor=cor;l.TextAlign=alinhar;l.Bounds=r;
      if(r.Y<D(tela))l.BackColor=Color.Transparent;
      Controls.Add(l);
    }
    // O rótulo conserva a combinação inteira para leitores de tela.
    sealed class Teclado:Label{
      readonly Pratica pai;
      internal Teclado(Pratica p){pai=p;DoubleBuffered=true;}
      protected override void OnPaint(PaintEventArgs e){
        Combinacao.Desenhar(e.Graphics,ClientRectangle,pai.tema,Font,Text,pai.escala,false);
      }
    }
    // A seleção de exemplo usa a luz da tela de leitura. Seleções parciais,
    // edição pelo teclado e alto contraste continuam com a pintura do Windows.
    sealed class Amostra:TextBox{
      readonly Visual.Theme t;
      internal Amostra(Visual.Theme tema){t=tema;}
      [System.Runtime.InteropServices.DllImport("gdi32.dll")]
      static extern uint GetObjectType(IntPtr handle);
      protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(t==null||!IsHandleCreated||SystemInformation.HighContrast)return;
        if(m.Msg==0xb1||m.Msg==0x202||m.Msg==0x101||m.Msg==0x7||m.Msg==0x8){Invalidate();return;}
        if(m.Msg!=0xf&&m.Msg!=0x317&&m.Msg!=0x318)return;
        if(!Focused||TextLength==0||SelectionLength!=TextLength)return;
        bool imprimir=m.Msg!=0xf;
        if(imprimir&&GetObjectType(m.WParam)!=10&&GetObjectType(m.WParam)!=3)return;
        using(var g=imprimir?Graphics.FromHdc(m.WParam):CreateGraphics()){
          var inicio=GetPositionFromCharIndex(0);
          var flags=Visual.Flags|TextFormatFlags.SingleLine;
          var tamanho=TextRenderer.MeasureText(g,Text,Font,Size.Empty,flags);
          var r=new Rectangle(inicio,tamanho);
          using(var b=new SolidBrush(t.screen))g.FillRectangle(b,ClientRectangle);
          using(var b=new SolidBrush(Visual.Mix(t.highlight,t.signal,.26f)))
            g.FillRectangle(b,Rectangle.Inflate(r,3,0));
          TextRenderer.DrawText(g,Text,Font,r,t.ink,flags);
        }
      }
    }
    protected override bool ProcessDialogKey(Keys keyData){
      if(keyData==Keys.Escape){DialogResult=DialogResult.Cancel;Close();return true;}
      return base.ProcessDialogKey(keyData);
    }
    protected override void OnPaint(PaintEventArgs e){
      base.OnPaint(e);
      var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      Visual.Cena(g,R(0,0,largura,tela),tema,escala);
      Visual.Selo(g,D(22),D(16),D(31));
      using(var feito=new SolidBrush(tema.signal))
      using(var restante=new SolidBrush(tema.line)){
        for(int i=0;i<2;i++)g.FillRectangle(i==0||etapa>=2?feito:restante,R(422+34*i,45,30,3));
      }
      using(var linha=new Pen(tema.edge,escala))g.DrawLine(linha,D(24),D(279),D(486),D(279));
      if(trecho.Focused&&trecho.SelectionLength==0)
        Visual.Foco(g,R(18,84,474,52),tema.signal,escala);
    }
    protected override void Dispose(bool disposing){
      base.Dispose(disposing);
      if(disposing)foreach(var f in new[]{corpo,tituloFonte,legenda,frase,botao,traducao})if(f!=null)f.Dispose();
    }
    void Atualizar(){
      bool recebida=etapa>=2,traduzido=etapa%2==1;
      titulo.Text=recebida?"Leia uma mensagem":"Traduza um rascunho";
      passo.Text=recebida?"2 de 2":"1 de 2";
      tipo.Text=recebida?"Mensagem em espanhol":traduzido?(ingles?"Rascunho em inglês":"Rascunho em espanhol"):"Rascunho em português";
      string entrada=recebida?"¿Puedes revisar la propuesta hoy?":"Podemos conversar amanhã?";
      string saida=recebida?"Você pode revisar a proposta hoje?":
        ingles?"Can we talk tomorrow?":"¿Podemos hablar mañana?";
      trecho.Text=traduzido&&!recebida?saida:entrada;
      bool ensaiar=!traduzido&&tecla!=null;
      atalho.Visible=ensaiar;
      proximo.Principal=!ensaiar;
      int inicio=ensaiar?atalho.Right+D(14):D(24);
      instrucao.Bounds=etapa==3?R(24,228,462,45):new Rectangle(inicio,D(178),D(486)-inicio,D(50));
      instrucao.TextAlign=etapa==3?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft;
      instrucao.Text=traduzido?(recebida?"A mensagem original fica intacta. Você lê a tradução à parte.":"A tradução substituiu a seleção. Você decide quando enviar."):
        tecla==null?"O atalho está pausado ou ocupado. Use o botão para praticar.":"Pressione o atalho para traduzir a seleção.";
      estado.Text=etapa==3?saida:traduzido?"Agora experimente ler uma mensagem recebida.":"Este exercício é local e não usa sua cota do ChatGPT.";
      estado.ForeColor=etapa==3?tema.fg:tema.sub;
      estado.Font=etapa==3?traducao:corpo;
      estado.TextAlign=etapa==3?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft;
      estado.Bounds=etapa==3?R(24,178,462,46):R(24,229,462,44);
      Invalidate();
      proximo.Text=etapa==3?"Concluir":etapa==1?"Testar mensagem":"Simular tradução";
      sair.Text=etapa==0?"Fechar":"Voltar";
      trecho.AccessibleDescription=ensaiar?"Pressione "+tecla+" para traduzir.":instrucao.Text;
      proximo.AccessibleDescription=estado.Text;
      if(Visible){
        if(traduzido)proximo.Focus();
        else{trecho.Focus();trecho.SelectAll();}
      }
    }
    internal void Avançar(){
      if(etapa==3){DialogResult=DialogResult.OK;Close();return;}
      if(etapa%2==0&&trecho.SelectionLength!=trecho.TextLength){
        trecho.Focus();trecho.SelectAll();instrucao.Text="Selecionei a frase inteira. Tente outra vez.";return;
      }
      etapa++;Atualizar();
    }
  }
  sealed partial class TraduzApp {
    Pratica pratica;
    readonly ToolStripMenuItem aprender=new ToolStripMenuItem("Praticar atalho");
    internal void PrimeiroUso(){
      if(!Conta.Conectada)BoasVindas();
      else SugerirPratica();
    }
    void SugerirPratica(){
      if(!File.Exists(Preferencia.Arquivo+".pratica"))
        SynchronizationContext.Current.Post(_=>MostrarPratica(),null);
    }
    void MostrarPratica(){
      if(quit||configurando||busy)return;
      configurando=true;hint.Clear();painel.Recolher();UpdateTip();
      try{
        using(pratica=new Pratica(hot.Registered?hot.Atual.ToString():null,ingles)){
          pratica.ShowDialog();
          Preferencia.Gravar(Preferencia.Arquivo+".pratica","1");
        }
      }finally{pratica=null;configurando=false;if(!quit)UpdateTip();}
    }
  }
}
