; Inno Setup script for "no" (Nostr一行投稿) Command Palette extension.
; 公式テンプレート (Publish a Command Palette extension to WinGet) を元に作成。
; build-exe.ps1 がバージョン・プラットフォーム・アーキテクチャを差し替えて
; setup-x64.iss / setup-arm64.iss を生成する。

#define AppVersion "0.1.36.0"

[Setup]
AppId={{9a4b78e2-fc3d-487d-85f0-adc9ed724aed}}
AppName=no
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
Name: "{group}\no"; Filename: "{app}\NostrPost.exe"

[Registry]
; 公式テンプレートは ValueType / ValueName が無く、既定値が空になってしまうため明示する
Root: HKCU; Subkey: "SOFTWARE\Classes\CLSID\{{9a4b78e2-fc3d-487d-85f0-adc9ed724aed}}"; ValueType: string; ValueName: ""; ValueData: "NostrPost"; Flags: uninsdeletekey
Root: HKCU; Subkey: "SOFTWARE\Classes\CLSID\{{9a4b78e2-fc3d-487d-85f0-adc9ed724aed}}\LocalServer32"; ValueType: string; ValueName: ""; ValueData: """{app}\NostrPost.exe"" -RegisterProcessAsComServer"; Flags: uninsdeletekey

[Run]
; コマンドパレットの拡張発見は AppExtensionCatalog (com.microsoft.commandpalette) 経由で、
; レジストリのCOM登録だけでは発見されない。インストール先をその場登録して
; appExtension 宣言を有効にする (開発者モード/サイドローディングが必要)。
; 登録結果は {app}\register.log に残る (失敗時に気づけるように)
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\register.ps1"""; Flags: runhidden waituntilterminated

[UninstallRun]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -Command ""Get-AppxPackage tbzsantaroh.NostrPost | Remove-AppxPackage"""; Flags: runhidden waituntilterminated; RunOnceId: "RemoveAppxPackage"

[Code]
// アンインストール時に、Windows資格情報マネージャーへ保存した秘密鍵
// (NostrPostCmdPal/nsec) と、ユーザープロファイル直下のリレー設定ファイル
// (nostr-post-cmdpal.relays.txt) も削除するか選べるようにする。既定はオン (削除する)。
// サイレントアンインストール時は確認画面を出さず、既定オンの扱いで削除する。
var
  DeleteSecretKey: Boolean;
  DeleteRelaySettings: Boolean;

function InitializeUninstall(): Boolean;
var
  Form: TSetupForm;
  InfoLabel: TNewStaticText;
  DeleteCheckBox: TNewCheckBox;
  DeleteRelayCheckBox: TNewCheckBox;
  OKButton: TNewButton;
  CancelButton: TNewButton;
  IsJapanese: Boolean;
begin
  Result := True;
  DeleteSecretKey := True;
  DeleteRelaySettings := True;

  // サイレント時は既定オンのまま進める
  if UninstallSilent then
    Exit;

  IsJapanese := (ActiveLanguage = 'japanese');

  // Inno Setup 6.6以降は幅・高さを引数で渡す (ClientWidth/Heightは読み取り専用)
  Form := CreateCustomForm(440, 182, False, False);
  try
    Form.Caption := 'no';
    Form.Position := poScreenCenter;

    InfoLabel := TNewStaticText.Create(Form);
    InfoLabel.Parent := Form;
    InfoLabel.Left := ScaleX(16);
    InfoLabel.Top := ScaleY(16);
    InfoLabel.Width := ScaleX(408);
    InfoLabel.Height := ScaleY(40);
    InfoLabel.WordWrap := True;
    if IsJapanese then
      InfoLabel.Caption := 'no をアンインストールします。'
    else
      InfoLabel.Caption := 'Uninstalling no.';

    DeleteCheckBox := TNewCheckBox.Create(Form);
    DeleteCheckBox.Parent := Form;
    DeleteCheckBox.Left := ScaleX(16);
    DeleteCheckBox.Top := ScaleY(64);
    DeleteCheckBox.Width := ScaleX(408);
    DeleteCheckBox.Height := ScaleY(24);
    DeleteCheckBox.Checked := True;
    if IsJapanese then
      DeleteCheckBox.Caption := '保存した秘密鍵（nsec）も削除する'
    else
      DeleteCheckBox.Caption := 'Also delete the saved secret key (nsec)';

    DeleteRelayCheckBox := TNewCheckBox.Create(Form);
    DeleteRelayCheckBox.Parent := Form;
    DeleteRelayCheckBox.Left := ScaleX(16);
    DeleteRelayCheckBox.Top := ScaleY(96);
    DeleteRelayCheckBox.Width := ScaleX(408);
    DeleteRelayCheckBox.Height := ScaleY(24);
    DeleteRelayCheckBox.Checked := True;
    if IsJapanese then
      DeleteRelayCheckBox.Caption := 'リレー設定ファイルも削除する'
    else
      DeleteRelayCheckBox.Caption := 'Also delete the relay settings file';

    OKButton := TNewButton.Create(Form);
    OKButton.Parent := Form;
    OKButton.Left := ScaleX(248);
    OKButton.Top := ScaleY(140);
    OKButton.Width := ScaleX(88);
    OKButton.Height := ScaleY(28);
    OKButton.ModalResult := mrOk;
    OKButton.Default := True;
    if IsJapanese then
      OKButton.Caption := 'アンインストール'
    else
      OKButton.Caption := 'Uninstall';

    CancelButton := TNewButton.Create(Form);
    CancelButton.Parent := Form;
    CancelButton.Left := ScaleX(344);
    CancelButton.Top := ScaleY(140);
    CancelButton.Width := ScaleX(80);
    CancelButton.Height := ScaleY(28);
    CancelButton.ModalResult := mrCancel;
    CancelButton.Cancel := True;
    if IsJapanese then
      CancelButton.Caption := 'キャンセル'
    else
      CancelButton.Caption := 'Cancel';

    if Form.ShowModal = mrOk then
    begin
      DeleteSecretKey := DeleteCheckBox.Checked;
      DeleteRelaySettings := DeleteRelayCheckBox.Checked;
    end
    else
      Result := False;
  finally
    Form.Free;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    if DeleteSecretKey then
    begin
      // 保存されていない場合は cmdkey がエラーを返すが、そのまま無視する
      Exec(ExpandConstant('{sys}\cmdkey.exe'),
        '/delete:NostrPostCmdPal/nsec', '', 0, ewWaitUntilTerminated,
        ResultCode);
    end;
    if DeleteRelaySettings then
      // 無い場合は False が返るだけなので、そのまま無視する
      DeleteFile(ExpandConstant('{%USERPROFILE}\nostr-post-cmdpal.relays.txt'));
  end;
end;
