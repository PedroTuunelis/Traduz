using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Traduz {
  internal sealed class Opcoes:Form {
    internal event Action MaisOpcoes;
    internal string Tom{get;private set;}
    internal string Provedor{get;private set;}
    internal string Modelo{get;private set;}
    internal string Esforco{get;private set;}
    internal Tecla AtalhoEscolhido{get;private set;}
    readonly Visual.Theme t=Visual.Theme.Current();
    readonly float z;
    readonly Font titulo,corpo,detalhe,valor;
    readonly ComboBox modelos,niveis,regiao,contexto,idiomaInterface;
    readonly ComboBox[] escolhas=new ComboBox[3];
    readonly string[] codigos=Linguas.Codigos;
    Label leitura,escrita;
    Linguas idiomas;
    bool sincronizando;
    readonly TextBox glossario;
    readonly CheckBox automatico,discreto,historico,iniciar;
    readonly Label estadoGlossario,estadoModelo;
    readonly Panel abas;
    const int Geral=0,Idiomas=1,Traducao=2,Sistema=3;
    static readonly string[] secoes={"Geral","Idiomas","Tradução","Sistema"};
    readonly List<Control>[] paginas=new List<Control>[secoes.Length];
    int pagina;
    readonly Dictionary<string,string> porModelo=new Dictionary<string,string>();
    readonly List<string[]> opcoes=new List<string[]>();
    readonly List<string> ids=new List<string>();
    readonly Button salvar,gravar,restaurar,gerenciar,fechar,cancelar;
    readonly ToolTip explicacao=new ToolTip();
    readonly Func<Tecla,string> confirmar;
    readonly bool inicioRapido;
    readonly int linhaAtalho;
    readonly Label dica;
    bool gravando,glossarioValido;
    string aviso;
    readonly bool conectada;
    const int largura=480,rodape=452,altura=rodape+60;
    int D(int n){return (int)Math.Round(n*z);}
    Rectangle R(int x,int y,int w,int h){return Rectangle.FromLTRB(D(x),D(y),D(x+w),D(y+h));}

    internal Opcoes(string tom,string provedor,string modelo,string esforco,string[][] catalogo,string aviso,
                    Tecla atalho=null,Func<Tecla,string> salvarAtalho=null,Perfil perfil=null)
      :this(Rectangle.Empty,0,tom,provedor,modelo,esforco,catalogo,aviso,atalho,salvarAtalho,perfil){}
    // As duas janelas compartilham listas, captura de teclas e tratamento de conflitos.
    // O primeiro uso não cria controles de conta, catálogo ou glossário.
    Opcoes(Rectangle area,float escala,Tecla atalho,Func<Tecla,string> salvarAtalho,bool inicio){
      inicioRapido=inicio;confirmar=salvarAtalho;
      linhaAtalho=inicio?366:140;
      Text=inicio?"Traduz":"Traduz · "+UI.T("Preferências");AutoScaleMode=AutoScaleMode.None;
      FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
      DoubleBuffered=true;BackColor=t.bg;ForeColor=t.fg;
      if(area.IsEmpty){
        var ponto=Cursor.Position;
        area=Screen.FromPoint(ponto).WorkingArea;escala=Visual.Zoom(ponto);
      }
      z=Math.Min(escala,Math.Min((area.Width-8)/(float)largura,(area.Height-8)/(float)altura));
      titulo=Visual.Titulo(21*z);corpo=Visual.Face(14*z,true);detalhe=Visual.Face(13.5f*z,false);
      valor=Visual.Face(14*z,false);
      Font=corpo;
      var ordem=StringComparer.Create(UI.Cultura,true);
      Array.Sort(codigos,(a,b)=>ordem.Compare(Linguas.Nome(a),Linguas.Nome(b)));
      AtalhoEscolhido=atalho??Tecla.Padrao;
      gravar=new Acao(this){Name="Atalho",TabIndex=1,Bounds=R(22,linhaAtalho,280,42)};
      Controls.Add(gravar);
      gravar.Click+=(s,e)=>{if(gravando)CancelarGravacao();else GravarAtalho();};
      gravar.Leave+=(s,e)=>CancelarGravacao();
      Deactivate+=(s,e)=>CancelarGravacao();
      restaurar=Botao("",316,linhaAtalho+1,142,true);
      restaurar.Name="Restaurar";
      restaurar.Click+=(s,e)=>{AtalhoEscolhido=Alternativa();ExibirAtalho(false);};
      dica=Descricao("",linhaAtalho+42,41);dica.Name="DicaAtalho";
      cancelar=Botao(UI.T("Cancelar"),inicio?22:232,rodape+10,inicio?146:102);
      cancelar.DialogResult=DialogResult.Cancel;CancelButton=cancelar;
      salvar=inicio?Botao(UI.T("Salvar e praticar"),182,rodape+10,276,false,true):
        Botao(UI.T("Salvar"),342,rodape+10,116,false,true);
      AcceptButton=salvar;
      salvar.Click+=(s,e)=>{
        string erro=confirmar==null?null:confirmar(AtalhoEscolhido);
        if(!String.IsNullOrEmpty(erro)){
          if(!inicio)Ir(Geral);
          ExibirAtalho(false,erro);gravar.Focus();return;
        }
        DialogResult=DialogResult.OK;
      };
      fechar=new Acao(this){Text=UI.T("Fechar"),AccessibleName=UI.T("Fechar"),Bounds=R(422,9,38,38)};
      Controls.Add(fechar);
      fechar.DialogResult=DialogResult.Cancel;
      ClientSize=new Size(D(largura),D(altura));
      Location=new Point(area.X+(area.Width-Width)/2,area.Y+(area.Height-Height)/2);
      using(var p=Visual.Round(0,0,Width,Height,D(14)))Region=new Region(p);
    }
    void OrdemRodape(){
      cancelar.TabIndex=Controls.Count+3;salvar.TabIndex=cancelar.TabIndex+1;fechar.TabIndex=salvar.TabIndex+1;
    }
    internal Opcoes(Rectangle area,float escala,Linguas sugestao,bool conflito,Func<Perfil,Tecla,string> salvarInicio)
      :this(area,escala,Tecla.Padrao,null,true){
      confirmar=nova=>salvarInicio(NovoPerfil(),nova);
      Descricao(UI.T("Pratique com duas frases grátis, sem conectar sua conta."),65,41).ForeColor=t.fg;
      ListasDeTraducao(sugestao);
      gravar.TabIndex=Controls.Count+1;restaurar.TabIndex=gravar.TabIndex+1;
      OrdemRodape();
      if(conflito)AtalhoEscolhido=Alternativa();
      ExibirAtalho(false,conflito?UI.F("{0} já está em uso por outro aplicativo.",Tecla.Padrao):null);
    }
    Tecla Alternativa(){
      if(!inicioRapido||AtalhoEscolhido.Combinacao!=Keys.Insert)return Tecla.Padrao;
      Tecla outra;string erro;
      if(!Tecla.Tentar(Keys.Control|Keys.Shift|Keys.E,out outra,out erro))throw new InvalidOperationException(erro);
      return outra;
    }
    internal Opcoes(Rectangle area,float escala,string tom,string provedor,string modelo,string esforco,
                    string[][] catalogo,string aviso,Tecla atalho=null,Func<Tecla,string> salvarAtalho=null,Perfil perfil=null)
      :this(area,escala,atalho,salvarAtalho,false){
      conectada=Conta.Conectada;
      this.aviso=aviso;
      Tom=Array.IndexOf(new[]{"Natural","Profissional","Informal","Direto"},tom)>=0?tom:"Natural";
      Provedor="ChatGPT";
      abas=Grupo("Seções",56,secoes,"Geral",v=>Exibir(Array.IndexOf(secoes,v)));
      abas.AccessibleDescription=UI.T("Ctrl + Tab troca de seção.");
      int inicio=Controls.Count;
      modelos=new ListaVisual(t,z);niveis=new ListaVisual(t,z);
      var conta=Descricao(conectada?UI.T("ChatGPT conectado"):UI.T("ChatGPT desconectado"),398,40);
      conta.Name="Plano";conta.Font=detalhe;conta.ForeColor=t.sub;
      conta.Bounds=R(43,398,252,40);conta.TextAlign=ContentAlignment.MiddleLeft;
      if(conectada){
        gerenciar=Botao(UI.T("Gerenciar uso"),318,398,138,true);
        gerenciar.Name="GerenciarUso";
        gerenciar.Click+=(s,e)=>TraduzApp.GerenciarUso();
      }
      Lista(modelos,"Modelo",22,310,266);
      Lista(niveis,"Esforço",302,310,156);
      estadoModelo=Descricao("",350,46);estadoModelo.Name="EstadoModelo";
      var tons=Grupo("Tom inicial",242,new[]{"Natural","Profissional","Informal","Direto"},Tom,v=>Tom=v);
      modelos.SelectedIndexChanged+=(s,e)=>AtualizarEsforcos();
      niveis.SelectedIndexChanged+=(s,e)=>{
        Validar();
        if(Modelo!=null&&Esforco!=null)porModelo[Modelo]=Esforco;
      };
      // Tab acompanha a ordem visual mesmo se a lista de modelos ainda estiver carregando.
      gravar.TabIndex=1;restaurar.TabIndex=2;tons.TabIndex=3;
      modelos.TabIndex=4;niveis.TabIndex=5;if(gerenciar!=null)gerenciar.TabIndex=6;
      Guardar(Geral,inicio);
      paginas[Geral].AddRange(new Control[]{gravar,restaurar,dica});
      abas.TabIndex=0;
      inicio=Controls.Count;
      if(perfil==null)perfil=new Perfil();
      ListasDeTraducao(perfil.Idiomas);
      Descricao(UI.T("Se escolher um idioma já usado, os dois trocam de lugar."),340,44);
      // A interface é independente das três posições de tradução, inclusive ao usar o mesmo idioma.
      idiomaInterface=new ListaVisual(t,z);
      Lista(idiomaInterface,"Idioma da interface",22,408,436);
      idiomaInterface.AccessibleDescription=UI.T("Muda o idioma do Traduz ao salvar. Não altera as traduções.");
      foreach(string codigo in UI.Codigos)idiomaInterface.Items.Add(UI.NomeOpcao(codigo));
      idiomaInterface.SelectedIndex=Math.Max(0,Array.IndexOf(UI.Codigos,perfil.Interface));
      int confirmado=idiomaInterface.SelectedIndex;
      idiomaInterface.DropDown+=(s,e)=>confirmado=idiomaInterface.SelectedIndex;
      idiomaInterface.SelectionChangeCommitted+=(s,e)=>confirmado=idiomaInterface.SelectedIndex;
      idiomaInterface.DropDownClosed+=(s,e)=>idiomaInterface.SelectedIndex=confirmado;
      Guardar(Idiomas,inicio);
      inicio=Controls.Count;
      regiao=new ListaVisual(t,z);contexto=new ListaVisual(t,z);
      Lista(regiao,"Espanhol",22,139,156);Lista(contexto,"Contexto",192,139,266);
      regiao.AccessibleDescription=UI.T("Variante usada ao traduzir para o espanhol.");
      foreach(string item in Perfil.Regioes)regiao.Items.Add(UI.T(item));
      regiao.SelectedIndex=Array.IndexOf(Perfil.Regioes,perfil.Regiao);
      foreach(string item in Perfil.Contextos)contexto.Items.Add(UI.T(item));
      contexto.SelectedIndex=Array.IndexOf(Perfil.Contextos,perfil.Contexto);
      automatico=Marcar(UI.T("Ajustar a formalidade ao contexto"),UI.T("Só para traduções no tom Natural."),180,65,perfil.Formalidade);
      glossario=new CaixaTermos{Name="Glossário",AccessibleName=UI.T("Termos a preservar, um por linha"),Multiline=true,
        ScrollBars=ScrollBars.None,AcceptsReturn=true,WordWrap=true,MaxLength=0,
        BorderStyle=BorderStyle.None,Font=valor,TabIndex=Controls.Count,ForeColor=t.fg,
        BackColor=SystemInformation.HighContrast?t.bg:t.hover,Bounds=R(33,287,414,86),
        Text=perfil.Glossario.Replace("\n","\r\n")};
      Controls.Add(glossario);
      glossario.GotFocus+=(s,e)=>Invalidate();glossario.LostFocus+=(s,e)=>Invalidate();
      estadoGlossario=Descricao("",384,25);estadoGlossario.Name="EstadoGlossario";
      Descricao(UI.T("Do glossário, só os termos da seleção chegam ao ChatGPT."),409,43);
      glossario.TextChanged+=(s,e)=>Validar();
      Guardar(Traducao,inicio);
      inicio=Controls.Count;
      discreto=Marcar(UI.T("Modo discreto"),UI.T("Oculta o aviso de sucesso e mantém os avisos de erro."),102,112,perfil.Discreto);
      historico=Marcar(UI.T("Reutilizar traduções recentes"),UI.T("Guarda até seis traduções na memória por cinco minutos. Ao sair, o Traduz apaga a lista."),220,110,perfil.Historico);
      iniciar=Marcar(UI.T("Iniciar com o Windows"),UI.T("Mostra o Traduz perto do relógio ao entrar no Windows."),336,112,perfil.Iniciar);
      Guardar(Sistema,inicio);
      var mais=Botao(UI.T("Mais opções"),22,rodape+10,195,true);
      mais.Name="MaisOpcoes";mais.AccessibleDescription=UI.T("Revisão, perfis e atalhos extras");
      explicacao.SetToolTip(mais,mais.AccessibleDescription);
      mais.Click+=(s,e)=>{if(MaisOpcoes!=null)MaisOpcoes();};
      OrdemRodape();
      CarregarModelos(catalogo,provedor,modelo,esforco);
      Exibir(Geral);
      ExibirAtalho(false);
    }
    void Guardar(int secao,int inicio){
      paginas[secao]=new List<Control>();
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
        restaurar.Visible=secao==Geral&&restaurar.Enabled;
      }finally{ResumeLayout(true);}
      Invalidate();
    }
    Label Descricao(string texto,int y,int h){
      var l=new Label{RightToLeft=Escrita.Direcao(UI.Codigo),Font=detalhe,Bounds=R(20,y,440,h),Text=texto,ForeColor=t.sub,UseMnemonic=false,AutoEllipsis=true};
      Controls.Add(l);return l;
    }
    CheckBox Marcar(string texto,string detalhe,int y,int h,bool ativo){
      var c=new OpcaoSistema(this){Text=texto,AccessibleName=texto,AccessibleDescription=detalhe,TabIndex=Controls.Count,Checked=ativo,
        Bounds=R(14,y,452,h),Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
      Controls.Add(c);return c;
    }
    internal Perfil NovoPerfil(){
      if(inicioRapido)return new Perfil(idiomas:idiomas);
      return new Perfil(Provedor,Modelo,Esforco,Tom,Perfil.Regioes[regiao.SelectedIndex],
        Perfil.Contextos[contexto.SelectedIndex],glossario.Text,automatico.Checked,discreto.Checked,
        historico.Checked,iniciar.Checked,idiomas,UI.Codigos[idiomaInterface.SelectedIndex]);
    }
    void ListasDeTraducao(Linguas atuais){
      ListaIdioma(0,"Idioma principal",22,136,436);
      leitura=Descricao("",175,40);
      ListaIdioma(1,"Primeiro idioma secundário",22,242,211);
      ListaIdioma(2,"Segundo idioma secundário",247,242,211);
      escrita=Descricao("",280,60);
      ExibirIdiomas(atuais);
    }
    void ListaIdioma(int posicao,string nome,int x,int y,int larguraLista){
      var lista=escolhas[posicao]=new ListaVisual(t,z);
      Lista(lista,nome,x,y,larguraLista);
      foreach(string codigo in codigos)lista.Items.Add(Linguas.Nome(codigo));
      // Fechada, a lista confirma cada seta. Recalcule a troca a partir das
      // posições iniciais até sair do campo ou abrir a lista para outra escolha.
      Linguas inicio=null;
      lista.KeyDown+=(s,e)=>{if(!lista.DroppedDown&&inicio==null)inicio=idiomas;};
      lista.Leave+=(s,e)=>inicio=null;
      lista.DropDown+=(s,e)=>inicio=null;
      lista.SelectedIndexChanged+=(s,e)=>{if(!lista.DroppedDown)EscolherIdioma(posicao,inicio??idiomas);};
      lista.SelectionChangeCommitted+=(s,e)=>{if(lista.DroppedDown)EscolherIdioma(posicao,idiomas);};
      // Ao cancelar com Esc, o ComboBox nativo mantém o último item percorrido.
      lista.DropDownClosed+=(s,e)=>ExibirIdiomas(idiomas);
    }
    void EscolherIdioma(int posicao,Linguas origem){
      int indice=escolhas[posicao].SelectedIndex;
      if(sincronizando||indice<0)return;
      var novos=origem.Trocar(posicao,codigos[indice]);
      if(novos!=idiomas)ExibirIdiomas(novos);
    }
    void ExibirIdiomas(Linguas novos){
      sincronizando=true;
      try{
        idiomas=novos;
        escolhas[0].SelectedIndex=Array.IndexOf(codigos,novos.Principal);
        escolhas[1].SelectedIndex=Array.IndexOf(codigos,novos.Primeiro);
        escolhas[2].SelectedIndex=Array.IndexOf(codigos,novos.Segundo);
        string principal=Linguas.Texto(novos.Principal);
        leitura.Text=UI.F("Textos em outros idiomas são traduzidos para o {0}.",principal);
        escrita.Text=UI.F("Para traduzir do {0}, escolha {1} ou {2} no menu do Traduz, perto do relógio.",
          principal,Linguas.Texto(novos.Primeiro),Linguas.Texto(novos.Segundo));
        escolhas[0].AccessibleDescription=leitura.Text;
        escolhas[1].AccessibleDescription=escolhas[2].AccessibleDescription=escrita.Text;
      }finally{sincronizando=false;}
    }
    internal void GravarAtalho(){
      if(pagina!=Geral)Ir(Geral);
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
      gravar.Text=gravando?UI.T("Pressione as teclas…"):AtalhoEscolhido.ToString();
      gravar.AccessibleName=gravando?UI.F("Gravar atalho, {0}",gravar.Text):UI.F("Alterar atalho de tradução, {0}",gravar.Text);
      bool padrao=AtalhoEscolhido.Combinacao==Tecla.Padrao.Combinacao;
      restaurar.Text=restaurar.AccessibleName=inicioRapido?UI.F("Usar {0}",Alternativa()):UI.F("Restaurar {0}",Tecla.Padrao);
      restaurar.Width=Math.Max(D(142),TextRenderer.MeasureText(restaurar.Text,corpo,Size.Empty,Visual.Flags).Width+D(12));
      restaurar.Left=D(458)-restaurar.Width;
      restaurar.Enabled=inicioRapido||!padrao;
      restaurar.Visible=pagina==Geral&&restaurar.Enabled;
      gravar.Bounds=R(22,linhaAtalho,436,42);
      if(restaurar.Enabled)gravar.Width=restaurar.Left-D(8)-gravar.Left;
      dica.ForeColor=erro!=null?t.gold:t.sub;
      dica.Text=erro!=null?UI.T(erro):gravando?UI.T("Use Insert ou combine uma tecla com Ctrl ou Alt. Esc cancela."):
        padrao?UI.T("Insert fica reservado enquanto o atalho está ativo."):UI.T("Selecione as teclas para mudar a combinação.");
      gravar.AccessibleDescription=dica.Text;
      if(inicioRapido)salvar.Enabled=!gravando;
      else Validar();
    }
    void CancelarGravacao(){
      if(gravando)ExibirAtalho(false);
    }
    protected override bool ProcessCmdKey(ref Message m,Keys teclas){
      // Um Esc mantido pressionado não deve também fechar a janela.
      Keys codigo=teclas&Keys.KeyCode;
      if(codigo==Keys.Escape&&(m.LParam.ToInt64()&0x40000000)!=0)return true;
      if(!gravando){
        if(!inicioRapido&&(teclas==(Keys.Control|Keys.Tab)||teclas==(Keys.Control|Keys.Shift|Keys.Tab))){
          int passo=(teclas&Keys.Shift)==0?1:-1;
          Ir((pagina+passo+paginas.Length)%paginas.Length);return true;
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
      if(!conectada)mensagem=UI.T("Para entrar, abra Conta ChatGPT no menu do Traduz.");
      else if(!modelos.Enabled)mensagem=String.IsNullOrWhiteSpace(aviso)?UI.T("Não foi possível carregar os modelos. Tente novamente."):UI.T(aviso);
      else if(Modelo==null)mensagem=UI.T("Escolha um modelo e o esforço para salvar.");
      else if(Esforco==null)mensagem=UI.T("Escolha o esforço para este modelo.");
      else if(Esforco=="default")mensagem=UI.T("Este modelo usa o esforço padrão do ChatGPT.");
      else mensagem=Esforco=="low"?UI.T("Esforço baixo prioriza respostas rápidas."):UI.T("Um esforço maior pode aumentar o tempo de resposta.");
      estadoModelo.Text=mensagem;
      estadoModelo.ForeColor=!pronto||conectada&&!modelos.Enabled&&mensagem!=UI.T("Consultando modelos…")?t.gold:t.sub;
      AccessibleDescription=modelos.AccessibleDescription=niveis.AccessibleDescription=mensagem;
      string termos=Perfil.Normalizar(glossario.Text),falha=Perfil.ErroGlossario(termos);
      glossarioValido=falha==null;
      estadoGlossario.Text=falha!=null?UI.T(falha):UI.F("{0} / {1} caracteres",termos.Length,Perfil.LimiteGlossario);
      estadoGlossario.ForeColor=falha==null?t.sub:t.gold;
      glossario.AccessibleDescription=estadoGlossario.Text;
      salvar.Enabled=!gravando&&glossarioValido&&pronto;
      Invalidate();
    }
    internal static string Nome(string id){
      switch(id){
        case "none":return UI.T("Nenhum");
        case "minimal":return UI.T("Mínimo");
        case "low":return UI.T("Baixo");
        case "medium":return UI.T("Médio");
        case "high":return UI.T("Alto");
        case "xhigh":return UI.T("Extra alto");
        case "ultra":return UI.T("Ultra");
        case "max":return UI.T("Máximo");
        case "default":return UI.T("Padrão");
        default:return id;
      }
    }
    // O Windows continua responsável por teclado, acessibilidade e lista aberta.
    // Aplicar o tema à face fechada também quando impressa em um bitmap.
    void Lista(ComboBox c,string nome,int x,int y,int w){
      c.Name=nome;c.AccessibleName=UI.T(nome);c.TabIndex=Controls.Count;c.Font=valor;
      c.Bounds=R(x,y,w,34);
      Controls.Add(c);
    }
    Panel Grupo(string nome,int y,string[] itens,string atual,Action<string> mudar){
      bool secao=nome=="Seções";
      var grupo=new Panel{AccessibleName=UI.T(nome),AccessibleRole=AccessibleRole.Grouping,
        Bounds=secao?R(10,y,456,42):R(14,y,452,40),TabIndex=Controls.Count};
      Controls.Add(grupo);
      // Reserve espaço para cada rótulo antes de distribuir a sobra entre os controles.
      int livre=grupo.Width,x=0;
      var medidas=new int[itens.Length];
      for(int i=0;i<itens.Length;i++){
        medidas[i]=TextRenderer.MeasureText(UI.T(itens[i]),corpo,Size.Empty,Visual.Flags).Width+(secao?0:D(31));
        livre-=medidas[i];
      }
      if(secao)livre=Math.Min(livre,D(30)*itens.Length);
      foreach(string item in itens){
        int i=grupo.Controls.Count;
        int extra=livre/(itens.Length-i);
        var b=new Escolha(this){Name=item,Text=UI.T(item),AccessibleName=UI.T(item),Font=corpo,TabIndex=i,Checked=item==atual,
          Bounds=new Rectangle(x,0,medidas[i]+extra,grupo.Height)};
        livre-=extra;x+=b.Width;
        grupo.Controls.Add(b);
        b.CheckedChanged+=(s,e)=>{if(b.Checked)mudar(b.Name);};
      }
      return grupo;
    }
    Button Botao(string nome,int x,int y,int w,bool link=false,bool principal=false){
      var b=new Comando(t,principal,link){Text=nome,AccessibleName=nome,TabIndex=Controls.Count,Bounds=R(x,y,w,40),Font=corpo};
      Controls.Add(b);return b;
    }
    // Preserve o CheckBox nativo para Espaço, leitores de tela e a ordem de foco.
    protected override void OnMouseDown(MouseEventArgs e){
      base.OnMouseDown(e);
      if(pagina==Traducao&&R(22,277,436,106).Contains(e.Location))glossario.Focus();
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
      Timer animacao;
      readonly System.Diagnostics.Stopwatch relogio=new System.Diagnostics.Stopwatch();
      float origem,posicao;
      internal OpcaoSistema(Opcoes p){pai=p;DoubleBuffered=true;}
      protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
      protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;Invalidate();}
      protected override void OnCheckedChanged(EventArgs e){
        base.OnCheckedChanged(e);
        if(!IsHandleCreated||!Visible||!Visual.Movimento||SystemInformation.HighContrast){Concluir();return;}
        if(animacao==null){
          animacao=new Timer{Interval=16};
          animacao.Tick+=(s,a)=>{
            double u=Math.Min(1,relogio.ElapsedMilliseconds/145d);
            if(u>=1){Concluir();return;}
            posicao=origem+((Checked?1:0)-origem)*(float)(1-Math.Pow(1-u,3));
            Invalidate();
          };
        }
        origem=posicao;relogio.Restart();animacao.Start();
      }
      void Concluir(){
        if(animacao!=null)animacao.Stop();
        relogio.Stop();posicao=Checked?1:0;Invalidate();
      }
      protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(!Visible)Concluir();}
      protected override void Dispose(bool disposing){
        if(disposing&&animacao!=null){animacao.Dispose();animacao=null;}
        base.Dispose(disposing);
      }
      protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;var t=pai.t;float z=pai.z;
        bool hc=SystemInformation.HighContrast;
        Color fundo=sobre&&!hc?t.hover:t.bg;
        g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
        if(fundo!=t.bg)using(var p=Visual.Round(0,0,Width-1,Height-1,7*z))
          using(var b=new SolidBrush(fundo))g.FillPath(b,p);
        int x=Width-pai.D(50),inicio=pai.D(8),largura=x-inicio-pai.D(15);
        var flags=Visual.Flags|TextFormatFlags.WordBreak;
        int h=TextRenderer.MeasureText(g,AccessibleDescription,pai.detalhe,new Size(largura,Height),flags).Height;
        int topo=Math.Max(pai.D(4),(Height-pai.D(25)-h)/2);
        Visual.Label(g,Text,pai.corpo,t.fg,new Rectangle(inicio,topo,largura,pai.D(21)),TextFormatFlags.SingleLine);
        topo+=pai.D(25);
        TextRenderer.DrawText(g,AccessibleDescription,pai.detalhe,new Rectangle(inicio,topo,largura,Height-topo),t.sub,flags);
        int y=(Height-pai.D(23))/2;
        Color ativo=hc?SystemColors.Highlight:t.blue;
        Color trilho=Visual.Mix(fundo,ativo,posicao),linha=Visual.Mix(t.sub,ativo,posicao);
        Color claro=hc?SystemColors.HighlightText:t.bg;
        // A posição distingue os estados mesmo em alto contraste ou sem cor.
        using(var p=Visual.Round(x,y,41*z,22*z,11*z))
        using(var borda=new Pen(linha,1.35f*z))
        using(var fill=new SolidBrush(trilho))
        using(var bola=new SolidBrush(Visual.Mix(t.sub,claro,posicao))){
          g.FillPath(fill,p);g.DrawPath(borda,p);
          g.FillEllipse(bola,x+(4+19*posicao)*z,y+4*z,14*z,14*z);
        }
        if(Focused&&ShowFocusCues)Visual.Foco(g,ClientRectangle,t.focus,z);
      }
    }
    sealed class Escolha:RadioButton{
      readonly Opcoes pai;
      bool sobre;
      internal Escolha(Opcoes p){pai=p;Appearance=Appearance.Button;DoubleBuffered=true;Cursor=Cursors.Hand;}
      protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
      protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;Invalidate();}
      protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;var t=pai.t;float z=pai.z;
        bool aba=Parent==pai.abas,hc=SystemInformation.HighContrast;
        var b=ClientRectangle;int meio=Height/2;
        Color fg=hc?t.fg:Checked?t.fg:aba?t.sub:t.fg;
        g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(t.bg);
        if(sobre||hc&&Checked){
          using(var p=Visual.Round(1,pai.D(3),Width-3,Height-pai.D(6),6*z))
          using(var pincel=new SolidBrush(hc?SystemColors.Highlight:t.hover))g.FillPath(pincel,p);
          if(hc)fg=SystemColors.HighlightText;
        }
        if(aba){
          int larg=TextRenderer.MeasureText(g,Text,Font,Size.Empty,Visual.Flags).Width;
          Visual.Label(g,Text,Font,fg,b,TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter);
          if(Checked)using(var marca=new SolidBrush(hc?fg:t.blue))
            g.FillRectangle(marca,(Width-larg)/2,Height-pai.D(3),larg,pai.D(3));
        }else{
          int x=pai.D(9),r=pai.D(7);
          var tinta=hc?fg:Checked?t.blue:t.sub;
          using(var p=new Pen(tinta,(Checked?1.7f:1.2f)*z))g.DrawEllipse(p,x,meio-r,2*r,2*r);
          if(Checked)using(var pincel=new SolidBrush(tinta))
            g.FillEllipse(pincel,x+r-3.6f*z,meio-3.6f*z,7.2f*z,7.2f*z);
          b.X=pai.D(31);b.Width-=b.X;
          Visual.Label(g,Text,Font,fg,b,TextFormatFlags.SingleLine);
        }
        if(Focused&&ShowFocusCues)Visual.Foco(g,ClientRectangle,hc?fg:t.focus,z);
      }
    }
    sealed class Acao:Button{
      readonly Opcoes pai;
      bool sobre,pressionado;
      internal Acao(Opcoes p){pai=p;DoubleBuffered=true;Cursor=Cursors.Hand;UseMnemonic=false;}
      protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
      protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;Invalidate();}
      protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressionado=e.Button==MouseButtons.Left;Invalidate();}
      protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);pressionado=false;Invalidate();}
      protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;var t=pai.t;float z=pai.z;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        bool hc=SystemInformation.HighContrast;
        if(this==pai.fechar){
          var salvo=g.Save();
          g.TranslateTransform(-Left,-Top);
          Visual.Cena(g,pai.R(0,0,largura,56),t,z);
          g.Restore(salvo);
          int x=Width/2,y=Height/2,r=pai.D(5);
          if(sobre)using(var b=new SolidBrush(hc?SystemColors.Highlight:t.screenHover))
            g.FillEllipse(b,1,1,Width-3,Height-3);
          using(var p=Visual.Stroke(hc&&sobre?SystemColors.HighlightText:t.ink,1.6f*z)){
            g.DrawLine(p,x-r,y-r,x+r,y+r);g.DrawLine(p,x-r,y+r,x+r,y-r);
          }
          if(Focused&&ShowFocusCues)Visual.Foco(g,ClientRectangle,t.ink,z);
          return;
        }
        g.Clear(t.bg);
        bool gravando=pai.gravando;
        Color realce=hc?t.fg:t.blue;
        if(sobre||gravando){
          using(var p=Visual.Round(1,1,Width-3,Height-3,7*z))
          using(var fundo=new SolidBrush(hc?t.bg:gravando?t.tint:t.hover))
          using(var linha=new Pen(gravando?realce:t.edge,z)){g.FillPath(fundo,p);g.DrawPath(linha,p);}
        }
        if(gravando){
          using(var marca=new SolidBrush(realce))g.FillEllipse(marca,14*z,Height/2-4*z,8*z,8*z);
          Visual.Label(g,Text,Font,realce,new Rectangle(pai.D(31),0,Width-pai.D(39),Height),TextFormatFlags.SingleLine);
        }else{
          int fim=Combinacao.Desenhar(g,new Rectangle(pai.D(2),0,Width-pai.D(40),Height),t,Font,Text,z,sobre&&pressionado);
          string alterar=UI.T("Alterar");
          int rotulo=TextRenderer.MeasureText(g,alterar,Font,Size.Empty,Visual.Flags).Width+pai.D(30);
          bool nome=fim+rotulo+pai.D(20)<Width;
          int x=nome?Width-rotulo:Width-pai.D(29);
          using(var p=Visual.Stroke(realce,1.5f*z)){
            float y=Height/2-7*z;
            g.DrawPolygon(p,new[]{new PointF(x,y+14*z),new PointF(x+4*z,y+13*z),new PointF(x+14*z,y+3*z),
              new PointF(x+11*z,y),new PointF(x+z,y+10*z)});
            g.DrawLine(p,x+8*z,y+3*z,x+11*z,y+6*z);
          }
          if(nome)Visual.Label(g,alterar,Font,realce,new Rectangle(x+pai.D(21),0,Width-x-pai.D(21),Height),TextFormatFlags.SingleLine);
        }
        if(Focused&&ShowFocusCues)Visual.Foco(g,ClientRectangle,t.focus,z);
      }
    }
    protected override void WndProc(ref Message m){
      base.WndProc(ref m);
      if(m.Msg==0x84&&m.Result==(IntPtr)1&&PointToClient(Cursor.Position).Y<D(56))m.Result=(IntPtr)2;
    }
    protected override void OnPaint(PaintEventArgs e){
      var g=e.Graphics;
      Visual.Cena(g,R(0,0,largura,56),t,z);
      g.SmoothingMode=SmoothingMode.AntiAlias;
      Visual.Selo(g,D(22),D(13),D(30));
      string revisar=inicioRapido?"":pagina!=Geral&&(Modelo==null||Esforco==null)?UI.T("Revise a seção Geral"):
        pagina!=Traducao&&!glossarioValido?UI.T("Revise a seção Tradução"):"";
      Visual.Label(g,inicioRapido?"Traduz":UI.T("Preferências"),titulo,t.ink,R(64,6,revisar==""?325:160,44),TextFormatFlags.SingleLine);
      if(revisar!="")Visual.Label(g,revisar,detalhe,t.muted,R(228,5,188,46),TextFormatFlags.WordBreak|TextFormatFlags.Right);
      using(var p=Visual.Round(1,1,Width-3,Height-3,D(14)))
      using(var pen=new Pen(t.edge,z)){
        var recorte=g.Save();
        g.SetClip(R(0,0,largura,56),CombineMode.Intersect);
        using(var borda=new Pen(t.line,z))g.DrawPath(borda,p);
        g.Restore(recorte);
        recorte=g.Save();
        g.SetClip(R(0,56,largura,altura-56),CombineMode.Intersect);
        g.DrawPath(pen,p);
        g.Restore(recorte);
        g.DrawLine(pen,D(22),D(rodape),D(458),D(rodape));
        if(!inicioRapido)g.DrawLine(pen,D(22),D(98),D(458),D(98));
        if(pagina==Sistema)foreach(int y in new[]{217,333})g.DrawLine(pen,D(22),D(y),D(458),D(y));
        if(pagina==Idiomas)g.DrawLine(pen,D(22),D(385),D(458),D(385));
      }
      if(pagina==Geral&&!inicioRapido){
        using(var caneta=Visual.Stroke(conectada?t.blue:t.sub,1.5f*z)){
          g.DrawEllipse(caneta,D(23),D(411),D(14),D(14));
          if(conectada)g.DrawLines(caneta,new[]{new Point(D(26),D(418)),new Point(D(29),D(421)),new Point(D(34),D(415))});
          else g.DrawLine(caneta,D(27),D(418),D(33),D(418));
        }
        Visual.Label(g,UI.T("Modelo"),corpo,t.fg,R(22,282,266,27),TextFormatFlags.SingleLine);
        Visual.Label(g,UI.T("Esforço"),corpo,t.fg,R(302,282,156,27),TextFormatFlags.SingleLine);
        Visual.Label(g,UI.T("Tom inicial"),corpo,t.fg,R(22,223,436,19),TextFormatFlags.SingleLine);
        Visual.Label(g,UI.T("Atalho de tradução"),corpo,t.fg,R(22,109,436,27),TextFormatFlags.SingleLine);
      }else if(pagina==Idiomas||inicioRapido){
        Visual.Label(g,UI.T("Idioma principal"),corpo,t.fg,R(22,106,436,27),TextFormatFlags.SingleLine);
        Visual.Label(g,UI.T("Idiomas de destino"),corpo,t.fg,R(22,214,436,27),TextFormatFlags.SingleLine);
        if(inicioRapido)Visual.Label(g,UI.T("Atalho de tradução"),corpo,t.fg,R(22,339,436,27),TextFormatFlags.SingleLine);
        else Visual.Label(g,UI.T("Idioma da interface"),corpo,t.fg,R(22,386,436,22),TextFormatFlags.SingleLine);
      }else if(pagina==Traducao){
        using(var moldura=Visual.Round(D(22),D(277),D(436),D(106),D(7)))
        using(var b=new SolidBrush(glossario.BackColor))
        using(var linha=new Pen(!glossarioValido?t.gold:glossario.Focused?t.focus:t.edge,glossario.Focused?2*z:z)){
          g.FillPath(b,moldura);g.DrawPath(linha,moldura);
        }
        Visual.Label(g,UI.T("Espanhol"),corpo,t.fg,R(22,109,156,27),TextFormatFlags.SingleLine);
        Visual.Label(g,UI.T("Contexto"),corpo,t.fg,R(192,109,266,27),TextFormatFlags.SingleLine);
        Visual.Label(g,UI.T("Termos a preservar"),corpo,t.fg,R(22,247,215,27),TextFormatFlags.SingleLine);
        Visual.Label(g,UI.T("Um por linha"),detalhe,t.sub,R(270,247,188,27),TextFormatFlags.SingleLine|TextFormatFlags.Right);
      }
    }
    protected override void Dispose(bool disposing){
      base.Dispose(disposing);
      if(disposing){explicacao.Dispose();corpo.Dispose();titulo.Dispose();detalhe.Dispose();valor.Dispose();}
    }
  }
  // As mesmas teclas aparecem no gravador e na prática. O nome acessível é a combinação por extenso.
  static class Combinacao{
    static int Tecla(string texto,Font f,float z){
      return Math.Max((int)Math.Round(30*z),TextRenderer.MeasureText(texto,f,Size.Empty,Visual.Flags).Width+(int)Math.Round(19*z));
    }
    internal static int Largura(string texto,Font f,float z){
      int w=0;
      foreach(string tecla in texto.Split('+'))w+=Tecla(tecla.Trim(),f,z)+(w==0?0:(int)Math.Round(17*z));
      return w;
    }
    internal static int Desenhar(Graphics g,Rectangle area,Visual.Theme t,Font f,string texto,float z,bool pressionado){
      string[] teclas=texto.Split('+');
      int gap=(int)Math.Round(17*z),h=Math.Min(area.Height,(int)Math.Round(34*z));
      int x=area.Left,y=area.Top+(area.Height-h)/2,largura=0;
      int[] medidas=new int[teclas.Length];
      for(int i=0;i<teclas.Length;i++){
        teclas[i]=teclas[i].Trim();
        medidas[i]=Tecla(teclas[i],f,z);
        largura+=medidas[i]+(i==0?0:gap);
      }
      if(largura>area.Width&&teclas.Length>1){
        int n=teclas.Length-1;
        int reduzir=Math.Min(gap-(int)Math.Round(12*z),(largura-area.Width+n-1)/n);
        gap-=reduzir;largura-=n*reduzir;
        if(largura>area.Width){
          // Preserve as quatro teclas de Ctrl + Alt + Shift + Num 9 em DPI fracionário.
          int retirar=Math.Min((int)Math.Round(8*z),(largura-area.Width+n)/teclas.Length);
          for(int i=0;i<medidas.Length;i++)medidas[i]-=retirar;
          largura-=teclas.Length*retirar;
        }
      }
      if(largura>area.Width){
        var caixa=new Rectangle(x,y,area.Width,h);
        Visual.Tecla(g,caixa,t,f,texto,z,pressionado);return caixa.Right;
      }
      using(var p=Visual.Stroke(t.sub,1.35f*z)){
        for(int i=0;i<teclas.Length;i++){
          if(i!=0){
            int cx=x+gap/2,cy=y+h/2,r=(int)Math.Round(3*z);
            g.DrawLine(p,cx-r,cy,cx+r,cy);g.DrawLine(p,cx,cy-r,cx,cy+r);x+=gap;
          }
          Visual.Tecla(g,new Rectangle(x,y,medidas[i],h),t,f,teclas[i],z,pressionado);x+=medidas[i];
        }
      }
      return x;
    }
  }
}
