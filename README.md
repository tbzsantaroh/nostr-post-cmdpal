# no — Nostr一行投稿 コマンドパレット拡張

[English](README.en.md)

> [!WARNING]
> **開発停止**
>
> インストール時に開発者モードの有効化や、SmartScreen警告の無視が必要になるなど、
> 配布上の障害が大きすぎるため、このコマンドパレット版の開発は停止しました。
>
> 同じ「no」はFlow Launcher版へ移行しています:
> [tbzsantaroh/nostr-post-flow](https://github.com/tbzsantaroh/nostr-post-flow)

どこからでもショートカットキーで入力欄が開いて、最速で投稿できます。

この拡張機能は100%生成AIで作りました。

## 目次

- [機能](#機能)
- [インストール](#インストール)（PowerToysが既に入っている人は[方法A](#方法a-actions成果物のその場登録)から）
- [推奨設定](#推奨設定)
- [鍵の置き場所](#鍵の置き場所)
- [使い方](#使い方)
- [ビルド](#ビルド)
- [謝辞](#謝辞)
- [ライセンス](#ライセンス)

PowerToys コマンドパレットから、文章を一行打って Nostr (kind 1) へ投稿するだけの拡張機能です。
閲覧・リアクション・リプライ等の機能は入れていません。

コマンドパレットを開いて **`no`** と打つと出てきます。選ぶと投稿モードに入るので、
そのまま一行打ってEnterで投稿できます。設定は「no の設定」から投稿先リレーを変更できます。

## 機能

- 一行投稿だけ。投稿モードで打ってEnter、投稿後はコマンドパレットが閉じ、
  結果はトーストで「投稿しました (n/m リレー)」と出る
- グローバルホットキーと別名（エイリアス）で、どのアプリからでも直接投稿モードを開ける
  （割り当ては利用者が行います。下記「推奨設定」を参照してください）
- 投稿先リレーを設定画面と設定ファイルの両方で変更できる
- 本文は上限10,000文字（誤貼り付け防止）。貼り付けで混ざった改行・タブ・制御文字は
  空白に置き換わります。候補表示は80文字で切り詰め、文字数も表示します
- 秘密鍵はWindows資格情報マネージャーに保存し、ファイルには書かない

## インストール

前提: Windows 11（またはWindows 10 19041以降）。

### PowerToysのインストール

PowerToysが既に入っている人は、この節を飛ばして
[方法A](#方法a-actions成果物のその場登録)から読んでください。

1. [PowerToysの公式サイト](https://learn.microsoft.com/ja-jp/windows/powertoys/install)
   の手順でインストールしてください。Microsoft Storeで「PowerToys」を検索して入れるか、
   PowerShellで次を実行する

   ```powershell
   winget install --id Microsoft.PowerToys --source winget
   ```

2. PowerToys設定で「コマンドパレット」を有効にする
3. コマンドパレットが開くか確認する（既定は Win+Alt+Space）

### 方法A: Actions成果物のその場登録

1. このリポジトリのActionsで `build` ワークフローを実行し、成果物
   `nostr-post-cmdpal-build` をダウンロードする
   （ブラウザに危険なファイルとして止められた場合は、ダウンロード一覧の
   メニューから「危険なファイルをダウンロード」を選ぶ）
2. zipを新しいフォルダへ展開する（旧版のフォルダへ上書きしない）
3. 開発者モードを有効にする: 設定 → プライバシーとセキュリティ → 開発者向け →
   開発者モードをオン（署名なしパッケージの登録に必要。確認後にオフへ戻してかまいません）
4. 展開先で `AppxManifest.xml` があるフォルダを探し、そのフォルダでPowerShellを開いて登録する

   ```powershell
   Add-AppxPackage -Register .\AppxManifest.xml
   ```

5. PowerToysを再起動する
6. コマンドパレットで `no` と打って「no」が出るか確認する

旧版を消す場合は `Get-AppxPackage tbzsantaroh.NostrPost | Remove-AppxPackage`。

### 方法B: EXEインストーラー

Actionsで `release-extension` ワークフローを手動実行し、成果物
`nostr-post-cmdpal-installers` から `NostrPost-Setup-<バージョン>-x64.exe` を実行してください。
未署名のためSmartScreenが出たら「詳細情報」→「実行」を選んでください。
インストール後はPowerToysを再起動して「no」が出るか確認してください。
出ない場合はインストール先（`%LocalAppData%\Programs\NostrPost`）の
`register.log` を確認してください。アンインストールは設定 → アプリ →
インストールされているアプリ →「no」から行えます。

## 推奨設定

エイリアスとグローバルホットキーは拡張側では指定できません。コマンドパレット設定
→拡張機能→インストール済み→no→「no」で、利用者が割り当ててください。

- グローバルホットキー（推奨）: `Ctrl+Alt+N`。どのアプリを使っていても、
  このキーで直接投稿モードを開ける
- 別名（エイリアス、推奨）: `no`、エイリアスのアクティブ化は「間接」。
  コマンドパレットで `no` の後にスペースを打つと投稿モードに入ります。
  「直接」だと `no` で始まる言葉や「no の設定」が検索できなくなるため推奨しない

推奨キーが他のアプリやコマンドと衝突する場合は、別の組み合わせに変えてください。

## 鍵の置き場所

初回だけ、投稿フォームの代わりに秘密鍵（`nsec1...` または64桁hex）の登録フォームが出ます。
鍵は Windows 資格情報マネージャー（Credential Manager）に保存され、ファイルには書かれません。
投稿専用CLIの [nos](https://github.com/PlebOne/nos) と同じ置き場所です。
入力欄はパスワード形式にできないため、入力中は画面に見える点にご注意ください。

注意: 資格情報マネージャーに保存した鍵は、同じ Windows ユーザーで動く他プロセスからも読めます。
気になる場合はリモート署名（NIP-46）方式のクライアントを使ってください。

鍵の切り替えと削除は「no の設定」ページのコンテキストコマンド（右クリック／Ctrl+K）から行えます。
切り替えは別の秘密鍵（nsec）を貼り付けて上書き保存する形で、複数アカウントは保持しません。
削除は確認ダイアログのあと、Windows 資格情報マネージャーから消します。
手動で消す場合は、Windows の「資格情報マネージャー」から `NostrPostCmdPal/nsec` を削除してください。
EXEインストーラー版のアンインストール時は「保存した秘密鍵（nsec）も削除する」
「リレー設定ファイルも削除する」チェックボックスが出ます（どちらも既定オンです）。
サイレントアンインストール時は既定オンの扱いで、秘密鍵とリレー設定ファイル
（`nostr-post-cmdpal.relays.txt`）の両方が削除されます。

## 使い方

1. コマンドパレットを開く（既定は Win+Alt+Space）
2. `no` と打って「no」を選ぶ（投稿モードに入る）
3. 初回は秘密鍵登録の項目が出るので、選んで登録する
4. もう一度 `no` を開き、そのまま一行打ってEnterで投稿する
5. 結果はトーストで「投稿しました (n/m リレー)」と出る

投稿先リレーは「no の設定」でカンマ区切りで変更できます。既定は次の4件です。
`wss://nos.lol`, `wss://relay-jp.nostr.wirednet.jp`, `wss://yabu.me`, `wss://r.kojira.io`。

リレー設定は、ユーザープロファイル直下の設定ファイル
`nostr-post-cmdpal.relays.txt`（1行に1リレー、`#` で始まる行はコメント）。
無ければ既定値で自動作成されます。「no の設定」画面でSaveするとこのファイルへ
書き戻され、ファイルを手動で書き換えた場合は次に設定画面を開いたときと
投稿時に反映されます。既に設定ファイルがある環境では、既定値の変更は
自動では反映されません。その場合は設定ファイルを手で書き換えてください。

## ビルド

GitHub Actions（windows-latest）で `dotnet build -p:Platform=x64` が走ります。
手元で試す場合は Visual Studio Community（個人開発者は無料）で開いて
「配置 (Deploy)」のあと、PowerToysを再起動してください。

## 依存

- Microsoft.CommandPalette.Extensions（コマンドパレット拡張SDK）
- Shmuelie.WinRTServer（COMサーバーホスティング）
- Secp256k1.Net（BIP-340 Schnorr署名）

## 謝辞

作るにあたって、以下のプロジェクトを参考にさせていただきました。ありがとうございます。

- [eHagaki](https://github.com/Lokuyow/ehagaki)
- [Rabbit](https://syusui-s.github.io/rabbit/)
- [nos](https://github.com/PlebOne/nos)
- [EverythingCommandPalette](https://github.com/lin-ycv/EverythingCommandPalette)

## ライセンス

MIT Licenseです。詳細は [LICENSE](LICENSE) を参照してください。
