; Halloagen Inno Setup script. Built on GitHub Actions with ISCC:
;   iscc installer/Halloagen.iss /DAppVersion=0.1.0
; The publish output must exist at ..\dist\app (produced by dotnet publish in the release workflow).

#ifndef AppVersion
#define AppVersion "0.1.0"
#endif

#define MyAppName "Halloagen"
#define MyAppExeName "Halloagen.exe"
#define MyAppPublisher "Halloagen contributors"
#define MyAppId "{8B7D42A1-4C6E-4F1A-9B2D-1E3F5A7C9E42}"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#AppVersion}
AppVerName={#MyAppName} {#AppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
; Per-user install: no UAC prompt, ordinary users can install it.
PrivilegesRequired=lowest
DisableProgramPageCheck=yes
OutputDir=out
OutputBaseFilename=Halloagen-Setup-{#AppVersion}-x64
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupIconFile={#SourcePath}\..\src\Halloagen.App\Assets\app.ico
ChangesEnvironment=no

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop icon"; GroupDescription: "Shortcuts:"

[Files]
Source: "..\dist\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Only remove generated data if it is still present; the user is asked first (default no).
Type: filesandordirs; Name: "{localappdata}\Halloagen"
