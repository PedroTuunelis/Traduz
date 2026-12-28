using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Traduz {
  internal sealed partial class Selecao {
    internal static async Task VerificarRecibo(){
      PrepararCampo("Oi");
      var pedido=new Selecao();
      await pedido.CapturarAutomatico();
      await pedido.ValidarParaEnvio();
      await pedido.Exchange("Hola");
      var recibo=pedido.Comprovante("Hola");
      Exigir(recibo!=null&&recibo.Original=="Oi"&&pedido.Comprovante("Outro")==null,"recibo só para a tradução confirmada");
      foreach(string tipo in new[]{"outra posição","campo diferente","digitou","nova conversa","outro texto","leitura","mesmo campo"}){
        PrepararCampo("Hola");
        if(tipo=="outra posição"){f.Inicio=1;f.Valor=" Hola";}
        if(tipo=="campo diferente")f.Id="outro";
        if(tipo=="digitou")f.Valor="Hola!";
        if(tipo=="nova conversa")titulo="outro";
        if(tipo=="outro texto")f.Valor=f.Trecho="Adiós";
        if(tipo=="leitura")f.Editavel=false;
        var voltar=new Selecao();
        await voltar.CapturarAutomatico(true);
        if(recibo.Confere(voltar))await voltar.Exchange(recibo.Original);
        Exigir(tipo=="mesmo campo"?voltar.Confirmado&&f.Valor=="Oi"&&pasteCount==1:pasteCount==0,"desfazer · "+tipo);
      }
      foreach(bool separavel in new[]{false,true}){
        string enviada=separavel?"Hola\u00a0amigo":"Hola amigo";
        string gravada=separavel?"Hola amigo":"Hola\u00a0amigo";
        string antes=new string('x',8187)+" ",depois=" !";
        PrepararCampo("Oi");f.Inicio=antes.Length;f.Valor=antes+"Oi"+depois;
        var troca=new Selecao();
        await troca.CapturarAutomatico();await troca.ValidarParaEnvio();
        Campo.SimularDepois=()=>new Campo{Id=f.Id,Valor=antes+gravada+depois,ValorAlternativo=f.Valor+"\n"};
        await troca.Exchange(enviada);
        var ultimo=troca.Comprovante(enviada);
        Exigir(ultimo!=null&&troca.Confirmado&&pasteCount==1,"recibo da grafia observada, com espaço comum "+separavel);
        foreach(string caso in new[]{"antes","depois","trecho","edição tardia","restaurar"}){
          PrepararCampo(caso=="trecho"?enviada:gravada);
          f.Inicio=antes.Length;
          f.Valor=(caso=="antes"?antes.Replace(' ','\u00a0'):antes)+f.Trecho+(caso=="depois"?"\u00a0!":depois);
          if(caso=="restaurar")Exigir(await new Selecao().CapturarAutomatico(),"limite normal mantido após expansão");
          var volta=new Selecao();
          await volta.CapturarAutomatico(true);
          bool confere=ultimo.Confere(volta);
          if(caso=="edição tardia")f.Valor+="?";
          var intacto=f.Valor;
          if(confere)try{await volta.Exchange(ultimo.Original);}catch(TraduzError){if(caso!="edição tardia")throw;}
          Exigir(caso=="restaurar"?volta.Confirmado&&f.Valor==antes+"Oi"+depois&&pasteCount==1:
            confere==(caso=="edição tardia")&&pasteCount==0&&f.Valor==intacto,"desfazer no limite · "+caso);
        }
      }
      PrepararCampo("Oi");f.Valor="Oi !";
      var externa=new Selecao();await externa.CapturarAutomatico();
      Campo.SimularDepois=()=>new Campo{Id=f.Id,Valor="Hola\u00a0!"};
      await externa.Exchange("Hola");
      Exigir(!externa.Confirmado&&externa.Comprovante("Hola")==null,"normalização fora do trecho impede confirmação e recibo");
    }
  }
  internal static class TesteRecursos {
    static void Ok(bool teste,string nome){if(!teste)throw new Exception(nome);Console.WriteLine("OK "+nome);}
    static Versoes Criar(string texto){return new Versoes(texto,"Hola","ES");}
    static void Testar(){
      long agora=0;var dados=new Recentes(()=>agora);
      dados.Guardar("pt-es",Criar("Oi"));
      Ok(dados.Buscar("pt-en","Oi")==null&&dados.Buscar("pt-es","oi")==null&&dados.Buscar("es","Oi")==null,"cache exato por destino, caixa e comando");
      agora=299999;dados.Guardar("pt-es",Criar("Oi"));
      Ok(dados.Todos().Length==1,"repetição sem duplicar");
      agora=300000;Ok(dados.Buscar("pt-es","Oi")==null,"prazo não prolongado ao reutilizar");
      dados.Guardar("es",new Versoes("10","100","ES"){Aviso="Confira"});
      Ok(dados.Todos().Length==0,"não guardar divergência");
      dados.Guardar("pt-es",Criar("Oi"));dados.Guardar("pt-es",Criar("Outra"));dados.Guardar("pt-en",Criar("Oi"));
      dados.Guardar("pt-es",new Versoes("Oi","Hola","ES"){Aviso="Inserção não confirmada."});
      Ok(dados.Buscar("pt-es","Oi")==null&&dados.Buscar("pt-es","Outra")!=null&&
        dados.Buscar("pt-en","Oi")!=null,"aviso descarta só o acerto correspondente");
      dados.Guardar("pt-es",new Versoes("Outra","Otra","ES"){InsercaoParcial=true});
      Ok(dados.Buscar("pt-es","Outra")==null&&dados.Todos().Length==1,"inserção parcial não pode ser reutilizada");
      dados.Limpar();
      for(int i=0;i<10;i++)dados.Guardar("es",Criar(i.ToString()));
      Ok(dados.Todos()[0].Id!=dados.Todos()[1].Id,"resultados no mesmo instante têm identificadores distintos");
      Ok(dados.Todos().Length==6&&dados.Buscar("es","3")==null&&dados.Todos()[0].Lista.Original=="9","seis itens, mais recente primeiro");
      dados.Limpar();Ok(dados.Todos().Length==0,"limpeza imediata");
      var v=Criar("Oi");v.Aviso="uma";v.Adicionar("Informal","Buenas");
      Ok(v.Aviso==null&&v.Escolher("Inicial")&&v.Aviso=="uma","aviso específico da versão");
      var m=new Desempenho();
      for(int i=1;i<=40;i++)m.Medir(1,1,1,i,i%2==0);
      Ok(m.Percentil(.95)==38&&m.Percentil(.5)==20&&m.Acertos==20,"percentis e contagem de reutilização");
      var tempo=new Desempenho();
      tempo.Medir(3,8,966,1000,false,54,444);
      Ok(String.Join(" ",tempo.Linhas()).Contains("Catálogo 54  ·  Primeiro texto 444")&&tempo.Espera==5&&tempo.Finalizacao==34,"catálogo e início da resposta no diagnóstico");
      tempo.Medir(1,1,2,3,true);
      var resumo=String.Join(" ",tempo.Linhas());
      Ok(resumo.Contains("Reuso (1) · mediana 3 ms")&&resumo.Contains("ChatGPT (1) · mediana 1000 ms")&&
        !resumo.Contains("Primeiro texto"),"tempos de rede sem misturar acertos em memória");
      var caminho=Inicializacao.Linha(@"C:\Aplicativos pessoais\Traduz.exe");
      Ok(caminho=="\"C:\\Aplicativos pessoais\\Traduz.exe\" --iniciar"&&Inicializacao.Permitido(caminho,caminho)&&
        Inicializacao.Permitido(null,caminho)&&!Inicializacao.Permitido("outra instalação",caminho),"login limitado a esta cópia");
      var perfil=new Perfil(regiao:"Argentina",contexto:"Tecnologia e produto",glossario:"PIB\nMeu Produto",discreto:true,formalidade:true,historico:true,iniciar:true);
      if(System.IO.File.Exists(Perfil.Caminho))throw new Exception("Existe perfil de teste");
      try{
        Ok(perfil.Valido&&perfil.Salvar(Perfil.Caminho),"salvar novas opções");
        string salvo=System.IO.File.ReadAllText(Perfil.Caminho);
        Ok(salvo.Contains("|11011|"),"preferência sem atalhos adicionais");
        System.IO.File.WriteAllText(Perfil.Caminho,salvo.Replace("|11011|","|11111|"));
        var lido=Perfil.Ler(Perfil.Caminho);
        Ok(lido.Valido&&lido.Iniciar&&lido.Historico&&lido.Discreto&&lido.Formalidade&&
            lido.Regiao==perfil.Regiao&&lido.Contexto==perfil.Contexto&&lido.Glossario==perfil.Glossario,"perfil completo restaurado");
      }finally{System.IO.File.Delete(Perfil.Caminho);}
      var ids=new HashSet<int>();
      using(var hot=new Atalho()){
        hot.RegisterHotKey=(h,id,mod,vk)=>mod==0x4000&&vk==45&&ids.Add(id);
        hot.UnregisterHotKey=(h,id)=>ids.Remove(id);
        Ok(hot.Register()&&hot.Register()&&ids.Count==1&&hot.Registered,"somente Insert registrado");
        hot.Pause();Ok(ids.Count==0&&!hot.Registered,"pausa libera todas as teclas");
      }
    }
    public static int Main(){
      Selecao.VerificarRecibo().GetAwaiter().GetResult();
      return Isolado.Run(Testar);
    }
  }
}
