# Installing

Triforge is a portable program: one folder, with no installer. Everything it keeps (profiles, saves, mods, settings,
game data) stays in that folder.

Download: [the latest release](https://github.com/Lejiww/Triforge/releases/latest)

> **Note:** Paths in this guide are written with `\`, as on Windows. On Linux and macOS, read `/`.

## Which archive

| System | Archive | What the system needs |
|---|---|---|
| Windows 10 or 11 (x64) | `Triforge-<version>-win-x64.zip` | WebView2, the system's web view, for the launcher's window. |
| Linux (x64) | `Triforge-<version>-linux-x64.tar.gz` | WebKitGTK (`libwebkit2gtk-4.1`) for the launcher's window. Most desktops have it. |
| macOS, Intel | `Triforge-<version>-osx-x64.tar.gz` | Nothing to install. |
| macOS, Apple silicon | `Triforge-<version>-osx-arm64.tar.gz` | Nothing to install. |

No .NET runtime has to be installed on any system: the programs carry their own.

`SHA256SUMS.txt`, beside the archives, holds the SHA-256 of each archive (see
[Checking the download](#checking-the-download)).

## Unpacking

Each archive holds one folder, `Triforge`.

1. Download the archive for your system.
2. Unpack it. On Windows, use "Extract All" on the zip. On Linux and macOS:

   ```sh
   tar -xzf Triforge-<version>-linux-x64.tar.gz
   ```

3. Put the `Triforge` folder where you can write: your user folder, another drive, a USB disk. Do not put it in
   `Program Files`, `/opt` or the `Applications` folder: Triforge writes your profiles, saves and settings into its
   own folder.

What the folder holds:

| In the folder | What it is |
|---|---|
| `Launcher\` | The launcher, the program you start. |
| `Triforge.exe` (`Triforge` on Linux and macOS) | The game. The launcher starts it. |
| `Editor\` | The GD Editor, opened from the launcher's Tools page. |
| `Triforge.Server` | The dedicated server (see [Dedicated server](Dedicated-Server)). |
| `DevPanel\`, `ModKit\` | Windows only: tools for making mods. |
| `README.txt`, `LICENSE.txt`, `THIRD-PARTY-NOTICES.txt` | How to start, the license, the notices of the work Triforge is built on. |

No mod and nothing of the original game comes in the archive.

## Starting

| System | Start |
|---|---|
| Windows | `Launcher\TriforgeLauncher.exe` |
| Linux | `Launcher/TriforgeLauncher` |
| macOS | `Launcher/TriforgeLauncher` |

Always start the launcher. The game started alone does not play: it shows a message with an "Open the launcher"
button.

The first start is described in [First start and your ROM](First-Start-and-Your-ROM).

## Unsigned programs

Triforge's programs are not signed, so Windows and macOS warn about them the first times.

### Windows SmartScreen

Windows may show "Windows protected your PC" for an unknown program. Choose "More info", then "Run anyway".

### macOS Gatekeeper

macOS refuses to open the programs until you allow them. Either:

- open System Settings > Privacy & Security and choose "Open Anyway" for the program macOS has just blocked; or
- remove the quarantine mark from the whole folder in a terminal, from the folder that holds `Triforge`:

  ```sh
  xattr -dr com.apple.quarantine Triforge
  ```

The command covers the launcher, the game, the GD Editor and the server at once.

## Checking the download

Compute the SHA-256 of the archive you downloaded and compare it with its line in `SHA256SUMS.txt`. The two must be
the same; upper or lower case does not matter.

Windows (PowerShell):

```powershell
Get-FileHash .\Triforge-<version>-win-x64.zip -Algorithm SHA256
```

Linux:

```sh
sha256sum Triforge-<version>-linux-x64.tar.gz
```

macOS:

```sh
shasum -a 256 Triforge-<version>-osx-arm64.tar.gz
```

If they differ, the download is incomplete or is not the published file: delete it and download it again from the
releases page.

## Moving Triforge

Close the launcher and the game, then move the whole `Triforge` folder. Nothing else has to be moved: profiles,
saves, mods, settings and game data are inside it.

## Updating to another version

Everything of yours is inside the `Triforge` folder, in two places:

| Folder | What it holds |
|---|---|
| `Profiles\` | Every profile: its mods, saves, settings and backups. |
| `LauncherData\` | The launcher's own files: the mod library, your ROMs and the game data made from them, the launcher's settings, the removed things. |

Keep a copy of these two folders before changing version.

What Triforge does by itself after a change of version:

- Game data is made again from the ROM the launcher kept, when a version of Triforge makes it another way. You are
  not asked for your ROM again.
- A mod made for an older or a newer modding API does not load, and the game says which of the two it is (see
  [Troubleshooting](Troubleshooting#a-mod-does-not-load)).

## Removing Triforge

Delete the `Triforge` folder. Your profiles, saves, mods, settings and game data go with it. Files you exported
yourself (a shared profile, exported game files) stay where you saved them.
