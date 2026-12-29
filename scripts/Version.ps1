#requires -Version 5.1
# Extrai a mesma versao para o pacote de teste, a assinatura e o GitHub.
function Get-VersaoFonte([string]$Fonte) {
    $parte = '(?:0|[1-9][0-9]*)'
    $formato = "($parte\.$parte\.$parte(?:-rc\.$parte)?)"
    $atributos = [regex]::Matches($Fonte, '(?m)^\s*\[assembly:\s*AssemblyInformationalVersion\("' + $formato + '"\)\]\s*$')
    if ($atributos.Count -ne 1) { throw 'Versao estavel ou RC ausente ou ambigua em src/Version.cs.' }
    return $atributos[0].Groups[1].Value
}

function Assert-VersaoDocumento([string]$Nome,[string]$Conteudo,[string]$Numero) {
    $v = [regex]::Escape($Numero)
    $padrao = switch ($Nome) {
        'README.md'   { '(?m)^\*\*Vers\u00e3o ' + $v + ' ' }
        'SECURITY.md' { '(?m)^A vers\u00e3o atual \u00e9 a ' + $v + ' ' }
        'CHANGELOG.md' { '\A# Traduz ' + $v + '(?:\r?\n|\z)' }
        default { return }
    }
    if ($Conteudo -cnotmatch $padrao) { throw "Versao divergente em $Nome." }
}
