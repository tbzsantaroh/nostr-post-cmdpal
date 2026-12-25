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
        var content = PostContent.Normalize(SearchText);
        var text = content.Text;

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

        if (!content.IsValid)
        {
            return
            [
                new ListItem(new NoOpCommand())
                {
                    Title = content.Error!,
                    Subtitle = text.Length == 0
                        ? "入力すると投稿候補が出ます。Enterで投稿"
                        : "短くすると投稿できます",
                    Icon = new IconInfo("\uE713"),
                },
            ];
        }

        return
        [
            new ListItem(new DirectPostCommand { Content = text })
            {
                Title = $"Nostrへ投稿: {PostContent.TitleFor(text)}",
                Subtitle = $"Enterで投稿（{content.Length:N0}文字）",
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
    // replacing=true のときは「no の設定」からの切り替え。
    // マルチアカウント保持ではなく、資格情報マネージャーの既存値を上書きする。
    private readonly bool _replacing;

    public KeySetupPage(bool replacing = false)
    {
        _replacing = replacing;
        Id = replacing
            ? "tbzsantaroh.nostr-post-cmdpal.key-replace"
            : "tbzsantaroh.nostr-post-cmdpal.key-setup";
        Name = "Open";
        Title = replacing ? "秘密鍵の切り替え" : "秘密鍵の登録";
        Icon = new IconInfo("\uE713");
        Commands = [];
        Details = new Details { Title = Title };
    }

    public override IContent[] GetContent()
    {
        var settings = new Settings();
        var nsec = new TextSetting("nsec", string.Empty)
        {
            Label = "秘密鍵 (nsec1... または64桁hex)",
            Description = _replacing
                ? "別の秘密鍵を貼り付けてSaveすると、保存済みの鍵を上書きして切り替えます（複数アカウントの保持はしません）。鍵はWindows資格情報マネージャーに保存され、ファイルには書かれません。入力欄はパスワード形式にできないため、入力中は画面に見えます"
                : "初回設定: Saveで登録します。鍵はWindows資格情報マネージャーに保存され、ファイルには書かれません。コマンドパレット設定でグローバルホットキー（推奨 Ctrl+Alt+N）や別名 no（アクティブ化は「間接」）を割り当てると、投稿モードをすぐ開けます",
            Placeholder = "nsec1...",
        };
        settings.Add(nsec);
        settings.SettingsChanged += (_, _) =>
        {
            var text = nsec.Value;
            nsec.Value = string.Empty;
            var secretKey = string.IsNullOrWhiteSpace(text) ? null : Bech32.ParseSecretKey(text.Trim());
            if (secretKey is null)
            {
                new ToastStatusMessage("秘密鍵の形式が正しくありません").Show();
                return;
            }

            var saved = CredentialStore.SaveSecretKey(secretKey);
            Array.Clear(secretKey);
            new ToastStatusMessage(saved
                ? _replacing
                    ? "秘密鍵を切り替えました"
                    : "秘密鍵を登録しました。もう一度開いて投稿してください"
                : _replacing
                    ? "切り替えに失敗しました"
                    : "登録に失敗しました").Show();
        };
        return settings.ToContent();
    }
}
