param([Parameter(Mandatory=$true)][string]$Version)
$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true'){throw 'Run this upgrade/uninstall fixture only on an ephemeral GitHub Actions runner.'}
$projectRoot=Split-Path -Parent $PSScriptRoot
$target=Join-Path $env:RUNNER_TEMP 'PetRoamInstallerTest'
$legacyDir=Join-Path $env:RUNNER_TEMP 'legacy-windows'
$programs=[Environment]::GetFolderPath('Programs')
$desktop=[Environment]::GetFolderPath('Desktop')
$oldStart=Join-Path $programs 'Nero og Balder/Nero og Balder.lnk'
$oldDesktop=Join-Path $desktop 'Nero og Balder.lnk'
$newStart=Join-Path $programs 'PetRoam/PetRoam.lnk'
$newDesktop=Join-Path $desktop 'PetRoam.lnk'
function Get-PetInstalls {
 @(Get-ChildItem 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall' | Get-ItemProperty | Where-Object { $_.DisplayName -like 'Nero og Balder*' -or $_.DisplayName -like 'PetRoam*' })
}

gh release download v0.1.1 --repo tortekdata/petroam --pattern 'Nero-og-Balder-0.1.1-Setup.exe' --dir $legacyDir
if($LASTEXITCODE -ne 0){throw 'Legacy installer download failed'}
$legacy=Start-Process "$legacyDir/Nero-og-Balder-0.1.1-Setup.exe" -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/TASKS=desktopicon',"/DIR=$target" -WindowStyle Hidden -PassThru -Wait
if($legacy.ExitCode -ne 0 -or !(Test-Path "$target/NeroDesktop.exe")){throw 'Legacy installation failed'}
if(!(Test-Path $oldStart) -or !(Test-Path $oldDesktop)){throw 'Legacy shortcuts missing from fixture'}
$before=@(Get-PetInstalls)
if($before.Count -ne 1){throw 'Expected exactly one legacy installation'}
$settings=Join-Path $env:LOCALAPPDATA 'NeroDesktop/settings.txt'
New-Item -ItemType Directory -Force (Split-Path $settings) | Out-Null
[IO.File]::WriteAllLines($settings,[string[]]@('1','True','2'))
$settingsHash=(Get-FileHash -LiteralPath $settings).Hash

# No /DIR here: the AppId must discover the existing installation itself.
$setup=Join-Path $projectRoot "dist/PetRoam-$Version-Setup.exe"
$install=Start-Process $setup -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/TASKS=desktopicon' -WindowStyle Hidden -PassThru -Wait
if($install.ExitCode -ne 0){throw 'Upgrade failed'}
$after=@(Get-PetInstalls)
if($after.Count -ne 1 -or $after[0].PSChildName -ne $before[0].PSChildName){throw 'AppId changed or duplicate installation created'}
if([IO.Path]::GetFullPath($after[0].InstallLocation).TrimEnd('\') -ne [IO.Path]::GetFullPath($target).TrimEnd('\')){throw 'Existing installation directory was not preserved'}
if($after[0].DisplayVersion -ne $Version){throw 'Installer version mismatch'}
if(Test-Path "$target/NeroDesktop.exe"){throw 'Legacy executable was not replaced'}
if((Test-Path $oldStart) -or (Test-Path $oldDesktop)){throw 'Legacy shortcuts remain'}
if(!(Test-Path $newStart) -or !(Test-Path $newDesktop)){throw 'PetRoam shortcuts missing'}
$info=(Get-Item "$target/PetRoam.exe").VersionInfo
if($info.ProductName -ne 'PetRoam' -or $info.FileVersion -ne "$Version.0"){throw 'Executable name/version mismatch'}
$result=Join-Path $target 'test-result.txt'
if(Test-Path -LiteralPath $result){Remove-Item -LiteralPath $result}
$test=Start-Process "$target/PetRoam.exe" -ArgumentList '--self-test' -WindowStyle Hidden -PassThru
if(!$test.WaitForExit(30000)){$test.Kill();throw 'Installed app timed out'}
if($test.ExitCode -ne 0){throw 'Installed app self-test failed'}
$report=Get-Content -LiteralPath $result -Raw
if(!$report.StartsWith('PASS:') -or !$report.Contains('settings: cat=1;always=True;size=2')){throw 'App did not load preserved legacy preferences'}
if((Get-FileHash -LiteralPath $settings).Hash -ne $settingsHash){throw 'Upgrade modified user preferences'}
$remove=Start-Process "$target/unins000.exe" -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -WindowStyle Hidden -PassThru -Wait
if($remove.ExitCode -ne 0){throw 'Uninstall failed'}
if((Test-Path $newStart) -or (Test-Path $newDesktop)){throw 'Uninstall left shortcuts behind'}
if(Test-Path "$target/PetRoam.exe"){throw 'Uninstall left the executable behind'}
if(@(Get-PetInstalls).Count -ne 0){throw 'Uninstall left the registration behind'}
Write-Output 'PASS: AppId discovery, one installation, renamed shortcuts, preserved settings, correct versions and uninstall'
