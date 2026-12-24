using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Nostr;

namespace NostrPost.Pages;

// 一行投稿ページ。ContentPage+FormContent/Markdownでは遷移時に閉じてしまうため、
// 開くことが確認できているSettingsPageと同構造（GetContentがSettings.ToContent()を返す）にした。
// 鍵未登録時はnsec登録フォーム、登録済み時は投稿本文フォームを出す。
// Settingsはこのページ専用に都度生成し、Providerへ公開しないため、
// ホストによる設定ファイルへの永続化対象にはならない。保存イベントで値を取り出し、
// 処理後に設定値をクリアする。nsecは資格情報マネージャーにのみ保存する。
internal sealed partial class PostPage : ContentPage
{
    public PostPage()
    {
        DebugLog.Write("PostPage ctor");
        Id = "tbzsantaroh.nostr-post-cmdpal.post";
        Name = "Open";
        Title = "no 投稿";
        Icon = new IconInfo("\uE713"); // Settings gear (isolation test)
        Commands = [];
        Details = new Details { Title = "no 投稿" };
    }

    public override IContent[] GetContent()
    {
        DebugLog.Write("PostPage GetContent start");
        var hasKey = CredentialStore.HasSecretKey();
        DebugLog.Write($"HasSecretKey={hasKey}");
        return hasKey ? CreatePostSettings().ToContent() : CreateKeySetupSettings().ToContent();
    }

    private static Settings CreateKeySetupSettings()
    {
        var settings = new Settings();
        var nsec = new TextSetting("nsec", string.Empty)
        {
            Label = "秘密鍵 (nsec1... または64桁hex)",
            Description = "初回設定: Saveで登録します。鍵はWindows資格情報マネージャーに保存され、ファイルには書かれません",
            Placeholder = "nsec1...",
        };
        settings.Add(nsec);
        settings.SettingsChanged += (_, _) =>
        {
            DebugLog.Write("KeySetup SettingsChanged");
            var text = nsec.Value;
            nsec.Value = string.Empty;
            var secretKey = string.IsNullOrWhiteSpace(text) ? null : Bech32.ParseSecretKey(text.Trim());
            if (secretKey is null)
            {
                DebugLog.Write("KeySetup: invalid secret key format");
                new ToastStatusMessage("秘密鍵の形式が正しくありません").Show();
                return;
            }

            var saved = CredentialStore.SaveSecretKey(secretKey);
            Array.Clear(secretKey);
            DebugLog.Write($"KeySetup: saved={saved}");
            new ToastStatusMessage(saved
                ? "秘密鍵を登録しました。もう一度開いて投稿してください"
                : "登録に失敗しました").Show();
        };
        return settings;
    }

    private static Settings CreatePostSettings()
    {
        var settings = new Settings();
        var content = new TextSetting("content", string.Empty)
        {
            Label = "投稿内容",
            Description = "一行だけ書いてSaveで投稿します",
            Placeholder = "一行だけ書いて投稿",
        };
        settings.Add(content);
        settings.SettingsChanged += (_, _) =>
        {
            DebugLog.Write("Post SettingsChanged");
            var text = content.Value?.Trim();
            content.Value = string.Empty;
            if (string.IsNullOrEmpty(text))
            {
                DebugLog.Write("Post: empty content");
                return;
            }

            var secretKey = CredentialStore.LoadSecretKey();
            if (secretKey is null)
            {
                DebugLog.Write("Post: secret key not found");
                new ToastStatusMessage("秘密鍵が未登録です").Show();
                return;
            }

            // 送信は裏で走らせて、結果をトーストとログで知らせる
            _ = Task.Run(async () =>
            {
                try
                {
                    var result = await NostrPoster.PostAsync(secretKey, text, AppSettings.Relays);
                    DebugLog.Write($"Post: accepted={result.Accepted}/{result.Total} errors={string.Join("; ", result.Errors)}");
                    var message = result.Accepted > 0
                        ? $"投稿しました ({result.Accepted}/{result.Total} リレー)"
                        : $"投稿に失敗しました: {string.Join("; ", result.Errors)}";
                    new ToastStatusMessage(message).Show();
                }
                catch (Exception ex)
                {
                    DebugLog.Write($"Post exception: {ex}");
                    new ToastStatusMessage($"投稿エラー: {ex.Message}").Show();
                }
                finally
                {
                    Array.Clear(secretKey);
                }
            });
        };
        return settings;
    }
}
