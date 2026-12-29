# Contributing to Traduz

[Português](#português) · [Roadmap](docs/ROADMAP.md) · [Design](docs/DESIGN.md) · [Security](SECURITY.md)

Traduz is a Windows x64 WinForms app written in C# 5 for .NET Framework 4.8. Run the commands below from the repository root. [Build.ps1](Build.ps1) uses the Framework compiler. For [MSBuild](Traduz.csproj), install the .NET Framework 4.8 targeting pack if the reference assemblies are missing.

| Location | Contents |
| --- | --- |
| `src/` | Application code, icon and [version metadata](src/Version.cs) |
| `tests/` | Local tests, isolated Windows checks and optional samples |
| `scripts/` | Validation, packaging, signing, updates and release tools |
| `docs/` | User guides, compatibility results, images and website |
| `bin/` and `resultados-*/` | Local build output and test reports, excluded from Git |

Keep binaries, backups, personal data, tokens and local settings out of Git. The [published v1.0.0 ZIP](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) contains build `1.0.0.17`. The current source builds `1.0.0.18`. Include the commit when reporting results from a local build.

## Build and test

```powershell
.\Build.ps1 -Test -WindowsTest -MenuTest
.\scripts\Validate.ps1
.\scripts\BuildGraph.ps1 -Meta Plano
```

Use PowerShell 7.2 or later for the validation graph and distribution checks. The first two commands compile the app, run local tests and check repository files. UI tests need a Windows session that permits an isolated desktop. The last command lists stages without running them. Automated tests need no account or credits.

To regenerate the documentation images after `-MenuTest`, run `.\bin\Vitrine.exe docs\media` and `.\bin\PraticaTest.exe docs\media` with fictional examples. These commands write images to `docs/media/`.

### Validation graph

Choose a fresh output directory for each run. The graph and GitHub Actions do not publish releases.

```powershell
.\scripts\BuildGraph.ps1 -Meta Testar -Saida .\resultados-test
.\scripts\BuildGraph.ps1 -Meta Pacote -Saida .\resultados-package -WebView2Dir $sdk
```

`Testar` reports partial coverage without the Chromium test. `Pacote` requires it. Install the WebView2 runtime on the test machine and set `$sdk` to a folder with the .NET Framework builds of `Microsoft.Web.WebView2.WinForms.dll` and `Microsoft.Web.WebView2.Core.dll` plus the x64 `WebView2Loader.dll` from the same [WebView2 SDK](https://www.nuget.org/packages/Microsoft.Web.WebView2) version. Keep these files out of the distributed archives.

Inspect `grafo.json`, `grafo.mmd` and the per-stage logs. The timing check compares 12 repeated reads with and without history against a simulated engine with fixed latency. It cannot predict service latency. For browser and editor coverage, see [Compatibility](docs/COMPATIBILITY.md).

### Optional checks

- `Traduz.exe --status` checks a running instance. Exit codes are `0` ready, `1` busy or no ready session, `2` shortcut unavailable and `3` no instance.
- `Traduz.exe --conectar` opens the account dialog when no other instance is running. `--verificar-rede` checks sign-in discovery and public keys over the network without sending a translation or using a session. Exit code `0` means the check succeeded.
- Only run [live samples](tests/LiveSample.cs) with the account holder’s consent. `.\Build.ps1 -Test` compiles `bin\Amostra.exe` separately. `--catalogo` retrieves the connected account’s model list. `--autorizar-8` and `--autorizar-16` send up to eight or sixteen fictional examples and can use allowance or credits. The sample requires Sol at low effort, checks language direction and records attempt numbers in `bin\amostra.tentativas`. It stops on error and refuses to restart a batch that has begun.

## Translate the interface

1. Find the Portuguese key in [Strings.cs](src/Strings.cs). Each row follows [UI.Codigos](src/Localization.cs) without `auto`. The order is `PT EN ES FR DE IT NL RU ZH JA KO HI AR`. Edit only your language column. For a new message, supply every column and use `UI.T` or `UI.F` at the call site.
2. Preserve placeholders such as `{0}`, shortcut names and line breaks. Translate the action in context. Keep labels short. Leave user content, profile values and protocol identifiers untouched.
3. Run `.\Build.ps1 -MenuTest`. Check the language in preferences, including changing it during a comparison. Report clipping or ambiguous wording with the key, locale and a fictional example.

## Send a change

Search [issues](https://github.com/PedroTuunelis/Traduz/issues) first. In your pull request describe the problem, the change, tests run and any gaps. Include a case that should change and one that should stay intact. Exercise editable and received text, cancellation and focus changes. Never simulate Enter. Keep reports fictional and follow the private security policy for sensitive findings.

## Preparing a release

Set the public and file versions in [Version.cs](src/Version.cs). Keep the README, [changelog](CHANGELOG.md), security policy and [bug report example](.github/ISSUE_TEMPLATE/bug.yml) consistent. Check the explicit [source archive list](scripts/Package.ps1) against the Git index when adding files. [Portable.ps1](scripts/Portable.ps1) maps the documents to the filenames expected by existing installations. Review [signing and release checks](docs/SIGNING.md) and [updates with backup](docs/UPDATING.md).

## Português

O Traduz é um aplicativo WinForms em C# 5 para Windows x64 com .NET Framework 4.8. O script utiliza o compilador do Framework no Windows. O projeto MSBuild requer as referências de desenvolvimento da versão 4.8. Use uma pasta de trabalho local. Os testes automatizados não exigem credenciais, sessão do ChatGPT ou créditos.

### Organização do repositório

- Na raiz ficam `Build.ps1` e `Traduz.csproj`. A pasta `src/` contém o código do aplicativo, o ícone e a versão. A compilação publicada da v1.0.0 é a `1.0.0.17`. A árvore atual gera a `1.0.0.18`. Ao relatar testes locais, indique o commit.
- `tests/` reúne os testes e as medições. Os exemplos visuais do README ficam em `docs/media/`.
- `scripts/` contém as verificações e as ferramentas de assinatura, atualização e entrega. O fluxo em `.github/workflows/` testa o projeto sem publicar uma versão.

A compilação gera arquivos em `bin/`. Grave os relatórios em `resultados-*/`. Guarde instaladores, backups e dados da conta fora do repositório.

### Idioma da interface

[Localization.cs](src/Localization.cs) escolhe a cultura visual, com inglês como alternativa. [Strings.cs](src/Strings.cs) tem uma linha por mensagem. A primeira coluna é a chave em português, as demais seguem a ordem de `UI.Codigos` sem `auto`. Preserve os parâmetros em todas as traduções. Use `UI.T` em rótulos e `UI.F` em frases com parâmetros. Mantenha seleções, respostas, valores do perfil e dados do protocolo fora do catálogo.

A ordem é `PT EN ES FR DE IT NL RU ZH JA KO HI AR`. Para corrigir uma tradução, altere só a coluna desejada. Em mensagem nova, preencha todas as colunas. Preserve marcadores como `{0}`, atalhos e quebras de linha. Confira a ação no contexto e prefira rótulos curtos. Ao alterar textos, rode `.\Build.ps1 -MenuTest`. A suíte confere as culturas de exibição, os marcadores do catálogo, o tamanho dos rótulos, a persistência da escolha e a troca de idioma durante uma comparação.

### Começar

```powershell
.\Build.ps1 -Test -WindowsTest -MenuTest
.\scripts\Validate.ps1
.\scripts\BuildGraph.ps1 -Meta Plano
```

Os testes de interface requerem uma sessão Windows com permissão de criar uma área de trabalho isolada. A suíte mantém o teclado e a área de transferência reais fora dos testes simulados. O laboratório Win32 consulta um controle invisível próprio. Para gerar de novo as imagens com conteúdo fictício, execute `.\bin\Vitrine.exe docs\media` e `.\bin\PraticaTest.exe docs\media` após a compilação com `-MenuTest`.

### Grafo de validação

Use PowerShell 7.2 ou superior para o grafo e os testes de distribuição. A etapa Entrega usa cópias temporárias e simulações locais. Nenhuma execução do grafo cria uma publicação.

```mermaid
flowchart LR
  Fontes --> Nucleo --> Interface
  Fontes --> Chromium
  Interface --> Distribuicao
  Interface --> Sequencia
  Interface --> Entrega --> Validacao
  Interface --> Validacao
  Sequencia --> Validacao
  Distribuicao --> Validacao
  Chromium --> Validacao
  Validacao --> Pacote --> Integridade
```

```powershell
.\scripts\BuildGraph.ps1 -Meta Testar -Saida .\resultados-teste
.\scripts\BuildGraph.ps1 -Meta Pacote -Saida .\resultados-completo -WebView2Dir $sdk
```

Escolha uma pasta de saída nova em cada execução. Para o teste Chromium, `$sdk` indica uma pasta com `Microsoft.Web.WebView2.WinForms.dll` e `Microsoft.Web.WebView2.Core.dll` da distribuição .NET Framework, mais `WebView2Loader.dll` x64, todos da mesma versão do [SDK WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2). O ambiente deve ter o runtime WebView2. Não inclua essas bibliotecas nos arquivos distribuídos. Sem o SDK a etapa Testar registra resultado parcial. Pacote exige Chromium.

A saída reúne `grafo.json`, `grafo.mmd` e um registro por etapa. A medição compara 12 leituras iguais com e sem histórico contra um motor simulado de latência fixa. Não interprete esses tempos como latência do serviço. A execução do GitHub Actions cobre compilação, testes locais e conferência dos arquivos. A validação completa do WebView2 é separada.

### Testes manuais opcionais

- `Traduz.exe --conectar` abre a janela da conta se não houver outra instância em execução. `--verificar-rede` testa a descoberta de login e as chaves públicas da OpenAI. Não usa sessão nem texto. O código de saída zero confirma essa conexão.
- `Traduz.exe --status` consulta a instância em execução. Os códigos 0, 1, 2 e 3 indicam, respectivamente, pronto, ocupado ou sem sessão pronta, atalho indisponível e instância ausente.
- O programa de amostra é independente e só deve ser usado com consentimento do titular. A opção `--catalogo` consulta os modelos da conta já conectada. A opção `--autorizar-8` envia até oito exemplos fictícios e `--autorizar-16` envia até dezesseis, com possível consumo do plano ou créditos. A amostra verifica os idiomas de origem e destino, exige Sol em esforço baixo e registra somente índices de tentativa em `bin\amostra.tentativas`. A execução para em erro e recusa reiniciar um lote já iniciado.

```powershell
.\Build.ps1 -Test
.\bin\Amostra.exe --catalogo
```

### Contribuir

Consulte as [issues](https://github.com/PedroTuunelis/Traduz/issues) antes de abrir uma proposta. No pull request, descreva o problema, a mudança, os testes realizados e o que faltou verificar. Ao corrigir uma falha, forneça um caso que reproduza o problema e um caso semelhante que deve continuar intacto. Use somente exemplos fictícios. Confira o comportamento em campo editável e em texto recebido, ao cancelar e ao mudar de janela. Preserve a regra de nunca simular Enter. Não adicione tokens, dados de clientes, binários ou pastas de configuração.

Para preparar uma distribuição assinada depois de validar o candidato, siga [Assinatura e publicação](docs/SIGNING.md). Consulte também [Atualização com backup](docs/UPDATING.md). Defina a versão em [Version.cs](src/Version.cs) e atualize o README, as notas, a política de segurança e o exemplo de relato de falha. O empacotamento, a assinatura e a publicação leem a mesma versão. Ao adicionar arquivos, revise a lista explícita em [Package.ps1](scripts/Package.ps1). A verificação compara essa lista com o índice do Git. O script [Portable.ps1](scripts/Portable.ps1) adapta os nomes e links dos documentos para o ZIP portátil usado pelas instalações existentes.
