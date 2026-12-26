using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Traduz {
  // Uma demonstração em memória. Não lê outros aplicativos, histórico ou conta.
  internal sealed class Pratica : Form {
    readonly Visual.Theme tema=Visual.Theme.Current();
    readonly TextBox trecho=new TextBox();
    readonly Label titulo=new Label(),instrucao=new Label(),estado=new Label(),tipo=new Label(),passo=new Label();
    readonly Button proximo=new Button(),sair=new Button();
    readonly bool ingles;
    readonly string tecla;
    readonly float escala;
    readonly Font[] fontes;
    int etapa;
    internal int Etapa{get{return etapa;}}
    internal string Texto{get{return trecho.Text;}}
    internal Pratica(string tecla,bool ingles)
      :this(tecla,ingles,Screen.FromPoint(Cursor.Position).WorkingArea,Visual.Zoom(Cursor.Position)){}
    internal Pratica(string tecla,bool ingles,Rectangle area,float zoom){
      this.ingles=ingles;this.tecla=tecla;
      Text="Traduz · Praticar atalho";StartPosition=FormStartPosition.CenterScreen;
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=ShowIcon=false;
      AutoScaleMode=AutoScaleMode.None;
      escala=Math.Min(zoom,Math.Min((area.Width-32)/480f,(area.Height-65)/352f));
      ClientSize=new Size(480,352);BackColor=tema.bg;ForeColor=tema.fg;KeyPreview=true;
      fontes=new[]{Visual.Face(15*escala,false),Visual.Face(22*escala,true),Visual.Face(13*escala,true),
        Visual.Face(17*escala,false),Visual.Face(15*escala,true)};
      Font=fontes[0];titulo.Font=fontes[1];titulo.ForeColor=tema.fg;
      tipo.Font=passo.Font=fontes[2];tipo.ForeColor=tema.mint;
      passo.ForeColor=tema.sub;passo.TextAlign=ContentAlignment.MiddleRight;
      estado.ForeColor=instrucao.ForeColor=tema.sub;
      Action<Control,int,int,int,int> por=(c,x,y,w,h)=>{
        c.SetBounds(x,y,w,h);
        if(c is Label)((Label)c).UseMnemonic=false;
        Controls.Add(c);
      };
      por(titulo,24,19,343,35);por(passo,372,21,84,23);
      por(instrucao,24,59,430,47);
      por(tipo,24,112,430,25);
      trecho.Multiline=true;trecho.ReadOnly=true;trecho.BorderStyle=BorderStyle.None;
      trecho.BackColor=tema.hover;trecho.ForeColor=SystemInformation.HighContrast?SystemColors.HighlightText:tema.fg;trecho.Font=fontes[3];
      trecho.AccessibleName="Frase fictícia de demonstração";
      por(trecho,36,150,408,26);por(estado,24,206,432,64);
      foreach(var b in new[]{sair,proximo}){
        b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.BackColor=b==sair?tema.hover:tema.mint;
        b.ForeColor=b==sair?(SystemInformation.HighContrast?SystemColors.HighlightText:tema.fg):tema.bg;
        b.Font=fontes[4];
        b.Cursor=Cursors.Hand;
      }
      por(sair,24,284,168,44);por(proximo,204,284,252,44);
      sair.Click+=(s,e)=>{
        if(etapa==0){DialogResult=DialogResult.Cancel;Close();return;}
        etapa=etapa==3?2:0;Atualizar();
      };
      trecho.TabIndex=0;sair.TabIndex=1;proximo.TabIndex=2;
      proximo.Click+=(s,e)=>Avançar();
      Scale(new SizeF(escala,escala));
      foreach(var b in new[]{sair,proximo})
        using(var p=Visual.Round(0,0,b.Width,b.Height,8*escala))b.Region=new Region(p);
      Shown+=(s,e)=>Atualizar();
      Atualizar();
    }
    protected override bool ProcessDialogKey(Keys keyData){
      if(keyData==Keys.Escape){DialogResult=DialogResult.Cancel;Close();return true;}
      return base.ProcessDialogKey(keyData);
    }
    protected override void OnPaint(PaintEventArgs e){
      base.OnPaint(e);
      e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      using(var feito=new SolidBrush(tema.mint))
      using(var restante=new SolidBrush(tema.edge)){
        for(int i=0;i<2;i++)
          using(var parte=Visual.Round((390+35*i)*escala,45*escala,31*escala,4*escala,2*escala))
            e.Graphics.FillPath(i==0||etapa>=2?feito:restante,parte);
      }
      using(var p=Visual.Round(24*escala,137*escala,432*escala,52*escala,8*escala))
      using(var fundo=new SolidBrush(tema.hover))
      using(var borda=new Pen(tema.edge,escala)){
        e.Graphics.FillPath(fundo,p);e.Graphics.DrawPath(borda,p);
      }
    }
    protected override void Dispose(bool disposing){
      base.Dispose(disposing);
      if(disposing&&fontes!=null)foreach(var f in fontes)f.Dispose();
    }
    void Atualizar(){
      bool recebida=etapa>=2,traduzido=etapa%2==1;
      titulo.Text=recebida?"Leia uma mensagem":"Traduza um rascunho";
      passo.Text=recebida?"2 de 2":"1 de 2";
      tipo.Text=recebida?"Mensagem em espanhol":traduzido?(ingles?"Inglês":"Espanhol"):"Rascunho em português";
      string entrada=recebida?"¿Puedes revisar la propuesta hoy?":"Podemos conversar amanhã?";
      string saida=recebida?"Você pode revisar a proposta hoje?":
        ingles?"Can we talk tomorrow?":"¿Podemos hablar mañana?";
      trecho.Text=traduzido&&!recebida?saida:entrada;
      instrucao.Text=traduzido?(recebida?"A mensagem continua intacta. A tradução aparece separada.":"O trecho mudou no próprio campo. Revise antes de enviar."):
        tecla==null?"O atalho está pausado ou ocupado. Use o botão para praticar.":"A frase já está selecionada. Pressione "+tecla+".";
      estado.Text=traduzido&&recebida?saida:traduzido?"O Traduz não envia mensagens. Experimente agora o modo de leitura.":
        "Esta simulação funciona no computador e não consome sua cota.";
      estado.ForeColor=traduzido&&recebida?tema.mint:tema.sub;
      estado.Font=traduzido&&recebida?fontes[3]:fontes[0];
      Invalidate();
      proximo.Text=etapa==3?"Concluir":etapa==1?"Testar mensagem":"Simular tradução";
      sair.Text=etapa==0?"Fechar":"Voltar";
      trecho.AccessibleDescription=instrucao.Text;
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
