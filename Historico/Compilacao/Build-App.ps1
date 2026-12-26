# Compila BattlePod.exe (servidor JVS + inicializador), roda o autoteste e copia para a pasta do jogo.
$ErrorActionPreference = 'Stop'
$jvs = Join-Path $PSScriptRoot '..\JvsStandalone'
$out = Join-Path $PSScriptRoot 'App\bin\publish'
$oldHome = $env:DOTNET_CLI_HOME; $oldAppData = $env:APPDATA
try {
    $env:DOTNET_CLI_HOME = Join-Path $jvs '.dotnet-home'
    $env:APPDATA = $jvs
    dotnet publish "$PSScriptRoot\App\App.csproj" -c Release -o $out --configfile "$jvs\NuGet.Config" --nologo
    if ($LASTEXITCODE) { throw 'Falha no build do BattlePod.exe' }
} finally { $env:DOTNET_CLI_HOME = $oldHome; $env:APPDATA = $oldAppData }
$log = Join-Path $out 'test.log'
$test = Start-Process "$out\BattlePod.exe" -ArgumentList '--test' -PassThru -RedirectStandardOutput $log
$null = $test.Handle
if (!$test.WaitForExit(40000)) { $test.Kill(); throw 'Autoteste nao terminou' }
Get-Content $log -Encoding UTF8
if ($test.ExitCode) { throw 'Autoteste falhou' }
Copy-Item "$out\BattlePod.exe" (Join-Path $PSScriptRoot '..\BattlePod.exe')
Get-Item (Join-Path $PSScriptRoot '..\BattlePod.exe') | Select-Object Name,Length
