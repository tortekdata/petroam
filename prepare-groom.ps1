param([Parameter(Mandatory=$true)][string]$Source)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -Path "$PSScriptRoot\AtlasBounds.dll"
$sourceImage=[System.Drawing.Bitmap]::new($Source)
$atlas=[System.Drawing.Bitmap]::new(1536,416,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[System.Drawing.Graphics]::FromImage($atlas)
try {
 $boxes=@([AtlasBounds]::Find($sourceImage) | Sort-Object { $_.Y+$_.Height/2 })
 if($boxes.Count -ne 8){throw "Expected eight connected grooming pairs, found $($boxes.Count)"}
 $scale=[Math]::Min(364/($boxes.Width | Measure-Object -Maximum).Maximum,184/($boxes.Height | Measure-Object -Maximum).Maximum)
 $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
 for($row=0;$row -lt 2;$row++) {
  $rowBoxes=@($boxes[($row*4)..($row*4+3)] | Sort-Object X)
  $floor=($rowBoxes.Bottom | Measure-Object -Maximum).Maximum
  for($col=0;$col -lt 4;$col++) {
   $box=$rowBoxes[$col];$w=[single]($box.Width*$scale);$h=[single]($box.Height*$scale)
   $dest=[System.Drawing.RectangleF]::new([single]($col*384+(384-$w)/2),[single]($row*208+196+($box.Bottom-$floor)*$scale-$h),$w,$h)
   $src=[System.Drawing.RectangleF]::new($box.X,$box.Y,$box.Width,$box.Height)
   $g.DrawImage($sourceImage,$dest,$src,[System.Drawing.GraphicsUnit]::Pixel)
  }
 }
 $atlas.Save("$PSScriptRoot/assets/grooming.png",[System.Drawing.Imaging.ImageFormat]::Png)
 Write-Output 'PASS: eight complete grooming pairs, two directions, 384x208 cells.'
}finally{$g.Dispose();$atlas.Dispose();$sourceImage.Dispose()}
