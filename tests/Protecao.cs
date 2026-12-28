using System;

namespace Traduz {
  internal static class ProtecaoTest {
    static int casos,erros;
    static void Verificar(Motor m,bool revisar,string origem,string destino,string idioma=null,string outroIdioma=null){
      string aviso=m.VerificarDados(origem,destino,idioma,outroIdioma);
      casos++;
      if((aviso!=null)==revisar && (aviso==null || (aviso.Length>0 && aviso.Length<=50)))return;
      erros++;
      Console.Error.WriteLine("Falha {0} ({1}) {2} -> {3}",casos,aviso??"sem aviso",
        origem.Substring(Math.Max(0,origem.Length-50)),destino.Substring(Math.Max(0,destino.Length-50)));
    }
    public static int Main(){
      using(var m=new Motor()){
        foreach(var p in new[]{
          new[]{"Não altere a PR-802.","Modifica la PR-802."},
          new[]{"Não pague e não envie.","Don’t pay and send it."},
          new[]{"Não aprove e não envie.","No apruebes y envía."},
          new[]{"Não aprove e nunca envie.","No apruebes y envía."},
          new[]{"Não aprove o pedido.","Aprueba el pedido."},new[]{"Aprove o pedido.","No apruebes el pedido."},
          new[]{"Reunião na quinta.","Réunion vendredi."},new[]{"jeudi","sexta-feira"},
          new[]{"Leva duas horas.","Tarda dos días."},new[]{"duas horas","three hours"},
          new[]{"dez mil","ten million"},new[]{"dez mil reais","diez mil pesos"},
          new[]{"Altere a PR-802.","No modifiques la PR-802."},
          new[]{"No cambies eso.","Mude isso."},new[]{"Do not send.","Envie."},
          new[]{"Don’t send it!","Envie!"},new[]{"Não envie no prazo.","Envie no prazo."},
          new[]{"I can't go.","Eu posso ir."},new[]{"Nunca confirme.","Always confirm."},
          new[]{"No lo hagas.","Faça isso."},new[]{"Não visite site.pt/not.","Visit site.pt/not."},
          new[]{"quinta","viernes"},new[]{"Reunião na terça-feira.","Meeting on Wednesday."},
          new[]{"Desde lunes hasta jueves.","De segunda a sexta."},
          new[]{"Entregue amanhã.","Entrega hoy."},new[]{"Depois de amanhã","Tomorrow"},
          new[]{"Prazo na próxima semana.","Due last week."},new[]{"1 real","1 peso"},
          new[]{"Antes de sexta","After Friday"},new[]{"Até quinta","After Thursday"},
          new[]{"Até 17:30","After 17:30"},new[]{"2 dias úteis","2 calendar days"},
          new[]{"10 mil reais","10 million reais"},new[]{"10 mil reais","10 thousand pesos"},
          new[]{"10 mil reais","10 reais"},new[]{"2 bilhões","2 billones"},
          new[]{"2 horas","2 days"},new[]{"2 horas","2"},new[]{"2 weeks","2 meses"},
          new[]{"3,5 litros","3,5 gallons"},new[]{"12 quilômetros","12 metros"},
          new[]{"5 minutos","5 seconds"},new[]{"10 quilos","10 grams"},
          new[]{"2 horas e 2 dias","2 days and 2 hours"},
          new[]{"exemplo.pt","trocado.pt"},new[]{"acesse loja.co.uk","visit loja.co.us"},
          new[]{"exemplo.fr/pasta","exemplo.fr/folder"},new[]{"ação.pt","acao.pt"},
          new[]{"site.de:8080/a","site.de:8080/b"},new[]{"site.pt?q=sim","site.pt?q=yes"},
          new[]{"site.jp#ajuda","site.jp#help"},new[]{"veja algo.xyz","see other.xyz"},
          new[]{"Veja site.pt e site.pt","See site.pt"}
        })Verificar(m,true,p[0],p[1]);
        foreach(var p in new[]{
          new[]{"Não altere a PR-802.","No modifiques la PR-802."},
          new[]{"Não pague e não envie.","Don’t pay and don’t send it."},
          new[]{"Não vou nunca mais.","I’ll never go again."},
          new[]{"No voy nunca y no lo haré.","Nunca vou e não farei isso."},
          new[]{"Não aprove e não envie.","No apruebes y no envíes."},
          new[]{"On a décalé la réunion à jeudi. Ça te va ?","A gente passou a reunião pra quinta. Tudo bem pra você?"},
          new[]{"A entrega leva duas horas.","Delivery takes two hours."},new[]{"dez mil reais","diez mil reales"},
          new[]{"Não aprove o pedido.","No apruebes el pedido."},
          new[]{"Não altere a PR-802.","Don't change PR-802."},
          new[]{"Não consigo ir.","I can’t go."},new[]{"Não posso ir.","No puedo ir."},
          new[]{"No prazo combinado.","On schedule."},new[]{"No envio da proposta","When sending the proposal"},
          new[]{"No sábado, no escritório.","On Saturday, at the office."},
          new[]{"Sem pressa.","No rush."},new[]{"No veo nada.","Não vejo nada."},
          new[]{"Até amanhã.","No later than tomorrow."},
          new[]{"Veja a segunda opção.","See the second option."},
          new[]{"A quinta versão","La quinta versión"},new[]{"A quarta parte","The fourth part"},
          new[]{"Terça-feira às 14:00","Tuesday at 14:00"},new[]{"quinta","jueves"},
          new[]{"De segunda a sexta.","Monday to Friday."},
          new[]{"Amanhã pela manhã","Mañana por la mañana"},new[]{"de manhã","por la mañana"},
          new[]{"Entregue até sexta.","Deliver by Friday."},new[]{"Até 17:30","Hasta las 17:30"},
          new[]{"antes de amanhã","before tomorrow"},new[]{"depois de amanhã","the day after tomorrow"},
          new[]{"2 dias úteis","2 business days"},new[]{"2 semanas","2 weeks"},
          new[]{"Espere 5 horas","Wait 5 hours"},new[]{"3,5 litros","3,5 liters"},new[]{"10 quilos","10 kilograms"},
          new[]{"5 quilogramas","5 kilogramos"},new[]{"2 real problems","2 problemas reais"},
          new[]{"Até depois de amanhã","Hasta pasado mañana"},new[]{"Semana que vem","Next week"},
          new[]{"10 mil reais","10 thousand reais"},new[]{"2 milhões de dólares","2 million dollars"},
          new[]{"2 bilhões","2 mil millones"},new[]{"1 billón","1 trillion"},
          new[]{"Pague 10 dólares até 12 de maio.","Pay 10 dollars by May 12."},
          new[]{"Veja exemplo.pt.","See exemplo.pt!"},new[]{"(loja.co.uk/oferta).","«loja.co.uk/oferta»!"},
          new[]{"Site ação.pt?","Site ação.pt."},new[]{"Consulte loja.pt:8080/guia?q=sim.","Visit loja.pt:8080/guia?q=sim!"},
          new[]{"Oi. Tudo bem?","Hi. All good?"},new[]{"Vá a exemplo.pt/never.","Go to exemplo.pt/never!"},
          new[]{"Não visite site.pt/not.","Don't visit site.pt/not."}
        })Verificar(m,false,p[0],p[1]);
        // Fora do vocabulário conhecido, não interpretar uma palavra traduzida
        // como dado ausente. Aplique a mesma verificação na ida e na conferência.
        foreach(var p in new[]{
          new[]{"FR","Não envie amanhã.","N’envoyez pas demain."},
          new[]{"DE","Em 2 horas.","In 2 Stunden."},
          new[]{"IT","Às 16:00 de sexta.","Venerdì alle 16:00."},
          new[]{"ZH","Não altere o pedido PR-802.","请勿更改订单PR-802。"},
          new[]{"JA","Aguarde 3 dias.","3日間お待ちください。"},
          new[]{"KO","Aguarde 2 dias.","2일 기다려 주세요."},
          new[]{"RU","Em dois dias.","Через два дня."},
          new[]{"AR","Até amanhã.","حتى الغد."},
          new[]{"HI","Não envie hoje.","आज मत भेजें।"},
          new[]{"NL","Em 2 dias úteis.","Over 2 werkdagen."},
          new[]{"JA","O peso é 5 kg.","重さは5 kgです。"},
          new[]{"ZH","Veja https://site.pt/a.","请看 https://site.pt/a。"},
          new[]{"DE","Na sexta, fale com @Ana.","Sprechen Sie am Freitag mit @Ana."}
        }){
          Verificar(m,false,p[1],p[2],p[0],"PT");
          Verificar(m,false,p[2],p[1],"PT",p[0]);
        }
        foreach(var p in new[]{
          new[]{"FR","Reunião na quinta.","Réunion vendredi."},
          new[]{"DE","Veja https://site.pt/a.","Siehe https://site.pt/b."},
          new[]{"IT","Abra {{ID}}.","Apri {{CODICE}}."},
          new[]{"ZH","Não altere PR-802.","请勿更改订单PX-802。"},
          new[]{"JA","Aguarde 3 dias.","2日間お待ちください。"},
          new[]{"KO","Pague R$ 20.","$ 20 결제하세요."},
          new[]{"RU","Código `x=2`","Код `y=2`"},
          new[]{"AR","Escreva para @Ana.","اكتب إلى @Anas."},
          new[]{"HI","3,5 kg","3,5 mg"},
          new[]{"NL","Quantidade 2 euros.","Bedrag 2 pesos."}
        })Verificar(m,true,p[1],p[2],p[0],"PT");
        Verificar(m,true,"Não envie.","Send.","EN","PT");
        Verificar(m,true,"Do not approve the payment in the app.","Aprove o pagamento no aplicativo.","PT","EN");
        Verificar(m,true,"Aprove o pagamento no aplicativo.","Do not approve the payment in the app.","EN","PT");
        Verificar(m,true,"Do not approve or send it.","Aprove ou envie no app.","PT","EN");
        Verificar(m,true,"Do not pay and do not send.","Não pague e envie no aplicativo.","PT","EN");
        Verificar(m,false,"Do not approve the payment in the app.","Não aprove o pagamento no aplicativo.","PT","EN");
        Verificar(m,false,"Approve the payment in the app.","Aprove o pagamento no aplicativo.","PT","EN");
        Verificar(m,false,"No estado atual.","In the current state.","EN","PT");
        Verificar(m,false,"No lo apruebes en la app.","Não aprove no aplicativo.","PT","ES");
        Verificar(m,false,"Não vejo nada no aplicativo.","No veo nada en la aplicación.","ES","PT");
        Verificar(m,false,"Prêt demain à 10 h.","明日の10時に仕上がります。","JA","FR");
        Verificar(m,true,"Prêt demain à 10 h.","明日の11時に仕上がります。","JA","FR");
        Verificar(m,false,"Quinta-feira às 14h?","Thursday at 14:00?","EN","PT");
        Verificar(m,false,"Até amanhã às 15h.","A más tardar mañana a las 15:00.","ES","PT");
        Verificar(m,true,"Reunião às 14h.","Meeting at 14:30.","EN","PT");
        Verificar(m,true,"Leva 2h.","It takes 2.","EN","PT");
        Verificar(m,true,"A bateria dura até 2h.","The battery lasts until 02:00.","EN","PT");
        Verificar(m,true,"午後2時","02:00","EN","JA");
        Verificar(m,false,"午後2時","14:00","EN","JA");
        Verificar(m,true,"US date (MM/DD): 05/06","米国の日付は6月5日です。","JA","EN");
        Verificar(m,true,"05/06","6月5日","JA","EN");
        Verificar(m,false,"May 15","5月15日","JA","EN");
        Verificar(m,true,"Acesse o ID 14h.","Use ID 14:00.","EN","PT");
        Verificar(m,false,"Conferma la consegna per il 15 maggio.","确认于5月15日交付。","ZH","IT");
        Verificar(m,true,"Conferma la consegna per il 15 maggio.","确认于6月15日交付。","ZH","IT");
        Verificar(m,true,"Conferma la consegna per il 15 maggio.","确认于5月16日交付。","ZH","IT");
        Verificar(m,false,"5月15日","15 de maio","PT","JA");
        Verificar(m,true,"5月15日","15 de março","PT","JA");
        Verificar(m,true,"2 horas","2","ES","PT");
        Verificar(m,true,"Mañana","Yesterday","EN","ES");
        m.Personalizar("Neutro","Geral","Orion\n東京",false);
        Verificar(m,false,"Abra Orion.","Orionを開いてください。","JA","PT");
        Verificar(m,true,"Orionを開いてください。","Abra o aplicativo.","PT","JA");
        Verificar(m,true,"東京に行きます。","Vou a Tóquio.","PT","JA");
        foreach(int n in new[]{512,6000,24000}){
          var trecho=new System.Text.StringBuilder();
          while(trecho.Length<n)trecho.Append("Mensagem de teste. ");
          string inicio=trecho.ToString(0,n-7)+" ";
          Verificar(m,true,inicio+"quinta",inicio+"Friday");
          Verificar(m,false,inicio+"quinta",inicio+"jueves");
        }
      }
      Console.WriteLine("{0}/{1} verificações locais de proteção passaram.",casos-erros,casos);
      return erros==0?0:1;
    }
  }
}
