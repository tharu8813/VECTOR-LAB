# One picture to a file of plain bytes: width, height, then blue, green, red, alpha from the top.
param([string]$in,[string]$out)
Add-Type -AssemblyName System.Drawing
$m=New-Object Drawing.Bitmap $in;$w=$m.Width;$h=$m.Height
$b=$m.Clone((New-Object Drawing.Rectangle 0,0,$w,$h),[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$d=$b.LockBits((New-Object Drawing.Rectangle 0,0,$w,$h),'ReadOnly','Format32bppArgb');$p=New-Object byte[] ($w*$h*4)
[Runtime.InteropServices.Marshal]::Copy($d.Scan0,$p,0,$p.Length);$b.UnlockBits($d)
$f=[IO.File]::Create($out);$f.Write([BitConverter]::GetBytes([int]$w),0,4);$f.Write([BitConverter]::GetBytes([int]$h),0,4);$f.Write($p,0,$p.Length);$f.Close();Write-Output "$in $w $h"
