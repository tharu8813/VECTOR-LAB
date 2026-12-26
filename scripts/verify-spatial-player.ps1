param(
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe',
    [ValidateRange(60,3600)][int]$BuildTimeoutSeconds = 1200,
    [ValidateRange(60,1800)][int]$PlayerTimeoutSeconds = 300,
    [switch]$AxialBenchmarks,
    [switch]$FfbSmoke,
    [ValidateSet('ProjectDefault','Mono','IL2CPP')][string]$Backend = 'ProjectDefault'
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
$evidenceFile = Join-Path $logs "spatial-evidence-$stamp.json"
$evidence = [ordered]@{
    schema = 1
    commit = $null
    requestedBackend = $Backend
    ffbRequested = [bool]$FfbSmoke
    physicalOutputTested = $false
    guiTested = $false
    build = 'NOT_RUN'
    fullDriving = 'NOT_RUN'
    nativeCTest = 'NOT_RUN'
    packagedDll = 'NOT_RUN'
    ffbPlayer = 'NOT_RUN'
    dllSha256 = $null
    result = 'FAIL'
}
function Save-Evidence {
    $evidence | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $evidenceFile -Encoding UTF8
}
try {
    $git = Get-Command git -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($git) {
        $revision = & $git.Source -C $root rev-parse HEAD
        if ($LASTEXITCODE -eq 0) { $evidence.commit = "$revision".Trim() }
    }
    Save-Evidence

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

if ($AxialBenchmarks -and $Backend -eq 'Mono') { throw 'Axial benchmarks require IL2CPP' }
if ($AxialBenchmarks) {
    $node = (Get-Command node -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    $editorLog = Join-Path $logs "spatial-burst-editor-$stamp.log"
    $editorArgs = '-batchmode -nographics -quit -projectPath "' + $root + '" -executeMethod VectorLab.BurstAxialGeometryVerification.Run -logFile "' + $editorLog + '"'
    Invoke-CheckedProcess $UnityEditor $editorArgs $root $BuildTimeoutSeconds $editorLog
    if (-not (Test-Path -LiteralPath $editorLog -PathType Leaf) -or
        -not (Select-String -LiteralPath $editorLog -SimpleMatch 'VECTOR LAB BURST AXIAL GEOMETRY PARITY PASS' -Quiet)) {
        throw "Burst editor verification failed; see $editorLog"
    }
}
$ffbLog = Join-Path $logs "spatial-ffb-$stamp.log"
$ffbDll = $null
if ($FfbSmoke) {
    $nativeBuild = Join-Path $root "Builds\FfbNativeSmoke\$stamp"
    $cmake = (Get-Command cmake -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    $ctest = (Get-Command ctest -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    & $cmake -S (Join-Path $root 'native\ffb-discovery') -B $nativeBuild -A x64
    if ($LASTEXITCODE -ne 0) { throw 'FFB native configure failed' }
    & $cmake --build $nativeBuild --config Release
    if ($LASTEXITCODE -ne 0) { throw 'FFB native build failed' }
    & $ctest --test-dir $nativeBuild -C Release --output-on-failure
    if ($LASTEXITCODE -ne 0) { throw 'FFB native CTest failed' }
    $evidence.nativeCTest = 'PASS'; Save-Evidence
    $ffbDll = Join-Path $nativeBuild 'Release\VectorLabFfbDiscovery.dll'
    if (-not (Test-Path -LiteralPath $ffbDll -PathType Leaf)) { throw "FFB DLL missing: $ffbDll" }
}
$priorFfb = [Environment]::GetEnvironmentVariable('VECTOR_LAB_FFB_SMOKE_DLL','Process')
$prior = [Environment]::GetEnvironmentVariable('VECTOR_LAB_SPATIAL_BUILD_DIR','Process')
$priorBackend = [Environment]::GetEnvironmentVariable('VECTOR_LAB_SCRIPTING_BACKEND','Process')
$priorConfig = [Environment]::GetEnvironmentVariable('VECTOR_LAB_IL2CPP_CONFIG','Process')
try {
    if ($Backend -ne 'ProjectDefault') { $env:VECTOR_LAB_SCRIPTING_BACKEND = $Backend }
    if ($AxialBenchmarks) {
        $env:VECTOR_LAB_SCRIPTING_BACKEND = 'IL2CPP'
        $env:VECTOR_LAB_IL2CPP_CONFIG = 'Release'
    }
    [Environment]::SetEnvironmentVariable('VECTOR_LAB_FFB_SMOKE_DLL',$ffbDll,'Process')
    $env:VECTOR_LAB_SPATIAL_BUILD_DIR = $output
    $argsText = '-batchmode -nographics -quit -buildTarget Win64 -projectPath "' + $root + '" -executeMethod VectorLab.CreateRefinedResearchScene.BuildSpatialDrivingWindows -logFile "' + $buildLog + '"'
    Invoke-CheckedProcess $UnityEditor $argsText $root $BuildTimeoutSeconds $buildLog
} finally {
    [Environment]::SetEnvironmentVariable('VECTOR_LAB_FFB_SMOKE_DLL',$priorFfb,'Process')
    [Environment]::SetEnvironmentVariable('VECTOR_LAB_SPATIAL_BUILD_DIR',$prior,'Process')
    [Environment]::SetEnvironmentVariable('VECTOR_LAB_SCRIPTING_BACKEND',$priorBackend,'Process')
    [Environment]::SetEnvironmentVariable('VECTOR_LAB_IL2CPP_CONFIG',$priorConfig,'Process')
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
$evidence.build = 'PASS'; Save-Evidence
$argsText = '-batchmode -nographics -vector-spatial-full-check -logFile "' + $playerLog + '"'
Invoke-CheckedProcess $exe $argsText $output $PlayerTimeoutSeconds $playerLog
if (-not (Test-Path -LiteralPath $playerLog -PathType Leaf) -or
    -not (Select-String -LiteralPath $playerLog -SimpleMatch 'VECTOR LAB SPATIAL FULL PASS' -Quiet) -or
    -not (Select-String -LiteralPath $playerLog -SimpleMatch 'VECTOR LAB SPATIAL STARTUP PASS' -Quiet) -or
    (Select-String -LiteralPath $playerLog -Pattern 'VECTOR LAB SPATIAL (FULL|STARTUP) FAIL' -Quiet)) {
    throw "Spatial player verification failed; see $playerLog"
}
$evidence.fullDriving = 'PASS'; Save-Evidence
Select-String -LiteralPath $playerLog -SimpleMatch 'VECTOR LAB SPATIAL FULL PASS' | ForEach-Object { Write-Host $_.Line }
if ($FfbSmoke) {
    $plugins = @(Get-ChildItem -LiteralPath (Join-Path $output 'VectorLab_Data') -Recurse -File -Filter 'VectorLabFfbDiscovery.dll')
    if ($plugins.Count -ne 1 -or (Get-FileHash -LiteralPath $plugins[0].FullName -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $ffbDll -Algorithm SHA256).Hash) {
        throw 'Missing, duplicate or mismatched packaged FFB DLL'
    }
    $evidence.packagedDll = 'PASS'
    $evidence.dllSha256 = (Get-FileHash -LiteralPath $ffbDll -Algorithm SHA256).Hash.ToLowerInvariant()
    Save-Evidence
    $ffbArgs = '-batchmode -nographics -vector-spatial-ffb-check -logFile "' + $ffbLog + '"'
    Invoke-CheckedProcess $exe $ffbArgs $output $PlayerTimeoutSeconds $ffbLog
    if (-not (Test-Path -LiteralPath $ffbLog -PathType Leaf) -or
        -not (Select-String -LiteralPath $ffbLog -SimpleMatch 'VECTOR LAB SPATIAL FFB PLAYER PASS' -Quiet) -or
        (Select-String -LiteralPath $ffbLog -Pattern 'VECTOR LAB SPATIAL FFB PLAYER FAIL|DllNotFoundException|EntryPointNotFoundException' -Quiet)) {
        throw "FFB player verification failed; see $ffbLog"
    }
    $evidence.ffbPlayer = 'PASS'; Save-Evidence
    Write-Host "FFB player log: $ffbLog"
}
if ($AxialBenchmarks) {
    $benchmarkDir = Join-Path $logs "spatial-axial-$stamp"
    New-Item -ItemType Directory -Path $benchmarkDir | Out-Null
    foreach ($experiment in @('axial','burst-axial')) {
        $prefix = Join-Path $benchmarkDir $experiment
        $benchmarkLog = "$prefix.log"
        $flag = if ($experiment -eq 'axial') { '-vector-spatial-axial-ab' } else { '-vector-spatial-burst-axial-ab' }
        $benchmarkArgs = '-batchmode -nographics -vector-spatial-benchmark "' + $prefix + '.csv" ' + $flag + ' -logFile "' + $benchmarkLog + '"'
        Invoke-CheckedProcess $exe $benchmarkArgs $output $PlayerTimeoutSeconds $benchmarkLog
        if (-not (Test-Path -LiteralPath $benchmarkLog -PathType Leaf) -or
            -not (Select-String -LiteralPath $benchmarkLog -SimpleMatch 'VECTOR LAB SPATIAL AXIAL PARITY PASS | 960 ticks' -Quiet) -or
            -not (Select-String -LiteralPath $benchmarkLog -SimpleMatch 'VECTOR LAB SPATIAL AXIAL AB COMPLETE' -Quiet) -or
            (Select-String -LiteralPath $benchmarkLog -SimpleMatch 'VECTOR LAB SPATIAL BENCHMARK FAIL' -Quiet)) {
            throw "Axial benchmark verification failed; see $benchmarkLog"
        }
        & $node (Join-Path $root 'scripts/validate-axial-benchmark.mjs') $prefix $experiment
        if ($LASTEXITCODE -ne 0) { throw "Invalid axial benchmark data: $prefix" }
    }
    Write-Host "Axial benchmark reports: $benchmarkDir (budget is diagnostic, not a pass gate)"
}
Write-Host 'VECTOR LAB SPATIAL PLAYER VERIFICATION PASS'
Write-Host "Executable: $exe"
Write-Host "Build log: $buildLog"
Write-Host "Player log: $playerLog"

    $evidence.result = 'PASS'
} finally {
    Save-Evidence
    Write-Host "Verification evidence: $evidenceFile"
}
