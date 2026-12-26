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
    readonly ComboBox contas=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Conta do ChatGPT"};
    readonly List<string> ids=new List<string>();
    readonly Label titulo=new Label(),corpo=new Label(),estado=new Label(),passo=new Label();
    readonly Button continuar=new Button(),sair=new Button(),fechar=new Button(),uso=new Button();
    CancellationTokenSource operacao;
    bool confirmar;
    bool encerrando;
    static string Marcador {get{return Preferencia.Arquivo+".boasvindas";}}
    internal bool Alterada {get;private set;}
    internal Acesso(){
      Text="Traduz · Conta ChatGPT";
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
      Font=new Font("Segoe UI",10f);
      BackColor=tema.bg;ForeColor=tema.fg;StartPosition=FormStartPosition.CenterScreen;
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
      ShowIcon=false;AutoScroll=true;
      ClientSize=new Size(456,447);
      Texto(new Label{Text="TRADUZ    /    CONTA"},24,18,403,23,tema.mint,9,true);
      Texto(titulo,22,47,410,43,tema.fg,16,true);
      Texto(corpo,24,96,408,86,tema.sub,10,false);
      contas.SetBounds(24,191,408,32);contas.BackColor=tema.hover;contas.ForeColor=tema.fg;
      contas.FlatStyle=FlatStyle.Flat;contas.IntegralHeight=false;contas.DropDownHeight=138;
      contas.SelectedIndexChanged+=(s,e)=>Botoes();
      Controls.Add(contas);
      Texto(passo,24,191,408,32,tema.mint,10,true);
      Texto(estado,24,230,408,89,tema.sub,9.5f,false);
      Botao(continuar,"Continuar com ChatGPT",24,320,408,true);
      Botao(sair,"Desconectar",22,379,126,false);
      Botao(uso,"Gerenciar uso",152,379,146,false);
      Botao(fechar,"Fechar",310,379,122,false);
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
      Atualizar(null);
    }
    void Texto(Label l,int x,int y,int w,int h,Color cor,float tamanho,bool forte){
      l.SetBounds(x,y,w,h);l.AutoSize=false;l.UseMnemonic=false;l.ForeColor=cor;
      l.Font=new Font("Segoe UI",tamanho,forte?FontStyle.Bold:FontStyle.Regular);
      Controls.Add(l);
    }
    void Botao(Button b,string nome,int x,int y,int w,bool principal){
      b.Text=nome;b.FlatStyle=FlatStyle.Flat;b.SetBounds(x,y,w,44);b.Cursor=Cursors.Hand;
      b.FlatAppearance.BorderSize=principal||b==fechar?1:0;b.FlatAppearance.BorderColor=tema.edge;
      b.ForeColor=principal?tema.bg:tema.blue;b.BackColor=principal?tema.fg:tema.bg;
      if(principal)b.Font=new Font(Font,FontStyle.Bold);
      else b.FlatAppearance.MouseOverBackColor=tema.hover;
      Controls.Add(b);
    }
    string Selecionada {get{return contas.SelectedIndex<0?null:ids[contas.SelectedIndex];}}
    void Botoes(){
      bool atual=Selecionada!=null&&Selecionada==Conta.Ativa;
      continuar.Text=confirmar?"Entendi":atual&&Conta.Conectada?"Concluir":"Continuar com ChatGPT";
      sair.Visible=atual&&!confirmar;
      sair.Enabled=contas.Enabled=continuar.Enabled=operacao==null;
      fechar.Text=operacao==null?"Fechar":"Cancelar";
      // Nunca disparar autorização por Enter acidental na lista.
      AcceptButton=confirmar?continuar:null;
    }
    void Atualizar(string aviso){
      bool ok=Conta.Conectada;
      confirmar=ok&&!File.Exists(Marcador);
      titulo.Text=confirmar?"Você está usando seu plano":ok?"Usando plano ChatGPT":"Traduza sem sair da conversa";
      corpo.Text=ok?"Os pedidos elegíveis usam seu plano do ChatGPT ou créditos disponíveis. Revise os limites em Gerenciar uso. O Traduz é gratuito.":
        "Selecione um trecho e use o atalho para traduzir. Conecte uma conta elegível do ChatGPT. Os pedidos podem consumir seu plano ou créditos disponíveis.";
      contas.Items.Clear();ids.Clear();
      string ativa=Conta.Ativa;
      foreach(var item in Conta.Listar()){
        ids.Add(item.Key);contas.Items.Add(item.Value+(item.Key==ativa?"   ·   atual":""));
      }
      ids.Add(null);contas.Items.Add(ativa==null?"Adicionar conta":"Usar outra conta");
      contas.SelectedIndex=Math.Max(0,ids.IndexOf(ativa));
      contas.Visible=!confirmar&&ids.Count>1;
      passo.Visible=confirmar||ids.Count==1;
      passo.Text=confirmar?"Conta conectada":"A autorização acontece no navegador.";
      estado.ForeColor=aviso==null?tema.sub:tema.gold;
      estado.Text=aviso??(confirmar?"Selecione um trecho e use o atalho indicado na bandeja do Traduz. Para trocar o idioma, clique no ícone perto do relógio.":
        "A OpenAI recebe o trecho e os termos encontrados do glossário. Use somente conteúdo autorizado. O Windows protege a sessão.");
      Botoes();
      if(confirmar)continuar.Select();
    }
    void Confirmar(){
      if(!Preferencia.Gravar(Marcador,"1")){
        estado.ForeColor=tema.gold;estado.Text="Não consegui salvar a confirmação neste computador. Você já pode fechar esta janela.";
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
      estado.Text=desconectar?"Encerrando a sessão…":"Conectando… Se o navegador abrir, conclua o acesso por lá e volte aqui.";
      string erro=null;
      try{
        await Task.Run(()=>{if(desconectar)Conta.Sair(fonte.Token);else Conta.Entrar(id,fonte.Token);});
      }catch(OperationCanceledException){erro="Operação cancelada.";}
       catch(TraduzError e){erro=e.Message;}
       catch(Exception){erro="Não foi possível concluir o acesso. Tente novamente.";}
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
    readonly ToolStripMenuItem contaMenu=new ToolStripMenuItem("Conta ChatGPT");
    readonly ToolStripMenuItem usoMenu=new ToolStripMenuItem("Gerenciar uso");
    static bool limiteUso;
    internal static void GerenciarUso(){
#if !FLUXO
      try{Process.Start(new ProcessStartInfo("https://chatgpt.com/settings/usage"){UseShellExecute=true});}
      catch(Exception){MessageBox.Show("Abra https://chatgpt.com/settings/usage no navegador.","Traduz");return;}
#endif
      limiteUso=false;
    }
    void InstalarConta(){
      menu.Items.Insert(menu.Items.IndexOf(exitItem),contaMenu);
      menu.Items.Insert(menu.Items.IndexOf(exitItem),usoMenu);
      contaMenu.Click+=(s,e)=>{bandeja.Fechar();BoasVindas();};
      usoMenu.Click+=(s,e)=>{bandeja.Fechar();GerenciarUso();};
    }
    internal void BoasVindas(){SynchronizationContext.Current.Post(_=>AbrirConta(),null);}
    void AbrirConta(){
      if(quit||busy||configurando||warming)return;
      configurando=true;hint.Clear();painel.Recolher();UpdateTip();
      if(preCarga!=null){preCarga.Cancel();preCarga=null;}
      try{
        using(var acesso=new Acesso()){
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
