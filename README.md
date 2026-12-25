# no — Nostr一行投稿 コマンドパレット拡張

PowerToys コマンドパレットから、文章を一行打って Nostr (kind 1) へ投稿するだけの拡張機能。
閲覧・リアクション・リプライ等の機能は入れていない。

コマンドパレットを開いて **`no`** と打つと出てくる。選ぶと投稿モードに入るので、
そのまま一行打ってEnterで投稿できる。設定は「no の設定」から投稿先リレーを変更できる。
本文は上限10,000文字（誤貼り付け防止）。貼り付けで混ざった改行や制御文字は空白に置き換わる。
投稿イベントにはclientタグ `["client", "no_cmdpal"]` が付く。

エイリアスとグローバルホットキーは拡張側では指定できない。コマンドパレット設定
→拡張機能→インストール済み→no→「no」で、利用者が割り当てる形になる。

- グローバルホットキー（推奨）: `Ctrl+Alt+N`。どのアプリを使っていても、
  このキーで直接投稿モードを開ける
- 別名（エイリアス、推奨）: `no`、エイリアスのアクティブ化は「間接」。
  コマンドパレットで `no` の後にスペースを打つと投稿モードに入る。
  「直接」だと `no` で始まる言葉や「no の設定」が検索できなくなるため推奨しない

推奨キーが他のアプリやコマンドと衝突する場合は、別の組み合わせに変えてよい。

## 鍵の置き場所

初回だけ、投稿フォームの代わりに秘密鍵（`nsec1...` または64桁hex）の登録フォームが出る。
鍵は Windows 資格情報マネージャー（Credential Manager）に保存され、ファイルには書かれない。
投稿専用CLIの [nos](https://github.com/PlebOne/nos) と同じ置き場所。

注意: 資格情報マネージャーに保存した鍵は、同じ Windows ユーザーで動く他プロセスからも読める。
鍵をPCに置く方式の割り切り。気になる場合はリモート署名（NIP-46）方式のクライアントを使うこと。

鍵を消す場合は、Windows の「資格情報マネージャー」から `NostrPostCmdPal/nsec` を削除する。

## 使い方

1. コマンドパレットを開く（既定は Win+Alt+Space）
2. `no` と打って「no」を選ぶ（投稿モードに入る）
3. 初回は秘密鍵登録の項目が出るので、選んで登録する（捨てアカウントでのテスト推奨）
4. もう一度 `no` を開き、そのまま一行打ってEnterで投稿する
5. 結果はトーストで「投稿しました (n/m リレー)」と出る

投稿先リレーは「no の設定」でカンマ区切りで変更できる。既定は
eHagaki/Rabbit合わせ（実機でRabbit日本語TLへの表示を確認した4件）の
`wss://nos.lol`, `wss://relay-jp.nostr.wirednet.jp`, `wss://yabu.me`, `wss://r.kojira.io`。

リレー設定の正本は、ユーザープロファイル直下の設定ファイル
`nostr-post-cmdpal.relays.txt`（1行に1リレー、`#` で始まる行はコメント）。
無ければ既定値で自動作成される。「no の設定」画面でSaveするとこのファイルへ
書き戻され、ファイルを手動で書き換えた場合は次に設定画面を開いたときと
投稿時に反映される。既に設定ファイルがある環境では、既定値の変更は
自動では反映されない。その場合は設定ファイルを手で書き換えること。

## ビルド

GitHub Actions（windows-latest）で `dotnet build -p:Platform=x64` が走る。
手元で試す場合は Visual Studio Community（個人開発者は無料）で開いて
「配置 (Deploy)」→ コマンドパレットで `Reload`。

アイコン原画は `NostrPost/Assets/icon-source.webp.b64`（base64テキスト）。
各サイズPNGと `app.ico` は `scripts/generate-assets.py` で原画から生成する
（要Pillow。生成物はリポジトリに入れない）。

## WinGet向けEXEインストーラー

公式手順（Publish a Command Palette extension to WinGet）に沿い、
unpackaged（`WindowsPackageType=None`）＋Inno Setup方式を用意した。
MSIX構成とは `-p:Unpackaged=true` で切り替えて共存する。

- `NostrPost/setup-template.iss`: Inno Setupスクリプト
  （COM CLSIDを `HKCU\SOFTWARE\Classes\CLSID\...` へ登録）
- `NostrPost/build-exe.ps1`: x64 / arm64 のEXEインストーラーを作る
- `packaging/release-extension.yml`: Actionsワークフロー案
  （手作業で `.github/workflows/release-extension.yml` へ追加する）
- `packaging/winget/`: WinGetマニフェスト案
  （`windows-commandpalette-extension` タグ付き。SHA256は申請前に埋める）

## 未検証事項

- EXEインストーラー版の実機インストール・投稿確認はまだ
- WinGet申請はまだ（準備まで）

## 依存

- Microsoft.CommandPalette.Extensions（コマンドパレット拡張SDK）
- Shmuelie.WinRTServer（COMサーバーホスティング）
- Secp256k1.Net（BIP-340 Schnorr署名）

## 謝辞

作るにあたって、以下のプロジェクトを参考にさせてもらった。ありがとうございます。

- [eHagaki](https://github.com/Lokuyow/ehagaki): 投稿処理、既定リレー、文字数まわり、clientタグの考え方
- [Rabbit](https://syusui-s.github.io/rabbit/): 日本語タイムラインへの表示確認
- [nos](https://github.com/PlebOne/nos): 鍵をWindows資格情報マネージャーへ保存する方式
- [EverythingCommandPalette](https://github.com/lin-ycv/EverythingCommandPalette) など、コマンドパレット拡張の実例: 拡張機能の構成や配布方法

## ライセンス

MIT License。詳細は [LICENSE](LICENSE) を参照。
