; SubjectEditor Inno Setup script
; Build the installer:      iscc /DPublishDir=<publish folder> SubjectEditor.iss
; Build the portable setup: iscc /DPublishDir=<publish folder> /DPortable SubjectEditor.iss
; The publish folder is the self-contained publish output, Build.bat passes it in.
; The setups are written to _Publish in the solution folder.

#ifndef PublishDir
  #error PublishDir is not defined, pass it with /DPublishDir=<folder> (see Build.bat)
#endif

#define AppName "SubjectEditor"
#define AppExe "SubjectEditor.exe"
#define AppVersion GetVersionNumbersString(PublishDir + "\" + AppExe)

[Setup]
AppId={{7C1F3B52-9E0A-4D6B-A3C4-5B8E2F91D7A6}
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
DefaultGroupName={#AppName}
OutputDir=..\..\_Publish
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\..\SubjectEditor\App.ico
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Replace a running instance cleanly instead of failing on locked files
CloseApplications=yes
RestartApplications=no

#ifdef Portable
; Portable: only unpacks into a folder of the user's choice, leaves no traces on the system
OutputBaseFilename={#AppName}-Portable-{#AppVersion}
DefaultDirName={src}\{#AppName}
PrivilegesRequired=lowest
Uninstallable=no
CreateUninstallRegKey=no
DisableProgramGroupPage=yes
DisableReadyPage=yes
#else
; Installer: per user by default, the wizard offers an all users installation
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
DefaultDirName={autopf}\{#AppName}
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
UninstallDisplayIcon={app}\{#AppExe}
#endif

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
; The symbol files stay in the publish folder to map stack traces, they are not shipped
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: recursesubdirs createallsubdirs ignoreversion

#ifndef Portable
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
#endif

; The logs in Documents\SubjectEditor live outside of the application folder
; and are never touched by an update or an uninstall.
