# Packs a build that scripts/verify-spatial-player.ps1 has made into a ZIP for players,
# then starts the game from the unpacked ZIP.
param(
    [Parameter(Mandatory=$true)][string]$Build,
    [Parameter(Mandatory=$true)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$Channel = 'alpha',
    [ValidateRange(30,600)][int]$StartupTimeoutSeconds = 300
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Build = (Resolve-Path -LiteralPath $Build).Path
foreach ($file in 'VectorLab.exe','UnityPlayer.dll','VectorLab_Data') {
    if (-not (Test-Path -LiteralPath (Join-Path $Build $file))) { throw "Incomplete build: $file" }
}
$name = "VectorLab-$Version-$Channel-windows-x64"
$folder = Join-Path $root 'Builds\Release'
$stage = Join-Path $folder ("$name-" + [Guid]::NewGuid().ToString('N').Substring(0,8))
$zip = Join-Path $folder "$name.zip"
if (Test-Path -LiteralPath $zip) { throw "Already packed: $zip" }
New-Item -ItemType Directory -Force -Path (Join-Path $stage $name) | Out-Null
# Unity's debugging folders are not for players.
Get-ChildItem -LiteralPath $Build | Where-Object { $_.Name -notmatch 'DoNotShip|ButDontShipItWithYourGame' } |
    Copy-Item -Destination (Join-Path $stage $name) -Recurse
Copy-Item -LiteralPath (Join-Path $root 'docs\release-readme.txt') -Destination (Join-Path $stage "$name\README.txt")
# The licences of the models have to travel with every release (docs/assets.md).
foreach ($license in 'Cars\Gourami-license.txt','City\Fleet-license.txt','City\Rocketbox-license.txt') {
    Copy-Item -LiteralPath (Join-Path $root "Assets\VectorLab\Game\$license") -Destination (Join-Path $stage $name)
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $stage $name),$zip,[System.IO.Compression.CompressionLevel]::Optimal,$true)
$probe = Join-Path $stage 'unpacked'
[System.IO.Compression.ZipFile]::ExtractToDirectory($zip,$probe)
$log = Join-Path $stage 'startup.log'
$process = Start-Process -FilePath (Join-Path $probe "$name\VectorLab.exe") -PassThru -ArgumentList ('-batchmode -nographics -vector-spatial-full-check -logFile "' + $log + '"')
if (-not $process.WaitForExit($StartupTimeoutSeconds * 1000)) { Stop-Process -Id $process.Id -Force; throw "Startup timed out; see $log" }
if ($process.ExitCode -ne 0 -or -not (Select-String -LiteralPath $log -SimpleMatch 'VECTOR LAB SPATIAL FULL PASS' -Quiet)) { throw "Startup failed; see $log" }
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $name.zip" | Set-Content -LiteralPath "$zip.sha256" -Encoding ASCII
Write-Host 'VECTOR LAB RELEASE PACKAGE PASS'
Write-Host "Archive: $zip ($([Math]::Round((Get-Item -LiteralPath $zip).Length / 1MB)) MB)"
Write-Host "Unpacked: $(Join-Path $probe $name)"
Write-Host "SHA256: $hash"
