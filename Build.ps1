param([switch]$Test,[switch]$WindowsTest,[switch]$MenuTest)
$ErrorActionPreference='Stop'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$bin=Join-Path $PSScriptRoot 'bin'
New-Item -Path $bin -ItemType Directory -Force | Out-Null
$refs=@('/nologo','/codepage:65001','/optimize+','/platform:x64','/r:System.Net.Http.dll','/r:System.Security.dll','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',"/r:$fx\WPF\UIAutomationClient.dll","/r:$fx\WPF\UIAutomationTypes.dll","/r:$fx\WPF\WindowsBase.dll")
Push-Location -LiteralPath $PSScriptRoot
try {
  [xml]$project = Get-Content -LiteralPath .\Traduz.csproj -Raw -Encoding UTF8
  $sources = @($project.Project.ItemGroup.Compile.Include)
  $icon = $project.Project.PropertyGroup.ApplicationIcon
  if ($Test) {
    & "$fx\csc.exe" @refs /d:COPIA_TEST /main:Traduz.CopiaRecenteTest "/out:$bin\CopiaRecenteTest.exe" src\RecentClipboard.cs tests\RecentClipboardTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar teste de cópia.'}
    & "$bin\CopiaRecenteTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na verificação da cópia de reserva.'}
    & "$fx\csc.exe" @refs /main:Traduz.ProtecaoTest "/out:$bin\Protecao.exe" src\Languages.cs src\TranslationEngine.cs src\Account.cs tests\TranslationSafetyTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar a proteção das traduções.'}
    & "$bin\Protecao.exe"
    if ($LASTEXITCODE) {throw 'Falha nas verificações de sentido, dados ou prazos.'}
    & "$fx\csc.exe" @refs /d:TEST "/out:$bin\Testes.exe" src\Selection.cs src\Languages.cs src\TranslationEngine.cs src\Account.cs src\TextField.cs tests\ClipboardTests.cs tests\TextFieldTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar testes.'}
    & "$bin\Testes.exe"
    if ($LASTEXITCODE) {throw 'Falha nos testes.'}
    & "$fx\csc.exe" @refs "/out:$bin\Identidade.exe" src\TextField.cs src\Languages.cs src\TranslationEngine.cs src\Account.cs tests\SelectionIdentityTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar testes de seleção.'}
    & "$bin\Identidade.exe"
    if ($LASTEXITCODE) {throw 'Falha na seleção.'}
    & "$fx\csc.exe" @refs /d:MOTOR_TEST "/out:$bin\MotorTest.exe" src\Languages.cs src\TranslationEngine.cs tests\MockAccount.cs tests\EngineTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar testes do motor.'}
    & "$bin\MotorTest.exe"
    if ($LASTEXITCODE) {throw 'Falha no motor.'}
    # Só compilar a amostra. O uso de uma conta exige uma execução explícita separada.
    & "$fx\csc.exe" @refs /main:Traduz.Amostra "/out:$bin\Amostra.exe" src\Account.cs src\TranslationEngine.cs src\Languages.cs src\Version.cs tests\LiveSample.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar a amostra opcional.'}
    & "$fx\csc.exe" @refs /d:CONTA_TEST /main:Traduz.ContaTest "/out:$bin\ContaTest.exe" src\Account.cs src\Languages.cs src\TranslationEngine.cs tests\AccountTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar simulação de conta.'}
    & "$bin\ContaTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na simulação de conta.'}
  }
  if ($MenuTest) {
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.Localizacao "/out:$bin\Localizacao.exe" @sources tests\IsolatedDesktop.cs tests\MockAccount.cs tests\EngineTests.cs tests\LocalizationTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar os testes de idioma.'}
    & "$bin\Localizacao.exe"
    if ($LASTEXITCODE) {throw 'Falha ao conferir o idioma da interface.'}
    & "$fx\csc.exe" @refs /main:Traduz.TesteMenu "/out:$bin\MenuTest.exe" @sources tests\IsolatedDesktop.cs tests\TrayMenuTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar testes da bandeja.'}
    & "$bin\MenuTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na bandeja ou desktop isolado indisponível.'}
    & "$fx\csc.exe" @refs /d:FLUXO,TEST,MOTOR_TEST /main:Traduz.TraduzApp "/out:$bin\Fluxo.exe" @sources tests\TranslationFlow.cs tests\IsolatedDesktop.cs tests\MockAccount.cs tests\EngineTests.cs tests\TextFieldTests.cs tests\ClipboardTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar teste integrado.'}
    & "$bin\Fluxo.exe"
    if ($LASTEXITCODE) {throw 'Falha no fluxo de tradução.'}
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.TesteOpcoes "/out:$bin\OpcoesTest.exe" @sources tests\IsolatedDesktop.cs tests\MockAccount.cs tests\EngineTests.cs tests\OptionsTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar teste de preferências.'}
    & "$bin\OpcoesTest.exe"
    if ($LASTEXITCODE) {throw 'Falha nas preferências.'}
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.AtalhoTest "/out:$bin\AtalhoTest.exe" @sources tests\MockAccount.cs tests\EngineTests.cs tests\HotkeyTests.cs tests\IsolatedDesktop.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar teste de atalho.'}
    & "$bin\AtalhoTest.exe"
    if ($LASTEXITCODE) {throw 'Falha no teste de atalho.'}
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.Vitrine "/out:$bin\Vitrine.exe" @sources tests\IsolatedDesktop.cs tests\MockAccount.cs tests\EngineTests.cs tests\Showcase.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar a vitrine.'}
    & "$bin\Vitrine.exe"
    if ($LASTEXITCODE) {throw 'Falha no acesso ou na apresentação das versões.'}
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.PraticaTest "/out:$bin\PraticaTest.exe" @sources tests\IsolatedDesktop.cs tests\MockAccount.cs tests\EngineTests.cs tests\PracticeTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar a prática.'}
    & "$bin\PraticaTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na apresentação inicial.'}
  }
  if ($WindowsTest) {
    & "$fx\csc.exe" @refs "/out:$bin\WindowsTest.exe" src\TextField.cs src\Languages.cs src\TranslationEngine.cs src\Account.cs tests\WindowsIntegration.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar integração.'}
    & "$bin\WindowsTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na integração.'}
  }
  if ($Test) {
    & "$fx\csc.exe" @refs /d:FLUXO,TEST,MOTOR_TEST /main:Traduz.TesteRecursos "/out:$bin\RecursosTest.exe" @sources tests\SessionHistoryTests.cs tests\ClipboardTests.cs tests\TextFieldTests.cs tests\IsolatedDesktop.cs tests\MockAccount.cs tests\EngineTests.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar os testes de recursos.'}
    & "$bin\RecursosTest.exe"
    if ($LASTEXITCODE) {throw 'Falha nos testes de recursos.'}
  }
  & "$fx\csc.exe" @refs /target:winexe "/win32icon:$icon" "/out:$bin\Traduz.exe" @sources
  if ($LASTEXITCODE) {throw 'Falha ao compilar o aplicativo.'}
  $alvo=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$bin\Traduz.exe")).CustomAttributes |
    Where-Object { $_.AttributeType.FullName -eq 'System.Runtime.Versioning.TargetFrameworkAttribute' }
  if ($alvo.ConstructorArguments[0].Value -ne '.NETFramework,Version=v4.8') {throw 'Alvo .NET inválido para a política TLS do Windows.'}
  Get-Item -LiteralPath "$bin\Traduz.exe"
} finally { Pop-Location }
