param(
    [ValidateSet('board','catalog','machine','runner','game','wav','analyzer')][string]$Scenario = 'wav',
    [int]$Edges = 8400000,
    [switch]$ContentionOnly,
    [switch]$AllocationEvents
)

$ErrorActionPreference = 'Stop'
$folder = 'artifacts/performance/raw'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$app = if ($Scenario -in 'game','wav','analyzer') {
    'artifacts/performance/jit-build/bin/Desktop/release/Desktop.dll'
} else { 'artifacts/performance/jit-build/bin/Headless/release/SDNES.Core.Tests.dll' }
$trace = 'artifacts/performance/tools/dotnet-trace.exe'
$kind = if ($ContentionOnly) { 'contention' } elseif ($AllocationEvents) { 'allocations' } else { 'managed' }
$providers = if ($ContentionOnly) { @('--providers','Microsoft-Windows-DotNETRuntime:0x4000:4') }
    elseif ($AllocationEvents) { @('--providers','Microsoft-Windows-DotNETRuntime:0x1:5') } else { @() }
& $trace collect --profile 'dotnet-common,dotnet-sampled-thread-time,gc-verbose' @providers --format Speedscope `
    --show-child-io -o "$folder/$Scenario-$kind.nettrace" -- dotnet $app $Scenario $Edges |
    Tee-Object -FilePath "$folder/$Scenario-$kind-trial.txt"
if ($LASTEXITCODE -ne 0) { throw "dotnet-trace exited with code $LASTEXITCODE." }
