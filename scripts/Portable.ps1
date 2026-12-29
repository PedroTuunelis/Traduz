#requires -Version 5.1
# The updater expects these six names at the root of every portable ZIP.
$arquivosPortateis = [ordered]@{
    'Traduz.exe' = 'bin/Traduz.exe'
    'GUIA.md' = 'docs/GUIDE.md'
    'PRIVACIDADE.md' = 'docs/PRIVACY.md'
    'LICENSE.txt' = 'LICENSE'
    'SUPORTE.md' = 'SUPPORT.md'
    'NOTAS.md' = 'CHANGELOG.md'
}

function ConvertTo-LinksPortateis([string]$Raiz, [string]$Nome, [string]$Texto) {
    $arquivo = Join-Path $Raiz $arquivosPortateis[$Nome]
    $pasta = Split-Path -Parent $arquivo
    # Local Markdown links must still work after extraction, including fragments.
    return [regex]::Replace($Texto, '\]\((?!https://|#)([^)#]+)(#[^)]*)?\)', {
        param($link)
        $alvo = [IO.Path]::GetFullPath([IO.Path]::Combine($pasta, $link.Groups[1].Value))
        foreach ($entrada in $arquivosPortateis.Keys) {
            if ($alvo -ceq [IO.Path]::GetFullPath((Join-Path $Raiz $arquivosPortateis[$entrada]))) {
                return '](' + $entrada + $link.Groups[2].Value + ')'
            }
        }
        throw "Link local ausente no ZIP em $Nome para $($link.Groups[1].Value)."
    })
}

function Get-DocumentoPortatil([string]$Raiz, [string]$Nome) {
    $arquivo = Join-Path $Raiz $arquivosPortateis[$Nome]
    if ($Nome -ceq 'LICENSE.txt') { return ,([IO.File]::ReadAllBytes($arquivo)) }
    $texto = ConvertTo-LinksPortateis $Raiz $Nome ([IO.File]::ReadAllText($arquivo))
    return ,([Text.Encoding]::UTF8.GetBytes($texto))
}

function Add-DocumentoPortatil($Zip, [string]$Raiz, [string]$Nome) {
    $bytes = Get-DocumentoPortatil $Raiz $Nome
    $stream = $Zip.CreateEntry($Nome).Open()
    try { $stream.Write($bytes, 0, $bytes.Length) }
    finally { $stream.Dispose() }
}

function Get-HashEntrada([string]$Raiz, [string]$Nome, [switch]$Portatil) {
    if (!$Portatil) { return (Get-FileHash -LiteralPath (Join-Path $Raiz $Nome)).Hash }
    if ($Nome -cnotin $arquivosPortateis.Keys) { throw "Entrada inesperada no ZIP em $Nome." }
    if ($Nome -ceq 'Traduz.exe') {
        return (Get-FileHash -LiteralPath (Join-Path $Raiz $arquivosPortateis[$Nome])).Hash
    }
    $stream = [IO.MemoryStream]::new((Get-DocumentoPortatil $Raiz $Nome))
    try { return (Get-FileHash -InputStream $stream).Hash }
    finally { $stream.Dispose() }
}
