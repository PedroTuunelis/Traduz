using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Traduz {
  internal sealed class Opcoes:Form {
    internal string Tom{get;private set;}
    internal string Provedor{get;private set;}
    internal string Modelo{get;private set;}
    internal string Esforco{get;private set;}
    internal Tecla AtalhoEscolhido{get;private set;}
    readonly Visual.Theme t=Visual.Theme.Current();
    readonly float z;
    readonly Font titulo,corpo,detalhe;
    readonly ComboBox modelos,niveis,regiao,contexto;
    readonly TextBox glossario;
    readonly CheckBox automatico,discreto,extras,historico,iniciar;
    readonly Label estadoGlossario,estadoModelo;
    readonly Panel abas;
    readonly List<Control>[] paginas={new List<Control>(),new List<Control>(),new List<Control>()};
    int pagina;
    readonly Dictionary<string,string> porModelo=new Dictionary<string,string>();
    readonly List<string[]> opcoes=new List<string[]>();
    readonly List<string> ids=new List<string>();
    readonly Button salvar,gravar,restaurar,gerenciar;
    readonly Label dica;
    bool gravando,glossarioValido;
    string aviso;
    readonly bool conectada;
    const int largura=480,linhaAtalho=366,rodape=452,altura=rodape+60;
    int D(int n){return (int)Math.Round(n*z);}
    Rectangle R(int x,int y,int w,int h){return Rectangle.FromLTRB(D(x),D(y),D(x+w),D(y+h));}

    internal Opcoes(string tom,string provedor,string modelo,string esforco,string[][] catalogo,string aviso,
                    Tecla atalho=null,Func<Tecla,string> salvarAtalho=null,Perfil perfil=null)
      :this(Rectangle.Empty,0,tom,provedor,modelo,esforco,catalogo,aviso,atalho,salvarAtalho,perfil){}
    internal Opcoes(Rectangle area,float escala,string tom,string provedor,string modelo,string esforco,
                    string[][] catalogo,string aviso,Tecla atalho=null,Func<Tecla,string> salvarAtalho=null,Perfil perfil=null){
      Text="Traduz · Preferências";AutoScaleMode=AutoScaleMode.None;
      FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
      DoubleBuffered=true;BackColor=t.bg;ForeColor=t.fg;
      if(area.IsEmpty){
        var ponto=Cursor.Position;
        area=Screen.FromPoint(ponto).WorkingArea;escala=Visual.Zoom(ponto);
      }
      z=Math.Min(escala,Math.Min((area.Width-8)/(float)largura,(area.Height-8)/(float)altura));
      titulo=Visual.Face(18*z,true);corpo=Visual.Face(14*z,true);detalhe=Visual.Face(13*z,false);
      Font=corpo;
      conectada=Conta.Conectada;
      this.aviso=aviso;
      Tom=Array.IndexOf(new[]{"Natural","Profissional","Informal","Direto"},tom)>=0?tom:"Natural";
      Provedor="ChatGPT";
      abas=Grupo("Seções",58,new[]{"Geral","Tradução","Sistema"},"Geral",v=>Exibir(v=="Geral"?0:v=="Tradução"?1:2));
      abas.AccessibleDescription="Ctrl + Tab troca de seção.";
      int inicio=Controls.Count;
      modelos=new ListaVisual(this);niveis=new ListaVisual(this);
      var conta=Descricao(conectada?"Usando plano ChatGPT":"ChatGPT desconectado",109,36);
      conta.Name="Plano";conta.Font=corpo;conta.ForeColor=t.fg;
      conta.Bounds=R(36,109,260,36);conta.TextAlign=ContentAlignment.MiddleLeft;
      if(conectada){
        gerenciar=Botao("Gerenciar uso",302,109,156);
        gerenciar.Name="GerenciarUso";
        gerenciar.Click+=(s,e)=>TraduzApp.GerenciarUso();
      }
      Lista(modelos,"Modelo",22,181,266);
      Lista(niveis,"Esforço",302,181,156);
      estadoModelo=Descricao("",222,40);estadoModelo.Name="EstadoModelo";
      Grupo("Tom inicial",288,new[]{"Natural","Profissional","Informal","Direto"},Tom,v=>Tom=v);
      modelos.SelectedIndexChanged+=(s,e)=>AtualizarEsforcos();
      niveis.SelectedIndexChanged+=(s,e)=>{
        Validar();
        if(Modelo!=null&&Esforco!=null)porModelo[Modelo]=Esforco;
      };
      AtalhoEscolhido=atalho??Tecla.Padrao;
      gravar=Botao("",22,linhaAtalho,266);
      gravar.Name="Atalho";
      gravar.Click+=(s,e)=>{if(gravando)CancelarGravacao();else GravarAtalho();};
      gravar.Leave+=(s,e)=>CancelarGravacao();
      Deactivate+=(s,e)=>CancelarGravacao();
      restaurar=Botao("Restaurar "+Tecla.Padrao,302,linhaAtalho,156);
      restaurar.Name="Restaurar";
      restaurar.Click+=(s,e)=>{AtalhoEscolhido=Tecla.Padrao;ExibirAtalho(false);};
      dica=Descricao("",linhaAtalho+42,40);dica.Name="DicaAtalho";
      Guardar(0,inicio);
      inicio=Controls.Count;
      if(perfil==null)perfil=new Perfil();
      regiao=new ListaVisual(this);contexto=new ListaVisual(this);
      Lista(regiao,"Espanhol",22,139,156);Lista(contexto,"Contexto",192,139,266);
      regiao.Items.AddRange(Perfil.Regioes);regiao.SelectedItem=perfil.Regiao;
      contexto.Items.AddRange(Perfil.Contextos);contexto.SelectedItem=perfil.Contexto;
      automatico=Marcar("Ajustar a formalidade ao contexto",187,perfil.Formalidade);
      Descricao("Aplica-se ao tom Natural.",214,22);
      glossario=new TextBox{Name="Glossário",AccessibleName="Termos a preservar, um por linha",Multiline=true,
        ScrollBars=ScrollBars.Vertical,AcceptsReturn=true,WordWrap=false,MaxLength=0,
        BorderStyle=BorderStyle.FixedSingle,Font=detalhe,TabIndex=Controls.Count,ForeColor=t.fg,
        BackColor=SystemInformation.HighContrast?t.bg:t.hover,Bounds=R(22,273,436,rodape-339),
        Text=perfil.Glossario.Replace("\n","\r\n")};
      Controls.Add(glossario);
      estadoGlossario=Descricao("",rodape-58,20);
      Descricao("Os termos ficam neste PC e são enviados ao ChatGPT.",rodape-36,34);
      glossario.TextChanged+=(s,e)=>Validar();
      Guardar(1,inicio);
      inicio=Controls.Count;
      extras=Marcar("Ativar atalhos adicionais",113,perfil.Extras);
      Descricao("Ctrl + Alt + F7   Espanhol\r\nCtrl + Alt + F9   Corrigir",144,42).Width=D(210);
      var direita=Descricao("Ctrl + Alt + F8   Inglês\r\nCtrl + Alt + F10   Desfazer",144,42);
      direita.Bounds=R(240,144,218,42);
      Descricao("Para desfazer, selecione a última tradução.",188,24);
      discreto=Marcar("Modo discreto",233,perfil.Discreto);
      Descricao("Oculta avisos de sucesso no rascunho.",261,24);
      historico=Marcar("Manter histórico e reutilizar traduções",307,perfil.Historico);
      Descricao("Só na memória, por até 5 minutos.",335,24);
      iniciar=Marcar("Iniciar o Traduz com o Windows",381,perfil.Iniciar);
      Guardar(2,inicio);
      var cancelar=Botao("Cancelar",242,rodape+12,100);
      cancelar.DialogResult=DialogResult.Cancel;CancelButton=cancelar;
      salvar=Botao("Salvar",350,rodape+12,108);
      AcceptButton=salvar;
      salvar.Click+=(s,e)=>{
        var mod=AtalhoEscolhido.Combinacao&Keys.Modifiers;
        int vk=AtalhoEscolhido.Virtual;
        if(extras.Checked&&mod==(Keys.Control|Keys.Alt)&&vk>=(int)Keys.F7&&vk<=(int)Keys.F10){
          Ir(0);ExibirAtalho(false,"O atalho já é usado pelos atalhos adicionais.");gravar.Focus();return;
        }
        string erro=salvarAtalho==null?null:salvarAtalho(AtalhoEscolhido);
        if(!String.IsNullOrEmpty(erro)){Ir(0);ExibirAtalho(false,erro);gravar.Focus();return;}
        DialogResult=DialogResult.OK;
      };
      var fechar=Botao("Fechar",424,11,34);
      fechar.DialogResult=DialogResult.Cancel;
      ClientSize=new Size(D(largura),D(altura));
      Location=new Point(area.X+(area.Width-Width)/2,area.Y+(area.Height-Height)/2);
      using(var p=Visual.Round(0,0,Width,Height,D(14)))Region=new Region(p);
      CarregarModelos(catalogo,provedor,modelo,esforco);
      Exibir(0);
      ExibirAtalho(false);
    }
    void Guardar(int secao,int inicio){
      for(int i=inicio;i<Controls.Count;i++)paginas[secao].Add(Controls[i]);
    }
    void Ir(int secao){
      var alvo=(RadioButton)abas.Controls[secao];alvo.Checked=true;alvo.Focus();
    }
    void Exibir(int secao){
      CancelarGravacao();pagina=secao;
      SuspendLayout();
      try{
        for(int i=0;i<paginas.Length;i++)foreach(Control c in paginas[i])c.Visible=i==secao;
      }finally{ResumeLayout(true);}
      Invalidate();
    }
    Label Descricao(string texto,int y,int h){
      var l=new Label{Font=detalhe,Bounds=R(20,y,440,h),Text=texto,ForeColor=t.sub,UseMnemonic=false,AutoEllipsis=true};
      Controls.Add(l);return l;
    }
    CheckBox Marcar(string texto,int y,bool ativo){
      var c=new CheckBox{Text=texto,AccessibleName=texto,TabIndex=Controls.Count,Checked=ativo,
        Bounds=R(22,y,436,26),Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
      Controls.Add(c);return c;
    }
    internal Perfil NovoPerfil(){
      return new Perfil(Provedor,Modelo,Esforco,Tom,regiao.Text,contexto.Text,glossario.Text,
        automatico.Checked,discreto.Checked,extras.Checked,historico.Checked,iniciar.Checked);
    }
    internal void GravarAtalho(){
      if(pagina!=0)Ir(0);
      gravar.Focus();
      ExibirAtalho(true);
    }
    void ExibirAtalho(bool capturar,string erro=null){
      gravando=capturar;
      gravar.Text=gravando?"Pressione as teclas…":AtalhoEscolhido.ToString();
      gravar.AccessibleName="Atalho global, "+gravar.Text;
      restaurar.Enabled=AtalhoEscolhido.Combinacao!=Tecla.Padrao.Combinacao;
      dica.ForeColor=erro!=null?t.gold:t.sub;
      dica.Text=erro??(gravando?"Use Ctrl ou Alt com outra tecla. Esc cancela.":"Clique no atalho para alterá-lo.");
      gravar.AccessibleDescription=dica.Text;
      Validar();
    }
    void CancelarGravacao(){
      if(gravando)ExibirAtalho(false);
    }
    protected override bool ProcessCmdKey(ref Message m,Keys teclas){
      // Um Esc mantido pressionado não deve também fechar a janela.
      Keys codigo=teclas&Keys.KeyCode;
      if(codigo==Keys.Escape&&(m.LParam.ToInt64()&0x40000000)!=0)return true;
      if(!gravando){
        if(teclas==(Keys.Control|Keys.Tab)||teclas==(Keys.Control|Keys.Shift|Keys.Tab)){
          Ir((pagina+((teclas&Keys.Shift)==0?1:2))%3);return true;
        }
        if(teclas==(Keys.Control|Keys.S)){salvar.PerformClick();return true;}
        return base.ProcessCmdKey(ref m,teclas);
      }
      switch(codigo){
        case Keys.Escape:CancelarGravacao();return true;
        case Keys.ControlKey:case Keys.LControlKey:case Keys.RControlKey:
        case Keys.ShiftKey:case Keys.LShiftKey:case Keys.RShiftKey:
        case Keys.Menu:case Keys.LMenu:case Keys.RMenu:return true;
      }
      Tecla nova;string erro;
      if(Tecla.Tentar(teclas,out nova,out erro)){
        AtalhoEscolhido=nova;
        ExibirAtalho(false);
      }else ExibirAtalho(true,erro);
      return true;
    }
    internal void ReceberModelos(string[][] catalogo,string erro,Perfil atual){
      if(IsDisposed||Disposing||modelos.Enabled)return;
      aviso=erro;
      modelos.BeginUpdate();niveis.BeginUpdate();
      try{
        modelos.SelectedIndex=-1;niveis.SelectedIndex=-1;
        modelos.Items.Clear();niveis.Items.Clear();ids.Clear();opcoes.Clear();
        Modelo=Esforco=null;
        CarregarModelos(catalogo,atual.Conta,atual.Modelo,atual.Esforco);
        Validar();
      }finally{niveis.EndUpdate();modelos.EndUpdate();}
    }
    void CarregarModelos(string[][] catalogo,string provedor,string modelo,string esforco){
      if(conectada&&catalogo!=null)foreach(var r in catalogo){
        if(r==null||r.Length<4||r[0]!=Provedor||String.IsNullOrWhiteSpace(r[1])||String.IsNullOrWhiteSpace(r[3]))continue;
        opcoes.Add(r);modelos.Items.Add(String.IsNullOrWhiteSpace(r[2])?r[1]:r[2]);
      }
      modelos.Enabled=opcoes.Count>0;
      niveis.Enabled=false;
      if(provedor!=Provedor||String.IsNullOrEmpty(modelo))return;
      porModelo[modelo]=esforco;
      if(!modelos.Enabled&&new Perfil(provedor,modelo,esforco).Valido){
        // Sem catálogo, só o par já salvo pode ser mantido.
        opcoes.Add(new[]{Provedor,modelo,modelo,esforco});
        modelos.Items.Add(modelo.Replace("gpt-","GPT-"));
      }
      modelos.SelectedIndex=opcoes.FindIndex(r=>r[1]==modelo);
    }
    void AtualizarEsforcos(){
      Modelo=null;ids.Clear();niveis.Items.Clear();niveis.Enabled=false;
      if(modelos.SelectedIndex<0){Validar();return;}
      var r=opcoes[modelos.SelectedIndex];Modelo=r[1];
      string anterior;
      porModelo.TryGetValue(Modelo,out anterior);
      foreach(var item in r[3].Split(',')){
        string id=item.Trim();
        if(id.Length==0||ids.Contains(id))continue;
        ids.Add(id);niveis.Items.Add(Nome(id));
      }
      niveis.Enabled=modelos.Enabled&&ids.Count>0;
      niveis.SelectedIndex=ids.IndexOf(anterior);
      Validar();
    }
    void Validar(){
      Esforco=niveis.SelectedIndex<0?null:ids[niveis.SelectedIndex];
      bool pronto=Modelo!=null&&Esforco!=null;
      string mensagem;
      if(!conectada)mensagem="Para entrar, abra Conta ChatGPT no menu do Traduz.";
      else if(!modelos.Enabled)mensagem=String.IsNullOrWhiteSpace(aviso)?"Não foi possível carregar os modelos. Tente novamente.":aviso;
      else if(Modelo==null)mensagem="Escolha um modelo e o esforço para salvar.";
      else if(Esforco==null)mensagem="Escolha o esforço para este modelo.";
      else if(Esforco=="default")mensagem="Este modelo usa o esforço padrão do ChatGPT.";
      else mensagem="Um esforço maior pode aumentar o tempo de resposta.";
      estadoModelo.Text=mensagem;
      estadoModelo.ForeColor=!pronto||conectada&&!modelos.Enabled&&aviso!="Consultando modelos…"?t.gold:t.sub;
      AccessibleDescription=modelos.AccessibleDescription=niveis.AccessibleDescription=mensagem;
      string termos=Perfil.Normalizar(glossario.Text),falha=Perfil.ErroGlossario(termos);
      glossarioValido=falha==null;
      estadoGlossario.Text=falha??(termos.Length+" / "+Perfil.LimiteGlossario+" caracteres");
      estadoGlossario.ForeColor=falha==null?t.sub:t.gold;
      glossario.AccessibleDescription=estadoGlossario.Text;
      salvar.Enabled=!gravando&&glossarioValido&&pronto;
      Invalidate();
    }
    internal static string Nome(string id){
      switch(id){
        case "none":return "Nenhum";
        case "minimal":return "Mínimo";
        case "low":return "Baixo";
        case "medium":return "Médio";
        case "high":return "Alto";
        case "xhigh":return "Extra alto";
        case "ultra":return "Ultra";
        case "max":return "Máximo";
        case "default":return "Padrão";
        default:return id;
      }
    }
    // O Windows continua responsável por teclado, acessibilidade e lista aberta.
    // Aplicar o tema à face fechada também quando impressa em um bitmap.
    sealed class ListaVisual:ComboBox{
      [System.Runtime.InteropServices.DllImport("gdi32.dll")]
      static extern uint GetObjectType(IntPtr handle);
      readonly Opcoes pai;
      internal ListaVisual(Opcoes p){pai=p;}
      protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(pai==null||SystemInformation.HighContrast||!IsHandleCreated||Width<20||Height<12)return;
        if(m.Msg!=0xf&&m.Msg!=0x318&&m.Msg!=0x317)return;
        // WM_PAINT pode chegar com um parâmetro interno do WinForms. Somente
        // WM_PRINT e WM_PRINTCLIENT fornecem um DC de destino ao chamador.
        bool imprimir=m.Msg!=0xf;
        if(imprimir&&GetObjectType(m.WParam)!=10&&GetObjectType(m.WParam)!=3)return;
        using(var g=imprimir?Graphics.FromHdc(m.WParam):CreateGraphics()){
          var tema=pai.t;
          using(var fundo=new SolidBrush(tema.bg))g.FillRectangle(fundo,ClientRectangle);
          g.SmoothingMode=SmoothingMode.AntiAlias;
          using(var p=Visual.Round(1,1,Width-3,Height-3,pai.D(7)))
          using(var b=new SolidBrush(tema.hover))
          using(var pen=new Pen(Focused?tema.blue:tema.edge,pai.z)){
            g.FillPath(b,p);g.DrawPath(pen,p);
          }
          int x=Width-pai.D(17),y=Height/2,r=pai.D(4);
          using(var pen=Visual.Stroke(tema.sub,1.6f*pai.z))
            g.DrawLines(pen,new[]{new Point(x-r,y-r/2),new Point(x,y+r/2),new Point(x+r,y-r/2)});
          string texto=SelectedIndex<0?(Enabled?"Selecione…":"—"):Text;
          Visual.Label(g,texto,pai.corpo,Enabled&&SelectedIndex>=0?tema.fg:tema.sub,new Rectangle(pai.D(11),0,Width-pai.D(38),Height),
            TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        }
      }
    }
    void Lista(ComboBox c,string nome,int x,int y,int w){
      c.Name=c.AccessibleName=nome;c.TabIndex=Controls.Count;
      c.DropDownStyle=ComboBoxStyle.DropDownList;c.FlatStyle=FlatStyle.Flat;
      c.BackColor=t.hover;c.ForeColor=t.fg;c.DrawMode=DrawMode.OwnerDrawFixed;
      c.ItemHeight=D(28);c.Bounds=R(x,y,w,34);
      c.SelectedIndexChanged+=(s,e)=>c.Invalidate();
      c.GotFocus+=(s,e)=>c.Invalidate();
      c.LostFocus+=(s,e)=>c.Invalidate();
      c.DrawItem+=(s,e)=>{
        bool ativo=(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0;
        var fundo=ativo?t.blue:t.hover;
        var tinta=ativo?t.bg:t.fg;
        if(SystemInformation.HighContrast){fundo=ativo?SystemColors.Highlight:t.bg;tinta=ativo?SystemColors.HighlightText:t.fg;}
        using(var b=new SolidBrush(fundo))e.Graphics.FillRectangle(b,e.Bounds);
        if(e.Index>=0&&e.Index<c.Items.Count)Visual.Label(e.Graphics,c.Items[e.Index].ToString(),corpo,tinta,
          Rectangle.Inflate(e.Bounds,-D(8),0),TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        if((e.State&DrawItemState.Focus)!=0)ControlPaint.DrawFocusRectangle(e.Graphics,e.Bounds,tinta,fundo);
      };
      Controls.Add(c);
    }
    Panel Grupo(string nome,int y,string[] itens,string atual,Action<string> mudar){
      var grupo=new Panel{AccessibleName=nome,AccessibleRole=AccessibleRole.Grouping,Bounds=R(22,y,436,36),TabIndex=Controls.Count};
      Controls.Add(grupo);
      int passo=444/itens.Length;
      foreach(string item in itens){
        // Arredonde as bordas no mesmo sistema de coordenadas em DPI fracionário.
        var limites=R(22+grupo.Controls.Count*passo,y,passo-8,36);
        limites.Offset(-grupo.Left,-grupo.Top);
        var b=new Escolha(this){Text=item,AccessibleName=item,TabIndex=grupo.Controls.Count,Checked=item==atual,
          Bounds=limites};
        grupo.Controls.Add(b);
        b.CheckedChanged+=(s,e)=>{if(b.Checked)mudar(b.Text);};
      }
      return grupo;
    }
    Button Botao(string nome,int x,int y,int w){
      var b=new Acao(this){Text=nome,AccessibleName=nome,TabIndex=Controls.Count,Bounds=R(x,y,w,36)};
      Controls.Add(b);return b;
    }
    sealed class Escolha:RadioButton{
      readonly Opcoes pai;
      internal Escolha(Opcoes p){pai=p;Appearance=Appearance.Button;DoubleBuffered=true;Cursor=Cursors.Hand;}
      protected override void OnPaint(PaintEventArgs e){pai.Pintar(e.Graphics,this,Checked,Focused&&ShowFocusCues);}
    }
    sealed class Acao:Button{
      readonly Opcoes pai;
      internal Acao(Opcoes p){pai=p;DoubleBuffered=true;Cursor=Cursors.Hand;}
      protected override void OnPaint(PaintEventArgs e){pai.Pintar(e.Graphics,this,false,Focused&&ShowFocusCues);}
    }
    void Pintar(Graphics g,Control c,bool marcado,bool foco){
      bool sobre=c.Enabled&&c.ClientRectangle.Contains(c.PointToClient(Cursor.Position));
      bool confirmar=c==salvar&&c.Enabled;
      if(c==gravar&&gravando)marcado=true;
      Color bg=confirmar?t.mint:marcado?t.blue:sobre||c==gravar||c.Text=="Cancelar"?t.hover:t.bg;
      Color fg=confirmar||marcado?t.bg:!c.Enabled?t.sub:c==gerenciar?t.blue:t.fg;
      if(SystemInformation.HighContrast){
        bg=confirmar||marcado||sobre?SystemColors.Highlight:t.bg;
        fg=bg==t.bg?t.fg:SystemColors.HighlightText;
      }
      g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var p=Visual.Round(1,1,c.Width-3,c.Height-3,D(8)))
      using(var b=new SolidBrush(bg))
      using(var pen=new Pen(sobre?t.fg:(c is RadioButton||c==restaurar||c==gravar||c==gerenciar)&&!marcado?t.edge:bg,z)){
        g.FillPath(b,p);g.DrawPath(pen,p);
      }
      if(c.Text=="Fechar"){
        int x=c.Width/2,y=c.Height/2,r=D(5);
        using(var pen=Visual.Stroke(fg,1.6f*z)){g.DrawLine(pen,x-r,y-r,x+r,y+r);g.DrawLine(pen,x-r,y+r,x+r,y-r);}
      }else Visual.Label(g,c.Text,corpo,fg,c.ClientRectangle,TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter);
      if(foco)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(c.ClientRectangle,-D(5),-D(5)),fg,bg);
    }
    protected override void WndProc(ref Message m){
      base.WndProc(ref m);
      if(m.Msg==0x84&&m.Result==(IntPtr)1&&PointToClient(Cursor.Position).Y<D(56))m.Result=(IntPtr)2;
    }
    protected override void OnPaint(PaintEventArgs e){
      var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var p=Visual.Round(1,1,Width-3,Height-3,D(14)))
      using(var pen=new Pen(t.edge,z)){
        g.DrawPath(pen,p);
        g.DrawLine(pen,D(22),D(rodape),D(458),D(rodape));
        if(pagina==2)foreach(int y in new[]{221,295,369})g.DrawLine(pen,D(22),D(y),D(458),D(y));
      }
      Visual.Mark(g,D(22),D(15),D(27));
      Visual.Label(g,"Preferências",titulo,t.fg,R(59,8,325,40),TextFormatFlags.SingleLine);
      if(pagina==0){
        using(var b=new SolidBrush(conectada?t.mint:t.sub))g.FillEllipse(b,R(23,123,8,8));
        Visual.Label(g,"Modelo",corpo,t.fg,R(22,154,266,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Esforço",corpo,t.fg,R(302,154,156,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Tom inicial",corpo,t.fg,R(22,261,436,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Atalho global",corpo,t.fg,R(22,linhaAtalho-27,436,27),TextFormatFlags.SingleLine);
      }else if(pagina==1){
        Visual.Label(g,"Espanhol",corpo,t.fg,R(22,112,156,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Contexto",corpo,t.fg,R(192,112,266,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Termos a preservar",corpo,t.fg,R(22,243,215,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Um por linha",detalhe,t.sub,R(270,243,188,27),TextFormatFlags.SingleLine|TextFormatFlags.Right);
      }
      string dicaRodape=pagina!=0&&(Modelo==null||Esforco==null)?"Revise a seção Geral":
        pagina!=1&&!glossarioValido?"Revise a seção Tradução":"Ctrl + Tab troca de seção";
      Visual.Label(g,dicaRodape,detalhe,t.sub,R(22,rodape+12,212,36),TextFormatFlags.SingleLine);
    }
    protected override void Dispose(bool disposing){
      base.Dispose(disposing);
      if(disposing){corpo.Dispose();titulo.Dispose();detalhe.Dispose();}
    }
  }
}

