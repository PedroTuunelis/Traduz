param([switch]$Test,[switch]$WindowsTest,[switch]$MenuTest)
$ErrorActionPreference='Stop'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$bin=Join-Path $PSScriptRoot 'bin'
New-Item -Path $bin -ItemType Directory -Force | Out-Null
$refs=@('/nologo','/codepage:65001','/optimize+','/platform:x64','/r:System.Net.Http.dll','/r:System.Security.dll','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',"/r:$fx\WPF\UIAutomationClient.dll","/r:$fx\WPF\UIAutomationTypes.dll","/r:$fx\WPF\WindowsBase.dll")
Push-Location -LiteralPath $PSScriptRoot
try {
  if ($Test) {
    & "$fx\csc.exe" @refs /d:COPIA_TEST /main:Traduz.CopiaRecenteTest "/out:$bin\CopiaRecenteTest.exe" CopiaRecente.cs tests\CopiaRecenteTest.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar teste de cópia.'}
    & "$bin\CopiaRecenteTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na verificação da cópia de reserva.'}
    & "$fx\csc.exe" @refs /main:Traduz.ProtecaoTest "/out:$bin\Protecao.exe" Idiomas.cs Motor.cs Conta.cs tests\Protecao.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar a proteção das traduções.'}
    & "$bin\Protecao.exe"
    if ($LASTEXITCODE) {throw 'Falha nas verificações de sentido, dados ou prazos.'}
    & "$fx\csc.exe" @refs /d:TEST "/out:$bin\Testes.exe" Selecao.cs Idiomas.cs Motor.cs Conta.cs Campo.cs tests\Clipboard.cs tests\Campos.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar testes.'}
    & "$bin\Testes.exe"
    if ($LASTEXITCODE) {throw 'Falha nos testes.'}
    & "$fx\csc.exe" @refs "/out:$bin\Identidade.exe" Campo.cs Idiomas.cs Motor.cs Conta.cs tests\Identidade.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar testes de seleção.'}
    & "$bin\Identidade.exe"
    if ($LASTEXITCODE) {throw 'Falha na seleção.'}
    & "$fx\csc.exe" @refs /d:MOTOR_TEST "/out:$bin\MotorTest.exe" Idiomas.cs Motor.cs tests\ContaLocal.cs tests\MotorTest.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar testes do motor.'}
    & "$bin\MotorTest.exe"
    if ($LASTEXITCODE) {throw 'Falha no motor.'}
    # Só compilar a amostra. O uso de uma conta exige uma execução explícita separada.
    & "$fx\csc.exe" @refs /main:Traduz.Amostra "/out:$bin\Amostra.exe" Conta.cs Motor.cs Idiomas.cs Versao.cs tests\Amostra.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar a amostra opcional.'}
    & "$fx\csc.exe" @refs /d:CONTA_TEST /main:Traduz.ContaTest "/out:$bin\ContaTest.exe" Conta.cs Idiomas.cs Motor.cs tests\ContaTest.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar simulação de conta.'}
    & "$bin\ContaTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na simulação de conta.'}
  }
  if ($MenuTest) {
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.Localizacao "/out:$bin\Localizacao.exe" *.cs tests\Isolado.cs tests\ContaLocal.cs tests\MotorTest.cs tests\Localizacao.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar os testes de idioma.'}
    & "$bin\Localizacao.exe"
    if ($LASTEXITCODE) {throw 'Falha ao conferir o idioma da interface.'}
    & "$fx\csc.exe" @refs /main:Traduz.TesteMenu "/out:$bin\MenuTest.exe" *.cs tests\Isolado.cs tests\Menu.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar testes da bandeja.'}
    & "$bin\MenuTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na bandeja ou desktop isolado indisponível.'}
    & "$fx\csc.exe" @refs /d:FLUXO,TEST,MOTOR_TEST /main:Traduz.TraduzApp "/out:$bin\Fluxo.exe" *.cs tests\Fluxo.cs tests\Isolado.cs tests\ContaLocal.cs tests\MotorTest.cs tests\Campos.cs tests\Clipboard.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar teste integrado.'}
    & "$bin\Fluxo.exe"
    if ($LASTEXITCODE) {throw 'Falha no fluxo de tradução.'}
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.TesteOpcoes "/out:$bin\OpcoesTest.exe" *.cs tests\Isolado.cs tests\ContaLocal.cs tests\MotorTest.cs tests\Opcoes.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar teste de preferências.'}
    & "$bin\OpcoesTest.exe"
    if ($LASTEXITCODE) {throw 'Falha nas preferências.'}
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.AtalhoTest "/out:$bin\AtalhoTest.exe" *.cs tests\ContaLocal.cs tests\MotorTest.cs tests\AtalhoTest.cs tests\Isolado.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar teste de atalho.'}
    & "$bin\AtalhoTest.exe"
    if ($LASTEXITCODE) {throw 'Falha no teste de atalho.'}
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.Vitrine "/out:$bin\Vitrine.exe" *.cs tests\Isolado.cs tests\ContaLocal.cs tests\MotorTest.cs tests\Vitrine.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar a vitrine.'}
    & "$bin\Vitrine.exe"
    if ($LASTEXITCODE) {throw 'Falha no acesso ou na apresentação das versões.'}
    & "$fx\csc.exe" @refs /d:FLUXO,MOTOR_TEST /main:Traduz.PraticaTest "/out:$bin\PraticaTest.exe" *.cs tests\Isolado.cs tests\ContaLocal.cs tests\MotorTest.cs tests\PraticaTest.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar a prática.'}
    & "$bin\PraticaTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na apresentação inicial.'}
  }
  if ($WindowsTest) {
    & "$fx\csc.exe" @refs "/out:$bin\WindowsTest.exe" Campo.cs Idiomas.cs Motor.cs Conta.cs tests\Windows.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar integração.'}
    & "$bin\WindowsTest.exe"
    if ($LASTEXITCODE) {throw 'Falha na integração.'}
  }
  if ($Test) {
    & "$fx\csc.exe" @refs /d:FLUXO,TEST,MOTOR_TEST /main:Traduz.TesteRecursos "/out:$bin\RecursosTest.exe" *.cs tests\Recursos.cs tests\Clipboard.cs tests\Campos.cs tests\Isolado.cs tests\ContaLocal.cs tests\MotorTest.cs
    if ($LASTEXITCODE) {throw 'Falha ao compilar os testes de recursos.'}
    & "$bin\RecursosTest.exe"
    if ($LASTEXITCODE) {throw 'Falha nos testes de recursos.'}
  }
  & "$fx\csc.exe" @refs /target:winexe /win32icon:Traduz.ico "/out:$bin\Traduz.exe" Interface.cs Textos.cs Aplicativo.cs Acesso.cs Atalho.cs Visual.cs MenuVisual.cs Preferencias.cs Opcoes.cs Versoes.cs Leitura.cs Bandeja.cs Selecao.cs Campo.cs Idiomas.cs Motor.cs Conta.cs Versao.cs Recursos.cs Fluxos.cs Extras.cs Ferramentas.cs Comandos.cs Pratica.cs CopiaRecente.cs
  if ($LASTEXITCODE) {throw 'Falha ao compilar o aplicativo.'}
  $alvo=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$bin\Traduz.exe")).CustomAttributes |
    Where-Object { $_.AttributeType.FullName -eq 'System.Runtime.Versioning.TargetFrameworkAttribute' }
  if ($alvo.ConstructorArguments[0].Value -ne '.NETFramework,Version=v4.8') {throw 'Alvo .NET inválido para a política TLS do Windows.'}
  Get-Item -LiteralPath "$bin\Traduz.exe"
} finally { Pop-Location }
