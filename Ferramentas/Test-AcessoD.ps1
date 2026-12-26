# Mede acessos ao D: durante a abertura e a partida no modo Local.
# Uso: Test-AcessoD.ps1 -AceitoEula [-Segundos 180]
#      Test-AcessoD.ps1 -Analisar <captura.csv>
param([switch]$AceitoEula, [ValidateRange(60,900)][int]$Segundos = 180, [string]$Analisar, [string]$CapturaElevada)
$ErrorActionPreference = 'Stop'
$pm = Join-Path $PSScriptRoot 'Procmon\procmonc64.exe'
$gameRoot = Split-Path $PSScriptRoot -Parent
$jogo = 'OpenParrotLoader64.exe','RSLauncher.exe','SWArcGame-Win64-Shipping.exe','dotnet.exe'

function Show-Analise([string]$csv) {
    $controles = 0; $inicio = $false; $doJogo = @{}; $dTotal = @{}
    Import-Csv -LiteralPath $csv | ForEach-Object {
        $n = $_.'Process Name'; $p = $_.Path
        if ($jogo -contains $n) { $doJogo[$n] = 1 + $doJogo[$n] }
        if ($p -like 'D:*') {
            if ($p -like 'D:\battlepod-controle-*') { $controles++; if ($p -eq "D:\battlepod-controle-0") { $inicio = $true } }
            else { $k = "$n | $($_.Operation) | $p | $($_.Result)"; $dTotal[$k] = 1 + $dTotal[$k] }
        }
    }
    "Acessos de controle ao D: vistos: $controles"
    'Eventos por processo do jogo:'
    foreach ($n in $jogo) { "  $n = $([int]$doJogo[$n])" }
    $ruins = @($dTotal.Keys | Where-Object { $jogo -contains ($_ -split ' \| ')[0] } | Sort-Object)
    $outros = @($dTotal.Keys | Where-Object { $jogo -notcontains ($_ -split ' \| ')[0] } | Sort-Object)
    "Acessos ao D: pelos processos do jogo: $($ruins.Count) distintos"
    $ruins | ForEach-Object { "  $($dTotal[$_])x $_" }
    "Acessos ao D: por outros processos: $($outros.Count) distintos"
    $outros | Select-Object -First 30 | ForEach-Object { "  $($dTotal[$_])x $_" }
    $semEventos = @($jogo | Where-Object { !$doJogo[$_] })
    if (!$inicio -or $controles -lt 2 -or $semEventos.Count) { 'RESULTADO: INCONCLUSIVO (captura incompleta)' }
    elseif ($ruins.Count) { 'RESULTADO: HOUVE ACESSO AO D: (ver lista)' }
    else { 'RESULTADO: nenhum acesso ao D: pelos processos do jogo nesta captura' }
}

if ($Analisar) { Show-Analise $Analisar; return }
if (!$AceitoEula) { throw "Leia $PSScriptRoot\Procmon\Eula.txt e, se concordar, rode de novo com -AceitoEula." }

if ($CapturaElevada) {
    # Mantem so eventos do D: e da pasta do jogo; o restante e descartado.
    # Start-Process evita que o PowerShell 5.1 trate stderr como erro fatal.
    $capArgs = 'capture run --output "{0}\captura.pml" --duration {1} --accept-eula --categories process,file-system --include path begins-with D: --include path contains "Star Wars Battle Pod" --drop-filtered --yes' -f $CapturaElevada, $Segundos
    $p = Start-Process $pm -ArgumentList $capArgs -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput "$CapturaElevada\procmon.log" -RedirectStandardError "$CapturaElevada\procmon-erro.log"
    Set-Content "$CapturaElevada\fim.txt" $p.ExitCode
    exit $p.ExitCode
}

if (Get-Process -Name procmonc64,Procmon64 -ErrorAction SilentlyContinue) {
    throw "Ja existe uma captura do Process Monitor em andamento. Aguarde o fim dela (ate $Segundos s) e tente de novo."
}
if (Get-Process -Name SWArcGame-Win64-Shipping,RSLauncher,OpenParrotLoader64,TeknoParrotUi -ErrorAction SilentlyContinue) {
    throw 'Feche o jogo e o TeknoParrot antes do teste.'
}
$sig = Get-AuthenticodeSignature $pm
if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') { throw 'Assinatura do Process Monitor invalida.' }
$run = Join-Path $gameRoot ('BattlePodStandalone\AcessoD\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory $run | Out-Null
$cap = Start-Process powershell.exe -Verb RunAs -WindowStyle Minimized -PassThru -ArgumentList (
    '-NoProfile -ExecutionPolicy Bypass -File "{0}" -AceitoEula -Segundos {1} -CapturaElevada "{2}"' -f $PSCommandPath, $Segundos, $run)
function Show-Falha { Get-Content "$run\procmon.log","$run\procmon-erro.log" -ErrorAction SilentlyContinue | Out-Host }
# O PML so e publicado no fim; aqui basta o processo de captura estar ativo.
$t = [Diagnostics.Stopwatch]::StartNew()
while (!(Get-Process -Name procmonc64 -ErrorAction SilentlyContinue)) {
    if ((Test-Path "$run\fim.txt") -or $t.Elapsed.TotalSeconds -gt 40) { Show-Falha; throw 'A captura nao comecou.' }
    Start-Sleep -Milliseconds 300
}
Start-Sleep 6
if (Test-Path "$run\fim.txt") { Show-Falha; throw "A captura terminou antes de abrir o jogo." }
$i = 0
[void](Test-Path "D:\battlepod-controle-$i")
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$gameRoot\Start-BattlePod-Local.ps1"
if ($LASTEXITCODE) { throw 'O jogo nao iniciou.' }
Write-Host "Jogue uma partida. A captura termina sozinha apos $Segundos s."
# Consulta inofensiva (arquivo inexistente) que prova que o D: esta sendo observado.
$t.Restart()
while (!(Test-Path "$run\fim.txt")) {
    if ($t.Elapsed.TotalSeconds -gt $Segundos + 120) { Show-Falha; throw "A captura nao terminou no prazo." }
    $i++; [void](Test-Path "D:\battlepod-controle-$i"); Start-Sleep 5 }
Show-Falha
Start-Sleep 1
if ((Get-Content "$run\fim.txt") -ne "0") { throw "A captura falhou." }
& $pm log export --input "$run\captura.pml" --output "$run\captura.csv" --format csv
if ($LASTEXITCODE) { throw 'Falha ao exportar a captura.' }
Show-Analise "$run\captura.csv" | Tee-Object "$run\resultado.txt"
Write-Host "Arquivos em $run"
