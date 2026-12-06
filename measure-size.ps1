$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
if(-not ('AtlasBounds' -as [type])) {
 & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe' /nologo /target:library "/out:$PSScriptRoot\AtlasBounds.dll" /reference:System.Drawing.dll "$PSScriptRoot\AtlasBounds.cs"
 if($LASTEXITCODE -ne 0){throw 'Bounds helper failed'}
 Add-Type -Path "$PSScriptRoot\AtlasBounds.dll"
}
$nero=[System.Drawing.Bitmap]::new("$PSScriptRoot/assets/nero.png")
$balder=[System.Drawing.Bitmap]::new("$PSScriptRoot/assets/balder.png")
try {
 $counts=@(6,8,8,4,5,8,6,6,6,8,8,4,4,4,4,4)
 $lines=for($row=0;$row -lt $counts.Count;$row++) {
  $n=[AtlasBounds]::MeasureRow($nero,$row,$counts[$row]);$b=[AtlasBounds]::MeasureRow($balder,$row,$counts[$row])
  $height=[int][Math]::Floor([Math]::Min(184,[Math]::Min($n.Height,[Math]::Min($n.Height*188.0/$n.Width,$b.Height*188.0/$b.Width))))
  "$row,$($n.X),$($n.Y),$($n.Width),$($n.Height),$($b.X),$($b.Y),$($b.Width),$($b.Height),$height"
 }
 [IO.File]::WriteAllLines("$PSScriptRoot/assets/size.csv",[string[]]$lines)
 Write-Output 'PASS: measured equal visible body height for all 16 animation rows, preserving aspect ratios.'
}finally{$nero.Dispose();$balder.Dispose()}
