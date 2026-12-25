# Making a release

`bash tools/package-release.sh <version> [rid...]` makes the packages, ready and not published, in
`local/release/<version>/`:

| File | For |
|---|---|
| `Triforge-<version>-win-x64-setup.exe`, `-win-x86-setup.exe` | Windows 10/11, 64 and 32 bits: the setup (Inno Setup, `tools/release/setup.iss`) |
| `Triforge-<version>-win-x64.zip`, `-win-x86.zip` | The same, portable: the launcher's window is WebView2, in the system |
| `Triforge-<version>-linux-x64.tar.gz` | Linux (x64, glibc 2.38 or later: Photino's library): the launcher's window needs WebKitGTK (`libwebkit2gtk-4.1`) and libnotify |
| `Triforge-<version>-linux-x64.flatpak` | Any Linux with Flatpak, SteamOS: the same programs, over GNOME's runtime (`tools/release/flatpak.sh`) |
| `Triforge-<version>-linux-x64.AppImage` | Any Linux since 2022 (glibc 2.35), SteamOS: one file, nothing to install (`tools/release/appimage.sh`, [below](#the-appimage)) |
| `Triforge-<version>-osx-x64.tar.gz`, `-osx-arm64.tar.gz` | macOS 14 or later (Intel, Apple silicon): `Triforge.app` (`tools/release/macos`) |
| `Triforge-<version>-android.apk` | Android 8 and later (arm64, x64), signed: [android.md](android.md) |
| `Triforge.Templates.<version>.nupkg` | the mod template |
| `SHA256SUMS.txt` | each file's SHA-256 |

What it needs on the computer making them (Windows): Inno Setup 6 (`winget install JRSoftware.InnoSetup`); Visual Studio
with the C++ tools, for the 32-bit Windows (`tools/release/win-x86-natives.sh` fetches SDL2 and OpenAL and builds
Photino's library, which their authors do not ship for it: each source checked by its SHA-256, kept in
`local/release-natives`); WSL with a Linux that has flatpak, python3-pil and curl, for the Flatpak and the AppImage (which makes a clean Ubuntu 22.04 of its own there, 1.7 GB, in
`/opt/triforge-appimage`); rcodesign, which
`tools/release/macos/rcodesign.sh` fetches (checked, kept there too), for macOS; .NET's Android workload and the Android SDK; the Android signing key (below).

**The Android key**: `local/android-key/` (never in git) holds `triforge.keystore` (alias `triforge`) and `password.txt`
(the password, twice: a line for the store, one for the key). Android installs an update only if it is signed with the
same key: **lost, no player could update any more** without removing the app and its saves. Keep a copy of that folder
elsewhere. `--android-key=FOLDER` names another place.

Each computer archive is one `Triforge` folder: the game (`Triforge`, self-contained: no .NET to install), `Launcher/`,
`Editor/` (the GD Editor), `Triforge.Server` (the dedicated server), `DevPanel/` (Windows only: the mod makers'
window, WPF), `README.txt` (`docs/release/README-windows.txt`, `-linux`, `-macos`: starting it on that system, in English and French),
`LICENSE.txt` and `THIRD-PARTY-NOTICES.txt`. No mod comes with it (decided 2026-12-12): the mods are published
apart, the player adds their .tfmod in the launcher. (The launcher still takes the .tfmod of an `IncludedMods/`
folder beside the game into its library, `Library.AddIncluded`: a package has none.)
The version is the programs' (`-p:Version`: `Game.Version`, the launcher's, the editor's); a suffix
(`1.0.0-rc1`) stays in the archives' names and `InformationalVersion`.

## Releasing with each push

`bash tools/release-push.sh "Message"` sends the repository to GitHub: the public tree exported and committed in
`local/public/Triforge`, built (`-c Release`), packaged for every system from that tree, pushed, then published as a
GitHub release of that commit. The version is `docs/release/VERSION`; an ordinary push makes the prerelease
`v<version>-build.<n>` (`<n>`: the public history's commit count; the last 5 are kept), `--final` the release
`v<version>` marked latest. `--no-push` does everything but sending.

## What a package never holds

Nothing of the original game: no ROM, no game data made from one (`Assets/zelda3_assets.dat` and its `.tables`, which
a build copies beside the game for the debug profile and the tests, are taken out), no saves, profiles or launcher
data. The script then refuses the release if any file, even inside a .tfmod, has a ROM's or a game data's name
(`.sfc`, `.smc`, `.dat`, `.tables`, `.srm`, `.spc`, `.brr`, `.ips`, `.bps`, `zelda3`, `sram`, `alttp`) or a ROM's header.
The player's game data is made on their computer by the launcher from their own ROM.

## Where the player's files go

One rule for every system, `src/Triforge.Game/PlayerFolder.cs` (built into the game, the server, the launcher and the
editor): the profiles, `LauncherData` and the logs are in the game's own folder when the program may write there, else in
the player's own folder of the system.

| Package | The player's files |
|---|---|
| Windows' setup | `%LOCALAPPDATA%\Programs\Triforge` (the setup installs for the user alone); in a protected folder, `%LOCALAPPDATA%\Triforge` |
| Windows' zip, Linux' tar.gz | the folder unpacked; in `/opt`, `~/.local/share/Triforge` |
| Flatpak | `~/.var/app/io.github.lejiww.triforge/data/Triforge` |
| AppImage | `~/.local/share/Triforge` (its own folder is read only) |
| macOS | `~/Library/Application Support/Triforge`, always: writing into an application breaks its signature |
| Android | the app's own folder |

The launcher brings Triforge up to date by itself, from the release's files (launcher.md, "Triforge updated by the launcher"):
their names, `SHA256SUMS.txt` and the archives' `Triforge` folder are what the versions already out look for.
An update replaces the programs only, and uninstalling leaves the player's files (Android's go with the app).

## The macOS application

`tools/release/macos/make-app.py` moves the published folder, unchanged, into `Triforge.app/Contents/Resources/Triforge`.
`Contents/MacOS/Triforge` is .NET's starting program of the launcher, whose built-in path (a field of 1024 bytes) is
changed to `../Resources/Triforge/Launcher/TriforgeLauncher.dll`: only that program is in `Contents/MacOS`, where macOS
wants nothing but code. rcodesign then signs the whole ad hoc. The icon is made by `tools/scripts/make_macos_icon.py`.
macOS 14 is asked for by Photino's library.

## The AppImage

The linux-x64 folder, unchanged but for its launcher, in one file that mounts itself (AppImage's own starting program,
which needs no libfuse2). The launcher's window needs WebKitGTK, GTK and libnotify: they are in it, in `Launcher/gtk`, from
Ubuntu 22.04, so that any system as recent as it runs them. What speaks to the graphics card, the screen, the sound and
the C library stays the system's, as AppImage's own list of excluded libraries says. Photino's library is built there too
(the one its authors ship asks for glibc 2.38).

- No `LD_LIBRARY_PATH`: each library finds the others beside it (`$ORIGIN`), so the game, the editor and the programs the
  launcher starts never see them. `Shell/LinuxDesktop.cs` loads them before the window when the folder `gtk` is there.
- Ubuntu's folder is written in some of them (WebKit's own programs, GTK's modules): it becomes `./////gtk`, the same
  length, from the launcher's folder, where the launcher goes at its start.
- OpenSSL 3 is in it for .NET 9, which knows no OpenSSL 4 (Arch, end of 2026, has only that one: there the tar.gz stops with
  "No usable version of libssl was found"); it reads the system's certificates in `/etc/ssl`.
- The licenses, and the source package and version of each library, are in `Launcher/gtk/licenses`.
- The file has no server or editor of its own to start: AppRun starts the launcher, which starts them, and tells it the
  AppImage's own path (`--APPIMAGE`), for its updates.

## Before publishing (the owner's decisions)

- **The license** of Triforge's own code: MIT (`LICENSE`), as zelda3's, whose notice is in
  `THIRD-PARTY-NOTICES.txt` with the others'.
- **Signing**: the programs are not signed. Windows SmartScreen warns about an unknown program the first times;
  macOS asks the player to allow them (README.txt says how: Privacy & Security, or `xattr -dr
  com.apple.quarantine`). Signing needs a code signing certificate (Windows) and an Apple Developer account with
  notarization (macOS).
- **Which mods come with it**: none.
- **Where**: a GitHub release with the archives, the mod template (`Triforge.Templates.<version>.nupkg`, also in
  Windows' package: `ModKit\`, `docs/release/MODKIT.txt` as its README) and `SHA256SUMS.txt`.

## Checking a package

- **Windows**, x64 and x86: install the setup silently in a folder of its own (`/VERYSILENT /SUPPRESSMSGBOXES /NOICONS
  /DIR=...`), run the launcher's `--TF_SELFTEST` there (hidden), uninstall: the profiles are still there.
- **Linux**: a recent system in WSL or a container, with Xvfb: the launcher's `--TF_SELFTEST`, a picture of its window,
  the game played for some seconds. (Under WSLg a window would show on the computer's screen: Xvfb.)
- **Android**: the emulator without a window (`emulator -avd NAME -no-window -no-audio -gpu host`): [android.md](android.md).
- **Flatpak**: in WSL, `flatpak install --user`, then the same as Linux (`flatpak run io.github.lejiww.triforge`).
- **AppImage**: the same, started as it is, on a system with no GTK and no WebKit (a clean Ubuntu and a clean Arch in a
  folder of WSL, as a normal user, with Xvfb): the window's picture, a game played from Play.
- **macOS**: only a Mac can tell. Here: the programs are Mach-O of the right processor, executable and signed ad hoc
  (an Apple silicon Mac refuses a program with no signature at all); `_CodeSignature/CodeResources` holds every file with
  its SHA-256; the same application made from the linux-x64 folder (`make-app.py FOLDER VERSION OUT -`) starts in WSL and
  passes the launcher's `--TF_SELFTEST`.

## The mod authors' wiki

`docs/wiki/` (English) is the documentation of the modding API, written as the pages of a GitHub wiki: `Home.md`,
`_Sidebar.md`, `_Footer.md`, the guides written by hand, then a page per type of the API made from the game's
libraries and their comments (`API-Reference.md`, `Events-Index.md`, `Enums-Index.md` are their indexes).

- `dotnet run --project tools/ApiReference` makes the reference pages again (after any change to the API or its
  comments); it never touches a page written by hand, and refuses a guide named as a type.
- `dotnet run --project tools/ApiReference -- --check-wiki` checks every link, reads every JSON example and builds
  every C# example of the guides against the game's libraries (build the game first). An example that is not meant
  to build is written as a `text` block.
- `bash tools/wiki-publish.sh FOLDER` does both, then copies the pages into a clone of the repository's wiki
  (`<repository>.wiki.git`) and commits there; it sends nothing.

A guide's example is a whole class, members of a mod's class, or lines of its `Load` (they may use `context`).
