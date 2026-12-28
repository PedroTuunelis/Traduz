using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
namespace Traduz {
 internal static class TesteMenu {
   static int n;
   static void OK(bool b,string caso){if(!b)throw new Exception(caso);Console.WriteLine("OK "+(++n)+" "+caso);}
   static void Pump(){var sw=Stopwatch.StartNew();do{Application.DoEvents();Thread.Sleep(4);}while(sw.ElapsedMilliseconds<80);}
   static void Click(Bandeja b,MouseButtons btn,Point p){b.Pressionar(btn);b.Soltar(btn,p);Pump();}
   static Button Botao(Leitura ler,string nome){
     foreach(Control c in ler.Controls)
       if(c is Button&&c.Visible&&c.Text==nome&&ler.ClientRectangle.Contains(c.Bounds))return (Button)c;
     throw new Exception("Botão ausente ou cortado: "+nome);
   }
   static bool SimbolosDistintos(){
     // A forma precisa comunicar o resultado mesmo sem diferenciar as cores.
     // Conta também os pixels visíveis para que um ícone em branco não passe.
     foreach(bool claro in new[]{true,false})foreach(float z in new[]{1f,1.25f,1.5f,2f}){
       var tema=new Visual.Theme(claro);
       var size=Aviso.Measure(z,"Traduzido",true,(int)(425*z));
       using(var confirmado=new Bitmap(size.Width,size.Height))
       using(var neutro=new Bitmap(size.Width,size.Height))
       using(var igual=new Bitmap(size.Width,size.Height)){
         using(var g=Graphics.FromImage(confirmado))Aviso.Draw(g,size,z,tema,4,"Traduzido","1,25 s",0);
         using(var g=Graphics.FromImage(neutro))Aviso.Draw(g,size,z,tema,4,"Versões","1,25 s",0);
         using(var g=Graphics.FromImage(igual))Aviso.Draw(g,size,z,tema,4,"Sem alteração","1,25 s",0);
         int check=0,lista=0,sem=0,divergem=0,diferem=0;
         for(int y=(int)(25*z);y<=47*z;y++)for(int x=(int)(19*z);x<=41*z;x++){
           bool sucesso=Visivel(confirmado,x,y,tema.screen);
           bool versoes=Visivel(neutro,x,y,tema.screen);
           bool manteve=Visivel(igual,x,y,tema.screen);
           if(sucesso)check++;
           if(versoes)lista++;
           if(manteve)sem++;
           if(sucesso!=versoes)divergem++;
           if(sucesso!=manteve)diferem++;
         }
         if(Math.Min(Math.Min(check,lista),Math.Min(sem,Math.Min(divergem,diferem)))<12*z*z)return false;
       }
     }
     return true;
   }
   static bool Visivel(Bitmap tela,int x,int y,Color fundo){
     return Math.Abs(tela.GetPixel(x,y).GetBrightness()-fundo.GetBrightness())>.28f;
   }
   sealed class Lista:MenuTraduz{
     public void Escape(){var msg=Message.Create(Handle,0x100,(IntPtr)27,IntPtr.Zero);ProcessCmdKey(ref msg,Keys.Escape);}
   }
   [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
   static IntPtr Centro(Rectangle b){return (IntPtr)((b.Left+b.Width/2)|((b.Top+b.Height/2)<<16));}
   static void Apertar(Aviso aviso,Rectangle inicio,Rectangle fim){
     SendMessage(aviso.Handle,0x201,(IntPtr)1,Centro(inicio));
     SendMessage(aviso.Handle,0x202,IntPtr.Zero,Centro(fim));
   }
   static void TestarAvisos(){
     using(var aviso=new Aviso()){
       int desfeitos=0,ajustes=0;
       aviso.Ajustar+=()=>ajustes++;
       aviso.Set(4,"Traduzido","1 s");aviso.OferecerDesfazer(()=>desfeitos++);
       var acao=aviso.BotaoDesfazer;
       OK(!acao.IsEmpty&&aviso.ClientRectangle.Contains(acao)&&!acao.IntersectsWith(aviso.BotaoAjustar)&&
         SendMessage(aviso.Handle,0x21,IntPtr.Zero,IntPtr.Zero)==(IntPtr)3&&!aviso.ContainsFocus,
         "Desfazer e Ajustar separados, sem ativação");
       Apertar(aviso,acao,aviso.BotaoAjustar);
       OK(desfeitos+ajustes==0,"arrastar entre ações não confirma nenhuma");
       SendMessage(aviso.Handle,0x201,(IntPtr)1,Centro(acao));
       aviso.Set(4,"Traduzido","2 s");
       SendMessage(aviso.Handle,0x202,IntPtr.Zero,Centro(acao));
       OK(aviso.BotaoDesfazer.IsEmpty&&desfeitos+ajustes==0,"outro sucesso descarta a ação e a pressão anteriores");
       aviso.OferecerDesfazer(()=>desfeitos++);
       var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
       typeof(Aviso).GetField("duracao",flags).SetValue(aviso,0);
       Apertar(aviso,acao,acao);
       OK(desfeitos==0,"ação vencida bloqueada antes do próximo pulso");
       // A fila do Windows pode demorar a entregar o primeiro WM_TIMER no CI.
       var espera=Stopwatch.StartNew();
       while(aviso.Visible&&espera.ElapsedMilliseconds<2000){
         Application.DoEvents();
         if(aviso.Visible)Thread.Sleep(4);
       }
       OK(desfeitos==0&&!aviso.Visible&&aviso.BotaoDesfazer.IsEmpty,"aviso vencido some sem desfazer");
       aviso.Set(4,"Traduzido","3 s");aviso.OferecerDesfazer(()=>desfeitos++);
       acao=aviso.BotaoDesfazer;
       Apertar(aviso,acao,acao);Apertar(aviso,acao,acao);
       OK(desfeitos==1&&ajustes==0&&aviso.BotaoDesfazer.IsEmpty,"desfazer consome a ação uma vez");
       aviso.Clear();aviso.OferecerDesfazer(()=>desfeitos++);
       OK(aviso.BotaoDesfazer.IsEmpty&&!aviso.Visible,"aviso dispensado não pode recuperar a ação");
     }
     using(var aviso=new Aviso()){
       OK(aviso.PedirRevisao("See you tomorrow.","Insert")&&aviso.AguardaConfirmacao&&
         aviso.AccessibleDescription.Contains("Substituir · Insert")&&aviso.AccessibleDescription.Contains("See you tomorrow.")&&
         !aviso.ContainsFocus&&!aviso.BotaoConfirmar.IsEmpty,"revisão integral antes de substituir sem ativação");
       Apertar(aviso,aviso.BotaoConfirmar,aviso.BotaoConfirmar);
       OK(aviso.Confirmou&&!aviso.AguardaConfirmacao,"confirma a substituição");
       OK(!aviso.PedirRevisao(new string('x',6000),"Insert")&&!aviso.Visible&&!aviso.Confirmou&&
         !aviso.AguardaConfirmacao,"revisão sem espaço recusa em vez de cortar");
       aviso.PedirConfirmacao("Outra seleção","Insert");
       OK(aviso.AguardaConfirmacao&&!aviso.AccessibleDescription.Contains("Substituir"),"confirmação de leitura continua distinta");
     }
   }
   static void Run(){
     Application.EnableVisualStyles();
     TestarAvisos();
     var esquerda=new Rectangle(-1366,-720,1366,680);
     foreach(var ponto in new[]{new Point(-1365,-715),new Point(-12,-365),new Point(-1350,-378)}){
       var origemMenu=new Point(ponto.X,ponto.Y+(ponto.Y>esquerda.Top+esquerda.Height/2?-9:9));
       var tamanho=new Size(480,630);
       var local=new Rectangle(Bandeja.Posicao(esquerda,ponto,origemMenu,tamanho),tamanho);
       OK(esquerda.Contains(local)&&!local.Contains(ponto),"menu alto preserva o clique no monitor secundário "+ponto);
     }
     using(var tray=new NotifyIcon())
     using(var menu=new Lista())
     using(var b=new Bandeja(tray,menu)){
       var a=Screen.PrimaryScreen.WorkingArea;
       var p=new Point(a.Right-24,a.Bottom-2);
       int hit=0;
       menu.ShowImageMargin=false;
       int mudancas=0;bool ingles=false;
       var sel=Visual.Seletor(false,v=>{ingles=v;mudancas++;});
       var titulo=menu.Items.Add("Traduz · "+Tecla.Padrao);titulo.Name="Titulo";titulo.Tag="GPT-6.2 Sol · Baixo";
       var estado=menu.Items.Add("Pronto para traduzir");estado.Name="Estado";estado.Enabled=false;
       var notice=menu.Items.Add("Aviso");notice.Name="Aviso";notice.Enabled=false;notice.Visible=false;
       var reconectar=menu.Items.Add("Reconectar ao ChatGPT");reconectar.Name="Reconectar";reconectar.Visible=false;
       menu.Items.Add(sel);
       menu.Items.Add("Última tradução");
       menu.Items.Add("Histórico temporário");
       menu.Items.Add(new ToolStripSeparator());
       menu.Items.Add("Preferências").Tag="Profissional";
       menu.Items.Add("Conta ChatGPT");
       menu.Items.Add("Praticar atalho");
       menu.Items.Add("Diagnóstico");
       menu.Items.Add(new ToolStripSeparator());
       menu.Items.Add("Pausar "+Tecla.Padrao,null,(s,e)=>hit++);
       menu.Items.Add("Sair");
       Visual.Menu(menu);
       titulo.Enabled=true;
       foreach(var btn in new[]{MouseButtons.Left,MouseButtons.Right}){
         Click(b,btn,p); OK(menu.Visible && a.Contains(menu.Bounds),btn+" abriu");
         // Desativação enviada ao nosso próprio HWND no desktop descartável.
         SendMessage(b.Handle,0x1c,IntPtr.Zero,IntPtr.Zero);Pump();
         OK(!menu.Visible,btn+" perda de foco");
         Click(b,btn,p);OK(menu.Visible,btn+" reabrir");
         menu.Escape();Pump();OK(!menu.Visible,btn+" Esc");
         Click(b,btn,p);Click(b,btn,p);OK(!menu.Visible,btn+" segundo clique");
       }
       Click(b,MouseButtons.Left,p);Click(b,MouseButtons.Right,p);OK(!menu.Visible,"alternar botões");
       Click(b,MouseButtons.Middle,p);OK(!menu.Visible,"botão do meio");
       Click(b,MouseButtons.Left,new Point(a.Left+6,a.Top+2));OK(a.Contains(menu.Bounds),"canto superior");
       OK(!menu.Bounds.Contains(new Point(a.Left+6,a.Top+2)),"o menu não cobre o ponto do clique");
       notice.Text="Não consegui confirmar a seleção. Selecione o trecho antes de tentar outra vez.";
       notice.Visible=true;Visual.Reajustar(menu);b.Ajustar();Pump();
       OK(menu.Visible && a.Contains(menu.Bounds) && notice.Height>23,"aviso longo sem cortar");
       var grupo=((ToolStripControlHost)sel).Control;
       var en=(RadioButton)grupo.Controls[1];var es=(RadioButton)grupo.Controls[0];
       OK(grupo.ClientRectangle.Contains(en.Bounds)&&grupo.ClientRectangle.Contains(es.Bounds)&&
          !en.Bounds.IntersectsWith(es.Bounds)&&grupo.AccessibleDescription.Contains("português"),"idiomas alinhados e direção informada");
       en.PerformClick();Pump();OK(ingles&&en.Checked&&!es.Checked&&menu.Visible,"escolher inglês no menu");
       es.PerformClick();Pump();OK(!ingles&&!en.Checked&&es.Checked&&menu.Visible,"voltar ao espanhol");
       Visual.DefinirIdioma(sel,true);OK(mudancas==2&&en.Checked,"restaurar sem regravar");
       var seta=Message.Create(grupo.Handle,0x100,(IntPtr)Keys.Left,IntPtr.Zero);
       OK(grupo.PreProcessMessage(ref seta)&&es.Checked&&mudancas==3&&menu.Visible,
          "seta escolhe o idioma sem fechar o menu");
       Visual.DefinirLinguas(sel,new Linguas("FR","PT","NL"));
       OK(grupo.AccessibleName=="Traduzir do francês para"&&grupo.AccessibleName==sel.AccessibleName&&
          sel.AccessibleDescription.Contains("para o francês")&&es.Text=="Português"&&es.AccessibleName==es.Text&&
          en.Text=="Holandês"&&en.AccessibleName==en.Text&&es.Checked&&mudancas==3,
          "o menu e a descrição acessível acompanham o perfil sem regravar o destino");
       seta=Message.Create(grupo.Handle,0x100,(IntPtr)Keys.Right,IntPtr.Zero);
       OK(grupo.PreProcessMessage(ref seta)&&ingles&&en.Checked&&mudancas==4&&menu.Visible,
          "seta direita escolhe o segundo idioma personalizado");
       Visual.DefinirLinguas(sel,new Linguas("JA","NL","PT"));
       OK(en.Checked&&en.Text=="Português"&&mudancas==4,"trocar o perfil mantém o segundo destino ativo");
       seta=Message.Create(grupo.Handle,0x100,(IntPtr)Keys.Left,IntPtr.Zero);
       OK(grupo.PreProcessMessage(ref seta)&&!ingles&&es.Checked&&mudancas==5&&menu.Visible,
          "seta esquerda volta ao primeiro idioma personalizado");
       foreach(float escala in new[]{1f,1.25f,1.5f,1.75f,2f}){
         ((Visual.Tray)menu.Renderer).Ajustar(menu,escala,new Size(2560,1440),new Visual.Theme(true));
         foreach(var opcao in new[]{es,en})foreach(string idioma in Linguas.Codigos){
           string nome=Linguas.Nome(idioma);
           if(TextRenderer.MeasureText(nome,opcao.Font,Size.Empty,Visual.Flags).Width>opcao.Width)
             throw new Exception("Destino cortado em "+escala+": "+nome);
         }
         OK(grupo.ClientRectangle.Contains(es.Bounds)&&grupo.ClientRectangle.Contains(en.Bounds)&&
           !es.Bounds.IntersectsWith(en.Bounds),"nomes dos 13 idiomas cabem nos dois destinos a "+escala);
       }
       Visual.DefinirLinguas(sel,Linguas.Padrao);
       OK(es.Text=="Espanhol"&&en.Text=="Inglês"&&sel.AccessibleDescription.Contains("português")&&
         mudancas==5,"restaura idiomas padrão sem alterar a posição ativa");
       titulo.Text="Traduz · Ctrl + Alt + Shift + Num 7";titulo.Tag="GPT-6.3 Astra · Extra alto";
       reconectar.Visible=true;
       estado.Text="Ctrl + Alt + Shift + Num 7 em uso por outro aplicativo";
       menu.Items.Insert(10,new ToolStripMenuItem("Limite atingido · Gerenciar uso"));
       var baixa=new Size(1024,480);
       foreach(bool claro in new[]{true,false}){
         ((Visual.Tray)menu.Renderer).Ajustar(menu,2f,baixa,new Visual.Theme(claro));
         b.Ajustar();Pump();
         var sair=menu.Items[menu.Items.Count-1];
         OK(menu.Height<=baixa.Height&&sair.Bounds.Bottom<=menu.ClientSize.Height&&sair.Visible&&
            grupo.ClientRectangle.Contains(es.Bounds)&&grupo.ClientRectangle.Contains(en.Bounds),
            "menu com avisos cabe em tela baixa no tema "+(claro?"claro":"escuro"));
       }
       b.Fechar();OK(hit==0,"fechar sem acionar itens");
       OK(TraduzApp.Estado(true,false,false,false,false,true,null)=="Atalho pausado","pausado");
       OK(TraduzApp.Estado(false,true,false,false,false,true,null).Contains("em uso"),"conflito");
       OK(TraduzApp.Estado(false,false,true,false,false,false,null).Contains("Preparando"),"reconectando");
       OK(TraduzApp.Mensagem(Resultado.SemLeitura)==null,"sem alerta se o campo não permitir confirmação");
       OK(TraduzApp.Mensagem(Resultado.Confirmado)=="Traduzido","sucesso sem alerta");
       OK(TraduzApp.Mensagem(Resultado.Inalterado).Contains("original"),"aviso para inserção ignorada");
       OK(SimbolosDistintos(),"Versões não apresenta o símbolo de escrita confirmada");
       using(var aviso=new Aviso()){
         int cancelamentos=0;
         aviso.Cancelar+=()=>cancelamentos++;
         var tempo=Stopwatch.StartNew();
         aviso.Set(1,"Traduzindo…","",tempo);Pump();
         var r=aviso.BotaoCancelar;
         IntPtr meio=(IntPtr)((r.Left+r.Width/2)|((r.Top+r.Height/2)<<16));
         OK(aviso.Visible&&aviso.ClientRectangle.Contains(r),"botão Cancelar visível");
         OK(SendMessage(aviso.Handle,0x21,IntPtr.Zero,IntPtr.Zero)==(IntPtr)3,"progresso sem ativação");
         SendMessage(aviso.Handle,0x201,(IntPtr)1,meio);
         SendMessage(aviso.Handle,0x202,IntPtr.Zero,(IntPtr)2);
         OK(cancelamentos==0,"soltar fora não cancela");
         aviso.Leitura=true;aviso.Set(1,"Aguardando o ChatGPT…","",tempo);Pump();
         OK(r==aviso.BotaoCancelar,"botão estável entre etapas");
         for(int i=0;i<2;i++){
           SendMessage(aviso.Handle,0x201,(IntPtr)1,meio);
           SendMessage(aviso.Handle,0x202,IntPtr.Zero,meio);
         }
         OK(cancelamentos==1,"um cancelamento por pedido");
         int ajustes=0;
         aviso.Ajustar+=()=>ajustes++;
         aviso.Set(4,"Traduzido","1,25 s");
         var ajustar=aviso.BotaoAjustar;
         OK(!ajustar.IsEmpty&&aviso.ClientRectangle.Contains(ajustar)&&aviso.BotaoCancelar.IsEmpty,"Ajustar no sucesso");
         OK(SendMessage(aviso.Handle,0x21,IntPtr.Zero,IntPtr.Zero)==(IntPtr)3,"Ajustar sem ativação");
         Action clicar=()=>{
           SendMessage(aviso.Handle,0x201,(IntPtr)1,meio);
           SendMessage(aviso.Handle,0x202,IntPtr.Zero,meio);
         };
         clicar();OK(ajustes==0,"segundo clique em Cancelar não abre Ajustar");
         Thread.Sleep(SystemInformation.DoubleClickTime);Pump();
         SendMessage(aviso.Handle,0x201,(IntPtr)1,meio);
         SendMessage(aviso.Handle,0x202,IntPtr.Zero,(IntPtr)2);
         OK(ajustes==0,"soltar fora não ajusta");
         clicar();clicar();OK(ajustes==1&&cancelamentos==1,"um ajuste por pedido");
         aviso.Set(1,"Traduzindo…","",tempo);clicar();
         OK(cancelamentos==1,"segundo clique em Ajustar não cancela");
         aviso.Set(2,"Sem alteração","1,25 s");
         OK(aviso.BotaoAjustar.IsEmpty,"sem Ajustar nos avisos passivos");
         aviso.Clear();OK(!aviso.Visible&&tempo.IsRunning,"o aviso não reinicia o relógio da operação");
       }
       using(var ler=new Leitura()){
         foreach(float escala in new[]{1f,1.25f,1.5f,2f}){
           ler.Preparar("Podemos revisar o PR #412 amanhã antes das 11h?",1250,a,escala);
           OK(a.Contains(ler.Bounds)&&!ler.Visible,"leitura dentro do monitor "+escala);
         }
         ler.Preparar(new string('x',5800),2040,a,1);
         var caixa=(RichTextBox)ler.Controls[0];
         OK(caixa.ReadOnly&&caixa.ScrollBars==RichTextBoxScrollBars.Vertical&&caixa.TextLength==5800&&
            caixa.GetLineFromCharIndex(5799)*caixa.Font.Height>caixa.Height,"leitura longa com rolagem");
         var lista=new Versoes("Oi","Hola","ES");
         lista.Adicionar("Profissional","Buenos días");
         lista.Adicionar("Informal","¡Buenas!");
         for(int i=0;i<5;i++)lista.Adicionar("Alternativa","¿Qué tal? "+i);
         foreach(float z in new[]{1f,1.25f,1.5f,1.75f,2f}){
           var area=new Rectangle(-1366,-80,1366,720);
           ler.PrepararLista(lista,area,z,true);
           for(int i=0;i<lista.Textos.Count;i++){
             ler.Escolher(i);
             if(ler.Conteudo!=lista.Textos[i]||!area.Contains(ler.Bounds)||!ler.ClientRectangle.Contains(caixa.Bounds))
               throw new Exception("navegação "+i+" DPI "+z);
           }
           OK(true,"todas as versões cabem na área "+z);
           ler.Atualizar("A conexão com o provedor foi interrompida. Tente novamente depois de conferir a conexão.");
           OK(area.Contains(ler.Bounds)&&ler.ClientRectangle.Contains(caixa.Bounds),"aviso e versões no monitor à esquerda "+z);
         }
         var reduzida=new Rectangle(0,0,1100,520);
         ler.PrepararLista(lista,reduzida,2f,true);
         ler.Escolher(4);
         OK(ler.ClientRectangle.Contains(caixa.Bounds)&&caixa.Bottom<=ler.Height-180&&reduzida.Contains(ler.Bounds),
           "versão selecionada sem sobreposição em monitor baixo");
         ler.Atualizar("Não foi possível gerar a versão. Verifique se há uma sessão ativa e tente novamente.");
         OK(reduzida.Contains(ler.Bounds),"erro em tela baixa sem deslocar o painel para fora da área");
         ler.Limpar();
         int pedidos=0,cancelamentos=0;
         ler.Pedir+=s=>pedidos++;ler.Interromper+=()=>cancelamentos++;
         ler.Mostrar(lista,true,false);
         OK(ler.ActiveControl==caixa&&caixa.TabStop,"Última tradução permite navegar pelo teclado");
         var origem=ler.Conteudo;
         var copiarAntes=Botao(ler,"Copiar");
         ler.Esperar("Ajustando o tom…");
         OK(Botao(ler,"Cancelar").Enabled&&!copiarAntes.Visible&&!copiarAntes.Enabled,"só cancelar está disponível ao ajustar");
         ler.Recolher();
         var cancelar=Botao(ler,"Cancelar");
         var retomar=Botao(ler,"Retomar");
         OK(ler.Recolhida&&cancelar.Enabled&&!cancelar.Bounds.IntersectsWith(retomar.Bounds),"Cancelar e Retomar disponíveis juntos");
         cancelar.PerformClick();cancelar.PerformClick();
         OK(cancelamentos==1&&!cancelar.Enabled,"interrompe o ajuste uma vez ao recolher");
         ler.Atualizar();
         retomar.PerformClick();
         OK(!ler.Recolhida&&ler.Conteudo==origem&&pedidos==0&&Botao(ler,"Copiar").Enabled,"retoma sem repetir o pedido e permite copiar");
         ler.Esperar("Criando outra versão…");
         OK(Botao(ler,"Cancelar").Enabled,"cancelamento reativado no próximo ajuste");
         var esc=Message.Create(ler.Handle,0x100,(IntPtr)27,IntPtr.Zero);
         OK(ler.PreProcessMessage(ref esc)&&cancelamentos==2&&ler.Visible,"Esc interrompe o ajuste e mantém o painel");
         ler.Atualizar();
         ler.Limpar();OK(caixa.TextLength==0&&!ler.Visible,"apaga a mensagem ao fechar");
         var tons=new[]{"Profissional","Informal","Direto","Natural"};
         string solicitado=null;
         ler.Pedir+=s=>solicitado=s;
         foreach(var inicial in tons){
           var dados=new Versoes("Oi","¡Hola!","ES",false,inicial);
           ler.Mostrar(dados,true,false);
           foreach(string tom in tons){
             if(tom==inicial){
               foreach(Control c in ler.Controls)
                 if(c is Button&&c.Visible&&c.Text==tom)throw new Exception("Tom repetido: "+tom);
               continue;
             }
             solicitado=null;
             Botao(ler,tom).PerformClick();
             if(solicitado!=tom)throw new Exception("Tom incorreto: "+tom);
           }
           OK(caixa.AccessibleName.Contains("Inicial · "+inicial),"três outros tons quando inicia em "+inicial);
           ler.Limpar();
         }
         ler.Mostrar(lista,false,false);
         OK(SendMessage(ler.Handle,0x21,IntPtr.Zero,IntPtr.Zero)==(IntPtr)3,"painel automático sem ativação");
         ler.Escolher(lista.Textos.Count-1);
         var antes=ler.Conteudo;
         ler.Recolher();ler.Recolher();ler.Focar();
         OK(ler.Visible&&!ler.Recolhida&&ler.ActiveControl==caixa&&caixa.Focused&&ler.Conteudo==antes,
            "o foco retoma a mesma versão");
         Botao(ler,"Inicial").PerformClick();
         OK(ler.Conteudo=="Hola","a inicial permanece acessível ao comparar a última alternativa");
         ler.Recolher();ler.Mostrar(lista,true,false);
         OK(!ler.Recolhida&&caixa.Focused&&ler.Conteudo=="Hola","abrir pelo menu também retoma a janela existente");
         var segundo=(TextBox)ler.Controls[1];
         int conferencias=0;
         ler.Reversa+=()=>conferencias++;
         ler.MostrarReversa("Olá!","Confira os identificadores.");
         ler.Recolher();ler.Mostrar(lista,true,false);
         OK(!ler.Recolhida&&caixa.Focused&&segundo.Visible&&segundo.Text=="Olá!"&&conferencias==0,
            "reabrir a conferência pelo menu mantém ambos os textos sem novo pedido");
         ler.Recolher();ler.Mostrar(new Versoes("Oi","Hola","ES"),true,false);
         OK(!segundo.Visible&&segundo.TextLength==0&&segundo.AccessibleDescription==null&&ler.AccessibleDescription==null,
            "outro conjunto com o mesmo conteúdo não herda a conferência");
         ler.Limpar();ler.Focar();
         OK(!ler.Visible,"foco não reabre um painel fechado");
         var parcial=new Versoes("Um\r\ndois","One\ntwo","EN"){InsercaoParcial=true};
         parcial.Adicionar("Direto","1, 2");
         ler.Mostrar(parcial,true,false);
         var original=(TextBox)ler.Controls[1];
         foreach(int i in new[]{0,1}){
           ler.Escolher(i);
           OK(original.Visible&&original.ReadOnly&&original.Text=="Um\r\ndois"&&
              ler.Conteudo==Campo.Normal(parcial.Textos[i]).Replace("\n","\r\n")&&
              ler.AccessibleDescription.Contains("Inserção parcial")&&
              Botao(ler,"Copiar tradução").Enabled&&Botao(ler,"Copiar original").Enabled,
              "inserção parcial permite recuperar ambos os textos na versão "+i);
           foreach(Control c in ler.Controls)
             if(c is Button&&c.Visible&&(c.Text=="Colar"||c.Text=="Ajustes"||c.Text=="Corrigir original"||c.Text=="Conferir em português"))
               throw new Exception("Ação indevida na recuperação: "+c.Text);
         }
         ler.Limpar();
         OK(original.TextLength==0&&caixa.TextLength==0,"recuperação limpa os dois textos");
       }
     }
   }
   public static int Main(){return Isolado.Run(Run);}
 }
}
