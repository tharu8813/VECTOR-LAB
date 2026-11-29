param(
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe',
    [ValidateRange(60,3600)][int]$BuildTimeoutSeconds = 1200,
    [ValidateRange(60,1800)][int]$PlayerTimeoutSeconds = 300
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) { throw "Unity editor not found: $UnityEditor" }
$UnityEditor = (Resolve-Path -LiteralPath $UnityEditor).Path
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$output = Join-Path $root "Builds\SpatialDriving\verify-$stamp"
$logs = Join-Path $root 'Logs\Verification'
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$buildLog = Join-Path $logs "spatial-build-$stamp.log"
$playerLog = Join-Path $logs "spatial-player-$stamp.log"
$exe = Join-Path $output 'VectorLab.exe'

function Invoke-CheckedProcess([string]$File, [string]$Arguments, [string]$WorkingDirectory, [int]$Timeout, [string]$Log) {
    $process = Start-Process -FilePath $File -WorkingDirectory $WorkingDirectory -ArgumentList $Arguments -PassThru
    try {
        if (-not $process.WaitForExit($Timeout * 1000)) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
            $process.WaitForExit()
            throw "Process timed out; see $Log"
        }
        if ($process.ExitCode -ne 0) { throw "Process exited with code $($process.ExitCode); see $Log" }
    } finally {
        $process.Dispose()
    }
}

$prior = [Environment]::GetEnvironmentVariable('VECTOR_LAB_SPATIAL_BUILD_DIR','Process')
try {
    $env:VECTOR_LAB_SPATIAL_BUILD_DIR = $output
    $argsText = '-batchmode -nographics -quit -buildTarget Win64 -projectPath "' + $root + '" -executeMethod VectorLab.CreateRefinedResearchScene.BuildSpatialDrivingWindows -logFile "' + $buildLog + '"'
    Invoke-CheckedProcess $UnityEditor $argsText $root $BuildTimeoutSeconds $buildLog
} finally {
    [Environment]::SetEnvironmentVariable('VECTOR_LAB_SPATIAL_BUILD_DIR',$prior,'Process')
}
if (-not (Test-Path -LiteralPath $buildLog -PathType Leaf) -or
    -not (Select-String -LiteralPath $buildLog -SimpleMatch 'VECTOR LAB SPATIAL BUILD PASS' -Quiet)) {
    throw "Spatial build marker missing; see $buildLog"
}
foreach ($file in @($exe,(Join-Path $output 'UnityPlayer.dll'))) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Incomplete build: $file" }
}
if (-not (Test-Path -LiteralPath (Join-Path $output 'VectorLab_Data') -PathType Container)) {
    throw 'Missing VectorLab_Data directory'
}
$argsText = '-batchmode -nographics -vector-spatial-full-check -logFile "' + $playerLog + '"'
Invoke-CheckedProcess $exe $argsText $output $PlayerTimeoutSeconds $playerLog
if (-not (Test-Path -LiteralPath $playerLog -PathType Leaf) -or
    -not (Select-String -LiteralPath $playerLog -SimpleMatch 'VECTOR LAB SPATIAL FULL PASS' -Quiet) -or
    -not (Select-String -LiteralPath $playerLog -SimpleMatch 'VECTOR LAB SPATIAL STARTUP PASS' -Quiet) -or
    (Select-String -LiteralPath $playerLog -Pattern 'VECTOR LAB SPATIAL (FULL|STARTUP) FAIL' -Quiet)) {
    throw "Spatial player verification failed; see $playerLog"
}
Select-String -LiteralPath $playerLog -SimpleMatch 'VECTOR LAB SPATIAL FULL PASS' | ForEach-Object { Write-Host $_.Line }
Write-Host 'VECTOR LAB SPATIAL PLAYER VERIFICATION PASS'
Write-Host "Executable: $exe"
Write-Host "Build log: $buildLog"
Write-Host "Player log: $playerLog"
