@echo off
setlocal
cd /d "%~dp0"
call Build.cmd || exit /b 1
set "DOTNET_CLI_HOME=%CD%\..\JvsStandalone\.dotnet-home"
set "APPDATA=%CD%\..\JvsStandalone"
dotnet build Live\Live.csproj -c Release -o Live\bin\x64 --configfile ..\JvsStandalone\NuGet.Config || exit /b 1
dotnet Live\bin\x64\Live.dll --test || exit /b 1
dotnet Live\bin\x64\Live.dll --probe || exit /b 1
