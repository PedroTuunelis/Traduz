#requires -Version 7.2
[CmdletBinding()]
param([string]$Laboratorio = (Join-Path ([IO.Path]::GetTempPath()) 'Traduz-atualizacao'))
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$scriptAtualizar = Join-Path $PSScriptRoot 'Update.ps1'
. (Join-Path $PSScriptRoot 'Portable.ps1')
$fonte = Split-Path -Parent $PSScriptRoot
$nomes = 'Traduz.exe','GUIA.md','PRIVACIDADE.md','LICENSE.txt','SUPORTE.md','NOTAS.md'
function Assert-Recusa([scriptblock]$Teste, [string]$Padrao) {
    try { & $Teste | Out-Null }
    catch {
        if ($_.Exception.Message -notmatch $Padrao) { throw }
        return
    }
    throw "Falhou a recusa esperada por $Padrao."
}

function New-Amostra([string]$Alvo,[string[]]$Lista,[switch]$Link) {
    $pacote = [IO.Compression.ZipFile]::Open($Alvo, 'Create')
    try {
        for ($i=0; $i -lt $Lista.Length; $i++) {
            $arquivo = Join-Path $instalacao $nomes[$i % $nomes.Length]
            $entrada = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($pacote,$arquivo,$Lista[$i])
            if ($Link -and $i -eq 1) { $entrada.ExternalAttributes = 0xa1ff0000 }
        }
    } finally { $pacote.Dispose() }
    return (Get-FileHash -LiteralPath $Alvo).Hash
}

$base = [IO.Path]::GetFullPath($Laboratorio,$PWD.Path)
$temporario = Join-Path $base ([guid]::NewGuid().ToString('N'))
$instalacao = Join-Path $temporario 'Traduz'
$amostra = Join-Path $temporario 'local.zip'
[void][IO.Directory]::CreateDirectory($instalacao)
try {
    foreach ($nome in $nomes) {
        $destino = Join-Path $instalacao $nome
        if ($nome -ceq 'Traduz.exe') { [IO.File]::Copy((Join-Path $fonte 'bin\Traduz.exe'), $destino) }
        else { [IO.File]::WriteAllBytes($destino, (Get-DocumentoPortatil $fonte $nome)) }
    }
    $preferencia = Join-Path $temporario 'externa.perfil'
    [IO.File]::WriteAllText($preferencia,'preservar')
    $dados = @{Pasta=$instalacao; Zip=$amostra; CertificadoSHA256=('A'*64); SHA256Zip=(New-Amostra $amostra $nomes)}
    # Exercita o script real e carrega as funções para os testes unitários.
    try { . $scriptAtualizar @dados; throw 'Plano aceitou o EXE local sem assinatura.' }
    catch { if ($_.Exception.Message -notmatch 'Authenticode offline falhou \(0x800B0100\)') { throw } }
    $inicial = Get-Inventario $instalacao
    Assert-Recusa { & $scriptAtualizar @dados -Aplicar } 'Authenticode offline falhou \(0x800B0100\)'
    $semCertificado = $dados.Clone()
    $semCertificado.Remove('CertificadoSHA256')
    Assert-Recusa { & $scriptAtualizar @semCertificado } 'certificado'
    Assert-Recusa { & $scriptAtualizar @dados -AceitarSemAssinatura } 'Não combine'
    $semCertificado.AceitarSemAssinatura = $true
    $semCertificado.WarningAction = 'SilentlyContinue'
    Assert-Recusa { & $scriptAtualizar @semCertificado } 'superior'
    $semCertificado.SHA256Zip = '0'*64
    Assert-Recusa { & $scriptAtualizar @semCertificado -Aplicar } 'SHA-256'
    $semCertificado.SHA256Zip = $dados.SHA256Zip

    # Um EXE de laboratório anterior permite testar o plano real sem abrir o programa.
    $antiga = Join-Path $temporario 'antiga'
    [void][IO.Directory]::CreateDirectory($antiga)
    try {
        foreach ($nome in $nomes[1..5]) { [IO.File]::Copy("$instalacao\$nome","$antiga\$nome") }
        [IO.File]::WriteAllText("$temporario\PreviousBuild.cs", @'
using System.Reflection;
[assembly: AssemblyCompany("Tuunelis")]
[assembly: AssemblyProduct("Traduz")]
[assembly: AssemblyFileVersion("1.0.0.1")]
[assembly: AssemblyInformationalVersion("1.0.0")]
class Anterior { static void Main() {} }
'@)
        & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 "/out:$antiga\Traduz.exe" "$temporario\PreviousBuild.cs"
        if ($LASTEXITCODE) { throw 'Erro ao compilar a simulação local.' }
        $antesPlano = Get-Inventario $antiga
        $semCertificado.Pasta = $antiga
        $plano = & $scriptAtualizar @semCertificado
        if ($plano.Acao -cne 'Plano' -or $plano.AssinaturaVerificada -or $plano.Backup -or
            $plano.BuildAnterior -cne '1.0.0.1' -or $plano.SHA256Novo -ne $inicial['Traduz.exe'] -or
            $plano.SHA256Zip -ne $dados.SHA256Zip) { throw 'Plano sem assinatura incorreto.' }
        Assert-Inventario $antiga $antesPlano
    } finally {
        foreach ($nome in $nomes) { [IO.File]::Delete("$antiga\$nome") }
        [IO.Directory]::Delete($antiga)
    }
    $dados.SHA256Zip = '0'*64
    Assert-Recusa { & $scriptAtualizar @dados } 'SHA-256'
    foreach ($caso in 'extra','duplicata','caminho','link','ausente') {
        $lista = $nomes.Clone()
        switch ($caso) {
            extra { $lista += 'extra.cmd' }
            duplicata { $lista[2] = 'GUIA.md' }
            caminho { $lista[1] = '..\fora.md' }
            ausente { $lista = $lista[0..4] }
        }
        $dados.Zip = Join-Path $temporario "$caso.zip"
        $dados.SHA256Zip = New-Amostra $dados.Zip $lista -Link:($caso -eq 'link')
        Assert-Recusa { & $scriptAtualizar @dados } 'seis arquivos|recusado no ZIP'
    }
    $duplo = Join-Path $temporario 'duplo.zip'
    [void](New-Item -ItemType HardLink -Path $duplo -Target $amostra)
    Assert-Recusa { Get-CaminhoSeguro $duplo } 'Link recusado'
    [IO.File]::Delete($duplo)
    Assert-Recusa { Assert-Avanco '1.0.0-rc.7' '1.0.0-rc.7' } 'superior'
    Assert-Recusa { Assert-Avanco '1.0.0' '1.0.0-rc.10' } 'superior'
    Assert-Avanco '1.0.0-rc.9' '1.0.0-rc.10'
    Assert-Avanco '1.0.0-rc.10' '1.0.0'
    Assert-Avanco '1.0.0-rc.14' '1.0.0'
    Assert-Recusa { Assert-Avanco '1.0.0' '1.0.0' } 'superior'
    Assert-Recusa { Assert-Avanco '1.0.0' '1.0.0' '1.0.0.16' '1.0.0.17' } 'superior'
    & {
        $AceitarSemAssinatura = $true
        Assert-Avanco '1.0.0' '1.0.0' '1.0.0.16' '1.0.0.17'
        Assert-Recusa { Assert-Avanco '1.0.0' '1.0.0' '1.0.0.17' '1.0.0.16' } 'superior'
        Assert-Recusa { Assert-Avanco '1.0.0' '1.0.0-rc.14' '1.0.0.16' '1.0.0.17' } 'superior'
    }
    if ([IO.File]::Exists((Join-Path $temporario 'fora.md')) -or
        @(Get-ChildItem -LiteralPath $temporario -Directory).Count -ne 1) { throw 'Extração indevida ou temporários restantes.' }
    Assert-Inventario $instalacao $inicial

    # Teste isolado da movimentação, sem validar ou iniciar um novo executável.
    $preparada = Join-Path $temporario 'preparada'
    $anterior = Join-Path $temporario 'anterior'
    [void][IO.Directory]::CreateDirectory($preparada)
    foreach ($nome in $nomes) { [IO.File]::WriteAllText((Join-Path $preparada $nome),"Simulação de $nome") }
    $simulada = Get-Inventario $preparada
    # Um backup dentro da pasta nova provoca falha de inventário após as duas movimentações.
    $conflito = Join-Path $preparada 'conflito'
    Assert-Recusa { Install-Pastas $instalacao $preparada $conflito $inicial $simulada } 'Atualização revertida'
    Assert-Inventario $instalacao $inicial
    Assert-Inventario $preparada $simulada
    Install-Pastas $instalacao $preparada $anterior $inicial $simulada
    Assert-Inventario $instalacao $simulada
    Assert-Inventario $anterior $inicial
    if ([IO.File]::ReadAllText($preferencia) -cne 'preservar') { throw 'Preferências alteradas.' }
    'OK atualização local: recusas, ordem das versões, troca, backup, reversão e arquivo externo.'
} finally {
    if ([IO.Path]::GetDirectoryName($temporario) -eq [IO.Path]::TrimEndingDirectorySeparator($base) -and
        [IO.Path]::GetFileName($temporario) -match '^[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $temporario -Recurse -Force
    }
}
