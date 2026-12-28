using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Traduz {
  // Somente memória. O perfil invalida o conjunto inteiro ao mudar.
  internal sealed class Recentes {
    internal sealed class Item {
      internal readonly string Modo,Hora;
      internal Versoes Lista;
      internal readonly long Criado,Id;
      internal Item(string modo,Versoes lista,long agora,long id){
        Modo=modo;Lista=lista;Criado=agora;Id=id;Hora=DateTime.Now.ToString("HH:mm:ss");
      }
    }
    const long Prazo=300000;
    long proximo;
    readonly List<Item> dados=new List<Item>();
    readonly Func<long> agora;
    internal Recentes(Func<long> relogio=null){
      var cronometro=Stopwatch.StartNew();
      agora=relogio??(()=>cronometro.ElapsedMilliseconds);
    }
    internal void Expirar(){long t=agora();dados.RemoveAll(i=>t-i.Criado>=Prazo);}
    internal void Limpar(){dados.Clear();}
    internal Item[] Todos(){Expirar();return dados.ToArray();}
    internal Item[] Filtrar(string consulta){
      Expirar();string termo=(consulta??"").Trim();
      if(termo.Length==0)return dados.ToArray();
      return dados.FindAll(i=>i.Lista.Original.IndexOf(termo,StringComparison.OrdinalIgnoreCase)>=0||
        i.Lista.Textos.Exists(t=>t.IndexOf(termo,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
    }
    internal Item Buscar(string modo,string texto){
      Expirar();return dados.Find(i=>i.Modo==modo&&i.Lista.Original==texto);
    }
    internal void Guardar(string modo,Versoes lista){
      Expirar();
      if(lista==null||String.IsNullOrWhiteSpace(lista.Original)||String.IsNullOrWhiteSpace(lista.Idioma))return;
      var item=Buscar(modo,lista.Original);
      // Uma inserção incerta também pode ter usado um acerto anterior.
      if(lista.Aviso!=null||lista.InsercaoParcial){
        if(item!=null)dados.Remove(item);
        return;
      }
      if(item!=null){item.Lista=lista;return;} // Preserva a expiração original.
      dados.Insert(0,new Item(modo,lista,agora(),++proximo));
      if(dados.Count>6)dados.RemoveAt(6);
    }
  }

  // Durações e contadores agregados. Sem texto, título, credenciais, URL ou arquivo de log.
  internal sealed class Desempenho {
    readonly Queue<long> totais=new Queue<long>();
    readonly Queue<long> rede=new Queue<long>(),memoria=new Queue<long>();
    internal long Catalogo,PrimeiroTrecho;
    bool ultimoLocal;
    internal int Acertos,Falhas,Canceladas,Conexoes;
    internal long Leitura,Espera,Motor,Finalizacao;
    internal void Medir(long leitura,long envio,long resposta,long total,bool local,long catalogo=0,long primeiro=0){
      Leitura=leitura;Espera=envio-leitura;Motor=resposta-envio;Finalizacao=total-resposta;
      ultimoLocal=local;Catalogo=local?0:catalogo;PrimeiroTrecho=local?0:primeiro;
      var grupo=local?memoria:rede;
      grupo.Enqueue(total);if(grupo.Count>40)grupo.Dequeue();
      if(local)Acertos++;
      totais.Enqueue(total);
      if(totais.Count>40)totais.Dequeue();
    }
    internal long Percentil(double p){
      return Percentil(totais,p);
    }
    static long Percentil(Queue<long> grupo,double p){
      if(grupo.Count==0)return 0;
      var v=grupo.ToArray();Array.Sort(v);
      return v[Math.Max(0,(int)Math.Ceiling(p*v.Length)-1)];
    }
    static string Resumo(string nome,Queue<long> grupo){
      return UI.F("{0} ({1}) · mediana {2} ms · p95 {3} ms",nome,grupo.Count,Percentil(grupo,.5),Percentil(grupo,.95));
    }
    internal string[] Linhas(){
      var v=new List<string>();
      v.Add("Traduz "+Application.ProductVersion);
      if(totais.Count>0){
        v.Add(UI.T(ultimoLocal?"Última em memória · ms":"Última com ChatGPT · ms"));
        v.Add(UI.F("Seleção {0}  ·  Espera {1}",Leitura,Espera));
        if(!ultimoLocal)v.Add(UI.F("Catálogo {0}  ·  Primeiro texto {1}",Catalogo,PrimeiroTrecho));
        v.Add(UI.F("Resposta {0}  ·  Exibição {1}",Motor,Finalizacao));
        if(rede.Count!=0)v.Add(Resumo("ChatGPT",rede));
        if(memoria.Count!=0)v.Add(Resumo(UI.T("Reuso"),memoria));
        v.Add(UI.F("Reutilizações na sessão {0}",Acertos));
      }else v.Add(UI.T("Sem traduções nesta sessão"));
      v.Add(UI.F("Falhas {0}  ·  Canceladas {1}",Falhas,Canceladas));
      v.Add(UI.F("Reconexões {0}",Conexoes));
      using(var processo=Process.GetCurrentProcess())
        v.Add(UI.F("Aplicativo {0} MiB",processo.WorkingSet64/1048576));
      return v.ToArray();
    }
  }

  internal static class Inicializacao {
    const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
    internal static bool Ativa(){
#if FLUXO
      return false;
#else
      try{
        using(var chave=Registry.CurrentUser.OpenSubKey(Run,false)){
          if(chave==null)return false;
          var item=chave.GetValue("Tuunelis.Traduz",null,RegistryValueOptions.DoNotExpandEnvironmentNames);
          return item!=null&&Permitido(item,Linha(Application.ExecutablePath))&&
            chave.GetValueKind("Tuunelis.Traduz")==RegistryValueKind.String;
        }
      }catch(Exception){return false;}
#endif
    }
    internal static string Linha(string caminho){
      return "\""+caminho+"\" --iniciar";
    }
    internal static bool Permitido(object atual,string linha){
      return atual==null||String.Equals(atual as string,linha,StringComparison.OrdinalIgnoreCase);
    }
    internal static string Alterar(bool iniciar){
#if FLUXO
      return null; // teste isolado, sem acesso ao Registro
#else
      string valor=Linha(Application.ExecutablePath);
      if(iniciar&&valor.Length>260)return "Caminho longo demais para o início com o Windows.";
      try{
        using(var chave=Registry.CurrentUser.CreateSubKey(Run)){
          const string nome="Tuunelis.Traduz";
          object anterior=chave.GetValue(nome,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
          if(!Permitido(anterior,valor)||anterior!=null&&chave.GetValueKind(nome)!=RegistryValueKind.String)
            return "O início com o Windows já pertence a outra instalação.";
          if(iniciar)chave.SetValue(nome,valor,RegistryValueKind.String);
          else if(anterior!=null)chave.DeleteValue(nome,false);
        }
        return null;
      }catch(Exception){return "O Windows não permitiu alterar o início automático.";}
#endif
    }
  }
}
