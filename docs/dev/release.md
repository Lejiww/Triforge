# Making a release

`bash tools/package-release.sh <version> [rid...]` makes the packages, ready and not published, in
`local/release/<version>/`:

| File | For |
|---|---|
| `Triforge-<version>-win-x64-setup.exe`, `-win-x86-setup.exe` | Windows 10/11, 64 and 32 bits: the setup (Inno Setup, `tools/release/setup.iss`) |
| `Triforge-<version>-win-x64.zip`, `-win-x86.zip` | The same, portable: the launcher's window is WebView2, in the system |
| `Triforge-<version>-linux-x64.tar.gz` | Linux (x64, glibc 2.38 or later: Photino's library): the launcher's window needs WebKitGTK (`libwebkit2gtk-4.1`) and libnotify |
| `Triforge-<version>-osx-x64.tar.gz`, `-osx-arm64.tar.gz` | macOS (Intel, Apple silicon) |
| `Triforge-<version>-android.apk` | Android 8 and later (arm64, x64), signed: [android.md](android.md) |
| `Triforge.Templates.<version>.nupkg` | the mod template |
| `SHA256SUMS.txt` | each file's SHA-256 |

What it needs on the computer making them (Windows): Inno Setup 6 (`winget install JRSoftware.InnoSetup`); Visual Studio
with the C++ tools, for the 32-bit Windows (`tools/release/win-x86-natives.sh` fetches SDL2 and OpenAL and builds
Photino's library, which their authors do not ship for it: each source checked by its SHA-256, kept in
`local/release-natives`); .NET's Android workload and the Android SDK; the Android signing key (below).

**The Android key**: `local/android-key/` (never in git) holds `triforge.keystore` (alias `triforge`) and `password.txt`
(the password, twice: a line for the store, one for the key). Android installs an update only if it is signed with the
same key: **lost, no player could update any more** without removing the app and its saves. Keep a copy of that folder
elsewhere. `--android-key=FOLDER` names another place.

Each computer archive is one `Triforge` folder: the game (`Triforge`, self-contained: no .NET to install), `Launcher/`,
`Editor/` (the GD Editor), `Triforge.Server` (the dedicated server), `DevPanel/` (Windows only: the mod makers'
window, WPF), `README.txt` (`docs/release/README.txt`: starting it on each system, in English and French),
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

In the folder itself (profiles, saves, mods, settings, `LauncherData`): a portable copy, the same on every system.
It must stay where the player can write (not `Program Files`, `/opt`, `/Applications`). The setup installs for the
user alone (`%LOCALAPPDATA%\Programs\Triforge`); an update replaces the program's folders only, and uninstalling leaves
the player's files. On Android they are in the app's own folder.

## Before publishing (the owner's decisions)

- **The license** of Triforge's own code: MIT (`LICENSE`), as zelda3's, whose notice is in
  `THIRD-PARTY-NOTICES.txt` with the others'.
- **Signing**: the programs are not signed. Windows SmartScreen warns about an unknown program the first times;
  macOS asks the player to allow them (README.txt says how: Privacy & Security, or `xattr -dr
  com.apple.quarantine`). Signing needs a code signing certificate (Windows) and an Apple Developer account with
  notarization (macOS), then a `.app` bundle whose files are kept outside it.
- **Which mods come with it**: none.
- **Where**: a GitHub release with the archives, the mod template (`Triforge.Templates.<version>.nupkg`, also in
  Windows' package: `ModKit\`, `docs/release/MODKIT.txt` as its README) and `SHA256SUMS.txt`.

## Checking a package

- **Windows**, x64 and x86: install the setup silently in a folder of its own (`/VERYSILENT /SUPPRESSMSGBOXES /NOICONS
  /DIR=...`), run the launcher's `--TF_SELFTEST` there (hidden), uninstall: the profiles are still there.
- **Linux**: a recent system in WSL or a container, with Xvfb: the launcher's `--TF_SELFTEST`, a picture of its window,
  the game played for some seconds. (Under WSLg a window would show on the computer's screen: Xvfb.)
- **Android**: the emulator without a window (`emulator -avd NAME -no-window -no-audio -gpu host`): [android.md](android.md).
- **macOS**: only a Mac can tell. Here: the programs are Mach-O of the right processor, executable and signed ad hoc
  (an Apple silicon Mac refuses a program with no signature at all).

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
