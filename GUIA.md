# Traduz · Quick guide

[Português](#português) · [Privacy](PRIVACIDADE.md) · [Support](SUPORTE.md)

## Verify and update

Use Windows x64 with .NET Framework 4.8. Look in [Releases](https://github.com/PedroTuunelis/Traduz/releases) for `Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip` and `SHA256SUMS.txt`. **The executable is unsigned.** You can also inspect `Traduz-1.0.0-fontes.zip` or [build the project](https://github.com/PedroTuunelis/Traduz#build-from-source) if there is no release.

In the download folder, run this PowerShell command.

```powershell
Get-FileHash .\Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip -Algorithm SHA256
```

Compare all 64 digits with the entry for that exact ZIP in a trusted copy of `SHA256SUMS.txt`. A match checks file integrity. It cannot identify the publisher. Stop if the reference is missing, the hash differs or Windows blocks the program. Follow your organization's policy.

Extract all six files together in a dedicated local folder. Start **Traduz.exe** from there. To update, check the installed version in **About Traduz**, exit the app, keep a backup and verify the new ZIP using its actual filename. Follow the [update procedure](https://github.com/PedroTuunelis/Traduz/blob/main/publicacao/ATUALIZACAO.md). Use the unsigned option only for an unsigned installation. In PowerShell 7.2+ at the source root, set the three variables below to your trusted ZIP hash, installation folder and new ZIP path. Review the preview before repeating with <code>-Aplicar</code>.

~~~powershell
.\publicacao\Atualizar.ps1 -AceitarSemAssinatura -SHA256Zip $hash -Pasta $installation -Zip $zip
~~~

## Try the shortcut

1. On first launch, confirm your primary language, two targets and shortcut. Choose **Save and practice**. Try replacing a draft and reading a message. You can repeat **Practice shortcut** in the tray. Use **Esc** to exit. Both examples run locally without credits.
2. For real text, choose **Continue with ChatGPT** and authorize an eligible account in your browser. Internet is required. Check **Manage usage** for your plan or credits.
3. In **Preferences → Languages**, select a primary language and two targets. Choosing a language already assigned swaps positions. **Interface language** changes menus independently. The 13 choices are Arabic, Brazilian Portuguese, Dutch, English, French, German, Hindi, Italian, Japanese, Korean, Russian, Simplified Chinese and Spanish.
4. Choose a target in the tray near the clock. If English is primary and Spanish is active, “Can we meet on Friday?” goes to Spanish. A French reply goes to English. Short or mixed-language text can be ambiguous.
5. Select a sentence and press **Insert**. Release the keys and keep the selection in place. To change the shortcut, click the key at the top of the menu and save a combination such as **Ctrl + Shift + E**. Pause to release the shortcut.

## Read, compare and recover

- **Draft.** Automatic replacement requires a verified selection and field. Both texts must fit on one line within 512 UTF-16 units each. Some characters take two units. Check the field before retrying or sending.
- **Reading.** Received messages, multiple lines and uncertain edits go to the panel when the text can be verified. Normal input accepts up to 6,000 UTF-16 units. Check both languages and wait for the full result even if text appears progressively.
- **Clipboard.** A compatible app may receive one simulated **Ctrl + C**. If the copy is the only source, check the full preview before confirming. **Esc** cancels the request. The copy may remain in clipboard history and formatting may be lost.
- **Review.** Open **Last translation** or **Resume**. Compare versions, adjust tone, check the meaning in your primary language or use **Correct original**. New requests may use credits. **Ctrl + C** or **Ctrl + Insert** copies the selection, or the whole focused text when nothing is selected.
- **Recovery.** Use undo only when Traduz can verify the edit. Otherwise check your editor's undo command or use **Copy original**. After a partial insertion, inspect what was actually written first.

## More options

Open **Preferences → More options**. Save this window separately. All extra shortcuts and rules start off.

- **Per-app profiles** apply to an executable name such as `Discord.exe`. Set a target different from your primary language, tone and context, then click **Apply profile** and **Save**. Pick an existing app to edit or remove it. A browser profile covers every tab. Only the settings affect the translation. The executable name stays local.
- **Second target language** overrides the active target and any app rule for one selection. The tone and context still apply. If the target in a rule becomes your primary language, the tray target is used instead. Text in another language still goes back to your primary language.
- **Review before replacing** shows the result before writing. Review it, then select **Replace** or repeat the same shortcut. Press **Esc** to cancel. If a preview cannot fit in full, use the panel to copy the result manually.
- **Clipboard** only reads on its own shortcut. Review the complete text and click **Translate**. It uses your general settings and opens the result in the panel without pasting. A changed or protected copy may be refused.
- **Reduce reasoning effort for simple texts** keeps the selected model. It only lowers higher effort settings when supported.
- Enable temporary history in preferences. Use **Temporary history → Search history** in the tray to find an original or translation among up to six items for five minutes. Pausing clears them.

Use **Adjust** on the panel to select a source and target and choose **Translate again**. This makes a new request without editing the draft. While reading, a partial preview cannot be copied. **Undo** is offered for up to 15 seconds only on verifiable plain Windows Edit controls. Typing or a focus change can invalidate it. For other editors use their native undo or **Copy original**.

The glossary accepts one term per line, up to 600 characters in total. Automatic effort is optional for simple requests on the selected model. Diagnostics separate new requests from reused results. Exit keeps the session. To remove access use **ChatGPT account** to disconnect, then follow [Privacy](PRIVACIDADE.md).

## Português

### Verificar e atualizar

No Windows x64 com .NET Framework 4.8, procure em [Releases](https://github.com/PedroTuunelis/Traduz/releases) o arquivo `Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip` e a lista `SHA256SUMS.txt`. **O executável não tem assinatura digital.** Para examinar o código, procure `Traduz-1.0.0-fontes.zip`. Sem publicação, [compile o projeto](https://github.com/PedroTuunelis/Traduz#build-from-source).

Na pasta do download, execute no PowerShell o comando abaixo.

```powershell
Get-FileHash .\Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip -Algorithm SHA256
```

Compare os 64 dígitos com a linha do mesmo ZIP em uma cópia confiável de `SHA256SUMS.txt`. A igualdade confirma a integridade em relação à referência. A identidade do editor continua sem comprovação. Se faltar a referência, o valor divergir ou o Windows bloquear o programa, pare. Em ambiente corporativo, consulte a TI.

Para atualizar, veja a versão em **Sobre o Traduz**, saia do aplicativo, guarde uma cópia de segurança e confira o novo ZIP usando o nome correspondente. Siga o [procedimento de atualização](https://github.com/PedroTuunelis/Traduz/blob/main/publicacao/ATUALIZACAO.md). A opção `-AceitarSemAssinatura` só vale para instalações sem assinatura. Confira a simulação antes de usar `-Aplicar`.


Na raiz dos fontes, use PowerShell 7.2 ou superior. Defina as três variáveis com o hash de referência, a pasta instalada e o caminho do ZIP novo.

~~~powershell
.\publicacao\Atualizar.ps1 -AceitarSemAssinatura -SHA256Zip $hash -Pasta $pasta -Zip $zip
~~~

## Idioma do aplicativo

O Traduz segue o idioma de exibição do Windows sempre que você inicia o programa. Se ele não estiver entre as 13 opções, a interface abre em inglês. Para mudar, abra **Preferências → Idiomas → Idioma da interface**. Na interface em inglês, siga **Preferences → Languages → Interface language**. Os nomes das opções aparecem no próprio idioma.

Escolha um idioma e clique em **Salvar** para aplicar na hora. Selecione **Usar idioma do Windows** para voltar ao modo automático. O idioma da interface não altera os idiomas de tradução, o tom nem os termos do glossário.

## Primeira tradução

1. Extraia os seis arquivos juntos em uma pasta local dedicada e abra **Traduz.exe**.
2. No primeiro uso, confirme o idioma principal sugerido pelo Windows, dois destinos e o atalho. Escolha **Salvar e praticar**. Os dois exemplos locais são gratuitos. Para repetir, abra **Praticar atalho** na bandeja. **Esc** encerra o exercício.
3. Para traduzir outros textos, escolha **Continuar com ChatGPT** e autorize uma conta elegível no navegador. É preciso internet. Consulte **Gerenciar uso** para conferir franquia ou créditos.
4. Escolha um destino no menu. Com o Windows em português, os destinos sugeridos são espanhol e inglês. Para trocar o atalho, clique na tecla no topo do menu, pressione a nova combinação e salve. Se outra cópia já estiver aberta, use o ícone dessa cópia.
5. Selecione uma frase fictícia como “Dá para mudar a reunião para sexta?” e aperte **Insert** ou seu atalho personalizado. Solte a tecla e mantenha a seleção até o resultado. Revise antes de enviar.

Em **Preferências → Idiomas**, escolha o idioma principal, os dois idiomas secundários e clique em **Salvar**. Se escolher um idioma que já está em outra posição, o Traduz troca os dois de lugar. A bandeja permite alternar entre os dois destinos sem abrir as preferências.

Textos no idioma principal vão para o secundário ativo. Textos em qualquer outro idioma vão para o principal. Por exemplo, com francês como principal e japonês selecionado, uma frase em francês vai para japonês e uma mensagem em alemão vai para francês. A detecção de palavras isoladas ou de frases multilíngues pode ser ambígua.

As 13 opções são português brasileiro, espanhol, inglês, francês, alemão, italiano, chinês simplificado, japonês, coreano, russo, árabe, hindi e holandês.

- **Rascunho** · Em campo editável confirmado, o app tenta substituir apenas a seleção, uma única vez. A entrada automática é limitada a uma linha de até 512 unidades UTF-16, tanto no original quanto no resultado. Certos caracteres ocupam duas unidades.
- **Leitura** · Mensagens recebidas, trechos com várias linhas e destinos incertos vão para o painel, desde que a seleção esteja confirmada. O máximo da entrada normal é 6.000 unidades UTF-16. Se o Traduz não puder conferir o texto, a operação é interrompida.
- **Revisão** · Use **Ajustar** no aviso ou **Última tradução** na bandeja. No painel, abra **Ajustes** para ver os tons. Escolha Natural, Profissional, Informal, Direto ou Outra versão. Use as setas para rever as versões. **Corrigir original** mostra uma revisão no idioma de origem. **Copiar original** recupera o texto selecionado. As mudanças aparecem destacadas em textos curtos. Clique em **Copiar** para usar a versão escolhida. No texto da tradução ou da comparação, **Ctrl + C** e **Ctrl + Insert** copiam o trecho selecionado ou o texto inteiro daquele campo quando nada está selecionado. Os ajustes preservam seu rascunho.
- **Recuperação** · Se o app detectar que só parte do texto entrou, escolha **Copiar original** para recuperar o rascunho ou copie a versão completa. Se a janela mudou durante a inserção, **Última tradução** permite comparar o original e a tradução. Confira o campo antes de substituir qualquer coisa.

Se o Windows só identificar a janela, o Traduz procura o controle interno com foco. Em aplicativos compatíveis, se a leitura falhar, ele pode usar **Ctrl + C** automaticamente para recuperar o trecho e mostrar a tradução no painel. A cópia pode entrar no histórico do Windows. A restauração do texto anterior é limitada e pode perder formatação. Consulte [Privacidade](PRIVACIDADE.md).

Quando a cópia é a única fonte do texto ou o foco está fora do editor e a cópia falha, o Traduz pede confirmação. Confira a **prévia inteira** antes de repetir o atalho ou clicar em **Traduzir**. Se o texto estiver errado, pressione **Esc**. Quando a seleção não puder ser conferida de outra forma, a cópia fica na área de transferência mesmo se você cancelar. Se a prévia não couber ou contiver caracteres que impedem a leitura, selecione um trecho menor.

## Atalho principal

**Insert** traduz a seleção. Se você já escolheu outra combinação, o Traduz mantém a preferência. Clique na tecla no topo do menu para trocar ou restaurar o padrão. Em teclados sem Insert, experimente **Ctrl + Shift + E**.

Enquanto o Traduz estiver ativo com Insert, a tecla sozinha deixa de alternar a sobrescrita em editores. Para liberar a tecla, pause o Traduz ou escolha outra combinação. **Ctrl + Insert** e **Shift + Insert** continuam disponíveis.

Use **Cancelar** ou **Esc** antes que a escrita comece. Use **Desfazer** quando o Traduz conseguir confirmar a edição. Caso contrário, confira a função Desfazer do editor ou use **Copiar original**. Para revisar uma tradução que saiu do idioma principal, escolha **Conferir** no painel. O comando mostra o idioma de retorno da versão aberta.

## Mais opções

Abra **Preferências → Mais opções**. Essa janela é salva separadamente. Os atalhos extras e as regras começam desligados.

- Em **Perfis por aplicativo**, digite o executável, como `Discord.exe`. Escolha um destino diferente do idioma principal, o tom e o contexto. Clique em **Aplicar perfil** e **Salvar**. Selecione um aplicativo da lista para editar ou remover. No navegador a regra vale para todas as abas. O nome do executável fica no computador.
- O atalho de **Segundo destino** tem prioridade sobre a bandeja e a regra do aplicativo para aquela seleção. O tom e o contexto continuam valendo. Se o destino do perfil virar o idioma principal, prevalece a bandeja. Outros idiomas continuam voltando para o principal.
- **Revisar antes de substituir** mostra o resultado antes da troca. Confira e clique em **Substituir** ou repita o mesmo atalho. Use **Esc** para cancelar. Se a prévia não couber inteira, copie o resultado pelo painel.
- O atalho de **Área de transferência** mostra o texto copiado. Confira o conteúdo inteiro e clique em **Traduzir**. Ele usa as preferências gerais e abre o resultado no painel, sem colar. Uma cópia alterada ou protegida pode ser recusada.
- **Reduzir o esforço em textos simples** mantém o modelo escolhido. Só reduz níveis de esforço mais altos quando o modelo permitir.
- Ative o histórico temporário nas preferências. Use **Histórico temporário → Buscar no histórico** na bandeja para procurar o original ou a tradução. São até seis itens por cinco minutos. Pausar apaga esses itens.

Em **Ajustes** no painel, escolha origem e destino e clique em **Traduzir novamente**. O novo pedido mantém o rascunho. A prévia progressiva da leitura não permite copiar resultados incompletos. **Desfazer** aparece por até 15 segundos em campos simples do Windows que permitem conferir a alteração. Digitar ou trocar de foco pode invalidar a ação. Nos outros editores, use o comando de desfazer do próprio aplicativo ou **Copiar original**.

Confira os idiomas de origem e destino no painel. Na leitura progressiva, aguarde o resultado completo antes de usar o texto. Para pedidos simples, você pode ativar o esforço automático no modelo escolhido.

## Personalização e saída

O padrão é Natural, espanhol neutro e GPT-6.2 Sol com esforço baixo. Se o plano não disponibilizar essa combinação, selecione uma combinação oferecida em **Preferências**. O glossário aceita termos a preservar, um por linha, até 600 caracteres. Use **Última tradução** ou **Retomar** se clicar fora do painel. O histórico opcional mantém até seis itens recentes.

**Diagnóstico** separa as traduções pelo ChatGPT das reutilizadas em memória. A mediana representa o tempo central. O p95 indica o tempo em que 95% dos resultados do grupo ficam prontos ou menos. A consulta ao catálogo e o início da resposta fazem parte do tempo do motor.

**Pausar** libera o atalho. **Sair** encerra o aplicativo e mantém a conta conectada. Para encerrar o acesso, use **Conta ChatGPT → Desconectar**. Antes de mover ou remover a pasta, desative a inicialização com o Windows. Para apagar os dados, siga [Privacidade](PRIVACIDADE.md).

Consulte [Suporte](SUPORTE.md) para situações de erro e [Notas](NOTAS.md) para os limites conhecidos.
