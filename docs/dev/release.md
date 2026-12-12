# Making a release

`bash tools/package-release.sh <version> [rid...]` makes the packages, ready and not published, in
`local/release/<version>/`:

| File | For |
|---|---|
| `Triforge-<version>-win-x64.zip` | Windows 10/11 (x64): the launcher's window is WebView2, in the system |
| `Triforge-<version>-linux-x64.tar.gz` | Linux (x64): the launcher's window needs WebKitGTK (`libwebkit2gtk-4.1`) |
| `Triforge-<version>-osx-x64.tar.gz`, `-osx-arm64.tar.gz` | macOS (Intel, Apple silicon) |
| `SHA256SUMS.txt` | each archive's SHA-256 |

Each archive is one `Triforge` folder: the game (`Triforge`, self-contained: no .NET to install), `Launcher/`,
`Editor/` (the GD Editor), `Triforge.Server` (the dedicated server), `DevPanel/` (Windows only: the mod makers'
window, WPF), `README.txt` (`docs/release/README.txt`: starting it on each system, in English and French),
`LICENSE.txt` and `THIRD-PARTY-NOTICES.txt`. No mod comes with it (decided 2026-12-12): the mods are published
apart, the player adds their .tfmod in the launcher. (The launcher still takes the .tfmod of an `IncludedMods/`
folder beside the game into its library, `Library.AddIncluded`: a package has none.)
The version is the programs' (`-p:Version`: `Game.Version`, the launcher's, the editor's); a suffix
(`1.0.0-rc1`) stays in the archives' names and `InformationalVersion`.

## What a package never holds

Nothing of the original game: no ROM, no game data made from one (`Assets/zelda3_assets.dat` and its `.tables`, which
a build copies beside the game for the debug profile and the tests, are taken out), no saves, profiles or launcher
data. The script then refuses the release if any file, even inside a .tfmod, has a ROM's or a game data's name
(`.sfc`, `.smc`, `.dat`, `.tables`, `.srm`, `.spc`, `.brr`, `.ips`, `.bps`, `zelda3`, `sram`, `alttp`) or a ROM's header.
The player's game data is made on their computer by the launcher from their own ROM.

## Where the player's files go

In the folder itself (profiles, saves, mods, settings, `LauncherData`): a portable copy, the same on every system.
It must stay where the player can write (not `Program Files`, `/opt`, `/Applications`).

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

On Windows: unpack the zip anywhere, start `Launcher\TriforgeLauncher.exe`, give a ROM, play. The other systems' archives are built here but can only be tried on those systems: the game, the
launcher (Photino: its native library for each system), the editor (Avalonia) and the server are all made for them.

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
