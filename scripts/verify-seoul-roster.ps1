param(
    [string]$Player = 'Builds/VectorLab-Windows-x64-v29/VectorLab.exe',
    [switch]$Soak,
    [switch]$OverlapStress
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath (Join-Path $root $Player)).Path
if (Get-Process -Name VectorLab -ErrorAction SilentlyContinue) {
    throw 'Another player is running. An isolated rendering measurement is unavailable.'
}
$folder = Join-Path $root ('Logs/Seoul-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $folder | Out-Null
$log = Join-Path $folder 'player.log'
$samples = Join-Path $folder 'memory.csv'
$options = '-screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -vector-graphics High -vector-seoul-perf-bench'
if ($Soak) { $options += ' -vector-soak' }
if ($OverlapStress) { $options += ' -vector-overlap-stress' }
$options += ' -logFile "' + $log + '"'
$timer = [Diagnostics.Stopwatch]::StartNew()
# This test needs a rendered window. Run it interactively to capture GPU timings.
$playerProcess = Start-Process -FilePath $exe -ArgumentList $options -PassThru
$limit = if ($Soak) { 2700 } else { 600 }
while (!$playerProcess.WaitForExit(5000)) {
    $playerProcess.Refresh()
    [pscustomobject]@{
        seconds = [int]$timer.Elapsed.TotalSeconds
        privateBytes = $playerProcess.PrivateMemorySize64
        workingSet = $playerProcess.WorkingSet64
        processes = @(Get-Process -Name VectorLab -ErrorAction SilentlyContinue).Count
    } | Export-Csv -LiteralPath $samples -Append
    if ($timer.Elapsed.TotalSeconds -gt $limit) {
        $playerProcess.Kill()
        throw "Player timeout. See $log"
    }
}
$lines = Get-Content -LiteralPath $log
$invalidGpu = @($lines | Where-Object {
    $_ -match 'PERF SCENARIO .* max=([0-9.]+) .* gpu=([0-9.]+)ms' -and
        [double]$Matches[2] -gt [double]$Matches[1] * 10
})
if ($invalidGpu.Count) { Write-Warning 'Implausible GPU timing. Exclude GPU averages from this run.' }
$lines | Select-String 'VECTOR LAB PERF (ENV|SCENARIO|BENCH DONE|FAIL)'
$records = @(Import-Csv -LiteralPath $samples)
if ($Soak -and $records.Count -gt 24) {
    $trend = $records | Group-Object { [math]::Floor([double]$_.seconds / 180) } | ForEach-Object {
        $private = @($_.Group | ForEach-Object { [long]$_.privateBytes } | Sort-Object)
        [pscustomobject]@{
            startSecond = 180 * [int]$_.Name
            medianPrivateMiB = [math]::Round($private[[int][math]::Floor($private.Count/2)] / 1MB, 1)
            peakPrivateMiB = [math]::Round($private[-1] / 1MB, 1)
        }
    }
    $trend | Export-Csv -LiteralPath (Join-Path $folder 'trend.csv')
}
if ($invalidGpu.Count -gt 0 -or $playerProcess.ExitCode -ne 0 -or
    @($lines -match 'VECTOR LAB PERF SCENARIO').Count -ne 10 -or
    !($lines -match 'VECTOR LAB PERF BENCH DONE .*scenarios=10 ') -or
    ($lines -match 'Exception:|VECTOR LAB PERF FAIL') -or
    ($Soak -and $timer.Elapsed.TotalSeconds -lt 1800) -or
    ($records | Where-Object { [int]$_.processes -gt 1 })) {
    throw "Failed or inconclusive run. See $folder"
}
Write-Output "Seoul checks passed. Logs and memory samples in $folder"
