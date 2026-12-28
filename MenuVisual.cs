using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Traduz {
  static partial class Visual {
    internal static void Reajustar(ContextMenuStrip menu){
      var r=menu.Renderer as Tray;
      if(r!=null){r.Fit(menu);menu.Invalidate();}
    }
    internal static void Menu(ContextMenuStrip menu){
      menu.Items[0].Enabled=false;
      var r=new Tray();menu.Renderer=r;
      menu.Opening+=(sender,e)=>r.Fit(menu);
      menu.Disposed+=(sender,e)=>r.Release();
    }
    internal static ToolStripItem Seletor(bool segundo,Action<bool> aoMudar){
      return new IdiomaHost(new Idiomas(segundo,aoMudar));
    }
    internal static void DefinirIdioma(ToolStripItem item,bool segundo){
      ((IdiomaHost)item).Grupo.Definir(segundo);
    }
    internal static void DefinirLinguas(ToolStripItem item,Linguas idiomas){
      var grupo=((IdiomaHost)item).Grupo;
      grupo.Configurar(idiomas);
      item.AccessibleName=grupo.AccessibleName;
      item.AccessibleDescription=grupo.AccessibleDescription;
    }
    sealed class IdiomaHost:ToolStripControlHost {
      internal readonly Idiomas Grupo;
      internal IdiomaHost(Idiomas grupo):base(grupo){
        Grupo=grupo;AutoSize=false;Margin=Padding.Empty;Padding=Padding.Empty;
        Grupo.Mover=Mover;
        AccessibleName=grupo.AccessibleName;AccessibleDescription=grupo.AccessibleDescription;AccessibleRole=AccessibleRole.Grouping;
      }
      bool Mover(bool adiante){
        // As setas verticais navegam pelo menu. Só as horizontais mudam o idioma.
        if(Owner==null||!Owner.Visible)return false;
        var itens=Owner.Items;
        int atual=itens.IndexOf(this);
        for(int i=1;i<itens.Count;i++){
          var destino=itens[(atual+itens.Count+(adiante?i:-i))%itens.Count];
          if(!destino.Available||!destino.Enabled||!destino.CanSelect)continue;
          if(Grupo.ContainsFocus)Owner.Focus();
          destino.Select();return true;
        }
        return true;
      }
      protected override bool ProcessCmdKey(ref Message m,Keys k){
        if(Enabled&&(Selected||Grupo.ContainsFocus)&&Grupo.Tecla(k))return true;
        return base.ProcessCmdKey(ref m,k);
      }
    }
    sealed class Idiomas:UserControl {
      readonly Opcao primeiro=new Opcao(0),segundo=new Opcao(1);
      string principal;
      internal Func<bool,bool> Mover;
      bool ajustando,compacto,separar;
      Theme tema;
      float z;
      Font detalhe;
      int larguraMenu,inicio,coluna,minimoDestino;
      int D(int n){return (int)Math.Round(n*z);}
      internal Idiomas(bool usarSegundo,Action<bool> mudou){
        AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;TabStop=true;
        AccessibleRole=AccessibleRole.Grouping;
        Controls.Add(primeiro);Controls.Add(segundo);
        Configurar(Linguas.Padrao);
        Definir(usarSegundo);
        foreach(var botao in new[]{primeiro,segundo}){
          botao.CheckedChanged+=(s,e)=>{
            if(ajustando||!botao.Checked)return;
            if(mudou!=null)mudou(botao==segundo);
            // Uma falha ao salvar pode já ter restaurado o outro idioma.
            if(botao.Checked)botao.Animar();
          };
        }
      }
      internal void Configurar(Linguas idiomas){
        principal=Linguas.Nome(idiomas.Principal);
        string origem=Linguas.Texto(idiomas.Principal);
        AccessibleName=UI.F("Traduzir do {0} para",origem);
        AccessibleDescription=UI.F("Textos em outros idiomas são traduzidos para o {0}. Use as setas esquerda e direita para escolher o destino.",origem);
        primeiro.Text=primeiro.AccessibleName=Linguas.Nome(idiomas.Primeiro);
        segundo.Text=segundo.AccessibleName=Linguas.Nome(idiomas.Segundo);
        Invalidate(true);
      }
      // Restaurar a opção anterior se a gravação falhar não deve tentar salvá-la.
      internal void Definir(bool usarSegundo){
        ajustando=true;
        try{(usarSegundo?segundo:primeiro).Checked=true;}
        finally{ajustando=false;}
      }
      internal bool Tecla(Keys k){
        if(k==Keys.Up||k==Keys.Down)return Mover!=null&&Mover(k==Keys.Down);
        if(k!=Keys.Left&&k!=Keys.Right)return false;
        var alvo=k==Keys.Right?segundo:primeiro;
        alvo.Checked=true;
        if(ContainsFocus)(segundo.Checked?segundo:primeiro).Focus();
        return true;
      }
      protected override bool ProcessCmdKey(ref Message m,Keys k){
        return Tecla(k)||base.ProcessCmdKey(ref m,k);
      }
      internal int Medir(float scale,Font titulo,Font normal,Font menor){
        int rotulo=Math.Max(TextRenderer.MeasureText(principal,normal,Size.Empty,Flags).Width,
          TextRenderer.MeasureText(UI.T("Outros idiomas"),menor,Size.Empty,Flags).Width);
        coluna=Math.Max((int)Math.Round(121*scale),rotulo+(int)Math.Ceiling(29*scale));
        int destino=Math.Max(TextRenderer.MeasureText(primeiro.Text,titulo,Size.Empty,Flags).Width,
          TextRenderer.MeasureText(segundo.Text,titulo,Size.Empty,Flags).Width);
        minimoDestino=destino+(int)Math.Ceiling(6*scale);
        return coluna+2*destino+(int)Math.Ceiling(53*scale);
      }
      internal void Ajustar(Theme t,float scale,Font titulo,Font normal,Font menor,int largura,bool curto,bool regra){
        tema=t;z=scale;larguraMenu=largura;compacto=curto;separar=regra;
        BackColor=t.bg;ForeColor=t.fg;Font=normal;detalhe=menor;
        foreach(var b in new[]{primeiro,segundo}){
          b.Tema=t;b.Escala=z;b.Font=titulo;b.BackColor=t.bg;b.ForeColor=t.fg;
        }
        Alinhar();Invalidate(true);
      }
      // O recuo reservado pelo ContextMenuStrip varia com o DPI e o tema.
      void Alinhar(){
        if(tema==null)return;
        inicio=Math.Max(0,D(18)-Left);
        int fim=Math.Min(Width,larguraMenu-D(18)-Left);
        int gap=D(5),x=inicio+coluna;
        // Reserve espaço para os dois destinos inclusive ao mover o menu
        // para um monitor menor que o usado para medir o cabeçalho.
        x=Math.Max(inicio+D(72),Math.Min(x,fim-gap-2*minimoDestino));
        int largura=Math.Max(1,(fim-x-gap)/2),topo=D(compacto?4:9),h=D(compacto?32:40);
        primeiro.Bounds=new Rectangle(x,topo,largura,h);
        segundo.Bounds=new Rectangle(x+largura+gap,topo,largura,h);
      }
      protected override void OnLocationChanged(EventArgs e){base.OnLocationChanged(e);Alinhar();}
      protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Alinhar();}
      protected override void OnEnter(EventArgs e){base.OnEnter(e);Invalidate(true);}
      protected override void OnLeave(EventArgs e){base.OnLeave(e);Invalidate(true);}
      protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        if(tema==null)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        int cima=primeiro.Top+primeiro.Height/2,baixo=primeiro.Bottom+D(compacto?13:15);
        int seta=primeiro.Left-D(23),col=seta-inicio-D(4);
        int destino=primeiro.Left+Math.Max(0,(primeiro.Width-TextRenderer.MeasureText(g,primeiro.Text,primeiro.Font,Size.Empty,Flags).Width)/2);
        var linha=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
        Label(g,principal,Font,tema.fg,new Rectangle(inicio,cima-D(12),col,D(24)),linha);
        Label(g,UI.T("Outros idiomas"),detalhe,tema.sub,new Rectangle(inicio,baixo-D(12),col,D(24)),linha);
        Label(g,principal,detalhe,tema.sub,new Rectangle(destino,baixo-D(12),segundo.Right-destino,D(24)),TextFormatFlags.SingleLine);
        using(var p=Stroke(tema.sub,1.35f*z)){
          foreach(int y in new[]{cima,baixo}){
            g.DrawLine(p,seta,y,seta+D(14),y);
            g.DrawLines(p,new[]{new Point(seta+D(10),y-D(4)),new Point(seta+D(14),y),new Point(seta+D(10),y+D(4))});
          }
        }
        using(var p=new Pen(tema.edge)){
          int x=(primeiro.Right+segundo.Left)/2;
          g.DrawLine(p,x,cima-D(8),x,cima+D(8));
          if(separar)g.DrawLine(p,inicio,Height-D(5),segundo.Right,Height-D(5));
        }
      }
    }
    sealed class Opcao:RadioButton {
      internal Theme Tema;
      internal float Escala;
      bool sobre;
      Timer animacao;
      int inicio;
      internal Opcao(int indice){
        TabIndex=indice;AutoSize=false;Appearance=Appearance.Button;
        DoubleBuffered=true;UseVisualStyleBackColor=false;Cursor=Cursors.Hand;
      }
      protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
      protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;Invalidate();}
      internal void Animar(){
        if(!Visible||!Enabled||!Movimento||SystemInformation.HighContrast)return;
        if(animacao==null){
          animacao=new Timer{Interval=16};
          animacao.Tick+=(s,e)=>{
            if(!Checked||!Visible||unchecked((uint)(Environment.TickCount-inicio))>=145)animacao.Stop();
            Invalidate();
          };
        }
        inicio=Environment.TickCount;animacao.Start();
      }
      protected override void Dispose(bool disposing){
        if(disposing&&animacao!=null)animacao.Dispose();
        base.Dispose(disposing);
      }
      protected override void OnPaint(PaintEventArgs e){
        var t=Tema;if(t==null)return;
        bool hc=SystemInformation.HighContrast;
        bool realce=sobre&&Enabled,hit=realce&&Capture&&MouseButtons==MouseButtons.Left;
        Color tinta=hc&&Checked?SystemColors.HighlightText:Enabled&&(Checked||realce)?t.fg:t.sub;
        var g=e.Graphics;g.Clear(t.bg);g.SmoothingMode=SmoothingMode.AntiAlias;
        float z=Escala;
        if(hc&&Checked)g.Clear(SystemColors.Highlight);
        else if(!hc&&realce){
          using(var path=Round(0,0,Width-1,Height-1,5*z))
          using(var b=new SolidBrush(hit?t.tint:t.hover))g.FillPath(b,path);
        }
        if(Checked){
          float largura=Math.Min(Width*.77f,TextRenderer.MeasureText(g,Text,Font,Size.Empty,Flags).Width+6*z);
          if(animacao!=null&&animacao.Enabled){
            float falta=1-Math.Min(1,unchecked((uint)(Environment.TickCount-inicio))/145f);
            largura*=1-.75f*falta*falta*falta;
          }
          float y=Height-4*z;
          using(var p=Stroke(hc?tinta:Enabled?t.blue:t.sub,2.4f*z))g.DrawLine(p,(Width-largura)/2,y,(Width+largura)/2,y);
        }
        // A legenda continua no mesmo ponto ao trocar o idioma.
        Label(g,Text,Font,tinta,ClientRectangle,TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        // O Windows às vezes entrega o foco ao grupo inteiro ao usar as setas.
        if(Checked&&Parent!=null&&Parent.ContainsFocus)
          Foco(g,Rectangle.Inflate(ClientRectangle,(int)(2*z),(int)(2*z)),hc?tinta:t.focus,z);
      }
    }
    internal sealed class Tray:ToolStripRenderer {
      Theme t=Theme.Current();
      Font body,detail,title,emphasis,key;
      string legenda,atalho;
      int larguraTecla,abaixo;
      float z;
      int D(int n){return (int)Math.Round(n*z);}
      public void Release(){foreach(var font in new[]{body,detail,title,emphasis,key})if(font!=null)font.Dispose();}
      public void Fit(ContextMenuStrip m){
        var here=m.Tag is Point?(Point)m.Tag:Cursor.Position;
        Ajustar(m,Zoom(here),Screen.FromPoint(here).WorkingArea.Size,Theme.Current());
      }
      // O conteúdo disponível muda com a conexão. Dimensione também avisos
      // com várias linhas antes de posicionar o menu junto ao relógio.
      internal void Ajustar(ContextMenuStrip m,float escala,Size area,Theme tema){
        escala=Math.Min(escala,Math.Max(.85f,area.Width/350f));
        int altura=Layout(m,escala,area,tema,false);
        // Em telas muito baixas, retire primeiro o espaço entre comandos.
        // Se ainda não couber, o próprio menu do Windows oferece rolagem.
        for(int i=0;i<3&&altura>area.Height;i++){
          float ajuste=escala*(area.Height-12)/altura;
          bool compacto=ajuste<1f;
          escala=Math.Max(.85f,compacto?Math.Min(1f,ajuste*1.10f):ajuste);
          altura=Layout(m,escala,area,tema,compacto);
        }
      }
      static bool Mensagem(ToolStripItem it){return it.Name=="Estado"||it.Name=="Aviso";}
      internal static void EstadoNoTopo(ContextMenuStrip m){
        var st=m.Items["Estado"];
        if(st==null)return;
        // O estado normal cabe sob o nome. Erros e conflitos precisam de largura inteira.
        bool pronto=st.Text==UI.T("Pronto para traduzir");
        st.Available=!pronto;
        m.Items[0].AccessibleDescription=pronto?st.Text+" · "+m.Items[0].Tag:st.Text;
      }
      int MedirCabecalho(ToolStripItem titulo,int limite){
        var estado=titulo.Owner.Items["Estado"];
        legenda=estado!=null&&!estado.Available?estado.Text:titulo.Tag as string??"";
        int corte=titulo.Text.IndexOf('·');
        atalho=corte<0?Traduz.Tecla.Padrao.ToString():titulo.Text.Substring(corte+1).Trim();
        larguraTecla=TextRenderer.MeasureText(atalho,key,Size.Empty,Flags).Width+D(26);
        int nome=TextRenderer.MeasureText(legenda,detail,Size.Empty,Flags).Width;
        int lado=Math.Max(D(90),Math.Min(D(184),nome))+D(125);
        // O atalho precisa permanecer inteiro mesmo em uma tela estreita.
        abaixo=lado+larguraTecla>limite?D(42):0;
        return Math.Min(limite,lado+larguraTecla);
      }
      static bool Recente(ToolStripItem it){return it.Text==UI.T("Última tradução")||it.Text==UI.T("Histórico temporário");}
      int Layout(ContextMenuStrip m,float scale,Size area,Theme theme,bool compacto){
        t=theme;m.BackColor=t.bg;m.ForeColor=t.fg;
        m.SuspendLayout();
        try{
          EstadoNoTopo(m);
          if(z!=scale){
            Release();z=scale;
            body=Face(14*z,false);detail=Face(13*z,false);title=Editorial(26*z);
            emphasis=Face(15*z,true);key=Face(14*z,true);
            m.Font=body;m.Padding=new Padding(0,0,0,D(5));
          }
          int width=D(340),limit=Math.Min(D(500),area.Width-D(24));
          bool recentes=false;
          foreach(ToolStripItem it in m.Items){
            it.AutoSize=false;
            it.Font=it.Name=="Titulo"?title:it.Name=="Estado"||Recente(it)?key:it.Name=="Aviso"?detail:body;
            if(!it.Available||Mensagem(it)||it is ToolStripSeparator)continue;
            if(it is IdiomaHost){width=Math.Max(width,((IdiomaHost)it).Grupo.Medir(z,emphasis,key,detail));continue;}
            if(Recente(it))recentes=true;
            if(it.Name=="Titulo"){
              width=Math.Max(width,MedirCabecalho(it,limit));
            }else width=Math.Max(width,TextRenderer.MeasureText(it.Text,it.Font).Width+D(71));
          }
          width=Math.Min(width,limit);
          foreach(ToolStripItem it in m.Items){
            var host=it as IdiomaHost;
            var ramo=it as ToolStripDropDownItem;
            if(ramo!=null&&ramo.HasDropDownItems){
              var sub=ramo.DropDown;
              sub.Renderer=this;sub.Font=body;sub.BackColor=t.bg;sub.ForeColor=t.fg;
              foreach(ToolStripItem item in sub.Items)if(!(item is ToolStripSeparator)){
                item.Font=body;item.Padding=new Padding(D(11),D(7),D(11),D(7));
              }
            }
            if(host!=null){
              host.Size=new Size(width-D(10),D(compacto?68:88));
              host.Grupo.Ajustar(t,z,emphasis,key,detail,width,compacto,recentes);
              continue;
            }
            int h=D(it.Name=="Titulo"?(compacto?62:82):it is ToolStripSeparator?(compacto?6:11):(compacto?27:37));
            if(it.Name=="Titulo")h+=abaixo;
            if(Mensagem(it)&&it.Available){
              int need=TextRenderer.MeasureText(it.Text,it.Font,new Size(Math.Max(1,width-D(70)),10000),Flags|TextFormatFlags.WordBreak).Height;
              h=Math.Max(D(compacto?26:33),need+D(compacto?6:10));
            }
            it.Size=new Size(width,h);
          }
          m.MaximumSize=new Size(width,area.Height-D(8));m.MinimumSize=new Size(width,0);
        }finally{m.ResumeLayout(true);}
        int height=m.Padding.Vertical+D(10);
        foreach(ToolStripItem item in m.Items)if(item.Available)height+=item.Height+item.Margin.Vertical;
        return height;
      }
      protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
        e.Graphics.Clear(t.bg);
        // A imagem da faixa atravessa também o recuo nativo dos itens do Windows.
        var topo=e.ToolStrip.Items["Titulo"];
        if(topo!=null&&topo.Available)Cena(e.Graphics,new Rectangle(0,0,e.ToolStrip.Width,topo.Bounds.Bottom),t,z);
      }
      protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
        var topo=e.ToolStrip.Items["Titulo"];
        int w=e.ToolStrip.Width-1,h=e.ToolStrip.Height-1;
        if(topo==null||SystemInformation.HighContrast){
          using(var pen=new Pen(t.edge))e.Graphics.DrawRectangle(pen,0,0,w,h);
        }else{
          int y=topo.Bounds.Bottom;
          using(var pen=new Pen(t.edge))e.Graphics.DrawLines(pen,new[]{new Point(0,y),new Point(0,h),new Point(w,h),new Point(w,y)});
        }
      }
      protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
        int y=e.Item.Height/2;
        using(var pen=new Pen(t.edge))e.Graphics.DrawLine(pen,D(18)-e.Item.Bounds.X,y,e.ToolStrip.Width-D(18)-e.Item.Bounds.X,y);
      }
      void Cabecalho(Graphics g,ToolStripItem it,int w,int h,bool selected){
        int meio=(h-abaixo)/2;
        int x=abaixo==0?w-larguraTecla-D(44):Math.Max(D(18),Math.Min(D(66),w-larguraTecla-D(44)));
        int y=abaixo==0?meio-D(17):h-D(46);
        int fim=abaixo==0?x-D(8):w-D(18);
        Selo(g,D(16),meio-D(20),D(40));
        Label(g,"Traduz",title,t.ink,new Rectangle(D(66),meio-D(30),fim-D(66),D(36)),TextFormatFlags.SingleLine);
        Label(g,legenda,detail,t.muted,new Rectangle(D(66),meio+D(4),fim-D(66),D(22)),
              TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        if(selected)Foco(g,new Rectangle(x-D(8),y-D(8),larguraTecla+D(42),D(50)),t.signal,z);
        Visual.Tecla(g,new Rectangle(x,y,larguraTecla,D(34)),t,key,atalho,z,it.Pressed);
        if(!it.Enabled)return;
        var estado=g.Save();g.TranslateTransform(x+larguraTecla+D(10),y+D(9));g.ScaleTransform(z,z);
        using(var pen=Stroke(selected?t.signal:t.muted,1.45f)){
          g.DrawPolygon(pen,new[]{new Point(3,10),new Point(11,2),new Point(14,5),new Point(6,13),new Point(2,14)});
          g.DrawLine(pen,9,4,12,7);
        }
        g.Restore(estado);
      }
      void Simbolo(Graphics g,ToolStripItem it,Color fg){
        var texto=it.Text;
        var saved=g.Save();g.TranslateTransform(D(18),it.Height/2-D(9));g.ScaleTransform(z,z);
        using(var p=Stroke(fg,1.55f)){
          if(it.Name=="Estado"||it.Name=="Aviso"){
            bool aviso=it.Name=="Aviso",pronto=!aviso&&texto==UI.T("Pronto para traduzir"),ocupado=!aviso&&texto.EndsWith("…");
            p.Color=pronto?t.mint:ocupado?t.blue:t.gold;
            if(pronto)using(var b=new SolidBrush(p.Color))g.FillEllipse(b,5,5,8,8);
            else if(ocupado)g.DrawArc(p,4,4,10,10,-90,250);
            else if(texto==UI.T("Atalho pausado")){g.DrawLine(p,6,4,6,14);g.DrawLine(p,12,4,12,14);}
            else{g.DrawEllipse(p,2,2,14,14);g.DrawLine(p,9,5,9,9);g.DrawLine(p,9,12,9,12.5f);}
          }else if(it.Name=="Reconectar"){
            g.DrawArc(p,3,3,12,12,-14,338);g.DrawLines(p,new[]{new Point(10,5),new Point(14,5),new Point(14,1)});
          }else if(texto==UI.T("Preferências")){
            g.DrawLine(p,1.5f,5,4,5);g.DrawLine(p,8,5,16.5f,5);g.DrawEllipse(p,4,3,4,4);
            g.DrawLine(p,1.5f,13,10,13);g.DrawLine(p,14,13,16.5f,13);g.DrawEllipse(p,10,11,4,4);
          }else if(texto==UI.T("Última tradução")){
            using(var quadro=Round(1.5f,2.8f,15,12.4f,2.3f))g.DrawPath(p,quadro);
            g.DrawLine(p,5,7,12,7);g.DrawLine(p,7,11,13,11);
          }else if(texto==UI.T("Histórico temporário")){
            g.DrawArc(p,2,2,14,14,202,315);
            g.DrawLines(p,new[]{new Point(1,3),new Point(2,7),new Point(6,6)});
            g.DrawLines(p,new[]{new Point(9,5),new Point(9,9),new Point(12,11)});
          }else if(texto==UI.T("Conta ChatGPT")){
            g.DrawEllipse(p,6,2,6,6);g.DrawArc(p,3,10,12,10,180,180);
          }else if(texto==UI.T("Praticar atalho")){
            using(var teclado=Round(1,3,16,12,2))g.DrawPath(p,teclado);
            g.DrawLine(p,6,12,12,12);
            foreach(int x in new[]{4,7,10,13})foreach(int y in new[]{6,9})g.DrawLine(p,x,y,x+.35f,y);
          }else if(texto==UI.T("Diagnóstico")){
            g.DrawLines(p,new[]{new Point(1,10),new Point(5,10),new Point(8,3),new Point(11,15),new Point(14,9),new Point(17,9)});
          }else if(texto==UI.F("Pausar {0}",atalho)){
            using(var b=new SolidBrush(fg)){g.FillRectangle(b,4,3,3,12);g.FillRectangle(b,11,3,3,12);}
          }
          else if(texto==UI.F("Retomar {0}",atalho)||texto==UI.F("Tentar ativar {0}",atalho))g.DrawPolygon(p,new[]{new Point(5,3),new Point(14,9),new Point(5,15)});
          else if(texto==UI.T("Sair")){
            g.DrawLines(p,new[]{new Point(8,2),new Point(3,2),new Point(3,16),new Point(8,16)});
            g.DrawLine(p,7,9,16,9);
            g.DrawLines(p,new[]{new Point(12,5),new Point(16,9),new Point(12,13)});
          }
          else{g.DrawLine(p,3,15,3,10);g.DrawLine(p,9,15,9,3);g.DrawLine(p,15,15,15,6);}
        }
        g.Restore(saved);
      }
      protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
        // A seta é desenhada junto do texto para acompanhar os recuos do menu.
      }
      protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
        var it=e.Item;var g=e.Graphics;
        int x=it.Bounds.X,w=e.ToolStrip.Width,h=it.Height;
        var pintura=g.Save();
        g.TranslateTransform(-x,0);g.SmoothingMode=SmoothingMode.AntiAlias;
        bool selected=it.Selected&&it.Enabled;
        if(it.Name=="Titulo"){Cabecalho(g,it,w,h,selected);g.Restore(pintura);return;}
        Color fg=it.Name=="Aviso"?t.gold:it.Enabled||it.Name=="Estado"?t.fg:t.sub;
        if(selected){
          using(var path=Round(D(7),D(1),w-D(14),h-D(2),D(5)))
          using(var b=new SolidBrush(it.Pressed&&!SystemInformation.HighContrast?t.tint:t.hover)){
            g.FillPath(b,path);
            if(e.ToolStrip.Focused&&!SystemInformation.HighContrast)
              using(var p=new Pen(t.focus,1.35f*z))g.DrawPath(p,path);
          }
          if(SystemInformation.HighContrast)fg=SystemColors.HighlightText;
        }
        if(!(e.ToolStrip is ContextMenuStrip)){
          Label(g,it.Text,body,it.Enabled?fg:t.fg,new Rectangle(D(14),0,Math.Max(1,w-D(28)),h),TextFormatFlags.SingleLine);
          g.Restore(pintura);return;
        }
        Simbolo(g,it,selected&&SystemInformation.HighContrast?fg:it.Enabled&&(selected||Recente(it))?t.blue:t.sub);
        int end=w-D(18);
        var ramo=it as ToolStripDropDownItem;
        if(ramo!=null&&ramo.HasDropDownItems){
          using(var p=Stroke(selected?fg:t.sub,1.55f*z)){
            int a=end-D(9),b=h/2;
            g.DrawLines(p,new[]{new Point(a,b-D(4)),new Point(a+D(4),b),new Point(a,b+D(4))});
          }
          end-=D(18);
        }
        if(it.Text==UI.T("Preferências")&&it.Tag is string){
          int tom=Math.Min(D(118),TextRenderer.MeasureText(g,(string)it.Tag,detail,Size.Empty,Flags).Width+D(2));
          Label(g,(string)it.Tag,detail,selected?fg:t.sub,new Rectangle(end-tom,0,tom,h),TextFormatFlags.Right|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
          end-=tom+D(12);
        }
        Label(g,it.Text,it.Font,fg,new Rectangle(D(49),0,end-D(49),h),
          Mensagem(it)?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        g.Restore(pintura);
      }
    }
  }
}
