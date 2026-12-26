#if FLUXO && MOTOR_TEST
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Traduz {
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
              parte.Save(Path.Combine(pasta,"conta.png"),ImageFormat.Png);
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
        int w=tecla.Trim().Length==1?54:78;
        using(var p=Visual.Round(x,y,w,54,10))
        using(var fundo=new SolidBrush(Color.FromArgb(17,255,255,255)))
        using(var linha=new Pen(Color.FromArgb(95,196,222,243),2))
        using(var f=Visual.Face(26,true)){
          g.FillPath(fundo,p);g.DrawPath(linha,p);
          Visual.Label(g,tecla.Trim(),f,Color.White,new Rectangle(x,y,w,54),
            TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter);
        }
        x+=w+9;
      }
      Escrever(g,legenda,x+9,y+6,29,Visual.Ink(0xDBE9F5),false);
    }
    static void Cartaz(Bitmap painel,string original,string pasta){
      using(var b=new Bitmap(1784,868,PixelFormat.Format24bppRgb))
      using(var g=Graphics.FromImage(b)){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var fundo=new LinearGradientBrush(new Point(0,b.Height),new Point(b.Width,0),
          Visual.Ink(0x10192B),Visual.Ink(0x164E5C)))g.FillRectangle(fundo,0,0,b.Width,b.Height);
        for(int i=0;i<23;i++)
          using(var linha=new Pen(Color.FromArgb(30,109,230,210),1.5f))
            g.DrawBezier(linha,440+i*20,960,1090+i*13,577,1510-i*18,655,1840,-205+i*38);

        Visual.Mark(g,90,120,102);
        Escrever(g,"Traduz",210,108,78,Color.White,true);
        Escrever(g,"Português  →  Espanhol",96,306,32,Visual.Ink(0x7BECCD),true);
        int y=382;
        foreach(var trecho in original.Split('\n')){
          using(var realce=new SolidBrush(Visual.Ink(0x1A5364)))
          using(var fonte=Visual.Face(46,true)){
            int largura=TextRenderer.MeasureText(g,trecho,fonte,Size.Empty,Visual.Flags|TextFormatFlags.SingleLine).Width;
            g.FillRectangle(realce,87,y,largura+22,69);
            TextRenderer.DrawText(g,trecho,fonte,new Point(97,y),Color.White,Visual.Flags|TextFormatFlags.SingleLine);
          }
          y+=68;
        }
        Atalho(g,96,660,Tecla.Padrao.ToString(),"Traduzir");
        Atalho(g,425,660,"Ctrl + R","Conferir");
        int x=796,topo=(b.Height-painel.Height)/2;
        for(int i=42;i>0;i--){
          using(var p=Visual.Round(x-i,topo+12-i,painel.Width+i*2,painel.Height+i*2,28+i))
          using(var sombra=new SolidBrush(Color.FromArgb(2,0,9,26)))g.FillPath(sombra,p);
        }
        using(var recorte=Visual.Round(x,topo,painel.Width,painel.Height,28)){
          g.SetClip(recorte);
          g.DrawImageUnscaled(painel,x,topo);
        }
        b.Save(Path.Combine(pasta,"traduz.png"),ImageFormat.Png);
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
        using(var painel=new Bitmap(tela.Width,tela.Height,PixelFormat.Format24bppRgb)){
          tela.DrawToBitmap(painel,tela.ClientRectangle);
          foreach(Control c in tela.Controls)
            if(c is TextBox&&c.Visible)VerificarTexto(painel,tela,c);
          if(pasta!=null)Cartaz(painel,original,pasta);
        }
        Botao(tela,"Anterior").PerformClick();
        Exigir(tela.Conteudo==lista.Textos[0],"Falha ao voltar à tradução inicial.");
        tela.Limpar();
        Exigir(!tela.Visible&&tela.Conteudo==null,"Painel não foi limpo.");
        Console.WriteLine("OK Leitura: versões e ações");
      }
    }
    public static int Main(string[] args){
      if(args.Length>1){Console.Error.WriteLine("Vitrine.exe [diretório]");return 2;}
      return Isolado.Run(()=>{
        Application.EnableVisualStyles();
        string pasta=args.Length==0?null:Directory.CreateDirectory(args[0]).FullName;
        TestarConta(pasta);
        TestarPainel(pasta);
      });
    }
  }
}
#endif
