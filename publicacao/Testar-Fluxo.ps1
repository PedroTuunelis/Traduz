#requires -Version 5.1
# Sem credenciais, GitHub, certificado, rede ou alteracao de arquivos.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$scriptPublicar = Join-Path $PSScriptRoot 'Publicar.ps1'
$previa = . $scriptPublicar
if ($previa.Acao -cne 'Plano' -or $previa.Publica -or $previa.Anexo -match 'teste-local') { throw 'Plano inseguro.' }

function Assert-Recusa([scriptblock]$Teste, [string]$Motivo) {
    try { & $Teste | Out-Null }
    catch {
        if ($_.Exception.Message -notlike "*$Motivo*") { throw }
        return
    }
    throw "Faltou recusa por $Motivo."
}
Assert-Recusa { & $scriptPublicar -Acao Publicar } 'Falta aprovacao'
Assert-Recusa { & $scriptPublicar -Acao Assinar } 'repositorio'
$Tag = $previa.Tag
$Commit = 'a' * 40
$somaZip = 'B' * 64
$destino = @{
    Repositorio='exemplo/traduz'; Tag=$Tag; Commit=$Commit
    SHA256Validado=('C'*64); CertificadoSHA256=('D'*64)
}
$texto = "PUBLICAR github.com/exemplo/traduz $versao $Tag $Commit $somaZip"
$semCertificado = $destino.Clone()
$semCertificado.Remove('CertificadoSHA256')
Assert-Recusa { & $scriptPublicar -Acao Conferir @semCertificado } 'pasta da execucao'
Assert-Recusa { & $scriptPublicar -Acao Assinar @semCertificado } 'do certificado'
Assert-Recusa { & $scriptPublicar -Acao Publicar @semCertificado -Aprovacao $texto } 'do certificado'
foreach ($mudanca in @('exemplo','traduz',$Tag,$Commit,$somaZip)) {
    Assert-Recusa { & $scriptPublicar -Acao Publicar @destino -Aprovacao ($texto.Replace($mudanca,'outro')) } 'Aprovacao divergente'
}
Assert-Recusa { & $scriptPublicar -Acao Publicar @destino -Aprovacao $texto } 'pasta da execucao'
$planoTeste = @(foreach ($etapa in 'Fontes','Nucleo','Interface','Distribuicao','Chromium','Sequencia','Entrega','Validacao','Pacote','Integridade') {
    [pscustomobject]@{Nome=$etapa;Depende=@();Estado='ok'}
})
Assert-Relatorio $planoTeste $planoTeste
Assert-Recusa { Assert-Relatorio $planoTeste[0..8] $planoTeste } 'Grafo incompleto'
$planoTeste[4].Estado = 'pendente SDK'
Assert-Recusa { Assert-Relatorio $planoTeste $planoTeste } 'Grafo invalido em Chromium'
$registro = [pscustomobject]@{
    tag_name=$Tag; draft=$true; prerelease=$true
    assets=@([pscustomobject]@{name=$nomeZip; state='uploaded'; digest="sha256:$somaZip"})
}
Assert-Lancamento $registro $true
$registro.draft = $false
Assert-Lancamento $registro $false
$registro.assets[0].name = "Traduz-$versao-teste-local-x64.zip"
Assert-Recusa { Assert-Lancamento $registro $false } 'ZIP divergente'
$registro.assets[0].name = $nomeZip
$registro.assets[0].digest = 'sha256:' + ('0'*64)
Assert-Recusa { Assert-Lancamento $registro $false } 'ZIP divergente'
'OK plano local, recusas de aprovacao, grafo e simulacao dos estados de entrega'
