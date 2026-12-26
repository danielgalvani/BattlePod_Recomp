param([switch]$Wait)
# Modo ClientIO com o loader local em Runtime, sem apontar para o D:.
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot 'BattlePodStandalone'
$bin = Join-Path $root 'ClientIO\bin'
$live = Join-Path $root 'Live\bin\x64'
$runtime = Join-Path $PSScriptRoot 'Runtime'
$loader = Join-Path $runtime 'openparrotx64\OpenParrotLoader64.exe'
$loaderHash = '090FD2877F3B3ECB6A6828FD6E05691D3B0088C57BABB2D230D42874F384FA80'
if (!(Test-Path -LiteralPath $loader)) { throw "Loader local nao encontrado: $loader" }
if ((Get-FileHash -LiteralPath $loader).Hash -ne $loaderHash) { throw "Loader local difere do binario de referencia: $loader" }
if (Get-Process -Name SWArcGame-Win64-Shipping,RSLauncher,OpenParrotLoader64,TeknoParrotUi -ErrorAction SilentlyContinue) {
    throw 'Feche a partida e o TeknoParrot antes do teste.'
}
if ((Get-FileHash "$bin\BattlePodIO.dll").Hash -ne (Get-FileHash "$live\BattlePodIO.dll").Hash) {
    throw 'As DLLs de I/O dos dois lados diferem. Recompile ClientIO e Live.'
}
$run = Join-Path $root ('ClientIO\logs\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + '-local')
New-Item -Path $run -ItemType Directory | Out-Null
if (Test-Path "$live\jvs.log") { Copy-Item "$live\jvs.log" "$run\previous-server.log" }
$oldPath = $env:PATH
$oldTrace = $env:BATTLEPOD_SERIAL_LOG
$oldWorking = $env:TP_GAME_WORKING_DIRECTORY
$oldThread = $env:TP_REMOTETHREAD
try {
    $env:BATTLEPOD_SERIAL_LOG = Join-Path $run 'client.log'
    $env:PATH = "$bin;$oldPath"
    Write-Host "Loader local: $loader"
    Write-Host "ClientIO log: $env:BATTLEPOD_SERIAL_LOG"
    & "$PSScriptRoot\Start-BattlePod-Live.ps1" -TeknoParrotRoot $runtime -OpenParrotBuild $bin -Wait:$Wait
} finally {
    $env:PATH = $oldPath
    $env:BATTLEPOD_SERIAL_LOG = $oldTrace
    $env:TP_GAME_WORKING_DIRECTORY = $oldWorking
    $env:TP_REMOTETHREAD = $oldThread
}
