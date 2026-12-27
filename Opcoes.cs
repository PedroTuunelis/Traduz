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
    readonly CheckBox automatico,discreto,historico,iniciar;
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
    const int largura=480,linhaAtalho=140,rodape=452,altura=rodape+60;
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
      modelos=new ListaVisual(t,z);niveis=new ListaVisual(t,z);
      var conta=Descricao(conectada?"ChatGPT conectado":"ChatGPT desconectado",404,36);
      conta.Name="Plano";conta.Font=detalhe;conta.ForeColor=t.sub;
      conta.Bounds=R(37,404,260,36);conta.TextAlign=ContentAlignment.MiddleLeft;
      if(conectada){
        gerenciar=Botao("Gerenciar uso",302,404,156);
        gerenciar.Name="GerenciarUso";
        gerenciar.Click+=(s,e)=>TraduzApp.GerenciarUso();
      }
      Lista(modelos,"Modelo",22,322,266);
      Lista(niveis,"Esforço",302,322,156);
      estadoModelo=Descricao("",361,40);estadoModelo.Name="EstadoModelo";
      var tons=Grupo("Tom inicial",245,new[]{"Natural","Profissional","Informal","Direto"},Tom,v=>Tom=v);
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
      dica=Descricao("",linhaAtalho+42,34);dica.Name="DicaAtalho";
      // Tab acompanha a ordem visual mesmo se a lista de modelos ainda estiver carregando.
      gravar.TabIndex=1;restaurar.TabIndex=2;tons.TabIndex=3;
      modelos.TabIndex=4;niveis.TabIndex=5;if(gerenciar!=null)gerenciar.TabIndex=6;
      Guardar(0,inicio);
      inicio=Controls.Count;
      if(perfil==null)perfil=new Perfil();
      regiao=new ListaVisual(t,z);contexto=new ListaVisual(t,z);
      Lista(regiao,"Espanhol",22,139,156);Lista(contexto,"Contexto",192,139,266);
      regiao.Items.AddRange(Perfil.Regioes);regiao.SelectedItem=perfil.Regiao;
      contexto.Items.AddRange(Perfil.Contextos);contexto.SelectedItem=perfil.Contexto;
      automatico=Marcar("Ajustar a formalidade ao contexto","Só para traduções no tom Natural.",181,58,perfil.Formalidade);
      glossario=new CaixaTermos{Name="Glossário",AccessibleName="Termos a preservar, um por linha",Multiline=true,
        ScrollBars=ScrollBars.None,AcceptsReturn=true,WordWrap=true,MaxLength=0,
        BorderStyle=BorderStyle.None,Font=detalhe,TabIndex=Controls.Count,ForeColor=t.fg,
        BackColor=SystemInformation.HighContrast?t.bg:t.hover,Bounds=R(33,283,414,rodape-359),
        Text=perfil.Glossario.Replace("\n","\r\n")};
      Controls.Add(glossario);
      glossario.GotFocus+=(s,e)=>Invalidate();glossario.LostFocus+=(s,e)=>Invalidate();
      estadoGlossario=Descricao("",rodape-58,20);
      Descricao("Só os termos presentes no trecho seguem para o ChatGPT.",rodape-33,24);
      glossario.TextChanged+=(s,e)=>Validar();
      Guardar(1,inicio);
      inicio=Controls.Count;
      discreto=Marcar("Modo discreto","Ocultar a confirmação de sucesso. Os avisos de erro continuam visíveis.",107,106,perfil.Discreto);
      historico=Marcar("Reutilizar traduções recentes","Manter até seis traduções na memória por cinco minutos. A lista é apagada ao sair.",219,106,perfil.Historico);
      iniciar=Marcar("Iniciar com o Windows","Abrir o Traduz na bandeja, perto do relógio, quando você entrar no Windows.",331,106,perfil.Iniciar);
      Guardar(2,inicio);
      var cancelar=Botao("Cancelar",242,rodape+12,100);
      cancelar.DialogResult=DialogResult.Cancel;CancelButton=cancelar;
      salvar=Botao("Salvar",350,rodape+12,108);
      AcceptButton=salvar;
      salvar.Click+=(s,e)=>{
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
        restaurar.Visible=secao==0&&restaurar.Enabled;
      }finally{ResumeLayout(true);}
      Invalidate();
    }
    Label Descricao(string texto,int y,int h){
      var l=new Label{Font=detalhe,Bounds=R(20,y,440,h),Text=texto,ForeColor=t.sub,UseMnemonic=false,AutoEllipsis=true};
      Controls.Add(l);return l;
    }
    CheckBox Marcar(string texto,string detalhe,int y,int h,bool ativo){
      var c=new OpcaoSistema(this){Text=texto,AccessibleName=texto,AccessibleDescription=detalhe,TabIndex=Controls.Count,Checked=ativo,
        Bounds=R(22,y,436,h),Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
      Controls.Add(c);return c;
    }
    internal Perfil NovoPerfil(){
      return new Perfil(Provedor,Modelo,Esforco,Tom,regiao.Text,contexto.Text,glossario.Text,
        automatico.Checked,discreto.Checked,historico.Checked,iniciar.Checked);
    }
    internal void GravarAtalho(){
      if(pagina!=0)Ir(0);
      gravar.Focus();
      ExibirAtalho(true);
    }
    // O atalho já registrado chega por WM_HOTKEY em vez de ProcessCmdKey.
    internal void ReceberAtalho(Tecla tecla){
      if(!gravando||!ContainsFocus||tecla==null)return;
      AtalhoEscolhido=tecla;
      ExibirAtalho(false);
    }
    void ExibirAtalho(bool capturar,string erro=null){
      gravando=capturar;
      gravar.Text=gravando?"Pressione as teclas…":AtalhoEscolhido.ToString();
      gravar.AccessibleName="Atalho global, "+gravar.Text;
      bool padrao=AtalhoEscolhido.Combinacao==Tecla.Padrao.Combinacao;
      restaurar.Enabled=!padrao;
      restaurar.Visible=pagina==0&&!padrao;
      gravar.Bounds=R(22,linhaAtalho,padrao?436:266,36);
      dica.ForeColor=erro!=null?t.gold:t.sub;
      dica.Text=erro??(gravando?"Pressione Insert ou uma combinação com Ctrl ou Alt. Esc cancela.":
        padrao?"Clique para mudar. Insert fica reservado enquanto o atalho está ativo.":"Clique para gravar outra combinação.");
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
      else mensagem=Esforco=="low"?"Esforço baixo prioriza respostas rápidas.":"Um esforço maior pode aumentar o tempo de resposta.";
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
    void Lista(ComboBox c,string nome,int x,int y,int w){
      c.Name=c.AccessibleName=nome;c.TabIndex=Controls.Count;
      c.Bounds=R(x,y,w,34);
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
        var b=new Escolha(this){Text=item,AccessibleName=item,Font=corpo,TabIndex=grupo.Controls.Count,Checked=item==atual,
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
    // Preserve o CheckBox nativo para Espaço, leitores de tela e a ordem de foco.
    protected override void OnMouseDown(MouseEventArgs e){
      base.OnMouseDown(e);
      if(pagina==1&&R(22,273,436,rodape-339).Contains(e.Location))glossario.Focus();
    }
    // EM_LINESCROLL mantém o texto, a seleção e o histórico de desfazer.
    sealed class CaixaTermos:TextBox{
      [System.Runtime.InteropServices.DllImport("user32.dll")]
      static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
      int acumulado;
      protected override void OnMouseWheel(MouseEventArgs e){
        int linhas=SystemInformation.MouseWheelScrollLines;
        if(linhas<0)linhas=Math.Max(1,ClientSize.Height/Font.Height);
        acumulado+=e.Delta;
        int passos=acumulado/SystemInformation.MouseWheelScrollDelta;
        acumulado%=SystemInformation.MouseWheelScrollDelta;
        if(passos!=0)SendMessage(Handle,0x00B6,IntPtr.Zero,(IntPtr)(-passos*linhas));
      }
    }
    sealed class OpcaoSistema:CheckBox{
      readonly Opcoes pai;
      bool sobre;
      internal OpcaoSistema(Opcoes p){pai=p;DoubleBuffered=true;}
      protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
      protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;Invalidate();}
      protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;var t=pai.t;
        bool hc=SystemInformation.HighContrast;
        Color fundo=sobre&&!hc?t.hover:t.bg;
        g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
        if(fundo!=t.bg)using(var p=Visual.Round(0,0,Width-1,Height-1,pai.D(8)))
          using(var b=new SolidBrush(fundo))g.FillPath(b,p);
        int y=pai.D(Height>pai.D(75)?21:9),x=Width-pai.D(48);
        Color realce=hc?SystemColors.Highlight:t.mint;
        using(var p=Visual.Round(x,y,pai.D(38),pai.D(21),pai.D(10)))
        using(var borda=new Pen(Checked?realce:t.sub,1.3f*pai.z))
        using(var fill=new SolidBrush(Checked?realce:fundo))
        using(var bola=new SolidBrush(Checked?(hc?SystemColors.HighlightText:t.onMint):t.sub)){
          g.FillPath(fill,p);g.DrawPath(borda,p);
          g.FillEllipse(bola,x+pai.D(Checked?21:4),y+pai.D(4),pai.D(13),pai.D(13));
        }
        int inicio=pai.D(6),largura=x-inicio-pai.D(10);
        Visual.Label(g,Text,pai.corpo,t.fg,new Rectangle(inicio,y-pai.D(3),largura,pai.D(24)),TextFormatFlags.SingleLine);
        int topo=y+pai.D(22);
        TextRenderer.DrawText(g,AccessibleDescription,pai.detalhe,new Rectangle(inicio,topo,largura,Height-topo),t.sub,Visual.Flags|TextFormatFlags.WordBreak);
        if(Focused&&ShowFocusCues)Visual.Foco(g,ClientRectangle,t.focus,pai.z);
      }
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
      bool aba=c.Parent==abas;
      bool realce=marcado&&!aba;
      Color bg=confirmar?(sobre?t.fg:t.mint):realce?t.tint:sobre||c==gravar||c.Text=="Cancelar"?t.hover:t.bg;
      Color fg=confirmar?t.onMint:!c.Enabled?t.sub:realce?t.mint:c==gerenciar?t.blue:aba?(marcado?t.mint:t.sub):t.fg;
      if(SystemInformation.HighContrast){
        bg=confirmar||marcado||sobre?SystemColors.Highlight:t.bg;
        fg=bg==t.bg?t.fg:SystemColors.HighlightText;
      }
      g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var p=Visual.Round(1,1,c.Width-3,c.Height-3,D(8)))
      using(var b=new SolidBrush(bg))
      using(var pen=new Pen(aba?bg:realce?t.mint:sobre?t.sub:(c==restaurar||c==gravar)&&!marcado?t.edge:bg,z)){
        g.FillPath(b,p);g.DrawPath(pen,p);
      }
      if(aba&&marcado)using(var b=new SolidBrush(SystemInformation.HighContrast?fg:t.mint))
        g.FillRectangle(b,D(21),c.Height-D(3),c.Width-D(42),D(3));
      if(c==gravar&&!gravando){
        using(var p=Visual.Stroke(fg,1.35f*z)){
          int x=D(17),y=c.Height/2;
          g.DrawRectangle(p,x,y-D(6),D(18),D(12));
          g.DrawLine(p,x+D(6),y+D(3),x+D(12),y+D(3));
          foreach(int n in new[]{4,9,14})g.DrawLine(p,x+D(n),y-D(2),x+D(n)+.6f,y-D(2));
        }
      }
      if(c.Text=="Fechar"){
        int x=c.Width/2,y=c.Height/2,r=D(5);
        using(var pen=Visual.Stroke(fg,1.6f*z)){g.DrawLine(pen,x-r,y-r,x+r,y+r);g.DrawLine(pen,x-r,y+r,x+r,y-r);}
      }else Visual.Label(g,c.Text,corpo,fg,c.ClientRectangle,TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter);
      if(foco)Visual.Foco(g,c.ClientRectangle,confirmar||SystemInformation.HighContrast?fg:t.focus,z);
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
        g.DrawLine(pen,D(22),D(94),D(458),D(94));
        if(pagina==2)foreach(int y in new[]{216,328})g.DrawLine(pen,D(22),D(y),D(458),D(y));
      }
      Visual.Mark(g,D(22),D(15),D(27));
      Visual.Label(g,"Preferências",titulo,t.fg,R(59,8,325,40),TextFormatFlags.SingleLine);
      if(pagina==0){
        using(var b=new SolidBrush(conectada?t.mint:t.sub))g.FillEllipse(b,R(23,418,8,8));
        Visual.Label(g,"Modelo",corpo,t.fg,R(22,295,266,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Esforço",corpo,t.fg,R(302,295,156,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Tom inicial",corpo,t.fg,R(22,218,436,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Atalho de tradução",corpo,t.fg,R(22,linhaAtalho-27,436,27),TextFormatFlags.SingleLine);
      }else if(pagina==1){
        using(var moldura=Visual.Round(D(22),D(273),D(436),D(rodape-339),D(8)))
        using(var b=new SolidBrush(glossario.BackColor))
        using(var linha=new Pen(!glossarioValido?t.gold:glossario.Focused?t.focus:t.edge,glossario.Focused?2*z:z)){
          g.FillPath(b,moldura);g.DrawPath(linha,moldura);
        }
        Visual.Label(g,"Espanhol",corpo,t.fg,R(22,112,156,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Contexto",corpo,t.fg,R(192,112,266,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Termos a preservar",corpo,t.fg,R(22,243,215,27),TextFormatFlags.SingleLine);
        Visual.Label(g,"Um por linha",detalhe,t.sub,R(270,243,188,27),TextFormatFlags.SingleLine|TextFormatFlags.Right);
      }
      string dicaRodape=pagina!=0&&(Modelo==null||Esforco==null)?"Revise a seção Geral":
        pagina!=1&&!glossarioValido?"Revise a seção Tradução":"";
      Visual.Label(g,dicaRodape,detalhe,t.sub,R(22,rodape+12,212,36),TextFormatFlags.SingleLine);
    }
    protected override void Dispose(bool disposing){
      base.Dispose(disposing);
      if(disposing){corpo.Dispose();titulo.Dispose();detalhe.Dispose();}
    }
  }
}

