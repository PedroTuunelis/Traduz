<h1 align="center">Traduz</h1>

<p align="center">
  Select a sentence. Press <kbd>Insert</kbd>. Read the translation or replace your draft.
</p>
<p align="center">
  <a href="https://github.com/PedroTuunelis/Traduz/releases/download/v1.0.0/Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip"><img src="docs/download.svg" width="280" alt="Download for Windows x64 (portable ZIP)"></a>
</p>
<p align="center">
  <a href="https://pedrotuunelis.github.io/Traduz/#en">Website</a> ·
  <a href="https://pedrotuunelis.github.io/Traduz/#film">Watch the film (0:30)</a> ·
  <a href="#português">Português</a> ·
  <a href="GUIA.md">Quick guide</a> ·
  <a href="https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0">Release 1.0.0</a>
</p>

<p align="center">
  <a href="https://pedrotuunelis.github.io/Traduz/#film"><img src="docs/cover.jpg" width="100%" alt="Watch The shortest way, a 30-second Traduz film with English and Portuguese captions."></a>
</p>

**Traduz is a free, open-source Windows app by Tuunelis.** It lives in the system tray. Select a message someone sent you and the translation opens in a separate panel. In a supported editor, you can replace just the words you selected. You decide when to send.

## Get started

1. **[Download the portable ZIP](https://github.com/PedroTuunelis/Traduz/releases/download/v1.0.0/Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip).** You need Windows x64 and .NET Framework 4.8. This build is **unsigned**. [Verify the download](publicacao/ATUALIZACAO.md), extract all six files into one folder and open `Traduz.exe`.
2. **Try it locally.** Confirm the language suggested by Windows, choose two target languages and a shortcut, then select **Save and practice**. [Both examples](docs/pratica-en.png) work without signing in.
3. **Connect your ChatGPT account.** Choose **Continue with ChatGPT** and authorize in your browser. Online translation requires an eligible account and may use your allowance or credits.

> **Privacy** · Traduz sends selected text and matching glossary terms to OpenAI. Only translate content you can share. A clipboard fallback can leave a copy in Windows, even after cancellation. [See how your data is handled](PRIVACIDADE.md).

## Using Traduz

![Traduz translates a selected English draft into Spanish and offers a more formal version for comparison.](docs/traduz-en.png)

[See the shortcut in action (GIF)](docs/demo.gif) · [Film file (MP4, 11 MB)](docs/traduz.mp4)

| When you want to… | What to do |
| --- | --- |
| Write in another language | Select a draft and press <kbd>Insert</kbd>. Enable **Review before replacing** in **More options** to check it first. |
| Read a reply | Select the message and use the same shortcut. Text in another language translates back to your primary language. |
| Change the tone | Open **Last translation** and compare alternatives. Check names, numbers and dates before sending. |
| Cancel or recover a draft | Press <kbd>Esc</kbd> while the request is pending. After a change, use **Undo** when available or **Copy original**. |

The interface follows Windows in 13 languages. Change it separately under **Preferences → Languages**. Optional app profiles set a target, tone and context per executable. A browser profile applies to every tab.

[Check app compatibility](docs/COMPATIBILITY.md) · [Troubleshooting](SUPORTE.md) · [Release notes](NOTAS.md)

## Build from source

On Windows x64 with .NET Framework 4.8, open PowerShell in the repository root and run these commands.

```powershell
.\Build.ps1
.\bin\Traduz.exe
```

[Contribute or translate](CONTRIBUTING.md) · [Roadmap](PRODUCT.md) · [Report a bug](https://github.com/PedroTuunelis/Traduz/issues/new/choose) · [Security](SECURITY.md) · [MIT license](LICENSE.txt)

---

## Português

**Versão 1.0.0 · Windows x64 · .NET Framework 4.8**

Selecione uma frase e aperte <kbd>Insert</kbd>. O Traduz mostra a tradução de uma mensagem recebida em um painel separado. Em editores compatíveis, ele pode substituir só o trecho escolhido no rascunho. Você decide quando enviar.

<p align="center">
  <a href="https://github.com/PedroTuunelis/Traduz/releases/download/v1.0.0/Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip"><img src="docs/baixar.svg" width="280" alt="Baixar para Windows x64 (ZIP portátil)"></a>
</p>
<p align="center">
  <a href="https://pedrotuunelis.github.io/Traduz/#pt">Site</a> ·
  <a href="https://pedrotuunelis.github.io/Traduz/#filme">Ver o comercial (0:30)</a> ·
  <a href="GUIA.md">Guia rápido</a> ·
  <a href="https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0">Versão 1.0.0</a> ·
  <a href="#traduz">English</a>
</p>

![O Traduz compara a tradução inicial com outra versão em espanhol.](docs/traduz.png)

[Ver o atalho em ação (GIF)](docs/demo.gif) · [Comercial em MP4 (11 MB)](docs/traduz.mp4)

### Primeiros passos

1. **[Baixe o ZIP portátil](https://github.com/PedroTuunelis/Traduz/releases/download/v1.0.0/Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip).** O executável está **sem assinatura digital**. [Confira o arquivo](publicacao/ATUALIZACAO.md), extraia os seis itens na mesma pasta e abra `Traduz.exe`.
2. **Pratique sem entrar na conta.** Confirme o idioma sugerido pelo Windows, escolha dois destinos e um atalho. Em **Salvar e praticar**, faça os [dois exercícios locais](docs/pratica.png).
3. **Conecte sua conta do ChatGPT.** Clique em **Continuar com ChatGPT** e autorize no navegador. A tradução online exige uma conta elegível e pode consumir franquia ou créditos.

> **Privacidade** · O Traduz envia à OpenAI o texto selecionado e os termos correspondentes do glossário. Só traduza o que puder compartilhar. A cópia de recuperação pode permanecer no Windows mesmo após o cancelamento. [Veja como os dados são tratados](PRIVACIDADE.md).

### No dia a dia

- **Escrever e ler.** O texto no idioma principal vai para o destino ativo. Uma resposta em outro idioma volta para o principal. Use o mesmo atalho nos dois casos.
- **Revisar.** Ative a revisão antes de substituir em **Mais opções**. Use **Última tradução** para comparar tons e conferir nomes, números e datas.
- **Cancelar e recuperar.** Aperte <kbd>Esc</kbd> durante o pedido. Depois de uma troca, use **Desfazer** quando disponível ou **Copiar original**.
- **Personalizar.** Em **Preferências → Idiomas**, escolha a interface entre 13 idiomas. Em **Mais opções**, configure o destino, o tom e o contexto por aplicativo. No navegador, o perfil vale para todas as abas.

[Compatibilidade](docs/COMPATIBILITY.md) · [Suporte](SUPORTE.md) · [Notas da versão](NOTAS.md) · [Compilar](#build-from-source) · [Contribuir](CONTRIBUTING.md) · [Próximos passos](PRODUCT.md) · [Segurança](SECURITY.md)
