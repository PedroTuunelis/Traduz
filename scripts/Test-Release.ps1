#requires -Version 5.1
# Sem credenciais, GitHub, certificado ou rede. Apenas arquivos em um laboratorio temporario.
[CmdletBinding()]
param([string]$Laboratorio = [IO.Path]::GetTempPath())
$ErrorActionPreference = 'Stop'
$scriptPublicar = Join-Path $PSScriptRoot 'Publish.ps1'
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
$links = '[Privacy](PRIVACY.md) [Support](../SUPPORT.md#help) [Here](#help) [Online](https://example.org/SUPPORT.md)'
$esperados = '[Privacy](PRIVACIDADE.md) [Support](SUPORTE.md#help) [Here](#help) [Online](https://example.org/SUPPORT.md)'
if ((ConvertTo-LinksPortateis $raiz 'GUIA.md' $links) -cne $esperados -or
    (ConvertTo-LinksPortateis $raiz 'NOTAS.md' '[Guide](docs/GUIDE.md)') -cne '[Guide](GUIA.md)') {
    throw 'Links incorretos no ZIP portatil.'
}
Assert-Recusa { ConvertTo-LinksPortateis $raiz 'GUIA.md' '[Missing](../README.md)' } 'Link local ausente'
Assert-Recusa { & $scriptPublicar -Acao Publicar } 'Falta aprovacao'
Assert-Recusa { & $scriptPublicar -Acao PublicarSemAssinatura } 'Falta aprovacao'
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
if ($PSVersionTable.PSVersion -ge [version]'7.2') {
    $linhaSem = $texto.Replace('PUBLICAR ', 'PUBLICAR SEM ASSINATURA ')
    Assert-Recusa { & $scriptPublicar -Acao Publicar @destino -Aprovacao $linhaSem } 'Aprovacao divergente'
    Assert-Recusa { & $scriptPublicar -Acao PrepararSemAssinatura @destino } 'Nao combine'
    Assert-Recusa { & $scriptPublicar -Acao PublicarSemAssinatura @semCertificado -Aprovacao $texto -WarningAction Stop 3>$null } 'UNSIGNED'
    Assert-Recusa { & $scriptPublicar -Acao PublicarSemAssinatura @semCertificado -Aprovacao $texto -WarningAction SilentlyContinue } 'Aprovacao divergente'
    Assert-Recusa { & $scriptPublicar -Acao PublicarSemAssinatura @semCertificado -Aprovacao $linhaSem -WarningAction SilentlyContinue } 'pasta da execucao'
}
$planoTeste = @(foreach ($etapa in 'Fontes','Nucleo','Interface','Distribuicao','Chromium','Sequencia','Entrega','Validacao','Pacote','Integridade') {
    [pscustomobject]@{Nome=$etapa;Depende=@();Estado='ok'}
})
Assert-Relatorio $planoTeste $planoTeste
Assert-Recusa { Assert-Relatorio $planoTeste[0..8] $planoTeste } 'Grafo incompleto'
$planoTeste[4].Estado = 'pendente SDK'
Assert-Recusa { Assert-Relatorio $planoTeste $planoTeste } 'Grafo invalido em Chromium'
$Repositorio = $destino.Repositorio
$registro = [pscustomobject]@{
    tag_name=$Tag; draft=$true; prerelease=$candidata; name=$titulo; body=(Get-NotasLancamento)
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
foreach ($invalida in '1.0','01.0.0','1.0.0-beta','1.0.0-rc.','1.0.0-rc.01','1.0.0x') {
    Assert-Recusa { Get-VersaoFonte ('[assembly: AssemblyInformationalVersion("' + $invalida + '")]') } 'ausente'
}

foreach ($doc in 'README.md','SECURITY.md','CHANGELOG.md') {
    $atual = [IO.File]::ReadAllText((Join-Path $raiz $doc))
    Assert-VersaoDocumento $doc $atual $versao
    $anterior = $atual.Replace($versao,'1.0.0-rc.14')
    Assert-Recusa { Assert-VersaoDocumento $doc $anterior '1.0.0' } 'Versao divergente'
}

# Interceptar a CLI antes de qualquer chamada. Nenhum comando eh enviado ao GitHub.
function Invoke-GitHub {
    if ($args[0] -ceq 'release') {
        $script:criacao = $args
        return
    }
    if ($args[0] -cne 'api') { throw 'Operacao inesperada.' }
    if ($args[3] -ceq "$api/git/ref/tags/$Tag") {
        return (@{ref="refs/tags/$Tag";object=@{type='commit';sha=$Commit}} | ConvertTo-Json)
    }
    if ($args -contains '--paginate') { return "$Tag`t42" }
    if ($args[3] -cne "$api/releases/42") { throw 'Release inesperada.' }
    if ($args -contains 'PATCH') {
        $script:envio = $args
        $registro.draft = $false
        return
    }
    return ($registro | ConvertTo-Json -Depth 4)
}
function Test-Canal([string]$numero,[bool]$pre) {
    $versao = Get-VersaoFonte ('[assembly: AssemblyInformationalVersion("' + $numero + '")]')
    $candidata = $versao.Contains('-rc.')
    $titulo = "Traduz $versao"
    $Tag = "v$versao"
    $api = "repos/$Repositorio"
    $nomeZip = "Traduz-$versao-win-x64-portatil.zip"
    $dados = @{Zip=$nomeZip}
    $registro = [pscustomobject]@{
        tag_name=$Tag; draft=$true; prerelease=$pre; name=$titulo; body=(Get-NotasLancamento); html_url='simulado'
        assets=@([pscustomobject]@{name=$nomeZip; state='uploaded'; digest="sha256:$somaZip"})
    }
    $script:envio = $null
    foreach ($propriedade in 'name','body','prerelease','tag_name') {
        $salvo = $registro.$propriedade
        $registro.$propriedade = if ($propriedade -eq 'prerelease') { !$pre } else { 'alterado' }
        Assert-Recusa { Send-Lancamento } 'divergente'
        if ($script:envio) { throw 'Tentativa de publicar rascunho divergente.' }
        $registro.$propriedade = $salvo
    }
    if ((Send-Lancamento) -cne 'simulado' -or $registro.draft -or
        ($script:criacao -contains '--prerelease') -ne $pre -or
        $script:criacao -cnotcontains '--draft' -or $script:criacao -cnotcontains '--verify-tag' -or
        $script:criacao -cnotcontains $titulo -or $script:criacao -cnotcontains $registro.body -or
        $script:envio -notcontains "prerelease=$pre" -or $script:envio -notcontains "make_latest=$(!$pre)" -or
        $script:envio -cnotcontains 'draft=false') { throw "Canal incorreto em $numero." }
}
Test-Canal '1.0.0-rc.14' $true
Test-Canal '1.0.0' $false
'OK plano, recusas, grafo, notas, anexo e canais estavel e RC em GitHub simulado'

function Test-SemAssinatura {
    $semAssinatura = $true
    $nomeZip = $previa.SemAssinatura[0]
    $dados = @{Validado="$raiz\bin\Traduz.exe"}
    $titulo = "Traduz $versao (UNSIGNED / SEM ASSINATURA)"
    $prefixo = "PUBLICAR SEM ASSINATURA github.com/$Repositorio $versao $Tag $Commit "
    $api = "repos/$Repositorio"
    $pasta = Join-Path ([IO.Path]::GetFullPath($Laboratorio,$PWD.Path)) ([guid]::NewGuid().ToString('N'))
    $entrega = Join-Path $pasta 'sem-assinatura'
    $pacote = Join-Path $pasta 'pacote'
    [void][IO.Directory]::CreateDirectory($pacote)
    try {
        $somas = @{}
        foreach ($nome in $nomeTeste,$nomeFontes) {
            $arquivo = Join-Path $pacote $nome
            $itens = if ($nome -ceq $nomeTeste) {
                'Traduz.exe','GUIA.md','PRIVACIDADE.md','LICENSE.txt','SUPORTE.md','NOTAS.md'
            } else { 'src/Version.cs','scripts/Publish.ps1' }
            $zip = [IO.Compression.ZipFile]::Open($arquivo, 'Create')
            try {
                foreach ($item in $itens) {
                    if ($nome -ceq $nomeTeste -and $item -cne 'Traduz.exe') {
                        Add-DocumentoPortatil $zip $raiz $item
                        continue
                    }
                    $origem = if ($item -ceq 'Traduz.exe') { $dados.Validado } else { Join-Path $raiz $item }
                    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$origem,$item)
                }
            } finally { $zip.Dispose() }
            Assert-Conteudo $arquivo $itens -Portatil:($nome -ceq $nomeTeste)
            $somas[$nome] = (Get-FileHash -LiteralPath $arquivo).Hash
        }
        $preparo = Invoke-EntregaSemAssinatura $somas
        Assert-Recusa { Invoke-EntregaSemAssinatura $somas } 'Entrega existente'
        $somaManifesto = (Get-FileHash -LiteralPath "$entrega\$manifesto").Hash
        $linhas = @(Get-Content -LiteralPath "$entrega\$manifesto")
        if ($preparo.ParaRevisao -cne ($prefixo + $somaManifesto) -or $preparo.Notas -cnotmatch 'UNSIGNED / SEM ASSINATURA' -or
            $linhas.Count -ne 2 -or $linhas[0] -ne "$($somas[$nomeTeste])  $nomeZip" -or
            $linhas[1] -ne "$($somas[$nomeFontes])  $nomeFontes") { throw 'Manifesto ou aviso incorreto.' }
        foreach ($arquivo in $preparo.Anexos.Keys) {
            $url = "https://github.com/$Repositorio/releases/download/$Tag/$arquivo"
            if (!$preparo.Notas.Contains("]($url)")) { throw "Link de download ausente em $arquivo." }
        }
        $publicar = $true
        $script:envio = $null
        function Publish-Versao { Send-Lancamento }
        $Aprovacao = $prefixo + ('0'*64)
        Assert-Recusa { Invoke-EntregaSemAssinatura $somas } 'manifesto diferente'
        $Aprovacao = $preparo.ParaRevisao
        $registro = [pscustomobject]@{
            tag_name=$Tag; draft=$true; prerelease=$candidata; name=$titulo; body=$preparo.Notas; html_url='simulado'
            assets=@(foreach ($nome in $preparo.Anexos.Keys) {
                [pscustomobject]@{name=$nome; state='uploaded'; digest="sha256:$($preparo.Anexos[$nome])"}
            })
        }
        foreach ($anexo in $registro.assets) {
            $salvo = $anexo.digest
            $anexo.digest = 'sha256:' + ('0'*64)
            Assert-Recusa { Invoke-EntregaSemAssinatura $somas } 'anexo incorreto'
            if ($script:envio) { throw 'Rascunho divergente publicado.' }
            $anexo.digest = $salvo
        }
        if ((Invoke-EntregaSemAssinatura $somas) -cne 'simulado' -or $registro.draft -or !$script:envio) {
            throw 'Fluxo sem assinatura incompleto.'
        }
        foreach ($nome in $preparo.Anexos.Keys) {
            $arquivo = Join-Path $entrega $nome
            if ($script:criacao -cnotcontains $arquivo) { throw "Anexo ausente em $nome." }
            $original = [IO.File]::ReadAllBytes($arquivo)
            [IO.File]::AppendAllText($arquivo,'alterado')
            Assert-Recusa { Invoke-EntregaSemAssinatura $somas } 'Entrega divergente'
            [IO.File]::WriteAllBytes($arquivo,$original)
        }
        'OK entrega sem assinatura, aprovacao do manifesto, integridade dos tres anexos locais e remotos simulados'
    } finally {
        foreach ($nome in $nomeTeste,$nomeFontes) { [IO.File]::Delete("$pacote\$nome") }
        [IO.Directory]::Delete($pacote)
        if ([IO.Directory]::Exists($entrega)) {
            foreach ($nome in $nomeZip,$nomeFontes,$manifesto) { [IO.File]::Delete("$entrega\$nome") }
            [IO.Directory]::Delete($entrega)
        }
        [IO.Directory]::Delete($pasta)
    }
}
if ($PSVersionTable.PSVersion -ge [version]'7.2') { Test-SemAssinatura }
