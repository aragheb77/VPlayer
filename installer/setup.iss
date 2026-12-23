#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

[Setup]
AppId={{7B0E4B52-5C1D-4E6B-9C0A-2F4D8A1E9B31}
AppName=Bilingual Video Player
AppVersion={#AppVersion}
DefaultDirName={autopf}\BilingualPlayer
DefaultGroupName=Bilingual Video Player
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequiredOverridesAllowed=dialog
SetupIconFile=..\src\VideoPlayer.App\Resources\VPlayer.ico
OutputDir=..\dist
OutputBaseFilename=BilingualPlayer-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
#if FileExists(CompilerPath + "Languages\Arabic.isl")
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"
#endif

[Tasks]
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; Flags: checkedonce

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Bilingual Video Player"; Filename: "{app}\VideoPlayer.App.exe"
Name: "{autodesktop}\Bilingual Video Player"; Filename: "{app}\VideoPlayer.App.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\VideoPlayer.App.exe"; Description: "{cm:LaunchProgram,Bilingual Video Player}"; Flags: nowait postinstall skipifsilent
