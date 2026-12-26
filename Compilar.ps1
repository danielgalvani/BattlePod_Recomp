# Compila a BattlePodIO.dll e o BattlePod.exe em .\bin e roda os testes que dispensam o jogo.
# Requer .NET 8 SDK e Visual Studio 2022 Build Tools (C++ x64). Nao altera a pasta do jogo.
$ErrorActionPreference = 'Stop'
$bin = Join-Path $PSScriptRoot 'bin'; $tests = Join-Path $bin 'tests'; $sdk = Join-Path $bin 'sdk'
$null = New-Item -ItemType Directory -Force $tests, $sdk
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$vs) { throw 'Compilador C++ x64 nao encontrado' }
$cmd = @(
    "call `"$vs\Common7\Tools\VsDevCmd.bat`" -arch=x64 -host_arch=x64 -no_logo"
    'cl /nologo /std:c++17 /LD /DBATTLEPOD_BUILD /W4 /WX /MD /O2 /Fobin\tests\ BattlePodIO\BattlePodIO.cpp BattlePodIO\Serial.cpp /link /OUT:bin\BattlePodIO.dll /IMPLIB:bin\tests\BattlePodIO.lib'
    'cl /nologo /std:c++17 /W4 /WX /MD /O2 /Fobin\tests\ /Febin\tests\SerialClient.exe Tests\SerialClient.cpp bin\tests\BattlePodIO.lib'
) -join ' && '
$oldHome = $env:DOTNET_CLI_HOME; $oldAppData = $env:APPDATA
Push-Location $PSScriptRoot
try {
    cmd /c $cmd; if ($LASTEXITCODE) { throw 'Falha na BattlePodIO.dll' }
    Copy-Item bin\BattlePodIO.dll $tests
    $env:DOTNET_CLI_HOME = $sdk; $env:APPDATA = $sdk; $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    dotnet build Tests\Tests.csproj -c Release -o $tests --configfile NuGet.Config --nologo -v q; if ($LASTEXITCODE) { throw 'Falha nos testes' }
    dotnet publish App\App.csproj -c Release -o $bin --configfile NuGet.Config --nologo -v q; if ($LASTEXITCODE) { throw 'Falha no BattlePod.exe' }
    foreach ($t in @(), @('--cpp'), @('--cpp','--ansi'), @('--cpp','--wide')) { dotnet "$tests\Tests.dll" @t; if ($LASTEXITCODE) { throw "Teste falhou: $t" } }
} finally { Pop-Location; $env:DOTNET_CLI_HOME = $oldHome; $env:APPDATA = $oldAppData }
Get-Item "$bin\BattlePod.exe", "$bin\BattlePodIO.dll" | Select-Object Name, Length