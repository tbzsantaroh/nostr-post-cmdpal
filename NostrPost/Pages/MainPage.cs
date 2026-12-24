using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace NostrPost.Pages;

// 公式テンプレート構成: トップレベルはListPage 1件で、
// 下位コマンド（投稿・設定）はGetItems()で返す。
internal sealed partial class MainPage : ListPage
{
    public MainPage()
    {
        DebugLog.Write("MainPage ctor");
        Id = "tbzsantaroh.nostr-post-cmdpal.main";
        Name = "Open";
        Title = "no";
        Icon = new IconInfo("\uE70F"); // Edit
        ShowDetails = false;
        PlaceholderText = "Search";
    }

    public override IListItem[] GetItems()
    {
        DebugLog.Write("MainPage GetItems start");
        IListItem[] items =
        [
            new ListItem(new PostPage()) { Title = "投稿する" },
            new ListItem(new SettingsPage()) { Title = "no の設定" },
        ];
        DebugLog.Write("MainPage GetItems done");
        return items;
    }
}
