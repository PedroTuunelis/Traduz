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
      "Podemos passar a reunião para quinta-feira às 14h?",
      "Preciso confirmar com a equipe antes de prometer uma data.",
      "Could you review the backlog before the next sprint? No rush.",
      "Se a taxa ficar abaixo de 2,5%, avise @joana em #produto.",
      "A entrega só será liberada se os testes passarem.",
      "Não altere a PR-802. Espere a aprovação do time.",
      "O orçamento é de 10 mil reais e o prazo é de 2 dias.",
      "Acesse exemplo.pt e confira se o pedido #145 foi aprovado.",
      "Consegue revisar o backlog antes da próxima sprint?",
      "O deploy leva 2 horas. Não altere a configuração durante esse período.",
      "A entrega está prevista para 15 de maio, mas ainda depende de aprovação.",
      "Olá, equipe!\n\nPodem verificar o status da API?",
      "¿Podemos aplazar la reunión hasta el viernes? No modifiques PR-802.",
      "On a décalé la réunion à jeudi. Ça te va ?"
    };
    static readonly string[] destinos={"ES","ES","ES","EN","PT","ES","EN","ES","ES","ES","ES","ES","ES","ES","PT","PT"};
    public static int Main(string[] args){
      Console.OutputEncoding=new UTF8Encoding(false);
      if(args.Length!=1||(args[0]!="--catalogo"&&args[0]!="--autorizar-8"&&args[0]!="--autorizar-16"))return 2;
      int quantidade=args[0]=="--autorizar-16"?16:8;
      try{
        if(!Conta.Conectada){Console.WriteLine("Sem sessão elegível.");return 3;}
        var catalogo=Motor.ListarModelos();
        bool ok=false;
        foreach(var item in catalogo){
          if(args[0]=="--catalogo")Console.WriteLine(item[1]+" "+item[3]);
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
          for(int i=0;i<quantidade;i++){
            controle.WriteByte((byte)(i+1));controle.Flush(true);
            var tempo=Stopwatch.StartNew();
            var resposta=motor.Translate(trechos[i],CancellationToken.None,destinos[i]=="EN");
            Console.WriteLine("{0} | {1} | {2} ms | {3} | {4} | primeiro {5} ms",i+1,motor.IdiomaResultado,tempo.ElapsedMilliseconds,
              motor.MotivoRevisao??"ok",resposta.Replace("\r","").Replace("\n"," / "),motor.FirstTextMs);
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
