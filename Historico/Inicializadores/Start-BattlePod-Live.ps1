param(
    [string]$TeknoParrotRoot = 'D:\Emulation\Tecnoparrot',
    [string]$OpenParrotBuild = (Join-Path (Split-Path $PSScriptRoot -Parent) 'OpenParrot\build\bin\release'),
    [switch]$Wait
)

$ErrorActionPreference = 'Stop'
$gameRoot = $PSScriptRoot
$loader = Join-Path $TeknoParrotRoot 'openparrotx64\OpenParrotLoader64.exe'
$parrotDll = Join-Path $OpenParrotBuild 'OpenParrot64.dll'
$jvsServer = Join-Path $PSScriptRoot 'BattlePodStandalone\Live\bin\x64\Live.dll'
$game = Join-Path $gameRoot 'Launcher\RSLauncher.exe'

$transport = Join-Path (Split-Path -Parent $jvsServer) 'BattlePodIO.dll'
if (!(Test-Path -LiteralPath $transport)) { throw 'Execute BattlePodStandalone\Build-Live.cmd' }
Write-Host "JVS experimental: $transport"
Write-Host "Log: $(Split-Path -Parent $jvsServer)\jvs.log"
if (-not (Test-Path -LiteralPath $loader)) {
    throw "OpenParrot loader nao encontrado: $loader"
}
if (-not (Test-Path -LiteralPath $game)) {
    throw "Launcher do jogo nao encontrado: $game"
}
if (-not (Test-Path -LiteralPath $parrotDll)) {
    throw "DLL do OpenParrot nao encontrada: $parrotDll"
}
if (-not (Test-Path -LiteralPath $jvsServer)) {
    throw "Servidor JVS nao encontrado: $jvsServer"
}

# Reproduz o diretorio de trabalho que o TeknoParrot informa ao OpenParrot,
# mas aponta explicitamente para esta copia do projeto.
$env:TP_GAME_WORKING_DIRECTORY = Split-Path -Parent $game
$env:TP_REMOTETHREAD = '1'

if (Get-Process -Name RSLauncher,SWArcGame-Win64-Shipping,TeknoParrotUi,OpenParrotLoader64 -ErrorAction SilentlyContinue) {
    throw 'Feche a partida em andamento antes de iniciar outra.'
}
$eventName = 'BattlePodReady-' + [guid]::NewGuid().ToString('N')
$ready = [Threading.EventWaitHandle]::new($false, 'ManualReset', $eventName)
try {
    $serverArgs = '"{0}" --ready {1}' -f $jvsServer, $eventName
    $errorLog = Join-Path (Split-Path -Parent $jvsServer) 'jvs-startup.log'
    $jvsProcess = Start-Process -FilePath 'dotnet.exe' -ArgumentList $serverArgs -WorkingDirectory (Split-Path -Parent $jvsServer) -PassThru -WindowStyle Hidden -RedirectStandardError $errorLog
    $timer = [Diagnostics.Stopwatch]::StartNew()
    while (!$ready.WaitOne(100)) {
        if ($jvsProcess.HasExited) {
            $jvsProcess.WaitForExit()
            $detail = Get-Content -LiteralPath $errorLog -Raw -Encoding OEM
            throw "JVS encerrou antes de iniciar o jogo. $detail"
        }
        if ($timer.ElapsedMilliseconds -gt 10000) {
            $jvsProcess.Kill()
            throw "JVS demorou mais de 10 segundos. Consulte $errorLog"
        }
    }
} finally {
    $ready.Dispose()
}

# O loader precisa permanecer junto das DLLs do OpenParrot e recebe o launcher
# original como alvo. Nenhum arquivo da instalacao do TeknoParrot e alterado.
# O primeiro argumento e o nome-base: o loader acrescenta .dll automaticamente.
# O terceiro argumento vazio preserva o comportamento de ExtraParameters vazio.
$process = Start-Process -FilePath $loader `
    -WorkingDirectory (Split-Path -Parent $loader) `
    -ArgumentList ('"{0}" "{1}" ""' -f ($parrotDll.Substring(0, $parrotDll.Length - 4)), $game) `
    -PassThru

if ($Wait) {
    $process.WaitForExit()
    exit $process.ExitCode
}

Write-Host "Battle Pod iniciado sem a interface do TeknoParrot. PID: $($process.Id)"
Write-Host "Servidor JVS standalone ativo. PID: $($jvsProcess.Id)"
