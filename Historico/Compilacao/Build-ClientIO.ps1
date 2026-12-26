$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (!$msbuild) { throw 'MSBuild nao encontrado' }
$project = (Resolve-Path '..\..\OpenParrot\OpenParrot\OpenParrot.vcxproj').Path
$targets = Join-Path $PSScriptRoot 'ClientIO.targets'
$dest = Join-Path $PSScriptRoot 'ClientIO\bin'
$original = (Resolve-Path '..\..\OpenParrot\build\bin\release\OpenParrot64.dll').Path
$hash = (Get-FileHash $original).Hash
if (!(Test-Path Build\BattlePodIO.lib)) { throw 'Execute Build.cmd antes' }
& $msbuild $project /nologo /v:minimal /p:Configuration=Release /p:Platform=x64 "/p:ForceImportBeforeCppTargets=$targets" /p:BuildProjectReferences=false /p:PreBuildEventUseInBuild=false /p:PostBuildEventUseInBuild=false
if ($LASTEXITCODE -or !(Test-Path "$dest\OpenParrot64.dll")) { throw 'Falha no build ClientIO' }
if ($hash -ne (Get-FileHash $original).Hash) { throw 'DLL original alterada' }
# Keep both processes on the exact binary already tested by Live.
Copy-Item Live\bin\x64\BattlePodIO.dll -Destination $dest
Get-ChildItem "$dest\*.dll" | Select-Object Name,Length
