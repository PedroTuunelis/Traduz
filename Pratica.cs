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
    readonly Comando proximo;
    readonly Button sair;
    readonly Label atalho=new Label();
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
      DoubleBuffered=true;Visual.Moldura(this,tema);
      proximo=new Comando(tema,true);sair=new Comando(tema);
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
      por(titulo,64,19,300,35);por(passo,372,21,84,23);
      por(instrucao,24,66,432,44);
      atalho.Font=fontes[4];atalho.ForeColor=tema.mint;atalho.BackColor=tema.tint;
      atalho.TextAlign=ContentAlignment.MiddleCenter;
      atalho.Text=tecla??"";atalho.AccessibleName="Atalho para traduzir";
      int teclaLargura=Math.Min(242,(int)Math.Ceiling(TextRenderer.MeasureText(atalho.Text,atalho.Font).Width/escala)+22);
      por(atalho,24,65,teclaLargura,36);
      por(tipo,24,118,430,24);
      trecho.Multiline=true;trecho.ReadOnly=true;trecho.BorderStyle=BorderStyle.None;
      trecho.BackColor=tema.hover;trecho.ForeColor=SystemInformation.HighContrast?SystemColors.HighlightText:tema.fg;trecho.Font=fontes[3];
      trecho.AccessibleName="Frase fictícia de demonstração";
      por(trecho,40,161,400,28);por(estado,24,221,432,52);
      trecho.GotFocus+=(s,e)=>Invalidate();trecho.LostFocus+=(s,e)=>Invalidate();
      proximo.Font=sair.Font=fontes[4];
      por(sair,24,284,136,44);por(proximo,172,284,284,44);
      sair.Click+=(s,e)=>{
        if(etapa==0){DialogResult=DialogResult.Cancel;Close();return;}
        etapa=etapa==3?2:0;Atualizar();
      };
      trecho.TabIndex=0;sair.TabIndex=1;proximo.TabIndex=2;
      proximo.Click+=(s,e)=>Avançar();
      Scale(new SizeF(escala,escala));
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
      Visual.Mark(e.Graphics,24*escala,20*escala,30*escala);
      using(var feito=new SolidBrush(tema.mint))
      using(var restante=new SolidBrush(tema.edge)){
        for(int i=0;i<2;i++)
          using(var parte=Visual.Round((390+35*i)*escala,45*escala,31*escala,4*escala,2*escala))
            e.Graphics.FillPath(i==0||etapa>=2?feito:restante,parte);
      }
      using(var p=Visual.Round(24*escala,144*escala,432*escala,60*escala,10*escala))
      using(var fundo=new SolidBrush(tema.hover))
      using(var borda=new Pen(trecho.Focused?tema.focus:tema.edge,escala)){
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
      bool ensaiar=!traduzido&&tecla!=null;
      atalho.Visible=ensaiar;
      if(ensaiar)using(var r=Visual.Round(0,0,atalho.Width,atalho.Height,8*escala))atalho.Region=new Region(r);
      proximo.Principal=!ensaiar;
      int inicio=ensaiar?atalho.Right+(int)(12*escala):titulo.Left-(int)Math.Round(40*escala);
      instrucao.SetBounds(inicio,(int)Math.Round(61*escala),trecho.Right+(int)Math.Round(16*escala)-inicio,(int)Math.Round(48*escala));
      instrucao.TextAlign=ContentAlignment.MiddleLeft;
      instrucao.Text=traduzido?(recebida?"A tradução aparece abaixo. A mensagem recebida fica intacta.":"A tradução substituiu a seleção. Você decide quando enviar."):
        tecla==null?"O atalho está pausado ou ocupado. Use o botão para praticar.":"Use a tecla indicada para traduzir.";
      estado.Text=traduzido&&recebida?saida:traduzido?"Agora teste uma mensagem que alguém enviou.":"Prática local, sem usar sua cota do ChatGPT.";
      estado.ForeColor=traduzido&&recebida?tema.mint:tema.sub;
      estado.Font=traduzido&&recebida?fontes[3]:fontes[0];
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
