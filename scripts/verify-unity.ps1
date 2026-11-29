param(
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe',
    [switch]$BuildImpact,
    [switch]$StrictResearch,
    [switch]$ProfileResearch,
    [switch]$ResearchScene,
    [switch]$ResearchPlayer
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) { throw "Unity editor not found: $UnityEditor" }
$logs = Join-Path $root 'Logs\Verification'
New-Item -ItemType Directory -Force -Path $logs | Out-Null
function Invoke-EditorCheck([string]$Method, [string]$LogName, [string]$Marker) {
    $log = Join-Path $logs $LogName
    Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
    & $UnityEditor -batchmode -nographics -quit -projectPath $root -executeMethod $Method -logFile $log | Out-Null  # GUI-subsystem exe: pipe so PowerShell waits and sets $LASTEXITCODE
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $log)) { throw "$Method failed; see $log" }
    if ($Marker -and -not (Select-String -LiteralPath $log -SimpleMatch $Marker -Quiet)) { throw "Missing pass marker in $log" }
}
Invoke-EditorCheck 'VectorLab.NodeBeamChecks.Run' 'node-beam.log' 'VECTOR LAB NODE BEAM PASS'
if ($StrictResearch) {
    Invoke-EditorCheck 'VectorLab.LongitudinalPowertrainChecks.RunStrict' 'longitudinal-strict.log' 'VECTOR LAB LONGITUDINAL ENERGY GATE PASS'
}
if ($ProfileResearch) {
    $profileCsv = Join-Path $root 'Logs\RefinedOperatingPoint\operating-point.csv'
    Remove-Item -LiteralPath $profileCsv -ErrorAction SilentlyContinue
    Invoke-EditorCheck 'VectorLab.RefinedOperatingPointChecks.Run' 'refined-operating-point.log' 'VECTOR LAB OPERATING POINT PASS | UnityEditor-'
    if (-not (Test-Path -LiteralPath $profileCsv -PathType Leaf)) { throw "Missing operating point CSV: $profileCsv" }
    $rows = @(Import-Csv -LiteralPath $profileCsv)
    if ($rows.Count -ne 36 -or @($rows | Where-Object { $_.environment -notlike 'UnityEditor-*' }).Count -ne 0) { throw "Invalid operating point CSV: $profileCsv" }
    Write-Host "Research profile: $profileCsv (timing budget is diagnostic)"
    $skinCsv = Join-Path $root 'Logs\ResearchHarness\refined-skin-workload.csv'
    Remove-Item -LiteralPath $skinCsv -ErrorAction SilentlyContinue
    Invoke-EditorCheck 'VectorLab.RefinedSkinWorkloadChecks.Run' 'refined-skin-workload.log' 'VECTOR LAB SKIN WORKLOAD PASS | UnityEditor-'
    if (-not (Test-Path -LiteralPath $skinCsv -PathType Leaf)) { throw "Missing skin workload CSV: $skinCsv" }
    $skinRows = @(Import-Csv -LiteralPath $skinCsv)
    if ($skinRows.Count -ne 14 -or @($skinRows | Where-Object { $_.environment -notlike 'UnityEditor-*' }).Count -ne 0) { throw "Invalid skin workload CSV: $skinCsv" }
    Write-Host "Skin profile: $skinCsv (CPU geometry only)"
}
if ($ResearchScene) {
    Invoke-EditorCheck 'VectorLab.CreateRefinedResearchScene.RunSceneSmoke' 'research-scene.log' 'VECTOR LAB RESEARCH SCENE SMOKE PASS'
}
if ($ResearchPlayer) {
    Invoke-EditorCheck 'VectorLab.CreateRefinedResearchScene.BuildResearchPlayerSmoke' 'research-player-build.log' 'VECTOR LAB RESEARCH PLAYER BUILD PASS'
    $exe = Join-Path $root 'Builds\ResearchSmoke\VectorLab.exe'
    $log = Join-Path $logs 'research-player.log'
    Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
    $p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList ('-batchmode -nographics -vector-research-smoke -logFile "' + $log + '"') -PassThru
    if (-not $p.WaitForExit(180000)) {
        Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
        throw "Research player timed out; see $log"
    }
    if ($p.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $log) -or
        -not (Select-String -LiteralPath $log -SimpleMatch 'VECTOR LAB RESEARCH PLAYER PASS' -Quiet) -or
        (Select-String -LiteralPath $log -SimpleMatch 'VECTOR LAB RESEARCH PLAYER FAIL' -Quiet)) { throw "Research player smoke failed; see $log" }
}
Invoke-EditorCheck 'VectorLab.DrivingChecks.Run' 'driving.log' 'VECTOR LAB PASS'
if ($BuildImpact) {
    Invoke-EditorCheck 'VectorLab.CreateProvingGround.BuildImpactChecks' 'impact-build.log' ''
    $exe = Join-Path $root 'Builds\ImpactChecks\VectorLab.exe'
    $log = Join-Path $logs 'impact-player.log'
    Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
    $p = Start-Process -FilePath $exe -ArgumentList ('-batchmode -nographics -vector-impact-checks -logFile "' + $log + '"') -Wait -PassThru
    if ($p.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $log) -or -not (Select-String -LiteralPath $log -SimpleMatch 'VECTOR LAB IMPACT PASS' -Quiet)) { throw "Impact checks failed; see $log" }
}
Write-Host "VECTOR LAB verification completed; logs: $logs"
