param([Parameter(Mandatory=$true)][string]$Source)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
& 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe' /nologo /target:library "/out:$PSScriptRoot\AtlasBounds.dll" /reference:System.Drawing.dll "$PSScriptRoot\AtlasBounds.cs"
if($LASTEXITCODE -ne 0){throw 'Could not build atlas bounds helper'}
Add-Type -Path "$PSScriptRoot/AtlasBounds.dll"
$sourceImage=[System.Drawing.Bitmap]::new($Source)
$atlas=[System.Drawing.Bitmap]::new(1536,2288,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics=[System.Drawing.Graphics]::FromImage($atlas)
try {
    $graphics.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $boxes=@([AtlasBounds]::Find($sourceImage) | Sort-Object { $_.Y+$_.Height/2 })
    if($boxes.Count -ne 73){throw "Expected 73 complete poses, found $($boxes.Count)"}
    $scale=[Math]::Min(172/($boxes.Width | Measure-Object -Maximum).Maximum,180/($boxes.Height | Measure-Object -Maximum).Maximum)
    $counts=@(6,8,8,4,5,8,6,6,6,8,8)
    $offset=0
    for($row=0;$row -lt 11;$row++) {
        $rowBoxes=@($boxes[$offset..($offset+$counts[$row]-1)] | Sort-Object X)
        $offset+=$counts[$row]
        $floor=($rowBoxes.Bottom | Sort-Object)[[int][Math]::Floor($counts[$row]/2)]
        for($column=0;$column -lt $counts[$row];$column++) {
            $box=$rowBoxes[$column]
            $src=[System.Drawing.RectangleF]::new($box.X,$box.Y,$box.Width,$box.Height)
            $tileWidth=[single]($box.Width*$scale)
            $tileHeight=[single]($box.Height*$scale)
            $dest=[System.Drawing.RectangleF]::new([single]($column*192+(192-$tileWidth)/2),[single]($row*208+196+($box.Bottom-$floor)*$scale-$tileHeight),$tileWidth,$tileHeight)
            if($dest.Top -lt $row*208+4 -or $dest.Bottom -gt ($row+1)*208-3){throw "Clipped pose: row $row column $column"}
            $graphics.DrawImage($sourceImage,$dest,$src,[System.Drawing.GraphicsUnit]::Pixel)
        }
    }
    $atlas.Save("$PSScriptRoot/assets/balder.png",[System.Drawing.Imaging.ImageFormat]::Png)
    $preview=[System.Drawing.Bitmap]::new(384,208)
    $previewGraphics=[System.Drawing.Graphics]::FromImage($preview)
    try {
        $previewGraphics.Clear([System.Drawing.Color]::FromArgb(39,43,50))
        $nero=[System.Drawing.Bitmap]::new("$PSScriptRoot/assets/nero.png")
        try {$previewGraphics.DrawImage($nero,[System.Drawing.Rectangle]::new(0,0,192,208),[System.Drawing.Rectangle]::new(0,0,192,208),[System.Drawing.GraphicsUnit]::Pixel)} finally {$nero.Dispose()}
        $previewGraphics.DrawImage($atlas,[System.Drawing.Rectangle]::new(192,0,192,208),[System.Drawing.Rectangle]::new(0,0,192,208),[System.Drawing.GraphicsUnit]::Pixel)
        $preview.Save("$PSScriptRoot/balder-preview.png",[System.Drawing.Imaging.ImageFormat]::Png)
    } finally {$previewGraphics.Dispose();$preview.Dispose()}
    Write-Output "PASS: measured all 73 complete poses; normalized with shared scale, margins and jump displacement."
} finally {$graphics.Dispose();$atlas.Dispose();$sourceImage.Dispose()}
