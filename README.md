# Traduz

[Português](#português) · [Release notes](NOTAS.md) · [Privacy](PRIVACIDADE.md) · [MIT license](LICENSE.txt)

**Select text and press Insert.** Traduz runs in the Windows tray. It can replace a draft in a verified text field or show a translation beside a message you are reading. You decide when to send it.

![An original sentence and two Spanish translations in the Traduz review panel](docs/traduz.png)

## Get started

You need Windows x64, .NET Framework 4.8, internet access and an eligible ChatGPT account. Traduz is free. Translations and revisions can use your ChatGPT allowance or credits.

1. Look for the signed portable ZIP in [Releases](https://github.com/PedroTuunelis/Traduz/releases). Extract all six files, check the digital signature of **Traduz.exe** and open it. If the release is unavailable, [build from source](#build-from-source).
2. Choose **Continue with ChatGPT** and authorize access in your browser. Open **Practice shortcut** in the tray menu to try two examples locally without using your quota.
3. In **Preferences → Languages**, choose your primary language and two translation targets. The defaults are Brazilian Portuguese, Spanish and English. For an English draft in a Spanish conversation, set English as primary and select Spanish in the tray.
4. Select a short draft and press **Insert**. Select a received message in another language and use the same shortcut to read it in your primary language. **Esc** cancels a pending request. **Last translation** reopens the comparison.

The interface follows the Windows display language and falls back to English. To override it, choose **Preferences → Languages → Interface language** and save. This setting is independent of translation targets. Available interfaces include Arabic, Brazilian Portuguese, Dutch, English, French, German, Hindi, Italian, Japanese, Korean, Russian, Simplified Chinese and Spanish.

### Before sharing text

Traduz sends the selected text and matching glossary terms to OpenAI for translation. Only use text you have permission to share. Some editors require a clipboard copy. When that copy is the only source, review the entire selection before confirming. The copied text can remain on the clipboard even if you cancel. Check important details before sending. If the field or selection cannot be verified, Traduz may show a review panel or stop.

### Build from source

Run these commands from a reviewed checkout in PowerShell on Windows.

```powershell
.\Build.ps1
.\bin\Traduz.exe
```

For offline tests, run `.\Build.ps1 -Test -WindowsTest -MenuTest`. The [development guide](CONTRIBUTING.md) and [support instructions](SUPORTE.md) are in Portuguese.

## Português

**Selecione uma frase. Aperte Insert. Continue na conversa.**

Tradutor para Windows que distingue o rascunho que você está escrevendo da mensagem que recebeu. Feito por **Tuunelis** em C# e WinForms.

[Guia rápido](GUIA.md) · [Privacidade](PRIVACIDADE.md) · [Como contribuir](CONTRIBUTING.md) · [Design](DESIGN.md) · [Versão e testes](NOTAS.md) · [MIT](LICENSE.txt)

**Versão 1.0.0 · Windows x64 · .NET Framework 4.8**

O Traduz é gratuito. Para traduzir, você precisa de internet e de uma conta elegível do ChatGPT. Cada pedido pode consumir franquia ou créditos.

## Como começar

1. Em [Releases](https://github.com/PedroTuunelis/Traduz/releases), procure o anexo **Traduz-1.0.0-win-x64-portatil.zip**. Se ele ainda não estiver disponível, [compile a partir do código](#experimentar-a-partir-do-código). Os arquivos *Source code* contêm o código do projeto.
2. Extraia os seis arquivos em uma pasta permanente. Confira a assinatura digital de **Traduz.exe** antes de abrir a distribuição portátil. O programa fica perto do relógio do Windows.
3. Clique em **Continuar com ChatGPT** e autorize no navegador. Abra **Praticar atalho** para testar com duas frases locais, sem gastar cota.
4. Selecione seu rascunho e aperte **Insert**. Revise o resultado antes de enviar. Para mudar a tecla ou o idioma, clique no ícone do Traduz.

O [guia rápido](GUIA.md) explica como configurar o glossário, recuperar o original e pausar o atalho.

## Um atalho, dois usos

| Selecione | O que acontece |
| --- | --- |
| Um rascunho no idioma principal | O Traduz usa o destino escolhido na bandeja. Se confirmar o campo e a seleção, substitui o trecho curto e de uma linha. |
| Uma mensagem recebida em outro idioma, fora de um campo editável | O Traduz mostra a tradução no idioma principal. O texto da página permanece intacto. |
| Várias linhas ou um campo incerto | Quando consegue validar o trecho, abre o painel para revisão. Se a seleção mudou, interrompe a operação. |

A interface acompanha o idioma de exibição do Windows. Se ele não estiver entre as 13 opções, o Traduz usa inglês. Para mudar só os menus e avisos, abra **Preferências → Idiomas → Idioma da interface**, escolha uma opção e salve.

Em **Preferências → Idiomas**, escolha um idioma principal e dois secundários entre [13 idiomas](Idiomas.cs). O padrão é português brasileiro com espanhol e inglês na bandeja. Se o texto estiver em qualquer outro idioma, o Traduz tenta identificá-lo e traduz para o principal.

A substituição depende do tipo de campo. O Traduz nunca aciona o envio da mensagem. Para conferir nuances, compare versões, ajuste o tom ou traduza o resultado de volta ao idioma principal. Novos pedidos de IA usam o plano conectado.

Durante um pedido, **Esc** ou **Cancelar** interrompe a espera. Em **Última tradução**, retome a comparação sem solicitar outra resposta. No texto do painel, **Ctrl + C** copia a seleção ou, se nada estiver selecionado, o texto inteiro daquele campo.

## Experimentar a partir do código

No Windows, abra um PowerShell na raiz de uma cópia revisada do projeto.

```powershell
.\Build.ps1
.\bin\Traduz.exe
```

Depois de conectar sua conta, confira o idioma na bandeja. No Bloco de Notas, selecione “Podemos adiar a reunião para sexta?” e pressione **Insert** ou o atalho que você já configurou. Depois, selecione um trecho em outro idioma numa página e compare o comportamento.

![Prática em duas etapas. O rascunho é substituído, a mensagem recebida permanece intacta](docs/pratica.png)

A integração usa [Sign in with ChatGPT para projetos abertos](https://developers.openai.com/siwc/quickstart). A disponibilidade depende da conta. Consulte a [documentação do catálogo](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference). Não é necessário instalar outra ferramenta de IA. Em um computador corporativo, confirme a autorização de TI.

## Por dentro

```mermaid
flowchart LR
  A[Atalho] --> B[Validar seleção]
  B --> C{Resultado temporário?}
  C -->|Sim| D[Verificar conta e seleção]
  C -->|Não| E[Confirmar conta, modelo e seleção]
  E --> F[Responses API]
  F --> G[Conferir resposta e dados]
  G --> H{Pode substituir?}
  D --> H
  H -->|Sim| I[Revalidar campo e inserir uma vez]
  H -->|Não| J[Painel de revisão]
  I -->|Edição recusada ou corte| J
```

- [Seleção](Selecao.cs) e [campo](Campo.cs) usam Windows UI Automation. Se o controle não expuser a seleção e a origem for compatível, o Traduz pode simular Ctrl + C uma vez e conferir [a nova cópia](CopiaRecente.cs). Quando só a cópia informa o texto, o Traduz pede sua confirmação antes de enviá-lo à OpenAI. O resultado aparece só no painel. A cópia pode entrar no histórico do Windows ou substituir o conteúdo anterior, mesmo após cancelar. A escrita usa entrada Unicode.
- [Conta](Conta.cs) guarda a sessão por usuário do Windows. O [motor](Motor.cs) confere o catálogo e só aceita uma resposta final completa. Falhas não disparam novo pedido de tradução automaticamente.
- [Testes](CONTRIBUTING.md) cobrem seleção, cancelamento, interface, autenticação simulada, respostas parciais e integração com WebView2. O [grafo](Grafo.ps1) reúne os resultados e impede o empacotamento completo se faltar uma etapa.
