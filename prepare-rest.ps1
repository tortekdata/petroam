param([Parameter(Mandatory=$true)][string]$Source)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -Path "$PSScriptRoot\AtlasBounds.dll"
$sourceImage=[System.Drawing.Bitmap]::new($Source)
try {
 $boxes=@([AtlasBounds]::Find($sourceImage) | Sort-Object { $_.Y+$_.Height/2 })
 if($boxes.Count -ne 24){throw "Expected 24 resting poses, found $($boxes.Count)"}
 $scale=[Math]::Min(172/($boxes.Width | Measure-Object -Maximum).Maximum,180/($boxes.Height | Measure-Object -Maximum).Maximum)
 for($cat=0;$cat -lt 2;$cat++) {
  $name=@('nero','balder')[$cat]
  $old=[System.Drawing.Bitmap]::new("$PSScriptRoot/assets/$name.png")
  $atlas=[System.Drawing.Bitmap]::new(1536,2912,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g=[System.Drawing.Graphics]::FromImage($atlas)
  try {
   $g.DrawImageUnscaled($old,0,0)
   $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   for($row=0;$row -lt 3;$row++) {
    $offset=($cat*3+$row)*4
    $rowBoxes=@($boxes[$offset..($offset+3)] | Sort-Object X)
    $floor=($rowBoxes.Bottom | Measure-Object -Maximum).Maximum
    for($col=0;$col -lt 4;$col++) {
     $box=$rowBoxes[$col];$width=[single]($box.Width*$scale);$height=[single]($box.Height*$scale)
     $dest=[System.Drawing.RectangleF]::new([single]($col*192+(192-$width)/2),[single](($row+11)*208+196+($box.Bottom-$floor)*$scale-$height),$width,$height)
     $src=[System.Drawing.RectangleF]::new($box.X,$box.Y,$box.Width,$box.Height)
     if($dest.Top -lt ($row+11)*208+4 -or $dest.Bottom -gt ($row+12)*208-3){throw 'Clipped resting pose'}
     $g.DrawImage($sourceImage,$dest,$src,[System.Drawing.GraphicsUnit]::Pixel)
    }
   }
   $old.Dispose()
   $atlas.Save("$PSScriptRoot/assets/$name.png",[System.Drawing.Imaging.ImageFormat]::Png)
   $icon=[System.Drawing.Bitmap]::new(128,128)
   $ig=[System.Drawing.Graphics]::FromImage($icon)
   try {$crop=if($cat -eq 0){[System.Drawing.Rectangle]::new(48,62,80,80)}else{[System.Drawing.Rectangle]::new(48,30,96,96)};$ig.DrawImage($atlas,[System.Drawing.Rectangle]::new(0,0,128,128),$crop,[System.Drawing.GraphicsUnit]::Pixel);$icon.Save("$PSScriptRoot/assets/tray-$name.png",[System.Drawing.Imaging.ImageFormat]::Png)}finally{$ig.Dispose();$icon.Dispose()}
  }finally{$g.Dispose();$atlas.Dispose();$old.Dispose()}
 }
 Write-Output 'PASS: 24 complete rest poses appended; both atlases now have 14 rows.'
}finally{$sourceImage.Dispose()}
