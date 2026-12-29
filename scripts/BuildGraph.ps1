#requires -Version 7.2
[CmdletBinding()]
param(
  [ValidateSet('Plano','Testar','Pacote')][string]$Meta='Plano',
  [string]$Saida,
  [string]$WebView2Dir
)
$ErrorActionPreference='Stop'
$src=Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Portable.ps1')
$nos=[ordered]@{}
function Add-Etapa([string]$Nome,[string[]]$Depende,[scriptblock]$Acao) {
  if($nos.Contains($Nome)){throw "Etapa repetida: $Nome"}
  $nos[$Nome]=[pscustomobject]@{Nome=$Nome;Depende=@($Depende);Acao=$Acao;Estado='pendente';Ms=0}
}
function Assert-Arquivo([string]$Arquivo) {
  if(!(Test-Path -LiteralPath $Arquivo -PathType Leaf)){throw "Ausente: $Arquivo"}
}
function Get-Fontes {
  $paths=foreach($path in @($src,"$src\tests","$src\src","$src\scripts","$src\.github\workflows","$src\.github\ISSUE_TEMPLATE","$src\docs","$src\docs\media","$src\docs\fonts","$src\publicacao")){
    Get-ChildItem -LiteralPath $path -File | Where-Object Name -ne 'AGENTS.md' | Where-Object Extension -in '','.cs','.ico','.csproj','.ps1','.txt','.md','.png','.svg','.gif','.html','.yml','.gitignore','.json','.css','.js','.mp4','.webp','.jpg','.woff2'
  }
  return (($paths|Sort-Object FullName|ForEach-Object { $_.FullName + ':' + (Get-FileHash -LiteralPath $_.FullName).Hash }) -join "`n")
}
function Save-Grafo {
  $dados=@($nos.Values | Select-Object Nome,Depende,Estado,Ms)
  $dados|ConvertTo-Json -Depth 4|Set-Content -Encoding UTF8 -LiteralPath "$execucao\grafo.json"
  $linhas=@('flowchart LR')
  foreach($no in $dados){
    $linhas+=('  {0}["{0} · {1}"]' -f $no.Nome,$no.Estado)
    foreach($p in $no.Depende){$linhas+="  $p --> $($no.Nome)"}
  }
  $linhas|Set-Content -LiteralPath "$execucao\grafo.mmd" -Encoding UTF8
}
Add-Etapa Fontes @() {
  foreach($f in 'Build.ps1','scripts\Package.ps1','Traduz.csproj','tests\WebReading.cs','scripts\Validate.ps1'){
    Assert-Arquivo "$src\$f"
  }
  $script:entrada=Get-Fontes
}
Add-Etapa Nucleo Fontes {
  & "$src\Build.ps1" -Test -WindowsTest
}
Add-Etapa Interface Nucleo {
  & "$src\Build.ps1" -MenuTest
}
Add-Etapa Distribuicao Interface {
  & "$src\scripts\Validate.ps1"
}
Add-Etapa Chromium Fontes {
  if(!$WebView2Dir){
    if($Meta -eq 'Pacote'){throw 'Para liberar o pacote, indique -WebView2Dir com os binários confiáveis do SDK WebView2 .NET Framework x64.'}
    $nos['Chromium'].Estado='pendente SDK'
    return
  }
  $fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
  $lab=(New-Item -ItemType Directory -Path "$execucao\web").FullName
  foreach($dll in 'Microsoft.Web.WebView2.WinForms.dll','Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll'){
    Copy-Item -LiteralPath (Join-Path $WebView2Dir $dll) -Destination $lab
  }
  Push-Location -LiteralPath $lab
  try{
    $refs=@('/nologo','/codepage:65001','/optimize+','/platform:x64','/r:System.Net.Http.dll','/r:System.Security.dll','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',"/r:$fx\WPF\UIAutomationClient.dll","/r:$fx\WPF\UIAutomationTypes.dll","/r:$fx\WPF\WindowsBase.dll",'/r:Microsoft.Web.WebView2.WinForms.dll','/r:Microsoft.Web.WebView2.Core.dll')
    & "$fx\csc.exe" @refs /out:WebLeitura.exe "$src\tests\WebReading.cs" "$src\src\TextField.cs" "$src\src\Languages.cs" "$src\src\TranslationEngine.cs" "$src\src\Account.cs"
    if($LASTEXITCODE){throw 'Compilação do teste Chromium'}
    & .\WebLeitura.exe
    $codigo=$LASTEXITCODE
    Get-Content -LiteralPath .\WebLeitura.log
    if($codigo){throw 'Validação do Chromium falhou'}
  }finally{Pop-Location}
}
Add-Etapa Sequencia Interface {
  & "$src\scripts\Measure.ps1" -src $src -dest "$execucao\sem-memoria"
  & "$src\scripts\Measure.ps1" -src $src -dest "$execucao\repeticoes" -Novo
}
Add-Etapa Entrega Interface {
  & "$src\scripts\Test-Release.ps1"
  & "$src\scripts\Test-Update.ps1" -Laboratorio "$execucao\atualizacao"
}
Add-Etapa Validacao @('Interface','Distribuicao','Chromium','Sequencia','Entrega') {
  if((Get-Fontes) -cne $entrada){throw 'As fontes mudaram durante os testes.'}
  Assert-Arquivo "$src\bin\Traduz.exe"
  $script:binario=(Get-FileHash -LiteralPath "$src\bin\Traduz.exe").Hash
  if($nos['Chromium'].Estado -ne 'ok'){$nos['Validacao'].Estado='parcial'}
}
Add-Etapa Pacote Validacao {
  if($nos['Validacao'].Estado -ne 'ok'){throw 'Validação incompleta'}
  & "$src\scripts\Package.ps1" -Destino "$execucao\pacote" |Select-Object Name,Length
}
Add-Etapa Integridade Pacote {
  $manifesto=@(Get-Content -LiteralPath "$execucao\pacote\SHA256SUMS.txt")
  if($manifesto.Count -ne 2){throw 'Manifesto inválido'}
  foreach($linha in $manifesto){
    if($linha -notmatch '^([a-fA-F0-9]{64})  (Traduz-[A-Za-z0-9.-]+\.zip)$'){throw 'Entrada inválida'}
    $hash=$Matches[1];$nome=$Matches[2]; $arquivo="$execucao\pacote\$nome"
    if((Get-FileHash -LiteralPath $arquivo).Hash -ne $hash){throw "Divergência em $nome"}
    $zip=[IO.Compression.ZipFile]::OpenRead($arquivo)
    try{
      foreach($item in $zip.Entries){
        if($item.FullName -match '(^[\\/]|:|\.\.)'){throw 'Caminho inválido'}
        $esperado=Get-HashEntrada $src $item.FullName -Portatil:($nome -clike '*-teste-local-x64.zip')
        $stream=$item.Open()
        try{if((Get-FileHash -InputStream $stream).Hash -ne $esperado){throw "Arquivo divergente em $nome"}}finally{$stream.Dispose()}
      }
    }finally{$zip.Dispose()}
  }
  if($binario -ne (Get-FileHash "$src\bin\Traduz.exe").Hash -or (Get-Fontes) -cne $entrada){throw 'Mudança durante a distribuição'}
}
$visitados=@{};$ordem=New-Object 'System.Collections.Generic.List[string]'
function Visit-Etapa([string]$nome) {
  if(!$nos.Contains($nome)){throw "Etapa desconhecida: $nome"}
  if($visitados[$nome] -eq 1){throw "Ciclo envolvendo $nome"}
  if($visitados[$nome] -eq 2){return}
  $visitados[$nome]=1
  foreach($pai in $nos[$nome].Depende){Visit-Etapa $pai}
  $visitados[$nome]=2;$ordem.Add($nome)
}
Visit-Etapa $(if($Meta -eq 'Testar'){'Validacao'}else{'Integridade'})
if($Meta -eq 'Plano'){$nos.Values|Select-Object Nome,Depende;return}
if(!$Saida -or (Test-Path -LiteralPath $Saida)){throw 'Indique -Saida com um novo diretório para os resultados.'}
$execucao=(New-Item -ItemType Directory -Path $Saida).FullName
Save-Grafo
foreach($nome in $ordem){
  $no=$nos[$nome]
  $no.Estado='em teste';Save-Grafo
  Write-Output "Executando $nome"
  $cronometro=[Diagnostics.Stopwatch]::StartNew()
  try{
    & $no.Acao *> "$execucao\$nome.log"
    if($no.Estado -eq 'em teste'){$no.Estado='ok'}
  }catch{
    $no.Estado='falhou'
    Get-Content -LiteralPath "$execucao\$nome.log" -Tail 10 -ErrorAction SilentlyContinue
    throw
  }finally{$no.Ms=$cronometro.ElapsedMilliseconds;Save-Grafo}
}
$nos.Values|Select-Object Nome,Estado,Ms
