# Compila, testa e instala o BattlePod.exe e a BattlePodGame.dll na pasta do jogo.
# Os anteriores ficam em bin\anterior. -BattlePodIO instala tambem a BattlePodIO.dll.
param([string]$Jogo = (Join-Path $PSScriptRoot '..\Star Wars Battle Pod'), [switch]$BattlePodIO)
$ErrorActionPreference = 'Stop'
$Jogo = (Resolve-Path -LiteralPath $Jogo).Path
if (!(Test-Path -LiteralPath "$Jogo\Launcher\RSLauncher.exe")) { throw "Jogo nao encontrado em $Jogo" }
if (Get-Process BattlePod, BattlePodLauncher, RSLauncher, SWArcGame-Win64-Shipping -ErrorAction SilentlyContinue) { throw 'Feche o jogo antes de instalar.' }
& "$PSScriptRoot\Compilar.ps1" | Out-Null
$bin = "$PSScriptRoot\bin"; $old = "$bin\anterior"; $null = New-Item -ItemType Directory -Force $old
$exe = "$Jogo\BattlePod.exe"; $new = "$Jogo\BattlePod.novo.exe"; $dll = "$Jogo\BattlePodStandalone\ClientIO\bin\BattlePodIO.dll"; $core = "$Jogo\BattlePodStandalone\GameDll\bin\BattlePodGame.dll"
$ok = $false
if (Test-Path -LiteralPath $exe) { Copy-Item -LiteralPath $exe "$old\BattlePod.exe" -Force }
Copy-Item -LiteralPath $dll "$old\BattlePodIO.dll" -Force
Copy-Item -LiteralPath $core "$old\BattlePodGame.dll" -Force
try {
    Copy-Item "$bin\BattlePodGame.dll" $core -Force
    Copy-Item "$bin\SDL3.dll" (Split-Path $dll) -Force # So e carregada com Controller=hotas
    if ($BattlePodIO) { Copy-Item "$bin\BattlePodIO.dll" $dll -Force }
    Copy-Item "$bin\BattlePod.exe" $new -Force
    $test = Start-Process $new -ArgumentList '--test' -PassThru -RedirectStandardOutput "$bin\autoteste.log"
    $null = $test.Handle
    if (!$test.WaitForExit(40000)) { $test.Kill(); $test.WaitForExit(); throw 'Autoteste nao terminou' }
    Get-Content "$bin\autoteste.log" -Encoding UTF8
    if ($test.ExitCode) { throw 'Autoteste falhou; versao anterior restaurada' }
    Move-Item $new $exe -Force
    $ok = $true
} finally {
    if (Test-Path -LiteralPath $new) { Remove-Item -LiteralPath $new }
    if (!$ok) { Copy-Item "$old\BattlePodGame.dll" $core -Force }
    if (!$ok -and $BattlePodIO) { Copy-Item "$old\BattlePodIO.dll" $dll -Force }
}
Copy-Item "$PSScriptRoot\Docs\RECOMP_NOTES.md" "$Jogo\RECOMP_NOTES.md" -Force
Write-Host "Instalado em $exe"