using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace NostrPost.Pages;

// 切り分け用: ページ遷移を伴わない実行系コマンドが動くか確認する。
// 押すとトースト「テスト」を出すだけ。原因が判明したら削除する。
internal sealed partial class TestCommand : InvokableCommand
{
    public TestCommand()
    {
        Id = "tbzsantaroh.nostr-post-cmdpal.test";
        Name = "Open";
        Icon = new IconInfo("\uE713"); // Settings gear (isolation test)
    }

    public override CommandResult Invoke()
    {
        DebugLog.Write("TestCommand Invoke");
        new ToastStatusMessage("テスト").Show();
        return CommandResult.KeepOpen();
    }
}
