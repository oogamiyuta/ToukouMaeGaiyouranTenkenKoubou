; 投稿前概要欄点検工房 (無料版) Inno Setup スクリプト
; 先に build.ps1 で publish\ を作ってからコンパイルする。動作には .NET 10 Desktop Runtime (x64) が必要。

#define MyAppName "投稿前概要欄点検工房 (無料版)"
#define MyAppVersion "1.0.0"
#define MyAppExeName "ToukouMaeGaiyouranTenkenKoubou.exe"
#define MyAppPublisher "oogamiyuta"

[Setup]
AppId={{88A0D282-81F6-56F5-AAAB-F9BB757DE3F9}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\ToukouMaeGaiyouranTenkenKoubou
DefaultGroupName={#MyAppName}
OutputBaseFilename=ToukouMaeGaiyouranTenkenKoubou-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "デスクトップにアイコンを作成する"; GroupDescription: "追加タスク:"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{#MyAppName} を起動する"; Flags: nowait postinstall skipifsilent
