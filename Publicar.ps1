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
# Nenhum binario pode levar as pastas de quem compilou. O executavel pequeno tem o mesmo codigo do da release, sem compactar.
$latin = [Text.Encoding]::GetEncoding(28591)
foreach ($name in 'BattlePod.exe', 'BattlePodIO.dll', 'BattlePodGame.dll') {
    $bytes = [IO.File]::ReadAllBytes("$bin\$name"); $text = $latin.GetString($bytes)
    $at = $text.IndexOf('MPDB', [StringComparison]::Ordinal) # Dados de depuracao compactados
    if ($name -eq 'BattlePod.exe') {
        if ($at -lt 0) { throw 'Dados de depuracao nao encontrados para conferir' }
        $inflate = New-Object IO.Compression.DeflateStream((New-Object IO.MemoryStream($bytes, ($at + 8), ($bytes.Length - $at - 8))), [IO.Compression.CompressionMode]::Decompress)
        $pdb = New-Object byte[] ([BitConverter]::ToInt32($bytes, $at + 4)); $read = 0
        while ($read -lt $pdb.Length -and ($n = $inflate.Read($pdb, $read, $pdb.Length - $read)) -gt 0) { $read += $n }
        if ($read -ne $pdb.Length) { throw 'Dados de depuracao incompletos' }
        $text += $latin.GetString($pdb)
    }
    $text = $text.Replace("`0", '').Replace('\\', '\')
    foreach ($path in $PSScriptRoot, $env:USERPROFILE) {
        if ($text.IndexOf($path, [StringComparison]::OrdinalIgnoreCase) -ge 0) { throw "$name leva um caminho pessoal" }
    }
}
if (!$PSBoundParameters.ContainsKey('Destino') -and (Test-Path $Destino)) { Remove-Item -Recurse -Force $Destino }
$io = "$Destino\BattlePodStandalone\ClientIO\bin"; $core = "$Destino\BattlePodStandalone\GameDll\bin"
$null = New-Item -ItemType Directory -Force $io, $core, "$Destino\Licencas"
Copy-Item "$out\BattlePod.exe" $Destino -Force
Copy-Item "$bin\BattlePodIO.dll", "$bin\SDL3.dll" $io -Force
Copy-Item "$bin\BattlePodGame.dll" $core -Force
Copy-Item "$PSScriptRoot\Docs\README-release.txt" "$Destino\README.txt" -Force
Copy-Item "$PSScriptRoot\LICENSE" "$Destino\Licencas\LICENSE.txt" -Force
Copy-Item "$PSScriptRoot\GameDll\NOTICE.md" "$Destino\Licencas\BattlePodGame-NOTICE.md" -Force
Copy-Item "$PSScriptRoot\GameDll\deps\MinHook-LICENSE.txt", "$bin\SDL3-LICENSE.txt" "$Destino\Licencas" -Force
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
    $versao = (Get-Item "$Destino\BattlePod.exe").VersionInfo.FileVersion -replace '^(\d+\.\d+\.\d+)\.0$', '$1' # Como no menu: o quarto numero so se nao for zero
    $zip = "$bin\release\BattlePod-$versao.zip"
    Compress-Archive -Path $Destino -DestinationPath $zip -Force
    Write-Host "Zip em $zip"
}
