; Inno Setup Script — Nusantara Heroes: Rise of the Archipelago
; Created by Ariana Mischa Fadhila of Syubadubin Studios

#define MyAppName "Nusantara Heroes: Rise of the Archipelago"
#define MyAppShortName "Nusantara Heroes"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Ariana Mischa Fadhila — Syubadubin Studios"
#define MyAppURL "https://github.com/SyubadubinStudios/Nusantara.Heroes"
#define MyAppExeName "NusantaraHeroes.Desktop.exe"

[Setup]
AppId={{8F6C1B5D-2C4B-4D1F-9B61-7A2E3F9C1026}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={autopf}\Syubadubin Studios\Nusantara Heroes
DefaultGroupName={#MyAppShortName}
AllowNoIcons=yes
LicenseFile=..\LICENSE
OutputDir=..\dist\release
OutputBaseFilename=NusantaraHeroes-v{#MyAppVersion}-win-x64-Setup
SetupIconFile=..\assets\icons\app.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequiredOverridesAllowed=dialog

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\dist\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\assets\icons\app.ico"
Name: "{group}\Uninstall {#MyAppShortName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\assets\icons\app.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppShortName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
