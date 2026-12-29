---
name: Traduz · Contracampo
description: Tradutor nativo para Windows com uma área de leitura inspirada nas legendas de cinema.
colors:
  ameixa: "#161215"
  marfim: "#FFF3E0"
  coral: "#FF6852"
  coral-leitura: "#FF806D"
  comparacao: "#312124"
  papel: "#F5EBE1"
  vinho: "#231B1F"
  acao-clara: "#391F25"
  tinta-clara: "#FFEED9"
  acao-escura: "#FFF0D9"
  tinta-escura: "#2B171C"
typography:
  frase:
    fontFamily: "Constantia"
    fontSize: "22px"
  frase-compacta:
    fontFamily: "Constantia"
    fontSize: "20px"
  leitura:
    fontFamily: "Constantia"
    fontSize: "17px"
  rotulo:
    fontFamily: "Segoe UI"
    fontSize: "14px"
  site-corpo:
    fontFamily: "DM Sans"
    fontSize: "18px"
  site-destaque:
    fontFamily: "Newsreader"
    fontStyle: "italic"
rounded:
  controle: "6px"
  aviso: "14px"
components:
  legenda:
    backgroundColor: "{colors.ameixa}"
    textColor: "{colors.marfim}"
    typography: "{typography.frase}"
  acao-papel:
    backgroundColor: "{colors.acao-clara}"
    textColor: "{colors.tinta-clara}"
  acao-vinho:
    backgroundColor: "{colors.acao-escura}"
    textColor: "{colors.tinta-escura}"
---

# Traduz · Contracampo

## Overview

A frase traduzida é o primeiro ponto de leitura. A pessoa pode copiar, conferir o sentido ou abrir Ajustes para comparar versões. Uma tradução curta cabe ao lado da conversa.

## Colors

O fundo ameixa e as letras marfim são constantes na leitura. Os comandos ficam sobre papel ou vinho conforme o tema do Windows. Coral marca a ação em curso e a posição selecionada. O realce de comparação usa um tom mais discreto. Em alto contraste, respeite as cores do sistema.

## Typography

Use Constantia na frase, na prática e no nome do produto. Reserve Segoe UI para rótulos e controles. Os tamanhos se referem a 96 dpi. A leitura longa passa para corpo menor e alinhamento à esquerda. O texto continua selecionável no controle nativo.

## Site

Na página pública, use DM Sans na navegação e no texto. Reserve Newsreader em itálico para o destaque nos títulos. As fontes e as duas licenças SIL estão em `docs/`. A tecla Insert do filme ganha o reflexo coral do aplicativo. No pôster e na reprodução, preserve a luz verde do comercial.

O botão principal baixa o ZIP portátil. O filme abre com controles e legendas no idioma da página. O vídeo só carrega após a escolha de assistir. Os links `#film` e `#filme` do README abrem a capa em inglês e português, respectivamente. A captura do painel mostra o aplicativo real em uma seção separada.

## Layout

A janela de leitura parte de 432 px lógicos de largura. Textos longos usam 468 px e rolagem. A seleção de idioma e a correção usam 508 px. Reserve espaço extra quando o rótulo de conferência precisar. Preserve a posição do botão ao abrir e recolher Ajustes. Idioma, tom e versão ocupam o topo. O texto vem antes da comparação. Na área inferior, destaque Copiar. No menu, dê espaço à tecla configurada mesmo que precise de outra linha.

## Elevation & Depth

Duas luzes quentes nas bordas deixam o centro da leitura uniforme. A tecla tem um pequeno degrau que cede ao clique. Reserve o movimento para comunicar resposta ou espera e respeite a configuração de animações do Windows.

## Shapes

O símbolo é um balão coral com um T em forma de seta na cor ameixa. A forma se repete no ícone, no cabeçalho e no aviso de tradução em andamento. As ações principais têm pontas arredondadas. Um traço curto identifica o tom selecionado e a seção atual.

## Components

- **Painel de leitura** mantém o texto e a comparação separados das ações. Mostre as alternativas somente quando existirem.
- **Menu** mostra o idioma principal e as duas opções de destino. As setas laterais mudam a escolha. A aba Idiomas permite trocar duas posições sem deixar entradas duplicadas.
- **Avisos** mantêm o cancelamento no mesmo lugar. Reserve a marca de sucesso para a confirmação da tradução.
- **Prática** permite testar o atalho com um rascunho e uma mensagem de exemplo sem usar a conta.
- **Recursos gráficos** são gerados localmente. `tests/Marca.cs` produz `Traduz.ico` a partir de `Visual.Mark`. `tests/Vitrine.cs` desenha `docs/traduz.png` e `docs/conta.png`. `tests/PraticaTest.cs` desenha `docs/pratica.png`. As imagens usam controles nativos e dados fictícios.

## Do's and Don'ts

- Mantenha o foco visível, preserve a seleção e dê nomes acessíveis às ações.
- Use texto e forma para distinguir estados mesmo sem cor.
- Evite efeitos que atrasem o resultado ou disputem atenção com a frase.
- Não acrescente um atalho global para uma ação que já está no painel.

