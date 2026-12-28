#requires -Version 5.1
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$src=Split-Path -Parent $PSScriptRoot
$exe=Join-Path $src 'bin\Traduz.exe'
if((Get-Item -LiteralPath $exe).VersionInfo.CompanyName -ne 'Tuunelis'){throw 'Autoria inesperada no aplicativo.'}
$versao=(Get-Item -LiteralPath $exe).VersionInfo.ProductVersion
. (Join-Path $PSScriptRoot 'Versao.ps1')
if ($versao -cne (Get-VersaoFonte ([IO.File]::ReadAllText((Join-Path $src 'Versao.cs'))))) {throw 'Versão do EXE divergente dos fontes.'}
foreach($nome in @('README.md','GUIA.md','PRIVACIDADE.md','SUPORTE.md','LICENSE.txt','NOTAS.md','CONTRIBUTING.md','SECURITY.md')){
  $texto=Get-Content -LiteralPath (Join-Path $src $nome) -Raw -Encoding UTF8
  if([string]::IsNullOrWhiteSpace($texto)){throw "Documento vazio em $nome"}
  if($nome -eq 'LICENSE.txt' -and $texto -notmatch 'Copyright \(c\) 2026 Tuunelis'){throw 'Autoria MIT ausente.'}
  Assert-VersaoDocumento $nome $texto $versao
  foreach($link in [regex]::Matches($texto,'\]\(([^)]+)\)')){
    $alvo=$link.Groups[1].Value
    if($alvo.StartsWith('https://') -or $alvo.StartsWith('#')){continue}
    if($alvo -match '(:|\.\.)' -or !(Test-Path -LiteralPath (Join-Path $src $alvo) -PathType Leaf)){throw "Link local inválido em $nome"}
  }
}
$pastas=@('.','.impeccable','tests','publicacao','.github\workflows','.github\ISSUE_TEMPLATE')
$padrao='[a-z]:[\\/]Users[\\/]|-----BEGIN [A-Z ]*PRIVATE KEY|(?:sk-|ghp_|github_pat_)[A-Za-z0-9_-]{24,}|Bearer\s+[a-zA-Z0-9._-]{30,}'
foreach($pasta in $pastas){
  foreach($f in (Get-ChildItem -LiteralPath (Join-Path $src $pasta) -File)){
    if($f.Extension -notin '.cs','.ps1','.md','.yml','.csproj','.txt','.json'){continue}
    if(Select-String -LiteralPath $f.FullName -Pattern $padrao -Quiet -Encoding UTF8){throw "Revise possível dado privado em $($f.Name)"}
  }
}
$codigo=Get-ChildItem -LiteralPath $src -Filter '*.cs' -File
foreach($arquivo in $codigo){
  if(Select-String -LiteralPath $arquivo.FullName -Pattern 'codex\.exe|claude\.exe|\.codex[/\\]|OPENAI_API_KEY|GetEnvironmentVariable\(".*KEY' -Quiet){throw 'Integração legada inesperada.'}
}
Write-Output 'OK autoria, documentos, links locais, integrações e padrões de dados privados'
