#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Plano','Conferir','Assinar','Publicar')][string]$Acao = 'Plano',
    [string]$Execucao, [string]$Repositorio, [string]$Tag, [string]$Commit,
    [string]$SHA256Validado, [string]$CertificadoSHA256,
    [string]$SignTool, [string]$Thumbprint, [string]$Carimbo,
    [string]$Aprovacao
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$raiz = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Versao.ps1')
$versao = Get-VersaoFonte ([IO.File]::ReadAllText("$raiz\Versao.cs"))
$candidata = $versao.Contains('-rc.')
$titulo = "Traduz $versao"
$nomeZip = "Traduz-$versao-win-x64-portatil.zip"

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

function Assert-Conteudo([string]$Arquivo, [string[]]$Esperados) {
    $zip = [IO.Compression.ZipFile]::OpenRead($Arquivo)
    try {
        $vistos = @{}
        foreach ($item in $zip.Entries) {
            $nome = $item.FullName
            if ($nome -cnotin $Esperados -or $vistos.ContainsKey($nome) -or $nome -match '(^/|:|\\|\.\.)') {
                throw "Entrada inesperada no ZIP em $nome."
            }
            $vistos[$nome] = $true
            $local = if ($nome -ceq 'Traduz.exe') { "$raiz\bin\Traduz.exe" } else { Join-Path $raiz $nome }
            $fluxo = $item.Open()
            try {
                if ((Get-FileHash -InputStream $fluxo).Hash -ne (Get-FileHash -LiteralPath $local).Hash) {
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
    Assert-Relatorio $relatorio @(& "$raiz\Grafo.ps1" -Meta Plano)
    if ((Invoke-GitLocal rev-parse HEAD) -cne $Commit -or
        (Invoke-GitLocal status --porcelain --untracked-files=all)) { throw 'Commit divergente ou arvore Git alterada.' }
    $fontes = @(Invoke-GitLocal ls-tree -r --name-only HEAD)
    if ('publicacao/Publicar.ps1' -cnotin $fontes) { throw 'Raiz incorreta para o commit.' }
    $pacote = "$pasta\pacote"
    $linhas = @(Get-Content -LiteralPath "$pacote\SHA256SUMS.txt")
    $arquivos = @{
        "Traduz-$versao-teste-local-x64.zip" = @('Traduz.exe','GUIA.md','LICENSE.txt','NOTAS.md','SUPORTE.md','PRIVACIDADE.md')
        "Traduz-$versao-fontes.zip" = $fontes
    }
    if ($linhas.Count -ne 2) { throw 'Manifesto incompleto.' }
    foreach ($linha in $linhas) {
        if ($linha -cnotmatch '\A([a-fA-F0-9]{64})  (Traduz-[a-z0-9.-]+\.zip)\z') { throw 'Manifesto invalido.' }
        $soma = $Matches[1]
        $nome = $Matches[2]
        if ($nome -cnotin $arquivos.Keys -or (Get-FileHash -LiteralPath "$pacote\$nome").Hash -ne $soma) {
            throw "Manifesto divergente em $nome."
        }
        Assert-Conteudo "$pacote\$nome" $arquivos[$nome]
        $arquivos.Remove($nome)
    }
    if ((Get-FileHash -LiteralPath $dados.Validado).Hash -ne $SHA256Validado) { throw 'Build sem aprovacao.' }
    & "$PSScriptRoot\Conferir.ps1" | Out-Null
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
    & "$PSScriptRoot\Assinar-Portatil.ps1" -Acao Criar @dados | Out-Null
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
    @(
        "Tradutor portátil para Windows x64. Selecione uma frase e pressione **Insert** para traduzir."
        ""
        "Baixe **$nomeZip**, extraia os seis arquivos e abra **Traduz.exe**. Os arquivos de código-fonte são destinados à compilação."
        ""
        "Requer .NET Framework 4.8, internet e uma conta elegível do ChatGPT. Os pedidos podem usar franquia ou créditos. A prática funciona localmente."
        ""
        "[Guia rápido]($base/GUIA.md) · [O que mudou]($base/NOTAS.md) · [Privacidade]($base/PRIVACIDADE.md) · [Suporte]($base/SUPORTE.md)"
        ""
        "SHA-256 do ZIP portátil"
        ""
        "    $somaZip"
    ) -join "`n"
}

function Assert-Lancamento($Registro, [bool]$Rascunho) {
    if ($Registro.tag_name -cne $Tag -or $Registro.draft -ne $Rascunho -or $Registro.prerelease -ne $candidata -or
        $Registro.name -cne $titulo -or ($Registro.body -replace '\r\n',"`n") -cne (Get-NotasLancamento) -or
        $Registro.assets.Count -ne 1 -or $Registro.assets[0].name -cne $nomeZip -or
        $Registro.assets[0].state -cne 'uploaded' -or $Registro.assets[0].digest -ne "sha256:$somaZip") {
        throw 'Estado remoto ou ZIP divergente. Confira a versao no GitHub.'
    }
}

function Send-Lancamento {
    # O ZIP e as notas ainda precisam ser conferidos no rascunho antes do PATCH.
    $opcoes = @('release','create',$Tag,$dados.Zip,'--repo',"github.com/$Repositorio",'--verify-tag','--target',$Commit,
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

if ($Acao -eq 'Plano') {
    return [pscustomobject]@{ Acao='Plano'; Versao=$versao; Tag="v$versao"; Anexo=$nomeZip; PreLancamento=$candidata; Publica=$false }
}
if ($Acao -eq 'Publicar' -and !$Aprovacao) { throw 'Falta aprovacao explicita da publicacao.' }
if ($Repositorio -notmatch '\A[a-z0-9][a-z0-9-]{0,38}/[a-z0-9_-][a-z0-9_.-]{0,99}\z' -or
    $Repositorio.EndsWith('.git') -or $Tag -cne "v$versao" -or $Commit -cnotmatch '\A[0-9a-f]{40}\z') {
    throw 'Confira repositorio, tag e commit explicitos.'
}
if ($SHA256Validado -notmatch '\A[a-f0-9]{64}\z') { throw 'Exigido SHA-256 do build.' }
if ($Acao -ne 'Conferir' -and $CertificadoSHA256 -notmatch '\A[a-f0-9]{64}\z') { throw 'Exigido SHA-256 do certificado.' }
$prefixo = "PUBLICAR github.com/$Repositorio $versao $Tag $Commit "
if ($Acao -eq 'Publicar' -and $Aprovacao -cnotmatch ('\A' + [regex]::Escape($prefixo) + '[0-9A-F]{64}\z')) {
    throw 'Aprovacao divergente.'
}
if (!$Execucao) { throw 'Indique a pasta da execucao completa.' }
$pasta = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Execucao)
if ($pasta -notmatch '\A[A-Z]:\\[^:#]+\z' -or [IO.DriveInfo]::new([IO.Path]::GetPathRoot($pasta)).DriveType -ne 'Fixed') {
    throw 'Exigido disco local fixo e caminho sem #.'
}
$entrega = Join-Path $pasta 'assinado'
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
Assert-Build
if ($Acao -eq 'Conferir') { return 'OK grafo, commit, arquivos, manifesto e build local' }
if ($Acao -eq 'Assinar') { New-Assinatura }
$trava = [IO.File]::OpenRead($dados.Zip)
try {
    $resultado = & "$PSScriptRoot\Assinar-Portatil.ps1" -Acao Verificar @dados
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
