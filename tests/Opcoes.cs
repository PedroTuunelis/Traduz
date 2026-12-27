using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace Traduz {
  static class TesteOpcoes {
    static void Exigir(bool ok,string caso){
      if(!ok)throw new Exception(caso);
      Console.WriteLine("OK "+caso);
    }
    static RadioButton Opcao(Opcoes tela,string nome){
      foreach(Control grupo in tela.Controls)
        foreach(Control item in grupo.Controls)
          if(item is RadioButton&&item.Text==nome)return (RadioButton)item;
      throw new Exception(nome);
    }
    // Chama apenas o pré-processamento da janela isolada. Sem enviar teclas ao Windows.
    static bool Combinar(Form f,Keys teclas,bool repetida=false){
      var m=Message.Create(f.Handle,(teclas&Keys.Alt)!=0?0x104:0x100,
        (IntPtr)(int)(teclas&Keys.KeyCode),(IntPtr)(repetida?0x40000001:1));
      return (bool)f.GetType().GetMethod("ProcessCmdKey",BindingFlags.NonPublic|BindingFlags.Instance)
        .Invoke(f,new object[]{m,teclas});
    }
    static void Previa(Opcoes f,string nome){
      using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,f.ClientRectangle);b.Save(nome+".png");}
    }
    static void Testar(bool cancelar,bool imagem){
      string[][] dados={
        new[]{"ChatGPT","gpt-sol","GPT-6.2 Sol","low,medium,high,xhigh,ultra"},
        new[]{"ChatGPT","gpt-mini","Mini","medium,high"},
        new[]{"ChatGPT","gpt-auto","Automático","default"}
      };
      int chamadas=0;
      Tecla recebida=null,inicial;string mensagem;
      Exigir(Tecla.Tentar(Keys.Control|Keys.Shift|Keys.Y,out inicial,out mensagem),"atalho inicial válido");
      var perfil=new Perfil("ChatGPT","gpt-sol","low","Profissional");
      using(var carregando=new Opcoes(perfil.Tom,perfil.Conta,perfil.Modelo,perfil.Esforco,null,"Consultando modelos…",inicial)){
        Exigir(!carregando.Controls["Modelo"].Enabled&&carregando.Modelo=="gpt-sol","preferências antes da rede");
        Opcao(carregando,"Informal").Checked=true;
        carregando.ReceberModelos(dados,null,perfil);
        Exigir(carregando.Controls["Modelo"].Enabled&&carregando.Esforco=="low"&&Opcao(carregando,"Informal").Checked,
          "carregar modelos preserva a edição do tom");
      }
      using(var f=new Opcoes("Profissional","ChatGPT","gpt-sol","low",dados,null,inicial,
        tecla=>{recebida=tecla;return ++chamadas==1?"Este atalho já está em uso. Escolha outro.":null;})){
        Exception erro=null;
        f.Shown+=(s,e)=>{
          try{
            Exigir(f.Controls["Plano"].Text=="ChatGPT conectado"&&f.Controls["GerenciarUso"].Text=="Gerenciar uso",
              "plano conectado e acesso ao uso sem identificação");
            var modelo=(ComboBox)f.Controls["Modelo"];
            var nivel=(ComboBox)f.Controls["Esforço"];
            Exigir(f.Modelo=="gpt-sol"&&f.Esforco=="low"&&nivel.Items.Count==5&&Opcao(f,"Profissional").Checked,"preferências iniciais");
            var gravar=(Button)f.Controls["Atalho"];
            var restaurar=(Button)f.Controls["Restaurar"];
            var salvar=(Button)f.AcceptButton;
            var dica=f.Controls["DicaAtalho"];
            Exigir(gravar.Text==inicial.ToString()&&restaurar.Enabled,"mostra o atalho salvo");
            if(imagem)Previa(f,!cancelar?"contas":"preferencias");
            if(!cancelar)f.GravarAtalho();else gravar.PerformClick();
            if(imagem&&!cancelar)Previa(f,"gravando");
            string instrucao=dica.Text;
            Exigir(!salvar.Enabled&&Combinar(f,Keys.Menu|Keys.Alt)&&dica.Text==instrucao,"aguarda a tecla principal");
            Exigir(Combinar(f,Keys.Alt|Keys.F4)&&f.DialogResult==DialogResult.None,"Alt + F4 não fecha durante a captura");
            Exigir(instrucao.Contains("Insert")&&Combinar(f,Keys.G)&&dica.Text!=instrucao&&!salvar.Enabled,
              "orienta Insert e rejeita letra solta");
            Exigir(Combinar(f,Keys.Insert)&&f.AtalhoEscolhido.Combinacao==Keys.Insert&&gravar.Text=="Insert"&&
              salvar.Enabled&&!restaurar.Enabled&&chamadas==0,"Insert sozinho é exibido e fica pendente");
            f.ReceberAtalho(inicial);
            Exigir(gravar.Text=="Insert","fora da captura, o atalho ativo não altera a escolha");
            gravar.PerformClick();f.ReceberAtalho(inicial);
            Exigir(gravar.Text==inicial.ToString()&&salvar.Enabled&&chamadas==0,
              "captura também recebe a combinação que o Windows já registrou");
            gravar.PerformClick();Combinar(f,Keys.Insert);
            gravar.PerformClick();
            Exigir(Combinar(f,inicial.Combinacao)&&gravar.Text==inicial.ToString()&&restaurar.Enabled&&chamadas==0,
              "troca de Insert de volta à combinação anterior");
            gravar.PerformClick();
            Exigir(Combinar(f,Keys.Escape)&&Combinar(f,Keys.Escape,true)&&salvar.Enabled&&
              f.AtalhoEscolhido.Combinacao==inicial.Combinacao&&f.DialogResult==DialogResult.None,"Esc cancela só a captura");
            restaurar.PerformClick();
            Exigir(!restaurar.Enabled&&gravar.Text==Tecla.Padrao.ToString()&&chamadas==0,"restauração pendente");
            gravar.PerformClick();
            Exigir(Combinar(f,Keys.Alt|Keys.J)&&f.AtalhoEscolhido.Combinacao==(Keys.Alt|Keys.J)&&
              salvar.Enabled&&chamadas==0,"Alt + letra fica pendente");
            Opcao(f,"Direto").PerformClick();
            modelo.SelectedIndex=1;
            Exigir(f.Tom=="Direto"&&f.Modelo=="gpt-mini"&&f.Esforco==null&&nivel.Items.Count==2&&!salvar.Enabled,"novo modelo requer esforço explícito");
            nivel.SelectedIndex=1;
            Exigir(f.Esforco=="high","esforço em inglês");
            if(!cancelar){
              modelo.SelectedIndex=2;
              Exigir(!salvar.Enabled&&nivel.Items.Count==1,"novo modelo com esforço padrão pede confirmação");
              nivel.SelectedIndex=0;
              Exigir(nivel.Text=="Padrão"&&f.Esforco=="default"&&f.NovoPerfil().Valido,"esforço padrão disponível");
              modelo.SelectedIndex=1;
              Exigir(f.Modelo=="gpt-mini"&&f.Esforco=="high","restaura esforço ao voltar ao modelo");
              salvar.PerformClick();
              Exigir(chamadas==1&&recebida.Combinacao==(Keys.Alt|Keys.J)&&dica.Text.Contains("em uso")&&
                f.DialogResult==DialogResult.None&&f.Modelo=="gpt-mini"&&f.Esforco=="high","conflito mantém preferências abertas");
              if(imagem)Previa(f,"conflito");
              restaurar.PerformClick();salvar.PerformClick();
              Exigir(chamadas==2&&recebida.Combinacao==Tecla.Padrao.Combinacao,"nova tentativa usa atalho corrigido");
            }else{
              f.CancelButton.PerformClick();
              Exigir(chamadas==0,"cancelar descarta o novo atalho");
            }
          }catch(Exception x){erro=x;f.Close();}
        };
        var resultado=f.ShowDialog();
        if(erro!=null)throw erro;
        Exigir(resultado==(cancelar?DialogResult.Cancel:DialogResult.OK),"resultado do diálogo");
      }
    }
    static void ConferirLayout(Form tela,Rectangle? areaSimulada=null){
      var area=areaSimulada??tela.ClientRectangle;
      foreach(Control a in tela.Controls){
        if(!a.Visible)continue;
        if(!area.Contains(a.Bounds))throw new Exception("Fora da janela "+area+": "+a.Name+" "+a.Text+" "+a.Bounds);
        foreach(Control b in tela.Controls){
          if(a!=b&&b.Visible&&a.Bounds.IntersectsWith(b.Bounds))throw new Exception("Sobreposição: "+a.Text+" e "+b.Text);
        }
      }
    }
    static void Abas(bool imagem){
      var perfil=new Perfil(regiao:"México",contexto:"Negócios",glossario:"API\nTraduz",formalidade:true,historico:true);
      var dados=new[]{new[]{"ChatGPT",perfil.Modelo,"GPT-6.2 Sol","low,medium"}};
      int salvos=0;
      using(var f=new Opcoes(perfil.Tom,perfil.Conta,perfil.Modelo,perfil.Esforco,dados,null,null,t=>{salvos++;return null;},perfil)){
        Exception erro=null;
        f.Shown+=(o,e)=>{
          try{
            ConferirLayout(f);
            var termos=(TextBox)f.Controls["Glossário"];
            var salvar=(Button)f.AcceptButton;
            Exigir(!termos.Visible&&Combinar(f,Keys.Control|Keys.Tab)&&termos.Visible,"Ctrl + Tab abre Tradução");
            ConferirLayout(f);
            Exigir(f.NovoPerfil().Glossario==perfil.Glossario&&f.NovoPerfil().Formalidade&&
              f.NovoPerfil().Regiao=="México"&&f.NovoPerfil().Contexto=="Negócios","reabre termos e contexto");
            if(imagem)Previa(f,"traducao");
            termos.Text=String.Join("\r\n",new[]{"API","Build","CLI","Dados","Evento","Fila","Grupo","Host","Item","Job","KPI","Log","Meta"});
            termos.Select(0,3);termos.ScrollToCaret();
            int inicio=termos.GetPositionFromCharIndex(0).Y;
            typeof(Control).GetMethod("OnMouseWheel",BindingFlags.Instance|BindingFlags.NonPublic)
              .Invoke(termos,new object[]{new MouseEventArgs(MouseButtons.None,0,2,2,-120)});
            Exigir(termos.SelectedText=="API"&&(SystemInformation.MouseWheelScrollLines==0||
              termos.GetPositionFromCharIndex(0).Y<inicio),"rolar termos preserva a seleção");
            termos.Text=new string('x',601);
            Exigir(!salvar.Enabled&&Combinar(f,Keys.Control|Keys.S)&&salvos==0,"não trunca nem grava glossário acima do limite");
            termos.Text="CLI\r\nAPI";
            ((ComboBox)f.Controls["Espanhol"]).SelectedItem="Argentina";
            ((ComboBox)f.Controls["Contexto"]).SelectedItem="Tecnologia e produto";
            Exigir(salvar.Enabled&&Combinar(f,Keys.Control|Keys.Tab)&&!termos.Visible,"corrige glossário e abre Sistema");
            ConferirLayout(f);
            if(imagem)Previa(f,"sistema");
            Opcao(f,"Geral").PerformClick();
            Exigir(!f.Controls["Restaurar"].Visible,"atalho padrão não sobrepõe o gravador depois de trocar de aba");
            Opcao(f,"Sistema").PerformClick();
            int opcoes=0;
            foreach(Control c in f.Controls)if(c is CheckBox&&c.Visible){
              ((CheckBox)c).Checked=!((CheckBox)c).Checked;
              opcoes++;
            }
            Exigir(opcoes==3,"Sistema contém só modo discreto, histórico e inicialização");
            var p=f.NovoPerfil();
            Exigir(p.Valido&&p.Discreto&&p.Iniciar&&!p.Historico&&p.Formalidade&&
              p.Glossario=="CLI\nAPI"&&p.Regiao=="Argentina"&&p.Contexto=="Tecnologia e produto","opções independentes entre abas");
            f.GravarAtalho();Combinar(f,Keys.Control|Keys.Alt|Keys.F7);
            Exigir(salvos==0&&salvar.Enabled&&f.AtalhoEscolhido.Combinacao==(Keys.Control|Keys.Alt|Keys.F7),
              "combinação liberada pode ser o único atalho");
            ((Button)f.Controls["Restaurar"]).PerformClick();
            Exigir(Combinar(f,Keys.Control|Keys.Shift|Keys.Tab)&&Opcao(f,"Sistema").Checked,"Ctrl + Shift + Tab volta à última seção");
            Combinar(f,Keys.Control|Keys.S);
          }catch(Exception x){erro=x;f.Close();}
        };
        var resultado=f.ShowDialog();
        if(erro!=null)throw erro;
        Exigir(resultado==DialogResult.OK&&salvos==1,"Ctrl + S grava uma vez");
      }
    }
    static void AcaoPainel(Leitura painel,string nome){
      foreach(Control c in painel.Controls)
        if(c is Button&&c.Visible&&c.Enabled&&c.Text==nome){((Button)c).PerformClick();return;}
      throw new Exception("Ação do painel indisponível: "+nome);
    }
    static void Conferencia(){
      var area=new Rectangle(-1366,-80,1366,720);
      var ponto=new Point(-1200,20);var mouse=new Point(-100,540);
      var r=Ancora.Afastar(area,448,240,16,ponto,mouse);
      Exigir(area.Contains(r)&&!r.Contains(ponto)&&!r.Contains(mouse),"evita o cursor e o ponto de edição");
      using(var f=new Leitura()){
        int pedidos=0;
        f.Reversa+=()=>{pedidos++;f.Esperar("Conferindo…");};
        var lista=new Versoes("Olá!","Hello!","EN"){Aviso="Confira os números."};
        lista.Adicionar("Informal","Hi!");
        f.Mostrar(lista,true,false);
        ConferirLayout(f);
        var pt=(TextBox)f.Controls[1];
          Exigir(f.ActiveControl==f.Controls[0],"o menu começa com a tradução em foco");
          AcaoPainel(f,"Ajustes");
          AcaoPainel(f,"Ajustes");
          Exigir(f.ActiveControl!=null&&f.ActiveControl.Text=="Profissional"&&
            f.SelectNextControl(f.ActiveControl,true,true,false,false)&&f.ActiveControl.Text=="Informal",
            "abrir os ajustes pelo menu leva aos tons em ordem de leitura");
        Combinar(f,Keys.Control|Keys.R);
        Exigir(f.AccessibleDescription==lista.Aviso&&pedidos==0&&!f.Esperando,"Ctrl + R não pede uma conferência");
        AcaoPainel(f,"Conferir em português");
        Exigir(pedidos==1&&f.Esperando,"conferência explícita");
        f.MostrarReversa("Oi!",true);
        Exigir(pt.Visible&&pt.ReadOnly&&pt.Text=="Oi!"&&f.Conteudo=="Hi!"&&f.AccessibleDescription.Contains("nomes"),
          "a conferência preserva a tradução e o alerta");
        ConferirLayout(f);
        Combinar(f,Keys.Alt|Keys.Left);Combinar(f,Keys.Control|Keys.PageUp);
        Exigir(pt.Visible&&f.Conteudo=="Hi!","atalhos antigos não trocam a versão");
        AcaoPainel(f,"Anterior");
        Exigir(!pt.Visible&&pt.TextLength==0&&f.Conteudo=="Hello!","mudar de versão limpa a conferência");
        foreach(float escala in new[]{1f,1.25f,1.5f,1.75f,2f}){
          var pequena=new Rectangle(-1024,-100,1024,520);
          f.PrepararLista(lista,pequena,escala,true);
          f.MostrarReversa(new string('x',1800),true);
          ConferirLayout(f);
          Exigir(pequena.Contains(f.Bounds)&&pt.ScrollBars==ScrollBars.Vertical,"conferência em tela baixa "+escala);
        }
        f.Limpar();
        foreach(var dados in new[]{new Versoes("Hello","Olá","PT"),new Versoes("ola","Olá","ES"){Correcao=true}}){
          f.Mostrar(dados,true,false);
          Combinar(f,Keys.Control|Keys.R);
          Exigir(pedidos==1&&!pt.Visible&&pt.TextLength==0,"sem conferência em português ou correção");
          foreach(Control c in f.Controls)if(c.Visible&&(c.Text=="Conferir em português"||dados.Correcao&&c.Text=="Informal"))
            throw new Exception("Ação visível indevidamente");
          f.Limpar();
        }
      }
    }
    static void Perfis(){
      string arquivo=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"perfil-"+Guid.NewGuid().ToString("N")+".txt");
      try{
        var inicial=Perfil.Ler(arquivo);
        Exigir(inicial.Valido&&inicial.Conta=="ChatGPT"&&inicial.Modelo=="gpt-6.2-sol"&&inicial.Esforco=="low","primeiro uso preserva Sol baixo");
        File.WriteAllText(arquivo,"ChatGPT|gpt-6.2-sol|medium|Direto");
        var legado=Perfil.Ler(arquivo);
        Exigir(legado.Valido&&legado.Tom=="Direto"&&legado.Esforco=="medium"&&!legado.Iniciar&&!legado.Discreto&&
          !legado.Historico&&!legado.Formalidade&&legado.Glossario==""&&legado.Contexto=="Geral"&&legado.Regiao=="Neutro",
          "perfil legado mantém as novas opções desligadas");
        File.WriteAllText(arquivo,"v2|ChatGPT|gpt-6.2-sol|medium|Direto|Neutro|Geral|10101|");
        var anterior=Perfil.Ler(arquivo);
        Exigir(anterior.Valido&&anterior.Formalidade&&!anterior.Discreto&&!anterior.Historico&&anterior.Iniciar&&
          anterior.Salvar(arquivo)&&File.ReadAllText(arquivo).Contains("|10001|"),
          "perfil antigo descarta apenas o bit dos atalhos extras");
        string lista="Ç | API\r\n"+new string('朝',592);
        var novo=new Perfil(regiao:"Espanha",contexto:"Atendimento",glossario:lista,discreto:true,iniciar:true);
        Exigir(novo.Valido&&novo.Glossario.Length==600&&novo.Salvar(arquivo),"glossário Unicode no limite");
        var lido=Perfil.Ler(arquivo);
        Exigir(lido.Valido&&lido.Regiao=="Espanha"&&lido.Contexto=="Atendimento"&&lido.Glossario==novo.Glossario&&
          lido.Iniciar&&lido.Discreto&&!lido.Historico&&!lido.Formalidade,"restaura preferências e quebras de linha");
        Exigir(!new Perfil(regiao:"inválida").Valido&&!new Perfil(contexto:"inválido").Valido&&
          !new Perfil(glossario:lista+"x").Salvar(arquivo)&&!new Perfil(glossario:"API\t").Valido&&
          !new Perfil(glossario:"\u202E").Valido&&Perfil.Ler(arquivo).Glossario==novo.Glossario,"rejeita preferências inválidas sem substituir o perfil");
        foreach(string s in new[]{"","Outro|gpt-6.2-sol|low|Natural","ChatGPT|gpt-6.2-sol|x|Natural","ChatGPT|gpt-mini|low",new string('x',512)}){
          File.WriteAllText(arquivo,s);
          var falha=Perfil.Ler(arquivo);
          Exigir(!falha.Valido&&falha.Conta==""&&!falha.Salvar(arquivo)&&File.ReadAllText(arquivo)==s,"perfil inválido bloqueado sem regravar");
        }
        using(var bloqueio=File.Open(arquivo,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
          Exigir(!Perfil.Ler(arquivo).Valido,"perfil bloqueado não vira primeiro uso");
        string[][] dados={new[]{"ChatGPT","gpt-mini","Mini","medium,high"}};
        using(var f=new Opcoes("Natural","","","",dados,null)){
          var salvar=(Button)f.AcceptButton;
          Exigir(!salvar.Enabled&&f.Modelo==null,"perfil inválido não autoriza o primeiro modelo");
          ((ComboBox)f.Controls["Modelo"]).SelectedIndex=0;
          Exigir(!salvar.Enabled&&f.Esforco==null,"modelo não autoriza o primeiro esforço");
          ((ComboBox)f.Controls["Esforço"]).SelectedIndex=1;
          Exigir(salvar.Enabled&&new Perfil(f.Provedor,f.Modelo,f.Esforco,f.Tom).Salvar(arquivo),"recuperação por escolha explícita");
          var p=Perfil.Ler(arquivo);
          Exigir(p.Valido&&p.Conta=="ChatGPT"&&p.Modelo=="gpt-mini"&&p.Esforco=="high","perfil recuperado persiste");
        }
        foreach(var p in new[]{inicial,new Perfil("ChatGPT","gpt-mini","low")}){
          using(var f=new Opcoes(p.Tom,p.Conta,p.Modelo,p.Esforco,dados,null)){
            Opcao(f,"Direto").Checked=true;
            var modelos=(ComboBox)f.Controls["Modelo"];
            var niveis=(ComboBox)f.Controls["Esforço"];
            Exigir(!((Button)f.AcceptButton).Enabled&&f.Esforco==null&&modelos.Items.Count==1&&
              (p.Modelo=="gpt-mini"?niveis.Items.Count==2&&f.Modelo==p.Modelo:f.Modelo==null),
              "catálogo impede salvar modelo ou esforço incompatível");
          }
        }
        const string aviso="Não foi possível consultar os modelos.";
        using(var f=new Opcoes("Natural","ChatGPT","gpt-mini","low",new string[0][],aviso)){
          Exigir(f.Controls["EstadoModelo"].Text==aviso&&!f.Controls["Modelo"].Enabled&&!f.Controls["Esforço"].Enabled&&
            f.Modelo=="gpt-mini"&&f.Esforco=="low"&&((Button)f.AcceptButton).Enabled,"catálogo vazio avisa e preserva o perfil");
        }
        string ativa=Conta.Ativa;
        try{
          Conta.Ativa=null;
          using(var f=new Opcoes("Natural","ChatGPT","gpt-mini","low",null,null)){
            Opcao(f,"Informal").Checked=true;
            var p=f.NovoPerfil();
            Exigir(f.Controls["GerenciarUso"]==null&&f.Controls["EstadoModelo"].Text.Contains("Conta ChatGPT")&&
              ((Button)f.AcceptButton).Enabled&&p.Tom=="Informal"&&p.Modelo=="gpt-mini"&&p.Esforco=="low"&&
              p.Salvar(arquivo)&&Perfil.Ler(arquivo).Tom=="Informal","desconectado pode salvar o tom e recebe orientação pelo menu");
          }
          using(var f=new Opcoes("Natural","","","",null,null))
            Exigir(!((Button)f.AcceptButton).Enabled,"sem catálogo não sobrescreve perfil inválido");
        }finally{Conta.Ativa=ativa;}
      }finally{File.Delete(arquivo);}
    }
    static void Escalas(){
      string[][] dados={new[]{"ChatGPT","gpt-mini","Mini","medium,high"}};
      var ampla=new Rectangle(-2560,-80,2560,1440);
      var baixa=new Rectangle(-1024,-80,1024,480);
      foreach(float escala in new[]{1f,1.25f,1.5f,1.75f,2f,2.25f}){
        var area=escala>2?baixa:ampla;
        using(var f=new Opcoes(area,escala,"Natural","ChatGPT","gpt-mini","medium",dados,null)){
          // O Windows limita a janela à tela física. Confira o conteúdo contra o monitor simulado.
          float zoom=Math.Min(escala,(area.Height-8)/512f);
          var esperada=new Rectangle(0,0,(int)Math.Round(480*zoom),(int)Math.Round(512*zoom));
          f.Show();
          foreach(string aba in new[]{"Geral","Tradução","Sistema"}){
            Opcao(f,aba).Checked=true;
            ConferirLayout(f,esperada);
            foreach(Control c in f.Controls)if(c is Panel&&c.Visible)foreach(Control filho in c.Controls){
              if(!c.ClientRectangle.Contains(filho.Bounds))throw new Exception("Fora do grupo "+filho.Text);
              int texto=TextRenderer.MeasureText(filho.Text,filho.Font,Size.Empty,Visual.Flags).Width;
              if(texto>filho.Width)throw new Exception("Texto cortado "+filho.Text);
            }
          }
          Exigir(area.Contains(f.Bounds)&&f.Controls["Atalho"].Top==(int)Math.Round(140*zoom)&&
            f.Controls["Atalho"].TabIndex<f.Controls["Modelo"].TabIndex,
            "três seções na área útil, escala "+escala);
        }
      }
    }
    public static int Main(string[] args){
      return Isolado.Run(()=>{
        Application.EnableVisualStyles();
        Perfis();
        Abas(args.Length>0);
        Conferencia();
        Escalas();
        Testar(true,args.Length>0);
        Testar(false,args.Length>0);
      });
    }
  }
}
