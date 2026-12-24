using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NostrPost.Pages;

namespace NostrPost;

public partial class NostrPostCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;

    public NostrPostCommandsProvider()
    {
        DisplayName = "no";
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");

        _commands = [
            new CommandItem(new PostPage()) { Title = "no" },
            new CommandItem(new SettingsPage()) { Title = "no の設定" },
        ];
    }

    public override ICommandItem[] TopLevelCommands() => _commands;
}
