#if FLUXO && MOTOR_TEST
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Traduz {
  internal static class PraticaTest {
    static void Exigir(bool ok,string caso){
      if(!ok)throw new Exception(caso);
    }
    static Button Botao(Pratica tela,string nome){
      foreach(Control c in tela.Controls)
        if(c is Button&&c.Visible&&c.Enabled&&c.Text==nome)return (Button)c;
      throw new Exception("Ação ausente: "+nome);
    }
    static bool Informa(Pratica tela,string parte){
      foreach(Control c in tela.Controls)
        if(c is Label&&c.Visible&&c.Text.Contains(parte))return true;
      return false;
    }
    static void Conferir(Pratica tela,Rectangle area){
      Exigir(tela.Visible&&tela.Width<=area.Width&&tela.Height<=area.Height,"Tutorial excede a área de trabalho.");
      foreach(Control c in tela.Controls){
        if(!c.Visible)continue;
        Exigir(tela.ClientRectangle.Contains(c.Bounds),"Controle fora do tutorial: "+c.Text);
        foreach(Control outro in tela.Controls)
          Exigir(c==outro||!outro.Visible||!c.Bounds.IntersectsWith(outro.Bounds),"Sobreposição: "+c.Text+" / "+outro.Text);
        var flags=TextFormatFlags.NoPrefix|(c is Label?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine);
        var tamanho=TextRenderer.MeasureText(c.Text,c.Font,new Size(c.ClientSize.Width,10000),flags);
        Exigir(tamanho.Height<=c.ClientSize.Height&&tamanho.Width<=c.ClientSize.Width,"Texto cortado: "+c.Text);
      }
    }
    // Os dois exemplos são impressões dos controles no desktop de teste.
    static void Imprimir(Pratica tela,Bitmap imagem,int x,int y){
      using(var b=new Bitmap(tela.Width,tela.Height,PixelFormat.Format24bppRgb))
      using(var g=Graphics.FromImage(imagem)){
        tela.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
        Point p=tela.PointToScreen(Point.Empty);
        var origem=new Rectangle(p.X-tela.Left,p.Y-tela.Top,tela.ClientSize.Width,tela.ClientSize.Height);
        foreach(Control c in tela.Controls){
          if(!c.Visible)continue;
          float min=1,max=0;
          for(int i=6;i<c.Width-6&&max-min<=.2f;i+=3)
            for(int j=6;j<c.Height-6&&max-min<=.2f;j+=3){
              float tom=b.GetPixel(origem.X+c.Left+i,origem.Y+c.Top+j).GetBrightness();
              min=Math.Min(min,tom);max=Math.Max(max,tom);
            }
          Exigir(max-min>.2f,"Texto ausente na imagem: "+c.Text);
        }
        using(var recorte=Visual.Round(x,y,origem.Width,origem.Height,28)){
          g.SetClip(recorte);
          g.DrawImage(b,x,y,origem,GraphicsUnit.Pixel);
        }
      }
    }
    static void ConferirTrecho(Pratica tela,TextBox trecho,string idioma,bool mensagem){
      Exigir(trecho.Text==Pratica.Exemplo(idioma,mensagem)&&
        Informa(tela,(mensagem?"Mensagem em ":"Rascunho em ")+Linguas.Texto(idioma)),
        "Frase ou idioma incorreto na etapa "+tela.Etapa+" em "+idioma);
      Exigir(trecho.RightToLeft==(idioma=="AR"?RightToLeft.Yes:RightToLeft.No),
        "Direção da frase incorreta em "+idioma);
    }
    static void Testar(Rectangle area,float zoom,string tecla,bool segundo,string pasta=null,Linguas idiomas=null){
      idiomas=idiomas??Linguas.Padrao;
      string principal=idiomas.Principal,destino=segundo?idiomas.Segundo:idiomas.Primeiro;
      using(var tela=new Pratica(tecla,segundo,area,zoom,idiomas)){
        Exception falha=null;
        tela.Shown+=(s,e)=>{
          try{
            TextBox trecho=null;
            foreach(Control c in tela.Controls)if(c is TextBox)trecho=(TextBox)c;
            Exigir(trecho!=null&&trecho.ReadOnly&&trecho.Focused&&trecho.SelectedText==tela.Texto,
              "A frase deve estar pronta para o atalho.");
            Exigir(tela.Etapa==0&&Informa(tela,tecla??"pausado"),
              "Instrução inicial incorreta.");
            ConferirTrecho(tela,trecho,principal,false);
            string rascunho=tela.Texto;
            if(idiomas.PadraoOriginal)Exigir(rascunho=="Podemos conversar amanhã?","Rascunho padrão mudou.");
            Conferir(tela,area);
            int margem=40,w=tela.ClientSize.Width,h=tela.ClientSize.Height;
            using(var imagem=new Bitmap(2*w+3*margem,h+2*margem,PixelFormat.Format24bppRgb)){
              using(var g=Graphics.FromImage(imagem))
              using(var fundo=new LinearGradientBrush(new Point(0,imagem.Height),new Point(imagem.Width,0),
                Visual.Ink(0x190F14),Visual.Ink(0x51262B)))g.FillRectangle(fundo,0,0,imagem.Width,imagem.Height);
              Imprimir(tela,imagem,margem,margem);
              trecho.Select(1,2);Botao(tela,"Simular tradução").PerformClick();
              Exigir(tela.Etapa==0&&trecho.SelectedText==tela.Texto&&Informa(tela,"inteira"),
                "Uma seleção parcial deve apenas preparar a frase.");
              if(tecla!=null)tela.Avançar();else Botao(tela,"Simular tradução").PerformClick();
              Exigir(tela.Etapa==1&&tela.Texto!=rascunho&&
                Botao(tela,"Testar mensagem").Focused,"O rascunho deve mudar de idioma no campo.");
              ConferirTrecho(tela,trecho,destino,false);
              if(idiomas.PadraoOriginal)Exigir(tela.Texto==(segundo?"Can we talk tomorrow?":"¿Podemos hablar mañana?"),
                "Tradução padrão mudou.");
              Conferir(tela,area);
              Botao(tela,"Testar mensagem").PerformClick();
              string mensagem=tela.Texto;
              Exigir(tela.Etapa==2&&trecho.SelectedText==mensagem,
                "A mensagem recebida deve estar selecionada.");
              ConferirTrecho(tela,trecho,destino,true);
              if(idiomas.PadraoOriginal)Exigir(mensagem==(segundo?"Can you review the proposal today?":"¿Puedes revisar la propuesta hoy?"),
                "A mensagem precisa usar o idioma escolhido.");
              if(destino=="AR")Imprimir(tela,imagem,w+2*margem,margem);
              Conferir(tela,area);
              trecho.Select(0,0);tela.Avançar();
              Exigir(tela.Etapa==2&&trecho.SelectedText==mensagem,"Seleção vazia deve ser recuperada.");
              Botao(tela,"Simular tradução").PerformClick();
              string traducao=Pratica.Exemplo(principal,true);
              Exigir(tela.Etapa==3&&tela.Texto==mensagem&&Informa(tela,traducao)&&traducao!=mensagem,
                "A leitura deve preservar a mensagem e exibir a tradução à parte.");
              if(idiomas.PadraoOriginal)Exigir(traducao=="Você pode revisar a proposta hoje?","Leitura padrão mudou.");
              foreach(Control c in tela.Controls)if(c is Label&&c.Text==traducao)
                Exigir(c.RightToLeft==(principal=="AR"?RightToLeft.Yes:RightToLeft.No)&&
                  c.AccessibleDescription=="Tradução em "+Linguas.Texto(principal),"Direção da tradução ou descrição incorreta.");
              Conferir(tela,area);
              Imprimir(tela,imagem,w+2*margem,margem);
              if(pasta!=null)imagem.Save(Path.Combine(pasta,"pratica.png"),ImageFormat.Png);
              Botao(tela,"Voltar").PerformClick();
              Exigir(tela.Etapa==2&&trecho.SelectedText==mensagem,"Voltar à mensagem");
              Botao(tela,"Voltar").PerformClick();
              Exigir(tela.Etapa==0&&trecho.SelectedText==rascunho,"Voltar ao início");
              ConferirTrecho(tela,trecho,principal,false);
              tela.Avançar();tela.Avançar();tela.Avançar();
              Botao(tela,"Concluir").PerformClick();
            }
          }catch(Exception erro){falha=erro;tela.Close();}
        };
        var resultado=tela.ShowDialog();
        if(falha!=null)throw falha;
        Exigir(resultado==DialogResult.OK&&!tela.Visible,"O botão Concluir deve encerrar o tutorial.");
        Console.WriteLine("OK Prática "+zoom+" em "+area.Size+": "+(tecla??"sem atalho")+" "+principal+" → "+destino);
      }
    }
    static void MedirExemplos(){
      var frases=new System.Collections.Generic.HashSet<string>();
      foreach(string idioma in Linguas.Codigos)
        foreach(bool recebida in new[]{false,true}){
          string frase=Pratica.Exemplo(idioma,recebida);
          Exigir(!String.IsNullOrWhiteSpace(frase)&&frases.Add(frase),"Exemplo ausente ou repetido em "+idioma);
          foreach(float zoom in new[]{1f,1.25f,1.5f,1.75f,2f})
            using(var fonte=Escrita.Fonte(idioma,25*zoom)){
              var tamanho=TextRenderer.MeasureText(frase,fonte,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
              Exigir(tamanho.Width<=Math.Round(462*zoom)&&tamanho.Height<=Math.Round(40*zoom),
                "Frase cortada em "+idioma+" na escala "+zoom+": "+frase);
            }
        }
      Console.WriteLine("OK Prática: "+frases.Count+" frases locais em cinco escalas");
    }
    public static int Main(string[] args){
      if(args.Length>1){Console.Error.WriteLine("PraticaTest.exe [diretório]");return 2;}
      return Isolado.Run(()=>{
        Application.EnableVisualStyles();
        string pasta=args.Length==0?null:Directory.CreateDirectory(args[0]).FullName;
        var area=new Rectangle(0,0,2560,1440);
        Testar(area,1f,null,false);
        Testar(area,1.25f,"Ctrl + Alt + Shift + Num 9",true);
        Testar(new Rectangle(-1024,-100,1024,480),2f,"Ctrl + Shift + Y",false);
        Testar(area,2f,Tecla.Padrao.ToString(),false,pasta);
        MedirExemplos();
        Testar(area,1.5f,"Insert",true,null,new Linguas("HI","NL","AR"));
        Testar(area,1f,"Insert",false,null,new Linguas("AR","JA","ES"));
        using(var tela=new Pratica(null,false)){
          tela.Shown+=(s,e)=>Botao(tela,"Fechar").PerformClick();
          Exigir(tela.ShowDialog()==DialogResult.Cancel&&tela.Etapa==0,"Fechar deve dispensar a prática.");
        }
        Console.WriteLine("OK Prática: sair sem concluir");
        using(var tela=new Pratica(null,false)){
          tela.Shown+=(s,e)=>{
            tela.Avançar();tela.Avançar();
            typeof(Pratica).GetMethod("ProcessDialogKey",System.Reflection.BindingFlags.Instance|
              System.Reflection.BindingFlags.NonPublic).Invoke(tela,new object[]{Keys.Escape});
          };
          Exigir(tela.ShowDialog()==DialogResult.Cancel&&tela.Etapa==2,"Esc deve sair também na mensagem.");
        }
      });
    }
  }
}
#endif
