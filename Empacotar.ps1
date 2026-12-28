#requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$Destino
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

. (Join-Path $PSScriptRoot 'publicacao/Versao.ps1')
$versao = Get-VersaoFonte ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Versao.cs')))
$portatil = "Traduz-$versao-teste-local-x64.zip"
$fontes = "Traduz-$versao-fontes.zip"
$manifesto = 'SHA256SUMS.txt'
$documentos = @('GUIA.md','PRIVACIDADE.md','LICENSE.txt','NOTAS.md','SUPORTE.md')
$codigo = @(
    'Aplicativo.cs', 'Atalho.cs', 'Bandeja.cs', 'Campo.cs', 'Conta.cs', 'Acesso.cs',
    'Leitura.cs', 'Idiomas.cs', 'Interface.cs', 'Textos.cs', 'Motor.cs', 'Opcoes.cs', 'Preferencias.cs', 'Pratica.cs', 'Selecao.cs',
    'Versao.cs', 'Versoes.cs', 'Visual.cs', 'MenuVisual.cs', 'Recursos.cs', 'Fluxos.cs','CopiaRecente.cs','Extras.cs','Ferramentas.cs','Comandos.cs'
)
$testes = @(
    'CopiaRecenteTest.cs','Marca.cs','Compatibilidade.cs',
    'Amostra.cs','AtalhoTest.cs', 'Campos.cs', 'ContaTest.cs', 'ContaLocal.cs', 'Clipboard.cs', 'Fluxo.cs', 'Vitrine.cs','Protecao.cs',
    'Identidade.cs', 'Isolado.cs', 'Localizacao.cs', 'Menu.cs', 'MotorTest.cs', 'Opcoes.cs', 'Windows.cs', 'WebLeitura.cs', 'Recursos.cs','PraticaTest.cs'
)
$pacotes = [ordered]@{
    $portatil = @('bin/Traduz.exe') + $documentos
    $fontes = $codigo + @($testes | ForEach-Object { "tests/$_" }) + @(
        'Build.ps1', 'Empacotar.ps1', 'Traduz.csproj', 'Traduz.ico', 'README.md', 'PRODUCT.md', 'DESIGN.md', 'Grafo.ps1',
        'publicacao/Versao.ps1','publicacao/Conferir.ps1','publicacao/Assinar-Portatil.ps1','publicacao/ASSINATURA.md','tests/Medir.ps1',
        'AGENTS.md','.impeccable/design.json','.gitignore','.github/workflows/windows.yml','.github/ISSUE_TEMPLATE/bug.yml',
        'docs/index.html','docs/download.svg','docs/baixar.svg','docs/demo.gif','docs/traduz-en.png','docs/pratica-en.png','docs/COMPATIBILITY.md',
        'docs/site.css','docs/site.js','docs/traduz.svg','docs/key.webp','docs/cover.jpg','docs/film.jpg',
        'docs/traduz.mp4','docs/film-en.vtt','docs/film-pt.vtt',
        'docs/dmsans.woff2','docs/dmsans-OFL.txt','docs/newsreader.woff2','docs/newsreader-OFL.txt',
        'docs/traduz.png','docs/conta.png','docs/pratica.png','CONTRIBUTING.md','SECURITY.md',
        'publicacao/Atualizar.ps1','publicacao/ATUALIZACAO.md','publicacao/Testar-Atualizacao.ps1',
        'publicacao/Editor.ps1','publicacao/Publicar.ps1','publicacao/Testar-Fluxo.ps1'
    ) + $documentos
}

# Confira a lista explícita também no CI, antes de gerar um ZIP incompleto.
# Uma árvore extraída do ZIP de fontes pode ser compilada sem Git.
if (Test-Path -LiteralPath (Join-Path $PSScriptRoot '.git')) {
    $rastreados = @(& git.exe -C $PSScriptRoot ls-files --cached)
    if ($LASTEXITCODE -ne 0) { throw 'Não foi possível consultar a lista de fontes do Git.' }
    $diferencas = @(Compare-Object $rastreados $pacotes[$fontes] -CaseSensitive)
    if ($diferencas.Count) {
        throw "Revise a lista do ZIP de fontes em Empacotar.ps1. Diferenças com o Git em $($diferencas.InputObject -join ', ')."
    }
}

# Arquivos novos precisam de revisão antes de entrar na lista de distribuição.
foreach ($pasta in @('.', 'tests')) {
    $lista = if ($pasta -eq '.') { $codigo } else { $testes }
    foreach ($item in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $pasta) -File -Filter '*.cs') {
        if ($item.Name -notin $lista) { throw "Revise a lista de fontes em Empacotar.ps1. Arquivo novo em $pasta/$($item.Name)." }
    }
}
foreach ($lista in $pacotes.Values) {
    foreach ($relativo in $lista) {
        $arquivo = Get-Item -LiteralPath (Join-Path $PSScriptRoot $relativo)
        if ($arquivo.PSIsContainer -or !$arquivo.Length -or ($arquivo.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Arquivo inválido para distribuição em $relativo."
        }
    }
}
$exe = Join-Path $PSScriptRoot 'bin/Traduz.exe'
if ([Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion -ne $versao) {
    throw "Compile o Traduz $versao com Build.ps1 antes de empacotar."
}
& (Join-Path $PSScriptRoot 'publicacao/Conferir.ps1') | Out-Null

$saida = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destino)
[void][IO.Directory]::CreateDirectory($saida)
$nomes = @($portatil, $fontes, $manifesto)
foreach ($nome in $nomes) {
    if (Test-Path -LiteralPath (Join-Path $saida $nome)) { throw "O destino já contém $nome. Escolha outra pasta." }
}

# Só disponibilizar os arquivos depois de fechar ambos os ZIPs e calcular os hashes.
$temporario = Join-Path $saida ([Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($temporario)
try {
    $linhas = foreach ($nome in $pacotes.Keys) {
        $caminho = Join-Path $temporario $nome
        $zip = [IO.Compression.ZipFile]::Open($caminho, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($relativo in $pacotes[$nome]) {
                $origem = Join-Path $PSScriptRoot $relativo
                $entrada = if ($nome -eq $portatil -and $relativo -eq 'bin/Traduz.exe') {
                    [IO.Path]::GetFileName($relativo)
                } else { $relativo }
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $origem, $entrada)
            }
        } finally {
            $zip.Dispose()
        }
        $hash = (Get-FileHash -LiteralPath $caminho -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $nome"
    }
    [IO.File]::WriteAllLines((Join-Path $temporario $manifesto), [string[]]$linhas, [Text.Encoding]::ASCII)
    foreach ($nome in $nomes) {
        [IO.File]::Move((Join-Path $temporario $nome), (Join-Path $saida $nome))
    }
} finally {
    foreach ($nome in $nomes) { [IO.File]::Delete((Join-Path $temporario $nome)) }
    [IO.Directory]::Delete($temporario)
}
foreach ($nome in $nomes) { Get-Item -LiteralPath (Join-Path $saida $nome) }
