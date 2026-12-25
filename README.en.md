# no — One-line Nostr posting for Command Palette

[日本語](README.md)

> [!WARNING]
> **Development stopped**
>
> Installing this version requires enabling Developer Mode and ignoring
> SmartScreen warnings. Those distribution hurdles are too large, so
> development of this Command Palette version has stopped.
>
> The same "no" has moved to a Flow Launcher version:
> [tbzsantaroh/nostr-post-flow](https://github.com/tbzsantaroh/nostr-post-flow)

Press a shortcut key from anywhere and the input box opens — post to Nostr
in the fastest possible way.

This extension was built 100% with generative AI.

## Contents

- [Features](#features)
- [Installation](#installation) (if PowerToys is already installed, skip to [Method A](#method-a-loose-registration-from-the-actions-artifact))
- [Recommended settings](#recommended-settings)
- [Where the key is stored](#where-the-key-is-stored)
- [Usage](#usage)
- [Building](#building)
- [Acknowledgements](#acknowledgements)
- [License](#license)

A PowerToys Command Palette extension that does exactly one thing: type one
line, press Enter, and it posts to Nostr (kind 1). No timeline, no reactions,
no replies.

Open Command Palette and type **`no`**. Selecting it enters posting mode;
type a line and press Enter to post. Relays can be changed from "no の設定"
(no settings).

## Features

- One-line posting only. After posting, Command Palette closes and a toast
  reports the result, e.g. "投稿しました (n/m リレー)" (posted to n of m relays)
- Global hotkey and alias support to open posting mode directly from any app
  (assigned by the user; see "Recommended settings")
- Posting relays editable both in the settings page and in a plain text file
- Body limit of 10,000 characters (guards against accidental pastes).
  Newlines, tabs, and control characters from pasting are replaced with
  spaces. The candidate title is truncated to 80 characters and shows the
  character count
- The secret key is stored in Windows Credential Manager, never in a file

## Installation

Requirements: Windows 11 (or Windows 10 build 19041 or later).

### Installing PowerToys

If PowerToys is already installed, skip this section and start from
[Method A](#method-a-loose-registration-from-the-actions-artifact).

1. Install PowerToys following the
   [official instructions](https://learn.microsoft.com/en-us/windows/powertoys/install):
   search for "PowerToys" in the Microsoft Store, or run in PowerShell:

   ```powershell
   winget install --id Microsoft.PowerToys --source winget
   ```

2. Enable "Command Palette" in PowerToys Settings
3. Check that Command Palette opens (Win+Alt+Space by default)

### Method A: Loose registration from the Actions artifact

1. Run the `build` workflow in this repository's Actions and download the
   `nostr-post-cmdpal-build` artifact. If the browser blocks it as a
   dangerous file, choose "Keep" / download anyway from the downloads list
2. Extract the zip into a new folder (do not overwrite an older version's
   folder)
3. Enable developer mode: Settings → Privacy & security → For developers →
   Developer Mode on (required to register an unsigned package; you can
   turn it off again afterwards)
4. Find the folder containing `AppxManifest.xml` in the extracted files,
   open PowerShell there, and register it:

   ```powershell
   Add-AppxPackage -Register .\AppxManifest.xml
   ```

5. Restart PowerToys
6. Open Command Palette, type `no`, and check that "no" appears

To remove an older registration:
`Get-AppxPackage tbzsantaroh.NostrPost | Remove-AppxPackage`

### Method B: EXE installer

Run the `release-extension` workflow manually in Actions and run
`NostrPost-Setup-<version>-x64.exe` from the `nostr-post-cmdpal-installers`
artifact. The installer is unsigned, so if SmartScreen appears, choose
"More info" → "Run anyway". Restart PowerToys afterwards and check that
"no" appears. If it does not, check `register.log` in the install folder
(`%LocalAppData%\Programs\NostrPost`). Uninstall via Settings → Apps →
Installed apps → "no".

## Recommended settings

The extension cannot preset an alias or a global hotkey. Assign them in
Command Palette settings → Extensions → Installed → no → "no".

- Global hotkey (recommended): `Ctrl+Alt+N`, opens posting mode directly
  from any app
- Alias (recommended): `no` with activation set to "Indirect", so typing
  `no` followed by a space enters posting mode. "Direct" activation is not
  recommended because words starting with `no` and the settings command
  become unsearchable

If the recommended key conflicts with another app or command, pick a
different combination.

## Where the key is stored

On first use, a registration form for the secret key (`nsec1...` or 64-digit
hex) appears instead of the posting form. The key is stored in Windows
Credential Manager and is not written to any file, the same approach as the
posting-only CLI [nos](https://github.com/PlebOne/nos). Note that the input
field cannot be masked, so the key is visible while typing.

Note: a key in Credential Manager can be read by other processes running as
the same Windows user. If that bothers you, use a client with remote signing (NIP-46) instead.

To switch or delete the key, use the context commands (right-click / Ctrl+K)
on the "no の設定" page. Switching pastes another secret key (nsec) and
overwrites the stored one; multiple accounts are not kept. Deletion asks for
confirmation, then removes the key from Windows Credential Manager. You can
also delete it manually by removing `NostrPostCmdPal/nsec` in Windows
Credential Manager. Uninstalling the EXE installer version shows
"Also delete the saved secret key (nsec)" and "Also delete the relay
settings file" checkboxes (both on by default); a silent uninstall deletes
both the key and the relay settings file (`nostr-post-cmdpal.relays.txt`),
following the defaults.

## Usage

1. Open Command Palette (Win+Alt+Space by default)
2. Type `no` and select "no" to enter posting mode
3. On first use, select the key registration item and register your key
4. Open `no` again, type one line, and press Enter to post
5. A toast reports the result, e.g. "投稿しました (n/m リレー)"

Posting relays can be changed, comma-separated, in "no の設定". The defaults are:
`wss://nos.lol`, `wss://relay-jp.nostr.wirednet.jp`, `wss://yabu.me`,
`wss://r.kojira.io`.

Relay settings are stored in `nostr-post-cmdpal.relays.txt` in
the user profile folder (one relay per line; lines starting with `#` are
comments). It is created with the defaults if missing. Saving in the
settings page writes back to this file, and manual edits take effect the
next time the settings page is opened and at posting time. On a machine
where the file already exists, changes to the defaults are not applied
automatically; edit the file by hand.

## Building

GitHub Actions (windows-latest) runs `dotnet build -p:Platform=x64`.
Locally, open the project in Visual Studio Community (free for individual
developers), Deploy, then restart PowerToys.

## Dependencies

- Microsoft.CommandPalette.Extensions (Command Palette extension SDK)
- Shmuelie.WinRTServer (COM server hosting)
- Secp256k1.Net (BIP-340 Schnorr signing)

## Acknowledgements

Thanks to the following projects, which this project learned from:

- [eHagaki](https://github.com/Lokuyow/ehagaki)
- [Rabbit](https://syusui-s.github.io/rabbit/)
- [nos](https://github.com/PlebOne/nos)
- [EverythingCommandPalette](https://github.com/lin-ycv/EverythingCommandPalette)

## License

MIT License. See [LICENSE](LICENSE) for details.
