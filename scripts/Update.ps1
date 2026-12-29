#requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Pasta,
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$SHA256Zip,
    [ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$CertificadoSHA256,
    [switch]$AceitarSemAssinatura,
    [switch]$Aplicar
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (!$IsWindows) { throw 'O Traduz exige Windows.' }
if ($AceitarSemAssinatura) {
    if ($CertificadoSHA256) { throw 'Não combine certificado e atualização sem assinatura.' }
    Write-Warning 'UNSIGNED / SEM ASSINATURA DIGITAL. Confirme o SHA-256 por uma via independente. O hash não identifica o editor.'
} elseif (!$CertificadoSHA256) { throw 'Exigido SHA-256 do certificado do editor aprovado.' }
. (Join-Path $PSScriptRoot 'Publisher.ps1')
$arquivos = 'Traduz.exe','GUIA.md','PRIVACIDADE.md','LICENSE.txt','SUPORTE.md','NOTAS.md'

function Get-CaminhoSeguro([string]$Nome) {
    if ($Nome -match '^[\\/]{2}|:(?![\\/])|^.*:.*:' -or $PWD.Provider.Name -ne 'FileSystem') {
        throw 'Use um caminho local sem fluxos alternativos.'
    }
    $local = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($Nome, $PWD.Path))
    if ($local -notmatch '^[a-z]:\\[^:]+$' -or [IO.DriveInfo]::new($local).DriveType -ne 'Fixed') {
        throw 'Use uma pasta dedicada em disco local fixo.'
    }
    $caminho = [IO.Path]::GetPathRoot($local)
    foreach ($parte in $local.Substring(3).Split('\')) {
        if ($parte -match '[. ]$') { throw 'Caminho ambíguo.' }
        $caminho = [IO.Path]::Combine($caminho,$parte)
        $item = Get-Item -Force -LiteralPath $caminho
        if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $item.LinkType) {
            throw "Link recusado em $caminho."
        }
    }
    return $local
}

function Get-Inventario([string]$Diretorio) {
    $itens = @(Get-ChildItem -LiteralPath $Diretorio -Force)
    if ($itens.Count -ne $arquivos.Count) { throw 'Use uma pasta dedicada com os seis arquivos do Traduz.' }
    $somas = @{}
    foreach ($item in $itens) {
        if ($item.PSIsContainer -or [array]::IndexOf($arquivos,$item.Name) -lt 0 -or $item.LinkType -or
            ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or !$item.Length -or $item.Length -gt 16MB) {
            throw "Arquivo ausente, inesperado ou link em $Diretorio."
        }
        $somas[$item.Name] = (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
    }
    return $somas
}

function Assert-Inventario([string]$Diretorio, [hashtable]$Esperado) {
    $lido = Get-Inventario $Diretorio
    foreach ($nome in $arquivos) {
        if ($lido[$nome] -ne $Esperado[$nome]) { throw "Conteúdo divergente em $Diretorio\$nome." }
    }
}

function Expand-Portatil([string]$Origem, [string]$Destino) {
    $entrada = [IO.File]::OpenRead($Origem)
    try {
        if ($entrada.Length -gt 24MB -or (Get-FileHash -InputStream $entrada -Algorithm SHA256).Hash -ne $SHA256Zip) {
            throw 'Tamanho ou SHA-256 do ZIP divergente.'
        }
        $entrada.Position = 0
        $zona = $Origem + ':Zone.Identifier'
        $marca = $null
        if ([IO.File]::Exists($zona)) {
            if ([IO.FileInfo]::new($zona).Length -gt 64KB) { throw 'Marca de origem muito grande.' }
            $marca = [IO.File]::ReadAllBytes($zona)
        }
        $pacote = [IO.Compression.ZipArchive]::new($entrada, [IO.Compression.ZipArchiveMode]::Read, $true)
        try {
            if ($pacote.Entries.Count -ne $arquivos.Count) { throw 'O ZIP deve conter exatamente seis arquivos.' }
            $somas = @{}
            foreach ($item in $pacote.Entries) {
                $nome = $item.FullName
                $tipo = ($item.ExternalAttributes -shr 16) -band 0xf000
                if ([array]::IndexOf($arquivos,$nome) -lt 0 -or $somas.ContainsKey($nome) -or
                    ($item.ExternalAttributes -band 0x410) -or $tipo -notin 0,0x8000) {
                    throw 'Nome, duplicata ou link recusado no ZIP.'
                }
                $limite = if ($nome -ceq 'Traduz.exe') { 16MB } else { 1MB }
                if ($item.Length -lt 1 -or $item.Length -gt $limite) { throw "Tamanho inválido em $nome." }
                $dados = [byte[]]::new($item.Length)
                $fluxo = $item.Open()
                try {
                    $lidos = 0
                    while ($lidos -lt $dados.Length) {
                        $n = $fluxo.Read($dados, $lidos, $dados.Length - $lidos)
                        if (!$n) { throw "Entrada truncada em $nome." }
                        $lidos += $n
                    }
                    if ($fluxo.ReadByte() -ne -1) { throw "Entrada grande demais em $nome." }
                } finally { $fluxo.Dispose() }
                $somas[$nome] = Get-Soma $dados
                $alvo = Join-Path $Destino $nome
                $saida = [IO.File]::Open($alvo, 'CreateNew', 'Write', 'None')
                try { $saida.Write($dados,0,$dados.Length) } finally { $saida.Dispose() }
                # Preservar a marca de origem de downloads, sem desbloquear arquivos.
                if ($marca) { [IO.File]::WriteAllBytes($alvo + ':Zone.Identifier',$marca) }
            }
            return $somas
        } finally { $pacote.Dispose() }
    } finally { $entrada.Dispose() }
}

function Get-VersaoTraduz([string]$Exe) {
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($Exe)
    if ($info.CompanyName -cne 'Tuunelis' -or $info.ProductName -cne 'Traduz' -or
        $info.OriginalFilename -ine 'Traduz.exe' -or
        $info.ProductVersion -cnotmatch '\A[0-9]+\.[0-9]+\.[0-9]+(-rc\.[0-9]+)?\z') {
        throw 'Esperado Traduz de Tuunelis com versão estável ou RC.'
    }
    return [semver]$info.ProductVersion
}

function Assert-Avanco([semver]$Atual, [semver]$Nova, [version]$ArquivoAtual, [version]$ArquivoNovo) {
    # Distribuições locais 1.0.0 anteriores podem ter outro número de compilação.
    if ($AceitarSemAssinatura -and $Nova -eq $Atual -and $ArquivoAtual -and $ArquivoNovo -and
        $ArquivoNovo -gt $ArquivoAtual) { return }
    if ($Nova -le $Atual) { throw 'A versão oferecida precisa ser superior à instalada.' }
}

function Install-Pastas([string]$Atual, [string]$Nova, [string]$Backup, [hashtable]$Antes, [hashtable]$Depois) {
    Assert-Inventario $Atual $Antes
    Assert-Inventario $Nova $Depois
    [IO.Directory]::Move($Atual,$Backup)
    $trocou = $false
    try {
        [IO.Directory]::Move($Nova,$Atual)
        $trocou = $true
        Assert-Inventario $Atual $Depois
        Assert-Inventario $Backup $Antes
    } catch {
        $falha = $_.Exception.Message
        try {
            if ($trocou) { [IO.Directory]::Move($Atual,$Nova) }
            [IO.Directory]::Move($Backup,$Atual)
            Assert-Inventario $Atual $Antes
        } catch {
            throw "Falha na troca ($falha) e na reversão. Confira $Backup e $Atual antes de abrir o Traduz. $_"
        }
        throw "Atualização revertida. $falha"
    }
}

function Invoke-Atualizacao {
    $atual = Get-CaminhoSeguro $Pasta
    $origem = Get-CaminhoSeguro $Zip
    if (![IO.Directory]::Exists($atual) -or [IO.Path]::GetExtension($origem) -ine '.zip') {
        throw 'Indique uma pasta instalada e um ZIP portátil.'
    }
    $antes = Get-Inventario $atual
    $exeAtual = Join-Path $atual 'Traduz.exe'
    $versaoAtual = Get-VersaoTraduz $exeAtual
    $arquivoAtual = [version][Diagnostics.FileVersionInfo]::GetVersionInfo($exeAtual).FileVersion
    if ($AceitarSemAssinatura) { Assert-SemAssinatura $exeAtual }
    $id = [guid]::NewGuid().ToString('N')
    $nova = "$atual.preparo-$id"
    $backup = "$atual.backup-$id"
    $preparo = New-Item -Path $nova -ItemType Directory
    try {
        $depois = Expand-Portatil $origem $nova
        $exe = Join-Path $nova 'Traduz.exe'
        $leitura = [IO.File]::OpenRead($exe)
        try {
            if ($AceitarSemAssinatura) {
                Assert-SemAssinatura $exe
            } else {
                Assert-Editor $exe
                $pe = [Reflection.PortableExecutable.PEReader]::new($leitura)
                try {
                    if ($pe.PEHeaders.CoffHeader.Machine -ne 'Amd64' -or !$pe.PEHeaders.PEHeader.CertificateTableDirectory.Size) {
                        throw 'Esperado um EXE x64 com assinatura incorporada.'
                    }
                } finally { $pe.Dispose() }
            }
            $versaoNova = Get-VersaoTraduz $exe
            $arquivoNovo = [version][Diagnostics.FileVersionInfo]::GetVersionInfo($exe).FileVersion
            Assert-Avanco $versaoAtual $versaoNova $arquivoAtual $arquivoNovo
        } finally { $leitura.Dispose() }
        Assert-Inventario $nova $depois
        if ($Aplicar) {
            $livre = $false
            $reserva = [Threading.Mutex]::new($false,'Local\Tuunelis.Traduz.App',[ref]$livre)
            try {
                if (!$livre -or [Diagnostics.Process]::GetProcessesByName('Traduz').Count) {
                    throw 'Feche o Traduz pelo menu Sair e tente novamente.'
                }
                Install-Pastas $atual $nova $backup $antes $depois
            } finally { $reserva.Dispose() }
        }
        [pscustomobject]@{
            Acao = if ($Aplicar) { 'Atualizado' } else { 'Plano' }
            Pasta = $atual
            Anterior = $versaoAtual.ToString()
            Nova = $versaoNova.ToString()
            BuildAnterior = $arquivoAtual.ToString()
            BuildNovo = $arquivoNovo.ToString()
            AssinaturaVerificada = !$AceitarSemAssinatura
            SHA256Zip = $SHA256Zip
            Backup = if ($Aplicar) { $backup }
            SHA256Anterior = $antes['Traduz.exe']
            SHA256Novo = $depois['Traduz.exe']
        }
    } finally {
        if ($preparo.FullName -eq $nova -and [IO.Directory]::Exists($nova)) {
            [void](Get-CaminhoSeguro $nova)
            foreach ($nome in $arquivos) { [IO.File]::Delete((Join-Path $nova $nome)) }
            [IO.Directory]::Delete($nova)
        }
    }
}

Invoke-Atualizacao
