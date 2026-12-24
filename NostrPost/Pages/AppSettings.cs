using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Nostr;

namespace NostrPost.Pages;

// リレー一覧だけの設定。カンマ区切りで wss:// を並べる。
internal static class AppSettings
{
    public static readonly Settings Settings = Create();

    private static Settings Create()
    {
        var settings = new Settings();
        settings.Add(new TextSetting("relays", string.Join(", ", NostrPoster.DefaultRelays))
        {
            Label = "投稿先リレー",
            Description = "カンマ区切りで wss:// から始まるURLを並べる",
        });
        return settings;
    }

    public static string[] Relays =>
        (Settings.GetSetting<string>("relays") ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

internal sealed partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        Id = "tbzsantaroh.nostr-post-cmdpal.settings";
        Name = "Open";
        Title = "no の設定";
        Icon = new IconInfo("\uE713"); // Settings gear
        Commands = [];
        Details = new Details { Title = "no の設定" };
    }

    public override IContent[] GetContent() => AppSettings.Settings.ToContent();
}
