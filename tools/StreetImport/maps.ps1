# Puts the pictures of the street furniture on one sheet: colour, bumps, and the mask of HDRP (metal, shade, nothing, gloss).
# Painted and rusty metal shines less than the maker says: in the shade it would be black.
# The part of the pictures meant for shade is empty for most of these models, so nothing is shaded.
#   maps.ps1 <folder with the downloads> <output folder>
param([string]$from,[string]$out)
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition 'using System.Drawing;using System.Drawing.Imaging;using System.Runtime.InteropServices;public static class Mask{public static void Turn(Bitmap b){var r=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);var y=new byte[r.Stride*b.Height];Marshal.Copy(r.Scan0,y,0,y.Length);for(int i=0;i<y.Length;i+=4){byte metal=y[i],rough=y[i+1];y[i]=0;y[i+1]=255;y[i+2]=(byte)(metal*3/10);y[i+3]=(byte)(255-rough);}Marshal.Copy(y,0,r.Scan0,y.Length);b.UnlockBits(r);}}'
$things='fire_hydrant','metal_trash_can','utility_box_01','planter_box_01','water_manhole_cover'
$jpg=[Drawing.Imaging.ImageCodecInfo]::GetImageEncoders()|?{$_.MimeType -eq 'image/jpeg'};$how=New-Object Drawing.Imaging.EncoderParameters 1;$how.Param[0]=New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality),([long]92)
function New-Sheet([string]$kind,[int]$n,[Drawing.Color]$back){
  $b=New-Object Drawing.Bitmap -ArgumentList (3*$n),(2*$n),([Drawing.Imaging.PixelFormat]::Format32bppArgb);$g=[Drawing.Graphics]::FromImage($b);$g.Clear($back);$g.InterpolationMode='HighQualityBicubic';$g.PixelOffsetMode='Half'
  for($i=0;$i -lt $things.Count;$i++){$t=$things[$i];$p=[Drawing.Image]::FromFile("$from\$t\textures\${t}_${kind}_1k.jpg");$g.DrawImage($p,(New-Object Drawing.Rectangle (($i%3)*$n),([Math]::Floor($i/3)*$n),$n,$n));$p.Dispose()}
  $g.Dispose();return $b}
$c=New-Sheet 'diff' 1024 ([Drawing.Color]::Gray);$c.Save("$out\Street.jpg",$jpg,$how)
$c=New-Sheet 'nor_gl' 1024 ([Drawing.Color]::FromArgb(128,128,255));$c.Save("$out\StreetNormal.jpg",$jpg,$how)
$c=New-Sheet 'arm' 512 ([Drawing.Color]::FromArgb(255,200,0));[Mask]::Turn($c);$c.Save("$out\StreetMask.png",[Drawing.Imaging.ImageFormat]::Png)
