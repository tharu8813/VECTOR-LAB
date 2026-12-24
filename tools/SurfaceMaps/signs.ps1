# Shop signs of the town, all names made up: powershell -File signs.ps1 <folder>
# Sign.png holds 2 by 16 boards from the bottom up, Banner.png 8 by 2 upright ones.
param([Parameter(Mandatory=$true)][string]$Folder)
Add-Type -AssemblyName System.Drawing
$here=Split-Path -Parent $MyInvocation.MyCommand.Path
$lists=Get-Content (Join-Path $here 'signs.txt') -Encoding UTF8
function Read-Colour($hex){[System.Drawing.ColorTranslator]::FromHtml('#'+$hex)}
function New-Sheet($w,$h){$b=New-Object System.Drawing.Bitmap $w,$h;$g=[System.Drawing.Graphics]::FromImage($b);$g.SmoothingMode='AntiAlias';$g.TextRenderingHint='AntiAlias';,@($b,$g)}
# Fits the text into a box whatever its length.
function Add-Text($g,$text,$font,$style,$brush,[float]$x,[float]$y,[float]$w,[float]$h)
{
    $path=New-Object System.Drawing.Drawing2D.GraphicsPath
    $family=New-Object System.Drawing.FontFamily $font
    $path.AddString($text,$family,[int]$style,100,(New-Object System.Drawing.PointF 0,0),[System.Drawing.StringFormat]::GenericTypographic)
    $r=$path.GetBounds();$k=[Math]::Min($w/$r.Width,$h/$r.Height);$m=New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate($x+($w-$r.Width*$k)/2,$y+($h-$r.Height*$k)/2);$m.Scale($k,$k);$m.Translate(-$r.X,-$r.Y);$path.Transform($m);$g.FillPath($brush,$path);$path.Dispose()
}
$s=New-Sheet 2048 2048;$b=New-Sheet 1024 1024;$n=0;$k=0
foreach($line in $lists)
{
    $p=$line.Split('|');if($p.Count -lt 5){continue}
    $back=New-Object System.Drawing.SolidBrush (Read-Colour $p[1]);$ink=New-Object System.Drawing.SolidBrush (Read-Colour $p[2]);$extra=New-Object System.Drawing.SolidBrush (Read-Colour $p[3])
    if($p[0] -eq 'S')
    {
        $x=1024*($n%2);$y=2048-128*([Math]::Floor($n/2)+1);$g=$s[1]
        $g.FillRectangle($back,$x,$y,1024,128);$g.FillRectangle($extra,$x,$y+118,1024,10)
        $g.FillEllipse($extra,$x+34,$y+22,76,76);Add-Text $g $p[4].Substring(0,1) 'Malgun Gothic' 1 $back ($x+50) ($y+38) 44 44
        Add-Text $g $p[4] 'Malgun Gothic' 1 $ink ($x+140) ($y+20) 560 78
        Add-Text $g $p[5] 'Malgun Gothic' 0 $ink ($x+740) ($y+46) 250 32
        $n++
    }
    else
    {
        $x=128*($k%8);$y=1024-512*([Math]::Floor($k/8)+1);$g=$b[1];$g.FillRectangle($back,$x,$y,128,512);$g.FillRectangle($extra,$x,$y,128,14);$g.FillRectangle($extra,$x,$y+498,128,14)
        $count=$p[4].Length;$step=460/$count;for($i=0;$i -lt $count;$i++){Add-Text $g $p[4].Substring($i,1) 'Malgun Gothic' 1 $ink ($x+18) ($y+28+$step*$i+$step*.06) 92 ([Math]::Min(92,$step*.86))}
        $k++
    }
}
$s[0].Save((Join-Path $Folder 'Sign.png'));$b[0].Save((Join-Path $Folder 'Banner.png'));Write-Output "$n signs, $k banners"
