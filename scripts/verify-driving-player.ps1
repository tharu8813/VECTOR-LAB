param(
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe',
    [ValidateRange(60,1800)][int]$TimeoutSeconds = 300
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) { throw "Unity editor not found: $UnityEditor" }
$logs = Join-Path $root 'Logs\Verification'
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$buildLog = Join-Path $logs 'driving-player-build.log'
$log = Join-Path $logs 'driving-player.log'
$exe = Join-Path $root 'Builds\DrivingSmoke\VectorLab.exe'
Remove-Item -LiteralPath $buildLog,$log -ErrorAction SilentlyContinue
& $UnityEditor -batchmode -nographics -quit -projectPath $root -executeMethod VectorLab.CreateRefinedResearchScene.BuildDrivingPlayerSmoke -logFile $buildLog | Out-Null  # GUI-subsystem exe: pipe so PowerShell waits and sets $LASTEXITCODE
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $buildLog) -or -not (Select-String -LiteralPath $buildLog -SimpleMatch 'VECTOR LAB DRIVING PLAYER BUILD PASS' -Quiet) -or -not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Driving player build failed; see $buildLog" }
$p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList ('-batchmode -nographics -vector-driving-smoke -logFile "' + $log + '"') -PassThru
if (-not $p.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
    throw "Driving player timed out; see $log"
}
if ($p.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $log) -or -not (Select-String -LiteralPath $log -SimpleMatch 'VECTOR LAB DRIVING PLAYER PASS' -Quiet) -or (Select-String -LiteralPath $log -SimpleMatch 'VECTOR LAB DRIVING PLAYER FAIL' -Quiet)) { throw "Driving player smoke failed; see $log" }
Write-Host "VECTOR LAB driving player verification completed; log: $log"
