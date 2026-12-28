; Built by CI: ISCC /DVersion=x.y.z packaging\installer.iss (after dotnet publish)
[Setup]
AppId=DoubleSpace
AppName=DoubleSpace
AppVersion={#Version}
AppPublisher=TheRealestNwah
AppPublisherURL=https://github.com/TheRealestNwah/DoubleSpace
; per-user, no admin: {autopf} is %LocalAppData%\Programs
PrivilegesRequired=lowest
DefaultDirName={autopf}\DoubleSpace
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
AppMutex=DoubleSpace.SingleInstance
SetupIconFile=..\src\DoubleSpace\app.ico
UninstallDisplayIcon={app}\DoubleSpace.exe
LicenseFile=..\LICENSE
OutputDir=output
OutputBaseFilename=DoubleSpace-Setup

[Files]
Source: "..\src\DoubleSpace\bin\Release\net8.0-windows\win-x64\publish\DoubleSpace.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\DoubleSpace"; Filename: "{app}\DoubleSpace.exe"

[Registry]
; the app writes this itself; only remove it on uninstall
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "DoubleSpace"; ValueType: none; Flags: uninsdeletevalue

[Run]
Filename: "{app}\DoubleSpace.exe"; Description: "Start DoubleSpace"; Flags: nowait postinstall skipifsilent
