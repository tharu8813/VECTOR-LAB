# Number plates and the raised writing of the tyres, all made up: powershell -File pictures.ps1 <Cars/Resources folder>
# Plates of the country start at 01 or 100: 017 is never given out. Both are stored upside down, as the model wants them.
param([Parameter(Mandatory=$true)][string]$Folder)
Add-Type -AssemblyName System.Drawing
function Brush($hex){New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#'+$hex))}
function Text($g,$text,$font,$style,$brush,[float]$x,[float]$y,[float]$w,[float]$h,[bool]$fill=$true)
{
    $path=New-Object System.Drawing.Drawing2D.GraphicsPath;$family=New-Object System.Drawing.FontFamily $font
    $path.AddString($text,$family,[int]$style,100,(New-Object System.Drawing.PointF 0,0),[System.Drawing.StringFormat]::GenericTypographic)
    $r=$path.GetBounds();$kx=$w/$r.Width;$ky=$h/$r.Height;if(-not $fill){$kx=$ky=[Math]::Min($kx,$ky)}
    $m=New-Object System.Drawing.Drawing2D.Matrix;$m.Translate($x+($w-$r.Width*$kx)/2,$y+($h-$r.Height*$ky)/2);$m.Scale($kx,$ky);$m.Translate(-$r.X,-$r.Y);$path.Transform($m);$g.FillPath($brush,$path);$path.Dispose()
}
$b=New-Object System.Drawing.Bitmap 2048,512;$g=[System.Drawing.Graphics]::FromImage($b);$g.SmoothingMode='AntiAlias'
$g.Clear([System.Drawing.ColorTranslator]::FromHtml('#EEEFEC'));$edge=New-Object System.Drawing.Pen ([System.Drawing.ColorTranslator]::FromHtml('#1B1C1E')),12;$g.DrawRectangle($edge,16,16,2016,480)
$g.FillRectangle((Brush '1F4E9E'),34,34,176,444);Text $g 'KOR' 'Malgun Gothic' 1 (Brush 'F4F5F3') 62 372 120 52
$g.FillEllipse((Brush 'C9D6EA'),72,130,100,100)
$ink=Brush '15161A';$x=290;foreach($c in '0','1','7'){$w=if($c -eq '1'){104}else{172};Text $g $c 'Malgun Gothic' 1 $ink $x 92 $w 328;$x+=$w+28}
Text $g ([string][char]0xAC00) 'Malgun Gothic' 1 $ink ($x+18) 124 200 272;$x+=262
foreach($c in '2','0','2','6'){Text $g $c 'Malgun Gothic' 1 $ink $x 92 172 328;$x+=202}
$b.RotateFlip('RotateNoneFlipY');$b.Save((Join-Path $Folder 'Gourami.PlateFront.png'));$b.Save((Join-Path $Folder 'Gourami.PlateRear.png'));$g.Dispose();$b.Dispose()
# Height of the outer side of a tyre, unrolled: half a turn wide, 7 cm from the rim (below) to the tread.
$b=New-Object System.Drawing.Bitmap 4096,256;$g=[System.Drawing.Graphics]::FromImage($b);$g.SmoothingMode='AntiAlias';$g.Clear([System.Drawing.Color]::FromArgb(110,110,110))
function Band([int]$grey,[float]$y,[float]$h){$g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb($grey,$grey,$grey))),0,$y,4096,$h)}
Band 150 30 5;Band 80 35 3;for($i=0;$i -lt 512;$i++){$g.FillRectangle((Brush '8E8E8E'),$i*8,6,4,22)}
Band 150 206 5;Band 80 211 3;Band 145 228 6;for($i=0;$i -lt 1024;$i++){$g.FillRectangle((Brush '848484'),$i*4,216,2,10)}
$up=Brush 'D8D8D8';$low=Brush 'B8B8B8'
Text $g 'VECTOR' 'Arial' 3 $up 300 66 980 112;Text $g 'GT-S2' 'Arial' 3 $up 1400 82 420 80
Text $g '245/45 R19  102Y  XL' 'Arial' 1 $low 2260 92 820 54;Text $g 'RADIAL TUBELESS' 'Arial' 0 $low 3240 60 520 34;Text $g 'MAX LOAD 850 KG   MAX PRESS 340 KPA' 'Arial' 0 $low 3180 128 700 24
$g.FillPolygon($low,[System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 1960,150),(New-Object System.Drawing.PointF 2040,150),(New-Object System.Drawing.PointF 2000,90)))
$b.Save((Join-Path $Folder 'Tyre.Side.png'));$g.Dispose();$b.Dispose()
