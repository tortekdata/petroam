$ErrorActionPreference = 'Stop'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /target:winexe /optimize+ /out:"$PSScriptRoot\NeroDesktop.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "$PSScriptRoot\NeroDesktop.cs"
if ($LASTEXITCODE -ne 0) { throw 'Bygging feilet' }
