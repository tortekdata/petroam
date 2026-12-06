param([Parameter(Mandatory=$true)][string]$Source)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -Path "$PSScriptRoot\AtlasBounds.dll"
$sourceImage=[System.Drawing.Bitmap]::new($Source)
try {
 $boxes=@([AtlasBounds]::Find($sourceImage) | Sort-Object { $_.Y+$_.Height/2 })
 if($boxes.Count -ne 16){throw "Expected 16 complete self-grooming poses, found $($boxes.Count)"}
 $scale=[Math]::Min(172/($boxes.Width | Measure-Object -Maximum).Maximum,180/($boxes.Height | Measure-Object -Maximum).Maximum)
 for($cat=0;$cat -lt 2;$cat++) {
  $name=@('nero','balder')[$cat]
  $old=[System.Drawing.Bitmap]::new("$PSScriptRoot/assets/$name.png")
  $atlas=[System.Drawing.Bitmap]::new(1536,3328,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g=[System.Drawing.Graphics]::FromImage($atlas)
  try {
   $g.DrawImage($old,[System.Drawing.Rectangle]::new(0,0,1536,2912),[System.Drawing.Rectangle]::new(0,0,1536,2912),[System.Drawing.GraphicsUnit]::Pixel)
   $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   for($row=0;$row -lt 2;$row++) {
    $offset=($cat*2+$row)*4
    $rowBoxes=@($boxes[$offset..($offset+3)] | Sort-Object X)
    $floor=($rowBoxes.Bottom | Measure-Object -Maximum).Maximum
    for($col=0;$col -lt 4;$col++) {
     $box=$rowBoxes[$col];$width=[single]($box.Width*$scale);$height=[single]($box.Height*$scale)
     $dest=[System.Drawing.RectangleF]::new([single]($col*192+(192-$width)/2),[single](($row+14)*208+196+($box.Bottom-$floor)*$scale-$height),$width,$height)
     $src=[System.Drawing.RectangleF]::new($box.X,$box.Y,$box.Width,$box.Height)
     if($dest.Top -lt ($row+14)*208+4 -or $dest.Bottom -gt ($row+15)*208-3){throw 'Clipped grooming pose'}
     $g.DrawImage($sourceImage,$dest,$src,[System.Drawing.GraphicsUnit]::Pixel)
    }
   }
   $old.Dispose()
   $atlas.Save("$PSScriptRoot/assets/$name.png",[System.Drawing.Imaging.ImageFormat]::Png)
  }finally{$g.Dispose();$atlas.Dispose();$old.Dispose()}
 }
 Write-Output 'PASS: 16 complete self-grooming poses appended; both atlases now have 16 rows.'
}finally{$sourceImage.Dispose()}
