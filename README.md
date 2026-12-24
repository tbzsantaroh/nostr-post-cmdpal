# no — Nostr一行投稿 コマンドパレット拡張

PowerToys コマンドパレットから、文章を一行打って Nostr (kind 1) へ投稿するだけの拡張機能。
閲覧・リアクション・リプライ等の機能は入れていない。

コマンドパレットを開いて **`no`** と打つと出てくる。選ぶと投稿モードに入るので、
そのまま一行打ってEnterで投稿できる。設定は「no の設定」から投稿先リレーを変更できる。

エイリアスは拡張側では指定できない。コマンドパレットの設定（拡張機能→インストール済み）で、
「no」コマンドに短いエイリアスやホットキーを付けられる。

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
eHagakiのFALLBACK_RELAYSに合わせた
`wss://nos.lol`, `wss://relay.nostr.wirednet.jp`, `wss://yabu.me`, `wss://x.kojira.io`。

リレー設定の正本は、ユーザープロファイル直下の設定ファイル
`nostr-post-cmdpal.relays.txt`（1行に1リレー、`#` で始まる行はコメント）。
無ければ既定値で自動作成される。「no の設定」画面でSaveするとこのファイルへ
書き戻され、ファイルを手動で書き換えた場合は次に設定画面を開いたときと
投稿時に反映される。

## ビルド

GitHub Actions（windows-latest）で `dotnet build -p:Platform=x64` が走る。
手元で試す場合は Visual Studio Community（個人開発者は無料）で開いて
「配置 (Deploy)」→ コマンドパレットで `Reload`。

仮アイコンPNGはリポジトリに入れず、`scripts/generate-assets.py` で生成する。

## 未検証事項

- 実機（Windows + PowerToys）での動作確認はまだ。ビルドが通ることと、実際に
  コマンドパレットに表示されて投稿できることは別
- MSIXパッケージの署名・配布（WinGet / Microsoft Store）は未実施
- アイコンは仮の単色+文字

## 依存

- Microsoft.CommandPalette.Extensions（コマンドパレット拡張SDK）
- Shmuelie.WinRTServer（COMサーバーホスティング）
- Secp256k1.Net（BIP-340 Schnorr署名）
