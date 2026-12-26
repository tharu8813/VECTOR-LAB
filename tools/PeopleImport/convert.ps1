# PNG to JPG for pictures without alpha: convert.ps1 <in> <out>
param([string]$From,[string]$To)
Add-Type -AssemblyName System.Drawing
$codec=[System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders()|Where-Object {$_.MimeType -eq 'image/jpeg'}
Get-ChildItem $From -Filter *.png|ForEach-Object {
    if($_.BaseName -like '*opacity*'){Copy-Item $_.FullName $To;return}
    $i=[System.Drawing.Image]::FromFile($_.FullName);$p=New-Object System.Drawing.Imaging.EncoderParameters 1
    $q=88;if($_.BaseName -like '*normal'){$q=93}
    $p.Param[0]=New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality),([long]$q)
    $i.Save((Join-Path $To ($_.BaseName+'.jpg')),$codec,$p);$i.Dispose()
}
