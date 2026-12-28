using System;
using System.Collections.Generic;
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
          if(item is RadioButton&&item.Name==nome)return (RadioButton)item;
      throw new Exception(nome);
    }
    // Chama apenas o pré-processamento da janela isolada. Sem enviar teclas ao Windows.
    static bool Combinar(Form f,Keys teclas,bool repetida=false){
      var m=Message.Create(f.Handle,(teclas&Keys.Alt)!=0?0x104:0x100,
        (IntPtr)(int)(teclas&Keys.KeyCode),(IntPtr)(repetida?0x40000001:1));
      return (bool)f.GetType().GetMethod("ProcessCmdKey",BindingFlags.NonPublic|BindingFlags.Instance)
        .Invoke(f,new object[]{m,teclas});
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    static void PercorrerLista(ComboBox lista,string item,Keys terminar){
      lista.Focus();lista.DroppedDown=true;
      int alvo=lista.Items.IndexOf(item);
      int passos=alvo-lista.SelectedIndex;
      // Só a ComboBox da janela no desktop de testes recebe estas mensagens.
      for(int i=0;i<Math.Abs(passos);i++)
        SendMessage(lista.Handle,0x100,(IntPtr)(passos<0?Keys.Up:Keys.Down),(IntPtr)1);
      Exigir(lista.DroppedDown&&lista.SelectedIndex==alvo,"navegação na lista aberta até "+item);
      var fim=Message.Create(lista.Handle,0x100,(IntPtr)terminar,(IntPtr)1);
      if(!lista.PreProcessMessage(ref fim))SendMessage(lista.Handle,0x100,fim.WParam,fim.LParam);
    }
    static void PercorrerFechada(ComboBox lista,string item){
      lista.Focus();
      int passos=lista.Items.IndexOf(item)-lista.SelectedIndex;
      for(int i=0;i<Math.Abs(passos);i++)
        SendMessage(lista.Handle,0x100,(IntPtr)(passos<0?Keys.Up:Keys.Down),(IntPtr)1);
      Exigir(!lista.DroppedDown&&lista.Text==item,"lista fechada até "+item);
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
        ((ComboBox)carregando.Controls["Idioma principal"]).SelectedItem="Árabe";
        ((ComboBox)carregando.Controls["Idioma da interface"]).SelectedItem=UI.NomeOpcao("FR");
        carregando.ReceberModelos(dados,null,perfil);
        Exigir(carregando.Controls["Modelo"].Enabled&&carregando.Esforco=="low"&&Opcao(carregando,"Informal").Checked&&
          carregando.NovoPerfil().Idiomas.Principal=="AR"&&carregando.NovoPerfil().Interface=="FR",
          "carregar modelos preserva o tom e os idiomas em edição");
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
              Opcao(f,"Idiomas").PerformClick();
              ((ComboBox)f.Controls["Idioma principal"]).SelectedItem="Chinês";
              f.CancelButton.PerformClick();
              Exigir(chamadas==0&&Linguas.Padrao.PadraoOriginal,"cancelar descarta o novo atalho e os idiomas");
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
            Exigir(Combinar(f,Keys.Control|Keys.Tab)&&Opcao(f,"Idiomas").Checked,"Ctrl + Tab abre Idiomas");
            ConferirLayout(f);
            var principal=(ComboBox)f.Controls["Idioma principal"];
            var primeiro=(ComboBox)f.Controls["Primeiro idioma secundário"];
            var segundo=(ComboBox)f.Controls["Segundo idioma secundário"];
            var idiomaUI=(ComboBox)f.Controls["Idioma da interface"];
            Exigir(idiomaUI.Visible&&idiomaUI.TabStop&&idiomaUI.TabIndex>segundo.TabIndex&&
              idiomaUI.DropDownStyle==ComboBoxStyle.DropDownList&&idiomaUI.AccessibleName==idiomaUI.Name&&
              !String.IsNullOrWhiteSpace(idiomaUI.AccessibleDescription)&&idiomaUI.Items.Count==14&&
              idiomaUI.SelectedIndex==0&&f.NovoPerfil().Interface=="auto","a interface começa no idioma do Windows");
            foreach(string codigo in UI.Codigos)
              if(!idiomaUI.Items.Contains(UI.NomeOpcao(codigo)))throw new Exception("Falta a opção de interface "+codigo);
            Exigir(principal.Visible&&primeiro.Visible&&segundo.Visible&&principal.Text=="Português"&&
              primeiro.Text=="Espanhol"&&segundo.Text=="Inglês"&&principal.TabIndex<primeiro.TabIndex&&
              primeiro.TabIndex<segundo.TabIndex,"principal e dois secundários na ordem do menu");
            foreach(var lista in new[]{principal,primeiro,segundo}){
              Exigir(lista.Items.Count==13&&lista.AccessibleName==lista.Name&&
                lista.DropDownStyle==ComboBoxStyle.DropDownList,"treze escolhas em "+lista.Name);
              foreach(string codigo in Linguas.Codigos)
                if(!lista.Items.Contains(Linguas.Nome(codigo)))throw new Exception("Falta "+codigo+" em "+lista.Name);
            }
            PercorrerFechada(principal,"Francês");
            primeiro.Focus();
            var franceses=f.NovoPerfil().Idiomas;
            Exigir(franceses.Principal=="FR"&&franceses.Primeiro=="ES"&&franceses.Segundo=="EN"&&
              primeiro.Text=="Espanhol"&&segundo.Text=="Inglês","atravessa inglês sem trocar os secundários");
            PercorrerFechada(principal,"Inglês");
            segundo.Focus();
            Exigir(principal.Text=="Inglês"&&primeiro.Text=="Espanhol"&&segundo.Text=="Francês"&&
              f.NovoPerfil().Idiomas.Segundo=="FR","lista fechada troca as posições ao parar em inglês");
            segundo.SelectedItem="Inglês";principal.SelectedItem="Português";
            Exigir(f.NovoPerfil().Idiomas.PadraoOriginal,"volta às posições iniciais");
            PercorrerLista(principal,"Espanhol",Keys.Escape);
            Exigir(!principal.DroppedDown&&principal.Text=="Português"&&primeiro.Text=="Espanhol"&&
              segundo.Text=="Inglês"&&f.NovoPerfil().Idiomas.PadraoOriginal,"Esc na lista preserva as três posições");
            PercorrerLista(principal,"Inglês",Keys.Enter);
            Exigir(segundo.Text=="Português"&&primeiro.Text=="Espanhol"&&principal.Text=="Inglês"&&
              principal.AccessibleDescription.Contains("inglês"),"troca principal com segundo destino sem duplicar");
            primeiro.SelectedItem="Português";
            Exigir(primeiro.Text=="Português"&&segundo.Text=="Espanhol"&&principal.Text=="Inglês",
              "troca entre secundários preserva o principal");
            principal.SelectedItem="Japonês";primeiro.SelectedItem="Francês";segundo.SelectedItem="Alemão";
            Exigir(salvos==0&&perfil.Idiomas.PadraoOriginal&&primeiro.AccessibleDescription.Contains("francês ou alemão"),
              "a orientação acompanha os idiomas antes de salvar, sem alterar o perfil");
            segundo.Focus();
            Exigir(f.SelectNextControl(segundo,true,true,false,false)&&idiomaUI.Focused,"Tab leva do último destino à interface");
            PercorrerLista(idiomaUI,UI.NomeOpcao("FR"),Keys.Escape);
            Exigir(!idiomaUI.DroppedDown&&f.NovoPerfil().Interface=="auto"&&f.DialogResult==DialogResult.None,
              "Esc cancela a troca de interface sem fechar a janela");
            PercorrerLista(idiomaUI,UI.NomeOpcao("FR"),Keys.Enter);
            var manual=f.NovoPerfil();
            Exigir(manual.Interface=="FR"&&manual.Idiomas.Principal=="JA"&&manual.Idiomas.Primeiro=="FR"&&
              manual.Idiomas.Segundo=="DE"&&perfil.Interface=="auto"&&UI.Codigo=="PT"&&salvos==0,
              "a interface pode coincidir com um destino sem trocar posições nem antecipar o salvamento");
            PercorrerFechada(idiomaUI,UI.NomeOpcao("auto"));
            Exigir(f.NovoPerfil().Interface=="auto"&&f.NovoPerfil().Idiomas==manual.Idiomas,
              "voltar a seguir o Windows preserva todos os idiomas de tradução");
            idiomaUI.SelectedItem=UI.NomeOpcao("JA");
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
            int extras=0;
            f.MaisOpcoes+=()=>extras++;
            ((Button)f.Controls["MaisOpcoes"]).PerformClick();
            Exigir(extras==1&&salvos==0&&termos.TextLength==601&&!salvar.Enabled&&f.DialogResult==DialogResult.None,
              "mais opções funciona sem aplicar nem descartar o perfil em edição");
            termos.Text="CLI\r\nAPI";
            ((ComboBox)f.Controls["Espanhol"]).SelectedItem="Argentina";
            ((ComboBox)f.Controls["Contexto"]).SelectedItem="Tecnologia e produto";
            Exigir(salvar.Enabled&&Combinar(f,Keys.Control|Keys.Tab)&&Opcao(f,"Sistema").Checked&&!termos.Visible,
              "corrige glossário e abre Sistema");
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
            Exigir(p.Interface=="JA"&&p.Idiomas.Principal=="JA"&&p.Idiomas.Primeiro=="FR"&&p.Idiomas.Segundo=="DE",
              "três idiomas personalizados preservados entre as seções");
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
        var lista=new Versoes("Olá!","Hello!","EN");
        lista.Adicionar("Informal","Hi!");
        lista.Aviso="Confira os links, contatos e menções.";
        const string motivo="Confira se a negação foi mantida.";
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
        f.MostrarReversa("Oi!",motivo);
        string avisos="Tradução · "+lista.Aviso+"\r\nConferência · "+motivo;
        Exigir(pt.Visible&&pt.ReadOnly&&pt.Text=="Oi!"&&f.Conteudo=="Hi!"&&f.AccessibleDescription==avisos&&
          f.Controls[0].AccessibleDescription==lista.Aviso&&pt.AccessibleDescription==motivo,
          "a conferência preserva a tradução e distingue os dois motivos");
        f.Recolher();f.Mostrar(lista,true,false);
        Exigir(pt.Visible&&pt.Text=="Oi!"&&f.AccessibleDescription==avisos&&pedidos==1,
          "reabrir preserva os dois avisos e não repete a conferência");
        ConferirLayout(f);
        Combinar(f,Keys.Alt|Keys.Left);Combinar(f,Keys.Control|Keys.PageUp);
        Exigir(pt.Visible&&f.Conteudo=="Hi!","atalhos antigos não trocam a versão");
        AcaoPainel(f,"Anterior");
        Exigir(!pt.Visible&&pt.TextLength==0&&pt.AccessibleDescription==null&&f.AccessibleDescription==null&&
          f.Conteudo=="Hello!","mudar de versão limpa a conferência e os avisos");
        AcaoPainel(f,"Próxima");
        Exigir(f.AccessibleDescription==lista.Aviso&&!pt.Visible,"voltar restaura só o aviso da tradução");
        foreach(float escala in new[]{1f,1.25f,1.5f,1.75f,2f}){
          var pequena=new Rectangle(-1024,-100,1024,520);
          f.PrepararLista(lista,pequena,escala,true);
          f.MostrarReversa(new string('x',1800),motivo);
          ConferirLayout(f);
          var campos=BindingFlags.Instance|BindingFlags.NonPublic;
          var faixa=(Rectangle)typeof(Leitura).GetField("mensagem",campos).GetValue(f);
          var fonte=(Font)typeof(Leitura).GetField("rotulo",campos).GetValue(f);
          int altura=TextRenderer.MeasureText(avisos,fonte,new Size(faixa.Width,10000),Visual.Flags|TextFormatFlags.WordBreak).Height;
          Exigir(pequena.Contains(f.Bounds)&&pt.ScrollBars==ScrollBars.Vertical&&pt.Height>=pt.Font.Height&&
            f.AccessibleDescription==avisos&&altura<=faixa.Height&&faixa.Top>=pt.Bottom&&f.ClientRectangle.Contains(faixa),
            "conferência e dois avisos sem corte em tela baixa "+escala);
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
        Exigir(inicial.Valido&&inicial.Conta=="ChatGPT"&&inicial.Modelo=="gpt-6.2-sol"&&inicial.Esforco=="low"&&
          inicial.Idiomas.PadraoOriginal,"primeiro uso preserva Sol baixo e idiomas padrão");
        File.WriteAllText(arquivo,"ChatGPT|gpt-6.2-sol|medium|Direto");
        var legado=Perfil.Ler(arquivo);
        Exigir(legado.Valido&&legado.Tom=="Direto"&&legado.Esforco=="medium"&&!legado.Iniciar&&!legado.Discreto&&
          !legado.Historico&&!legado.Formalidade&&legado.Glossario==""&&legado.Contexto=="Geral"&&legado.Regiao=="Neutro"&&
          legado.Idiomas.PadraoOriginal&&legado.Interface=="auto",
          "perfil legado mantém as novas opções desligadas");
        File.WriteAllText(arquivo,"v2|ChatGPT|gpt-6.2-sol|medium|Direto|Neutro|Geral|10101|");
        var anterior=Perfil.Ler(arquivo);
        Exigir(anterior.Valido&&anterior.Formalidade&&!anterior.Discreto&&!anterior.Historico&&anterior.Iniciar&&
          anterior.Idiomas.PadraoOriginal&&anterior.Salvar(arquivo)&&File.ReadAllText(arquivo).Contains("|10001|"),
          "perfil antigo descarta apenas o bit dos atalhos extras");
        string lista="Ç | API\r\n"+new string('朝',592);
        var novo=new Perfil(regiao:"Espanha",contexto:"Atendimento",glossario:lista,discreto:true,iniciar:true,
          idiomas:new Linguas("ZH","NL","HI"),idiomaInterface:"NL");
        Exigir(novo.Valido&&novo.Glossario.Length==600&&novo.Salvar(arquivo),"glossário Unicode no limite");
        var lido=Perfil.Ler(arquivo);
        Exigir(lido.Valido&&lido.Regiao=="Espanha"&&lido.Contexto=="Atendimento"&&lido.Glossario==novo.Glossario&&
          lido.Iniciar&&lido.Discreto&&!lido.Historico&&!lido.Formalidade,"restaura preferências e quebras de linha");
        using(var f=new Opcoes(lido.Tom,lido.Conta,lido.Modelo,lido.Esforco,null,null,perfil:lido)){
          var salvo=f.NovoPerfil();
          Exigir(f.Controls["Idioma principal"].Text=="Chinês"&&f.Controls["Primeiro idioma secundário"].Text=="Holandês"&&
            f.Controls["Segundo idioma secundário"].Text=="Hindi"&&salvo.Idiomas.Principal=="ZH"&&
            salvo.Idiomas.Primeiro=="NL"&&salvo.Idiomas.Segundo=="HI"&&salvo.Interface=="NL"&&
            f.Controls["Idioma da interface"].Text==UI.NomeOpcao("NL"),"reabre e mantém a interface e os três idiomas sem catálogo");
          ((ComboBox)f.Controls["Idioma da interface"]).SelectedIndex=0;
          Exigir(f.NovoPerfil().Salvar(arquivo)&&Perfil.Ler(arquivo).Interface=="auto"&&
            Perfil.Ler(arquivo).Idiomas.Primeiro=="NL","salvar o modo automático conserva os destinos personalizados");
        }
        Exigir(!new Perfil(regiao:"inválida").Valido&&!new Perfil(contexto:"inválido").Valido&&
          !new Perfil(glossario:lista+"x").Salvar(arquivo)&&!new Perfil(glossario:"API\t").Valido&&
          !new Perfil(glossario:"\u202E").Valido&&Perfil.Ler(arquivo).Glossario==novo.Glossario,"rejeita preferências inválidas sem substituir o perfil");
        const string inicio="v3|ChatGPT|gpt-6.2-sol|medium|Direto|Neutro|Geral|10001||";
        foreach(string s in new[]{"","Outro|gpt-6.2-sol|low|Natural","ChatGPT|gpt-6.2-sol|x|Natural","ChatGPT|gpt-mini|low",
          new string('x',512),inicio+"EN|EN|NL",inicio+"KO|RU|RU",inicio+"XX|IT|AR",inicio+"JA|HI"}){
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
    static void ConferirTextos(Opcoes f,float zoom,List<string> cortes){
      foreach(Control c in f.Controls){
        if(f.Visible&&!c.Visible)continue;
        if(c is Label&&c.GetPreferredSize(new Size(c.Width,0)).Height>c.Height)
          cortes.Add("Orientação cortada em "+UI.Codigo+" "+zoom+": "+c.Text+" ("+
            c.GetPreferredSize(new Size(c.Width,0)).Height+" > "+c.Height+")");
        if(c is Comando&&TextRenderer.MeasureText(c.Text,c.Font,Size.Empty,Visual.Flags).Width>c.Width)
          cortes.Add("Botão cortado em "+UI.Codigo+" "+zoom+": "+c.Text);
        if(c is CheckBox){
          int largura=c.Width-(int)Math.Round(73*zoom);
          using(var detalhe=Visual.Face(13.5f*zoom,false)){
            int h=TextRenderer.MeasureText(c.AccessibleDescription,detalhe,new Size(largura,10000),Visual.Flags|TextFormatFlags.WordBreak).Height;
            if(h+(int)Math.Round(29*zoom)>c.Height||TextRenderer.MeasureText(c.Text,c.Font,Size.Empty,Visual.Flags).Width>largura)
              cortes.Add("Opção de sistema cortada em "+UI.Codigo+" "+zoom+": "+c.Text);
          }
        }
        if(c is ComboBox)foreach(string nome in ((ComboBox)c).Items)
          if(TextRenderer.MeasureText(nome,c.Font,Size.Empty,Visual.Flags).Width>c.Width-(int)Math.Round(38*zoom))
            cortes.Add("Opção cortada em "+UI.Codigo+" "+zoom+": "+nome);
        if(c is Panel)foreach(Control filho in c.Controls){
          if(!c.ClientRectangle.Contains(filho.Bounds))throw new Exception("Fora do grupo "+filho.Text);
          int texto=TextRenderer.MeasureText(filho.Text,filho.Font,Size.Empty,Visual.Flags).Width;
          int margem=c.AccessibleName==UI.T("Tom inicial")?(int)Math.Round(31*zoom):0;
          if(texto>filho.Width-margem)cortes.Add("Texto cortado "+filho.Text);
        }
      }
    }
    static void InterfaceLocalizada(){
      string anterior=UI.Codigo;
      var cortes=new List<string>();
      try{
        foreach(string codigo in UI.Codigos){
          if(codigo=="auto")continue;
          UI.Definir(codigo);
          var perfil=new Perfil(tom:"Profissional",regiao:"Espanha",contexto:"Negócios",
            glossario:"Geral\nSalvar",idiomas:new Linguas("PT","NL","DE"),idiomaInterface:codigo);
          string[][] dados={new[]{"ChatGPT",perfil.Modelo,"Natural","low,medium,default"}};
          using(var f=new Opcoes(new Rectangle(0,0,1024,768),1,perfil.Tom,perfil.Conta,perfil.Modelo,
            perfil.Esforco,dados,null,perfil:perfil)){
            var idioma=(ComboBox)f.Controls["Idioma da interface"];
            var regiao=(ComboBox)f.Controls["Espanhol"];
            var contexto=(ComboBox)f.Controls["Contexto"];
            var tom=Opcao(f,"Profissional");
            ConferirTextos(f,1,cortes);
            Exigir(idioma.Text==UI.NomeOpcao(codigo)&&idioma.AccessibleName==UI.T("Idioma da interface")&&
              regiao.Text==UI.T("Espanha")&&contexto.Text==UI.T("Negócios")&&tom.Checked&&
              tom.AccessibleName==UI.T("Profissional")&&tom.Text==tom.AccessibleName&&
              f.Controls["Esforço"].Text==UI.T("Baixo"),"rótulos e nomes acessíveis em "+codigo);
            Opcao(f,"Direto").Checked=true;
            regiao.SelectedItem=UI.T("México");contexto.SelectedItem=UI.T("Atendimento");
            var atualizado=f.NovoPerfil();
            Exigir(atualizado.Valido&&atualizado.Interface==codigo&&atualizado.Tom=="Direto"&&
              atualizado.Regiao=="México"&&atualizado.Contexto=="Atendimento"&&atualizado.Esforco=="low"&&
              atualizado.Glossario==perfil.Glossario&&atualizado.Idiomas==perfil.Idiomas,
              "valores internos e termos intactos em "+codigo);
            f.GravarAtalho();
            f.Controls["Glossário"].Text=new string('x',601);
            Exigir(f.Controls["EstadoGlossario"].Text==UI.T("Use no máximo 600 caracteres.")&&
              f.Controls["Atalho"].Text==UI.T("Pressione as teclas…"),"validação e gravação em "+codigo);
            ConferirTextos(f,1,cortes);
          }
        }
        if(cortes.Count!=0)throw new Exception(String.Join(Environment.NewLine,cortes));
      }finally{UI.Definir(anterior);}
    }
    static void Inicio(){
      var area=new Rectangle(0,0,1920,1200);
      string conta=Conta.Ativa;
      try{
        Conta.Ativa=null;
        UI.Definir("FR");
        foreach(string cultura in new[]{"pt-PT","en-GB","es-MX","fr-CA","de-DE","it-IT","nl-NL","ru-RU","zh-TW","ja-JP","ko-KR","hi-IN","ar-EG","pl-PL"}){
          var sugestao=TraduzApp.SugerirIdiomas(System.Globalization.CultureInfo.GetCultureInfo(cultura));
          Exigir(sugestao.Principal==(cultura=="pl-PL"?"EN":cultura.Substring(0,2).ToUpperInvariant())&&
            sugestao.Primeiro!=sugestao.Segundo&&UI.Codigo=="FR","sugestão independente da interface em "+cultura);
        }
        UI.Definir("PT");
        int salvos=0;Perfil recebido=null;Tecla tecla=null;
        Func<Perfil,Tecla,string> salvar=(p,t)=>{
          recebido=p;tecla=t;
          return ++salvos==1?"Atalho em uso.":null;
        };
        using(var f=new Opcoes(area,1,Linguas.Padrao,false,salvar)){
          f.Show();
          ConferirLayout(f);
          Exigir(f.Controls["Modelo"]==null&&f.Controls["MaisOpcoes"]==null&&f.AtalhoEscolhido.Combinacao==Keys.Insert&&
            f.Controls["Restaurar"].Text.Contains("Ctrl + Shift + E"),"primeiro uso oferece Insert e alternativa sem catálogo");
          ((ComboBox)f.Controls["Idioma principal"]).SelectedItem="Inglês";
          ((ComboBox)f.Controls["Primeiro idioma secundário"]).SelectedItem="Francês";
          f.AcceptButton.PerformClick();
          Exigir(f.Visible&&f.DialogResult==DialogResult.None&&f.Controls["DicaAtalho"].Text.Contains("em uso")&&
            recebido.Idiomas.Principal=="EN"&&recebido.Idiomas.Primeiro=="FR"&&recebido.Idiomas.Segundo=="PT",
            "conflito retém os três idiomas na configuração inicial");
          ((Button)f.Controls["Restaurar"]).PerformClick();
          f.AcceptButton.PerformClick();
          Exigir(salvos==2&&tecla.Combinacao==(Keys.Control|Keys.Shift|Keys.E)&&recebido.Interface=="auto"&&
            recebido.Valido&&f.DialogResult==DialogResult.OK&&!Conta.Conectada,"atalho alternativo validado antes do login");
        }
        using(var f=new Opcoes(area,1,Linguas.Padrao,true,salvar)){
          f.Show();
          Exigir(f.AtalhoEscolhido.Combinacao==(Keys.Control|Keys.Shift|Keys.E)&&f.Controls["DicaAtalho"].Text.Contains("Insert"),
            "Insert ocupado sugere outra combinação sem gravar");
          f.GravarAtalho();Combinar(f,Keys.Control|Keys.Alt|Keys.F6);
          Exigir(f.AtalhoEscolhido.Combinacao==(Keys.Control|Keys.Alt|Keys.F6),"pode escolher uma terceira combinação");
          f.CancelButton.PerformClick();
          Exigir(salvos==2,"cancelar a configuração não grava");
        }
        var cortes=new List<string>();
        foreach(string codigo in UI.Codigos){
          if(codigo=="auto")continue;
          UI.Definir(codigo);
          foreach(float zoom in new[]{1f,1.25f,1.5f,1.75f,2f}){
            using(var f=new Opcoes(area,zoom,Linguas.Padrao,false,salvar)){
              // Meça sem abrir outras 65 janelas no desktop de teste.
              ConferirTextos(f,zoom,cortes);
            }
          }
        }
        if(cortes.Count!=0)throw new Exception(String.Join(Environment.NewLine,cortes));
        Console.WriteLine("OK início em 13 idiomas e cinco escalas");
      }finally{Conta.Ativa=conta;UI.Definir("PT");}
    }
    static void Escalas(){
      var cortes=new List<string>();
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
          foreach(string aba in new[]{"Geral","Idiomas","Tradução","Sistema"}){
            Opcao(f,aba).Checked=true;
            ConferirLayout(f,esperada);
            ConferirTextos(f,zoom,cortes);
          }
          Exigir(area.Contains(f.Bounds)&&f.Controls["Atalho"].Top==(int)Math.Round(140*zoom)&&
            f.Controls["Atalho"].TabIndex<f.Controls["Modelo"].TabIndex,
            "quatro seções na área útil, escala "+escala);
        }
      }
      if(cortes.Count!=0)throw new Exception(String.Join(Environment.NewLine,cortes));
    }
    public static int Main(string[] args){
      // Cada grupo usa o próprio desktop e o mesmo limite de tempo de Isolado.
      UI.Definir("PT");
      foreach(Action teste in new Action[]{Perfis,Inicio,()=>Abas(args.Length>0),Conferencia,
        ()=>Testar(true,args.Length>0),()=>Testar(false,args.Length>0),InterfaceLocalizada,Escalas}){
        int resultado=Isolado.Run(()=>{Application.EnableVisualStyles();teste();});
        if(resultado!=0)return resultado;
      }
      return 0;
    }
  }
}
