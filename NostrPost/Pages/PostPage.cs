using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Nostr;

namespace NostrPost.Pages;

// 一行投稿モード。計算ツールの「=」のように、ページに入ってそのまま本文を打てる。
// DynamicListPageのSearchTextを本文として扱い、候補を更新する。Enterで投稿。
// 鍵未登録時は鍵登録ページ（Settingsフォーム方式）へ誘導する。
internal sealed partial class PostPage : DynamicListPage
{
    public PostPage()
    {
        DebugLog.Write("PostPage ctor");
        Id = "tbzsantaroh.nostr-post-cmdpal.post";
        Name = "Open";
        Title = "no";
        Icon = new IconInfo("\uE713");
        PlaceholderText = "投稿する一行を入力";
        ShowDetails = false;
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        RaiseItemsChanged();
    }

    public override IListItem[] GetItems()
    {
        var text = (SearchText ?? string.Empty).Trim();
        DebugLog.Write($"PostPage GetItems: length={text.Length}");

        if (!CredentialStore.HasSecretKey())
        {
            return
            [
                new ListItem(new KeySetupPage())
                {
                    Title = "秘密鍵が未登録です",
                    Subtitle = "選ぶと登録フォームが開きます",
                    Icon = new IconInfo("\uE713"),
                },
            ];
        }

        if (string.IsNullOrEmpty(text))
        {
            return
            [
                new ListItem(new NoOpCommand())
                {
                    Title = "投稿する一行を入力してください",
                    Subtitle = "入力すると投稿候補が出ます。Enterで投稿",
                    Icon = new IconInfo("\uE713"),
                },
            ];
        }

        return
        [
            new ListItem(new DirectPostCommand { Content = text })
            {
                Title = $"Nostrへ投稿: {text}",
                Subtitle = "Enterで投稿",
                Icon = new IconInfo("\uE713"),
            },
        ];
    }
}

// 鍵登録ページ。開くことが確認できているSettingsフォーム方式。
// Settingsはこのページ専用に都度生成し、Providerへ公開しないため、
// ホストによる設定ファイルへの永続化対象にはならない。
// nsecは資格情報マネージャーにのみ保存する。
internal sealed partial class KeySetupPage : ContentPage
{
    public KeySetupPage()
    {
        DebugLog.Write("KeySetupPage ctor");
        Id = "tbzsantaroh.nostr-post-cmdpal.key-setup";
        Name = "Open";
        Title = "秘密鍵の登録";
        Icon = new IconInfo("\uE713");
        Commands = [];
        Details = new Details { Title = "秘密鍵の登録" };
    }

    public override IContent[] GetContent()
    {
        DebugLog.Write("KeySetupPage GetContent start");
        var settings = new Settings();
        var nsec = new TextSetting("nsec", string.Empty)
        {
            Label = "秘密鍵 (nsec1... または64桁hex)",
            Description = "初回設定: Saveで登録します。鍵はWindows資格情報マネージャーに保存され、ファイルには書かれません。コマンドパレット設定でグローバルホットキー（推奨 Ctrl+Alt+N）や別名 no（アクティブ化は「間接」）を割り当てると、投稿モードをすぐ開けます",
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
        return settings.ToContent();
    }
}
