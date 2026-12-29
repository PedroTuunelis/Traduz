# Compatibility / Compatibilidade

[English](#english) · [Português](#português) · [Matrix / Matriz](#matrix--matriz) · [Lab / Laboratório](#lab--laboratório)

## English

**Try a disposable draft first.** A browser can expose text differently on each site. A new editor, browser update or accessibility setting can change the result. Never send a draft until you have checked it. See the [guide](GUIDE.md) for clipboard and recovery limits.

The [matrix](#matrix--matriz) tracks eight separate checks. **L** means a limited local result described below, **?** means the run was inconclusive and **·** means pending. No row has passed the entire shortcut-to-recovery workflow. A blank test history says nothing about whether a particular app works.

### Manual checks

Use synthetic text and a test profile with permission to use the translation service. Real requests can consume credits. Keep drafts unsent. For each result, record the date, Traduz build, Windows build, app version, exact surface, language pair and whether the clipboard fallback appeared.

1. **Selection and replacement.** In `👋 Oi, Oi!`, select the second `Oi` backwards. Press **Insert**. Check that only the selected word changes, once. Repeat on the first word. A caret alone and a password field must yield no text.
2. **Cancellation and focus.** Press **Esc** while a translation is pending. Repeat and switch to a second draft or change the selection before completion. Neither draft should be changed or sent.
3. **Emoji and formatting.** Try `👩🏽‍💻`, a flag and accented text. Check the surrounding characters. Select across a link, mention or bold boundary. Record safe refusal or preview separately from a successful edit that preserved formatting.
4. **Reading and recovery.** Select a received message or read-only passage. Check the panel and verify the original and any open draft are intact. After a verified edit, test **Undo** and check the whole draft. Change the draft before a second undo attempt and check that newer edits survive. If undo is unavailable, check **Copy original** separately.

## Matrix / Matriz

| App / Surface · Aplicativo / Área | Select / Seleção | Replace / Troca | Esc | Emoji | Format / Formato | Read / Leitura | Focus loss / Perda de foco | Recover / Recuperação |
|---|---|---|---|---|---|---|---|---|
| Discord desktop | · | · | · | · | · | · | · | · |
| WhatsApp desktop | · | · | · | · | · | · | · | · |
| Telegram Desktop | · | · | · | · | · | · | · | · |
| Slack desktop | · | · | · | · | · | · | · | · |
| Chrome | · | · | · | · | · | · | · | · |
| Edge · local HTML | L | L | · | L | L | L | L | · |
| Firefox · local HTML | ? | · | · | ? | ? | ? | · | · |
| Word desktop | · | · | · | · | · | · | · | · |
| Outlook desktop | · | · | · | · | · | · | · | · |
| Teams desktop | · | · | · | · | · | · | · | · |
| Google Docs | · | · | · | · | · | · | · | · |
| VS Code | · | · | · | · | · | · | · | · |
| GitHub · comment / comentário | · | · | · | · | · | · | · | · |
| Reddit · reply / resposta | · | · | · | · | · | · | · | · |
| X · post | · | · | · | · | · | · | · | · |
| Instagram Web · DM | · | · | · | · | · | · | · | · |
| Notepad / Bloco de Notas | L | L | · | L | · | · | · | L |
| Other native apps / Outros aplicativos nativos | · | · | · | · | · | · | · | · |
| WinForms TextBox | L | · | · | L | · | L | · | · |
| WinForms RichTextBox | L | L | · | L | · | · | · | L |

## Português

**Comece com um rascunho descartável.** Cada site pode expor o texto de um jeito, mesmo no mesmo navegador. Uma atualização ou opção de acessibilidade pode mudar o resultado. Confira o texto antes de enviar. O [guia](GUIDE.md) explica os limites da área de transferência e da recuperação.

Na [matriz](#matrix--matriz), **L** indica um resultado local limitado aos casos abaixo, **?** indica teste inconclusivo e **·** indica pendência. Nenhuma linha passou pelo fluxo completo do atalho à recuperação. Uma pendência não indica incompatibilidade.

### Testes manuais

Use textos fictícios e um perfil de teste autorizado para o serviço. Pedidos reais podem consumir créditos. Não envie os rascunhos. Registre data, versões do Traduz, Windows e aplicativo, campo testado, par de idiomas e uso de cópia de recuperação.

1. **Seleção e troca.** Em `👋 Oi, Oi!`, selecione o segundo `Oi` de trás para frente. Pressione **Insert**. Confira se só a palavra marcada mudou, uma única vez. Repita com a primeira. O cursor sem seleção e o campo de senha não devem fornecer texto.
2. **Cancelamento e foco.** Aperte **Esc** durante o pedido. Repita e mude de rascunho ou altere a seleção antes da resposta. Os dois rascunhos devem permanecer intactos e sem envio.
3. **Emojis e formatação.** Teste `👩🏽‍💻`, uma bandeira e acentos. Confira os caracteres ao redor. Selecione um trecho que atravesse um link, uma menção ou palavras em negrito. Diferencie recusa segura, prévia e troca com formatação preservada.
4. **Leitura e recuperação.** Selecione uma mensagem recebida ou um trecho somente leitura. Confira o painel, o original e o rascunho aberto. Após uma troca confirmada, teste **Desfazer** e confira todo o texto. Em outra tentativa, edite o rascunho antes de desfazer e confira se a edição recente foi preservada. Se a restauração não estiver disponível, teste **Copiar original** separadamente.

## Lab / Laboratório

**2026-12-28 · Windows 11 x64 26H2, 26300.10251 · Traduz 1.0.0.17**

These results apply to the tested build. Repeating the steps on `main` tests the current source.

Os resultados correspondem à compilação testada. Ao repetir o roteiro em `main`, você testa o código atual.

### Foreground integration / Integração em primeiro plano

The tests below used the selection, translation and replacement code with invented text and a connected account. The harness called these components directly and blocked the clipboard fallback. Cancellation was exercised programmatically before sending. The installed global shortcut, physical Esc key and one-click Traduz undo were tested separately in simulations.

- **Notepad 11.2609.11.0** initially corrupted a burst of Unicode keystrokes. After switching to a single native RichEdit replacement, the saved UTF-8 file matched “Can we talk tomorrow? 😊” exactly. The editor’s own undo restored “Podemos conversar amanhã? 😊” in one step. A separate Windows test verified replacement of the second duplicate in a multiline RichTextBox.
- **Edge 159.0.4402.78** replaced the same selection inside a local textarea with both surrounding markers intact. Reading “See you Friday!” returned “Até sexta!” without editing. The formatted sample went to read-only mode. A timed focus change blocked the stale selection twice after a fix. One independently triggered focus change was inconclusive. These results do not certify individual websites.

Estes testes usaram o código de seleção, tradução e substituição com textos fictícios e conta conectada. A execução chamou os componentes diretamente e bloqueou a cópia de recuperação. O cancelamento foi acionado por código antes do envio. O atalho global, a tecla Esc e o desfazer do Traduz tiveram testes separados em simulação.

- **Bloco de Notas 11.2609.11.0** apresentou texto corrompido com a sequência de teclas Unicode. Após a troca por uma única edição nativa no RichEdit, o arquivo UTF-8 salvo continha exatamente “Can we talk tomorrow? 😊”. O desfazer do editor recuperou “Podemos conversar amanhã? 😊” em uma ação. Outro teste do Windows confirmou a troca da segunda ocorrência em um RichTextBox com várias linhas.
- **Edge 159.0.4402.78** substituiu a mesma frase em um campo de texto local preservando os dois marcadores laterais. A leitura de “See you Friday!” retornou “Até sexta!” sem alterar a mensagem. A amostra formatada ficou em modo de leitura. A mudança de foco temporizada bloqueou a seleção antiga em duas repetições após a correção. Outra tentativa de mudança de foco por clique foi inconclusiva. Esses resultados não homologam sites individuais.

### Isolated tests / Testes isolados

- **Edge 159.0.4402.78.** One run with renderer accessibility enabled passed all seven local HTML cases. Repeats did not consistently expose the focused control to Windows UI Automation. Treat these results as provisional. Cases 0–1 distinguished two identical words after an emoji, 2 read a formatted message with an emoji, 3 withheld edit permission for mixed formatting, 4 blocked a password, 5 read a read-only field and 6 found an empty selection.
- **Firefox 162.0.2.** The first-run terms dialog held focus. The page could change its title without exposing its selection. No terms were accepted.
- **WinForms.** In a hidden TextBox, Traduz distinguished repeated words after an emoji, checked the result of an edit made by the control itself, rejected a mismatched result and read a selection in a read-only field. The RichTextBox exposed the selection and an empty caret, without confirming editability.
- **Scope.** The browser probe uses `Campo.LerOrigem` on the focused descendant of the isolated window. It does not exercise global focus detection, the shortcut, real insertion, clipboard or translation service. [WebView2](../tests/WebReading.cs) and [simulated workflows](../tests/TranslationFlow.cs) are separate tests. They cannot certify a website or a desktop client.

### Resultados em português

- **Edge 159.0.4402.78.** Com a acessibilidade do renderizador ativada, uma execução passou nos sete casos em HTML local. Nas repetições, a Automação da Interface do Windows nem sempre expôs o controle em foco. O resultado é provisório. Os casos 0–1 distinguiram duas palavras iguais depois de um emoji, 2 leu uma mensagem formatada com emoji, 3 impediu edição com formatação mista, 4 bloqueou uma senha, 5 leu um campo somente leitura e 6 reconheceu o cursor sem seleção.
- **Firefox 162.0.2.** A tela inicial de termos reteve o foco. A página mudou de título sem expor a seleção. Nenhum termo foi aceito.
- **WinForms.** Em um TextBox invisível, o Traduz distinguiu palavras repetidas após um emoji, conferiu a edição feita pelo próprio controle, rejeitou um resultado divergente e leu uma seleção em um campo somente leitura. O RichTextBox expôs o trecho e o cursor sem seleção, sem confirmar permissão de edição.
- **Alcance.** A sonda usa `Campo.LerOrigem` no controle em foco da janela isolada. Não exercita detecção global de foco, atalho, inserção real, área de transferência ou serviço de tradução. Os testes de [WebView2](../tests/WebReading.cs) e [fluxos simulados](../tests/TranslationFlow.cs) são independentes. Não homologam sites nem aplicativos de desktop.

### Reproduce the isolated tests / Reproduzir os testes isolados

Run from the project root in PowerShell on Windows x64. Use a disconnected test machine for strict network isolation. Browser tests create disposable profiles under `resultados-prep-lab/` and require the corresponding browser in its default location. Run one at a time. An incomplete run exits with a nonzero code.

Na raiz do projeto, use o PowerShell no Windows x64. Para garantir isolamento de rede, use uma máquina de teste desconectada. Os testes criam perfis descartáveis em `resultados-prep-lab/` e exigem o navegador no caminho padrão. Execute um por vez. Uma execução incompleta retorna código diferente de zero.

```powershell
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force bin\prep-lab | Out-Null
$refs = @('System.Net.Http','System.Security','System.Web.Extensions','System.Windows.Forms','System.Drawing') |
    ForEach-Object { "/r:$_.dll" }
$refs += @('UIAutomationClient','UIAutomationTypes','WindowsBase') |
    ForEach-Object { "/r:$fx\WPF\$_.dll" }
& "$fx\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x64 @refs /out:bin\prep-lab\Compatibility.exe src\TextField.cs src\Languages.cs src\TranslationEngine.cs src\Account.cs tests\IsolatedDesktop.cs tests\Compatibility.cs
if ($LASTEXITCODE) { throw "Compilation failed / Falha na compilação" }
.\bin\prep-lab\Compatibility.exe Win32
.\bin\prep-lab\Compatibility.exe Edge
.\bin\prep-lab\Compatibility.exe Firefox
```
