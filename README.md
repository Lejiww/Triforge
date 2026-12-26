<p align="center">
  <img src="src/Triforge/Branding/triforge_logo.png" alt="Triforge, adventure engine" width="560">
</p>

<p align="center">
  <b>A Link to the Past, ported to the PC from your own copy of the game,<br>open to mods and to adventures of your own.</b>
</p>

<p align="center">
  <a href="https://github.com/Lejiww/Triforge/releases"><img alt="Download" src="https://img.shields.io/badge/download-Windows%20%7C%20Linux%20%7C%20macOS%20%7C%20Android-e8a33d"></a>
  <a href="docs/wiki/Home.md"><img alt="Documentation" src="https://img.shields.io/badge/docs-wiki-3d8fe8"></a>
  <a href="docs/wiki/API-Reference.md"><img alt="Modding API 14.3" src="https://img.shields.io/badge/modding%20API-14.3-7a4fd1"></a>
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-2ea44f"></a>
</p>

---

> [!CAUTION]
> ## Fan-made. Nothing to do with Nintendo. No copyrighted content.
> **Triforge is made by one fan, for free.** It is not made, approved, sponsored or supported by Nintendo, nor linked to it in any way.
>
> **No file and no asset of the game can be found here**: no ROM, no graphics, no music, no sound, no map, no text, neither in
> this repository nor in the files to download. **You need your own copy of the game**: without it, Triforge plays nothing.
>
> **Never ask for a ROM here, and never post one**, nor a link to one: such messages are deleted. No copyrighted content is
> accepted in a contribution or in a mod either. See [Legal](#legal) and [Contributing](CONTRIBUTING.md).

Triforge is a port of the game's code to C#, not an emulator: the game runs as a program of its own, and around it
Triforge adds a launcher, mods, a game editor and network play for the mods.

You give the launcher your own ROM, and it makes the game's data from it, on your computer; nothing of it is sent anywhere.

## Which version of the game do I need?

**Any original version of A Link to the Past on Super Nintendo / Super Famicom works.** Use the one you own, there are eight:

| Version | Language |
|---|---|
| USA | English |
| Europe | English |
| France | French |
| Canada (French) | French |
| Germany | German |
| Japan 1.0 | Japanese |
| Japan 1.1 | Japanese |
| Japan 1.2 | Japanese |

The launcher recognizes yours by itself, and the game is played in its language. The ROM has to be the original one: a
patched ROM, a hack or a fan translation is refused. To check your file, the SHA-1 of each version is
[in the wiki](docs/wiki/Supported-Game-Versions.md).

## What you get

| | |
|---|---|
| **🎮 The original game** | Ported from [zelda3](https://github.com/snesrev/zelda3)'s C code. The two were run side by side on recorded games: with no mod, the game's memory is the same at every frame. |
| **🚀 A launcher** | Profiles, each with its own game data, mods, options and saves. Your mods in one place, a catalogue to browse and install new ones, news of the project. |
| **🧩 Mods in C#** | One `using Triforge.Api;` and the whole game is objects: Link, enemies, items, rooms, the overworld, texts, sounds, graphics, events. Every type has its page in the docs, and every example there is compiled. |
| **🗺️ The GD Editor** (pre-alpha) | A first demo, not finished at all: things are missing and it has bugs. Make a game without code, in the way of RPG Maker: maps, events with commands, the game's database. Test it in one click, share it as one file. |
| **🌐 Online play, by the mods** | A player hosts, or a dedicated server runs alone; everyone has the same mods at the same versions, and the server never sends a file. What is played together comes from a mod: today the [Randomizer](https://github.com/Lejiww/Triforge-mods/blob/main/RANDOMIZER.md) (beta). The mod that shows the other players in the game itself is not released yet. |
| **✨ Modern comfort** | Widescreen, motion smoothed above 60 pictures per second, HD effects (lights, water, reflections), controllers, keys and buttons to choose, each part of the HUD where you want it. |

## Play

1. Download Triforge for your system from the [releases](https://github.com/Lejiww/Triforge/releases):

   | System | File |
   |---|---|
   | Windows 10 and 11 | `win-x64-setup.exe`, or `win-x86-setup.exe` for a 32-bit Windows (a `.zip` of each needs no installation) |
   | macOS 14 and later | `osx-arm64.tar.gz` (Apple silicon) or `osx-x64.tar.gz` (Intel) |
   | Linux (x64), SteamOS | `linux-x64.flatpak`, for any distribution with Flatpak |
   | Linux (x64), SteamOS, nothing to install | `linux-x64.AppImage`, one file to start: Ubuntu 22.04, Debian 12, Fedora 36 or later |
   | Linux, unpacked | `linux-x64.tar.gz`: Ubuntu 24.04, Debian 13, Fedora 39 or later, with WebKitGTK 4.1 |
   | Android 8 and later | `android.apk`: the game with touch controls or a controller, and the launcher; the GD Editor is on computers only |
2. Install it ([how, on each system](docs/wiki/Installing.md)), start it, and give it your ROM of the game when it asks.
3. Choose a profile and press **Play**.

After that, the launcher updates Triforge by itself: it offers each new version, one button puts it in place (from 1.0.1; a
Flatpak is updated by hand for now).

The [player's guide](docs/wiki/Player-Guide.md) covers profiles, mods, options, controls, saves and playing online.

**What has been tried.** It is played on Windows, and was tried on Linux and on Android. The macOS packages are made without a
Mac: players with one told us it starts since 1.0.1. No Steam Deck was at hand either: if you have one or the other, tell us in
the [issues](https://github.com/Lejiww/Triforge/issues) how it goes. The programs are not signed, so Windows and macOS warn you
the first time.

No mod comes with Triforge: the launcher's **Browse** page installs those of the
[mod catalogue](https://github.com/Lejiww/Triforge-mods).

## Make a mod

A mod is a C# class. This one makes Octoroks tougher and greets the player:

```csharp
using Triforge.Api;

public sealed class MyMod : Mod
{
    public override string Id => "MyMod";
    public override string Name => "My mod";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Me";
    public override string Description => "Tougher Octoroks.";

    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext context)
    {
        Game.Enemies[EnemyId.Octorok].Health = 12;
        Game.Events.World.AreaEntered.Subscribe(e => context.Log($"Link is in {e.Area.Name}"));
    }
}
```

- **Start**: the mod template (`dotnet new triforge-mod`) gives a project that plays in the game from Visual Studio,
  with a dev panel beside it. See [Getting started](docs/wiki/Getting-Started.md).
- **Learn**: [the modding guides](docs/wiki/Modding.md), then [the API reference](docs/wiki/API-Reference.md),
  a page for every type.
- **Share**: the mod's Publish makes one `.tfmod` file. Upload it to the
  [mod catalogue](https://github.com/Lejiww/Triforge-mods) in a pull request, and every launcher's **Browse** page
  lists it once it is merged. See [Publishing a mod](docs/wiki/Publishing-a-Mod.md).

## Documentation

| | |
|---|---|
| [Player's guide](docs/wiki/Player-Guide.md) | Installing, your ROM, profiles, mods, options, controls, saves, playing online, troubleshooting, FAQ. |
| [GD Editor](docs/wiki/GD-Editor.md) | Maps, events, the database, testing and sharing a game. |
| [Modding](docs/wiki/Modding.md) | From the first mod to a complete game, the rules a mod follows, publishing. |
| [API reference](docs/wiki/API-Reference.md) | Every type, member and event of the modding API. |

## Build from source

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download). On Windows, for the whole solution:

```
dotnet build Triforge.sln
dotnet run --project src/Triforge.Launcher
```

On Linux and macOS, the dev panel (a Windows program) does not build: build `src/Triforge` and `src/Triforge.Launcher` instead.
The Android program is apart from the solution ([how it is built](docs/dev/android.md)).

The game plays a profile, given by the launcher. To work on the engine without the launcher, put a
`zelda3_assets.dat` made from your ROM in `src/Triforge/Assets/` (see [Assets](#assets) below). The release packages
are made by `bash tools/package-release.sh <version>`.

<details>
<summary><b>How the code is organised</b></summary>

Five projects, one per layer. Each sees only the ones under it, so the compiler keeps a lower layer from calling a
higher one.

```
src/Triforge              the program: TriforgeEngine puts the layers together;
   |                      Host/ window, pace, input, sound, picture, test aids
src/Triforge.Api          the mods and their API, everything as objects under Game;
   |                      internal: Runtime/ (loading, hooks, log), Host/ (ModHost), Screens/
src/Triforge.Presentation HD passes (Hd/), HD screens (Ui/), input (Input/), settings (Settings/)
   |
src/Triforge.Engine       the engine's additions to the game (saving while playing, the game's font)
   |
src/Triforge.Game         the original game: ZeldaGame/ (the C port, 1:1; its additions in Extensions/),
                          Snes/ (PPU, DMA, DSP), Diagnostics/, Music/. No MonoGame.
```

- **The original game never names the layers above.** It asks them through `GameHost`
  (`ZeldaGame/Extensions/Host/`), ten interfaces by domain. Until the layers above answer, every answer is
  `OriginalGame`, the C exactly: that is how the port is checked against the C, frame by frame.
- **Mods** write `using Triforge.Api;` only and build against `Triforge.Api` and `Triforge.Presentation`
  (`mods/Mod.props`): the game and the engine are out of their reach.
- Beside the layers: `src/Triforge.Launcher` (Photino, HTML), `src/Triforge.Editor` (the GD Editor, Avalonia),
  `src/Triforge.DevPanel` (the mod makers' window, WPF), `src/Triforge.Server` (the dedicated server),
  `src/Triforge.RomData` (the game's data made from the player's ROM, one layout per official version).

| Path | Content |
|---|---|
| `src/` | The projects above |
| `mods/` | `Mod.props` (what every mod's project takes) and `SmallQuest`, a small complete game written with the API alone |
| `tools/` | ZeldaDiff (the port against the C), the test probe, the mod template (`ModTemplate`), the API reference generator (`ApiReference`), the documentation site (`site`) |
| `docs/` | `wiki/` the documentation (guides, then a page per type of the API, generated), `api/` the API reference in three files, `dev/` notes on the engine, `release/` the packages' README |

</details>

### Assets

The ROM and anything made from it are never in this repository. The launcher makes the game's data from the player's
ROM (`src/Triforge.RomData`) and gives it to the game (`--assets <file>`). For working on the engine without the
launcher, place `zelda3_assets.dat` in `src/Triforge/Assets/`: it is copied to the output on build and read when no
`--assets` is given.

## Thanks

- **[Crono (rages4calm)](https://github.com/rages4calm)**, who has sent corrections since the first day: nine in 1.0.1, four in 1.0.2,
  seven in 1.0.3, three in 1.0.4. Among them, the enemies that no longer blink and the *Realistic* style of the HD water, waves
  simulated in Blender included. [All of them](https://github.com/Lejiww/Triforge/pulls?q=is%3Apr+author%3Arages4calm).
- **[Beardmo](https://github.com/Beardmosexual)**, who made the bug log of 1.0.5: a bug marked while playing becomes a report with its
  replay, so that it can be watched, corrected and played again.
- Everyone who writes a report, here or on [Discord](https://discord.gg/kHYyqwqM4s): most of each update comes from them.

## Legal

**Triforge is made by one fan, for free, and has no link with Nintendo.** It is not made, approved, sponsored or supported by
Nintendo. *The Legend of Zelda*, *A Link to the Past*, their characters and the Super Nintendo are trademarks and works of
Nintendo: they are named here only to say what the program plays.

**Nothing of the original game is distributed here.** No ROM, no graphics, no music, no sound, no map, no text, no save, and
nothing extracted from the game, in the code, the documentation or the downloads. The pictures, sounds and fonts of Triforge are
its own or under free licenses, all listed in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

**You need your own copy of the game.** The launcher reads the ROM you give it and makes the game's data from it on your
computer, for you alone. Do not share that data, and do not ask for a ROM: requests, links and files are deleted.

**The same goes for contributions and mods.** Nothing of the game, and nothing that belongs to someone else, is accepted in this
repository or in the [mod catalogue](https://github.com/Lejiww/Triforge-mods).

If you hold rights and think something here should not be, open an [issue](https://github.com/Lejiww/Triforge/issues): it is
looked at at once.

Triforge's own code is under the [MIT License](LICENSE). It is a port of [zelda3](https://github.com/snesrev/zelda3)
(MIT); its notice and those of the other work Triforge is built on are in
[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
