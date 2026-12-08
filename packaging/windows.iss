#ifndef AppVersion
  #define AppVersion "0.1.10"
#endif
[Setup]
AppId={{56EBC9E1-C32B-4B4D-9DDE-760AC2AF2585}
AppName=PetRoam
AppVersion={#AppVersion}
AppPublisher=tortekdata
AppPublisherURL=https://github.com/tortekdata/petroam
DefaultDirName={localappdata}\Programs\PetRoam
DefaultGroupName=PetRoam
UsePreviousGroup=no
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=PetRoam-{#AppVersion}-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\PetRoam.exe
[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "norwegian"; MessagesFile: "compiler:Languages\Norwegian.isl"
[Tasks]
Name: desktopicon; Description: "Lag snarvei på skrivebordet"; Flags: unchecked
[Files]
Source: "..\PetRoam.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\assets\*.png"; DestDir: "{app}\assets"; Flags: ignoreversion
Source: "..\assets\*.csv"; DestDir: "{app}\assets"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.txt"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{group}\PetRoam"; Filename: "{app}\PetRoam.exe"
Name: "{autodesktop}\PetRoam"; Filename: "{app}\PetRoam.exe"; Tasks: desktopicon
[InstallDelete]
Type: files; Name: "{app}\NeroDesktop.exe"
Type: files; Name: "{app}\LES-MEG.txt"
Type: files; Name: "{userprograms}\Nero og Balder\Nero og Balder.lnk"
Type: files; Name: "{userdesktop}\Nero og Balder.lnk"
[Run]
Filename: "{app}\PetRoam.exe"; Description: "Start PetRoam"; Flags: nowait postinstall skipifsilent
