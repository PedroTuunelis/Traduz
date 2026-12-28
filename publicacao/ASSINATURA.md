# ZIP portátil do Traduz para Windows x64

Este procedimento é para o responsável pela distribuição. O usuário final recebe somente `Traduz.exe`, `GUIA.md`, `PRIVACIDADE.md`, `LICENSE.txt`, `SUPORTE.md` e `NOTAS.md` na raiz do ZIP. Não há instalador, script ou canal automático de atualização nesse pacote.

## Fluxo do responsável pela distribuição

Use PowerShell 7.2 ou posterior com o grafo desta versão. O modo local `Conferir` aceita a ausência de `CertificadoSHA256` para que os arquivos possam ser revisados antes de ter o certificado. Assinatura e publicação exigem esse valor.

`Publicar.ps1` separa a conferência offline, a assinatura e a publicação. Executá-lo sem parâmetros só mostra o plano. Nenhum push, agendamento ou teste dispara uma publicação. A única carga enviada como anexo é o ZIP portátil com o executável assinado. O GitHub também oferece arquivos de código do commit da tag.

1. Revise o commit de Tuunelis, licença MIT, os cinco documentos e o repositório de destino. Use Git para Windows e uma árvore limpa em disco local fixo. Execute `Grafo.ps1 -Meta Pacote` com o SDK do WebView2, gravando os resultados em pasta nova fora do repositório. Preserve essa pasta e o `bin\Traduz.exe` original. Uma recompilação pode mudar os bytes.
2. Registre na aprovação do build o SHA-256 do EXE validado e, por uma fonte independente, o SHA-256 do certificado público do titular em DER binário. Para um arquivo DER, use `(Get-FileHash -LiteralPath .\editor.cer -Algorithm SHA256).Hash`. Não inclua chaves, senhas ou tokens no projeto.
3. Preencha as variáveis do exemplo com valores já revisados. Use o identificador completo do commit em minúsculas e a tag indicada por `Plano`. Execute da raiz do projeto e mantenha a mesma versão do PowerShell e do .NET entre as etapas.

```powershell
& .\publicacao\Publicar.ps1
$alvo = @{
    Execucao          = $pastaDoGrafo
    Repositorio       = $proprietarioERepositorio
    Commit            = $commitAprovado
    Tag               = $tagAprovada
    SHA256Validado    = $hashDoBuildAprovado
    CertificadoSHA256 = $hashDoCertificadoAprovado
}
& .\publicacao\Publicar.ps1 -Acao Conferir @alvo
```

`Conferir` exige as dez etapas do grafo concluídas com suas dependências, manifesto de dois arquivos, documentos e EXE idênticos aos do ZIP de teste e fontes idênticas à árvore limpa do commit. O formato do repositório é `proprietario/repositorio`. Os registros locais dependem de um ambiente de build confiável. Preserve os originais.

### Assinar com autorização do titular

Use o caminho completo do SignTool do Windows SDK, a URL RFC 3161 da autoridade escolhida pelo titular e a impressão digital de 40 dígitos do certificado de assinatura de código em `CurrentUser\My`. O SHA-1 serve apenas para selecionar o certificado. O script compara o DER por SHA-256, assina uma cópia com `/fd SHA256` e usa `/tr` e `/td SHA256` para o carimbo. Essa etapa pode acessar a internet e exigir interação com o dispositivo do titular.

```powershell
$assinatura = @{
    SignTool   = $caminhoDoSignTool
    Thumbprint = $impressaoDoTitular
    Carimbo    = $urlDaAutoridade
}
$pacote = & .\publicacao\Publicar.ps1 -Acao Assinar @alvo @assinatura
$pacote | Format-List
```

O SignTool confere a cópia. `Assinar-Portatil.ps1` cria e reconfere o ZIP na subpasta `assinado` da execução. Uma pasta já existente bloqueia nova assinatura. Guarde o resultado, examine o ZIP e confira o SHA-256 por uma via confiável.

### Publicar somente após nova aprovação

Confira o título, o texto em `Notas`, o anexo e o canal indicado por `PreLancamento` no plano. O responsável deve aprovar expressamente o texto completo de `ParaRevisao`, com destino, versão, tag, commit e SHA-256 do ZIP. Guarde essa aprovação fora do projeto. O texto vincula a decisão ao pacote e ao destino, mas não autentica quem aprovou. Nunca passe a saída de `Assinar` automaticamente para `Publicar`.

O repositório de destino em github.com precisa ter uma tag protegida já apontando para o commit aprovado. A automação aceita tag leve ou anotada diretamente sobre o commit. Use o GitHub CLI autenticado com acesso de escrita a conteúdo. Mantenha um único responsável pela operação.

```powershell
$autorizacao = Read-Host 'Cole a linha PUBLICAR recebida na aprovacao'
& .\publicacao\Publicar.ps1 -Acao Publicar @alvo -Aprovacao $autorizacao
```

A automação repete as verificações, bloqueia qualquer versão ou rascunho já associado à tag e registra `assinado\tentativa.txt` antes de gravar no GitHub. Cria um rascunho e confere tag, canal, título, notas, nome e SHA-256 do anexo. Uma versão como `1.0.0` é publicada como estável e marcada como a mais recente. Uma versão com sufixo `-rc.N` continua como pré-lançamento. Após publicar, a automação confere de novo os dados e devolve o endereço. A operação envolve várias chamadas. Em caso de erro, confira versões, rascunhos, tag e anexos no GitHub. Não apague o registro nem repita a operação sem resolver a tentativa anterior. Nenhuma tentativa é desfeita ou repetida automaticamente.

Consulte [gh release create](https://cli.github.com/manual/gh_release_create), [gh api](https://cli.github.com/manual/gh_api), [referências Git](https://docs.github.com/en/rest/git/refs) e [versões e anexos](https://docs.github.com/en/rest/releases/releases). Para testar as recusas locais sem credenciais, execute `publicacao\Testar-Fluxo.ps1`. Esse teste simula estados de entrega e não comprova a integração real com certificado, autoridade de carimbo ou GitHub.

## Conferência manual de uma cópia já assinada

O utilitário `Assinar-Portatil.ps1` por si só não assina nem publica. O titular também pode fornecer uma cópia assinada externamente para auditoria. Exija assinatura Authenticode incorporada e carimbo RFC 3161, ambos com SHA-256.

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
& .\publicacao\Assinar-Portatil.ps1 -Acao Criar @dados
& .\publicacao\Assinar-Portatil.ps1 -Acao Verificar @dados
```

Para auditar uma cópia recebida, ajuste apenas `$dados.Zip` e execute `Verificar`. Preserve o registro retornado com a versão do PowerShell e do .NET. Compare `SHA256Zip` com o valor aprovado antes de distribuir. Disponibilize esse hash por uma via confiável caso decida publicar. Um hash recebido junto de um ZIP desconhecido, sem outra referência, não confirma sua origem.

## O que um resultado positivo comprova

- O original corresponde ao hash informado. A cópia mantém produto, versão e bytes do build x64, exceto pelo checksum PE, pela entrada da tabela de certificados e pelo bloco de assinatura anexado. O fluxo espera o formato produzido pelo compilador do projeto e um único bloco `WIN_CERTIFICATE` alinhado.
- O Windows aceitou a assinatura incorporada. O verificador exige o certificado aprovado e um carimbo de tempo reconhecido na mesma cadeia. A política usa o cache local para a consulta de revogação, sem baixar dados. Uma cadeia incompleta ou um cache insuficiente pode bloquear a validação. Confira a situação atual da revogação também no ambiente de assinatura. O teste local não garante reputação no SmartScreen.
- O ZIP inteiro coincide com o que a ferramenta gera a partir do EXE assinado e dos documentos da árvore revisada. A ferramenta compara o SHA-256 sem extrair o ZIP recebido. Arquivos extras, alterações, recompressão ou outra implementação de ZIP podem causar divergência. A criação recusa sobrescrever o destino.

O script não executa o aplicativo nem os testes do projeto. A procedência do hash do build, a escolha do editor e a autorização para distribuir permanecem sob responsabilidade de quem aprova a versão.

## Referências da Microsoft

Consulte o [SignTool](https://learn.microsoft.com/windows/win32/seccrypto/signtool), o [formato PE e os campos de Authenticode](https://learn.microsoft.com/windows/win32/debug/pe-format#appendix-a-calculating-authenticode-pe-image-hash), a [política WinVerifyTrust](https://learn.microsoft.com/windows/win32/api/wintrust/nf-wintrust-winverifytrust), as [opções de verificação offline](https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-wintrust_data) e a [identificação do carimbo](https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-crypt_provider_sgnr).
