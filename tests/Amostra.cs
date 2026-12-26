using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Traduz {
  // Execução manual e opcional. Não faz parte da suíte offline nem usa preferências reais.
  internal static class Amostra {
    static readonly string[] trechos={
      "Oi, tudo bem? Como foi seu final de semana?",
      "Você consegue revisar a PR #482 até amanhã às 15h? Ainda não faça o deploy.",
      "¿Podemos aplazar la reunión hasta el viernes? No modifiques PR-802.",
      "Preciso confirmar com a equipe antes de prometer uma data.",
      "Could you review the backlog before the next sprint? No rush.",
      "Se a taxa ficar abaixo de 2,5%, avise @joana em #produto.",
      "A entrega só será liberada se os testes passarem.",
      "On a décalé la réunion à jeudi. Ça te va ?"
    };
    static readonly string[] destinos={"ES","ES","PT","EN","PT","ES","EN","PT"};
    public static int Main(string[] args){
      Console.OutputEncoding=new UTF8Encoding(false);
      if(args.Length!=1||(args[0]!="--catalogo"&&args[0]!="--autorizar-8"))return 2;
      try{
        if(!Conta.Conectada){Console.WriteLine("Sem sessão elegível.");return 3;}
        var catalogo=Motor.ListarModelos();
        bool ok=false;
        foreach(var item in catalogo){
          Console.WriteLine(item[1]+" "+item[3]);
          if(item[1]=="gpt-6.2-sol"&&Array.IndexOf(item[3].Split(','),"low")>=0)ok=true;
        }
        if(args[0]=="--catalogo")return 0;
        if(!ok){Console.WriteLine("Sol em esforço baixo indisponível. Nenhuma tradução enviada.");return 4;}
        string log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"amostra.tentativas");
        using(var controle=new FileStream(log,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var motor=new Motor()){
          motor.Configurar("ChatGPT","gpt-6.2-sol","low","Natural");
          motor.Prepare();
          int revisoes=0;
          for(int i=0;i<trechos.Length;i++){
            controle.WriteByte((byte)(i+1));controle.Flush(true);
            var tempo=Stopwatch.StartNew();
            var resposta=motor.Translate(trechos[i],CancellationToken.None,destinos[i]=="EN");
            Console.WriteLine("{0} | {1} | {2} ms | {3} | {4}",i+1,motor.IdiomaResultado,tempo.ElapsedMilliseconds,
              motor.Revisar?"revisar":"ok",resposta.Replace("\r"," ").Replace("\n"," "));
            if(destinos[i]!=motor.IdiomaResultado||motor.Revisar)revisoes++;
          }
          return revisoes==0?0:5;
        }
      }catch(TraduzError e){Console.WriteLine("Erro {0} · {1}",e.Status,e.Message);return 6;}
       catch(TimeoutException){Console.WriteLine("Tempo excedido.");return 7;}
       catch(IOException){Console.WriteLine("Confira se a amostra já foi iniciada.");return 8;}
       catch(Exception){Console.WriteLine("Falha de execução.");return 9;}
    }
  }
}
