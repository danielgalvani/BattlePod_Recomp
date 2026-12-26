# Compila o loader x64 do clone local em Loader\bin, sem alterar o clone nem o Runtime.
$ErrorActionPreference = 'Stop'
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (!$msbuild) { throw 'MSBuild nao encontrado' }
$project = (Resolve-Path (Join-Path $PSScriptRoot '..\..\OpenParrot\OpenParrotLoader\OpenParrotLoader.vcxproj')).Path
$targets = Join-Path $PSScriptRoot 'Loader.targets'
$exe = Join-Path $PSScriptRoot 'Loader\bin\OpenParrotLoader64.exe'
& $msbuild $project /nologo /v:minimal /p:Configuration=Release /p:Platform=x64 "/p:ForceImportBeforeCppTargets=$targets"
if ($LASTEXITCODE -or !(Test-Path -LiteralPath $exe)) { throw 'Falha no build do loader' }
Get-Item -LiteralPath $exe | Select-Object Name,Length
(Get-FileHash -LiteralPath $exe).Hash
