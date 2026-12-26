@echo off
setlocal
cd /d "%~dp0"
call Build.cmd || exit /b 1
for /f "usebackq tokens=*" %%p in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%p"
call "%VSROOT%\Common7\Tools\VsDevCmd.bat" -arch=x64 -host_arch=x64 -no_logo || exit /b 1
set "OP=..\..\OpenParrot"
set "INC=/DUNICODE /D_UNICODE /I%OP%\deps\inc /I%OP%\deps\udis86 /I%OP%\OpenParrot\src /I%OP%\OpenParrot\deps\inc /IBattlePodIO"
set "SERIAL=%OP%\OpenParrot\src\Functions\Ring_amLib\amJvs.cpp"
cl /nologo /c /std:c++17 /EHsc /DNDEBUG /MT /O2 %INC% /FoBuild\SerialOriginal.obj %SERIAL% || exit /b 1
cl /nologo /c /std:c++17 /EHsc /DNDEBUG /DBATTLEPOD_IO /MT /O2 %INC% /FoBuild\SerialOptional.obj %SERIAL% || exit /b 1
cl /nologo /std:c++17 /EHsc /DNDEBUG /MD /O2 /Gy %INC% /FoBuild\ /FeBuild\OpenSerial.exe Tests\OpenSerial.cpp Build\BattlePodIO.lib /link /OPT:REF || exit /b 1
dotnet Build\Tests.dll --cpp --launcher || exit /b 1
dotnet Build\Tests.dll --cpp --game || exit /b 1
