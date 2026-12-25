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

        var content = PostContent.Normalize(query[prefix.Length..]);
        if (!content.IsValid)
        {
            if (content.Text.Length == 0)
            {
                Hide();
                return;
            }

            Command = new NoOpCommand();
            Title = content.Error;
            Subtitle = "no";
            Icon = new IconInfo("\uE713");
            return;
        }

        _postCommand.Content = content.Text;
        Command = _postCommand;
        Title = $"Nostrへ投稿: {PostContent.TitleFor(content.Text)}";
        Subtitle = $"no（{content.Length:N0}文字）";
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
        var content = PostContent.Normalize(Content);
        if (!content.IsValid)
        {
            new ToastStatusMessage(content.Error ?? "投稿できません").Show();
            return CommandResult.KeepOpen();
        }

        var text = content.Text;

        var secretKey = CredentialStore.LoadSecretKey();
        if (secretKey is null)
        {
            new ToastStatusMessage("秘密鍵が未登録です。「no 投稿」から登録してください").Show();
            return CommandResult.KeepOpen();
        }

        _ = Task.Run(async () =>
        {
            try
            {
                var result = await NostrPoster.PostAsync(secretKey, text, AppSettings.Relays);
                var message = result.Accepted > 0
                    ? $"投稿しました ({result.Accepted}/{result.Total} リレー)"
                    : $"投稿に失敗しました: {string.Join("; ", result.Errors)}";
                new ToastStatusMessage(message).Show();
            }
            catch (Exception ex)
            {
                new ToastStatusMessage($"投稿エラー: {ex.Message}").Show();
            }
            finally
            {
                Array.Clear(secretKey);
            }
        });

        // 送信は非同期で続行し、パレットは閉じる。結果はトーストで知らせる
        return CommandResult.Dismiss();
    }
}
