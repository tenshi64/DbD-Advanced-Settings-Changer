; The Windows installer. Built by tools/package.sh, which passes AppVersion, SourceDir and OutputDir.
#define AppName "DbD Settings Changer"
#define AppExe AppName + ".exe"
#define Repository "https://github.com/hexjasur/DbD-Advanced-Settings-Changer"

[Setup]
; Never change AppId: Windows uses it to recognise an installed copy and upgrade it.
AppId={{7C0B5B0E-3C2C-4F0B-9D55-6B1E9E0B7A41}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=tenshi and hexjasur
AppPublisherURL={#Repository}
AppSupportURL={#Repository}/issues
AppUpdatesURL={#Repository}/releases/latest
VersionInfoVersion={#AppVersion}
OutputDir={#OutputDir}
OutputBaseFilename=DbD-Settings-Changer-Setup
; Installs for the current user, so Windows does not ask for an administrator.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=commandline
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableWelcomePage=no
UsePreviousLanguage=yes
ShowLanguageDialog=yes
MinVersion=10.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
Compression=lzma2/ultra64
SolidCompression=yes
SetupIconFile=..\src\DbdSettings.App\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
; Pictures come from tools/render-installer-images.js. Setup picks the size that fits the screen's scaling.
WizardStyle=modern dark hidebevels includetitlebar
WizardImageFile=images\welcome-*.bmp
WizardSmallImageFile=images\small-*.bmp
WizardBackImageFile=images\back-*.bmp
WizardImageAlphaFormat=defined

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "uz"; MessagesFile: "compiler:Default.isl,languages\Uzbek.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
