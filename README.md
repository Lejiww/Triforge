# Triforge

C#/MonoGame port of [snesrev/zelda3](https://github.com/snesrev/zelda3) (A Link to the Past),
the engine of Triforge, a maker of new adventures on it: the game as on the Super Nintendo, a launcher with
profiles, mods and their API, the GD Editor (maps, events and the game's database), network play.

Triforge holds nothing of the original game: no ROM, no data made from one. A player gives their own ROM (an
official version: USA, Europe, France, Germany, Canada, Japan 1.0, 1.1, 1.2) to the launcher, which makes the game's
data from it on their computer. Triforge is not affiliated with Nintendo.

Ready-made packages (Windows, Linux, macOS) are in the releases; `docs/release/README.txt` says how to start them.

## Layout

| Path | Content |
|---|---|
| `src/Triforge.Game/` | The original game: `ZeldaGame/` ported 1:1 from `zelda3-reference/src/*.c` (its additions in `ZeldaGame/Extensions/`, the layers above reached only through `GameHost`), `Snes/` the PPU / DMA / DSP, `Diagnostics/` the logs, `Music/` the music decoders |
| `src/Triforge.Engine/` | The engine's own additions to the game (saving while playing, the game's font) |
| `src/Triforge.Presentation/` | What the player sees and touches: HD passes (`Hd/`), shaders' choices, HD screens (`Ui/`), input (`Input/`), settings (`Settings/`) |
| `src/Triforge.Api/` | The mods and their API, everything as objects under `Game`: types and live actors by kind, registries, generated ids (`Core/`, `Actors/`, `Types/`, `Ids/`...), the rest of the game (`Services/`: `Game.Sound`, `Game.Events`, `Game.World.Rooms`...); internal, the mods' loading and hooks (`Runtime/`), their answers to the game (`Host/ModHost`), their screens (`Screens/`) |
| `src/Triforge/` | The program (MonoGame DesktopGL, .NET 9): `TriforgeEngine` puts the layers together, `Host/` window, pace, input, sound, picture, test aids; the content |
| `src/Triforge.RomData/` | The game's data made from the player's ROM: the zelda3 asset tool (`assets/*.py`) in C#, byte for byte its `zelda3_assets.dat`; which ROM it is (`RomVersions`), where everything is in it (`RomLayout`, one per version: USA, France). Used by the launcher; checked by `tools/RomData/RomDataCheck` |
| `src/Triforge.DevPanel/` | The dev panel (WPF): the mod maker's window beside the game (`--panel`: the start's steps, the log, the game driven from it), built into the game's `DevPanel/` |
| `mods/` | The mods built beside the game: `Mod.props` (what every mod's project takes) and `SmallQuest`, a small complete game written with the API alone. The other mods are published apart |
| `tools/` | ZeldaDiff (the port against the C, frame by frame), the test probe, the asset editor, Room Forge, the generators, `ModTemplate` (`dotnet new triforge-mod`: a mod with Visual Studio's Play), `ApiReference` (writes `docs/api/`) |
| `docs/` | `MODDING.md` for mod authors; `EDITEUR.md` the GD Editor's guide for players; `wiki/` the mod authors' wiki in English (guides, then a page per type of the API, generated; published as the repository's wiki); `api/` the API reference in three files, generated; `MODDING-API.md` the API explained, with examples; `SERVEUR.md` the dedicated server; `dev/` the working notes; `release/` the packages' README |

The C reference is a clone of zelda3 in `external/zelda3-reference` (not versioned: it holds the ROM).
Local test copies of the game (not versioned): `local/Triforge_test` for playing by hand
(`tools/usercopy.sh` finds it, `tools/deploy-test.sh` refreshes it), `local/tf_autotest` for the automated tests
(`tools/TestProbe/play.sh`).

## Architecture

Five projects, one per layer. Each sees only the ones under it, so the compiler keeps a lower layer from
calling a higher one.

```
src/Triforge              the program: TriforgeEngine puts the layers together;
   |                      Host/ window, pace, input, sound, picture, test aids
src/Triforge.Api          the mods and their API, everything as objects under Game: Game.Enemies[EnemyId.Octorok],
   |                      Game.Link, Game.Sound, Game.World.Rooms; Core/ (IGameObject, IActor, Actor, PropertyBag, Registry),
   |                      Actors/, Types/, Ids/ (generated), Services/ (the rest of the game, Game.Memory for the RAM);
   |                      internal: Runtime/ (loading, hooks, log), Host/ (ModHost: the mods' answers to the game), Screens/
src/Triforge.Presentation HD passes (Hd/), shaders' choices, HD screens (Ui/), input (Input/), settings (Settings/)
   |
src/Triforge.Engine       the engine's additions to the game (saving while playing, the game's font)
   |
src/Triforge.Game         the original game: ZeldaGame/ (the C port, 1:1; its additions in Extensions/),
                          Snes/ (PPU, DMA, DSP), Diagnostics/ (logs), Music/ (decoders). No MonoGame.
```

- **The original game never names the layers above.** It asks them through `GameHost` (`ZeldaGame/Extensions/Host/`),
  ten interfaces by domain (`IHostServices`, `IItemRules`, `IItemFlow`, `IEnemyRules`, `IPlayerHost`, `IWorldRules`,
  `IDoorRules`, `IStoryRules`, `IMenuHost`, `IGameEvents`). Until the layers above put theirs in, every part is
  `OriginalGame`, the C exactly: that is how ZeldaDiff runs it. The program puts in `EngineServices`, the modding
  layer `ModHost`.
- **The mods** write `using Triforge.Api;` only and reach everything through `Game` (ModApi 7.0: grouped by domain, Game.Link, Game.Items, Game.World, Game.Actors...; one way to do each thing, every member documented in docs/api); they build against
  `Triforge.Api` and `Triforge.Presentation` only (`mods/Mod.props`): the game and the engine are out of their
  reach, the RAM is theirs through `Game.Memory` (generated by `tools/scripts/gen_memory_api.py`). Each object under
  `Game` is its own class (`Game.Sound` is a `GameSound`, its one instance): no layer passes the calls on.
- The engine's layers see the internals of the ones under them; the mods do not.
- The program's start: `Program.cs` (one copy per folder) then `TriforgeEngine` and its parts in `Host/` (`Display`,
  `FrameClock`, `GameRunner`, `InputRouter`, `AudioOutput`, `ModStartup`, `SessionSaves`, `Rendering/`, `DevTools/`).
- Beside them, `src/Triforge.DevPanel` (the mod makers' window, WPF) talks to the game only through a named pipe
  (`Host/DevTools/DevPanelLink`); the game does not reference it.

## Settings

`settings.json` next to the game holds the general settings (display, HD effects, audio, controls, system, the
defaults of a new game file), applied at every start; `saves/file1.json` ... `file3.json` hold each game file's
options (how the game plays). Both are changed in the in-game options (tabs GAME FILE, VIDEO, HD EFFECTS, AUDIO,
CONTROLS, SYSTEM). The original game's code still reads its own config, filled from them
(`src/Triforge.Engine/Settings/ConfigTranslation.cs`).

## Assets

The ROM and anything extracted from it are not versioned. A player chooses their ROM in the launcher, for each
profile: it makes the game's data from it (`Triforge.RomData`) and gives it to the game (`--assets <file>`).
For working on the engine (Visual Studio's debug profile, the tests), place `zelda3_assets.dat` (the launcher's,
`external/zelda3-reference`'s, or `dotnet run --project tools/RomData/RomDataCheck -- <rom> <reference.dat> <out.dat>`)
in `src/Triforge/Assets/`; it is copied to the output directory on build and read when no `--assets` is given.

## Build / run

```
dotnet build Triforge.sln
dotnet run --project src/Triforge
```

The game plays a profile, given by the launcher (`dotnet run --project src/Triforge.Launcher`; docs/dev/launcher.md).
The packages: `bash tools/package-release.sh <version>` (docs/dev/release.md).

Debug switches are launch arguments (`--NAME=value`, listed in `tools/launch-names.txt`): `--TF_PROFILE=1` writes
where a frame's time goes to `profile.log`; `ZeldaAssetEditor.exe --diag` runs the editor's asset self-test.

## License

Triforge's own code is under the MIT License (`LICENSE`). It is a port of zelda3 (MIT); its notice and those of
the other work Triforge is built on are in `THIRD-PARTY-NOTICES.txt`.
