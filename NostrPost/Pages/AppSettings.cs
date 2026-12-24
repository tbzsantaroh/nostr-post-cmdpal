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
            new MarkdownContent("[GitHubリポジトリ](https://github.com/tbzsantaroh/nostr-post-cmdpal)"),
        ];
    }
}
