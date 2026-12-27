# Road signs of the town, all names made up: powershell -File roadsigns.ps1 <folder>
# RoadSign.png: two rows of four small signs above, two by two boards that show the way below.
param([Parameter(Mandatory=$true)][string]$Folder)
Add-Type -AssemblyName System.Drawing
$b=New-Object System.Drawing.Bitmap 2048,2048;$g=[System.Drawing.Graphics]::FromImage($b);$g.SmoothingMode='AntiAlias'
function Brush($hex){New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#'+$hex))}
function Pt([float]$x,[float]$y){New-Object System.Drawing.PointF $x,$y}
$white=Brush 'F2F3F1';$black=Brush '17181A';$red=Brush 'C4161C';$blue=Brush '0F4FA8';$yellow=Brush 'F6C21C';$green=Brush '0B6B46'
function Add-Text($text,$style,$brush,[float]$x,[float]$y,[float]$w,[float]$h)
{
    $path=New-Object System.Drawing.Drawing2D.GraphicsPath;$family=New-Object System.Drawing.FontFamily 'Malgun Gothic'
    $path.AddString($text,$family,[int]$style,100,(Pt 0 0),[System.Drawing.StringFormat]::GenericTypographic)
    $r=$path.GetBounds();$k=[Math]::Min($w/$r.Width,$h/$r.Height);$m=New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate($x+($w-$r.Width*$k)/2,$y+($h-$r.Height*$k)/2);$m.Scale($k,$k);$m.Translate(-$r.X,-$r.Y);$path.Transform($m);$g.FillPath($brush,$path);$path.Dispose()
}
function Disc($brush,[float]$cx,[float]$cy,[float]$r){$g.FillEllipse($brush,$cx-$r,$cy-$r,2*$r,2*$r)}
# Corners of a triangle inside the circle of a cell; way is 1 upright, -1 on its head.
function Triangle($brush,[float]$cx,[float]$cy,[float]$r,[int]$way)
{$p=foreach($k in 0..2){$t=[Math]::PI*(.5+2*$k/3);Pt ($cx+$r*[Math]::Cos($t)) ($cy-$way*$r*[Math]::Sin($t))};$g.FillPolygon($brush,[System.Drawing.PointF[]]$p)}
# Speed limits.
$k=0;foreach($n in '30','50','70')
{$cx=512*$k+256;$g.FillRectangle($red,512*$k,512,512,512);Disc $white $cx 768 200;Add-Text $n 1 $black ($cx-135) 665 270 206;$k++}
# No parking.
$g.FillRectangle($red,1536,512,512,512);Disc $blue 1792 768 200;$pen=New-Object System.Drawing.Pen $red,52;$g.DrawLine($pen,(Pt 1650 626),(Pt 1934 910))
# Children.
$g.FillRectangle($red,0,0,512,512);Triangle $yellow 256 256 188 1
foreach($f in @(214,232,1.0),@(296,252,.86))
{
    $x=$f[0];$y=$f[1];$s=$f[2];Disc $black $x ($y-18*$s) (15*$s);$p=New-Object System.Drawing.Pen $black,(15*$s);$p.StartCap='Round';$p.EndCap='Round'
    foreach($l in @(0,8,-2,48),@(-2,48,-22,88),@(-2,48,20,86),@(0,14,-24,40),@(0,14,24,34)){$g.DrawLine($p,(Pt ($x+$l[0]*$s) ($y+$l[1]*$s)),(Pt ($x+$l[2]*$s) ($y+$l[3]*$s)))}
}
# Give way.
$g.FillRectangle($red,512,0,512,512);Triangle $white 768 256 188 -1;Add-Text '양보' 1 $black 690 170 156 76
# Bends to the right and to the left.
foreach($c in @(1024,1),@(1536,-1))
{
    $g.FillRectangle($yellow,$c[0],0,512,512);$cx=$c[0]+256;$w=$c[1]
    $g.FillPolygon($black,[System.Drawing.PointF[]]@((Pt ($cx-110*$w) 60),(Pt ($cx+10*$w) 60),(Pt ($cx+130*$w) 256),(Pt ($cx+10*$w) 452),(Pt ($cx-110*$w) 452),(Pt ($cx+10*$w) 256)))
}
# Boards that show the way: the town to the left, then to the right.
$boards=@(@('서율 도심','Downtown Seoyul',-1),@('은하동','Eunha-dong',-1),@('서율 도심','Downtown Seoyul',1),@('은하동','Eunha-dong',1))
for($i=0;$i -lt 4;$i++)
{
    $x=1024*($i%2);$y=2048-512*([Math]::Floor($i/2)+1);$n=$boards[$i];$w=$n[2]
    $g.FillRectangle($green,$x,$y,1024,512);$pen=New-Object System.Drawing.Pen $white,12;$g.DrawRectangle($pen,$x+16,$y+16,992,480)
    # Ahead along the ring, and off to the side.
    $mx=$x+512-$w*250;$thick=New-Object System.Drawing.Pen $white,38;$g.DrawLine($thick,(Pt $mx ($y+452)),(Pt $mx ($y+130)));$g.FillPolygon($white,[System.Drawing.PointF[]]@((Pt ($mx-52) ($y+140)),(Pt $mx ($y+58)),(Pt ($mx+52) ($y+140))))
    $e=$mx+$w*120;$g.DrawLine($thick,(Pt $mx ($y+340)),(Pt $e ($y+340)));$g.FillPolygon($white,[System.Drawing.PointF[]]@((Pt $e ($y+288)),(Pt ($e+$w*82) ($y+340)),(Pt $e ($y+392))))
    $tx=if($w -gt 0){$x+490}else{$x+44}
    Add-Text $n[0] 1 $white $tx ($y+270) 440 116;Add-Text $n[1] 0 $white $tx ($y+404) 440 54
    $ux=if($w -gt 0){$x+360}else{$x+190};Add-Text '외곽순환로' 1 $white $ux ($y+62) 470 92;Add-Text 'Ring Road' 0 $white $ux ($y+172) 470 44
}
$b.Save((Join-Path $Folder 'RoadSign.png'));Write-Output 'RoadSign'
