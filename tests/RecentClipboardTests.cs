#if COPIA_TEST
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Traduz {
  internal static class CopiaRecenteTest {
    public static void Main(){CopiaRecente.Testar();}
  }

  // Substitui toda a fronteira nativa. Os únicos ponteiros são de memória
  // local do teste. Nenhuma janela ou área de transferência real é usada.
  internal sealed partial class CopiaRecente {
    const int Alvo=102;
    static readonly IntPtr Janela=new IntPtr(222);
    static readonly IntPtr Editor=new IntPtr(Alvo),Filho=new IntPtr(103),Auxiliar=new IntPtr(104);
    static readonly IntPtr Outra=new IntPtr(105),AuxiliarExterna=new IntPtr(106);
    static IntPtr GetAncestor(IntPtr janela,uint tipo){
      if(tipo==3)return janela==AuxiliarExterna?Outra:janela;
      Verificar(tipo==2,"consulta à raiz");return janela==Filho?Editor:janela;
    }
    static bool IsWindowVisible(IntPtr janela){return janela!=Auxiliar&&janela!=AuxiliarExterna;}
    static readonly Dictionary<IntPtr,uint> blocos=new Dictionary<IntPtr,uint>();
    static readonly List<string> nomes=new List<string>();
    static readonly List<uint> formatos=new List<uint>();
    static uint seq=100;
    static IntPtr dono,abertaPor,dados;
    static int processo,leituras,limpezas,erro;
    static bool aberta,ocupada,falhaMemoria,falhaFormatos,naoLer;
    static Action aoLer,aoRestaurar;
    static string Processo(int id){return id==99?"KeePassXC":id>0?"Editor":null;}
    static uint GetWindowThreadProcessId(IntPtr janela,out int id){
      id=janela==dono?processo:0;return id==0?0u:1u;
    }
    static IntPtr GetClipboardOwner(){return dono;}
    static uint GetClipboardSequenceNumber(){return seq;}
    static bool OpenClipboard(IntPtr janela){
      if(ocupada||aberta)return false;
      if(janela==Janela&&aoRestaurar!=null)aoRestaurar();
      aberta=true;abertaPor=janela;return true;
    }
    static bool CloseClipboard(){Verificar(aberta,"fechamento");aberta=false;return true;}
    static int Erro(){return erro;}
    static void DefinirErro(uint codigo){erro=(int)codigo;}
    static uint EnumClipboardFormats(uint anterior){
      Verificar(aberta,"enumeração");
      if(falhaFormatos)erro=5;
      int i=anterior==0?0:formatos.IndexOf(anterior)+1;
      return erro==0&&i<formatos.Count?formatos[i]:0;
    }
    static uint RegisterClipboardFormat(string nome){
      if(!nomes.Contains(nome))nomes.Add(nome);
      return 0xc000u+(uint)nomes.IndexOf(nome);
    }
    static int GetClipboardFormatName(uint f,StringBuilder nome,int capacidade){
      nome.Append(nomes[(int)f-0xc000]);return nome.Length;
    }
    static IntPtr GetClipboardData(uint f){
      Verificar(aberta&&f==Unicode&&!naoLer&&formatos.Contains(f),"leitura indevida");
      leituras++;
      if(aoLer!=null)aoLer();
      return dados;
    }
    static IntPtr GlobalAlloc(uint flags,UIntPtr tamanho){
      if(falhaMemoria)return IntPtr.Zero;
      uint n=tamanho.ToUInt32();
      IntPtr p=Marshal.AllocHGlobal((int)n);
      Marshal.Copy(new byte[n],0,p,(int)n);blocos.Add(p,n);return p;
    }
    static IntPtr GlobalFree(IntPtr p){
      Verificar(blocos.Remove(p),"liberação duplicada");Marshal.FreeHGlobal(p);return IntPtr.Zero;
    }
    static UIntPtr GlobalSize(IntPtr p){return new UIntPtr(blocos[p]);}
    static IntPtr GlobalLock(IntPtr p){return p;}
    static bool GlobalUnlock(IntPtr p){return false;}
    static IntPtr CreateWindowEx(int ex,string classe,string nome,int estilo,int x,int y,int w,int h,
        IntPtr pai,IntPtr menu,IntPtr modulo,IntPtr param){
      Verificar(pai==new IntPtr(-3),"somente mensagens");return Janela;
    }
    static bool DestroyWindow(IntPtr janela){if(dono==janela)dono=IntPtr.Zero;return true;}
    static bool EmptyClipboard(){
      Verificar(aberta&&abertaPor==Janela,"abertura para restaurar");
      limpezas++;Remover();dono=Janela;seq++;return true;
    }
    static IntPtr SetClipboardData(uint f,IntPtr p){
      Verificar(aberta&&dono==Janela&&p!=IntPtr.Zero,"proprietário");
      if(f==Unicode){
        Verificar(formatos.Contains(RegisterClipboardFormat(Excluir)),"restauração sem exclusão");
        dados=p;
      }else{
        Verificar(f==RegisterClipboardFormat(Excluir),"formato inesperado");
        GlobalFree(p);
      }
      formatos.Add(f);seq++;return p;
    }
    static void Remover(){
      if(dados!=IntPtr.Zero)dados=GlobalFree(dados);
      formatos.Clear();
    }
    static void Colocar(string texto,int id=Alvo,params uint[] extras){
      Verificar(!aberta,"alteração concorrente com área aberta");
      Remover();seq++;processo=id;dono=new IntPtr(id);formatos.AddRange(extras);
      if(texto!=null){
        formatos.Add(Unicode);
        dados=GlobalAlloc(0x42,new UIntPtr((uint)(texto.Length+1)*2));
        Marshal.Copy(texto.ToCharArray(),0,dados,texto.Length);
      }
    }
    static string Atual(){return dados==IntPtr.Zero?null:Marshal.PtrToStringUni(dados);}
    static void Verificar(bool ok,string nome){if(!ok)throw new Exception(nome);}
    static void Exigir(bool ok,string nome){
      Verificar(ok&&!aberta&&blocos.Count==(dados==IntPtr.Zero?0:1),nome);Console.WriteLine("OK "+nome);
    }
    static CopiaRecente Iniciar(){
      var c=Preparar(Alvo,Editor);
      Verificar(c!=null&&!c.Conferir()&&!c.Mudou&&c.Pronta()&&c.Ler()==null,"preparação");
      return c;
    }
    static void Bloqueios(){
      Colocar("antes");
      ocupada=true;Exigir(Preparar(Alvo,Editor)==null,"área ocupada");ocupada=false;
      falhaFormatos=true;Exigir(Preparar(Alvo,Editor)==null,"enumeração incompleta");falhaFormatos=false;
      using(var c=Preparar(Alvo,Editor))Exigir(c!=null&&c.Pronta(),"erro residual do Win32 descartado");
      naoLer=true;
      Exigir(Preparar(99,Editor)==null&&Preparar(0,Editor)==null&&Preparar(Alvo,IntPtr.Zero)==null,"gerenciador de senhas ou PID inválido");
      Colocar("confidencial",99);Exigir(Preparar(Alvo,Editor)==null,"proprietário protegido");
      Colocar("texto",11,15);Exigir(Preparar(Alvo,Editor)==null,"arquivo com texto");
      Colocar(null,11,8);Exigir(Preparar(Alvo,Editor)==null,"imagem sem texto");
      Colocar(null,11,RegisterClipboardFormat("HTML Format"));Exigir(Preparar(Alvo,Editor)==null,"HTML sem Unicode");
      naoLer=false;
      foreach(string marca in new[]{Excluir,"CanUploadToCloudClipboard","CanIncludeInClipboardHistory",
          "Clipboard Viewer Ignore","application/x-keepassxc","Bitwarden","1Password"}){
        uint f=RegisterClipboardFormat(marca);
        Colocar("antes",11,f);naoLer=true;
        Verificar(Preparar(Alvo,Editor)==null,"marca anterior");
        naoLer=false;Colocar(null,0);
        using(var c=Iniciar()){
          Colocar("nova",Alvo,f);naoLer=true;
          Exigir(c.Ler()==null&&!c.Conferir(),"privacidade antes e depois, "+marca);
          naoLer=false;
        }
      }
    }
    static void Restauracao(){
      foreach(string formato in new[]{"HTML Format","Rich Text Format","Rich Text Format Without Objects",
          "WebKit Smart Paste Format","Chromium internal source URL","text/plain","text/html",null}){
        Colocar("Olá\r\n👋",11,1,7,16);
        if(formato!=null)formatos.Add(RegisterClipboardFormat(formato));
        var c=Iniciar();
        var velha=c.anterior;
        string novaCopia=new string('a',5998)+"👋";
        Colocar(novaCopia);
        ocupada=true;Verificar(c.Mudou&&c.Ler()==null,"ocupada ao ler");ocupada=false;
        Verificar(c.Ler()==novaCopia&&c.Ler()==null,"texto no limite e leitura única");
        var lida=c.nova;
        formatos.Add(RegisterClipboardFormat("HTML Format"));
        Verificar(c.Conferir(true),"representação extra com sequência estável");
        c.Dispose();c.Dispose();
        Exigir(Atual()=="Olá\r\n👋"&&!c.Conferir()&&Array.TrueForAll(velha,x=>x==0)&&
          Array.TrueForAll(lida,x=>x==0),"restauração e limpeza "+(formato??"simples"));
        using(var outra=Iniciar())Verificar(outra.anterior!=null,"próxima tentativa após restaurar");
      }
      Colocar(null,0);
      using(var c=Iniciar()){Colocar("x");Verificar(c.Ler()=="x"&&c.Conferir(true),"limite inferior");}
      Exigir(formatos.Count==0,"restauração de área vazia");
      Colocar("texto",11,RegisterClipboardFormat("HTML Format"),RegisterClipboardFormat("WebKit Smart Paste Format"),
        RegisterClipboardFormat("Chromium internal source URL"));
      using(var c=Iniciar()){
        Colocar("trecho",Alvo,RegisterClipboardFormat("HTML Format"));
        Verificar(c.Ler()=="trecho"&&c.Conferir(true),"seleção com formatação do Chromium");
      }
      Exigir(Atual()=="texto","texto anterior recuperado com marcas redundantes do Chromium");
      foreach(string formato in new[]{"formato desconhecido","Chromium Web Custom MIME Data Format","Web Custom Format Map"}){
        Colocar("texto rico",11,RegisterClipboardFormat(formato));
        int antes=leituras;
        using(var c=Preparar(Alvo,Editor)){
          Verificar(c!=null&&!c.PodeRestaurar&&!c.Pronta()&&leituras==antes,"não ler formato opaco");
        }
        Exigir(Atual()=="texto rico","bloqueia antes de copiar sobre "+formato);
      }
      foreach(string invalido in new[]{new string('x',6001),"a\u0001","\ud812"}){
        Colocar(invalido,11);
        using(var c=Preparar(Alvo,Editor))Verificar(c!=null&&!c.PodeRestaurar&&!c.Pronta(),"cópia anterior irrecuperável");
        Exigir(Atual()==invalido,"preserva cópia irrecuperável de tamanho "+invalido.Length);
      }
    }
    static void Concorrencia(){
      foreach(string caso in new[]{"outra janela","auxiliar externa","filho","auxiliar","sem corroboração","não conferida"}){
        Colocar("antes",11);int antes=limpezas;
        bool mesma=caso=="filho"||caso=="auxiliar";
        using(var c=Iniciar()){
          Colocar("nova");
          if(caso=="outra janela"||caso=="auxiliar externa"){
            dono=caso=="outra janela"?Outra:AuxiliarExterna;naoLer=true;
            try{Verificar(c.Ler()==null&&!c.Conferir(true),"não ler outra janela do mesmo PID");}
            finally{naoLer=false;}
          }else{
            if(caso=="filho")dono=Filho;
            if(caso=="auxiliar")dono=Auxiliar;
            Verificar(c.Ler()=="nova","leitura do editor");
            if(caso!="não conferida")Verificar(c.Conferir(mesma),"cópia estável");
          }
        }
        Exigir(limpezas==antes+(mesma?1:0)&&Atual()==(mesma?"antes":"nova"),"mesmo PID · "+caso);
      }
      Colocar("antes",11);
      using(var c=Preparar(Alvo,Editor)){
        Colocar("concorrente");Exigir(!c.Pronta()&&c.Ler()==null,"mudança antes de Ctrl+C");
      }
      using(var c=Iniciar()){
        Colocar("outro",12);naoLer=true;
        Exigir(c.Ler()==null,"outro processo");naoLer=false;
        Colocar("tarde");Exigir(c.Ler()==null,"não aceitar segunda alteração");
      }
      using(var c=Iniciar()){
        Colocar("mudou");aoLer=()=>seq++;
        Exigir(c.Ler()==null,"mudança durante a leitura");aoLer=null;
      }
      foreach(string caso in new[]{"sequência","janela","PID","conteúdo","privacidade","ao abrir","ocupada","memória"}){
        Colocar("antes",11);
        int antes=limpezas;
        using(var c=Iniciar()){
          Colocar("trecho");Verificar(c.Ler()=="trecho"&&c.Conferir(true),"leitura estável");
          switch(caso){
            case "sequência":Colocar("trecho");break;
            case "janela":dono=new IntPtr(88);break;
            case "PID":processo=88;break;
            case "conteúdo":Marshal.WriteInt16(dados,'z');break;
            case "privacidade":formatos.Add(RegisterClipboardFormat(Excluir));break;
            case "ao abrir":aoRestaurar=()=>Colocar("outra");break;
            case "ocupada":ocupada=true;break;
            case "memória":falhaMemoria=true;break;
          }
          if(caso!="ao abrir"&&caso!="memória")Verificar(!c.Conferir(),"mudança na conferência");
        }
        aoRestaurar=null;falhaMemoria=ocupada=false;
        Exigir(antes==limpezas&&Atual()!="antes","não sobrescrever, "+caso);
      }
    }
    static void Limites(){
      foreach(string s in new[]{""," \n","\ud812","\udc00","a\u0001",new string('x',6001),null}){
        Colocar(null,0);
        using(var c=Iniciar()){
          Colocar(s);
          Exigir(c.Ler()==null&&!c.Conferir(),"rejeita texto inválido, tamanho "+(s==null?-1:s.Length));
        }
      }
      Colocar(null,0);
      using(var c=Iniciar()){
        Colocar("a");Marshal.WriteInt16(dados,2,'x');
        Exigir(c.Ler()==null,"sem terminador no bloco");
      }
    }
    internal static void Testar(){
      try{
        Bloqueios();Restauracao();Concorrencia();Limites();
        uint versao;
        int antes=limpezas;
        Colocar("Festa às 18h 🎉");
        Exigir(Previa(out versao)=="Festa às 18h 🎉"&&Atual(versao)&&Atual()=="Festa às 18h 🎉","atalho de cópia somente leitura");
        Colocar("troca após a prévia");Exigir(!Atual(versao),"alteração da cópia antes da confirmação");
        Colocar("campo protegido",99);Exigir(Previa(out versao)==null,"sem prévia para gerenciador de senhas");
        Colocar("privado",Alvo,RegisterClipboardFormat(Excluir));
        Exigir(Previa(out versao)==null&&antes==limpezas,"marca de privacidade respeitada sem esvaziar");
      }
      finally{Remover();}
      Exigir(blocos.Count==0,"nenhum bloco local pendente");
    }
  }
}
#endif
