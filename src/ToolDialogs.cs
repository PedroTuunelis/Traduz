using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Traduz {
  // Superfícies auxiliares com o tema da bandeja. O rodapé permanece fora da rolagem.
  internal class Ferramentas:Form {
    protected readonly Visual.Theme tema=Visual.Theme.Current();
    protected readonly TableLayoutPanel pilha=new TableLayoutPanel();
    readonly FlowLayoutPanel rodape=new FlowLayoutPanel();
    readonly Font corpo,destaque,titulo;
    readonly float escala;
    protected int D(int n){return (int)Math.Round(n*escala);}
    protected Ferramentas(string nome,int largura,int altura){
      var area=Ancora.Capturar().Area;
      escala=Visual.Zoom(area.Location);
      Text=UI.T(nome);ShowInTaskbar=false;MinimizeBox=false;MaximizeBox=false;
      FormBorderStyle=FormBorderStyle.FixedDialog;AutoScaleMode=AutoScaleMode.None;
      corpo=Visual.Face(D(15),false);destaque=Visual.Face(D(15),true);titulo=Visual.Editorial(D(25));
      Font=corpo;BackColor=tema.bg;ForeColor=tema.fg;
      StartPosition=FormStartPosition.Manual;
      ClientSize=new Size(Math.Min(D(largura),area.Width-30),Math.Min(D(altura),area.Height-D(60)));
      Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
      var pagina=new Panel{AutoScroll=true,Dock=DockStyle.Fill};
      pilha.AutoSize=true;pilha.AutoSizeMode=AutoSizeMode.GrowAndShrink;pilha.Dock=DockStyle.Top;
      pilha.ColumnCount=1;pilha.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
      pilha.Padding=new Padding(D(20),D(12),D(20),D(10));
      rodape.Dock=DockStyle.Bottom;rodape.FlowDirection=FlowDirection.RightToLeft;
      rodape.AutoSize=true;rodape.Padding=new Padding(D(10));rodape.BackColor=tema.hover;
      pagina.Controls.Add(pilha);Controls.Add(pagina);Controls.Add(rodape);
      var cab=Rotulo(Text);cab.Font=titulo;Adicionar(cab);
      pilha.SizeChanged+=(s,e)=>{
        foreach(Control c in pilha.Controls)
          if(c is Label||c is CheckBox)c.MaximumSize=new Size(Math.Max(1,pilha.ClientSize.Width-pilha.Padding.Horizontal-c.Margin.Horizontal),0);
      };
    }
    protected Label Rotulo(string texto,bool forte=false){
      return new Label{Text=texto,UseMnemonic=false,AutoSize=true,ForeColor=forte?tema.fg:tema.sub,
        Font=forte?destaque:corpo,TextAlign=ContentAlignment.MiddleLeft};
    }
    protected Button Botao(string chave,bool principal=false){
      var b=new Button{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,UseMnemonic=false,Text=UI.T(chave),
        MinimumSize=new Size(D(82),D(34)),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
        Font=destaque,BackColor=principal?tema.mint:tema.bg,ForeColor=principal?tema.onMint:tema.fg,
        Padding=new Padding(D(9),D(2),D(9),D(2)),Margin=new Padding(D(4))};
      b.FlatAppearance.BorderColor=principal?tema.mint:tema.edge;b.FlatAppearance.MouseOverBackColor=principal?
        Visual.Mix(tema.mint,tema.bg,.12f):tema.hover;
      return b;
    }
    protected Button Final(string texto,DialogResult resultado,bool principal){
      var b=Botao(texto,principal);b.DialogResult=resultado;
      if(resultado==DialogResult.Cancel)CancelButton=b;
      rodape.Controls.Add(b);return b;
    }
    protected void Adicionar(Control c,int margem=5){
      c.Margin=new Padding(D(3),D(margem),D(3),D(3));c.Dock=DockStyle.Top;
      int i=pilha.RowCount++;pilha.RowStyles.Add(new RowStyle(SizeType.AutoSize));pilha.Controls.Add(c,0,i);
    }
    protected void Par(Control a,Control b){
      var linha=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,RowCount=1};
      linha.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));linha.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
      linha.RowStyles.Add(new RowStyle(SizeType.AutoSize));
      a.Dock=b.Dock=DockStyle.Top;
      linha.Controls.Add(a,0,0);linha.Controls.Add(b,1,0);Adicionar(linha,2);
    }
    protected TextBox Caixa(){
      return new TextBox{Font=corpo,BackColor=tema.hover,ForeColor=tema.fg,BorderStyle=BorderStyle.FixedSingle};
    }
    protected static string Linha(string texto){return Campo.Normal(texto).Replace("\n"," ");}
    internal static Ferramentas Copia(string texto){
      var f=new Ferramentas("Área de transferência",540,398);
      f.Adicionar(f.Rotulo(UI.T("Confira o texto antes de enviá-lo ao ChatGPT. A tradução abre no painel.")));
      var campo=f.Caixa();campo.Multiline=true;campo.ReadOnly=true;campo.ShortcutsEnabled=false;
      campo.Text=Campo.Normal(texto).Replace("\n","\r\n");campo.Height=f.D(180);campo.ScrollBars=ScrollBars.Vertical;
      campo.RightToLeft=Escrita.Direcao(Escrita.Original(texto));campo.Select(0,0);f.Adicionar(campo,12);
      f.Final("Traduzir",DialogResult.OK,true);var cancelar=f.Final("Cancelar",DialogResult.Cancel,false);
      f.Shown+=(s,e)=>cancelar.Focus();
      return f;
    }
    internal static Ferramentas Sobre(){
      var f=new Ferramentas("Sobre o Traduz",480,325);
      var versao=FileVersionInfo.GetVersionInfo(Application.ExecutablePath);
      var marca=new Panel{Height=f.D(60)};
      marca.Paint+=(s,e)=>{
        Visual.Mark(e.Graphics,0,f.D(5),f.D(48));
        TextRenderer.DrawText(e.Graphics,"Traduz  "+versao.FileVersion,f.destaque,new Point(f.D(62),f.D(6)),f.tema.fg);
        TextRenderer.DrawText(e.Graphics,"© 2026 Tuunelis",f.corpo,new Point(f.D(62),f.D(30)),f.tema.sub);
      };
      f.Adicionar(marca);f.Par(f.Link("GitHub",""),f.Link("Ver atualizações","/releases"));
      f.Par(f.Link("Privacidade","/blob/main/docs/PRIVACY.md"),f.Link("Suporte","/blob/main/SUPPORT.md"));
      f.Final("Fechar",DialogResult.Cancel,true);return f;
    }
    Button Link(string nome,string caminho){
      var b=Botao(nome);
      b.Click+=(s,e)=>{
        try{Process.Start(new ProcessStartInfo("https://github.com/PedroTuunelis/Traduz"+caminho){UseShellExecute=true});}
        catch(Exception){MessageBox.Show(this,UI.T("Não foi possível abrir o link."),"Traduz");}
      };
      return b;
    }
    internal static long? Buscar(Recentes dados,Func<bool> fechar){
      using(var f=new Ferramentas("Buscar no histórico",580,415))
      using(var validade=new Timer{Interval=500}){
        var busca=f.Caixa();f.Adicionar(busca);
        var lista=new ListBox{BackColor=f.tema.hover,ForeColor=f.tema.fg,BorderStyle=BorderStyle.None,
          IntegralHeight=false,Height=f.D(185),HorizontalScrollbar=true};
        f.Adicionar(lista,12);
        var abrir=f.Final("Retomar",DialogResult.OK,true);f.AcceptButton=abrir;
        f.Final("Cancelar",DialogResult.Cancel,false);
        var ids=new List<long>();
        Action carregar=()=>{
          if(fechar()){f.DialogResult=DialogResult.Cancel;return;}
          lista.BeginUpdate();
          try{
            ids.Clear();lista.Items.Clear();
            foreach(var item in dados.Filtrar(busca.Text)){
              ids.Add(item.Id);
              lista.Items.Add(item.Hora+"    "+item.Lista.Idioma+"    "+Linha(item.Lista.Original));
            }
            if(ids.Count==0)lista.Items.Add(UI.T("Nenhum resultado"));else lista.SelectedIndex=0;
            abrir.Enabled=ids.Count>0;
          }finally{lista.EndUpdate();}
        };
        busca.TextChanged+=(s,e)=>carregar();
        lista.DoubleClick+=(s,e)=>{if(abrir.Enabled&&lista.SelectedIndex>=0)abrir.PerformClick();};
        validade.Tick+=(s,e)=>{
          if(fechar()){f.DialogResult=DialogResult.Cancel;return;}
          if(dados.Filtrar(busca.Text).Length!=ids.Count)carregar();
        };
        carregar();validade.Start();
        if(f.ShowDialog()==DialogResult.OK&&lista.SelectedIndex>=0&&lista.SelectedIndex<ids.Count&&!fechar())return ids[lista.SelectedIndex];
        return null;
      }
    }
    protected override void Dispose(bool disposing){
      base.Dispose(disposing);
      if(disposing){corpo.Dispose();destaque.Dispose();titulo.Dispose();}
    }
  }

  internal sealed class Ajustes:Ferramentas {
    readonly Extras novo;
    readonly string[] codigos=Linguas.Codigos;
    readonly List<Tecla> atalhos=new List<Tecla>{null};
    readonly ComboBox programas,idioma,tom,contexto;
    readonly Label aviso;
    readonly string padrao;
    internal Ajustes(Extras atual,Perfil perfil,Func<Extras,string> salvar):base("Mais opções",610,700){
      novo=atual.Clonar();padrao=perfil.Idiomas.Segundo;
      Adicionar(Rotulo(UI.T("As mudanças desta janela são salvas separadamente.")));
      var revisar=Opcao("Revisar antes de substituir",novo.Revisar);
      var automatico=Opcao("Reduzir o esforço em textos simples",novo.Automatico);
      Adicionar(Rotulo(UI.T("Atalhos extras"),true),13);
      foreach(var mod in new[]{Keys.Control|Keys.Shift,Keys.Control|Keys.Alt})
        foreach(var k in new[]{Keys.E,Keys.T,Keys.D,Keys.L,Keys.J,Keys.K,Keys.F8,Keys.F9}){
          Tecla tecla;string erro;
          if(Tecla.Tentar(mod|k,out tecla,out erro))atalhos.Add(tecla);
        }
      foreach(var t in new[]{atual.Segunda,atual.Copia})
        if(t!=null&&!atalhos.Exists(a=>Extras.Iguais(a,t)))atalhos.Add(t);
      var segundo=Atalhos(novo.Segunda);var copia=Atalhos(novo.Copia);
      Par(Rotulo(UI.T("Segundo destino")+" · "+padrao),Rotulo(UI.T("Área de transferência")));
      Par(segundo,copia);
      Adicionar(Rotulo(UI.T("Perfis por aplicativo"),true),14);
      Adicionar(Rotulo(UI.T("O perfil vale para todo o aplicativo, inclusive todas as abas do navegador.")));
      Par(Rotulo(UI.T("Executável")),Rotulo(UI.T("Idioma de destino")));
      programas=CaixaLista();programas.DropDownStyle=ComboBoxStyle.DropDown;programas.MaxLength=124;
      idioma=CaixaLista();foreach(string cod in codigos)idioma.Items.Add(Linguas.Nome(cod));
      Par(programas,idioma);
      Par(Rotulo(UI.T("Tom inicial")),Rotulo(UI.T("Contexto")));
      tom=CaixaLista();foreach(var t in Regra.Tons)tom.Items.Add(UI.T(t));
      contexto=CaixaLista();foreach(var c in Perfil.Contextos)contexto.Items.Add(UI.T(c));
      Par(tom,contexto);
      var remover=Botao("Remover");var aplicar=Botao("Aplicar perfil");Par(remover,aplicar);
      aviso=Rotulo(atual.Invalido?UI.T("Confira os perfis e atalhos em Mais opções."):
        UI.T("Informe o nome de um aplicativo, como Discord.exe."));
      aviso.ForeColor=tema.blue;Adicionar(aviso);
      Atualizar(null);
      programas.SelectedIndexChanged+=(s,e)=>Selecionar();
      remover.Click+=(s,e)=>{novo.Regras.Remove(programas.Text.Trim());Atualizar(null);aviso.Text="";};
      aplicar.Click+=(s,e)=>{if(AdicionarPerfil())Atualizar(null);};
      var pronto=Final("Salvar",DialogResult.None,true);Final("Cancelar",DialogResult.Cancel,false);
      pronto.Click+=(s,e)=>{
        if(!String.IsNullOrWhiteSpace(programas.Text)&&!AdicionarPerfil())return;
        novo.Revisar=revisar.Checked;novo.Automatico=automatico.Checked;
        novo.Segunda=atalhos[segundo.SelectedIndex];novo.Copia=atalhos[copia.SelectedIndex];
        string erro=salvar(novo);
        if(erro!=null){Avisar(UI.T(erro));return;}
        DialogResult=DialogResult.OK;
      };
    }
    void Avisar(string texto){
      aviso.Text=texto;
      ((ScrollableControl)pilha.Parent).ScrollControlIntoView(aviso);
    }
    void Selecionar(){
      var r=novo.Procurar(programas.Text.Trim());
      idioma.SelectedIndex=Array.IndexOf(codigos,r==null?padrao:r.Destino);
      tom.SelectedIndex=r==null?0:Array.IndexOf(Regra.Tons,r.Tom);
      contexto.SelectedIndex=r==null?0:Array.IndexOf(Perfil.Contextos,r.Contexto);
    }
    void Atualizar(string selecionado){
      programas.Items.Clear();programas.Text="";
      foreach(var nome in novo.Regras.Keys)programas.Items.Add(nome);
      programas.SelectedIndex=selecionado==null?-1:programas.Items.IndexOf(selecionado);Selecionar();
    }
    bool AdicionarPerfil(){
      var regra=new Regra(programas.Text,codigos[idioma.SelectedIndex],Regra.Tons[tom.SelectedIndex],Perfil.Contextos[contexto.SelectedIndex]);
      if(!regra.Valida){Avisar(UI.T("Informe o nome de um aplicativo, como Discord.exe."));return false;}
      if(novo.Regras.Count>=64&&!novo.Regras.ContainsKey(regra.Programa)){
        Avisar(UI.T("Confira os perfis e atalhos em Mais opções."));return false;
      }
      novo.Regras[regra.Programa]=regra;
      Avisar(regra.Programa+"  ·  "+regra.Destino+"  ·  "+UI.T(regra.Tom)+"  ·  "+UI.T(regra.Contexto));return true;
    }
    CheckBox Opcao(string nome,bool marcado){
      var c=new CheckBox{Text=UI.T(nome),Checked=marcado,AutoSize=true,UseMnemonic=false,FlatStyle=FlatStyle.Standard};
      Adicionar(c);return c;
    }
    ComboBox CaixaLista(){
      return new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=tema.hover,
        ForeColor=tema.fg,IntegralHeight=true,MaxDropDownItems=9};
    }
    ComboBox Atalhos(Tecla atual){
      var c=CaixaLista();
      foreach(var t in atalhos)c.Items.Add(t==null?UI.T("Nenhum"):t.ToString());
      c.SelectedIndex=atual==null?0:atalhos.FindIndex(a=>Extras.Iguais(a,atual));
      return c;
    }
  }
}
