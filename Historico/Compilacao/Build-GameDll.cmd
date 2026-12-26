@echo off
rem Compila GameDll\bin\BattlePodGame.dll. Requer Build\BattlePodIO.lib (Build.cmd).
setlocal
cd /d "%~dp0GameDll"
if not exist ..\Build\BattlePodIO.lib echo Execute Build.cmd antes & exit /b 1
for /f "usebackq tokens=*" %%p in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%p"
if not defined VSROOT exit /b 1
call "%VSROOT%\Common7\Tools\VsDevCmd.bat" -arch=x64 -host_arch=x64 -no_logo || exit /b 1
if not exist obj mkdir obj
if not exist bin mkdir bin
ml64 /nologo /c /Foobj\win64init.obj src\win64init.asm || exit /b 1
cl /nologo /c /MP /MT /O2 /Gy /W3 /DNDEBUG /Ideps\inc /Foobj\ deps\src\hook.c deps\src\trampoline.c deps\src\buffer.c deps\src\hde\hde64.c || exit /b 1
cl /nologo /c /MP /MT /O2 /Gy /W3 /EHsc /std:c++17 /DNDEBUG /DUNICODE /D_UNICODE /DBATTLEPOD_IO /Isrc /Isrc\Functions /Ideps\inc /I..\BattlePodIO /Foobj\ src\Main.cpp src\PE.cpp src\Functions\FpsLimiter.cpp src\Functions\WindowedDx9.cpp src\Functions\WindowedDxgi.cpp src\Functions\Ring_amLib\amJvs.cpp src\Functions\Games\ES3X\StarWars.cpp src\Functions\Games\TypeX2\DirectInputWrapper.cpp src\Utility\ES3XLauncherHook.cpp src\Utility\InitFunction.cpp src\Utility\Utils.cpp || exit /b 1
link /nologo /DLL /OPT:REF /OPT:ICF /OUT:bin\BattlePodGame.dll /IMPLIB:obj\BattlePodGame.lib obj\*.obj ..\Build\BattlePodIO.lib user32.lib advapi32.lib shell32.lib || exit /b 1
