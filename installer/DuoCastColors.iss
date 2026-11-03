; Inno Setup script for DuoCast Colors.
; Build:  ISCC.exe installer\DuoCastColors.iss /DAppVersion=1.1.0
; Expects the self-contained single-file build in ..\publish (see build-installer.ps1).

#ifndef AppVersion
  #define AppVersion "1.1.0"
#endif

[Setup]
AppId={{6D2F4C1E-8B3A-4E7D-9C55-2A1F0B7E3D91}
AppName=DuoCast Colors
AppVersion={#AppVersion}
AppVerName=DuoCast Colors {#AppVersion}
AppPublisher=edarias
AppPublisherURL=https://github.com/edarias/duocast-colors
AppSupportURL=https://github.com/edarias/duocast-colors/issues
AppComments=Sets the HyperX DuoCast lighting and saves it in the mic. Not affiliated with HP or HyperX.
DefaultDirName={autopf}\DuoCastColors
DefaultGroupName=DuoCast Colors
DisableProgramGroupPage=yes
DisableDirPage=auto
; Per-user install: no administrator rights, no UAC prompt.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
LicenseFile=..\LICENSE
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\DuoCastColors.exe
UninstallDisplayName=DuoCast Colors
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
OutputDir=..\dist
OutputBaseFilename=DuoCastColors-Setup-{#AppVersion}
VersionInfoVersion={#AppVersion}
VersionInfoProductName=DuoCast Colors

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
; Earlier hand-copied builds left the framework-dependent files here; the app is now a single exe.
Type: files; Name: "{app}\*.dll"
Type: files; Name: "{app}\*.pdb"
Type: files; Name: "{app}\*.deps.json"
Type: files; Name: "{app}\*.runtimeconfig.json"

[Files]
Source: "..\publish\DuoCastColors.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\DuoCast Colors"; Filename: "{app}\DuoCastColors.exe"; Comment: "Change the HyperX DuoCast lighting"
Name: "{autodesktop}\DuoCast Colors"; Filename: "{app}\DuoCastColors.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\DuoCastColors.exe"; Description: "{cm:LaunchProgram,DuoCast Colors}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; The app's saved look and favorites.
Type: filesandordirs; Name: "{localappdata}\DuoCastColors"
