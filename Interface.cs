using System;
using System.Collections.Generic;
using System.Globalization;

namespace Traduz {
  // A cultura visual não altera o formato do perfil, a direção de tradução nem o protocolo.
  internal static class UI {
    static readonly string[] codigos={"auto","PT","EN","ES","FR","DE","IT","NL","RU","ZH","JA","KO","HI","AR"};
    static readonly string[] nomes={"","Português (Brasil)","English","Español","Français","Deutsch","Italiano","Nederlands",
      "Русский","简体中文","日本語","한국어","हिन्दी","العربية"};
    static readonly string[] culturas={"","pt-BR","en-US","es-ES","fr-FR","de-DE","it-IT","nl-NL","ru-RU",
      "zh-CN","ja-JP","ko-KR","hi-IN","ar-SA"};
    static readonly Dictionary<string,string[]> mensagens=Indexar();
    static Dictionary<string,string[]> Indexar(){
      var indice=new Dictionary<string,string[]>(StringComparer.Ordinal);
      foreach(var linha in Textos.Linhas)indice.Add(linha[0],linha);
      return indice;
    }
    static int atual=1;
    internal static string[] Codigos{get{return (string[])codigos.Clone();}}
    internal static string Codigo{get{return codigos[atual];}}
    internal static CultureInfo Cultura{get{return CultureInfo.GetCultureInfo(culturas[atual]);}}
    internal static bool Valido(string codigo){return Array.IndexOf(codigos,codigo)>=0;}
    internal static string NomeOpcao(string codigo){
      int i=Array.IndexOf(codigos,codigo);
      return i>0?nomes[i]:T("Usar idioma do Windows");
    }
    internal static string Resolver(string escolha,CultureInfo windows){
      string codigo=escolha=="auto"?windows.TwoLetterISOLanguageName.ToUpperInvariant():escolha;
      return Array.IndexOf(codigos,codigo)>0?codigo:"EN";
    }
    internal static void Definir(string escolha){
      atual=Array.IndexOf(codigos,Resolver(escolha,CultureInfo.CurrentUICulture));
    }
    // Somente rótulos do programa. Seleções, glossários e respostas nunca passam pelo catálogo.
    internal static string T(string chave){
      string[] linha;
      if(atual==1||String.IsNullOrEmpty(chave)||!mensagens.TryGetValue(chave,out linha))return chave;
      return linha[atual-1];
    }
    internal static string F(string chave,params object[] args){
      return String.Format(Cultura,T(chave),args);
    }
  }
#if !FLUXO && !MOTOR_TEST
  internal static partial class Conta {
    static partial void LocalizarRetorno(ref string mensagem){mensagem=UI.T(mensagem);}
  }
#endif
  internal sealed partial class Linguas {
    static readonly string[] nomes={"Português","Espanhol","Inglês","Francês","Alemão","Italiano","Chinês",
      "Japonês","Coreano","Russo","Árabe","Hindi","Holandês"};
    internal static string Nome(string codigo){
      int i=Array.IndexOf(codigos,codigo);
      return i<0?"":UI.T(nomes[i]);
    }
    internal static string Texto(string codigo){
      string nome=Nome(codigo);
      switch(UI.Codigo){
        case "PT":case "ES":case "FR":case "IT":case "RU":return nome.ToLower(UI.Cultura);
        default:return nome;
      }
    }
  }
}
