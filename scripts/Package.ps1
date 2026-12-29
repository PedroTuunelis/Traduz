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

$raiz = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Version.ps1')
. (Join-Path $PSScriptRoot 'Portable.ps1')
$versao = Get-VersaoFonte ([IO.File]::ReadAllText((Join-Path $raiz 'src/Version.cs')))
$portatil = "Traduz-$versao-teste-local-x64.zip"
$fontes = "Traduz-$versao-fontes.zip"
$manifesto = 'SHA256SUMS.txt'
$codigo = @(
    'Account.cs', 'AccountDialog.cs', 'AppProfiles.cs', 'Application.cs',
    'Commands.cs', 'HistoryAndStartup.cs', 'Hotkey.cs', 'Languages.cs',
    'Localization.cs', 'MenuRenderer.cs', 'OptionsDialog.cs', 'Practice.cs',
    'Preferences.cs', 'ReadingPanel.cs', 'RecentClipboard.cs', 'Selection.cs',
    'SessionHistory.cs', 'Strings.cs', 'SystemTray.cs', 'TextField.cs',
    'Theme.cs', 'ToolDialogs.cs', 'TranslationEngine.cs', 'TranslationVariants.cs',
    'Version.cs'
)
$testes = @(
    'AccountTests.cs', 'AppIcon.cs', 'ClipboardTests.cs', 'Compatibility.cs',
    'EngineTests.cs', 'HotkeyTests.cs', 'IsolatedDesktop.cs', 'LiveSample.cs',
    'LocalizationTests.cs', 'MockAccount.cs', 'OptionsTests.cs', 'PracticeTests.cs',
    'RecentClipboardTests.cs', 'SelectionIdentityTests.cs', 'SessionHistoryTests.cs', 'Showcase.cs',
    'TextFieldTests.cs', 'TranslationFlow.cs', 'TranslationSafetyTests.cs', 'TrayMenuTests.cs',
    'WebReading.cs', 'WindowsIntegration.cs'
)
$scripts = @(
    'BuildGraph.ps1', 'Measure.ps1', 'Package.ps1', 'Portable.ps1',
    'Publish.ps1', 'Publisher.ps1', 'Sign-Portable.ps1', 'Test-Release.ps1',
    'Test-Update.ps1', 'Update.ps1', 'Validate.ps1', 'Version.ps1'
)
$documentos = @($arquivosPortateis.Values | Where-Object { $_ -ne 'bin/Traduz.exe' })
$pacotes = [ordered]@{
    $portatil = @($arquivosPortateis.Values)
    $fontes = @($codigo | ForEach-Object { "src/$_" }) +
        @($testes | ForEach-Object { "tests/$_" }) +
        @($scripts | ForEach-Object { "scripts/$_" }) + @(
        'Build.ps1', 'Traduz.csproj', 'src/Traduz.ico', '.gitignore',
        '.github/workflows/windows.yml', '.github/ISSUE_TEMPLATE/bug.yml',
        'README.md', 'CONTRIBUTING.md', 'SECURITY.md', 'PRIVACIDADE.md',
        'SUPORTE.md', 'publicacao/ATUALIZACAO.md', 'docs/ROADMAP.md',
        'docs/DESIGN.md', 'docs/COMPATIBILITY.md', 'docs/SIGNING.md', 'docs/UPDATING.md',
        'docs/index.html', 'docs/site.css', 'docs/site.js',
        'docs/fonts/dmsans.woff2', 'docs/fonts/dmsans-OFL.txt',
        'docs/fonts/newsreader-roman.woff2', 'docs/fonts/newsreader-OFL.txt',
        'docs/media/film-en.mp4', 'docs/media/film-pt.mp4', 'docs/media/cover.jpg',
        'docs/media/traduz.svg', 'docs/media/insert.webp', 'docs/media/keyboard.svg',
        'docs/media/download-en.svg', 'docs/media/download-pt.svg', 'docs/media/demo.gif',
        'docs/media/account.png', 'docs/media/panel-en.png', 'docs/media/panel-pt.png',
        'docs/media/practice-en.png', 'docs/media/practice-pt.png'
    ) + $documentos
}

# Confira a lista explícita também no CI, antes de gerar um ZIP incompleto.
# Uma árvore extraída do ZIP de fontes pode ser compilada sem Git.
if (Test-Path -LiteralPath (Join-Path $raiz '.git')) {
    $rastreados = @(& git.exe -C $raiz ls-files --cached)
    if ($LASTEXITCODE -ne 0) { throw 'Não foi possível consultar a lista de fontes do Git.' }
    $diferencas = @(Compare-Object $rastreados $pacotes[$fontes] -CaseSensitive)
    if ($diferencas.Count) {
        throw "Revise a lista do ZIP de fontes em Package.ps1. Diferenças com o Git em $($diferencas.InputObject -join ', ')."
    }
}

# Arquivos novos precisam de revisão antes de entrar na lista de distribuição.
foreach ($pasta in @('src', 'tests')) {
    $lista = if ($pasta -eq 'src') { $codigo } else { $testes }
    foreach ($item in Get-ChildItem -LiteralPath (Join-Path $raiz $pasta) -File -Filter '*.cs') {
        if ($item.Name -notin $lista) { throw "Revise a lista de fontes em Package.ps1. Arquivo novo em $pasta/$($item.Name)." }
    }
}
foreach ($lista in $pacotes.Values) {
    foreach ($relativo in $lista) {
        $arquivo = Get-Item -LiteralPath (Join-Path $raiz $relativo)
        if ($arquivo.PSIsContainer -or !$arquivo.Length -or ($arquivo.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Arquivo inválido para distribuição em $relativo."
        }
    }
}
$exe = Join-Path $raiz 'bin/Traduz.exe'
if ([Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion -ne $versao) {
    throw "Compile o Traduz $versao com Build.ps1 antes de empacotar."
}
& (Join-Path $PSScriptRoot 'Validate.ps1') | Out-Null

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
            if ($nome -eq $portatil) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $exe, 'Traduz.exe')
                foreach ($entrada in $arquivosPortateis.Keys) {
                    if ($entrada -ne 'Traduz.exe') { Add-DocumentoPortatil $zip $raiz $entrada }
                }
            } else {
                foreach ($relativo in $pacotes[$nome]) {
                    $origem = Join-Path $raiz $relativo
                    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $origem, $relativo)
                }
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
