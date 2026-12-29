# Security

[Português](#português)

**Keep vulnerabilities and credentials out of public issues.** Do not post a public proof of concept or attach a session file.

## Report a vulnerability

In the repository’s [Security tab](https://github.com/PedroTuunelis/Traduz/security), choose **Report a vulnerability** if available. Otherwise open an issue asking Tuunelis to enable private reporting without disclosing details. Wait for a private channel.

In the private report, include the full build number from **About Traduz**, affected component, impact and a minimal fictional example. Omit email addresses, authorization and callback URLs, tokens and local account files. If you suspect exposure, disconnect and check authorized apps in ChatGPT.

## Identify the build

The Windows x64 [v1.0.0 release](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) contains build `1.0.0.17`. The source on `main` identifies itself as `1.0.0.18`. If you built it yourself, include the Git commit if available.

The published executable is unsigned. Its publisher identity is unverified. Compare the ZIP's SHA-256 with a trusted reference before opening it. See [verification](docs/GUIDE.md), [privacy](docs/PRIVACY.md) and [distribution](docs/SIGNING.md).

## Português

**Evite expor vulnerabilidades, dados ou chaves em Issues.** Na [aba Security](https://github.com/PedroTuunelis/Traduz/security) do repositório, use **Report a vulnerability** quando disponível. Se a opção ainda não aparecer, peça em uma issue apenas que o mantenedor Tuunelis habilite o canal privado. Aguarde esse canal antes de compartilhar detalhes.

No relato privado, informe o número completo de **Sobre o Traduz**, o componente afetado, o impacto e uma reprodução mínima com dados fictícios. Oculte URLs de autorização e retorno, e-mails, tokens e toda a pasta local de conta. Se suspeitar de exposição, encerre a conexão e revise os aplicativos autorizados no ChatGPT.

### Como identificar a compilação

A versão atual é a 1.0.0 para Windows x64. O [pacote publicado](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) contém a compilação `1.0.0.17`. O código em `main` indica `1.0.0.18`. Se você compilou o programa, informe também o commit do Git, quando disponível.

O executável publicado não tem assinatura digital. Antes de abrir o ZIP, compare o SHA-256 com uma referência confiável conforme o [guia](docs/GUIDE.md). Essa comparação verifica a integridade do arquivo. A identidade do editor continua sem comprovação. Consulte também [Privacidade](docs/PRIVACY.md) e o [procedimento de distribuição](docs/SIGNING.md).
