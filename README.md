<h1 align="center">Traduz</h1>

<p align="center">
  Translate selected text on Windows without switching apps.
</p>

<p align="center">
  <a href="https://github.com/PedroTuunelis/Traduz/releases/download/v1.0.0/Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip"><img src="docs/media/download-en.svg" width="280" alt="Download Traduz for Windows x64 (unsigned portable ZIP)"></a>
</p>

<p align="center">
  <a href="https://pedrotuunelis.github.io/Traduz/">Website</a> ·
  <a href="docs/GUIDE.md">User guide</a> ·
  <a href="https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0">Release 1.0.0</a> ·
  <a href="#português">Português</a>
</p>

<a href="https://pedrotuunelis.github.io/Traduz/#film"><img src="docs/media/cover.jpg" alt="Watch The shortest way, a 30-second film about translating with the Insert key" width="100%"></a>

<p align="center">
  <a href="https://pedrotuunelis.github.io/Traduz/#film">Watch the film · 0:30</a>
  &nbsp; / &nbsp; MP4 in <a href="https://pedrotuunelis.github.io/Traduz/media/film-en.mp4">English</a> or <a href="https://pedrotuunelis.github.io/Traduz/media/film-pt.mp4">Português</a>
</p>

**Select a sentence and press <kbd>Insert</kbd>.** Traduz shows a received message in your language. When you write a reply, it can replace just the selected words in a supported editor. You decide when to send.

## Get started

1. **[Download Traduz for Windows x64](https://github.com/PedroTuunelis/Traduz/releases/download/v1.0.0/Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip).** You need .NET Framework 4.8. This portable ZIP is **unsigned**. [Verify the download](docs/UPDATING.md), extract all six files into one folder and open `Traduz.exe`.
2. **Practice offline.** Confirm your primary language, choose two targets and set your shortcut. Choose **Save and practice** to try [two examples](docs/media/practice-en.png) without an account.
3. **Connect ChatGPT.** Choose **Continue with ChatGPT** in Traduz and authorize access in your browser. Online translation requires an eligible account and may use your allowance or credits.

> [Privacy](docs/PRIVACY.md) · Traduz sends selected text and matching glossary terms to OpenAI. Only translate content you can share. When the clipboard is needed, a copy can remain there even after cancellation.

## Using Traduz

![A draft translated into Spanish, with a more formal alternative for comparison.](docs/media/panel-en.png)

| To… | In Traduz |
| --- | --- |
| Check a draft before replacing it | Enable **Review before replacing** in **More options**. |
| Compare wording | Open **Last translation** to try another tone. Check names, numbers and dates before sending. |
| Cancel or recover a draft | Press <kbd>Esc</kbd> while a request is pending. After a replacement, use **Undo** when available or **Copy original**. |
| Change the interface language | Choose **Preferences → Languages**. The default follows Windows, with 13 supported languages. |

[Shortcut demo](docs/media/demo.gif) · [App compatibility](docs/COMPATIBILITY.md) · [Troubleshooting](SUPPORT.md) · [Changelog](CHANGELOG.md)

## Build from source

Open PowerShell in the repository root on Windows x64 with .NET Framework 4.8.

```powershell
.\Build.ps1
.\bin\Traduz.exe
```

The [Windows app](Traduz.csproj) uses C# 5 and WinForms. See [Contributing](CONTRIBUTING.md) for tests, localization and packaging. The latest source may include changes since the [published build](CHANGELOG.md).

[Roadmap](docs/ROADMAP.md) · [Design](docs/DESIGN.md) · [Report a bug](https://github.com/PedroTuunelis/Traduz/issues/new/choose) · [Security](SECURITY.md) · [MIT license](LICENSE)

---

## Português

**Versão 1.0.0 · Windows x64 · .NET Framework 4.8**

Selecione uma frase e aperte <kbd>Insert</kbd>. O Traduz mostra o significado de uma mensagem recebida em um painel. Ao escrever uma resposta em um editor compatível, você pode substituir só o trecho selecionado. Você decide quando enviar.

<a href="https://github.com/PedroTuunelis/Traduz/releases/download/v1.0.0/Traduz-1.0.0-win-x64-portatil-sem-assinatura.zip"><img src="docs/media/download-pt.svg" width="280" alt="Baixar o ZIP portátil do Traduz para Windows x64"></a>

1. O ZIP é **sem assinatura digital**. [Confira o arquivo](docs/UPDATING.md), extraia os seis itens na mesma pasta e abra `Traduz.exe`.
2. Escolha o idioma principal, dois destinos e um atalho. Use **Salvar e praticar** para experimentar [dois exemplos](docs/media/practice-pt.png) sem conta.
3. Para traduzir seus próprios textos, use **Continuar com o ChatGPT** e autorize no navegador. É preciso ter uma conta elegível. As traduções podem consumir franquia ou créditos.

O Traduz envia à OpenAI a seleção e os termos correspondentes do glossário. Quando é preciso usar a área de transferência, uma cópia pode ficar nela mesmo após o cancelamento. [Saiba mais sobre privacidade](docs/PRIVACY.md#português).

[Site](https://pedrotuunelis.github.io/Traduz/#pt) · [Comercial em português](https://pedrotuunelis.github.io/Traduz/media/film-pt.mp4) · [Guia](docs/GUIDE.md#português) · [Painel](docs/media/panel-pt.png) · [Suporte](SUPPORT.md#português) · [Contribuir](CONTRIBUTING.md#português)
