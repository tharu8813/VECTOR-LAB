param(
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe',
    [ValidateRange(30,600)][int]$StartupTimeoutSeconds = 90
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) { throw "Unity editor not found: $UnityEditor" }
$UnityEditor = (Resolve-Path -LiteralPath $UnityEditor).Path
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$output = Join-Path $root "Builds\SoftbodyDriving\$stamp"
$logs = Join-Path $root 'Logs\Verification'
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$log = Join-Path $logs "driving-release-$stamp.log"
$exe = Join-Path $output 'VectorLab.exe'
$prior = $env:VECTOR_LAB_DRIVING_BUILD_DIR
try {
    $env:VECTOR_LAB_DRIVING_BUILD_DIR = $output
    & $UnityEditor -batchmode -nographics -quit -buildTarget Win64 -projectPath $root -executeMethod VectorLab.CreateRefinedResearchScene.BuildDrivingWindows -logFile $log | Out-Null  # GUI-subsystem exe: pipe so PowerShell waits and sets $LASTEXITCODE
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $log) -or
        -not (Select-String -LiteralPath $log -SimpleMatch 'VECTOR LAB DRIVING RELEASE BUILD PASS' -Quiet)) {
        throw "Driving release build failed; see $log"
    }
} finally {
    $env:VECTOR_LAB_DRIVING_BUILD_DIR = $prior
}
foreach ($file in @($exe,(Join-Path $output 'UnityPlayer.dll'))) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Incomplete build: $file" }
}
if (-not (Test-Path -LiteralPath (Join-Path $output 'VectorLab_Data') -PathType Container)) { throw 'Missing VectorLab_Data directory' }
# Only remove Unity's known non-distributable diagnostic folders from the fresh build.
foreach ($name in @('VectorLab_BackUpThisFolder_ButDontShipItWithYourGame','VectorLab_BurstDebugInformation_DoNotShip')) {
    $folder = Join-Path $output $name
    if (Test-Path -LiteralPath $folder -PathType Container) { Remove-Item -LiteralPath $folder -Recurse -Force }
}
@'
VECTOR LAB - Softbody Driving Alpha (Windows x64)
Extract the entire archive before launching VectorLab.exe.
Keep UnityPlayer.dll, VectorLab_Data and all other packaged files together.
WASD / arrow keys: drive
Space: brake
1-5: select test track (resets vehicle)
R: reset
P: pause / resume (focus loss pauses)
C: camera
M: sound
B: beams
F3: diagnostics
F9: save local diagnostic report
H: HUD
Esc: quit
Experimental low-speed softbody simulation. Actual play quality and stability need verification.
'@ | Set-Content -LiteralPath (Join-Path $output 'START-HERE.txt') -Encoding UTF8
$zip = Join-Path (Split-Path -Parent $output) "VectorLab-DrivingAlpha-Windows-x64-$stamp.zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($output,$zip,[System.IO.Compression.CompressionLevel]::Optimal,$false)
$archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entries = @($archive.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
    if ($entries -notcontains 'VectorLab.exe' -or $entries -notcontains 'UnityPlayer.dll' -or
        @($entries | Where-Object { $_ -like 'VectorLab_Data/*' }).Count -eq 0) {
        throw "Incomplete archive: $zip"
    }
} finally {
    $archive.Dispose()
}
# Launch the extracted release, never the development smoke player or source output.
$probe = Join-Path $root "Builds\SoftbodyDriving\_verify-$stamp"
$startupLog = Join-Path $logs "driving-release-startup-$stamp.log"
try {
    [System.IO.Compression.ZipFile]::ExtractToDirectory($zip,$probe)
    $probeExe = Join-Path $probe 'VectorLab.exe'
    $process = Start-Process -FilePath $probeExe -WorkingDirectory $probe -ArgumentList ('-batchmode -nographics -vector-driving-startup-check -logFile "' + $startupLog + '"') -PassThru
    if (-not $process.WaitForExit($StartupTimeoutSeconds * 1000)) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        throw "Packaged driving startup timed out; see $startupLog"
    }
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $startupLog -PathType Leaf) -or
        -not (Select-String -LiteralPath $startupLog -SimpleMatch 'VECTOR LAB DRIVING RELEASE STARTUP PASS' -Quiet) -or
        (Select-String -LiteralPath $startupLog -SimpleMatch 'VECTOR LAB DRIVING RELEASE STARTUP FAIL' -Quiet)) {
        throw "Packaged driving startup failed; see $startupLog"
    }
} catch {
    # Do not leave a failed ZIP looking like a verified distributable.
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
    throw
} finally {
    if (Test-Path -LiteralPath $probe) { Remove-Item -LiteralPath $probe -Recurse -Force }
}
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $(Split-Path -Leaf $zip)" | Set-Content -LiteralPath "$zip.sha256" -Encoding ASCII
Write-Host "VECTOR LAB DRIVING RELEASE PACKAGE PASS"
Write-Host "Executable: $exe"
Write-Host "Archive: $zip"
Write-Host "SHA256: $hash"
Write-Host "Build log: $log"
Write-Host "Startup log: $startupLog"
