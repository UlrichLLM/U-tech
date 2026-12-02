#define MyAppName "U-tech"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "U-tech"

[Setup]
AppId={{5E1B7D2A-8F15-4E51-A2F0-8C7B5D6E9A31}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\U-tech
DefaultGroupName=U-tech
DisableProgramGroupPage=yes
PrivilegesRequired=admin
OutputDir=..\artifacts\installer
OutputBaseFilename=U-tech-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\UTech.Desktop.exe
AppMutex=U-tech-Desktop-SingleInstance
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"; GroupDescription: "Raccourcis :"; Flags: unchecked

[Dirs]
Name: "{commonappdata}\U-tech"; Permissions: users-modify; Flags: uninsneveruninstall
Name: "{commonappdata}\U-tech\data"; Permissions: users-modify; Flags: uninsneveruninstall
Name: "{commonappdata}\U-tech\data\backups"; Permissions: users-modify; Flags: uninsneveruninstall
Name: "{commonappdata}\U-tech\images"; Permissions: users-modify; Flags: uninsneveruninstall
Name: "{commonappdata}\U-tech\images\products"; Permissions: users-modify; Flags: uninsneveruninstall
Name: "{commonappdata}\U-tech\logs"; Permissions: users-modify; Flags: uninsneveruninstall

[Files]
Source: "..\artifacts\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\U-tech"; Filename: "{app}\UTech.Desktop.exe"
Name: "{autodesktop}\U-tech"; Filename: "{app}\UTech.Desktop.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\UTech.Desktop.exe"; Description: "Lancer U-tech"; Flags: nowait postinstall skipifsilent
