# Signing and releasing Traduz for Windows x64

[Português](#distribuição-do-traduz) · [Verify a download or update / Conferir um download ou atualizar](UPDATING.md)

## Release checklist

The [v1.0.0 release](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) contains **unsigned build 1.0.0.17**. The current source builds `1.0.0.18` under the same product version. **Do not reuse the published tag.** For a new release, prepare a distinct product version and update the [versioned documents](../CONTRIBUTING.md#preparing-a-release) before starting these checks.

An unsigned executable has no Authenticode publisher identity. A trusted SHA-256 reference can confirm the bytes. Never bypass Windows protection or treat a hash delivered with an unfamiliar ZIP as proof of origin. The signed path still requires a code signing certificate and timestamp. The two paths are mutually exclusive.

Run the commands below in PowerShell 7.2+ on Windows x64. Use a reviewed, clean Git checkout on a fixed local drive. Review the MIT license, the five portable documents, the intended repository and the exact commit first. Set `$sdk` to the [WebView2 SDK directory](../CONTRIBUTING.md#validation-graph) and `$run` to a new local directory outside the checkout. Keep the output and original EXE unchanged. Running the graph or CI cannot publish a release.

## Distribuição do Traduz

A [v1.0.0 publicada](https://github.com/PedroTuunelis/Traduz/releases/tag/v1.0.0) contém a **compilação 1.0.0.17 sem assinatura**. O código atual gera a `1.0.0.18` com a mesma versão de produto. **Preserve a tag publicada.** Para uma nova publicação, defina outra versão de produto e atualize a [documentação](../CONTRIBUTING.md#contribuir) antes das verificações.

O executável sem assinatura não autentica o editor. Confirme os hashes por uma via confiável independente e respeite os alertas do Windows. A ausência de certificado nunca muda o fluxo assinado automaticamente.

Use PowerShell 7.2 ou posterior no Windows x64, uma árvore Git limpa e revisada em disco local fixo, `$sdk` apontando para a [pasta do SDK WebView2](../CONTRIBUTING.md#validation-graph) e `$run` para uma pasta local nova fora da árvore. Revise a licença MIT, os cinco documentos, o repositório e o commit. Preserve os resultados e o EXE original.

### Offline checks / Conferência offline

```powershell
$plan = .\scripts\Publish.ps1
$plan | Format-List
.\scripts\BuildGraph.ps1 -Meta Pacote -Saida $run -WebView2Dir $sdk
git rev-parse HEAD
(Get-Item .\bin\Traduz.exe).VersionInfo | Format-List ProductVersion,FileVersion
Get-FileHash .\bin\Traduz.exe -Algorithm SHA256
```

Check that `$plan.Tag` matches the intended new version before supplying the approved commit and EXE hash. Confirm all ten stages passed, including Chromium. Do not rebuild between steps.

Confira se `$plan.Tag` corresponde à nova versão antes de informar o commit aprovado e o hash do EXE. Confira as dez etapas, inclusive Chromium. Não recompile entre as etapas.

```powershell
$target = @{
    Execucao       = $run
    Repositorio    = 'PedroTuunelis/Traduz'
    Tag            = $plan.Tag
    Commit         = Read-Host 'Approved commit / Commit aprovado (40)'
    SHA256Validado = Read-Host 'Approved EXE / EXE aprovado (SHA-256)'
}
.\scripts\Publish.ps1 -Acao Conferir @target
```

### Prepare locally / Preparar localmente

**Unsigned only / Somente sem assinatura**

```powershell
$review = .\scripts\Publish.ps1 -Acao PrepararSemAssinatura @target
$review | Format-List
Get-ChildItem -LiteralPath $review.Pasta -File | Get-FileHash -Algorithm SHA256
```

The `sem-assinatura` folder contains the three attachments below. Replace `<version>` with `$plan.Versao`. The portable ZIP is a byte-for-byte copy of the validated local ZIP. It contains `Traduz.exe` and five documents. Check the source ZIP against the approved checkout. Check the manifest against both files and distribute the approved hashes through a trusted independent channel.

A pasta `sem-assinatura` contém os três anexos abaixo. Substitua `<version>` por `$plan.Versao`. O portátil preserva cada byte do ZIP de teste validado, com `Traduz.exe` e cinco documentos. Confira os fontes contra a árvore aprovada e o manifesto contra os dois ZIPs. Disponibilize os hashes aprovados por uma via independente e confiável.

- `Traduz-<version>-win-x64-portatil-sem-assinatura.zip`
- `Traduz-<version>-fontes.zip`
- `SHA256SUMS.txt`

**Signed only / Somente com assinatura**

For a signed release, use the certificate holder’s authorization and the approved SHA-256 of the DER certificate. Supply the full Windows SDK SignTool path, the certificate thumbprint in `CurrentUser\My` and the RFC 3161 timestamp URL. This step requires the signing key and may contact the timestamp service. Inspect the signed ZIP and timestamp. Only the signed portable ZIP is attached in this mode.

Para assinar com autorização do titular, use o SHA-256 aprovado do certificado DER, o caminho do SignTool, a impressão digital do certificado e a autoridade de carimbo. Essa etapa pode acessar a rede. Os detalhes estão na seção [Fluxo assinado](#signed-packages--fluxo-assinado).

```powershell
$signed = $target.Clone()
$signed.CertificadoSHA256 = $approvedDerHash
$review = .\scripts\Publish.ps1 -Acao Assinar @signed `
    -SignTool $signToolPath -Thumbprint $thumbprint -Carimbo $timestampUrl
$review | Format-List
```

### Final approval required / Exige aprovação final

**Stop here until the maintainer explicitly approves the exact `ParaRevisao` line in a separate step.** Review the destination, tag, title, release notes, channel, commit and all attachments. Unsigned approval binds the SHA-256 of the manifest covering both ZIPs. Signed approval binds the signed ZIP. Store approval outside this repository. Never pass the preparation output straight into publication. The line identifies the approved operation but cannot authenticate who authorized it.

**Pare até o mantenedor aprovar expressamente a linha inteira de `ParaRevisao` em outra etapa.** Confira destino, tag, título, notas, canal, commit e anexos. A linha `PUBLICAR SEM ASSINATURA` inclui o SHA-256 do manifesto que cobre os dois ZIPs. A linha do fluxo assinado inclui o hash do ZIP assinado. Guarde a aprovação fora do projeto. Não encaminhe a saída da preparação à publicação automaticamente. A linha identifica a operação, mas não autentica a pessoa que aprovou.

Only after approval, a single operator may use GitHub CLI with write permission and an existing protected tag pointing to the approved commit. Run **only the selected command**. The tool rejects an existing release or draft, records `tentativa.txt` before remote writes and checks the draft and published assets against their names and SHA-256 digests. Stable releases become latest, RCs stay prereleases. After an error, inspect the remote tag, drafts, release and attachments before any retry. Keep the attempt record.

Somente após a aprovação, um único operador pode usar a CLI do GitHub com permissão de escrita e uma tag protegida já existente no commit aprovado. Execute **somente o comando da modalidade escolhida**. A automação recusa versões e rascunhos existentes, grava `tentativa.txt` na pasta correspondente antes da escrita remota e confere nomes e hashes no rascunho e após a publicação. Em caso de falha, preserve o registro e confira a tag, rascunhos, versão e anexos antes de qualquer nova tentativa.

**Unsigned release / Publicação sem assinatura**

```powershell
$approval = Read-Host 'Approved PUBLICAR SEM ASSINATURA line / Linha aprovada'
.\scripts\Publish.ps1 -Acao PublicarSemAssinatura @target -Aprovacao $approval
```

**Signed release / Publicação assinada**

```powershell
$approval = Read-Host 'Approved PUBLICAR line / Linha aprovada'
.\scripts\Publish.ps1 -Acao Publicar @signed -Aprovacao $approval
```

After building, `.\scripts\Test-Release.ps1` simulates both paths offline without credentials. It cannot validate a real signing key, timestamp service or GitHub permissions.

Após a compilação, `.\scripts\Test-Release.ps1` simula ambos os fluxos offline e sem credenciais. Não valida um certificado real, o serviço de carimbo ou o acesso ao GitHub.

## Signed packages / Fluxo assinado

Select the certificate in `CurrentUser\My` using its 40-digit thumbprint. The script checks the certificate’s DER bytes with SHA-256, signs a copy and requests an RFC 3161 timestamp. SignTool verifies the result. An existing `assinado` directory blocks a new signing attempt. The only uploaded asset in this mode is `Traduz-<version>-win-x64-portatil.zip`.

Use a impressão digital de 40 dígitos para selecionar o certificado em `CurrentUser\My`. O SHA-1 serve apenas para a seleção. O script compara o DER por SHA-256, assina uma cópia com `/fd SHA256` e usa `/tr` e `/td SHA256` para o carimbo RFC 3161. O SignTool verifica o resultado. A etapa pode exigir interação com o dispositivo do titular.

`Sign-Portable.ps1` cria e reconfere o ZIP em `assinado`. Uma pasta já existente bloqueia nova assinatura. O único anexo desse fluxo é `Traduz-<version>-win-x64-portatil.zip`. O GitHub também oferece os fontes da tag. A versão estável se torna a mais recente. Uma versão com sufixo `-rc.N` continua como pré-lançamento.

Consulte [gh release create](https://cli.github.com/manual/gh_release_create), [gh api](https://cli.github.com/manual/gh_api), [referências Git](https://docs.github.com/en/rest/git/refs) e [versões e anexos](https://docs.github.com/en/rest/releases/releases). Para testar as recusas locais sem credenciais, execute `scripts\Test-Release.ps1`. Esse teste simula estados de entrega e não comprova a integração real com certificado, autoridade de carimbo ou GitHub.

## Audit an externally signed copy / Conferir uma cópia já assinada

`Sign-Portable.ps1` validates and packages an already signed executable. It does not sign, run or publish it. Use the same PowerShell and .NET versions for both operations. Run from the approved source tree on a fixed local drive without redirected directories. Create the input and output folders first. Set `$hashDoBuildAprovado` to the approved original EXE hash and `$hashDoCertificadoAprovado` to the approved DER certificate hash, both SHA-256. To audit an existing ZIP, set `$dados.Zip` to its path and run only `Verificar` after defining `$dados`.

O utilitário `Sign-Portable.ps1` por si só não assina nem publica. O titular também pode fornecer uma cópia assinada externamente para auditoria. Exija assinatura Authenticode incorporada e carimbo RFC 3161, ambos com SHA-256.

Use a mesma versão de PowerShell e .NET no Windows nas duas operações. Execute na raiz da árvore aprovada, em disco local fixo, sem links ou redirecionamentos de pasta. No exemplo, as pastas de entrada e saída já existem. Preencha as duas variáveis de hash com os valores do registro de aprovação.

```powershell
$versao = (Get-Item -LiteralPath .\aprovado\Traduz.exe).VersionInfo.ProductVersion
$dados = @{
    Validado          = '.\aprovado\Traduz.exe'
    SHA256Validado    = $hashDoBuildAprovado
    Assinado          = '.\assinado\Traduz.exe'
    CertificadoSHA256 = $hashDoCertificadoAprovado
    Zip               = ".\saida\Traduz-$versao-win-x64-portatil.zip"
}
& .\scripts\Sign-Portable.ps1 -Acao Criar @dados
& .\scripts\Sign-Portable.ps1 -Acao Verificar @dados
```

Para auditar uma cópia recebida, ajuste apenas `$dados.Zip` e execute `Verificar`. Preserve o registro retornado com a versão do PowerShell e do .NET. Compare `SHA256Zip` com o valor aprovado antes de distribuir. Disponibilize esse hash por uma via confiável caso decida publicar. Um hash recebido junto de um ZIP desconhecido, sem outra referência, não confirma sua origem.

## What a successful check means / O que a conferência comprova

- The original matches the supplied hash. The signed copy preserves the x64 build except for the PE checksum, certificate table entry and appended signature block.
- Windows accepted the embedded signature, approved certificate and timestamp using cached trust data. Check revocation separately in the signing environment. This check cannot establish SmartScreen reputation.
- The ZIP matches the archive produced from the signed executable and reviewed documents. Recompression can change its hash. Compare `SHA256Zip` with the approved value before distributing the archive. File verification cannot establish who authorised a release.

- O original corresponde ao hash informado. A cópia mantém produto, versão e bytes do build x64, exceto pelo checksum PE, pela entrada da tabela de certificados e pelo bloco de assinatura anexado. O fluxo espera o formato produzido pelo compilador do projeto e um único bloco `WIN_CERTIFICATE` alinhado.
- O Windows aceitou a assinatura incorporada. O verificador exige o certificado aprovado e um carimbo de tempo reconhecido na mesma cadeia. A política usa o cache local para a consulta de revogação, sem baixar dados. Uma cadeia incompleta ou um cache insuficiente pode bloquear a validação. Confira a situação atual da revogação também no ambiente de assinatura. O teste local não garante reputação no SmartScreen.
- O ZIP inteiro coincide com o que a ferramenta gera a partir do EXE assinado e dos documentos da árvore revisada. A ferramenta compara o SHA-256 sem extrair o ZIP recebido. Arquivos extras, alterações, recompressão ou outra implementação de ZIP podem causar divergência. A criação recusa sobrescrever o destino.

O script não executa o aplicativo nem os testes do projeto. A procedência do hash do build, a escolha do editor e a autorização para distribuir permanecem sob responsabilidade de quem aprova a versão.

## Microsoft references / Referências da Microsoft

Consulte o [SignTool](https://learn.microsoft.com/windows/win32/seccrypto/signtool), o [formato PE e os campos de Authenticode](https://learn.microsoft.com/windows/win32/debug/pe-format#appendix-a-calculating-authenticode-pe-image-hash), a [política WinVerifyTrust](https://learn.microsoft.com/windows/win32/api/wintrust/nf-wintrust-winverifytrust), as [opções de verificação offline](https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-wintrust_data) e a [identificação do carimbo](https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-crypt_provider_sgnr).
