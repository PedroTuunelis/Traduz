using System;
using System.Drawing;
using System.Globalization;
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
    readonly string tecla,principal,destino;
    readonly bool antesDaConta;
    readonly float escala;
    readonly Font corpo,tituloFonte,legenda,frase,outra,botao,traducao;
    const int largura=510,altura=356,tela=165;
    int etapa;
    int D(int n){return (int)Math.Round(n*escala);}
    Rectangle R(int x,int y,int w,int h){return Rectangle.FromLTRB(D(x),D(y),D(x+w),D(y+h));}
    internal int Etapa{get{return etapa;}}
    internal string Texto{get{return trecho.Text;}}
    internal Pratica(string tecla,bool segundo,Linguas idiomas=null,bool antesDaConta=false)
      :this(tecla,segundo,Screen.FromPoint(Cursor.Position).WorkingArea,Visual.Zoom(Cursor.Position),idiomas,antesDaConta){}
    internal Pratica(string tecla,bool segundo,Rectangle area,float zoom,Linguas idiomas=null,bool antesDaConta=false){
      this.antesDaConta=antesDaConta;
      idiomas=idiomas??Linguas.Padrao;
      principal=idiomas.Principal;destino=idiomas.Destino(segundo);this.tecla=tecla;
      Text=UI.T("Traduz · Praticar atalho");StartPosition=FormStartPosition.CenterScreen;
      DoubleBuffered=true;Visual.Moldura(this,tema);
      proximo=new Comando(tema,true);sair=new Comando(tema,false,true);
      trecho=new Amostra(tema);
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=ShowIcon=false;
      AutoScaleMode=AutoScaleMode.None;
      escala=Math.Min(zoom,Math.Min((area.Width-32)/(float)largura,(area.Height-65)/(float)altura));
      ClientSize=new Size(D(largura),D(altura));BackColor=tema.bg;ForeColor=tema.fg;KeyPreview=true;
      corpo=Visual.Face(15*escala,false);tituloFonte=Visual.Titulo(20*escala);
      legenda=Visual.Face(14*escala,true);frase=Escrita.Fonte(principal,25*escala);
      outra=Escrita.Fonte(destino,25*escala);
      botao=Visual.Face(14.5f*escala,true);traducao=Escrita.Fonte(principal,22*escala);
      Font=corpo;
      Rotulo(titulo,R(64,12,316,39),tituloFonte,tema.ink,ContentAlignment.MiddleLeft);
      Rotulo(passo,R(386,12,100,32),legenda,tema.muted,ContentAlignment.MiddleRight);
      Rotulo(tipo,R(24,60,462,24),legenda,tema.muted,ContentAlignment.MiddleCenter);
      Rotulo(instrucao,R(24,180,462,50),corpo,tema.fg,ContentAlignment.MiddleLeft);
      Rotulo(estado,R(24,232,462,46),corpo,tema.sub,ContentAlignment.MiddleLeft);
      atalho=new Teclado(this){Text=tecla??"",AccessibleName=UI.T("Atalho para traduzir"),AccessibleDescription=tecla};
      int w=tecla==null?0:Combinacao.Largura(tecla,legenda,escala);
      Rotulo(atalho,new Rectangle(D(24),D(181),Math.Min(D(256),w+D(2)),D(44)),legenda,tema.fg,ContentAlignment.MiddleLeft);
      trecho.Multiline=true;trecho.ReadOnly=true;trecho.BorderStyle=BorderStyle.None;
      trecho.TextAlign=HorizontalAlignment.Center;trecho.WordWrap=false;
      trecho.BackColor=tema.screen;trecho.ForeColor=tema.ink;trecho.Font=frase;
      trecho.AccessibleName=UI.T("Frase fictícia de demonstração");trecho.Bounds=R(24,92,462,40);
      Controls.Add(trecho);
      trecho.GotFocus+=(s,e)=>Invalidate();trecho.LostFocus+=(s,e)=>Invalidate();
      proximo.Font=sair.Font=botao;
      sair.Bounds=R(24,292,100,44);proximo.Bounds=R(274,292,212,44);
      Controls.Add(sair);Controls.Add(proximo);
      sair.Click+=(s,e)=>{
        if(etapa==0){DialogResult=antesDaConta?DialogResult.OK:DialogResult.Cancel;Close();return;}
        etapa=etapa==3?2:0;Atualizar();
      };
      trecho.TabIndex=0;sair.TabIndex=1;proximo.TabIndex=2;
      proximo.Click+=(s,e)=>Avançar();
      Shown+=(s,e)=>Atualizar();
      Atualizar();
    }
    void Rotulo(Label l,Rectangle r,Font f,Color cor,ContentAlignment alinhar){
      if(l!=atalho)l.RightToLeft=Escrita.Direcao(UI.Codigo);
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
          if(RightToLeft==RightToLeft.Yes)flags|=TextFormatFlags.RightToLeft;
          var tamanho=TextRenderer.MeasureText(g,Text,Font,Size.Empty,flags);
          // Em árabe o índice zero fica na ponta direita da seleção.
          if(RightToLeft==RightToLeft.Yes)inicio.X=(ClientSize.Width-tamanho.Width)/2;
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
      if(disposing)foreach(var f in new[]{corpo,tituloFonte,legenda,frase,outra,botao,traducao})if(f!=null)f.Dispose();
    }
    internal static string Exemplo(string idioma,bool mensagem){
      switch(idioma){
        case "PT":return mensagem?"Você pode revisar a proposta hoje?":"Podemos conversar amanhã?";
        case "ES":return mensagem?"¿Puedes revisar la propuesta hoy?":"¿Podemos hablar mañana?";
        case "EN":return mensagem?"Can you review the proposal today?":"Can we talk tomorrow?";
        case "FR":return mensagem?"Tu relis la proposition aujourd’hui ?":"On peut se parler demain ?";
        case "DE":return mensagem?"Prüfst du heute den Vorschlag?":"Können wir morgen reden?";
        case "IT":return mensagem?"Puoi rivedere la proposta oggi?":"Possiamo parlare domani?";
        case "ZH":return mensagem?"你今天能审核一下提案吗？":"我们明天能聊聊吗？";
        case "JA":return mensagem?"今日、提案を確認できますか？":"明日お話しできますか？";
        case "KO":return mensagem?"오늘 제안서를 검토해 주실 수 있나요?":"내일 이야기할 수 있을까요?";
        case "RU":return mensagem?"Посмотришь предложение сегодня?":"Можем поговорить завтра?";
        case "AR":return mensagem?"هل يمكنك مراجعة المقترح اليوم؟":"هل يمكننا التحدث غدًا؟";
        case "HI":return mensagem?"क्या आप आज प्रस्ताव देख सकते हैं?":"क्या हम कल बात कर सकते हैं?";
        case "NL":return mensagem?"Bekijk je het voorstel vandaag?":"Kunnen we morgen praten?";
        default:throw new ArgumentException("Idioma sem exemplo.","idioma");
      }
    }
    void AjustarInstrucao(){
      // Combinações longas deixam pouco espaço ao lado das teclas.
      var tamanho=TextRenderer.MeasureText(instrucao.Text,corpo,new Size(instrucao.Width,10000),
        TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
      if(tamanho.Height<=instrucao.Height)return;
      instrucao.Bounds=Rectangle.FromLTRB(instrucao.Left,D(167),D(486),D(232));
      estado.Bounds=R(24,233,462,44);
    }
    void Atualizar(){
      bool recebida=etapa>=2,traduzido=etapa%2==1;
      titulo.Text=recebida?UI.T("Leia uma mensagem"):UI.T("Traduza um rascunho");
      passo.Text=UI.F("{0} de {1}",recebida?2:1,2);
      string idioma=etapa==0?principal:destino;
      tipo.Text=recebida?UI.F("Mensagem em {0}",Linguas.Texto(idioma)):UI.F("Rascunho em {0}",Linguas.Texto(idioma));
      trecho.RightToLeft=Escrita.Direcao(idioma);
      trecho.Font=etapa==0?frase:outra;
      trecho.Text=Exemplo(idioma,recebida);
      bool ensaiar=!traduzido&&tecla!=null;
      atalho.Visible=ensaiar;
      proximo.Principal=!ensaiar;
      int inicio=ensaiar?atalho.Right+D(14):D(24);
      instrucao.Bounds=etapa==3?R(24,228,462,45):new Rectangle(inicio,D(178),D(486)-inicio,D(50));
      instrucao.TextAlign=etapa==3?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft;
      instrucao.Text=traduzido?(recebida?UI.T("A mensagem original fica intacta. Você lê a tradução à parte."):UI.T("A tradução substituiu a seleção. Você decide quando enviar.")):
        tecla==null?UI.T("O atalho está pausado ou ocupado. Use o botão para praticar."):UI.T("Pressione o atalho para traduzir a seleção.");
      estado.RightToLeft=Escrita.Direcao(etapa==3?principal:UI.Codigo);
      estado.Text=etapa==3?Exemplo(principal,true):traduzido?UI.T("Agora experimente ler uma mensagem recebida."):UI.T("Este exercício é local e não usa sua cota do ChatGPT.");
      estado.AccessibleDescription=etapa==3?UI.F("Tradução em {0}",Linguas.Texto(principal)):null;
      estado.ForeColor=etapa==3?tema.fg:tema.sub;
      estado.Font=etapa==3?traducao:corpo;
      estado.TextAlign=etapa==3?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft;
      estado.Bounds=etapa==3?R(24,178,462,46):R(24,229,462,44);
      if(ensaiar)AjustarInstrucao();
      Invalidate();
      proximo.Text=etapa==3?(antesDaConta?UI.T("Conectar o ChatGPT"):UI.T("Concluir")):
        etapa==1?UI.T("Testar mensagem"):UI.T("Simular tradução");
      sair.Text=etapa==0?(antesDaConta?UI.T("Pular prática"):UI.T("Fechar")):UI.T("Voltar");
      sair.Width=Math.Max(D(100),TextRenderer.MeasureText(sair.Text,botao).Width+D(20));
      int w=Math.Max(D(212),TextRenderer.MeasureText(proximo.Text,botao).Width+D(24));
      w=Math.Min(w,D(486)-sair.Right-D(12));
      proximo.Bounds=new Rectangle(D(486)-w,D(292),w,D(44));
      trecho.AccessibleDescription=ensaiar?UI.F("Pressione {0} para traduzir.",tecla):instrucao.Text;
      proximo.AccessibleDescription=estado.Text;
      if(Visible){
        if(traduzido)proximo.Focus();
        else{trecho.Focus();trecho.SelectAll();}
      }
    }
    internal void Avançar(){
      if(etapa==3){DialogResult=DialogResult.OK;Close();return;}
      if(etapa%2==0&&trecho.SelectionLength!=trecho.TextLength){
        trecho.Focus();trecho.SelectAll();instrucao.Text=UI.T("Selecionei a frase inteira. Tente outra vez.");
        if(tecla!=null)AjustarInstrucao();
        trecho.AccessibleDescription=instrucao.Text;return;
      }
      etapa++;Atualizar();
    }
  }
  sealed partial class TraduzApp {
    Pratica pratica;
    bool praticaVista;
    readonly ToolStripMenuItem aprender=new ToolStripMenuItem(UI.T("Praticar atalho"));
    internal void PrimeiroUso(){
      if(Conta.Conectada){SugerirPratica();return;}
      if(!perfil.Valido||perfil.Iniciar||Conta.Listar().Count!=0||!SemPreferencias(Preferencia.Arquivo)){
        BoasVindas();return;
      }
      SynchronizationContext.Current.Post(_=>ConfigurarInicio(),null);
    }
    // Inclusive instalações antigas, sem .perfil, podem ter idioma ou tecla salvos.
    internal static bool SemPreferencias(string arquivo){
      foreach(string sufixo in new[]{"",".perfil",".atalho",".pratica",".boasvindas",".extra"}){
        try{File.GetAttributes(arquivo+sufixo);return false;}
        catch(FileNotFoundException){}
        catch(DirectoryNotFoundException){}
        catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
        catch(System.Security.SecurityException){return false;}
      }
      return true;
    }
    internal static Linguas SugerirIdiomas(CultureInfo windows){
      string principal=UI.Resolver("auto",windows);
      if(principal=="PT")return Linguas.Padrao;
      if(principal=="EN")return new Linguas("EN","ES","PT");
      return new Linguas(principal,"EN",principal=="ES"?"PT":"ES");
    }
    void ConfigurarInicio(){
      if(quit||busy||configurando||warming)return;
      configurando=true;hint.Clear();UpdateTip();
      try{
        using(gravador=new Opcoes(Rectangle.Empty,0,SugerirIdiomas(CultureInfo.CurrentUICulture),conflict,SalvarOpcoes)){
          if(gravador.ShowDialog()!=DialogResult.OK||quit)return;
        }
      }catch(Exception){if(!quit)hint.Set(3,"Não consegui abrir as preferências.","");return;}
      finally{gravador=null;configurando=false;if(!quit)UpdateTip();}
      if(Praticar(true)==DialogResult.OK&&!quit)AbrirConta();
    }
    void SugerirPratica(){
      if(!praticaVista&&!File.Exists(Preferencia.Arquivo+".pratica"))
        SynchronizationContext.Current.Post(_=>MostrarPratica(),null);
    }
    void MostrarPratica(){Praticar(false);}
    DialogResult Praticar(bool antesDaConta){
      if(quit||configurando||busy)return DialogResult.Cancel;
      configurando=true;hint.Clear();painel.Recolher();UpdateTip();
      try{
        using(pratica=new Pratica(hot.Registered?hot.Atual.ToString():null,segundo,perfil.Idiomas,antesDaConta)){
          var resultado=pratica.ShowDialog();
          praticaVista=true;
          Preferencia.Gravar(Preferencia.Arquivo+".pratica","1");
          return resultado;
        }
      }finally{pratica=null;configurando=false;if(!quit)UpdateTip();}
    }
  }
}
