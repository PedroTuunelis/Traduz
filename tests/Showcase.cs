#if FLUXO && MOTOR_TEST
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Traduz {
  // Só esta compilação substitui System.Windows.Forms.Clipboard por memória local.
  static class Clipboard {
    internal static string Copia;
    internal static void SetText(string valor,TextDataFormat formato){
      if(formato!=TextDataFormat.UnicodeText)throw new Exception("Cópia com formatação.");
      Copia=valor;
    }
  }
  // A imagem vem dos próprios controles, sem captura da tela ou entrada simulada.
  static class Vitrine {
    static void Exigir(bool ok,string detalhe){
      if(!ok)throw new Exception(detalhe);
    }
    static Button Botao(Form tela,string texto){
      foreach(Control c in tela.Controls)
        if(c is Button&&c.Visible&&c.Enabled&&c.Text==texto)return (Button)c;
      throw new Exception("Botão indisponível: "+texto);
    }
    static void Conferir(Form tela){
      Exigir(tela.Visible&&tela.IsHandleCreated,"Formulário não foi aberto.");
      foreach(Control c in tela.Controls){
        if(!c.Visible)continue;
        Exigir(tela.DisplayRectangle.Contains(c.Bounds),"Fora da área de exibição: "+c.Text);
        foreach(Control outro in tela.Controls)
          Exigir(c==outro||!outro.Visible||!c.Bounds.IntersectsWith(outro.Bounds),
            "Sobreposição: "+c.Text+" / "+outro.Text);
        if(c is Label){
          var tamanho=TextRenderer.MeasureText(c.Text,c.Font,new Size(c.Width,10000),
            TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak);
          Exigir(tamanho.Height<=c.Height,"Rótulo cortado: "+c.Text);
        }
      }
    }
    // Procura contraste no interior do controle, sem contar o contorno.
    static void VerificarTexto(Bitmap imagem,Form tela,Control campo){
      var area=campo.RectangleToScreen(campo.ClientRectangle);
      area.Offset(-tela.Left,-tela.Top);
      area.Inflate(-5,-4);
      float minimo=1,maximo=0;
      for(int y=area.Top;y<area.Bottom;y+=2)
        for(int x=area.Left;x<area.Right;x+=2){
          float brilho=imagem.GetPixel(x,y).GetBrightness();
          minimo=Math.Min(minimo,brilho);maximo=Math.Max(maximo,brilho);
          if(maximo-minimo>.2f)return;
        }
      throw new Exception("Texto ausente na imagem: "+campo.Text);
    }
    // DrawToBitmap ignora o conteúdo de RichEdit. Peça ao próprio controle
    // a impressão no bitmap em memória (EM_FORMATRANGE, medidas em twips).
    [StructLayout(LayoutKind.Sequential)]
    struct Faixa{
      internal IntPtr destino,alvo;
      internal int x,y,direita,baixo,px,py,pdireita,pbaixo,inicio,fim;
    }
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,ref Faixa parte);
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    static void Imprimir(Bitmap painel,RichTextBox campo){
      const int formato=0x439;
      using(var b=new Bitmap(campo.Width,campo.Height,PixelFormat.Format24bppRgb))
      using(var g=Graphics.FromImage(b))
      using(var destino=Graphics.FromImage(painel)){
        g.Clear(campo.BackColor);
        int w=(int)Math.Round(1440*b.Width/g.DpiX),h=(int)Math.Round(1440*b.Height/g.DpiY);
        IntPtr dc=g.GetHdc();
        try{
          var faixa=new Faixa{destino=dc,alvo=dc,direita=w,baixo=h,pdireita=w,pbaixo=h,fim=-1};
          int fim=SendMessage(campo.Handle,formato,(IntPtr)1,ref faixa).ToInt32();
          Exigir(fim>=campo.TextLength,"Tradução cortada na imagem.");
        }finally{
          SendMessage(campo.Handle,formato,IntPtr.Zero,IntPtr.Zero);
          g.ReleaseHdc(dc);
        }
        destino.DrawImageUnscaled(b,campo.Location);
      }
    }
    static void Acessar(string acao,string pasta){
      using(var tela=new Acesso()){
        tela.Show();
        Conferir(tela);
        var principal=Botao(tela,acao);
        Exigir(tela.AcceptButton==(acao=="Entendi"?principal:null),"Ação automática de Enter incorreta.");
        Botao(tela,"Gerenciar uso");
        if(acao=="Concluir"){
          Botao(tela,"Desconectar");
          bool atual=false;
          foreach(Control c in tela.Controls)
            if(c is ComboBox&&c.Visible&&c.Text.Contains("Conta de demonstração"))atual=true;
          Exigir(atual,"A conta simulada não foi restaurada.");
        }
        using(var b=new Bitmap(tela.Width,tela.Height)){
          tela.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
          VerificarTexto(b,tela,principal);
          if(pasta!=null&&acao=="Concluir"){
            var origem=tela.PointToScreen(Point.Empty);
            using(var parte=b.Clone(new Rectangle(origem.X-tela.Left,origem.Y-tela.Top,
              tela.ClientSize.Width,tela.ClientSize.Height),PixelFormat.Format24bppRgb))
              parte.Save(Path.Combine(pasta,"account.png"),ImageFormat.Png);
          }
        }
        if(acao=="Continuar com ChatGPT")Botao(tela,"Fechar").PerformClick();
        else principal.PerformClick();
        Exigir(!tela.Visible&&tela.IsDisposed,"Acesso não fechou.");
        Console.WriteLine("OK Acesso: "+acao);
      }
    }
    static void TestarConta(string pasta){
      string marcador=Preferencia.Arquivo+".boasvindas";
      Exigir(!File.Exists(marcador),"O marcador de teste já existe.");
      try{
        Conta.Ativa=null;
        Acessar("Continuar com ChatGPT",pasta);
        Exigir(!File.Exists(marcador)&&!Conta.Conectada,"Fechar não deve conectar a conta.");
        Conta.Ativa="teste-local";
        Acessar("Entendi",pasta);
        Exigir(File.ReadAllText(marcador)=="1","Não gravou a confirmação.");
        Acessar("Concluir",pasta);
        Exigir(Conta.Ativa=="teste-local","A reabertura mudou a conta ativa.");
        using(var tela=new Acesso()){
          tela.Show();
          ComboBox contas=null;
          foreach(Control c in tela.Controls)if(c is ComboBox)contas=(ComboBox)c;
          contas.SelectedIndex=1;
          Conta.CancelarLogin=true;
          Botao(tela,"Continuar com ChatGPT").PerformClick();
          var espera=System.Diagnostics.Stopwatch.StartNew();
          while(!contas.Enabled&&espera.ElapsedMilliseconds<2500){Application.DoEvents();System.Threading.Thread.Sleep(10);}
          Exigir(contas.Enabled&&!tela.Alterada&&Conta.Ativa=="teste-local","Cancelar não pode invalidar a última tradução.");
          Conta.CancelarLogin=false;
          contas.SelectedIndex=1;
          Botao(tela,"Continuar com ChatGPT").PerformClick();
          espera.Restart();
          while(tela.Visible&&espera.ElapsedMilliseconds<2500){Application.DoEvents();System.Threading.Thread.Sleep(10);}
          Exigir(tela.Alterada&&Conta.Ativa=="segunda","Trocar conta deve invalidar traduções anteriores.");
          Console.WriteLine("OK cancelamento preserva a conta e a troca real invalida as versões");
        }
      }finally{File.Delete(marcador);}
    }
    static void Escrever(Graphics g,string s,int x,int y,int tamanho,Color cor,bool forte){
      using(var fonte=Visual.Face(tamanho,forte)){
        var flags=Visual.Flags|TextFormatFlags.SingleLine;
        TextRenderer.DrawText(g,s,fonte,new Point(x,y),cor,flags);
      }
    }
    static void Atalho(Graphics g,int x,int y,string teclas,string legenda){
      foreach(string tecla in teclas.Split('+')){
        int w=tecla.Trim().Length==1?54:102;
        using(var p=Visual.Round(x,y,w,54,10))
        using(var fundo=new SolidBrush(Color.FromArgb(17,255,255,255)))
        using(var linha=new Pen(Color.FromArgb(132,252,218,194),2))
        using(var f=Visual.Face(26,true)){
          g.FillPath(fundo,p);g.DrawPath(linha,p);
          Visual.Label(g,tecla.Trim(),f,Color.White,new Rectangle(x,y,w,54),
            TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter);
        }
        x+=w+9;
      }
      Escrever(g,legenda,x+9,y+6,29,Visual.Ink(0xF7E9D9),false);
    }
    static void Cartaz(Bitmap painel,string original,string pasta){
      using(var b=new Bitmap(painel.Width+820,Math.Max(926,painel.Height+140),PixelFormat.Format24bppRgb))
      using(var g=Graphics.FromImage(b)){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var fundo=new LinearGradientBrush(new Point(0,b.Height),new Point(b.Width,0),
          Visual.Ink(0x190F14),Visual.Ink(0x51262B)))g.FillRectangle(fundo,0,0,b.Width,b.Height);
        int deslocamento=(b.Height-926)/2;
        Visual.Selo(g,82,106+deslocamento,104);
        using(var marca=Visual.Editorial(81))
          TextRenderer.DrawText(g,"Traduz",marca,new Point(207,105+deslocamento),Visual.Ink(0xFFF3E0),Visual.Flags|TextFormatFlags.SingleLine);
        Escrever(g,UI.Codigo=="EN"?"English  →  Spanish":"Português  →  Espanhol",96,318+deslocamento,32,Visual.Ink(0xFF9B83),true);
        int y=390+deslocamento;
        foreach(var trecho in original.Split('\n')){
          using(var realce=new SolidBrush(Visual.Ink(0x643833)))
          using(var fonte=Visual.Editorial(48)){
            int largura=TextRenderer.MeasureText(g,trecho,fonte,Size.Empty,Visual.Flags|TextFormatFlags.SingleLine).Width;
            g.FillRectangle(realce,87,y,largura+22,69);
            TextRenderer.DrawText(g,trecho,fonte,new Point(97,y+4),Visual.Ink(0xFFF3E0),Visual.Flags|TextFormatFlags.SingleLine);
          }
          y+=68;
        }
        Atalho(g,96,697+deslocamento,Tecla.Padrao.ToString(),UI.T("Traduzir"));
        int x=744,topo=(b.Height-painel.Height)/2;
        for(int i=42;i>0;i--){
          using(var p=Visual.Round(x-i,topo+12-i,painel.Width+i*2,painel.Height+i*2,28+i))
          using(var sombra=new SolidBrush(Color.FromArgb(2,12,4,10)))g.FillPath(sombra,p);
        }
        using(var recorte=Visual.Round(x,topo,painel.Width,painel.Height,28)){
          g.SetClip(recorte);
          g.DrawImageUnscaled(painel,x,topo);
        }
        b.Save(Path.Combine(pasta,UI.Codigo=="EN"?"panel-en.png":"panel-pt.png"),ImageFormat.Png);
      }
    }
    static void TestarPainel(string pasta){
      const string original="Dá para mudar a reunião\npara sexta à tarde?";
      var lista=new Versoes(original,"¿Podemos pasar la reunión al viernes por la tarde?","ES");
      lista.Adicionar("Profissional","¿Sería posible reprogramar la reunión para el viernes por la tarde?");
      using(var tela=new Leitura()){
        tela.PrepararLista(lista,new Rectangle(0,0,2560,1440),2,true);
        tela.Show();
        Conferir(tela);
        Exigir(tela.Conteudo==lista.Textos[1]&&Botao(tela,"Profissional").AccessibleDescription=="Tom atual",
          "A alternativa profissional deve estar selecionada.");
        Botao(tela,"Conferir em português");
        Exigir(Botao(tela,"Inicial").AccessibleName.StartsWith("Inicial · Natural"),"Tom inicial ausente.");
        using(var painel=new Bitmap(tela.Width,tela.Height,PixelFormat.Format24bppRgb)){
          tela.DrawToBitmap(painel,tela.ClientRectangle);
          var campo=(RichTextBox)tela.Controls[0];
          Imprimir(painel,campo);VerificarTexto(painel,tela,campo);
          if(!SystemInformation.HighContrast){
            campo.Select(campo.Text.IndexOf("posible"),1);
            var cor=campo.SelectionBackColor;
            campo.Select(campo.Text.IndexOf("reunión"),1);
            Exigir(cor!=campo.SelectionBackColor&&campo.Text==lista.Textos[1],"Realce fora das mudanças.");
            int realce=0;
            for(int y=campo.Top;y<campo.Bottom;y+=3)
              for(int x=campo.Left;x<campo.Right;x+=3)
                if(painel.GetPixel(x,y).ToArgb()==cor.ToArgb())realce++;
            Exigir(realce>30,"O realce não aparece na imagem.");
          }
          if(pasta!=null)Cartaz(painel,original,pasta);
        }
        int correcoes=0;
        tela.Corrigir+=()=>{correcoes++;tela.Esperar("Corrigindo o original…");};
        Botao(tela,"Ajustes").PerformClick();Conferir(tela);
        Exigir(!Botao(tela,"Ajustes").AccessibleDescription.Contains("Ocultar"),"Os ajustes não foram recolhidos.");
        Botao(tela,"Ajustes").PerformClick();Conferir(tela);
        var copiarOriginal=Botao(tela,"Copiar original");
        copiarOriginal.PerformClick();
        Exigir(Clipboard.Copia==original.Replace("\n","\r\n")&&lista.Atual==1,"A cópia deve recuperar o original sem trocar a versão.");
        Exigir(copiarOriginal.Text=="Copiado"&&copiarOriginal.AccessibleName.Contains("original"),
          "A confirmação da cópia deve preservar a identificação do original.");
        Botao(tela,"Corrigir original").PerformClick();Conferir(tela);
        Exigir(tela.Esperando&&correcoes==1,"A correção deve depender de um pedido explícito.");
        Botao(tela,"Cancelar");
        foreach(Control c in tela.Controls)if(c.Visible&&c is Button)
          Exigir(!c.Text.StartsWith("Copiar"),"Cópia indevida durante a revisão.");
        Botao(tela,"Recolher").PerformClick();
        tela.MostrarCorrecao("Dá para mudar a reunião\npara sexta-feira à tarde?","Confira os dias e prazos.");
        Exigir(tela.Recolhida&&!tela.Esperando,"Uma resposta não deve expandir o painel sozinha.");
        Botao(tela,"Retomar").PerformClick();Conferir(tela);
        Exigir(correcoes==1&&lista.Atual==1&&tela.Conteudo==lista.Textos[1],"Retomar deve preservar a tradução e a correção.");
        tela.Recolher();tela.Mostrar(lista,true,false);
        Exigir(tela.Controls[1].Visible&&tela.Controls[1].AccessibleDescription=="Confira os dias e prazos."&&
          tela.AccessibleDescription=="Correção · Confira os dias e prazos."&&correcoes==1,
          "Reabrir a correção deve manter o motivo e o resultado sem novo pedido.");
        Botao(tela,"Copiar correção").PerformClick();
        Exigir(Clipboard.Copia=="Dá para mudar a reunião\r\npara sexta-feira à tarde?","Cópia da correção incorreta.");
        Botao(tela,"Copiar tradução").PerformClick();
        Exigir(Clipboard.Copia==lista.Textos[1],"A correção não deve alterar a cópia da tradução.");
        Botao(tela,"Ocultar correção").PerformClick();Conferir(tela);
        Exigir(!tela.Controls[1].Visible&&lista.Atual==1,"Ocultar deve manter a versão selecionada.");
        var inicial=Botao(tela,"Inicial");
        Exigir(inicial.TabStop&&inicial.AccessibleDescription.Contains("Abrir"),"Comparação sem ação acessível.");
        inicial.PerformClick();
        Exigir(lista.Atual==0,"A prévia deve abrir a versão inicial.");
        Botao(tela,"Próxima").PerformClick();
        Exigir(lista.Atual==1,"A seta deve reabrir a alternativa.");
        Botao(tela,"Anterior").PerformClick();
        Exigir(tela.Conteudo==lista.Textos[0],"Falha ao voltar à tradução inicial.");
        Botao(tela,"Copiar").PerformClick();
        Exigir(Clipboard.Copia==lista.Textos[0],"Realces mudaram o texto copiado.");
        tela.Limpar();
        Exigir(!tela.Visible&&tela.Conteudo==null,"Painel não foi limpo.");
        Console.WriteLine("OK Leitura: versões e ações");
      }
    }
    static void CopiarPorTeclado(TextBoxBase campo){
      Exigir(campo.Focus()&&campo.Focused,"Campo de leitura sem foco.");
      var processar=campo.GetType().GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
      foreach(Keys tecla in new[]{Keys.C,Keys.Insert}){
        var msg=Message.Create(campo.Handle,0x100,(IntPtr)tecla,(IntPtr)1);
        foreach(int tamanho in new[]{0,5}){
          campo.Select(1,tamanho);
          Clipboard.Copia=null;
          string esperado=Campo.Normal(tamanho==0?campo.Text:campo.SelectedText).Replace("\n","\r\n");
          Exigir((bool)processar.Invoke(campo,new object[]{msg,Keys.Control|tecla})&&Clipboard.Copia==esperado&&
            campo.Focused&&campo.SelectionStart==1&&campo.SelectionLength==tamanho,
            "Falha na cópia de "+campo.AccessibleName+" com Ctrl + "+tecla+" e seleção "+tamanho);
        }
      }
    }
    static void TestarCopia(){
      using(var tela=new Leitura()){
        var lista=new Versoes("Oi\ntudo bem?","Hi\nhow are you?","EN");
        tela.Mostrar(lista,true,false);
        var principal=(RichTextBox)tela.Controls[0];
        var segundo=(TextBox)tela.Controls[1];
        CopiarPorTeclado(principal);
        tela.MostrarReversa("Olá\ncomo vai?");
        CopiarPorTeclado(segundo);
        Exigir(principal.SelectionLength==5,"A conferência alterou a seleção da tradução.");
        tela.MostrarCorrecao("Oi,\ntudo bem?");
        CopiarPorTeclado(segundo);
        tela.Mostrar(new Versoes(lista.Original,lista.Selecionada,"EN"){InsercaoParcial=true},true,false);
        CopiarPorTeclado(segundo);
        tela.Limpar();
        Console.WriteLine("OK Leitura: cópia simulada com Ctrl+C e Ctrl+Insert nos dois campos, com e sem seleção");
      }
    }
    static void TamanhoLeitura(){
      var area=new Rectangle(0,0,1920,1080);
      using(var tela=new Leitura()){
        foreach(float zoom in new[]{1f,1.25f,1.5f,1.75f,2f}){
          var dados=new Versoes("Thank you!","Obrigado!","PT",false,"Natural","EN");
          tela.PrepararLista(dados,area,zoom,false);
          tela.Show();Conferir(tela);
          var caixa=(RichTextBox)tela.Controls[0];
          var normal=tela.Size;
          Exigir(normal.Width<=440*zoom&&normal.Height<=175*zoom&&
            caixa.Text=="Obrigado!"&&caixa.Height>=caixa.Font.Height,
            "A leitura de uma linha deve caber no painel compacto.");
          var ajustes=Botao(tela,"Ajustes");
          var ponto=ajustes.PointToScreen(Point.Empty);
          ajustes.PerformClick();Conferir(tela);
          Console.WriteLine("Leitura {0:P0} curta {1}, ajustes {2}",zoom,normal,tela.Size);
          Exigir(tela.Width==normal.Width&&tela.Height>normal.Height&&tela.Height<=310*zoom&&
            ajustes.PointToScreen(Point.Empty)==ponto,"Ajustes deve crescer sem deslocar o botão.");
          ajustes.PerformClick();Conferir(tela);
          Exigir(tela.Size==normal&&ajustes.PointToScreen(Point.Empty)==ponto,
            "Recolher os ajustes deve recuperar o tamanho e a posição.");
          tela.Limpar();
        }
      }
    }
    static void Comparar(){
      const string inicio="Café ☕\nàs dez em São Paulo.";
      const string outra="Café ☕\r\nàs onze em São Paulo.";
      var dados=new Versoes("Coffee",inicio,"PT",false,"Informal");
      dados.Adicionar("Natural",outra);
      var area=new Rectangle(-1024,-100,1024,520);
      using(var tela=new Leitura()){
        var caixa=(RichTextBox)tela.Controls[0];
        tela.PrepararLista(new Versoes("Reunião","¿Podemos pasar la reunión al viernes por la tarde?","ES"),
          new Rectangle(0,0,1440,844),1,false);
        tela.Show();caixa.Update();
        Exigir(caixa.GetLineFromCharIndex(caixa.TextLength-1)>0||caixa.Height<caixa.Font.Height*2,
          "Uma tradução de uma linha não deve reservar uma linha vazia ao abrir.");
        tela.Limpar();
        foreach(float escala in new[]{1f,1.25f,1.5f,1.75f,2f}){
          tela.PrepararLista(dados,area,escala,true);tela.Show();
          Conferir(tela);
          Exigir(area.Contains(tela.Bounds)&&caixa.Text==Campo.Normal(outra),"Comparação fora do monitor.");
          tela.MostrarCorrecao(new string('x',1800),"Confira se a negação foi mantida.");Conferir(tela);
          Exigir(area.Contains(tela.Bounds)&&((TextBox)tela.Controls[1]).ScrollBars==ScrollBars.Vertical,
            "Correção longa sem rolagem ou fora do monitor.");
          Botao(tela,"Ocultar correção").PerformClick();Conferir(tela);
          Botao(tela,"Copiar").PerformClick();
          Exigir(Clipboard.Copia==outra,"A cópia deve preservar as quebras de linha.");
          if(!SystemInformation.HighContrast){
            caixa.Select(caixa.Text.IndexOf("onze"),1);
            var cor=caixa.SelectionBackColor;
            caixa.Select(caixa.Text.IndexOf("São"),1);
            Exigir(cor!=caixa.SelectionBackColor,"Realce fora do lugar após quebra de linha.");
          }
          tela.Limpar();
        }
        string grande=new string('x',5800);
        dados.Adicionar("Direto",grande);
        tela.PrepararLista(dados,new Rectangle(0,0,1440,900),1.5f,true);tela.Show();
        tela.Atualizar("A conexão com o provedor foi interrompida. Tente novamente depois de conferir a conexão.");
        Conferir(tela);tela.Limpar();
        tela.PrepararLista(dados,area,1,true);tela.Show();Conferir(tela);
        Exigir(tela.Width<=480&&tela.Height<=area.Height,"Um trecho longo deve usar rolagem e respeitar o monitor.");
        caixa.Select(0,1);
        Exigir(caixa.Text==grande&&caixa.SelectionBackColor.ToArgb()==caixa.BackColor.ToArgb(),
          "Texto extenso deve manter o fundo normal sem reaproveitar destaques.");
        Exigir(caixa.Height>=caixa.Font.Height*3,"Um trecho sem espaços deve usar a área de leitura disponível.");
        caixa.Select(5799,1);caixa.ScrollToCaret();
        Exigir(caixa.ClientRectangle.Contains(caixa.GetPositionFromCharIndex(5799)),"Fim inacessível pela rolagem.");
        tela.Limpar();
        const string misto="موعد الاجتماع 15:30\r\nפגישה ביום שישי";
        tela.PrepararLista(new Versoes("Meeting",misto,"PT"),area,1,false);
        tela.Show();tela.Focar();
        var copiar=Botao(tela,"Copiar");
        copiar.Focus();copiar.PerformClick();
        Exigir(tela.ActiveControl==copiar&&Clipboard.Copia==misto&&caixa.Text==Campo.Normal(misto),
          "Copiar deve manter o foco no botão e preservar a ordem lógica de texto bidirecional.");
        tela.Limpar();
        foreach(bool corrigir in new[]{false,true}){
          var caso=new Versoes(outra,inicio,"ES"){InsercaoParcial=true,Correcao=corrigir};
          foreach(float escala in new[]{1.25f,2f}){
            tela.PrepararLista(caso,area,escala,true);tela.Show();Conferir(tela);
            Exigir(area.Contains(tela.Bounds)&&tela.AccessibleDescription.Contains("parcial")&&
              tela.Controls[1].Visible&&tela.Controls[1].Text==outra&&tela.Controls[1].Height>=tela.Controls[1].Font.Height,
              "A recuperação precisa exibir o aviso e o original ao mesmo tempo.");
          }
          Botao(tela,"Copiar original").PerformClick();
          Exigir(Clipboard.Copia==outra,"Falha ao recuperar o original.");
          Botao(tela,corrigir?"Copiar correção":"Copiar tradução").PerformClick();
          Exigir(Clipboard.Copia==inicio.Replace("\n","\r\n"),"Falha ao recuperar a versão.");
          tela.Limpar();
        }
        Console.WriteLine("OK Leitura: realces, cópia simples, rolagem e recuperação em tela baixa");
      }
    }
    static void ConferirIdiomas(){
      var codigos=Linguas.Codigos;
      var area=new Rectangle(-1024,0,1024,520);
      using(var tela=new Leitura()){
        var frase=(RichTextBox)tela.Controls[0];
        var volta=(TextBox)tela.Controls[1];
        int pedidos=0;
        tela.Reversa+=()=>pedidos++;
        for(int i=0;i<codigos.Length;i++){
          string principal=codigos[i],destino=codigos[(i+1)%codigos.Length];
          string original=Pratica.Exemplo(principal,false),traducao=Pratica.Exemplo(destino,false);
          var dados=new Versoes(original,traducao,destino,false,"Natural",principal).Reutilizar();
          // A versão pode ter sido criada com outro principal antes de reabrir.
          tela.PrepararLista(dados,area,i%2==0?1f:1.5f,false);
          if(!tela.Visible)tela.Show();
          Conferir(tela);
          Exigir(area.Contains(tela.Bounds)&&frase.Text==traducao&&
            frase.AccessibleName.StartsWith("Em "+Linguas.Texto(destino)+" · ")&&
            frase.RightToLeft==(destino=="AR"?RightToLeft.Yes:RightToLeft.No),
            "A frase não segue o idioma de saída "+destino);
          string nome=Linguas.Texto(principal);
          var conferir=Botao(tela,"Conferir em "+nome);
          Exigir(conferir.Text==conferir.AccessibleName&&conferir.AccessibleDescription.Contains("para o "+nome+".")&&
            TextRenderer.MeasureText(conferir.Text,conferir.Font).Width<=conferir.ClientSize.Width,
            "Conferência sem identificação ou cortada em "+principal);
          conferir.PerformClick();
          Exigir(pedidos==i+1,"Conferência ignorada ou repetida em "+principal);
          tela.MostrarReversa(original);Conferir(tela);
          Exigir(volta.Visible&&volta.Text==original&&volta.AccessibleName=="Conferência em "+nome&&
            volta.RightToLeft==(principal=="AR"?RightToLeft.Yes:RightToLeft.No),
            "Conferência em idioma ou direção incorretos para "+principal);
          Botao(tela,"Copiar").PerformClick();
          Exigir(Clipboard.Copia==traducao,"A conferência interferiu na cópia em "+destino);
          Botao(tela,"Ocultar conferência").PerformClick();
          Exigir(!volta.Visible&&pedidos==i+1,"Ocultar não deve pedir nova conferência.");
          tela.PrepararLista(new Versoes(traducao,original,principal,false,"Natural",principal),area,1,false);
          tela.MostrarReversa(traducao);
          Exigir(!volta.Visible,"Conferência redundante em "+principal);
          foreach(Control c in tela.Controls)
            Exigir(!c.Visible||!c.Text.StartsWith("Conferir em "),"Ação redundante em "+principal);
        }
        var parcial=new Versoes("Teams: نلتقي غدًا؟","Can we meet tomorrow?","EN",false,"Natural","AR"){InsercaoParcial=true};
        tela.PrepararLista(parcial,area,1,false);
        Exigir(volta.Visible&&volta.RightToLeft==RightToLeft.Yes&&volta.Text==parcial.Original,
          "Preservar a direção do original em árabe mesmo com um nome em inglês no início.");
        tela.PrepararLista(new Versoes("明日お話しできますか？","Podemos conversar amanhã?","PT"),area,1,true);
        tela.MostrarCorrecao("明日お話しできますか？");
        Exigir(volta.RightToLeft==RightToLeft.No&&Escrita.Original(volta.Text)=="JA",
          "Uma correção em japonês pode começar com ideogramas.");
        Exigir(Leitura.Titulo(null)=="Tradução"&&Leitura.Titulo("XX")=="Tradução","Título genérico ausente.");
        tela.Limpar();
      }
      Console.WriteLine("OK Leitura: direção, conferência e cópia em "+codigos.Length+" idiomas");
    }
    static Button Idioma(Leitura tela,string campo){
      foreach(Control c in tela.Controls)
        if(c is Button&&c.Visible&&c.AccessibleName!=null&&c.AccessibleName.StartsWith(UI.T(campo)+" · "))return (Button)c;
      throw new Exception("Seletor ausente: "+campo);
    }
    static void TrocarIdiomas(){
      var dados=new Versoes("Oi","Hola","ES");
      using(var tela=new Leitura()){
        int pedidos=0;
        string origem=null,destino=null;
        tela.TraduzirPara+=(de,para)=>{pedidos++;origem=de;destino=para;tela.Esperar("Traduzindo…");};
        var area=new Rectangle(-1100,-90,1100,520);
        foreach(float escala in new[]{1f,1.25f,1.5f,1.75f,2f}){
          tela.PrepararLista(dados,area,escala,true);tela.Show();Conferir(tela);
          int antes=pedidos;
          Idioma(tela,"Idioma de origem").PerformClick();Conferir(tela);
          Exigir(area.Contains(tela.Bounds),"Lista de idiomas fora do monitor.");
          foreach(var codigo in Linguas.Codigos)Botao(tela,Linguas.Nome(codigo));
          Botao(tela,"Detectar idioma").PerformClick();Conferir(tela);
          Idioma(tela,"Idioma de destino").PerformClick();Conferir(tela);
          Botao(tela,"Japonês").PerformClick();
          Exigir(tela.Conteudo=="Hola"&&dados.Idioma=="ES"&&pedidos==antes,"A escolha sozinha não traduz nem muda a versão.");
          var confirmar=Botao(tela,"Traduzir novamente");
          confirmar.PerformClick();confirmar.PerformClick();Conferir(tela);
          Exigir(origem==null&&destino=="JA"&&pedidos==antes+1&&tela.Esperando,"Origem automática e destino explícito.");
          tela.Atualizar("Cancelado. Texto preservado.");Conferir(tela);
          Idioma(tela,"Idioma de origem").PerformClick();
          Botao(tela,"Francês").PerformClick();
          Idioma(tela,"Idioma de destino").PerformClick();
          Botao(tela,"Cancelar").PerformClick();
          Botao(tela,"Traduzir novamente").PerformClick();
          Exigir(origem=="FR"&&destino=="JA"&&pedidos==antes+2,"Cancelar deve preservar a escolha anterior.");
          tela.Atualizar();tela.Limpar();
        }
        tela.Mostrar(dados,true,false);
        Idioma(tela,"Idioma de destino").PerformClick();
        var esc=Message.Create(tela.Handle,0x100,(IntPtr)27,IntPtr.Zero);
        Exigir(tela.PreProcessMessage(ref esc)&&tela.Visible&&Idioma(tela,"Idioma de destino").Focused,
          "Esc deve voltar ao seletor sem fechar a leitura.");
        tela.Limpar();
        string anterior=Clipboard.Copia;
        int janelas=Application.OpenForms.Count;
        tela.Progresso("Uma");tela.Progresso("Uma frase");
        var previa=Application.OpenForms[Application.OpenForms.Count-1];
        Exigir(Application.OpenForms.Count==janelas+1&&previa.Controls.Count==0&&tela.Conteudo==null&&
          SendMessage(previa.Handle,0x21,IntPtr.Zero,IntPtr.Zero)==(IntPtr)3&&!previa.ContainsFocus,
          "Leitura parcial deve ter uma única janela sem ações, cópia ou foco.");
        var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var campo=previa.GetType().GetField("trecho",flags);
        Exigir((string)campo.GetValue(previa)=="Uma frase","A prévia cumulativa não deve duplicar o prefixo.");
        tela.Limpar();
        Exigir(previa.IsDisposed&&campo.GetValue(previa)==null&&Clipboard.Copia==anterior,"A prévia não foi descartada.");
        tela.Mostrar(dados,false,false);tela.Recolher();
        tela.Progresso("Outro trecho");tela.LimparProgresso();
        Exigir(tela.Recolhida&&tela.Conteudo=="Hola","Descartar a prévia deve preservar a revisão anterior.");
        tela.Limpar();
      }
      Console.WriteLine("OK Origem automática e explícita, destino, Esc, prévia cumulativa e revisão preservada");
    }
    // O material público usa dados fictícios e o mesmo painel da aplicação.
    static void Internacional(string pasta){
      UI.Definir("EN");
      const string original="Can we move the meeting\nto Friday afternoon?";
      var lista=new Versoes(original,"¿Podemos pasar la reunión al viernes por la tarde?","ES",false,"Natural","EN","EN");
      lista.Adicionar("Profissional","¿Sería posible reprogramar la reunión para el viernes por la tarde?");
      var area=new Rectangle(0,0,2560,1440);
      using(var tela=new Leitura()){
        tela.PrepararLista(lista,area,2,true);tela.Show();Application.DoEvents();
        using(var painel=new Bitmap(tela.Width,tela.Height,PixelFormat.Format24bppRgb)){
          tela.DrawToBitmap(painel,tela.ClientRectangle);
          var campo=(RichTextBox)tela.Controls[0];
          Imprimir(painel,campo);VerificarTexto(painel,tela,campo);
          Cartaz(painel,original,pasta);
        }
      }
      using(var pratica=new Pratica("Insert",false,area,1.5f,new Linguas("EN","ES","PT"),true)){
        pratica.Show();Application.DoEvents();
        var partes=new[]{"Select your draft","Press Insert","Read a message","Keep the original"};
        for(int i=0;i<4;i++){
          foreach(Control c in pratica.Controls)if(c is TextBox&&i%2==0)((TextBox)c).SelectAll();
          Application.DoEvents();
          if(pratica.Etapa!=i)throw new Exception("Etapa inesperada");
          var tamanho=pratica.ClientSize;
          using(var b=new Bitmap(pratica.Width,pratica.Height,PixelFormat.Format24bppRgb))
          using(var arte=new Bitmap(tamanho.Width+108,tamanho.Height+182,PixelFormat.Format24bppRgb))
          using(var g=Graphics.FromImage(arte)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            pratica.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
            Point p=pratica.PointToScreen(Point.Empty);
            var origem=new Rectangle(p.X-pratica.Left,p.Y-pratica.Top,tamanho.Width,tamanho.Height);
            using(var fundo=new LinearGradientBrush(new Point(0,arte.Height),new Point(arte.Width,0),
              Visual.Ink(0x190F14),Visual.Ink(0x51262B)))g.FillRectangle(fundo,0,0,arte.Width,arte.Height);
            Visual.Selo(g,53,38,50);
            using(var tipo=Visual.Editorial(40))
              TextRenderer.DrawText(g,partes[i],tipo,new Point(122,37),Visual.Ink(0xFFF3E0),Visual.Flags|TextFormatFlags.SingleLine);
            for(int j=0;j<4;j++){
              using(var pincel=new SolidBrush(Visual.Ink(j<=i?0xFF806D:0x785154)))
                g.FillEllipse(pincel,arte.Width-150+25*j,59,12,12);
            }
            using(var recorte=Visual.Round(54,124,tamanho.Width,tamanho.Height,18)){
              g.SetClip(recorte);g.DrawImage(b,54,124,origem,GraphicsUnit.Pixel);
            }
            arte.Save(Path.Combine(pasta,"step-"+i+".png"),ImageFormat.Png);
            if(i==3)arte.Save(Path.Combine(pasta,"practice-en.png"),ImageFormat.Png);
          }
          if(i<3)pratica.Avançar();
        }
      }
    }
    public static int Main(string[] args){
      if(args.Length>1){Console.Error.WriteLine("Vitrine.exe [diretório]");return 2;}
      return Isolado.Run(()=>{
        Application.EnableVisualStyles();
        string pasta=args.Length==0?null:Directory.CreateDirectory(args[0]).FullName;
        TestarCopia();
        TestarConta(pasta);
        TestarPainel(pasta);
        TamanhoLeitura();
        Comparar();
        ConferirIdiomas();
        TrocarIdiomas();
        if(pasta!=null)Internacional(pasta);
      });
    }
  }
}
#endif
