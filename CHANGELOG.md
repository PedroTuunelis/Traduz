# Traduz 1.0.0

[Português](#português) · [Guide](docs/GUIDE.md) · [Privacy](docs/PRIVACY.md)

The [v1.0.0 download](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) is **unsigned build 1.0.0.17**. The source on `main` has a newer file version. Check **About Traduz** for the full build number.

## Unreleased · Build 1.0.0.18

- Short translations take up less screen space. Longer text can scroll. Opening and closing **Adjust** keeps the button in place, including on a larger secondary display.

## Released · Build 1.0.0.17

- Start with the language suggested by Windows and try two local examples before signing in. The tray menu includes **About Traduz**.
- The panel shows source and target languages and supports progressive reading. Wait for the complete result. Undo depends on being able to verify the edit.
- **More options** includes per-executable target, tone and context, review before applying, shortcuts for a second target and confirmed clipboard preview. Search is available in temporary history when enabled. Automatic effort is optional for simple tasks on the selected model.

Dates like 09/04/2027 in Brazilian Portuguese can be spelled out in English. Native RichEdit fields receive a single Unicode edit, and an editor that loses focus in a browser may require a new selection.

### Changes since RC14

The interface follows Windows across 13 languages, with an English fallback. Selection checks cover focus changes, native field limits and some web editors. Clipboard-only text needs confirmation. Last translation keeps comparisons available temporarily. Language detection can fail on short or mixed text. Checks for dates, units and negation mainly cover Portuguese, English and Spanish.

Windows x64 and .NET Framework 4.8 are required. Real translations need internet and an eligible ChatGPT account and may consume credits. Verify the unsigned ZIP before opening it. See the guide before updating and check [compatibility](https://github.com/PedroTuunelis/Traduz/blob/main/docs/COMPATIBILITY.md) for test coverage.

### Earlier release candidates

RC7–RC10 added checks for repeated selections, changes of focus and clipboard recovery. RC11–RC14 introduced the single main shortcut, comparison panel and a primary language with two targets. The detailed [release candidate history in Portuguese](#mudanças-da-rc14) includes the scope and limits of an early timing sample.

## Português

O [download da v1.0.0](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) contém a **compilação 1.0.0.17 sem assinatura digital**. O código em `main` tem uma versão de arquivo mais recente. Confira o número completo em **Sobre o Traduz**.

### Ainda sem publicação · Compilação 1.0.0.18

- Traduções curtas ocupam menos espaço na tela. Textos longos têm rolagem. O botão **Ajustes** fica no lugar ao abrir e recolher as opções, inclusive em um segundo monitor maior.

### Publicada · Compilação 1.0.0.17

- Confira o idioma sugerido pelo Windows e pratique com dois exemplos locais antes de entrar na conta. Consulte **Sobre o Traduz** na bandeja.
- O painel indica origem e destino e permite leitura progressiva. Aguarde o resultado completo. Desfazer depende da confirmação da edição.
- **Mais opções** reúne destino, tom e contexto por executável, revisão antes de aplicar, atalhos para o segundo destino e a prévia da área de transferência com confirmação. A busca fica no histórico temporário quando ativado. O esforço automático é opcional para tarefas simples no modelo escolhido.

Traduza um rascunho ou leia uma mensagem com **Insert**. Escolha o idioma principal e dois destinos entre 13 opções. A prática é local. Traduções e pedidos de ajuste podem consumir a franquia ou os créditos da conta conectada.

Datas como 09/04/2027 em português brasileiro podem aparecer por extenso em inglês. A edição em campos RichEdit usa uma única troca Unicode. Ao perder o foco no navegador, pode ser preciso selecionar o texto novamente.

#### O que mudou desde a RC14

- Os menus, avisos e preferências acompanham o Windows em 13 idiomas. Você pode escolher outro em **Preferências → Idiomas → Idioma da interface**. Se o idioma do Windows não estiver disponível, o Traduz usa inglês.
- O painel permite revisar seleções que deixariam um emoji ou acento incompleto e trechos de editores web com links ou menções. O limite de campos nativos é conferido novamente antes da escrita.
- A conferência de português e inglês reconhece horários com indicação de manhã ou tarde. Os dias úteis no plural também entram na conferência.
- O Traduz confere de novo a seleção depois de validar a conta. Se o editor perder o foco durante a inserção, abra **Última tradução** para comparar o original e o resultado antes de tentar de novo.
- Quando a cópia é a única fonte do texto, você confere o trecho inteiro antes de enviá-lo ao ChatGPT. **Esc** cancela. A nova cópia pode permanecer na área de transferência.
- As verificações de sentido usam o idioma detectado. O painel distingue avisos da tradução, da conferência e da correção, inclusive quando uma negação pode ter desaparecido.
- **Última tradução** preserva a comparação em andamento. Com o foco em um dos textos, **Ctrl + C** copia a seleção ou o texto inteiro se nada estiver selecionado.
- Ao percorrer idiomas com as setas, as opções intermediárias deixam de trocar os outros idiomas de lugar. Uma sessão recusada exige nova autorização, sem reenviar a tradução.

### Antes de usar

O programa requer Windows x64 e .NET Framework 4.8. A tradução online exige internet e uma conta elegível do ChatGPT. Para atualizar, feche a cópia anterior. A compilação portátil é sem assinatura. Confira a [compatibilidade](https://github.com/PedroTuunelis/Traduz/blob/main/docs/COMPATIBILITY.md) e verifique o ZIP antes de abrir. Consulte o [guia](docs/GUIDE.md) e as [orientações de privacidade](docs/PRIVACY.md).

A detecção automática pode errar em textos curtos ou multilíngues. Os avisos sobre negações, prazos e unidades cobrem principalmente português, inglês e espanhol. Confira dados importantes antes de enviar. A entrada automática depende da acessibilidade e das permissões do editor.

<details>
<summary>Release candidate history in Portuguese · Histórico das versões candidatas</summary>

### Mudanças da RC14

- O balão com o T em forma de seta voltou nas cores da RC13. O ícone e os cabeçalhos usam o mesmo desenho da RC12.
- Em **Preferências → Idiomas**, escolha um idioma principal e dois secundários. O padrão continua português brasileiro com espanhol e inglês na bandeja.
- A lista ganhou francês, alemão, italiano, chinês simplificado, japonês, coreano, russo, árabe, hindi e holandês. O exercício local acompanha as três escolhas.
- O histórico distingue o idioma principal e o destino de cada pedido. A conferência de uma tradução anterior conserva o idioma principal daquela versão.
- A detecção depende do modelo. Os avisos sobre datas, negações e unidades têm cobertura maior para português, inglês e espanhol. Revise dados importantes antes de enviar.

### Mudanças da RC13

- A nova identidade visual destaca a tradução em marfim sobre ameixa. Frases curtas ficam centralizadas. Trechos longos se alinham à esquerda. A área de comandos acompanha o tema do Windows.
- Em **Ajustes**, o traço coral identifica o tom em uso. As mudanças aparecem sobre um fundo discreto e a versão de referência fica junto do trecho traduzido.
- No menu, use as setas para cima e para baixo para navegar e as laterais para escolher o idioma. Atalhos compridos têm espaço próprio quando a largura disponível diminui.
- A prática, a conta, os avisos e as preferências usam os mesmos elementos de leitura e de ação. Os avisos distinguem confirmação, progresso, cancelamento e falha. A animação respeita as preferências do Windows.
- O Traduz mantém o atalho único, as escolhas salvas e as regras de confirmação do campo da RC12.

### Mudanças da RC12

- A tradução ocupa o centro do painel. Abra **Ajustes** para comparar versões ou mudar o tom. Durante um ajuste, **Cancelar** mantém a versão anterior disponível.
- O menu mostra o atalho e o idioma de destino. As preferências começam pelo atalho e pelo tom. A prática reconhece o atalho configurado sem consumir a franquia.
- Se o editor ignorar a escrita e mantiver o original nas leituras seguintes, o resultado abre no painel. O Traduz não repete a inserção. Campos lentos têm mais tempo para responder.
- A cópia de recuperação fica bloqueada quando o conteúdo anterior não pode ser restaurado como texto simples. Uma troca de conta durante a leitura impede que a versão anterior seja inserida.
- O histórico distingue resultados simultâneos e preserva as escolhas ao retomar a revisão. Falhas de seleção não forçam uma nova conexão.
- O motor reduz as leituras do cofre e as alocações durante o processamento da resposta. A revisão automática sinaliza certas perdas de negação. Confira sempre as instruções antes de enviar.

### Mudanças da RC11

- Um único atalho global. O padrão é **Insert**. Para trocar, clique na tecla no alto do menu. As preferências de atalho existentes são preservadas.
- O menu mostra o estado do Traduz e permite escolher entre espanhol e inglês. As preferências foram divididas em Geral, Tradução e Sistema.
- **Ajustes** reúne os tons, as alternativas e os comandos para corrigir ou copiar o original. O painel preserva a versão escolhida quando é recolhido.
- Use **Última tradução** para retomar o painel e a função Desfazer do editor para reverter uma substituição. Os antigos atalhos de foco, idioma, correção e restauração foram retirados.

### Correções da RC10

- Se o foco aparecer em outro grupo da página, o Traduz confere de novo o editor da seleção, inclusive depois que você solta o atalho. Só substitui com foco direto, seleção e contexto confirmados.
- Se o foco permanecer separado, uma cópia nova idêntica pode confirmar a leitura. Quando a cópia estiver indisponível, confira a amostra e use **Traduzir** ou repita o atalho. **Esc** cancela. Nessas duas alternativas, o resultado aparece no painel.
- O Traduz compara a posição da seleção no mesmo editor ao trocar de modo, inclusive em trechos longos. A seleção de outra ocorrência da mesma palavra continua bloqueando a operação.

### Correções da RC9

- Em caixas do Chromium e Electron, o foco pode aparecer primeiro no grupo que envolve o editor. O Traduz compara o trecho e a posição visível no documento e no próprio editor. Se o foco continuar no grupo, abre a tradução no painel sem copiar nem escrever.
- A substituição continua exigindo foco direto no editor e nova confirmação da seleção. Se o foco passar para outro campo durante a leitura, a operação é interrompida.

### Correções anteriores da RC8

- O Traduz procura o controle interno em foco se a acessibilidade informar apenas a janela do Electron. Confere a ligação entre janela, processo e área de texto.
- Se faltar a seleção em um controle compatível, pode usar Ctrl + C uma vez, validar a nova cópia e abrir o resultado no painel. A área de transferência e o histórico do Windows podem mudar. Veja [Privacidade](docs/PRIVACY.md).
- A recuperação fica bloqueada em senhas identificadas, seleção vazia confirmada, mudança de origem ou cópia concorrente. Há aplicativos que não expõem seleção nem permitem a cópia.

### Mudanças anteriores da RC7

- Seleção com nova leitura limitada em caso de falha temporária. Uma mudança de destino ainda bloqueia a escrita. Se a inserção ou o desfazer ficar incompleto e o app detectar o corte, o painel oferece os dois textos.
- Desfazer considera o que o editor realmente inseriu quando a diferença consiste apenas em espaços aceitos pela conferência. Continua exigindo seleção, localização e contexto compatíveis.
- Novos avisos para possíveis alterações de negação, prazos, dias, multiplicadores, unidades e domínios. A conferência reconhece padrões frequentes, sobretudo em português, espanhol e inglês. Revise nomes e sentido mesmo sem aviso.
- Consulta antecipada de modelos, preferências utilizáveis enquanto o catálogo carrega e cancelamento local durante a renovação da sessão. Uma falha temporária pode oferecer **Tentar de novo**. Nenhuma tradução é repetida automaticamente.
- Diagnóstico separa pedidos ao ChatGPT de resultados reutilizados. O menu recolhe o painel. A partir da RC11, use **Última tradução** para voltar a ele.
- O tom Natural pode ser escolhido mesmo com outro padrão. As diferenças entre versões aparecem destacadas até 4.096 caracteres e 384 palavras ou blocos de pontuação por texto. Acima desses limites e em alto contraste, o painel usa texto simples.
- Prática local com duas frases, acessível também pela bandeja. O código inclui testes do fluxo de distribuição, da atualização com backup e da recusa de pacotes sem assinatura.

### Medições da RC7

Com GPT-6.2 Sol em esforço baixo, foram concluídos 16 pedidos com exemplos fictícios. Onze foram de português para espanhol, dois para inglês e três de outras línguas para português. Todos seguiram a direção esperada. A duração do motor variou de 1,27 a 1,85 segundo, com mediana de 1,42 segundo. Só para espanhol, a mediana foi 1,53 segundo.

O catálogo já estava carregado. A medição inclui a requisição e a validação da resposta, sem o tempo de seleção e edição. É uma amostra pequena em uma máquina. Um alerta indevido sobre a tradução de quinta-feira em francês foi corrigido e as respostas foram reavaliadas localmente.

O laboratório usa controles Win32 e WebView2. A entrada de teclado para substituição é simulada. O comportamento final em cada versão de Slack, Teams, navegadores e Pesquisa do Windows requer teste no aplicativo. Campos protegidos, elevados ou sem suporte a acessibilidade podem recusar o atalho.

</details>
