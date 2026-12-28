using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Traduz {
  // O navegador só é aberto por uma ação explícita. Este formulário também
  // funciona sozinho em --conectar, sem atalho global e sem capturar texto.
  internal sealed class Acesso : Form {
    readonly Visual.Theme tema=Visual.Theme.Current();
    readonly ComboBox contas;
    readonly List<string> ids=new List<string>();
    readonly Label titulo=new Label(),corpo=new Label(),estado=new Label(),passo=new Label();
    readonly Button continuar,sair,fechar,uso;
    CancellationTokenSource operacao;
    bool confirmar;
    bool encerrando;
    static string Marcador {get{return Preferencia.Arquivo+".boasvindas";}}
    internal bool Alterada {get;private set;}
    readonly float escala;
    readonly Font principal,explicacao,nota,acao;
    readonly string primeiraTraducao;
    const int largura=476,altura=384,faixa=136;
    int extraFaixa;
    int D(int n){return (int)Math.Round(n*escala);}
    Rectangle R(int x,int y,int w,int h){return Rectangle.FromLTRB(D(x),D(y),D(x+w),D(y+h));}
    internal Acesso():this(Visual.Zoom(Cursor.Position)){}
    internal Acesso(float zoom,string primeiraTraducao=null){
      this.primeiraTraducao=primeiraTraducao;
      escala=zoom;
      Text="Traduz · "+UI.T("Conta ChatGPT");
      Visual.Moldura(this,tema);
      continuar=new Comando(tema,true);sair=new Comando(tema,false,true);
      fechar=new Comando(tema);uso=new Comando(tema,false,true);
      AutoScaleMode=AutoScaleMode.None;
      principal=Visual.Titulo(22*escala);explicacao=Visual.Face(15*escala,false);
      nota=Visual.Face(14*escala,false);acao=Visual.Face(14.5f*escala,true);
      Font=nota;
      BackColor=tema.bg;ForeColor=tema.fg;StartPosition=FormStartPosition.CenterScreen;
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
      ShowIcon=false;AutoScroll=true;
      DoubleBuffered=true;
      ClientSize=new Size(D(largura),D(altura));
      Texto(titulo,R(63,12,391,42),tema.ink,principal);
      Texto(corpo,R(21,63,434,69),tema.muted,explicacao);
      contas=new ListaVisual(tema,escala){AccessibleName=UI.T("Conta do ChatGPT"),IntegralHeight=false,DropDownHeight=D(138)};
      contas.Bounds=R(24,225,428,36);
      contas.SelectedIndexChanged+=(s,e)=>Botoes();
      Controls.Add(contas);
      Texto(passo,R(21,223,434,38),tema.fg,acao);
      Texto(estado,R(48,159,404,61),tema.sub,nota);
      Botao(continuar,UI.T("Continuar com ChatGPT"),24,272,428);
      Botao(sair,UI.T("Desconectar"),24,325,122);
      Botao(uso,UI.T("Gerenciar uso"),154,325,144);
      Botao(fechar,UI.T("Fechar"),332,325,120);
      uso.Click+=(s,e)=>TraduzApp.GerenciarUso();
      continuar.Click+=(s,e)=>{
        if(confirmar){Confirmar();return;}
        if(Selecionada!=null&&Selecionada==Conta.Ativa&&Conta.Conectada){Close();return;}
        Executar(false);
      };
      sair.Click+=(s,e)=>Executar(true);
      fechar.Click+=(s,e)=>{if(operacao!=null)operacao.Cancel();else Close();};
      FormClosing+=(s,e)=>{
        if(operacao!=null&&e.CloseReason==CloseReason.UserClosing){
          encerrando=true;e.Cancel=true;operacao.Cancel();return;
        }
        if(confirmar)Preferencia.Gravar(Marcador,"1");
      };
      Shown+=(s,e)=>{
        var area=Screen.FromControl(this).WorkingArea;
        if(Height>area.Height||Width>area.Width){
          AutoScrollMinSize=ClientSize;
          Size=new Size(Math.Min(Width+SystemInformation.VerticalScrollBarWidth,area.Width),Math.Min(Height,area.Height));
          CenterToScreen();
        }
      };
      foreach(var rotulo in new[]{titulo,corpo,estado,passo})
        rotulo.TextChanged+=(s,e)=>Acomodar((Label)s);
      Atualizar(null);
    }
    protected override void OnPaint(PaintEventArgs e){
      base.OnPaint(e);
      var g=e.Graphics;float z=escala;
      g.TranslateTransform(AutoScrollPosition.X,AutoScrollPosition.Y);
      Visual.Cena(g,new Rectangle(0,0,D(largura),D(faixa)+extraFaixa),tema,z);
      Visual.Selo(g,D(22),D(17),D(33));
      g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      using(var pen=Visual.Stroke(estado.ForeColor,1.5f*z)){
        float topo=estado.Top-AutoScrollPosition.Y+3*z;
        g.DrawEllipse(pen,25*z,topo,15*z,15*z);
        if(estado.ForeColor==tema.gold&&!SystemInformation.HighContrast){
          g.DrawLine(pen,32.5f*z,topo+4*z,32.5f*z,topo+8*z);
          g.DrawLine(pen,32.5f*z,topo+11*z,32.5f*z,topo+11.3f*z);
        }else{
          g.DrawLine(pen,32.5f*z,topo+7*z,32.5f*z,topo+11*z);
          g.DrawLine(pen,32.5f*z,topo+4*z,32.5f*z,topo+4.3f*z);
        }
      }
    }
    // O texto legal e os avisos podem ganhar linhas em outros idiomas.
    // Reserve o espaço adicional sem deslocar ações de volta durante a conexão.
    void Acomodar(Label rotulo){
      int h=TextRenderer.MeasureText(rotulo.Text,rotulo.Font,new Size(rotulo.Width,10000),
        TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak).Height;
      int extra=h-rotulo.Height;
      if(extra<=0)return;
      SuspendLayout();
      try{
        if(rotulo==titulo||rotulo==corpo)extraFaixa+=extra;
        foreach(Control c in Controls)if(c.Top>=rotulo.Bottom)c.Top+=extra;
        rotulo.Height=h;
        if(!Visible)ClientSize=new Size(D(largura),ClientSize.Height+extra);
        else{
          var area=Screen.FromControl(this).WorkingArea;
          if(Bottom+extra<=area.Bottom)Height+=extra;
          AutoScrollMinSize=new Size(D(largura),fechar.Bottom-AutoScrollPosition.Y+D(15));
        }
      }finally{ResumeLayout(true);}
      Invalidate();
    }
    void Texto(Label l,Rectangle r,Color cor,Font fonte){
      l.RightToLeft=Escrita.Direcao(UI.Codigo);
      l.Bounds=r;l.AutoSize=false;l.UseMnemonic=false;l.ForeColor=cor;l.Font=fonte;
      if(r.Top<D(faixa))l.BackColor=Color.Transparent;
      if(l==titulo||l==passo)l.TextAlign=ContentAlignment.MiddleLeft;
      if(l==estado)l.ForeColorChanged+=(s,e)=>Invalidate();
      Controls.Add(l);
    }
    void Botao(Button b,string nome,int x,int y,int w){
      b.Text=nome;b.Bounds=R(x,y,w,44);b.Font=acao;b.TabIndex=Controls.Count;
      Controls.Add(b);
    }
    protected override void Dispose(bool disposing){
      base.Dispose(disposing);
      if(disposing)foreach(var f in new[]{principal,explicacao,nota,acao})if(f!=null)f.Dispose();
    }
    string Selecionada {get{return contas.SelectedIndex<0?null:ids[contas.SelectedIndex];}}
    void Botoes(){
      bool atual=Selecionada!=null&&Selecionada==Conta.Ativa;
      continuar.Text=confirmar?UI.T("Entendi"):atual&&Conta.Conectada?UI.T("Concluir"):UI.T("Continuar com ChatGPT");
      sair.Visible=atual&&!confirmar;
      sair.Width=Math.Max(D(122),TextRenderer.MeasureText(sair.Text,acao,Size.Empty,Visual.Flags).Width+D(16));
      uso.Left=atual&&!confirmar?sair.Right+D(8):sair.Left;
      sair.Enabled=contas.Enabled=continuar.Enabled=operacao==null;
      fechar.Text=operacao==null?UI.T("Fechar"):UI.T("Cancelar");
      fechar.Width=Math.Max(D(100),TextRenderer.MeasureText(fechar.Text,acao,Size.Empty,Visual.Flags).Width+D(16));
      fechar.Left=continuar.Right-fechar.Width;
      uso.Width=Math.Min(fechar.Left-uso.Left-D(8),Math.Max(D(144),
        TextRenderer.MeasureText(uso.Text,acao,Size.Empty,Visual.Flags).Width+D(16)));
      // Nunca disparar autorização por Enter acidental na lista.
      AcceptButton=confirmar?continuar:null;
    }
    void Atualizar(string aviso){
      bool ok=Conta.Conectada;
      confirmar=ok&&!File.Exists(Marcador);
      titulo.Text=confirmar?UI.T("Tudo pronto"):ok?UI.T("Sua conta ChatGPT"):UI.T("Conecte o ChatGPT");
      corpo.Text=ok?UI.T("O Traduz é gratuito. Traduzir pode consumir a franquia ou os créditos do ChatGPT. Consulte os limites em Gerenciar uso."):
        UI.T("Use uma conta elegível para traduzir sem sair da conversa.\nOs pedidos podem consumir sua franquia ou seus créditos.");
      contas.Items.Clear();ids.Clear();
      string ativa=Conta.Ativa;
      foreach(var item in Conta.Listar()){
        ids.Add(item.Key);
        contas.Items.Add(item.Key==ativa?String.Format(UI.Cultura,UI.T("{0}   ·   atual"),item.Value):item.Value);
      }
      ids.Add(null);contas.Items.Add(ativa==null?UI.T("Adicionar conta"):UI.T("Usar outra conta"));
      contas.SelectedIndex=Math.Max(0,ids.IndexOf(ativa));
      contas.Visible=!confirmar&&ids.Count>1;
      passo.Visible=confirmar||ids.Count==1;
      passo.Text=confirmar?UI.T("Conta conectada"):UI.T("Você vai autorizar o acesso no navegador.");
      passo.ForeColor=confirmar?tema.blue:tema.fg;
      estado.ForeColor=aviso==null?tema.sub:tema.gold;
      estado.Text=aviso??(confirmar?primeiraTraducao??UI.T("Selecione uma frase e pressione o atalho indicado no menu do Traduz. Para trocar de idioma, use o ícone perto do relógio."):
        UI.T("A OpenAI recebe o texto selecionado e os termos do glossário que aparecem nele. Use apenas conteúdo autorizado."));
      Invalidate();
      Botoes();
      if(confirmar)continuar.Select();
    }
    void Confirmar(){
      if(!Preferencia.Gravar(Marcador,"1")){
        estado.ForeColor=tema.gold;estado.Text=UI.T("Não consegui salvar a confirmação neste computador. Você já pode fechar esta janela.");
        return;
      }
      confirmar=false;Close();
    }
    async void Executar(bool desconectar){
      if(operacao!=null)return;
      string id=Selecionada;
      string antes=Conta.Ativa;
      bool autorizada=Conta.Conectada;
      var fonte=operacao=new CancellationTokenSource();
      if(desconectar)fonte.CancelAfter(15000);
      Botoes();
      estado.ForeColor=tema.blue;
      estado.Text=desconectar?UI.T("Encerrando a sessão…"):UI.T("Conectando… Se o navegador abrir, conclua o acesso por lá e volte aqui.");
      string erro=null;
      try{
        await Task.Run(()=>{if(desconectar)Conta.Sair(id,fonte.Token);else Conta.Entrar(id,fonte.Token);});
      }catch(OperationCanceledException){erro=UI.T("Operação cancelada.");}
       catch(TraduzError e){erro=UI.T(e.Message);}
       catch(Exception){erro=UI.T("Não foi possível concluir o acesso. Tente novamente.");}
      finally{operacao=null;fonte.Dispose();}
      if(IsDisposed)return;
      Alterada|=antes!=Conta.Ativa||autorizada!=Conta.Conectada;
      Atualizar(erro);
      if(encerrando||(!desconectar&&erro==null&&!confirmar&&Conta.Conectada))Close();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys tecla){
      if(tecla==Keys.Escape&&!contas.DroppedDown){fechar.PerformClick();return true;}
      return base.ProcessCmdKey(ref msg,tecla);
    }
  }

  sealed partial class TraduzApp {
    readonly ToolStripMenuItem contaMenu=new ToolStripMenuItem(UI.T("Conta ChatGPT"));
    readonly ToolStripMenuItem usoMenu=new ToolStripMenuItem(UI.T("Gerenciar uso"));
    static bool limiteUso;
    internal static void GerenciarUso(){
#if !FLUXO
      try{Process.Start(new ProcessStartInfo("https://chatgpt.com/settings/usage"){UseShellExecute=true});}
      catch(Exception){MessageBox.Show(UI.T("Abra https://chatgpt.com/settings/usage no navegador."),"Traduz");return;}
#endif
      limiteUso=false;
    }
    void InstalarConta(){
      contaMenu.Click+=(s,e)=>{bandeja.Fechar();BoasVindas();};
      usoMenu.Click+=(s,e)=>{bandeja.Fechar();GerenciarUso();};
    }
    internal void BoasVindas(){SynchronizationContext.Current.Post(_=>AbrirConta(),null);}
    void AbrirConta(){
      if(quit||busy||configurando||warming)return;
      configurando=true;hint.Clear();painel.Recolher();UpdateTip();
      if(preCarga!=null){preCarga.Cancel();preCarga=null;}
      try{
        string guia=hot.Registered&&perfil.Valido?
          UI.F("Em um rascunho, selecione uma frase em {0} e pressione {1} para traduzir para {2}. Revise antes de enviar.",
            Linguas.Texto(perfil.Idiomas.Principal),hot.Atual,Linguas.Texto(perfil.Idiomas.Destino(segundo))):null;
        using(var acesso=new Acesso(Visual.Zoom(Cursor.Position),guia)){
          acesso.ShowDialog();
          if(quit)return;
          if(acesso.Alterada||engine.ContaMudou){
            painel.Limpar();Esquecer();engine.LimparConta();limiteUso=false;duracao=null;
            notice.Visible=false;tentativas=0;reconectarEm=0;
          }
        }
      }catch(Exception){if(!quit)hint.Set(3,"Não foi possível abrir a conta.","");}
      finally{
        configurando=false;
        if(!quit){
          Preparar(false);
          if(Conta.Conectada){
            AnteciparCatalogo();
            SugerirPratica();
          }
        }
      }
    }
  }
}
