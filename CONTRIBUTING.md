# Contributing to Traduz

[Português](#português) · [Product and roadmap](PRODUCT.md) · [Security](SECURITY.md)

Use Windows x64, .NET Framework 4.8, WinForms and C# 5. Work from the repository root. Application sources and build scripts live here, tests in `tests/`, images in `docs/` and distribution checks in `publicacao/`. Keep binaries, personal data, tokens and local settings out of Git.

## Build and test

```powershell
.\Build.ps1 -Test -WindowsTest -MenuTest
.\publicacao\Conferir.ps1
.\Grafo.ps1 -Meta Plano
```

The first two commands cover local tests and repository checks. UI tests need a Windows session that allows an isolated desktop. Use PowerShell 7.2+ for the validation graph. Run `.\Grafo.ps1 -Meta Testar -Saida .\resultados-test` with a fresh output folder. Without a matching WebView2 SDK and runtime, coverage is partial. The package target requires Chromium. The automated tests need no account. Do not run live samples without the account holder's consent.

## Translate the interface

1. Find the Portuguese key in [Textos.cs](Textos.cs). Each row follows [UI.Codigos](Interface.cs) without `auto`. The order is `PT EN ES FR DE IT NL RU ZH JA KO HI AR`. Edit only your language column. For a new message, supply every column and use `UI.T` or `UI.F` at the call site.
2. Preserve placeholders such as `{0}`, shortcut names and line breaks. Translate the action in context. Keep labels short. Leave user content, profile values and protocol identifiers untouched.
3. Run `.\Build.ps1 -MenuTest`. Check the language in preferences, including changing it during a comparison. Report clipping or ambiguous wording with the key, locale and a fictional example.

## Send a change

Search [issues](https://github.com/PedroTuunelis/Traduz/issues) first. In your pull request describe the problem, the change, tests run and any gaps. Include a case that should change and one that should stay intact. Exercise editable and received text, cancellation and focus changes. Never simulate Enter. Keep reports fictional and follow the private security policy for sensitive findings.

## Português

O Traduz é um aplicativo WinForms em C# 5 para Windows x64 com .NET Framework 4.8. O script utiliza o compilador do Framework no Windows. O projeto MSBuild requer as referências de desenvolvimento da versão 4.8. Use uma pasta de trabalho local. Os testes automatizados não exigem credenciais, sessão do ChatGPT ou créditos.

## Organização do repositório

- A raiz contém o aplicativo, o projeto MSBuild e os scripts de compilação e empacotamento.
- `tests/` reúne os testes e as medições. Os exemplos visuais do README ficam em `docs/`.
- `publicacao/` contém as verificações e as ferramentas de assinatura, atualização e entrega. O fluxo em `.github/workflows/` testa o projeto sem publicar uma versão.

Mantenha uma única cópia de trabalho. Use o histórico do Git para consultar versões anteriores e grave os testes em `resultados-*/`. Guarde instaladores, backups e dados da conta fora do repositório.

## Idioma da interface

`Interface.cs` escolhe a cultura visual, com inglês como alternativa. `Textos.cs` tem uma linha por mensagem. A primeira coluna é a chave em português, as demais seguem a ordem de `UI.Codigos` sem `auto`. Preserve os parâmetros em todas as traduções. Use `UI.T` em rótulos e `UI.F` em frases com parâmetros. Mantenha seleções, respostas, valores do perfil e dados do protocolo fora do catálogo.

A ordem é `PT EN ES FR DE IT NL RU ZH JA KO HI AR`. Para corrigir uma tradução, altere só a coluna desejada. Em mensagem nova, preencha todas as colunas. Preserve marcadores como `{0}`, atalhos e quebras de linha. Confira a ação no contexto e prefira rótulos curtos. Ao alterar textos, rode `.\Build.ps1 -MenuTest`. A suíte confere as culturas de exibição, os marcadores do catálogo, o tamanho dos rótulos, a persistência da escolha e a troca de idioma durante uma comparação.

## Começar

```powershell
.\Build.ps1 -Test -WindowsTest -MenuTest
.\publicacao\Conferir.ps1
.\Grafo.ps1 -Meta Plano
```

Os testes de interface requerem uma sessão Windows com permissão de criar uma área de trabalho isolada. A suíte mantém o teclado e a área de transferência reais fora dos testes simulados. O laboratório Win32 consulta um controle invisível próprio. Para gerar de novo as imagens com conteúdo fictício, execute `.\bin\Vitrine.exe docs` e `.\bin\PraticaTest.exe docs` após a compilação com `-MenuTest`.

## Grafo de validação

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
.\Grafo.ps1 -Meta Testar -Saida .\resultados-teste
.\Grafo.ps1 -Meta Pacote -Saida .\resultados-completo -WebView2Dir $sdk
```

Escolha uma pasta de saída nova em cada execução. Para o teste Chromium, `$sdk` indica uma pasta com `Microsoft.Web.WebView2.WinForms.dll` e `Microsoft.Web.WebView2.Core.dll` da distribuição .NET Framework, mais `WebView2Loader.dll` x64, todos da mesma versão do [SDK WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2). O ambiente deve ter o runtime WebView2. Não inclua essas bibliotecas nos arquivos distribuídos. Sem o SDK a etapa Testar registra resultado parcial. Pacote exige Chromium.

A saída reúne `grafo.json`, `grafo.mmd` e um registro por etapa. A medição compara 12 leituras iguais com e sem histórico contra um motor simulado de latência fixa. Não interprete esses tempos como latência do serviço. A execução do GitHub Actions cobre compilação, testes locais e conferência dos arquivos. A validação completa do WebView2 é separada.

## Testes manuais opcionais

- `Traduz.exe --conectar` abre somente a conta. `--verificar-rede` testa a descoberta de login e as chaves públicas da OpenAI. Não usa sessão nem texto. O código de saída zero confirma essa conexão.
- `Traduz.exe --status` consulta a instância da edição pública. Os códigos 0, 1, 2 e 3 indicam, respectivamente, pronto, ocupado ou sem sessão pronta, atalho indisponível e instância ausente.
- O programa de amostra é independente e só deve ser usado com consentimento do titular. A opção `--catalogo` consulta os modelos da conta já conectada. A opção `--autorizar-8` envia até oito exemplos fictícios e `--autorizar-16` envia até dezesseis, com possível consumo do plano ou créditos. A amostra verifica os idiomas de origem e destino, exige Sol em esforço baixo e registra somente índices de tentativa em `bin\amostra.tentativas`. A execução para em erro e recusa reiniciar um lote já iniciado.

```powershell
.\Build.ps1 -Test
.\bin\Amostra.exe --catalogo
```

## Contribuir

Consulte as [issues](https://github.com/PedroTuunelis/Traduz/issues) antes de abrir uma proposta. No pull request, descreva o problema, a mudança, os testes realizados e o que faltou verificar. Ao corrigir uma falha, forneça um caso que reproduza o problema e um caso semelhante que deve continuar intacto. Use somente exemplos fictícios. Confira o comportamento em campo editável e em texto recebido, ao cancelar e ao mudar de janela. Preserve a regra de nunca simular Enter. Não adicione tokens, dados de clientes, binários ou pastas de configuração.

Para preparar uma distribuição assinada depois de validar o candidato, siga [Assinatura e publicação](publicacao/ASSINATURA.md). Consulte também [Atualização com backup](publicacao/ATUALIZACAO.md). Defina a versão em [Versao.cs](Versao.cs) e atualize o README, as notas, a política de segurança e o exemplo de relato de falha. O empacotamento, a assinatura e a publicação leem a mesma versão. Ao adicionar arquivos, revise a lista explícita em [Empacotar.ps1](Empacotar.ps1). A verificação compara essa lista com o índice do Git.
