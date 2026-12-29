param([Parameter(Mandatory)][string]$src,[Parameter(Mandatory)][string]$dest,[switch]$Novo)
$ErrorActionPreference='Stop'
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
if(Test-Path -LiteralPath $dest){throw "Use uma pasta vazia nova para os resultados."}
$dest=(New-Item -ItemType Directory -Path $dest).FullName
Push-Location -LiteralPath $src
try {
$test=Get-Content .\tests\TranslationFlow.cs -Raw -Encoding UTF8
$a=$test.IndexOf('    async System.Threading.Tasks.Task Testar()')
$b=$test.IndexOf('    public static int Main(',$a)
if($a -lt 0 -or $b -lt $a){throw "Testar ausente"}
$test=$test.Substring(0,$a)+@'
    async System.Threading.Tasks.Task Testar(){
      await Aguardar(()=>ready.WaitOne(0));
#if COM_MEMORIA
      perfil=new Perfil(historico:true);
#endif
      for(int i=0;i<12;i++){
        await Aguardar(()=>ready.WaitOne(0));
        Selecao.Simular(true);painel.Limpar();
        var tempo=Stopwatch.StartNew();
        Translate();await Aguardar(()=>!busy);
        if(!painel.Visible||painel.Conteudo!="Olá!"||Selecao.Colagens!=0)throw new Exception("sem resposta "+hint.Text);
        Console.WriteLine("leitura "+i+" "+tempo.ElapsedMilliseconds);
      }
      painel.Limpar();
      using(var p=Process.GetCurrentProcess()){
        var cpu=p.TotalProcessorTime.TotalMilliseconds;
        await System.Threading.Tasks.Task.Delay(1200);p.Refresh();
        Console.WriteLine("RAM_MiB "+(p.WorkingSet64/1048576)+" CPU_ms_1200 "+(p.TotalProcessorTime.TotalMilliseconds-cpu));
      }
    }
'@+[Environment]::NewLine+$test.Substring($b)
Set-Content -LiteralPath "$dest\Sequence.cs" -Value $test -Encoding UTF8
Set-Content -LiteralPath "$dest\Application.cs" -Value ((Get-Content .\src\Application.cs -Raw -Encoding UTF8).Replace('engine.TestMode="partial"','engine.TestMode="directions"')) -Encoding UTF8
$motor=(Get-Content .\tests\EngineTests.cs -Raw -Encoding UTF8)
if(!$motor.Contains('if(mode=="directions"){')){throw 'Simulador inesperado'}
Set-Content -LiteralPath "$dest\Simulator.cs" -Value ($motor.Replace('if(mode=="directions"){','if(mode=="directions"){System.Threading.Thread.Sleep(350);')) -Encoding UTF8
$refs=@('/nologo','/codepage:65001','/optimize+','/platform:x64','/r:System.Net.Http.dll','/r:System.Security.dll','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',"/r:$fx\WPF\UIAutomationClient.dll","/r:$fx\WPF\UIAutomationTypes.dll","/r:$fx\WPF\WindowsBase.dll")
$resto=Get-ChildItem -LiteralPath .\src -File -Filter *.cs |Where-Object Name -ne Application.cs|ForEach-Object FullName
$flags='/d:TEST,FLUXO,MOTOR_TEST'
if($Novo){$flags+=',COM_MEMORIA'}
& "$fx\csc.exe" @refs $flags /main:Traduz.TraduzApp "/out:$dest\Medir.exe" @resto "$dest\Application.cs" "$dest\Sequence.cs" "$dest\Simulator.cs" tests\MockAccount.cs tests\IsolatedDesktop.cs tests\TextFieldTests.cs tests\ClipboardTests.cs
if($LASTEXITCODE){throw 'Compilação'}
& "$dest\Medir.exe" | Tee-Object -FilePath "$dest\resultado.txt"
if($LASTEXITCODE){throw 'Execução'}
} finally { Pop-Location }
