using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Traduz {
  // Execução manual e opcional. Não faz parte da suíte offline nem usa preferências reais.
  internal static class Amostra {
    // Idioma principal, destino da bandeja, origem esperada, texto fictício.
    static readonly string[][] casos={
      new[]{"PT","ES","PT","Oi, tudo bem? Como foi seu final de semana?"},
      new[]{"PT","ES","PT","Você consegue revisar a PR #482 até amanhã às 15h? Ainda não faça o deploy."},
      new[]{"PT","EN","PT","Podemos passar a reunião para quinta-feira às 14h?"},
      new[]{"PT","DE","EN","Do not approve the payment in the app."},
      new[]{"PT","EN","ES","¿Podemos aplazar la reunión hasta el viernes? No modifiques PR-802."},
      new[]{"PT","ES","PT","Se a taxa ficar abaixo de 2,5%, avise @joana em #produto."},
      new[]{"PT","EN","PT","Olá, equipe!\n\nPodem verificar o status da API?"},
      new[]{"PT","DE","FR","On a décalé la réunion à jeudi. Ça te va ?"},
      new[]{"FR","JA","FR","Le document sera prêt demain à 10 h."},
      new[]{"JA","EN","DE","Der Zug kommt um 14:30 Uhr an."},
      new[]{"NL","DE","NL","Kun je de nieuwe versie vandaag nog nakijken?"},
      new[]{"IT","ZH","IT","Conferma la consegna per il 15 maggio."},
      new[]{"KO","AR","KO","회의는 내일 오후 3시에 시작합니다."},
      new[]{"AR","HI","AR","هل يمكنك إرسال الملف غدًا؟"},
      new[]{"HI","RU","HI","कृपया इस संदेश का उत्तर न दें।"},
      new[]{"NL","ES","PL","Czy możemy przełożyć spotkanie na jutro?"}
    };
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
            var caso=casos[i];
            string destino=caso[2]==caso[0]?caso[1]:caso[0];
            var resposta=motor.Translate(caso[3],CancellationToken.None,caso[0],caso[1]);
            Console.WriteLine("{0} | {1} | {2} ms | {3} | {4} | primeiro {5} ms",i+1,motor.IdiomaOrigem+">"+motor.IdiomaResultado,tempo.ElapsedMilliseconds,
              motor.MotivoRevisao??"ok",resposta.Replace("\r","").Replace("\n"," / "),motor.FirstTextMs);
            if(caso[2]!=motor.IdiomaOrigem||destino!=motor.IdiomaResultado||motor.Revisar)revisoes++;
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
