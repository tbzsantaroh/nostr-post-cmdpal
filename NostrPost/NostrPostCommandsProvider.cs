using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Pages;

namespace NostrPost;

public partial class NostrPostCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;

    public NostrPostCommandsProvider()
    {
        DebugLog.Write("CommandsProvider ctor start");
        Id = "tbzsantaroh.nostr-post-cmdpal";
        DisplayName = "no";
        Icon = new IconInfo("\uE70F"); // Edit

        _commands = [
            new CommandItem(new MainPage()) { Title = "no" },
            new CommandItem(new SettingsPage()) { Title = "no の設定" },
        ];
        DebugLog.Write("CommandsProvider ctor done");
    }

    public override ICommandItem[] TopLevelCommands() => _commands;
}
