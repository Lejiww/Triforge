# Installing

Triforge runs on Windows, Linux, SteamOS, macOS and Android. Take the file made for your system, install it, and start
Triforge: it asks for your ROM of the game.

Download: [the latest release](https://github.com/Lejiww/Triforge/releases/latest)

> **Note:** Paths in this guide are written with `\`, as on Windows. On Linux and macOS, read `/`.

## Which file

| System | File | What the system needs |
|---|---|---|
| Windows 10 or 11 (64 bits) | `Triforge-<version>-win-x64-setup.exe`, or the portable `Triforge-<version>-win-x64.zip` | WebView2, the system's web view, for the launcher's window. The setup installs it if it is missing. |
| Windows 10 (32 bits) | `Triforge-<version>-win-x86-setup.exe`, or the portable `Triforge-<version>-win-x86.zip` | The same. |
| Linux (x64), any distribution | `Triforge-<version>-linux-x64.flatpak` | Flatpak. The file brings the rest. |
| Linux (x64), one file to start, nothing to install | `Triforge-<version>-linux-x64.AppImage` | A system of 2022 or later (Ubuntu 22.04, Debian 12, Fedora 36, Arch...). The file brings the rest. |
| SteamOS (Steam Deck) | `Triforge-<version>-linux-x64.flatpak`, or `Triforge-<version>-linux-x64.AppImage` | Nothing: SteamOS has Flatpak, and starts an AppImage as it is. |
| Linux (x64), without Flatpak | `Triforge-<version>-linux-x64.tar.gz` | A recent system (Ubuntu 24.04, Debian 13, Fedora 39 or later), with WebKitGTK (`libwebkit2gtk-4.1-0`) and `libnotify4` for the launcher's window, and OpenSSL 3. Most desktops have them; the newest Arch has OpenSSL 4 only: take the AppImage there. |
| macOS, Apple silicon (M1 and later) | `Triforge-<version>-osx-arm64.tar.gz` | macOS 14 or later. |
| macOS, Intel | `Triforge-<version>-osx-x64.tar.gz` | macOS 14 or later. |
| Android 8 or later | `Triforge-<version>-android.apk` | A 64-bit phone or tablet. See [On Android](#on-android). |

No .NET runtime has to be installed on any system: the programs carry their own.

`SHA256SUMS.txt`, beside the archives, holds the SHA-256 of each file (see
[Checking the download](#checking-the-download)).

## On Windows

**With the setup.** Start it and follow it. It installs Triforge for you alone, without an administrator's password,
in `%LOCALAPPDATA%\Programs\Triforge` (you may choose another folder), and makes a shortcut to the launcher.

**With the portable zip.** Choose "Extract All" on the zip and put the `Triforge` folder where you like: your user
folder, another drive, a USB disk. Start `Launcher\TriforgeLauncher.exe`.

The programs are not signed: the first time, Windows may show "Windows protected your PC". Choose "More info", then
"Run anyway".

## On Linux

**With Flatpak.** Open the `.flatpak` file with your software center, or in a terminal:

```sh
flatpak install --user ./Triforge-<version>-linux-x64.flatpak
```

Flatpak fetches what Triforge runs on, from Flathub, the first time. Then start Triforge from your applications' menu,
or with `flatpak run io.github.lejiww.triforge`.

**With the AppImage.** It is the whole of Triforge in one file. Allow it to run (the file's properties, Permissions,
or the first line below), then open it:

```sh
chmod +x Triforge-<version>-linux-x64.AppImage
./Triforge-<version>-linux-x64.AppImage
```

**With the archive.** Unpack it, then start `Launcher/TriforgeLauncher`:

```sh
tar -xzf Triforge-<version>-linux-x64.tar.gz
./Triforge/Launcher/TriforgeLauncher
```

## On SteamOS

1. In Desktop Mode, download the `.flatpak` file and open it: Discover installs it.
2. Start Triforge from the applications' menu and give it your ROM. The choice of a file is easier in Desktop Mode, with
   the trackpad.
3. To play in Gaming Mode, right-click Triforge in the applications' menu and choose "Add to Steam".

While you play, the launcher closes, so that the controller is the game's alone; it opens again when the game ends. In the
launcher's Settings, "While playing" keeps it open, or closes it for good.

With the AppImage: put the file where it will stay, allow it to run (right-click, Properties, Permissions), open it, and
right-click it to choose "Add to Steam".

## On macOS

1. Double-click the archive: it unpacks a `Triforge` folder.
2. Drag `Triforge` (the application in it) to your Applications folder and open it.
3. Triforge is not signed with an Apple certificate: the first time, macOS says it could not check it. Close that
   message, open System Settings > Privacy & Security, scroll down, and choose "Open Anyway". macOS asks only once.

In Terminal, one command does the same as step 3:

```sh
xattr -dr com.apple.quarantine /Applications/Triforge.app
```

## On Android

1. Download the `.apk` on the phone and open it. Android asks you to allow your browser or your file manager to
   install apps: allow it, then install.
2. Open Triforge. It is the same launcher as on a computer: give it your ROM, choose a profile, press **Play**.

The launcher's pages are in the bar at the foot of the screen: **Home** (your profiles and the news), **Mods**, **Game
data** and **Settings**. Touch a profile to open it: its mods, its options, its game files and its backups each have
their own page. The arrow at the top, or the phone's Back gesture, goes back.

The game shows a controller on the screen: the cross, A B X Y, L and R, Select and Start. The button with three bars,
or the phone's Back gesture, opens the game's menu, whose last line goes back to the launcher. Connect a controller
(Bluetooth or USB) and the buttons leave the screen.

The buttons are set in the options, under **Touch**, from the game's menu or the profile's page:

| Setting | What it does |
|---|---|
| Buttons on the screen | Auto hides them while a controller is connected; Always and Never do as they say. |
| Opacity | How much they hide the game: from 10% to 100%. |
| Button size | From 70% to 130%. |
| Move the buttons | Each group is dragged where your thumbs want it. **Reset** puts them all back. |
| Cross under the thumb | The cross comes where the left thumb touches the screen. |
| Vibration | A short one for each button pressed. |
| Fast-forward button | One more button: a press speeds the game up, another brings it back. |

Menus are used with a finger: tap a line, drag a page to scroll it.

**In portrait, or on two screens.** Under **Video**, set **Screen orientation** to **Portrait** (or **Auto**, which turns
with the phone): the game is at the top, the buttons at the bottom. Between them are the hearts, the magic and the
counters, and where the screen is long enough two pages. **Items** is the game's own item menu: touch an item to put it
on Y, touch the bottle to choose among the four. **Map** is the world as the **World map** option has it, or the dungeon Link
is in: its rooms in their own shapes as he finds them, the others dim once he has the dungeon's map. The golden triangles go up and
down its floors. On a console with a
second screen, such as the AYN Thor or the Ayaneo Pocket DS, the same panel fills that screen and the game keeps the
other to itself. If it does not show there, set **Second screen** to **Always**.

What differs from a computer:

- The GD Editor, the dedicated server and the tools for making mods are on computers only. A game made with the GD
  Editor and shared as a file is played on Android as well.
- Your profiles are in the phone's Files app, under **Triforge** in its menu. A profile's page opens its folder there
  (the three dots at the top, then **Show in Files**): copy into a mod's folder the files it asks for, or copy your saves out.
- The HD effects ask much of a phone. If the game slows down, turn some off in the profile's options.
- **Removing the app removes your profiles and saves**: export them first. Installing a newer `.apk` over it keeps them.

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

## Where your files are

Your profiles, saves, mods, settings and game data are two folders, `Profiles` and `LauncherData`:

| Triforge comes from | The two folders are in |
|---|---|
| The Windows setup | Triforge's own folder: `%LOCALAPPDATA%\Programs\Triforge`, or the one you chose |
| The Windows zip, the Linux archive | The `Triforge` folder you unpacked |
| The Linux Flatpak | `~/.var/app/io.github.lejiww.triforge/data/Triforge` |
| The Linux AppImage | `~/.local/share/Triforge` |
| The macOS application | `~/Library/Application Support/Triforge` |
| The Android app | The app itself; `Profiles` is in the Files app, under Triforge |

When Triforge is in a folder it may not write to, they are in your own files instead: `%LOCALAPPDATA%\Triforge` on
Windows (Triforge put in `Program Files`), `~/.local/share/Triforge` on Linux (in `/opt`).

The other pages of this guide call that place **the Triforge folder**. A profile's page opens the profile's folder in it:
**More**, then **Open the folder** (**Show in Finder** on macOS, **Show in Files** on Android).

| Folder | What it holds |
|---|---|
| `Profiles\` | Every profile: its mods, saves, settings and backups. |
| `LauncherData\` | The launcher's own files: the mod library, your ROMs and the game data made from them, the launcher's settings, the removed things. |

## Moving Triforge

The Windows zip and the Linux archive: close the launcher and the game, then move the whole `Triforge` folder. Your files
go with it.

From one computer to another, or from one kind of file to another: install Triforge there, close it, then copy
`Profiles` and `LauncherData` to their place on that computer.

## Updating to another version

**From the launcher** (since 1.0.1): when a new version is out, the launcher offers it at its start, then keeps an
**Update** button on Home and in Settings. It downloads the new version from this project's releases, checks that the file is
the right one and that it starts on your computer, puts it in place and opens again. If anything goes wrong, the version you
had stays as it was. On Android, your phone asks you before it installs; the first time, it may ask you to allow Triforge to
install apps, and Google Play Protect may offer to scan the app.

**By hand**: from 1.0.0, for the Flatpak, or when the launcher shows no **Update** button (Triforge is in a folder it cannot
write to):

| Triforge comes from | To update |
|---|---|
| The Windows setup, the Flatpak, the Android app | Install the new version over the old one. |
| The macOS application, the Linux AppImage | Put the new one in place of the old one. |
| The Windows zip, the Linux archive | Unpack the new version elsewhere, then move `Profiles` and `LauncherData` into it. |

Your files are kept. A copy of `Profiles` and `LauncherData` before a change of version is still a good habit.

What Triforge does by itself after a change of version:

- Game data is made again from the ROM the launcher kept, when a version of Triforge makes it another way. You are
  not asked for your ROM again.
- A mod made for an older or a newer modding API does not load, and the game says which of the two it is (see
  [Troubleshooting](Troubleshooting#a-mod-does-not-load)).

## Removing Triforge

| System | How | Your files |
|---|---|---|
| Windows, with the setup | Uninstall Triforge in Windows' settings. | They stay in its folder: delete it too if you no longer want them. |
| Windows zip, Linux archive | Delete the `Triforge` folder. | They go with it. |
| Linux, Flatpak | Your software center, or `flatpak uninstall io.github.lejiww.triforge`. | They stay, unless you add `--delete-data` or tick that choice. |
| Linux, AppImage | Delete the file. | They stay: delete `~/.local/share/Triforge` too if you no longer want them. |
| macOS | Put the application in the Trash. | They stay: delete `~/Library/Application Support/Triforge` too if you no longer want them. |
| Android | Uninstall the app. | **They go with it**: copy them out first. |

Files you exported yourself (a shared profile, exported game files) stay where you saved them.
