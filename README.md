<p align="center">
  <img src="src/Triforge/Branding/triforge_logo.png" alt="Triforge, adventure engine" width="560">
</p>

<p align="center">
  <b>A Link to the Past, ported to the PC from your own copy of the game,<br>open to mods and to adventures of your own.</b>
</p>

<p align="center">
  <a href="https://github.com/Lejiww/Triforge/releases"><img alt="Download" src="https://img.shields.io/badge/download-Windows%20%7C%20Linux%20%7C%20macOS%20%7C%20Android-e8a33d"></a>
  <a href="docs/wiki/Home.md"><img alt="Documentation" src="https://img.shields.io/badge/docs-wiki-3d8fe8"></a>
  <a href="docs/wiki/API-Reference.md"><img alt="Modding API 14.0" src="https://img.shields.io/badge/modding%20API-14.0-7a4fd1"></a>
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-2ea44f"></a>
</p>

---

Triforge is a port of the game's code to C#, not an emulator: the game runs as a program of its own, exactly as on
the Super Nintendo, and around it Triforge adds a launcher, mods, a game editor and network play.

Triforge holds nothing of the original game. You give the launcher your own ROM, and it makes the game's data from it
on your computer. Every official version is played: USA, Europe, France, Germany, Canada, Japan 1.0, 1.1 and 1.2.

## What you get

| | |
|---|---|
| **🎮 The original game** | Ported line for line from [zelda3](https://github.com/snesrev/zelda3)'s C code. With no mod, it does what the Super Nintendo does, frame for frame. |
| **🚀 A launcher** | Profiles, each with its own game data, mods, options and saves. Your mods in one place, a catalogue to browse and install new ones, news of the project. |
| **🧩 Mods in C#** | One `using Triforge.Api;` and the whole game is objects: Link, enemies, items, rooms, the overworld, texts, sounds, graphics, events. Every type and member is documented, and every example in the docs is compiled. |
| **🗺️ The GD Editor** | Make a game without code, in the way of RPG Maker: maps, events with commands, the game's database. Test it in one click, share it as one file. |
| **🌐 Play together** | One player hosts, or a dedicated server runs alone. Every player has the same mods at the same versions; the server never sends a file. |
| **✨ Modern comfort** | Widescreen, smooth 120 FPS motion, HD effects (lights, water, reflections), any controller, every key rebindable. |

## Play

1. Download Triforge for your system from the [releases](https://github.com/Lejiww/Triforge/releases):

   | System | File |
   |---|---|
   | Windows 10 and 11 | `win-x64-setup.exe`, or `win-x86-setup.exe` for a 32-bit Windows (a `.zip` of each needs no installation) |
   | macOS 14 and later | `osx-arm64.tar.gz` (Apple silicon) or `osx-x64.tar.gz` (Intel) |
   | Linux (x64), SteamOS | `linux-x64.flatpak`, for any distribution with Flatpak |
   | Linux without Flatpak | `linux-x64.tar.gz`: Ubuntu 24.04, Debian 13, Fedora 39 or later, with WebKitGTK 4.1 |
   | Android 8 and later | `android.apk`: the game with touch controls or a controller, and the launcher; the GD Editor is on computers only |
2. Install it ([how, on each system](docs/wiki/Installing.md)), start it, and give it your ROM of the game when it asks.
3. Choose a profile and press **Play**.

The [player's guide](docs/wiki/Player-Guide.md) covers profiles, mods, options, controls, saves and playing online.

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

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download).

```
dotnet build Triforge.sln
dotnet run --project src/Triforge.Launcher
```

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
| `docs/` | `wiki/` the documentation (guides, then a page per type of the API, generated), `api/` the API reference in three files, `release/` the packages' README |

</details>

### Assets

The ROM and anything made from it are never in this repository. The launcher makes the game's data from the player's
ROM (`src/Triforge.RomData`) and gives it to the game (`--assets <file>`). For working on the engine without the
launcher, place `zelda3_assets.dat` in `src/Triforge/Assets/`: it is copied to the output on build and read when no
`--assets` is given.

## Legal

Triforge contains no part of the original game: no ROM, no graphics, no music, no text. It needs a ROM of the game,
which you must own. Triforge is not affiliated with or endorsed by Nintendo.

Triforge's own code is under the [MIT License](LICENSE). It is a port of [zelda3](https://github.com/snesrev/zelda3)
(MIT); its notice and those of the other work Triforge is built on are in
[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
