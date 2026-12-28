# Traduz

[Português](#português) · [Guide](GUIA.md) · [Compatibility](docs/COMPATIBILITY.md) · [Privacy](PRIVACIDADE.md) · [Release notes](NOTAS.md) · [MIT](LICENSE.txt)

**Select a sentence and press Insert.** Traduz can replace a short draft in a verified Windows text field. Select a message you received and read the translation in a separate panel. You always decide when to send your reply.

![Traduz review panel with a translation and its original](docs/traduz-en.png)

**[Download for Windows x64](https://github.com/PedroTuunelis/Traduz/releases)** · [Build from source](#build-from-source) · [Try the practice exercise](docs/pratica-en.png)

<details>
<summary>Watch a draft and a received message in the app</summary>

![Four steps in the local practice exercise, English to Spanish and back](docs/demo.gif)

</details>

## Get started

**Windows x64 · .NET Framework 4.8 · 1.0.0** by Tuunelis

1. [Download from Releases](https://github.com/PedroTuunelis/Traduz/releases) if the portable ZIP is available. **This build is unsigned.** Check the ZIP before opening it using the [verification and update guide](GUIA.md). If there is no release yet, [build from source](#build-from-source).
2. Confirm the primary language suggested from Windows, choose two targets and a shortcut, then select **Save and practice**. The two local examples are free. For real translations, choose **Continue with ChatGPT** and authorize in your browser. You need internet and an eligible account. Requests can use your allowance or credits.
3. Use **Preferences → Languages** to change the three languages later. Existing settings are preserved. Select a target in the tray. Text in your primary language goes to that target. Other languages translate back to your primary language.
4. Try **Insert** on a short selection. **Esc** cancels a pending request. **Last translation** reopens the comparison. Use **More options** to review drafts before applying changes, set per-app preferences or enable extra shortcuts.

The 13 interface languages are independent of translation settings. Traduz follows Windows by default and falls back to English. Change **Interface language** under **Languages** to override it.

**Before translating**, check that you may share the selection and matching glossary terms with OpenAI. A clipboard fallback can leave a copy in Windows even if you cancel. Verify the entire preview before confirming. Review names, numbers and deadlines before sending.

### Build from source

In PowerShell, from a reviewed checkout on Windows, run the following commands.

```powershell
.\Build.ps1
.\bin\Traduz.exe
```

[Help and feedback](SUPORTE.md) · [Report a security issue privately](SECURITY.md) · [Translate or contribute](CONTRIBUTING.md) · [Roadmap](PRODUCT.md)

## Português

**Selecione uma frase e aperte Insert.** O Traduz pode substituir um rascunho curto em um campo de edição confirmado. Selecione uma mensagem recebida e leia a tradução em um painel separado. Você decide quando enviar a resposta.

![Painel de revisão com o original e duas versões em espanhol](docs/traduz.png)

[Ver demonstração (GIF)](docs/demo.gif) · [Conhecer a prática](docs/pratica.png) · [Compatibilidade](docs/COMPATIBILITY.md) · [Notas](NOTAS.md)

**Versão 1.0.0 · Windows x64 · .NET Framework 4.8** por Tuunelis

1. [Baixe em Releases](https://github.com/PedroTuunelis/Traduz/releases) se o ZIP portátil estiver disponível. **Esta compilação não tem assinatura digital.** Confira o ZIP conforme o [guia de verificação e atualização](GUIA.md). Se ainda não houver publicação, [compile a partir do código](#build-from-source) com os dois comandos acima na raiz do projeto, no PowerShell.
2. Confira o idioma sugerido pelo Windows, escolha dois destinos e o atalho. Clique em **Salvar e praticar**. Os dois exemplos locais são gratuitos. Para traduzir de verdade, escolha **Continuar com ChatGPT** e autorize no navegador. Você precisa de internet e de uma conta elegível. Os pedidos podem consumir franquia ou créditos.
3. Para mudar os três idiomas, abra **Preferências → Idiomas**. Quem já configurou o Traduz mantém as escolhas. O que você escreve no idioma principal vai para o destino ativo na bandeja. Outros idiomas voltam para o principal.
4. Teste **Insert** em uma frase curta. **Esc** cancela um pedido em andamento. **Última tradução** reabre a comparação. Em **Mais opções**, configure a revisão antes de aplicar, perfis por aplicativo e atalhos extras.

A interface acompanha o Windows em 13 idiomas e usa inglês quando o idioma do sistema não está disponível. Mude **Idioma da interface** em **Idiomas** sem alterar os destinos.

**Antes de traduzir**, confira se pode compartilhar a seleção e os termos correspondentes do glossário com a OpenAI. A cópia de recuperação pode ficar no Windows mesmo após o cancelamento. Confira a prévia inteira antes de confirmar. Revise nomes, números e prazos antes de enviar.

[Privacidade](PRIVACIDADE.md) · [Suporte e sugestões](SUPORTE.md) · [Segurança](SECURITY.md) · [Tradução e contribuição](CONTRIBUTING.md) · [Próximos passos](PRODUCT.md) · [Design](DESIGN.md) · [MIT](LICENSE.txt)
