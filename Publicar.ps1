# Monta a pasta da release: o minimo para abrir o BattlePod.exe e instalar o jogo por ele. Nao inclui o jogo.
# O .NET vai embutido no BattlePod.exe; na primeira vez, baixa os pacotes dele de nuget.org.
param([string]$Destino = (Join-Path $PSScriptRoot 'bin\release\BattlePod'), [switch]$SemCompilar)
$ErrorActionPreference = 'Stop'
$bin = Join-Path $PSScriptRoot 'bin'; $sdk = Join-Path $bin 'sdk'; $out = Join-Path $bin 'publicar'
if (!$SemCompilar) { & "$PSScriptRoot\Compilar.ps1" | Out-Null }
$names = 'DOTNET_CLI_HOME', 'APPDATA', 'DOTNET_CLI_TELEMETRY_OPTOUT', 'NUGET_PACKAGES'; $old = @{}
foreach ($n in $names) { $old[$n] = [Environment]::GetEnvironmentVariable($n) }
try {
    $env:DOTNET_CLI_HOME = $sdk; $env:APPDATA = $sdk; $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:NUGET_PACKAGES = "$sdk\packages"
    dotnet publish "$PSScriptRoot\App\App.csproj" -c Release -o $out --source https://api.nuget.org/v3/index.json --nologo -v q `
        -p:SelfContained=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:SatelliteResourceLanguages=en
    if ($LASTEXITCODE) { throw 'Falha no BattlePod.exe' }
} finally { foreach ($n in $names) { [Environment]::SetEnvironmentVariable($n, $old[$n]) } }
if (!$PSBoundParameters.ContainsKey('Destino') -and (Test-Path $Destino)) { Remove-Item -Recurse -Force $Destino }
$io = "$Destino\BattlePodStandalone\ClientIO\bin"; $core = "$Destino\BattlePodStandalone\GameDll\bin"
$null = New-Item -ItemType Directory -Force $io, $core, "$Destino\Licencas"
Copy-Item "$out\BattlePod.exe" $Destino -Force
Copy-Item "$bin\BattlePodIO.dll" $io -Force
Copy-Item "$bin\BattlePodGame.dll" $core -Force
Copy-Item "$PSScriptRoot\Docs\README-release.txt" "$Destino\README.txt" -Force
Copy-Item "$PSScriptRoot\LICENSE" "$Destino\Licencas\LICENSE.txt" -Force
Copy-Item "$PSScriptRoot\GameDll\NOTICE.md" "$Destino\Licencas\BattlePodGame-NOTICE.md" -Force
Copy-Item "$PSScriptRoot\GameDll\deps\MinHook-LICENSE.txt" "$Destino\Licencas" -Force
$log = "$bin\autoteste-release.log"
$test = Start-Process "$Destino\BattlePod.exe" -ArgumentList '--test' -PassThru -RedirectStandardOutput $log
$null = $test.Handle
if (!$test.WaitForExit(60000)) { $test.Kill(); throw 'Autoteste nao terminou' }
Get-Content $log -Encoding UTF8
if ($test.ExitCode) { throw 'Autoteste falhou' }
Get-ChildItem $Destino -Recurse -File | ForEach-Object { '{0,12:N0}  {1}' -f $_.Length, $_.FullName.Substring((Resolve-Path $Destino).Path.Length + 1) }
Write-Host "Release em $Destino"
# O zip sai so da pasta padrao, limpa; -Destino pode ter o jogo instalado.
if (!$PSBoundParameters.ContainsKey('Destino')) {
    if (Get-ChildItem $Destino -Recurse -File | Where-Object Name -in 'RSLauncher.exe', 'SWArcGame-Win64-Shipping.exe') { throw 'A pasta da release contem o jogo' }
    $versao = ([version](Get-Item "$Destino\BattlePod.exe").VersionInfo.FileVersion).ToString(3)
    $zip = "$bin\release\BattlePod-$versao.zip"
    Compress-Archive -Path $Destino -DestinationPath $zip -Force
    Write-Host "Zip em $zip"
}
