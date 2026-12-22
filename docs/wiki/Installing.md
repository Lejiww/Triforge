# Installing

Triforge runs on Windows, Linux, macOS and Android. On a computer it is one folder: everything it keeps (profiles,
saves, mods, settings, game data) stays in it. On Windows a setup makes that folder for you.

Download: [the latest release](https://github.com/Lejiww/Triforge/releases/latest)

> **Note:** Paths in this guide are written with `\`, as on Windows. On Linux and macOS, read `/`.

## Which file

| System | File | What the system needs |
|---|---|---|
| Windows 10 or 11 (64 bits) | `Triforge-<version>-win-x64-setup.exe`, or the portable `Triforge-<version>-win-x64.zip` | WebView2, the system's web view, for the launcher's window. The setup installs it if it is missing. |
| Windows 10 (32 bits) | `Triforge-<version>-win-x86-setup.exe`, or the portable `Triforge-<version>-win-x86.zip` | The same. |
| Linux (x64) | `Triforge-<version>-linux-x64.tar.gz` | A recent system (Ubuntu 24.04, Debian 13, Fedora 39 or later), with WebKitGTK (`libwebkit2gtk-4.1-0`) and `libnotify4` for the launcher's window. Most desktops have them. |
| macOS, Intel | `Triforge-<version>-osx-x64.tar.gz` | Nothing to install. |
| macOS, Apple silicon | `Triforge-<version>-osx-arm64.tar.gz` | Nothing to install. |
| Android 8 or later | `Triforge-<version>-android.apk` | A 64-bit phone or tablet. See [On Android](#on-android). |

No .NET runtime has to be installed on any system: the programs carry their own.

`SHA256SUMS.txt`, beside the archives, holds the SHA-256 of each file (see
[Checking the download](#checking-the-download)).

## With the Windows setup

Start the setup and follow it. It installs Triforge for you alone, without an administrator's password, in
`%LOCALAPPDATA%\Programs\Triforge` (you may choose another folder where you can write), and makes a shortcut to the
launcher. A newer setup started over it updates Triforge and keeps your profiles, saves, mods and settings.

## Unpacking

Each archive holds one folder, `Triforge`.

1. Download the archive for your system (on Windows, the portable zip).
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

## On Android

1. Download the `.apk` on the phone and open it. Android asks you to allow your browser or your file manager to
   install apps: allow it, then install.
2. Open Triforge. It is the same launcher as on a computer: give it your ROM, choose a profile, press **Play**.

The game shows a controller on the screen: the cross, A B X Y, L and R, Select and Start. The button with three bars,
or the phone's Back button, opens the game's menu, whose last line goes back to the launcher. Connect a controller
(Bluetooth or USB) and the buttons leave the screen.

What differs from a computer:

- The GD Editor, the dedicated server and the tools for making mods are on computers only. A game made with the GD
  Editor and shared as a file is played on Android as well.
- Triforge's files are inside the app, where other apps cannot reach. Use the launcher's Share and Export to take a
  profile or game files out. A mod that asks you to put files in its folder cannot be given any there.
- The HD effects ask much of a phone. If the game slows down, turn some off in the profile's options.
- **Removing the app removes your profiles and saves**: export them first. Installing a newer `.apk` over it keeps them.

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

(for a setup, the portable zip or the `.apk`, put that file's name instead)

If they differ, the download is incomplete or is not the published file: delete it and download it again from the
releases page.

## Moving Triforge

A portable copy: close the launcher and the game, then move the whole `Triforge` folder. Nothing else has to be moved: profiles,
saves, mods, settings and game data are inside it.

## Updating to another version

With the Windows setup or on Android, install the new version over the old one.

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

Installed with the Windows setup: uninstall Triforge in Windows' settings. Your profiles, saves, mods and settings stay
in its folder; delete that folder too if you no longer want them.

A portable copy: delete the `Triforge` folder. Your profiles, saves, mods, settings and game data go with it. Files you exported
yourself (a shared profile, exported game files) stay where you saved them.
