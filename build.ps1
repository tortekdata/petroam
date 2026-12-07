$ErrorActionPreference = 'Stop'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /target:winexe /optimize+ /out:"$PSScriptRoot\PetRoam.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "$PSScriptRoot\PetRoam.cs" "$PSScriptRoot\RoomScene.cs"
if ($LASTEXITCODE -ne 0) { throw 'Bygging feilet' }
