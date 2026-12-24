using System.Text.Json.Nodes;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Nostr;

namespace NostrPost.Pages;

// 一行投稿フォーム。鍵が未登録なら、まず鍵登録フォームを出す。
internal sealed partial class PostPage : ContentPage
{
    public PostPage()
    {
        Name = "Post";
        Title = "no";
        Icon = new IconInfo("\uE70F"); // Edit
    }

    // 切り分け用簡易ログ。秘密鍵の値は書かない。
    private static void Log(string message)
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), "nostr-post-cmdpal.log");
            File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}\n");
        }
        catch
        {
            // ログ失敗で本処理を止めない
        }
    }

    public override IContent[] GetContent()
    {
        Log("GetContent start");
        try
        {
            var hasKey = CredentialStore.HasSecretKey();
            Log($"HasSecretKey={hasKey}");
            FormContent form = hasKey ? new PostForm() : new KeySetupForm();
            Log($"form created: {form.GetType().Name}");
            var status = hasKey ? "鍵登録済み" : "鍵未登録";
            return [new MarkdownContent($"状態: {status}"), form];
        }
        catch (Exception ex)
        {
            Log($"exception: {ex}");
            return [new MarkdownContent($"# エラー\n\n```\n{ex}\n```")];
        }
    }
}

internal sealed partial class PostForm : FormContent
{
    public PostForm()
    {
        TemplateJson = """
        {
            "$schema": "http://adaptivecards.io/schemas/adaptive-card.json",
            "type": "AdaptiveCard",
            "version": "1.6",
            "body": [
                {
                    "type": "Input.Text",
                    "id": "content",
                    "label": "投稿内容",
                    "placeholder": "一行だけ書いて投稿",
                    "isRequired": true,
                    "errorMessage": "本文が空です"
                }
            ],
            "actions": [
                {
                    "type": "Action.Submit",
                    "title": "投稿する",
                    "data": { "id": "post" }
                }
            ]
        }
        """;
        DataJson = "{}";
    }

    public override CommandResult SubmitForm(string payload)
    {
        var input = JsonNode.Parse(payload)?.AsObject();
        var content = input?["content"]?.GetValue<string>()?.Trim();
        if (string.IsNullOrEmpty(content))
        {
            return CommandResult.KeepOpen();
        }

        var secretKey = CredentialStore.LoadSecretKey();
        if (secretKey is null)
        {
            new ToastStatusMessage("秘密鍵が未登録です").Show();
            return CommandResult.KeepOpen();
        }

        // 送信は裏で走らせて、結果をトーストで知らせる
        _ = Task.Run(async () =>
        {
            try
            {
                var result = await NostrPoster.PostAsync(secretKey, content, AppSettings.Relays);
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

        return CommandResult.GoHome();
    }
}

internal sealed partial class KeySetupForm : FormContent
{
    public KeySetupForm()
    {
        TemplateJson = """
        {
            "$schema": "http://adaptivecards.io/schemas/adaptive-card.json",
            "type": "AdaptiveCard",
            "version": "1.6",
            "body": [
                {
                    "type": "TextBlock",
                    "text": "初回設定: 秘密鍵 (nsec1... または64桁hex) を登録します。鍵はWindows資格情報マネージャーに保存され、ファイルには書かれません。",
                    "wrap": true
                },
                {
                    "type": "Input.Text",
                    "id": "nsec",
                    "label": "秘密鍵",
                    "style": "password",
                    "isRequired": true,
                    "errorMessage": "秘密鍵を入力してください"
                }
            ],
            "actions": [
                {
                    "type": "Action.Submit",
                    "title": "登録する",
                    "data": { "id": "setup" }
                }
            ]
        }
        """;
        DataJson = "{}";
    }

    public override CommandResult SubmitForm(string payload)
    {
        var input = JsonNode.Parse(payload)?.AsObject();
        var text = input?["nsec"]?.GetValue<string>();
        var secretKey = text is null ? null : Bech32.ParseSecretKey(text);
        if (secretKey is null)
        {
            new ToastStatusMessage("秘密鍵の形式が正しくありません").Show();
            return CommandResult.KeepOpen();
        }

        var saved = CredentialStore.SaveSecretKey(secretKey);
        Array.Clear(secretKey);
        new ToastStatusMessage(saved ? "秘密鍵を登録しました。もう一度開いて投稿してください" : "登録に失敗しました").Show();
        return CommandResult.GoHome();
    }
}
