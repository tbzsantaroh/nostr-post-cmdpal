using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Nostr;

namespace NostrPost.Pages;

// 投稿先リレーの設定。
// 正本はユーザープロファイル直下の設定ファイル nostr-post-cmdpal.relays.txt（1行1リレー）。
// 「no の設定」画面はそのファイルの編集画面で、Saveするとファイルへ書き戻す。
// ファイルを手動で書き換えた場合は、次に設定画面を開いたときと投稿時に反映される。
// ファイルが無ければ既定値（eHagakiのFALLBACK_RELAYS）で作成する。
internal static class AppSettings
{
    public static readonly string RelayFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "nostr-post-cmdpal.relays.txt");

    private static readonly TextSetting RelaysSetting = new("relays", string.Join(", ", LoadRelays()))
    {
        Label = "投稿先リレー",
        Description = "カンマ区切りで wss:// から始まるURLを並べる。Saveで設定ファイル nostr-post-cmdpal.relays.txt にも書き戻す",
    };

    public static readonly Settings Settings = Create();

    private static Settings Create()
    {
        var settings = new Settings();
        settings.Add(RelaysSetting);
        settings.SettingsChanged += (_, _) =>
        {
            var relays = SplitRelays(RelaysSetting.Value);
            if (relays.Length > 0)
            {
                SaveRelays(relays);
            }
        };
        return settings;
    }

    // 設定画面を開く前に、ファイル側の最新値を画面へ反映する
    public static void RefreshFromFile()
    {
        RelaysSetting.Value = string.Join(", ", LoadRelays());
    }

    // 投稿時に使うリレー。毎回ファイルを読むので手動編集がすぐ効く
    public static string[] Relays => LoadRelays();

    private static string[] LoadRelays()
    {
        try
        {
            if (!File.Exists(RelayFilePath))
            {
                SaveRelays(NostrPoster.DefaultRelays);
                return NostrPoster.DefaultRelays;
            }

            var relays = File.ReadAllLines(RelayFilePath)
                .Select(line => line.Trim())
                .Where(line => line.Length > 0 && !line.StartsWith('#'))
                .ToArray();
            return relays.Length > 0 ? relays : NostrPoster.DefaultRelays;
        }
        catch (Exception)
        {
            return NostrPoster.DefaultRelays;
        }
    }

    private static void SaveRelays(string[] relays)
    {
        try
        {
            var lines = new[]
            {
                "# no (Nostr一行投稿) 投稿先リレー。1行に1つ、wss:// から始まるURLを書く。",
                "# 「no の設定」画面でSaveするとこのファイルも書き換わる。",
            }.Concat(relays);
            File.WriteAllLines(RelayFilePath, lines);
        }
        catch (Exception)
        {
        }
    }

    private static string[] SplitRelays(string? value) =>
        (value ?? string.Empty)
            .Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

internal sealed partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        Id = "tbzsantaroh.nostr-post-cmdpal.settings";
        Name = "Open";
        Title = "no の設定";
        Icon = new IconInfo("\uE713"); // Settings gear
        Commands =
        [
            new CommandContextItem(new KeySetupPage(replacing: true))
            {
                Title = "秘密鍵を切り替える（別のnsecを貼り付け）",
            },
            new CommandContextItem(new DeleteSecretKeyCommand())
            {
                Title = "保存した秘密鍵を削除",
            },
            new CommandContextItem(new OpenUrlCommand("https://github.com/tbzsantaroh/nostr-post-cmdpal"))
            {
                Title = "GitHubリポジトリを開く",
            },
        ];
        Details = new Details { Title = "no の設定" };
    }

    public override IContent[] GetContent()
    {
        AppSettings.RefreshFromFile();
        return
        [
            .. AppSettings.Settings.ToContent(),
            new MarkdownContent(
                "秘密鍵の切り替えと削除は、このページのコンテキストコマンド"
                + "（右クリック／Ctrl+K）から行えます。切り替えは別のnsecを貼り付けて"
                + "上書き保存する形で、複数アカウントは保持しません。\n\n"
                + "[GitHubリポジトリ](https://github.com/tbzsantaroh/nostr-post-cmdpal)"),
        ];
    }
}

// 保存済み秘密鍵の削除。誤操作防止に確認ダイアログを挟む。
internal sealed partial class DeleteSecretKeyCommand : InvokableCommand
{
    public DeleteSecretKeyCommand()
    {
        Id = "tbzsantaroh.nostr-post-cmdpal.delete-secret-key";
        Name = "保存した秘密鍵を削除";
        Icon = new IconInfo("\uE713");
    }

    public override CommandResult Invoke()
    {
        if (!CredentialStore.HasSecretKey())
        {
            new ToastStatusMessage("保存された秘密鍵はありません").Show();
            return CommandResult.KeepOpen();
        }

        return CommandResult.Confirm(new ConfirmationArgs
        {
            Title = "保存した秘密鍵を削除しますか？",
            Description = "Windows資格情報マネージャーから秘密鍵を削除します。削除後は投稿できなくなり、再び使うには登録し直しが必要です。",
            PrimaryCommand = new AnonymousCommand(() =>
            {
                var deleted = CredentialStore.DeleteSecretKey();
                new ToastStatusMessage(deleted
                    ? "秘密鍵を削除しました"
                    : "秘密鍵の削除に失敗しました").Show();
            })
            {
                Name = "削除する",
                Result = CommandResult.KeepOpen(),
            },
            IsPrimaryCommandCritical = true,
        });
    }
}
