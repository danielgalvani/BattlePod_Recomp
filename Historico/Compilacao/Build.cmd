@echo off
setlocal
cd /d "%~dp0"
for /f "usebackq tokens=*" %%p in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%p"
if not defined VSROOT exit /b 1
call "%VSROOT%\Common7\Tools\VsDevCmd.bat" -arch=x64 -host_arch=x64 -no_logo || exit /b 1
set "DOTNET_CLI_HOME=%CD%\..\JvsStandalone\.dotnet-home"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "APPDATA=%CD%\..\JvsStandalone"
dotnet build ..\JvsStandalone\JvsStandalone.csproj -c Release --artifacts-path Stock -o Stock\out --configfile ..\JvsStandalone\NuGet.Config || exit /b 1
dotnet Stock\out\JvsStandalone.dll --test || exit /b 1
if not exist Build mkdir Build
cl /nologo /std:c++17 /LD /DBATTLEPOD_BUILD /W4 /WX /MD /O2 /FoBuild\ BattlePodIO\BattlePodIO.cpp BattlePodIO\Serial.cpp /link /OUT:Build\BattlePodIO.dll /IMPLIB:Build\BattlePodIO.lib || exit /b 1
cl /nologo /std:c++17 /W4 /WX /MD /O2 /FoBuild\ /FeBuild\SerialClient.exe Tests\SerialClient.cpp Build\BattlePodIO.lib || exit /b 1
dotnet build Tests\Tests.csproj -c Release -o Build --configfile ..\JvsStandalone\NuGet.Config || exit /b 1
dotnet Build\Tests.dll || exit /b 1
dotnet Build\Tests.dll --cpp || exit /b 1
dotnet Build\Tests.dll --cpp --ansi || exit /b 1
dotnet Build\Tests.dll --cpp --wide || exit /b 1
