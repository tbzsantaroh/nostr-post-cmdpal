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
- [Status](#status-as-of-2026-12-26)
- [Installation](#installation) (if PowerToys is already installed, skip to [Method A](#method-a-loose-registration-from-the-actions-artifact-confirmed-working))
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
- The client tag `["client", "no_cmdpal"]` will be added at final submission (empty during testing)
- The secret key is stored in Windows Credential Manager, never in a file

## Status (as of 2026-12-26)

- Development stopped; see the notice at the top for the reason and the
  Flow Launcher version it moved to
- With loose MSIX registration (developer mode), key registration, posting,
  visibility on Rabbit's Japanese timeline, the global hotkey, and closing
  after posting are all confirmed on a real device
- The EXE installer build is still being verified. It was not discovered by
  Command Palette, so the installer now also performs loose registration
  (0.1.27.0 and later), but that has not been confirmed on a device yet
- Not yet submitted to WinGet (manifest drafts are prepared). The installer
  is self-contained and about 112 MB

## Installation

Requirements: Windows 11 (or Windows 10 build 19041 or later).

### Installing PowerToys

If PowerToys is already installed, skip this section and start from
[Method A](#method-a-loose-registration-from-the-actions-artifact-confirmed-working).

1. Install PowerToys following the
   [official instructions](https://learn.microsoft.com/en-us/windows/powertoys/install):
   search for "PowerToys" in the Microsoft Store, or run in PowerShell:

   ```powershell
   winget install --id Microsoft.PowerToys --source winget
   ```

2. Enable "Command Palette" in PowerToys Settings
3. Check that Command Palette opens (Win+Alt+Space by default)

### Method A: Loose registration from the Actions artifact (confirmed working)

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

5. Restart PowerToys (verify after a restart, not after Reload)
6. Open Command Palette, type `no`, and check that "no" appears

To remove an older registration:
`Get-AppxPackage tbzsantaroh.NostrPost | Remove-AppxPackage`

### Method B: EXE installer (being verified)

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
the same Windows user. That is the trade-off of keeping a key on the PC; if
that bothers you, use a client with remote signing (NIP-46) instead.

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
   (testing with a throwaway account is recommended)
4. Open `no` again, type one line, and press Enter to post
5. A toast reports the result, e.g. "投稿しました (n/m リレー)"

Posting relays can be changed, comma-separated, in "no の設定". The defaults
match eHagaki/Rabbit (the four relays confirmed to show up on Rabbit's
Japanese timeline on a real device):
`wss://nos.lol`, `wss://relay-jp.nostr.wirednet.jp`, `wss://yabu.me`,
`wss://r.kojira.io`.

The source of truth for relay settings is `nostr-post-cmdpal.relays.txt` in
the user profile folder (one relay per line; lines starting with `#` are
comments). It is created with the defaults if missing. Saving in the
settings page writes back to this file, and manual edits take effect the
next time the settings page is opened and at posting time. On a machine
where the file already exists, changes to the defaults are not applied
automatically; edit the file by hand.

The settings page also links to this GitHub repository.

## Building

GitHub Actions (windows-latest) runs `dotnet build -p:Platform=x64`.
Locally, open the project in Visual Studio Community (free for individual
developers), Deploy, then restart PowerToys.

The icon source is `NostrPost/Assets/icon-source.webp.b64` (base64 text).
Per-size PNGs and `app.ico` are generated from it by
`scripts/generate-assets.py` (requires Pillow; generated files are not kept
in the repository).

## EXE installer for WinGet

Following the official guide (Publish a Command Palette extension to
WinGet), an unpackaged (`WindowsPackageType=None`) + Inno Setup build is
prepared, switchable with `-p:Unpackaged=true` alongside the MSIX build.
However, Command Palette discovers extensions only through the appExtension
declaration of an installed MSIX package, so registry COM registration
alone is not discovered. The installer therefore also performs loose
registration (which requires developer mode and may be rejected in WinGet
review).

- `NostrPost/setup-template.iss`: Inno Setup script (registers the COM
  CLSID under `HKCU\SOFTWARE\Classes\CLSID\...` and runs loose registration)
- `NostrPost/build-exe.ps1`: builds the x64 / arm64 EXE installers
- `packaging/release-extension.yml`: Actions workflow draft (add it manually
  as `.github/workflows/release-extension.yml`)
- `packaging/winget/`: WinGet manifest drafts (tagged
  `windows-commandpalette-extension`; fill in SHA256 before submitting)

## Not yet verified

- Real-device install and posting with the EXE installer (including loose
  registration)
- WinGet submission (preparation only)

## Dependencies

- Microsoft.CommandPalette.Extensions (Command Palette extension SDK)
- Shmuelie.WinRTServer (COM server hosting)
- Secp256k1.Net (BIP-340 Schnorr signing)

## Acknowledgements

This project was built with reference to the following projects. Thank you.

- [eHagaki](https://github.com/Lokuyow/ehagaki): posting flow, default
  relays, character-count handling, and the client tag approach
- [Rabbit](https://syusui-s.github.io/rabbit/): verifying visibility on the
  Japanese timeline
- [nos](https://github.com/PlebOne/nos): storing the key in Windows
  Credential Manager
- [EverythingCommandPalette](https://github.com/lin-ycv/EverythingCommandPalette)
  and other Command Palette extensions: extension structure and distribution

## License

MIT License. See [LICENSE](LICENSE) for details.
