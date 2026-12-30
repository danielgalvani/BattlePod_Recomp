# Compila a BattlePodIO.dll, a BattlePodGame.dll e o BattlePod.exe em .\bin e roda os testes que dispensam o jogo.
# Requer .NET 8 SDK e Visual Studio 2022 Build Tools (C++ x64). Nao altera a pasta do jogo.
$ErrorActionPreference = 'Stop'
$bin = Join-Path $PSScriptRoot 'bin'; $tests = Join-Path $bin 'tests'; $sdk = Join-Path $bin 'sdk'
$null = New-Item -ItemType Directory -Force $tests, $sdk, "$bin\gamedll"
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$vs) { throw 'Compilador C++ x64 nao encontrado' }
$cmd = @(
    "call `"$vs\Common7\Tools\VsDevCmd.bat`" -arch=x64 -host_arch=x64 -no_logo"
    'cl /nologo /std:c++17 /LD /DBATTLEPOD_BUILD /W4 /WX /MT /O2 /Fobin\tests\ BattlePodIO\BattlePodIO.cpp BattlePodIO\Serial.cpp /link /OUT:bin\BattlePodIO.dll /IMPLIB:bin\tests\BattlePodIO.lib'
    'cl /nologo /std:c++17 /W4 /WX /MD /O2 /Fobin\tests\ /Febin\tests\SerialClient.exe Tests\SerialClient.cpp bin\tests\BattlePodIO.lib'
    'ml64 /nologo /c /Fobin\gamedll\win64init.obj GameDll\src\win64init.asm'
    'cl /nologo /c /MP /MT /O2 /Gy /W3 /DNDEBUG /IGameDll\deps\inc /Fobin\gamedll\ GameDll\deps\src\hook.c GameDll\deps\src\trampoline.c GameDll\deps\src\buffer.c GameDll\deps\src\hde\hde64.c'
    # /w: os avisos vem do codigo herdado do OpenParrot
    'cl /nologo /c /MP /MT /O2 /Gy /w /EHsc /std:c++17 /DNDEBUG /DUNICODE /D_UNICODE /DBATTLEPOD_IO /IGameDll\src /IGameDll\src\Functions /IGameDll\deps\inc /IBattlePodIO /Fobin\gamedll\ ' + (@(
        'Main.cpp', 'PE.cpp', 'Functions\FpsLimiter.cpp', 'Functions\WindowedDx9.cpp', 'Functions\WindowedDxgi.cpp', 'Functions\Ring_amLib\amJvs.cpp'
        'Functions\Games\ES3X\StarWars.cpp', 'Functions\Games\TypeX2\DirectInputWrapper.cpp', 'Utility\ES3XLauncherHook.cpp', 'Utility\InitFunction.cpp', 'Utility\Utils.cpp'
    ).ForEach({ "GameDll\src\$_" }) -join ' ')
    'link /nologo /DLL /OPT:REF /OPT:ICF /OUT:bin\BattlePodGame.dll /IMPLIB:bin\gamedll\BattlePodGame.lib bin\gamedll\*.obj bin\tests\BattlePodIO.lib user32.lib advapi32.lib shell32.lib gdi32.lib'
) -join ' && '
# SDL3, que le o HOTAS: binario oficial, baixado uma vez e conferido.
$sdlHash = '6CFFCF8ABEA2D0368AC7685E1E9BDF02A4F8D02BC33F623801F5898DE70C9AA1'
if (!(Test-Path "$bin\SDL3.dll") -or !(Test-Path "$bin\SDL3-LICENSE.txt") -or (Get-FileHash "$bin\SDL3.dll").Hash -ne $sdlHash) {
    $ProgressPreference = 'SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol = 'Tls12'
    Invoke-WebRequest 'https://github.com/libsdl-org/SDL/releases/download/release-3.4.22/SDL3-3.4.22-win32-x64.zip' -OutFile "$bin\sdl3.zip" -UseBasicParsing
    if ((Get-FileHash "$bin\sdl3.zip").Hash -ne '274A51D063F1E66DC4A529AF80E52E5F9DE382BE3F045B84F0560D76B277F417') { throw 'O arquivo do SDL3 nao confere' }
    Expand-Archive "$bin\sdl3.zip" "$bin\sdl3" -Force
    Copy-Item "$bin\sdl3\SDL3.dll" $bin -Force
    Copy-Item "$bin\sdl3\LICENSE.txt" "$bin\SDL3-LICENSE.txt" -Force
}
$oldHome = $env:DOTNET_CLI_HOME; $oldAppData = $env:APPDATA
Push-Location $PSScriptRoot
try {
    cmd /c $cmd; if ($LASTEXITCODE) { throw 'Falha nas DLLs' }
    Copy-Item bin\BattlePodIO.dll $tests
    $env:DOTNET_CLI_HOME = $sdk; $env:APPDATA = $sdk; $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    dotnet build Tests\Tests.csproj -c Release -o $tests --configfile NuGet.Config --nologo -v q; if ($LASTEXITCODE) { throw 'Falha nos testes' }
    dotnet publish App\App.csproj -c Release -o $bin --configfile NuGet.Config --nologo -v q; if ($LASTEXITCODE) { throw 'Falha no BattlePod.exe' }
    foreach ($t in @(), @('--cpp'), @('--cpp','--ansi'), @('--cpp','--wide')) { dotnet "$tests\Tests.dll" @t; if ($LASTEXITCODE) { throw "Teste falhou: $t" } }
} finally { Pop-Location; $env:DOTNET_CLI_HOME = $oldHome; $env:APPDATA = $oldAppData }
Get-Item "$bin\BattlePod.exe", "$bin\BattlePodGame.dll", "$bin\BattlePodIO.dll" | Select-Object Name, Length