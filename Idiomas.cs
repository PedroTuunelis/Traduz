using System;

namespace Traduz {
  // Códigos ISO 639-1. "PT" e "ZH" têm variantes explícitas no pedido ao motor.
  internal sealed class Linguas {
    static readonly string[] codigos={"PT","ES","EN","FR","DE","IT","ZH","JA","KO","RU","AR","HI","NL"};
    static readonly string[] nomes={"Português","Espanhol","Inglês","Francês","Alemão","Italiano","Chinês",
      "Japonês","Coreano","Russo","Árabe","Hindi","Holandês"};
    static readonly string[] nomesIngles={"Brazilian Portuguese","Spanish","English","French","German","Italian",
      "Simplified Chinese","Japanese","Korean","Russian","Modern Standard Arabic","Hindi","Dutch"};
    internal static string[] Codigos{get{return (string[])codigos.Clone();}}
    internal static bool Valido(string codigo){return Array.IndexOf(codigos,codigo)>=0;}
    internal static string Nome(string codigo){
      int i=Array.IndexOf(codigos,codigo);
      return i<0?"":nomes[i];
    }
    internal static string Texto(string codigo){return Nome(codigo).ToLowerInvariant();}
    internal static string Ingles(string codigo){
      int i=Array.IndexOf(codigos,codigo);
      if(i<0)throw new ArgumentException("Idioma inválido.","codigo");
      return nomesIngles[i];
    }
    internal static readonly Linguas Padrao=new Linguas("PT","ES","EN");
    internal readonly string Principal,Primeiro,Segundo;
    internal Linguas(string principal,string primeiro,string segundo){
      if(!Valido(principal)||!Valido(primeiro)||!Valido(segundo)||
         principal==primeiro||principal==segundo||primeiro==segundo)
        throw new ArgumentException("Escolha três idiomas diferentes.");
      Principal=principal;Primeiro=primeiro;Segundo=segundo;
    }
    internal string Destino(bool segundo){return segundo?Segundo:Primeiro;}
    internal bool PadraoOriginal{get{return Principal=="PT"&&Primeiro=="ES"&&Segundo=="EN";}}
    // Se a língua escolhida já ocupa outra posição, troque as duas de lugar.
    internal Linguas Trocar(int posicao,string codigo){
      if(posicao<0||posicao>2)throw new ArgumentOutOfRangeException("posicao");
      var itens=new[]{Principal,Primeiro,Segundo};
      int outro=Array.IndexOf(itens,codigo);
      if(outro==posicao)return this;
      if(outro>=0)itens[outro]=itens[posicao];
      itens[posicao]=codigo;
      return new Linguas(itens[0],itens[1],itens[2]);
    }
  }
}
