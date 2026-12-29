#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Plano','Conferir','Assinar','Publicar','PrepararSemAssinatura','PublicarSemAssinatura')][string]$Acao = 'Plano',
    [string]$Execucao, [string]$Repositorio, [string]$Tag, [string]$Commit,
    [string]$SHA256Validado, [string]$CertificadoSHA256,
    [string]$SignTool, [string]$Thumbprint, [string]$Carimbo,
    [string]$Aprovacao
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$raiz = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Version.ps1')
. (Join-Path $PSScriptRoot 'Portable.ps1')
. (Join-Path $PSScriptRoot 'Publisher.ps1')
$versao = Get-VersaoFonte ([IO.File]::ReadAllText("$raiz\src\Version.cs"))
$candidata = $versao.Contains('-rc.')
$semAssinatura = $Acao -in 'PrepararSemAssinatura','PublicarSemAssinatura'
$publicar = $Acao -in 'Publicar','PublicarSemAssinatura'
$titulo = if ($semAssinatura) { "Traduz $versao (UNSIGNED / SEM ASSINATURA)" } else { "Traduz $versao" }
$nomeSemAssinatura = "Traduz-$versao-win-x64-portatil-sem-assinatura.zip"
$nomeZip = if ($semAssinatura) { $nomeSemAssinatura } else { "Traduz-$versao-win-x64-portatil.zip" }
$nomeFontes = "Traduz-$versao-fontes.zip"
$nomeTeste = "Traduz-$versao-teste-local-x64.zip"
$manifesto = 'SHA256SUMS.txt'

function Assert-Relatorio($Relatorio, $Plano) {
    $nomes = 'Fontes','Nucleo','Interface','Distribuicao','Chromium','Sequencia','Entrega','Validacao','Pacote','Integridade'
    if ($Relatorio.Count -ne $nomes.Count -or $Plano.Count -ne $nomes.Count) { throw 'Grafo incompleto.' }
    foreach ($nome in $nomes) {
        $linha = @($Relatorio | Where-Object Nome -CEQ $nome)
        $no = @($Plano | Where-Object Nome -CEQ $nome)
        if ($linha.Count -ne 1 -or $no.Count -ne 1 -or $linha[0].Estado -cne 'ok' -or
            ($linha[0].Depende -join ',') -cne ($no[0].Depende -join ',')) {
            throw "Grafo invalido em $nome."
        }
    }
}

function Assert-Conteudo([string]$Arquivo, [string[]]$Esperados, [switch]$Portatil) {
    $zip = [IO.Compression.ZipFile]::OpenRead($Arquivo)
    try {
        $vistos = @{}
        foreach ($item in $zip.Entries) {
            $nome = $item.FullName
            $tipo = ($item.ExternalAttributes -shr 16) -band 0xf000
            if ($nome -cnotin $Esperados -or $vistos.ContainsKey($nome) -or $nome -match '(^/|:|\\|\.\.)' -or
                ($item.ExternalAttributes -band 0x410) -or $tipo -notin 0,0x8000) {
                throw "Entrada inesperada no ZIP em $nome."
            }
            $vistos[$nome] = $true
            $esperado = Get-HashEntrada $raiz $nome -Portatil:$Portatil
            $fluxo = $item.Open()
            try {
                if ((Get-FileHash -InputStream $fluxo).Hash -ne $esperado) {
                    throw "Conteudo divergente em $nome."
                }
            } finally { $fluxo.Dispose() }
        }
        if ($vistos.Count -ne $Esperados.Count) { throw 'ZIP incompleto.' }
    } finally { $zip.Dispose() }
}

function Invoke-GitLocal {
    $saida = & git.exe -C $raiz --no-optional-locks @args
    if ($LASTEXITCODE) { throw 'Falha ao verificar o repositorio local.' }
    $saida
}

function Assert-Build {
    $relatorio = (Get-Content -LiteralPath "$pasta\grafo.json" -Raw -Encoding UTF8 | ConvertFrom-Json)
    Assert-Relatorio $relatorio @(& "$PSScriptRoot\BuildGraph.ps1" -Meta Plano)
    if ((Invoke-GitLocal rev-parse HEAD) -cne $Commit -or
        (Invoke-GitLocal status --porcelain --untracked-files=all)) { throw 'Commit divergente ou arvore Git alterada.' }
    $fontes = @(Invoke-GitLocal ls-tree -r --name-only HEAD)
    if ('scripts/Publish.ps1' -cnotin $fontes) { throw 'Raiz incorreta para o commit.' }
    $pacote = "$pasta\pacote"
    $linhas = @(Get-Content -LiteralPath "$pacote\SHA256SUMS.txt")
    $arquivos = @{
        $nomeTeste = @('Traduz.exe','GUIA.md','LICENSE.txt','NOTAS.md','SUPORTE.md','PRIVACIDADE.md')
        $nomeFontes = $fontes
    }
    $somas = @{}
    if ($linhas.Count -ne 2) { throw 'Manifesto incompleto.' }
    foreach ($linha in $linhas) {
        if ($linha -cnotmatch '\A([a-fA-F0-9]{64})  (Traduz-[a-z0-9.-]+\.zip)\z') { throw 'Manifesto invalido.' }
        $soma = $Matches[1]
        $nome = $Matches[2]
        if ($nome -cnotin $arquivos.Keys -or (Get-FileHash -LiteralPath "$pacote\$nome").Hash -ne $soma) {
            throw "Manifesto divergente em $nome."
        }
        Assert-Conteudo "$pacote\$nome" $arquivos[$nome] -Portatil:($nome -ceq $nomeTeste)
        $somas[$nome] = $soma.ToUpperInvariant()
        $arquivos.Remove($nome)
    }
    if ((Get-FileHash -LiteralPath $dados.Validado).Hash -ne $SHA256Validado) { throw 'Build sem aprovacao.' }
    & "$PSScriptRoot\Validate.ps1" | Out-Null
    return $somas
}

function Get-ManifestoSemAssinatura([hashtable]$Somas) {
    $linhas = @(
        "$($Somas[$nomeTeste].ToLowerInvariant())  $nomeZip"
        "$($Somas[$nomeFontes].ToLowerInvariant())  $nomeFontes"
    )
    return ,([Text.Encoding]::ASCII.GetBytes(($linhas -join "`r`n") + "`r`n"))
}

function New-EntregaSemAssinatura([hashtable]$Somas) {
    if (Test-Path -LiteralPath $entrega) { throw 'Entrega existente. Confira a tentativa anterior.' }
    [void](New-Item -Path $entrega -ItemType Directory)
    [IO.File]::Copy("$pasta\pacote\$nomeTeste", "$entrega\$nomeZip", $false)
    [IO.File]::Copy("$pasta\pacote\$nomeFontes", "$entrega\$nomeFontes", $false)
    $saida = [IO.File]::Open("$entrega\$manifesto", [IO.FileMode]::CreateNew)
    try {
        $bytes = Get-ManifestoSemAssinatura $Somas
        $saida.Write($bytes,0,$bytes.Length)
    } finally { $saida.Dispose() }
}

function Assert-EntregaSemAssinatura([hashtable]$Somas) {
    $esperados = [ordered]@{
        $nomeZip = $Somas[$nomeTeste]
        $nomeFontes = $Somas[$nomeFontes]
        $manifesto = Get-Soma (Get-ManifestoSemAssinatura $Somas)
    }
    foreach ($nome in $esperados.Keys) {
        if ((Get-FileHash -LiteralPath "$entrega\$nome").Hash -cne $esperados[$nome]) {
            throw "Entrega divergente em $nome."
        }
    }
    return $esperados
}

function New-Assinatura {
    if ($Thumbprint -notmatch '\A[a-f0-9]{40}\z' -or $Carimbo -notmatch '\Ahttps?://[a-z0-9.-]+(:[0-9]+)?(/[a-z0-9._/-]*)?\z' -or
        $SignTool -notmatch '\A[A-Za-z]:\\.+\\signtool\.exe\z' -or !(Test-Path -LiteralPath $SignTool -PathType Leaf)) {
        throw 'Indique SignTool do Windows SDK, Thumbprint e URL RFC 3161.'
    }
    if (Test-Path -LiteralPath $entrega) { throw 'Pasta de assinatura existente. Confira a tentativa anterior.' }
    $editor = Get-Item -LiteralPath "Cert:\CurrentUser\My\$Thumbprint"
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $der = [BitConverter]::ToString($sha.ComputeHash($editor.RawData)).Replace('-','') }
    finally { $sha.Dispose() }
    if ($der -ne $CertificadoSHA256 -or !$editor.HasPrivateKey) { throw 'Editor indisponivel ou divergente.' }
    [void][IO.Directory]::CreateDirectory($entrega)
    [IO.File]::Copy($dados.Validado, $dados.Assinado, $false)
    if ((Get-FileHash -LiteralPath $dados.Assinado).Hash -ne $SHA256Validado) { throw 'Copia divergente.' }
    & $SignTool sign /s My /sha1 $Thumbprint /fd SHA256 /tr $Carimbo /td SHA256 $dados.Assinado | Out-Host
    if ($LASTEXITCODE) { throw 'Assinatura ou carimbo falhou.' }
    & $SignTool verify /pa /all /tw $dados.Assinado | Out-Host
    if ($LASTEXITCODE) { throw 'SignTool nao confirmou assinatura e carimbo.' }
    & "$PSScriptRoot\Sign-Portable.ps1" -Acao Criar @dados | Out-Null
}

function Invoke-GitHub {
    # A API devolve JSON UTF-8 mesmo em consoles configurados para outra pagina.
    $anterior = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
        $saida = & $gh @args
        if ($LASTEXITCODE) { throw 'Falha no GitHub. Confira a tag e os rascunhos antes de qualquer nova tentativa.' }
        $saida
    } finally { [Console]::OutputEncoding = $anterior }
}

function Assert-TagRemota {
    $ref = Invoke-GitHub api --hostname github.com "$api/git/ref/tags/$Tag" | ConvertFrom-Json
    if ($ref.ref -cne "refs/tags/$Tag") { throw 'Tag divergente.' }
    $objeto = $ref.object
    if ($objeto.type -ceq 'tag') {
        $objeto = (Invoke-GitHub api --hostname github.com "$api/git/tags/$($objeto.sha)" | ConvertFrom-Json).object
    }
    if ($objeto.type -cne 'commit' -or $objeto.sha -cne $Commit) { throw 'Tag fora do commit aprovado.' }
}

function Get-Lancamentos {
    $lista = @(Invoke-GitHub api --hostname github.com "$api/releases?per_page=100" --paginate --jq '.[] | [.tag_name,.id] | @tsv')
    foreach ($linha in $lista) {
        $campos = $linha -split "`t"
        if ($campos[0] -ceq $Tag) { [long]$campos[1] }
    }
}

function Get-NotasLancamento {
    $base = "https://github.com/$Repositorio/blob/$Tag"
    $download = "https://github.com/$Repositorio/releases/download/$Tag"
    @(
        if ($semAssinatura) {
            "**UNSIGNED / SEM ASSINATURA DIGITAL**"
            ""
        }
        "## Traduz for Windows"
        ""
        "Select a sentence and press **Insert**. Translate a draft in place or read a reply in a separate panel. Try two local examples before signing in."
        ""
        "**[Download for Windows x64]($download/$nomeZip)** · [Quick guide]($base/docs/GUIDE.md) · [What's new]($base/CHANGELOG.md) · [Compatibility]($base/docs/COMPATIBILITY.md)"
        ""
        "Requires .NET Framework 4.8. [Verify the ZIP]($base/docs/UPDATING.md), extract all six files into one folder and open **Traduz.exe**. Online translation requires an eligible ChatGPT account and may use your allowance or credits. [Privacy]($base/docs/PRIVACY.md)"
        ""
        if ($semAssinatura) {
            "The executable has no Authenticode signature. Compare the hash with a trusted independent copy before opening it. A match checks the file but cannot identify the publisher. Do not bypass Windows warnings."
            ""
        }
        "## Traduz para Windows"
        ""
        "Selecione uma frase e aperte **Insert**. Traduza um rascunho no próprio editor ou leia a resposta em um painel separado. Pratique com dois exemplos locais antes de entrar na conta."
        ""
        "**[Baixar para Windows x64]($download/$nomeZip)** · [Guia rápido]($base/docs/GUIDE.md) · [Novidades]($base/CHANGELOG.md) · [Compatibilidade]($base/docs/COMPATIBILITY.md)"
        ""
        "Requer .NET Framework 4.8. [Confira o ZIP]($base/docs/UPDATING.md), extraia os seis arquivos em uma pasta e abra **Traduz.exe**. A tradução online exige uma conta elegível do ChatGPT e pode consumir franquia ou créditos. [Privacidade]($base/docs/PRIVACY.md)"
        ""
        if ($semAssinatura) {
            "O executável está sem assinatura Authenticode. Compare o hash com uma referência independente e confiável. O hash confere o arquivo, mas não identifica o editor. Respeite os avisos do Windows."
            ""
        }
        "## SHA-256"
        ""
        "[**$nomeZip**]($download/$nomeZip)"
        ""
        "    $somaZip"
        if ($semAssinatura) {
            ""
            "[**$nomeFontes**]($download/$nomeFontes) · Source code / Código-fonte"
            ""
            "    $($anexos[$nomeFontes])"
            ""
            "[**$manifesto**]($download/$manifesto)"
            ""
            "    $($anexos[$manifesto])"
        }
    ) -join "`n"
}

function Assert-Lancamento($Registro, [bool]$Rascunho) {
    $esperados = if ($semAssinatura) { $anexos } else { @{ $nomeZip = $somaZip } }
    if ($Registro.tag_name -cne $Tag -or $Registro.draft -ne $Rascunho -or $Registro.prerelease -ne $candidata -or
        $Registro.name -cne $titulo -or ($Registro.body -replace '\r\n',"`n") -cne (Get-NotasLancamento) -or
        $Registro.assets.Count -ne $esperados.Count) {
        throw 'Estado remoto ou ZIP divergente. Confira a versao no GitHub.'
    }
    foreach ($nome in $esperados.Keys) {
        $arquivo = @($Registro.assets | Where-Object name -CEQ $nome)
        if ($arquivo.Count -ne 1 -or $arquivo[0].state -cne 'uploaded' -or
            $arquivo[0].digest -ne "sha256:$($esperados[$nome])") {
            throw "ZIP divergente ou anexo incorreto em $nome."
        }
    }
}

function Send-Lancamento {
    # O ZIP e as notas ainda precisam ser conferidos no rascunho antes do PATCH.
    $arquivos = if ($semAssinatura) { foreach ($nome in $anexos.Keys) { Join-Path $entrega $nome } } else { $dados.Zip }
    $opcoes = @('release','create',$Tag) + @($arquivos) + @('--repo',"github.com/$Repositorio",'--verify-tag','--target',$Commit,
                '--draft','--title',$titulo,'--notes',(Get-NotasLancamento))
    if ($candidata) { $opcoes += '--prerelease' }
    Invoke-GitHub @opcoes | Out-Null
    $ids = @(Get-Lancamentos)
    if ($ids.Count -ne 1) { throw 'Rascunho remoto ambiguo.' }
    $alvo = "$api/releases/$($ids[0])"
    Assert-Lancamento (Invoke-GitHub api --hostname github.com $alvo | ConvertFrom-Json) $true
    Assert-TagRemota
    $pre = $candidata.ToString().ToLowerInvariant()
    $maisRecente = (!$candidata).ToString().ToLowerInvariant()
    Invoke-GitHub api --hostname github.com $alvo --method PATCH -F draft=false -F "prerelease=$pre" -f "make_latest=$maisRecente" | Out-Null
    $final = Invoke-GitHub api --hostname github.com $alvo | ConvertFrom-Json
    Assert-Lancamento $final $false
    Assert-TagRemota
    $final.html_url
}

function Publish-Versao {
    $gh = (Get-Command gh.exe -CommandType Application).Source
    $api = "repos/$Repositorio"
    $repo = Invoke-GitHub api --hostname github.com $api | ConvertFrom-Json
    if ($repo.full_name -cne $Repositorio -or !$repo.permissions.push) { throw 'Destino ou permissao divergente.' }
    Assert-TagRemota
    if (@(Get-Lancamentos).Count) { throw 'Ja existe uma versao ou um rascunho para esta tag.' }
    # Arquivo exclusivo e permanente. Uma falha de rede pode ocorrer depois da escrita remota.
    $registro = [IO.File]::Open("$entrega\tentativa.txt", [IO.FileMode]::CreateNew)
    try {
        $bytes = [Text.Encoding]::ASCII.GetBytes($Aprovacao)
        $registro.Write($bytes,0,$bytes.Length)
    } finally { $registro.Dispose() }
    Send-Lancamento
}

function Invoke-EntregaSemAssinatura([hashtable]$Somas) {
    Assert-SemAssinatura $dados.Validado
    if (!$publicar) { New-EntregaSemAssinatura $Somas }
    $travas = @()
    try {
        foreach ($nome in $nomeZip,$nomeFontes,$manifesto) {
            $item = Get-Item -LiteralPath "$entrega\$nome"
            if ($item.LinkType -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Link recusado.' }
            $travas += [IO.File]::OpenRead($item.FullName)
        }
        $anexos = Assert-EntregaSemAssinatura $Somas
        $somaZip = $anexos[$nomeZip]
        $linha = $prefixo + $anexos[$manifesto]
        if (!$publicar) {
            return [pscustomobject]@{
                Titulo=$titulo; Pasta=$entrega; Anexos=$anexos; Notas=Get-NotasLancamento; ParaRevisao=$linha
            }
        }
        if ($Aprovacao -cne $linha) { throw 'SHA-256 do manifesto diferente da aprovacao.' }
        if (Test-Path -LiteralPath "$entrega\tentativa.txt") { throw 'Tentativa anterior. Confira o GitHub.' }
        Publish-Versao
    } finally { foreach ($trava in $travas) { $trava.Dispose() } }
}

if ($Acao -eq 'Plano') {
    return [pscustomobject]@{
        Acao='Plano'; Versao=$versao; Tag="v$versao"; Anexo=$nomeZip
        SemAssinatura=@($nomeSemAssinatura,$nomeFontes,$manifesto); PreLancamento=$candidata; Publica=$false
    }
}
if ($publicar -and !$Aprovacao) { throw 'Falta aprovacao explicita da publicacao.' }
if (!$publicar -and $Aprovacao) { throw 'Aprovacao exclusiva da etapa de publicacao.' }
if ($Repositorio -notmatch '\A[a-z0-9][a-z0-9-]{0,38}/[a-z0-9_-][a-z0-9_.-]{0,99}\z' -or
    $Repositorio.EndsWith('.git') -or $Tag -cne "v$versao" -or $Commit -cnotmatch '\A[0-9a-f]{40}\z') {
    throw 'Confira repositorio, tag e commit explicitos.'
}
if ($SHA256Validado -notmatch '\A[a-f0-9]{64}\z') { throw 'Exigido SHA-256 do build.' }
if ($semAssinatura) {
    if ($PSVersionTable.PSVersion -lt [version]'7.2') { throw 'Use PowerShell 7.2 ou superior.' }
    if ($CertificadoSHA256 -or $SignTool -or $Thumbprint -or $Carimbo) { throw 'Nao combine os fluxos de assinatura.' }
    $prefixo = "PUBLICAR SEM ASSINATURA github.com/$Repositorio $versao $Tag $Commit "
    Write-Warning 'UNSIGNED / SEM ASSINATURA DIGITAL. SHA-256 nao autentica o editor.'
} else {
    if ($Acao -ne 'Conferir' -and $CertificadoSHA256 -notmatch '\A[a-f0-9]{64}\z') { throw 'Exigido SHA-256 do certificado.' }
    $prefixo = "PUBLICAR github.com/$Repositorio $versao $Tag $Commit "
}
if ($publicar -and $Aprovacao -cnotmatch ('\A' + [regex]::Escape($prefixo) + '[0-9A-F]{64}\z')) {
    throw 'Aprovacao divergente.'
}
if (!$Execucao) { throw 'Indique a pasta da execucao completa.' }
$pasta = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Execucao)
if ($pasta -notmatch '\A[A-Z]:\\[^:#]+\z' -or [IO.DriveInfo]::new([IO.Path]::GetPathRoot($pasta)).DriveType -ne 'Fixed') {
    throw 'Exigido disco local fixo e caminho sem #.'
}
$entrega = if ($semAssinatura) { Join-Path $pasta 'sem-assinatura' } else { Join-Path $pasta 'assinado' }
for ($dir = $entrega; $dir; $dir = [IO.Path]::GetDirectoryName($dir)) {
    if ((Test-Path -LiteralPath $dir) -and ([IO.File]::GetAttributes($dir) -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Pasta redirecionada.'
    }
}
$dados = @{
    Validado="$raiz\bin\Traduz.exe"; SHA256Validado=$SHA256Validado; CertificadoSHA256=$CertificadoSHA256
    Assinado="$entrega\Traduz.exe"; Zip="$entrega\$nomeZip"
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$somas = Assert-Build
if ($Acao -eq 'Conferir') { return 'OK grafo, commit, arquivos, manifesto e build local' }
if ($semAssinatura) {
    Invoke-EntregaSemAssinatura $somas
    return
}
if ($Acao -eq 'Assinar') { New-Assinatura }
$trava = [IO.File]::OpenRead($dados.Zip)
try {
    $resultado = & "$PSScriptRoot\Sign-Portable.ps1" -Acao Verificar @dados
    $somaZip = $resultado.SHA256Zip
    if ($Acao -eq 'Assinar') {
        $resultado | Add-Member -NotePropertyName Notas -NotePropertyValue (Get-NotasLancamento)
        $resultado | Add-Member -NotePropertyName ParaRevisao -NotePropertyValue ($prefixo + $somaZip) -PassThru
        return
    }
    if ($Aprovacao -cne ($prefixo + $somaZip)) { throw 'SHA-256 do ZIP diferente da aprovacao.' }
    if (Test-Path -LiteralPath "$entrega\tentativa.txt") { throw 'Tentativa anterior. Confira o GitHub.' }
    Publish-Versao
} finally { $trava.Dispose() }
