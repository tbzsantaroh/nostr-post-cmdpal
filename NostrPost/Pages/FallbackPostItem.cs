using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Nostr;

namespace NostrPost.Pages;

// 検索欄から直接投稿するフォールバック候補。
// クエリが「no 」で始まる場合だけ、その後ろを本文として候補を出す。
// それ以外はTitleを空にして候補を出さない（検索結果を汚さない）。
internal sealed partial class FallbackPostItem : FallbackCommandItem
{
    private readonly DirectPostCommand _postCommand = new();

    public FallbackPostItem()
        : base(new NoOpCommand(), "Nostrへ投稿", "tbzsantaroh.nostr-post-cmdpal.fallback-post")
    {
        Title = string.Empty;
        Subtitle = string.Empty;
        Icon = new IconInfo("\uE713"); // Settings gear (isolation test)
    }

    public override void UpdateQuery(string query)
    {
        const string prefix = "no ";
        if (string.IsNullOrEmpty(query) || !query.StartsWith(prefix, StringComparison.Ordinal))
        {
            Hide();
            return;
        }

        var content = query[prefix.Length..].Trim();
        if (string.IsNullOrEmpty(content))
        {
            Hide();
            return;
        }

        _postCommand.Content = content;
        Command = _postCommand;
        Title = $"Nostrへ投稿: {content}";
        Subtitle = "no";
        Icon = new IconInfo("\uE713");
    }

    private void Hide()
    {
        Command = new NoOpCommand();
        Title = string.Empty;
        Subtitle = string.Empty;
    }
}

// フォールバック候補から直接投稿する実行コマンド。
internal sealed partial class DirectPostCommand : InvokableCommand
{
    public string Content { get; set; } = string.Empty;

    public DirectPostCommand()
    {
        Id = "tbzsantaroh.nostr-post-cmdpal.direct-post";
        Name = "Open";
        Icon = new IconInfo("\uE713"); // Settings gear (isolation test)
    }

    public override CommandResult Invoke()
    {
        var text = Content.Trim();
        DebugLog.Write($"DirectPost Invoke: length={text.Length}");
        if (string.IsNullOrEmpty(text))
        {
            return CommandResult.KeepOpen();
        }

        var secretKey = CredentialStore.LoadSecretKey();
        if (secretKey is null)
        {
            DebugLog.Write("DirectPost: secret key not found");
            new ToastStatusMessage("秘密鍵が未登録です。「no 投稿」から登録してください").Show();
            return CommandResult.KeepOpen();
        }

        _ = Task.Run(async () =>
        {
            try
            {
                var result = await NostrPoster.PostAsync(secretKey, text, AppSettings.Relays);
                DebugLog.Write($"DirectPost: accepted={result.Accepted}/{result.Total} errors={string.Join("; ", result.Errors)}");
                var message = result.Accepted > 0
                    ? $"投稿しました ({result.Accepted}/{result.Total} リレー)"
                    : $"投稿に失敗しました: {string.Join("; ", result.Errors)}";
                new ToastStatusMessage(message).Show();
            }
            catch (Exception ex)
            {
                DebugLog.Write($"DirectPost exception: {ex}");
                new ToastStatusMessage($"投稿エラー: {ex.Message}").Show();
            }
            finally
            {
                Array.Clear(secretKey);
            }
        });

        return CommandResult.GoHome();
    }
}
