; Inno Setup script for "no" (Nostr一行投稿) Command Palette extension.
; 公式テンプレート (Publish a Command Palette extension to WinGet) を元に作成。
; build-exe.ps1 がバージョン・プラットフォーム・アーキテクチャを差し替えて
; setup-x64.iss / setup-arm64.iss を生成する。

#define AppVersion "0.1.23.0"

[Setup]
AppId={{9a4b78e2-fc3d-487d-85f0-adc9ed724aed}}
AppName=Nostr一行投稿
AppVersion={#AppVersion}
AppPublisher=tbzsantaroh
AppPublisherURL=https://github.com/tbzsantaroh/nostr-post-cmdpal
DefaultDirName={autopf}\NostrPost
DisableProgramGroupPage=yes
OutputDir=bin\Release\installer
OutputBaseFilename=NostrPost-Setup-{#AppVersion}
Compression=lzma
SolidCompression=yes
MinVersion=10.0.19041
PrivilegesRequired=lowest
SetupIconFile=Assets\app.ico
UninstallDisplayIcon={app}\NostrPost.exe

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Files]
Source: "bin\Release\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\Nostr一行投稿"; Filename: "{app}\NostrPost.exe"

[Registry]
Root: HKCU; Subkey: "SOFTWARE\Classes\CLSID\{{9a4b78e2-fc3d-487d-85f0-adc9ed724aed}}"; ValueData: "NostrPost"; Flags: uninsdeletekey
Root: HKCU; Subkey: "SOFTWARE\Classes\CLSID\{{9a4b78e2-fc3d-487d-85f0-adc9ed724aed}}\LocalServer32"; ValueData: """{app}\NostrPost.exe"" -RegisterProcessAsComServer"; Flags: uninsdeletekey
