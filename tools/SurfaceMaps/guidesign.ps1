param([string]$Out)
Add-Type -AssemblyName System.Drawing
$b=New-Object Drawing.Bitmap 2048,1024;$g=[Drawing.Graphics]::FromImage($b);$g.SmoothingMode='AntiAlias';$g.TextRenderingHint='AntiAlias'
$green=[Drawing.Color]::FromArgb(12,107,70);$w=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(242,242,240));$g.Clear($green)
$big=New-Object Drawing.Font 'Malgun Gothic',72,([Drawing.FontStyle]::Bold),([Drawing.GraphicsUnit]::Pixel);$small=New-Object Drawing.Font 'Malgun Gothic',36,([Drawing.FontStyle]::Regular),([Drawing.GraphicsUnit]::Pixel)
$f=New-Object Drawing.StringFormat;$f.Alignment='Center';$f.LineAlignment='Center'
function Two($t,$x,$y){$p=$t.Split('|');$g.DrawString($p[0],$big,$w,[single]$x,[single]($y-24),$f);$g.DrawString($p[1],$small,$w,[single]$x,[single]($y+38),$f)}
# 0 to the east, 1 north, 2 west, 3 south: straight on, left, right
$E=(-join[char[]](0xC11C,0xC728,0xACF5,0xC6D0))+'|Seoyul Park';$N=(-join[char[]](0xD55C,0xC0B0,0xD0C0,0xC6CC))+'|Hansan Tower';$Wt=(-join[char[]](0xC740,0xD558,0xB3D9))+'|Eunha-dong';$S=(-join[char[]](0xC21C,0xD658,0xB85C))+'|Ring Road'
$all=@(@($E,$N,$S),@($N,$Wt,$E),@($Wt,$S,$N),@($S,$E,$Wt))
for($k=0;$k -lt 4;$k++){
 # The lower row of the picture is at the top of the bitmap's end: v counts from below.
 $x=($k%2)*1024;$y=512-[math]::Floor($k/2)*512
 $pen=New-Object Drawing.Pen $w.Color,12;$g.DrawRectangle($pen,$x+18,$y+18,988,476)
 $cx=$x+512
 $g.FillRectangle($w,$cx-19,$y+235,38,225);$g.FillPolygon($w,[Drawing.Point[]]@((New-Object Drawing.Point $cx,($y+168)),(New-Object Drawing.Point ($cx-54),($y+248)),(New-Object Drawing.Point ($cx+54),($y+248))))
 $g.FillRectangle($w,$cx-150,$y+330,300,36)
 foreach($e in -1,1){$g.FillPolygon($w,[Drawing.Point[]]@((New-Object Drawing.Point ($cx+$e*215),($y+348)),(New-Object Drawing.Point ($cx+$e*140),($y+298)),(New-Object Drawing.Point ($cx+$e*140),($y+398))))}
 Two $all[$k][0] $cx ($y+100);Two $all[$k][1] ($x+190) ($y+(200)) ;Two $all[$k][2] ($x+834) ($y+200)}
$b.Save($Out,'Png')
