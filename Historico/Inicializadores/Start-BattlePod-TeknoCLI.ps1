param(
    [string]$TeknoParrotRoot = 'D:\Emulation\Tecnoparrot'
)

$ErrorActionPreference = 'Stop'
$gameRoot = $PSScriptRoot
$ui = Join-Path $TeknoParrotRoot 'TeknoParrotUi.exe'
$sourceProfile = Join-Path $TeknoParrotRoot 'UserProfiles\StarWars.xml'
$profile = Join-Path $gameRoot 'StarWars-standalone-profile.xml'
$game = Join-Path $gameRoot 'Launcher\RSLauncher.exe'

if (-not (Test-Path -LiteralPath $ui)) { throw "TeknoParrotUi nao encontrado: $ui" }
if (-not (Test-Path -LiteralPath $sourceProfile)) { throw "Perfil nao encontrado: $sourceProfile" }
if (-not (Test-Path -LiteralPath $game)) { throw "Jogo nao encontrado: $game" }

[xml]$xml = Get-Content -LiteralPath $sourceProfile -Raw
$node = $xml.SelectSingleNode('//GamePath')
if ($null -eq $node) { throw 'GamePath nao encontrado no perfil' }
$node.InnerText = $game
$xml.Save($profile)

$args = '--startMinimized --profile="{0}"' -f $profile
Start-Process -FilePath $ui -WorkingDirectory $TeknoParrotRoot -ArgumentList $args | Out-Null
Write-Host "Battle Pod iniciado pelo backend do TeknoParrot, usando a copia em C:."
