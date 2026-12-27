#if FLUXO || MOTOR_TEST
using System;
using System.Threading;
using System.Collections.Generic;

namespace Traduz {
  internal static class Conta {
    internal static string Ativa="teste-local";
    internal static string Rotulo{get{return Ativa==null?"Sem conexão":"Conta de demonstração";}}
    internal static bool Consultar(out string ativa){ativa=Ativa;return ativa!=null;}
    internal static bool Conectada{get{return Ativa!=null;}}
    internal static Action AguardarToken {get;set;}
    internal static string Token(CancellationToken t,string esperada){
      t.ThrowIfCancellationRequested();
      var espera=AguardarToken;
      if(espera!=null)espera();
      if(!Conectada)throw new TraduzError("Conta desconectada.");
      if(esperada!=Ativa)throw new TraduzError("A conta mudou.");
      return "simulacao-local";
    }
    internal static Dictionary<string,string> Listar(){
      if(Ativa==null)return new Dictionary<string,string>();
      return new Dictionary<string,string>{{"teste-local","Conta de demonstração"},{"segunda","Outra conta"}};
    }
    internal static bool CancelarLogin {get;set;}
    internal static void Entrar(string id,CancellationToken t){
      t.ThrowIfCancellationRequested();
      if(CancelarLogin)throw new OperationCanceledException();
      Ativa=id??"teste-local";
    }
    internal static void Sair(CancellationToken t){t.ThrowIfCancellationRequested();Ativa=null;}
  }
}
#endif
