# Modo Local com o loader compilado do clone (BattlePodStandalone\Build-Loader.ps1).
# EntryPoint: metodo do loader de referencia. RemoteThread: alternativa do codigo novo.
param([ValidateSet('EntryPoint','RemoteThread')][string]$Injecao = 'EntryPoint', [switch]$Wait)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot 'BattlePodStandalone'
$bin = Join-Path $root 'ClientIO\bin'
$live = Join-Path $root 'Live\bin\x64'
$loader = Join-Path $root 'Loader\bin\OpenParrotLoader64.exe'
$game = Join-Path $PSScriptRoot 'Launcher\RSLauncher.exe'
foreach ($f in $loader, $game, "$bin\OpenParrot64.dll", "$bin\BattlePodIO.dll", "$live\Live.dll", "$live\BattlePodIO.dll") {
    if (!(Test-Path -LiteralPath $f)) { throw "Arquivo nao encontrado: $f" }
}
if (Get-Process -Name SWArcGame-Win64-Shipping,RSLauncher,OpenParrotLoader64,TeknoParrotUi -ErrorAction SilentlyContinue) {
    throw 'Feche a partida e o TeknoParrot antes do teste.'
}
if ((Get-FileHash "$bin\BattlePodIO.dll").Hash -ne (Get-FileHash "$live\BattlePodIO.dll").Hash) {
    throw 'As DLLs de I/O dos dois lados diferem. Recompile ClientIO e Live.'
}
$run = Join-Path $root ('ClientIO\logs\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + '-compilado-' + $Injecao)
New-Item -Path $run -ItemType Directory | Out-Null
if (Test-Path "$live\jvs.log") { Copy-Item "$live\jvs.log" "$run\previous-server.log" }
$names = 'PATH','BATTLEPOD_SERIAL_LOG','TP_GAME_WORKING_DIRECTORY','TP_REMOTETHREAD','TP_POSTSTART_REMOTETHREAD_MS','TP_ENTRYPOINT_REMOTETHREAD_MS','TP_LOADER_MANAGED_INIT','TP_PRELOAD_DLL'
$old = @{}
foreach ($n in $names) { $old[$n] = [Environment]::GetEnvironmentVariable($n) }
$ready = $null
try {
    # No codigo novo basta a variavel existir, mesmo com valor 0, para ativar a opcao.
    foreach ($n in $names -like 'TP_*') { [Environment]::SetEnvironmentVariable($n, $null) }
    $env:TP_GAME_WORKING_DIRECTORY = Split-Path $game
    if ($Injecao -eq 'RemoteThread') { $env:TP_REMOTETHREAD = '1' }
    $env:BATTLEPOD_SERIAL_LOG = Join-Path $run 'client.log'
    $env:PATH = "$bin;$env:PATH"
    $eventName = 'BattlePodReady-' + [guid]::NewGuid().ToString('N')
    $ready = [Threading.EventWaitHandle]::new($false, 'ManualReset', $eventName)
    $errorLog = Join-Path $live 'jvs-startup.log'
    $jvs = Start-Process dotnet.exe -ArgumentList ('"{0}" --ready {1}' -f "$live\Live.dll", $eventName) -WorkingDirectory $live -PassThru -WindowStyle Hidden -RedirectStandardError $errorLog
    $timer = [Diagnostics.Stopwatch]::StartNew()
    while (!$ready.WaitOne(100)) {
        if ($jvs.HasExited) { throw "JVS encerrou antes de iniciar o jogo. $(Get-Content $errorLog -Raw -Encoding OEM)" }
        if ($timer.ElapsedMilliseconds -gt 10000) { $jvs.Kill(); throw "JVS demorou mais de 10 segundos. Consulte $errorLog" }
    }
    $process = Start-Process $loader -WorkingDirectory (Split-Path $loader) -PassThru `
        -ArgumentList ('"{0}" "{1}" ""' -f "$bin\OpenParrot64", $game)
    Write-Host "Loader compilado ($Injecao). PID: $($process.Id). JVS PID: $($jvs.Id)"
    Write-Host "Logs: $run"
    if ($Wait) { $process.WaitForExit(); exit $process.ExitCode }
} finally {
    if ($ready) { $ready.Dispose() }
    foreach ($n in $names) { [Environment]::SetEnvironmentVariable($n, $old[$n]) }
}
