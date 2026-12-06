#ifndef AppVersion
  #define AppVersion "0.1.1"
#endif
[Setup]
AppId={{56EBC9E1-C32B-4B4D-9DDE-760AC2AF2585}
AppName=Nero og Balder
AppVersion={#AppVersion}
AppPublisher=tortekdata
AppPublisherURL=https://github.com/tortekdata/nero-og-balder
DefaultDirName={localappdata}\Programs\Nero og Balder
DefaultGroupName=Nero og Balder
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=Nero-og-Balder-{#AppVersion}-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\NeroDesktop.exe
[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "norwegian"; MessagesFile: "compiler:Languages\Norwegian.isl"
[Tasks]
Name: desktopicon; Description: "Lag snarvei på skrivebordet"; Flags: unchecked
[Files]
Source: "..\NeroDesktop.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\assets\*.png"; DestDir: "{app}\assets"; Flags: ignoreversion
Source: "..\assets\*.csv"; DestDir: "{app}\assets"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LES-MEG.txt"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{group}\Nero og Balder"; Filename: "{app}\NeroDesktop.exe"
Name: "{autodesktop}\Nero og Balder"; Filename: "{app}\NeroDesktop.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\NeroDesktop.exe"; Description: "Start Nero og Balder"; Flags: nowait postinstall skipifsilent
