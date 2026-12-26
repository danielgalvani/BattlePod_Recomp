param([switch]$Wait)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot 'BattlePodStandalone'
$bin = Join-Path $root 'ClientIO\bin'
$live = Join-Path $root 'Live\bin\x64'
if (Get-Process -Name SWArcGame-Win64-Shipping,RSLauncher,OpenParrotLoader64,TeknoParrotUi -ErrorAction SilentlyContinue) {
    throw 'Feche a partida e o TeknoParrot antes do teste.'
}
if ((Get-FileHash "$bin\BattlePodIO.dll").Hash -ne (Get-FileHash "$live\BattlePodIO.dll").Hash) {
    throw 'As DLLs de I/O dos dois lados diferem. Recompile ClientIO e Live.'
}
$run = Join-Path $root ('ClientIO\logs\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -Path $run -ItemType Directory | Out-Null
if (Test-Path "$live\jvs.log") { Copy-Item "$live\jvs.log" "$run\previous-server.log" }
$oldPath = $env:PATH
$oldTrace = $env:BATTLEPOD_SERIAL_LOG
$oldWorking = $env:TP_GAME_WORKING_DIRECTORY
$oldThread = $env:TP_REMOTETHREAD
try {
    $env:BATTLEPOD_SERIAL_LOG = Join-Path $run 'client.log'
    $env:PATH = "$bin;$oldPath"
    Write-Host "ClientIO log: $env:BATTLEPOD_SERIAL_LOG"
    & "$PSScriptRoot\Start-BattlePod-Live.ps1" -OpenParrotBuild $bin -Wait:$Wait
} finally {
    $env:PATH = $oldPath
    $env:BATTLEPOD_SERIAL_LOG = $oldTrace
    $env:TP_GAME_WORKING_DIRECTORY = $oldWorking
    $env:TP_REMOTETHREAD = $oldThread
}
