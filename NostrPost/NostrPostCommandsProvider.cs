using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Pages;

namespace NostrPost;

public partial class NostrPostCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;
    private readonly IFallbackCommandItem[] _fallbacks;

    public NostrPostCommandsProvider()
    {
        DebugLog.Write("CommandsProvider ctor start");
        Id = "tbzsantaroh.nostr-post-cmdpal";
        // DisplayNameとコマンドTitleが両方「no」で重なっていたため分離（0.1.9.0切り分け）
        DisplayName = "Nostr一行投稿";
        Icon = new IconInfo("\uE713"); // Settings gear (isolation test)

        _commands = [
            new CommandItem(new PostPage()) { Title = "no 投稿" },
            new CommandItem(new SettingsPage()) { Title = "no の設定" },
            // 切り分け用: ページ遷移なしの実行系が動くか確認する
            new CommandItem(new TestCommand()) { Title = "no テスト" },
        ];
        _fallbacks = [new FallbackPostItem()];
        DebugLog.Write("CommandsProvider ctor done");
    }

    public override ICommandItem[] TopLevelCommands() => _commands;

    public override IFallbackCommandItem[] FallbackCommands() => _fallbacks;

    // ホストがID経由でページ/コマンドを解決する経路に備える（既定はnull）
    public override ICommand? GetCommand(string id)
    {
        foreach (var item in _commands)
        {
            if (item.Command is ICommand command && command.Id == id)
            {
                DebugLog.Write($"GetCommand hit: {id}");
                return command;
            }
        }
        DebugLog.Write($"GetCommand miss: {id}");
        return null;
    }
}
