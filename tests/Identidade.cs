using System;
namespace Traduz {
  static class Identidade {
    static Campo Ler(string antes,string trecho,string depois,string raiz=null,string simples=null,bool desfazer=false){
      var c=new Campo{Id="A",Editavel=true,Trecho=Campo.SelecaoNormal(trecho)};
      string doc=raiz??(antes+trecho+depois);
      c.Localizar(antes,depois,doc.Substring(0,Math.Min(doc.Length,desfazer?8705:8193)),simples,desfazer);
      return c;
    }
    static void Teste(bool ok,string nome){
      if(!ok)throw new Exception(nome);
      Console.WriteLine("OK "+nome);
    }
    static void Main(){
      var a=Ler("a\r\n","Oi","!");
      Teste(a.Mesmo(Ler("a\n","Oi","!","a\nOi!\r\n")),"quebra terminal apenas na raiz");
      Teste(a.Mesmo(Ler("a\n","Oi","!\r\n",null,"a\nOi!")),"quebra confirmada pelo valor");
      Teste(!a.Mesmo(Ler("a\n","Oi","!\n")),"quebra sem confirmação impede escrita");
      Teste(!a.Mesmo(Ler("a\n","Oi","?")) && !a.Mesmo(Ler("b\n","Oi","!")),"contexto alterado");
      Teste(!a.Mesmo(Ler("a\n","Oi\n","!")),"quebra selecionada");
      var b=Ler("a\n","Oi","!");b.Id="B";
      Teste(!a.Mesmo(b),"outro campo");
      a.Id=b.Id=null;Teste(!a.Mesmo(b),"ID desconhecido");
      var l=Ler(new string('x',8190),"Oi","");
      Teste(l.Inicio==8190 && l.Esperado("Hola").Length==8194,"contexto completo no limite");
      var z=Ler(new string('x',8191),"Oi","");
      Teste(!z.PosicaoValida && !z.Mesmo(z) && z.Esperado("Hola")==null,"contexto truncado impede escrita");
      string prefixo=new string('x',8191),traducao=new string('a',512);
      var grande=Ler(prefixo,traducao,"",desfazer:true);
      Teste(!Ler(prefixo,traducao,"").PosicaoValida&&grande.PosicaoValida&&
        grande.Esperado("A")==prefixo+"A","só a restauração aceita o crescimento após troca");
      Teste(!Ler(prefixo,traducao,"!!",desfazer:true).PosicaoValida,"restauração rejeita contexto truncado");
      Teste(!Ler("A ","Olá","").Mesmo(Ler("A\u00a0","Olá","")),"contexto deve preservar espaços exatos");
      Teste(!Ler("","Oi"," Oi").Mesmo(Ler("Oi ","Oi","")),"trecho idêntico deslocado");
      string q=new string('a',80);
      a=Ler("x"+q,"Oi","");b=Ler("y"+q,"Oi","");
      Teste(!a.Mesmo(b),"alteração distante impede escrita");
      Teste(!Ler("x","Oi","","zOi").PosicaoValida,"raiz inconsistente");
      Teste(!Ler("x","Oi","",null,"zOi").PosicaoValida,"valor acessível inconsistente");
      Teste(Campo.SelecaoNormal(new string('x',5998)+"\r\n").Length==5999,"limite válido");
      bool bloqueado=false;
      try{Campo.SelecaoNormal(new string('x',5999)+"\r\n");}catch(TraduzError){bloqueado=true;}
      Teste(bloqueado,"limite antes de normalizar");
    }
  }
}
