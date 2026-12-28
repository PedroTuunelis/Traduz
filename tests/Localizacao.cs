#if FLUXO && MOTOR_TEST
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Traduz {
  internal static class Localizacao {
    static void Exigir(bool ok,string caso){
      if(!ok)throw new Exception(UI.Codigo+" · "+caso);
    }
    static string Variaveis(string texto){
      var v=new List<string>();
      foreach(Match m in Regex.Matches(texto,@"\{[^}]+\}"))v.Add(m.Value);
      v.Sort(StringComparer.Ordinal);
      return String.Join("|",v);
    }
    static void Catalogo(){
      Exigir(UI.T(null)==null&&UI.T("⟪?⟫")=="⟪?⟫","Chave ausente");
      var chaves=new HashSet<string>(StringComparer.Ordinal);
      var idiomas=UI.Codigos;
      foreach(var linha in Textos.Linhas){
        Exigir(linha.Length==idiomas.Length-1&&chaves.Add(linha[0]),"Entrada incompleta ou duplicada: "+linha[0]);
        var vars=Variaveis(linha[0]);
        for(int n=0;n<linha.Length;n++){
          string s=linha[n];
          Exigir(!String.IsNullOrWhiteSpace(s)&&Variaveis(s)==vars,idiomas[n+1]+" · "+linha[0]);
          String.Format(CultureInfo.InvariantCulture,s.Replace("{atalho}","Insert"),"A","B","C","D");
        }
      }
      foreach(string idioma in Linguas.Codigos)Exigir(UI.Valido(idioma),"Interface ausente para "+idioma);
      Exigir(!UI.Valido(null)&&!UI.Valido("ZZ")&&chaves.Contains("Preferências")&&chaves.Contains("Idioma da interface"),"Catálogo inválido");
      Console.WriteLine("OK "+chaves.Count+" textos em "+(idiomas.Length-1)+" idiomas com parâmetros preservados");
    }
    static void Conferir(Form f){
      foreach(Control c in f.Controls){
        if(!(c is Label)&&!(c is Button))continue;
        if(c is Label&&c.Text==UI.T("Traduza um rascunho"))
          Exigir(c.RightToLeft==Escrita.Direcao(UI.Codigo),"Direção do título");
        var flags=TextFormatFlags.NoPrefix|(c is Label?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine);
        var tam=TextRenderer.MeasureText(c.Text,c.Font,new Size(c.ClientSize.Width,10000),flags);
        Exigir(tam.Height<=c.ClientSize.Height&&tam.Width<=c.ClientSize.Width,f.Text+" · texto cortado: "+c.Text+" "+tam+" "+c.ClientSize);
      }
    }
    static void TestarPratica(float escala){
      var area=new Rectangle(0,0,2560,1440);
      using(var tela=new Pratica("Insert",false,area,escala)){
        foreach(string etapa in new[]{"Simular tradução","Testar mensagem","Simular tradução","Concluir"}){
          Conferir(tela); Button acao=null;
          foreach(Control c in tela.Controls)if(c is Button&&c.Text==UI.T(etapa))acao=(Button)c;
          Exigir(acao!=null,etapa);
          if(etapa!="Concluir"){
            foreach(Control c in tela.Controls)if(c is TextBox)((TextBox)c).SelectAll();
            tela.Avançar();
          }
        }
      }
    }
    static void Testar(){
      Catalogo();
      var anterior=Thread.CurrentThread.CurrentUICulture;
      try{
        foreach(string cultura in new[]{"pt-PT","en-GB","es-MX","fr-CA","de-AT","it-IT","nl-BE","ru-RU","zh-TW","ja-JP","ko-KR","hi-IN","ar-EG","pl-PL"}){
          var windows=CultureInfo.GetCultureInfo(cultura);
          Thread.CurrentThread.CurrentUICulture=windows;
          UI.Definir("auto");
          var id=cultura=="pl-PL"?"EN":cultura.Substring(0,2).ToUpperInvariant();
          Exigir(UI.Codigo==id,"Idioma automático "+cultura);
          UI.Definir("ES");Exigir(UI.Codigo=="ES"&&windows.Equals(CultureInfo.CurrentUICulture),"Escolha manual");
          UI.Definir("auto");Exigir(UI.Codigo==id,"Voltar ao idioma do Windows");
          if(cultura=="pl-PL")continue;
          foreach(float escala in new[]{1f,1.25f,1.5f,1.75f,2f})TestarPratica(escala);
          Console.WriteLine("OK "+cultura+" · "+UI.T("Preferências")+" · cinco escalas de 100% a 200%");
        }
      }finally{Thread.CurrentThread.CurrentUICulture=anterior;UI.Definir("PT");}
    }
    [STAThread] public static int Main(){
      return Isolado.Run(()=>{Application.EnableVisualStyles();Testar();});
    }
  }
}
#endif
