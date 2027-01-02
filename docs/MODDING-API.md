# Triforge modding API reference (ModApi 14.1)

Every public type and member, with its signature and its comment, generated from the libraries: `docs/api/`
(`dotnet run --project tools/ApiReference` after a build). This file: the API explained, with examples.

ModApi 14.1: the API's version is the library's own and is checked (a mod's library records the one it was built
with; another major version, or a newer minor one, is refused when the package is installed and when the mod loads);
a package goes through the API alone; room content by named constructors (`FromStored` for the game's bytes),
`RoomDefinition` in properties with `CopyLookFrom`; a mod world's areas as `WorldCell`; named event commands
(`EventCommand.Say`, `Give`...); `World.CameOutdoors`, `Damaging`. Every change of every version: `docs/API-CHANGELOG.md`.

ModApi 13.0: the last numbers named. Every sheet has its name (`SpriteSheetId.GanonBat`,
`EtherSpell`, `DungeonMapFloors`, `IntroLegend`...; `BackgroundSheetId.SpecialAreas1`, `WaterAnimatedTiles1`...: no
`SheetNNN` left; `DarkWorldCommon4` / `LightWorldCommon4` are `MountainAnimatedTiles2` / `WaterAnimatedTiles2`, what the
game loads them for). `Game.Graphics.Object(room, obj, layer)` takes a `RoomObject`, or a `RoomObjectId` and its size, a
`RoomSingleObject`, a `RoomSpecialObject` (no more family number). `EventBook.MapKey(AreaId)` / `MapKey(RoomId)`.
`Game.Scripts.CallCommon(name)`. Left as numbers on purpose: the sprite palettes' rows (0-7), layers (0-2), a mod's own
switches, variables and common events.

ModApi 12.0 (2026-12-12): names everywhere a number of the game's was asked. Messages: `MessageId`
(`Game.Texts[MessageId.SignLostWoods]`, `Show`, `Cutscene.Say`, `Message.Id`; a data file's `"texts"` keys). Sheets:
`SpriteSheetId`, `BackgroundSheetId` (`Game.Graphics.SpriteSheets[SpriteSheetId.Menu2]`, the sprite sets' four sheets,
`"sheets": { "sprite Moldorm": ... }`). Palettes: `PaletteId`
(`Palettes[PaletteId.MainSprites]`, `"palettes": { "MainSprites": ... }`; `Palettes.Find(name)` for a name read from a
file). Exits are objects: `Game.World.Exits[RoomId.EasternPalace1FEntrance]`, `Exits.Add` and `ModWorld.AddExit` give
the `Exit`, `Room.Exit`, `AddWarp`, `Warp` and `EntranceArgs.WarpTo` take it. `HitBoxShape` (`Box32x28`), `RoomLayout`
(`OneRoom`), `FileField` (`Game.File[FileField.Bombs]`), `Area.SignMessage` is a `Message`. Left as numbers: a room's
`Floor1` / `Floor2` (the pattern depends on the room's tiles), map16 tiles (`OverworldTile` names the common ones), the
sprite sets' own numbers, a mod world's cells.

ModApi 11.0 (2026-12-12): the rooms by name. `RoomId` names the game's 296 rooms (a dungeon's by its dungeon, its floor
on the game's dungeon map and what it holds: `EasternPalace1FBigChest`, `TowerOfHera6FMoldorm`; a house's or a cave's
by the entrance that leads to it: `LinksHouse`, `Sanctuary`, `KakarikoWell`; `Empty0XX` the rooms the game leaves
empty). Every member that took or gave a room's number takes or gives a `RoomId`: `Game.World.Rooms[RoomId.LinksHouse]`,
`Room.Id`, `Game.World.Room` (a `RoomId?`, null outdoors), `Entrance.Room`, `Entrances.Add / AddLike / RoomOf`,
`Rooms.Enter / WorldX / WorldY / SetBigRoom / ShowObjectFrom`, `RoomDefinition.HoleDestination / StairDestination`,
`RoomPortal.ToRoom`, `ModDungeon.AddRoom / BossRoom` (null: none), `Lights.InRoom`, `Tiles.SetInRoom / SetPictureInRoom /
ClearPictureInRoom`, `SafeZones`, `Shops` (`ShopPlace.Room`, `SetStock`, `KeeperHidden(RoomId, AreaId)`),
`Rules.Bosses`, `Story.EndingRoom`, `SpriteVariant.PlaceInRoom`. A mod's own rooms: `Game.World.Rooms.NewId(bank,
column, row)` (banks 2-15 and 17-127, 16 x 16 rooms each; the room right of one is `id + 1`, below `id + 16`); a
computed number converts: `(RoomId)n`. JSON files take a room's name (`"room": "LinksHouse"`) as its number. The
signatures further down that still show `int room` are older than this: `docs/api/` and the wiki are the reference.

ModApi 10.0 (2026-12-09): a complete game through the API alone. The API comes first and can do everything; the GD
Editor is its interface for those who do not code: its database, maps, rooms and events reach the game only through
the public API (`tools/ApiCheck` compiles them against it, so an internal member breaks the build). The sample game
`mods/SmallQuest` is written in code only: its title, its own world where every new file starts
(`Game.Story.NewFile.StartOutdoors`), a person telling the story with event commands, a two-room dungeon
(`Entrances.Add`, `ModWorld.AddDoor` / `AddExit`), a chest holding a mod item (`new RoomChest(modItem)`), a boss
(`ModSpriteType` put by `RoomModSprite`, `Game.Effects.DefeatBoss` with its heart container) and its own ending
(`Game.Story.Ending`). One way to make room content: `new RoomObject / RoomDoor / RoomSprite / RoomSecret(...)` (the
`Make` factories are gone; `RoomObject.Chest / BigChest / Pot`, `RoomSprite.KeyDrop` stay).
- The events with commands (RPG Maker's) are public: `Game.Scripts` - `Use(EventBook)` / `UseFile(path)`, `Book`,
  `IsRunning`, `Commands` (the catalogue, `EventCommands`), `Switch(n)` / `SetSwitch(n, on)`, `Variable` /
  `SetVariable`, `SelfSwitch` / `SetSelfSwitch(ScriptEvent, 'A')`, `CallCommon(CommonEvent)` / `CallCommon(name)`,
  `Run(IEnumerable<EventCommand>)` (a list of commands from code: `EventCommand.Say("Hello [Name]!")`, `EventCommand.Give(ReceiptId.Bow)`; any other kind: `new EventCommand("loop")`),
  `Describe`, `SavedValues`; the types `EventBook`, `ScriptEvent`, `EventPage`, `EventCommand`, `CommonEvent`,
  `EventTrigger`, `EventMove`, `EventPriority`, `StoryGate` / `GateKind`.
- `Game.Log.Write / Warning / Error` (Mods/mods.log). `Game.Events.World.RoomReady`: the room Link entered is ready to
  play - the time to put sprites in it (put during `RoomEntered` on a door's way, they are cleared with the old
  room's); a room's `RoomModSprite`s are put then.
- A mod sprite's `Update` calls `s.CheckContactWithLink()` for the game's rules of contact (Link's weapons hurt it,
  its touch hurts him); nothing hits it otherwise.
- Also: `Game.Sound.PlayMusicAt / PlayEffectAt`, `Game.Data.AssetsFile / Folder`, `Game.Effects.Tremor`,
  `Game.Ui.ShowSelectMenu`, `Game.Controls.HeldBefore`, `Game.World.IsOpenWorld`, `Overworld.ShowTile`,
  `Rooms.ShowTile / Enter / WorldX / WorldY`, `Dungeons.PrizeBitHere`, `Graphics.DrawGamePicture / DrawScreenInFront /
  FitSprites`, `Game.Actors.Register(Mod, ModSpriteType)`, `Game.Items.Mods.Register(Mod, ModItemType)`; area looks
  and tiles, mods' worlds' secrets, music, biome, flute spots, mirror and whirlpools; chests and gifts of mod items,
  boss defeats, shops and inns, the title, file select and game over screens (see the 10.0 line of `ModApi.Version`).
- Every version of the game is the same for a mod (docs/dev/game-versions.md, "The mods' API on every version"):
  the same numbers everywhere (rooms, areas, messages, 16x16 tiles, sheets...); `Area.SetMusic` works on the
  Japanese versions too (their music chosen by rules until a mod gives songs); credits written anew use each
  version's letters; `ModImage.Text` draws Latin letters where a version's HUD has kana; `Game.Edition.Language`
  to choose a mod's own texts.
A mod built for 9.x is refused: rebuild it against 10.0.

ModApi 8.0 (2026-11-02): the game's codes are enums, never numbers to look up (src/Triforge.Api/Ids):
`SoundEffect` (both channels' effects: the value holds the channel, 0x1NN channel 1 - Link, items, menus -, 0x2NN
channel 2 - sprites, doors, pick-ups; the ids the game never asks for are `Channel1Sound38`...), `AmbientSound`,
`MusicTrack` (+ the commands `FadeOut`, `LowerVolume`, `FullVolume`), `AreaId` (the game's 160 overworld screens; a
mod's world numbers its own areas: plain ints), `EntranceId` (0x00-0x84; a mod's: AddLike's), `DungeonId` (+ `None`;
a mod's: `ModDungeon.DungeonId`), `StoryProgress`, `MapMarker`, `CreditsScene`, `SpriteState`, `MailColor`,
`ShopWareKind`, a room's `RoomTag` / `RoomEffect` / `RoomCollision` / `RoomBackground`, `RoomDoorType` (+ `Facing` for
a door's wall), with `SpriteId`, `RoomObjectId` / `RoomSingleObject` / `RoomSpecialObject`, `ItemId`, `ReceiptId`
already there. Every member takes and gives them (`Game.Sound.PlayEffect(SoundEffect.Secret)`,
`Game.World.Areas[AreaId.Kakariko]`, `Entrances.AddLike(EntranceId.EasternPalace, room, DungeonId.EasternPalace)`,
`Game.Story.Progress >= StoryProgress.ZeldaRescued`). A number computed (a generator's) is cast: `(AreaId)a`. JSON
(Data/, scenario.json, achievements.json "game:Secret") takes the names too. AddLike's dungeon is the dungeon itself
(the game's palace index × 2 is done inside). Rooms, messages, exits, sprite sets, palettes and map16 tiles stay
numbers (their numbers are what they are: a room is its place on the dungeon grid; OverworldTile names some tiles).

ModApi 7.0 (2026-10-27): the API reviewed whole, for the mod makers - one way to do each thing, the engine's plumbing
out of reach, names and types that say what they are, every member documented (`docs/api`). American spelling
(`Behavior`, `IBehavior`, `Color`, `SetColors`; a JSON sprite's `"behavior"`). One event model: every event is a
`GameEvent` (`.Subscribe(handler)` gives a token; `.Unsubscribe`): an actor's and a type's `Spawned` / `Removed` /
`Damaged` / `Died`, a message's `Showing` / `Shown`, a person's `Talked`, `Game.Controls.Changed`, a net session's, the
JSON definitions' `Game.Data.Definitions.Applied`. The texts' events are `Game.Events.Text.Showing` / `Shown`
(`MessageShowingArgs`: `Message`, `Text`, `Skip`, `Answer`, `HasChoice`); `Game.Events.World.AreaEntered` /
`RoomEntered` give the `Area` / `Room` objects (`Game.World.Entered` / `Left` gone), `RoomLeft`, `RoomDrawn`,
`DoorTaken`, `StartingPointLoading` are events; `Sprites.Killed` is `Died`, one `SpriteArgs(Sprite, Amount)`;
`DamageArgs.Weapon` / `BySword` / `ByHammer` / `IsUnknownSource`; `EntranceArgs` gives the `Entrance`, `Room`, `Area` objects and takes a `Message`.
`Facing` everywhere (the `Direction` enum and `Game.Link.Direction` gone). The game's people: `PersonId` (`GameNpc`),
`Person.IsSolid` / `IsHopping`, `Game.Graphics.PersonPicture`. Items: `ItemId` (`GameItem`); `Game.Items[...]` gives
the `Item` objects (`Level`, `Has`, `Name`, `Icon`, `IconAt(level, fromGameData)`, `Equip`, `OwnedLevel`), `Bottles`
(`Content` a `BottleContent`, `Icon`, `Equip`), `Equipped` / `EquippedBottle`, `Pendants` / `Crystals` (`DungeonPrize`:
`Has`, `Give`, `Take`, `Icon`); the receipts are `ReceiptId` (`ItemGivingArgs.Item`, `Game.Link.Receive`,
`RoomChest`). `Game.Link.Follower` (`Follower`: Zelda, the old man, the frog, the smith, Kiki, the purple chest...),
`BombUpgrades` / `ArrowUpgrades`, `MagicUse` settable; `Game.World.IsDarkWorld` settable; the sword's `IsAtSmiths`. A sprite type's numbers are on the type (`Health`, `OriginalHealth`, `ContactDamage`, `Reset()`),
`Game.Rules.Enemies[group, mail]` the groups' damage. Where Link is: `Game.World` only (`Area`, `Room`, `IsIndoors`,
`IsPlaying`, `ModWorld`, `CurrentDungeon`, `Kind`, `Name`, `OverworldArea`). A room's operations on `Room`
(`Definition`, `Set`, `Change`, `Reset`, `WorldX`, `WorldY`, `Exit`, `ForgetState`, `Flags`, `IsChestOpened`...;
`Game.World.Rooms.Checks` for the engine's door slots and frames), `Area.Flags`, `Dungeon.Prize` / `OriginalPrize`,
`Game.World.Exits[id]` (`Set`, `Reset`). `Game.File[offset]` / `Game.File.Words[offset]`, `HasSave`. `Game.Sound`:
`PlayEffect(SoundEffect)`, `FadeOutMusic` / `LowerMusic` / `RaiseMusic`, `PlayMusicFile`, `PlayEffectFile`,
`ResetMusic`, `OverworldMusic`. `Game.Story`: `RuleHolds`, `WorldStep` / `WorldStepRule`, `HideNpc` / `ShowNpc`, `Flags` (`StoryFlags`),
`SideQuests`, `MapMarker`,
`GiveBack`, `SpawnMenu` (a property), the counts `...Count`. `Game.Effects` give their `Ancilla`. The sky and the
grade are `Game.Graphics.Sky` / `Game.Graphics.Grade` (no more `Triforge.Presentation.Hd`); `Game.Net` (a `GameNet`)
and `Game.Ui.Inspector` are objects. A mod logs with `Log` / `LogWarning` / `LogError` (on its context or its `Mod`).
The engine's plumbing internal (the HD screens' host, the pause and options screens, the settings, the bindings, the
HD effects, `ModScreens.Update` / `Draw`, the arguments' constructors). A mod built for 6.0 is built again with these
names (the compiler shows each place).

ModApi 6.0 (2026-10-27): the objects under `Game` grouped by domain, one way to do each thing (see "Everything as
objects"). Link's counters on `Game.Link` only (`Game.File` keeps its bytes, flags and chests), his items on
`Game.Items` (with `.Mods`, `.Functions`, `.Looks`, `.Inventory`); the rooms, entrances, dungeons, exits, secrets, tiles,
overworld, mods' worlds, lights, safe zones and map under `Game.World`; spawning, the sprite slots and the game's people
on `Game.Actors`; `Game.Rules` (`.World`, `.NoSword`, `.Bosses`, `.Enemies`), `Game.Story` (+ `.World`, `.Credits`,
`.Progress`), `Game.Ui` (`.Screens`, `.Hud`, `.Notifications`, `.Debug`), `Game.Effects` (bombs, arrows, effects),
`Game.Graphics.SpritePalettes` / `.SpriteSets`, `Game.Texts.Engine` / `.All`; the view's place `Game.Camera.X` / `Y`.
A text is its `Message` (`Game.Texts.Add(...)`, `.Text`, `.Reset()`, `.Show()`; a number where one is asked: `.Id`).
The names' object is gone (`new RoomObject(RoomObjectId...)`, `new RoomSprite(SpriteId...)`; their `Make` factories are gone since 10.0).
One sprite object, `Sprite` (the actor: one per sprite's life, its events, behavior and look; the old slot handle is
gone): `ModSpriteType.Update(Sprite)`, the sprite events' arguments, `Person.Sprite`; a sprite is put by its type,
`Game.Sprites[SpriteId.Octorok].Spawn(x, y)` or `myModType.Spawn(x, y)` (`Game.Actors.Spawn` only for the game's people);
the sprites there now are `Game.Actors.Sprites` / `.ModSprites` (queries: `.Touching(box)`...); a game type's AI is
changed with a behavior (`Game.Sprites[id].Behavior`). Its facing is `Facing` (the game's order right, left, down,
up is `3 - (int)Facing`), `CheckContactWithLink`, `CheckHitByLink`, `TouchesWall`, `SetVelocityToward(Game.Link, n)`,
`DistanceTo(Game.Link)`, `FacingToward(Game.Link)`; `GameSprite` is `SpriteId`. The objects' classes are named for what they are (`GameSound`, `EventHub`,
`RoomRegistry`...). A mod built for 5.0 is built again with the new paths.

ModApi 5.0 (2026-10-27): everything as objects, one namespace, one library. A mod writes `using Triforge.Api;` only,
builds against Triforge.Api.dll (the modding layer merged into it) and reaches the game through `Game` (`Game.Sound`,
`Game.Events`, `Game.Rooms`, `Game.Link`...): each is its own class (`Game.Sound` is a `SoundApi`, its one instance),
the former static services made into those objects (see "Everything as objects"). `Game` in a mod is the API's (an
alias in mods/Mod.props and the template: no ambiguity with MonoGame's). `GameRoomGraphics.ObjectPicture` is
`RoomObjectPicture`, `ModWorlds.Exit` is `WorldExit`, the person a mod puts is `Person`; the objects' numbers
(`Game.EnemyRules.Types`, `Game.Memory.dung_hdr_tag_offset`...) are read-only properties.

ModApi 4.9 (2026-10-27): every service of the modding layer as an object under `Game` (`Game.Sound`, `Game.Rooms`...;
below, "Everything as objects": then relays, made the objects themselves in 5.0).

ModApi 4.8 (2026-10-27): the inspector made again (a side panel, mouse and keyboard, the game paused or running, actions)
and the debug overlay (F3, `Game.Debug`: the mods' own lines, the hitboxes).

ModApi 4.7 (2026-10-27): the mod makers' tools ("Tools" below): the debug mode, the inspector over the game, the mod
template with Visual Studio's Play and the dev panel, the generated reference.

ModApi 4.6 (2026-10-27): the network's foundations (`Triforge.Api`, "Network"): sessions on the local network or
the Internet, typed messages, shared actors, a replaceable transport.

ModApi 4.5 (2026-10-27): the world as objects (`Game.World`: rooms, areas, entrances, dungeons, places' events), Link's
items and the game file (`Game.Items`, `Game.File`), and the mods' JSON definitions (Data folder) with hot reload.

ModApi 4.4 (2026-10-27): graphics (`Triforge.Api`, "Graphics"): every graphic - sheets of sprites and scenery,
palettes, screen colors, Link, the font, the buttons - read and changed; the actors' looks (a mod's picture in the
game's place, on a type or an actor).

ModApi 4.3 (2026-10-27): texts (`Triforge.Api`, "Texts"): every text there is - the text box's messages (decoded
exactly), the mods' texts, every text of the engine's screens by key - read and changed.

ModApi 4.2 (2026-10-27): behaviors (`Triforge.Api`, "Behaviors"): the actors' AI, on a type or one actor,
for the game's sprites, the mods' and the ancillas; states, ready ones, `RunOriginal`, moves.

ModApi 4.1 (2026-10-27): the game as objects, `Triforge.Api` (below, "The game as objects"): every sprite and
ancilla type by kind with its numbers and events, the actors there now, Link, the mods' types, spawning.

ModApi 4.0 (2026-10-27): the engine in layers; a mod builds against Triforge.Modding and Triforge.Presentation only,
the game's RAM through `Memory`; `Sky` / `ScreenGrade` are in `Triforge.Presentation.Hd`.

ModApi 3.0 (2026-10-16): the project is named Triforge; the API's namespace is `Triforge.Modding`
and the game `Triforge.exe`. Mods rebuild against it as they are (same API, renamed).

Namespace `Triforge.Api` (sources: `src/Triforge.Api/`; the objects under `Game` of the sections below in its `Services/`).
Units used everywhere:
- **Positions**: world pixels. A sprite's X, Y is the top left of its 16x16 body (like the game's sprites).
- **Velocities**: 1/16 pixel per frame (16 = one pixel per frame), -128..127.
- **Health**: Link's in eighths of a heart (8 = one heart); sprites' in hit points (fighter sword = 2, master = 4).
- **Frames**: game frames, 60 per second at normal speed.

## Mod (Mod.cs)

```csharp
public abstract class Mod
{
    public abstract string Id { get; }            // [A-Za-z][A-Za-z0-9_]{0,63}, unique, never renamed
    public abstract string Name { get; }          // shown to the player
    public abstract Version Version { get; }
    public virtual string Author => "";           // required
    public virtual string Description => "";      // required: one or two sentences (Options > MODS help)
    public virtual string Website => "";
    public Version ApiVersion { get; }   // read from the mod's library (the API it was built with): refused if major differs or minor is newer
    public virtual string[] Dependencies => [];   // "Id" or "Id>=1.2", loaded first; missing, older, broken or circular stops this mod
    public virtual bool? OriginalGameOnly => null;   // 14.31: true: off with a hack (Parallel Worlds), launcher and log say so; false or null: runs
    public ModContext Context { get; }            // set before Load
    public abstract void Load(ModContext context);          // initialization: events, sprites, items, rooms, worlds...
    public virtual void LoadContent(ModContext context) { } // content: pictures, sounds, data files
    public virtual void PostLoad(ModContext context) { }    // every mod is in: work with the others' things
    public virtual void OnSaving(ModFileData data) { }   // 3.2: the game saves the file played: put the mod's state in
                                                         //   NOW - REQUIRED for every mod that keeps FileData (warned)
                                                         // Each save also records the running mods (id, name, version) in
                                                         // the engine's file data (saves/mods/Triforge/fileN.json, "Mods"): on
                                                         // the file select a file saved with a mod missing now or another
                                                         // version shows a warning sign; picking it opens a window telling
                                                         // what differs (Play anyway / Back). Keep Version up to date;
                                                         // ctx.FileData.SavedVersion: the version of the mod the file was
                                                         // saved with (null: unknown), to convert older data.
    public virtual void Unload() { }              // game closing
    public static bool IsValidId(string id);
}
public static class ModApi { Version Version; bool IsCompatible(Version built); }
```
Required: `Id` (valid, unique), `Name`, `Version`, `Author`, `Description` (not empty; a property that throws counts
as missing): a mod lacking one does not load, and the loading screen shows what it lacks under its id.
Loading: every non-abstract `Mod` subclass in every dll of `Mods/<folder>/` (one load context per folder; the
game's own assemblies are shared). Order: dependencies first. At start the loading screen (Triforge logo, a progress
bar, one line per mod with its id, name, version and step) shows the phases, as a mod loader's: looking for the
mods, checking them (ids, API version, dependencies), then for all the mods in turn `Load`, `LoadContent`,
`PostLoad`. A throw stops that mod (red line, Mods/mods.log), the others go on. Problems while loading (a mod
that cannot run, an exception, a warning or error a mod logs) show on the screen under the mod's id, with the line
of the mod's code for an exception; with an error the screen waits: Enter / A goes on without the broken mods, L / Y
opens the log, Escape quits. Mods/mods.log: `HH:mm:ss [ModId] WARN|ERROR message` (an exception's stack below);
everything a mod logs or causes (its handlers, sprites, screens, items throwing) is under its id. They run on the loader's own
thread while the screen is drawn (the game waits): load pictures with `ctx.LoadImage` / `ModImage.Load` (handed to
the drawing thread), never make graphics device objects yourself. `ctx.Progress(step, done, total)` shows what the
mod is doing under its name and moves its part of the bar. Every mod in the folder runs (there is no on/off: remove
the folder to get rid of a mod). With at least one mod running, `GameSettings.OriginalGame`
is false.

## ModContext (ModContext.cs)

| Member | |
|---|---|
| `Mod Mod`, `string Folder` | the mod and its folder `Mods/<folder>` |
| `ModSettings Settings` | player choices, `Folder/settings.json`, written on each `Set` |
| `ModFileData FileData` | progress of the game file played, `saves/mods/<Id>/file<N>.json`, written when the game saves the file, empty for a new file, reloaded with a save state |
| `void Log(string)` / `LogWarning(string)` / `LogError(string, Exception = null)` | the mod's lines in the mods' log (Mods/mods.log, under its id); the same on `Mod` |
| `void Progress(string step, int done = 0, int total = 0)` | what the mod is doing, under its name on the loading screen |
| `string PathOf(string relative)` | path inside the mod folder |
| `ModImage LoadImage(string relative, int frameW = 0, int frameH = 0)` | PNG cut into frames |
| `ModShader AddShader(string file, ShaderStep step, ShaderPlace place = Instead)` | a shader in the game's picture, before, after or in place of a step (docs/wiki/Shaders.md; ModApi 14.6) |
| `ShaderMap AddShaderMap(string file, float scale = 1, bool precise = false)`, `(file, width, height, precise)` | a picture a shader draws first, for the others to read |
| `ShaderTexture LoadShaderTexture(string relative)` | PNG for the shaders, its channels as they are |
| `T RegisterSprite<T>(T type)` | registers a `ModSpriteType` |
| `T RegisterItem<T>(T item)` | registers a `ModItemType` (Link's item menu) |
| `void AddMenu(string label, Func<ModMenu> build)` / `(label, Func<ModHdScreen>)` / `(label, Func<ModScreen>)` | a line on the mod's page (Options > Mods > the mod) opening a described menu, an HD screen or a retro screen |
| `void AddStartupScreen(Func<ModHdScreen>)` / `(Func<ModMenu>)` | a screen in the game's startup: once every mod is loaded, before the title screen, the game waits until it closes (the mods' ones one after the other, in load order); for a choice made before playing that holds for the run (a mode, a seed) |

`ModSettings` / `ModFileData` (both `ModValues`): `T Get<T>(key, fallback)`, `Set<T>(key, value)`, `Has(key)`,
`Remove(key)`; values are anything System.Text.Json serializes (3.3: classes' public fields too, IncludeFields). `ModFileData.File` = game file 1-3 (0 = none yet).
`ModFileData.IsNewFile`: the file played was just named (a new game; its data starts empty).
`ModFileData.Save()` writes the file played's data now (a look or preference of the file, not progress: it would be
kept without the game saving); `GetOf<T>(file, key, fallback)` reads game file 1-3's value as last written (to show
something of each file on the file select). Copying a file on the file select copies the mods' data with it.
14.45: `ModFileData.WasPlayedWithout` (the file was saved without this mod since it last kept something there: to ask as the
file starts) and `ModFileData.IsOwn` (false in a replay watched and in a game joined on another device: nothing of it is written).
`Game.Mods.Fingerprints` (`ModFingerprint(Id, Name, Version, Code)`: what runs, with a print of its code) and
`Game.Data.Fingerprint` (the game data's): to keep with a score or a race what it was played with.

## Events (Game.Events; GameEvent)

`GameEvent<T>`: `IDisposable Subscribe(Action<T>)`, `Unsubscribe(Action<T>)`, `bool HasHandlers`.
A throwing handler is logged once and skipped.

| Event | Args | When |
|---|---|---|
| `Game.Events.Input.Read` | `InputArgs` (`Held` settable, `Previous`, `Pressed`, `Frame`) | before each game frame; change `Held` to press/release `Buttons` |
| `Game.Events.Frame.Starting` / `Ended` | `FrameArgs(long Frame)` | around each game frame; `Ended` is the last event of a frame |
| `Game.Events.Game.ModuleChanged` | `ModuleChangedArgs(GameModule Previous, Current)` | main module changed |
| `Game.Events.Game.FileStarted` | `FrameArgs` | a game file is loaded (new or existing) |
| `Game.Events.Game.Reset` | `FrameArgs` | back to the title |
| `Game.Events.Game.StateLoaded` | `FrameArgs` | a save state was loaded: mods' sprites (with their `Data`) and `FileData` are back as they were when it was saved; no Damaged/Spawned... events for the jump, AreaEntered/RoomEntered follow |
| `Game.Events.Game.Saving` | `FrameArgs` | 3.2: the game is writing the file played to its save: put the mod's latest state into `ctx.FileData` now (written right after with the game file) |
| `Game.Events.World.AreaEntered` | `AreaArgs(Area Area, ModWorld World)` (`IsDarkWorld`) | overworld area shown (the `Area` object; World: the mod's world, null the game's) |
| `Game.Events.World.RoomEntered` | `RoomArgs(Room Room)` | building/dungeon room shown |
| `Game.Events.World.CameOutdoors` | `AreaArgs` | Link left a room for the overworld, the area loaded but not shown yet (before the bunny check) |
| `Game.Events.World.RoomDrawn` | `RoomArgs` | a room was just drawn, before its tiles are read for walking: `e.Room.SetDrawnTile(x, y, tile)` |
| `Game.Events.World.DoorTaken` | `DoorArgs(int Door)` | Link entered an overworld door (its place in the door table) |
| `Game.Events.World.StartingPointLoading` | `StartingPointArgs(int Point)` | a starting point is loaded (death, save and quit, the spawn menu) |
| `Game.Events.World.EntranceEntering` | `EntranceArgs` (`Entrance`, `Room` it leads to, `Area`, `Door`, `GameEntrance`, `Message` settable, `WarpTo(...)`) | at once, when Link is about to go in through an overworld door: `Message` = a text (`Game.Texts[...]` or `Game.Texts.Add(...)`) keeps the door shut and shows it once; null (default) lets him in. mods/ExtendedPlus: the smithy shut at night |
| `Game.Events.World.TerrainBroken` | `TerrainArgs` (`Kind`: Grass, Bush, DarkBush, Rock, Pot, BigRock; `X`, `Y` world) | 3.3: at once, when Link cuts grass or a bush or lifts a bush or rock outdoors (mods/ExtendedPlus: herbs, mushrooms, pearls, ore). 14.5: also when he breaks or lifts a pot, and for all that a mod's attack breaks (`Game.World.Break`) |
| `Game.Events.Player.PushedBack` | `PushBackArgs` (`Sprite`, `VelocityX`, `VelocityY`, `VelocityZ` settable) | 3.3: at once, when a sprite pushes Link back (Sprite_ApplyRecoilToLink: its touch, a bumper...): change the push (0: none). mods/ExtendedPlus: the shield's stars |
| `Game.Events.Player.ShieldChecking` | `ShieldArgs` (`Shield`, `Blocks` settable) | 3.3: at once, when a sprite checks what Link's shield stops (fireballs: 2 and up, magic beams: 3): `Blocks` = the level it stops as (the look and the shops keep the real one). mods/ExtendedPlus: shield stars 3 and 4 |
| `Game.Events.Player.Damaged` / `Healed` | `HealthArgs(int Amount, int Health, int MaxHealth)` | Link's health went down / up |
| `Game.Events.Player.HealthChanging` | `HealthChangingArgs` (`Health`, `Change` settable, `Cancel`, `IsHealing`, `IsByMod`, `FillsAll`, `NewHearts`, `IsWaitedFor`) | 14.45: at once, before Link's health changes, up or down, whoever changes it (the game or a mod, by any way): change or cancel it. Hearts are told once, as they are given. After `Damaging` and `FallHurting` |
| `Game.Events.Player.GettingUp` | `GettingUpArgs` (`Player`, `IsNew`, `Health` settable, `StaysOut` settable) | 14.45: several players in one file: one of them is about to stand among the others, after their last heart or as they come into the game. `StaysOut`: they watch the others until the end. Never for a player alone. 14.51: `FellBelow`, back from a fall kept to them alone |
| `Game.Events.Player.FallingBelow` | `FallingBelowArgs` (`Player`, `Room`, `StaysHere` settable, `Frames` settable, `Health` settable) | 14.51: several players in one file: one of them fell into a hole with a room below, and another one stands. `StaysHere`: they alone are gone for `Frames`, then stand beside the others. Without it: everybody goes there, as ever. Never for a player alone |
| `Game.Events.Player.Died` | `FrameArgs` | game over starts |
| `Game.Events.Player.ItemReceived` | `ItemArgs(ReceiptId Item)` (`Source`: an `ItemSource`, 8.8) | an item received (chests, gifts, held up items) and where from |
| `Game.Events.Player.ItemGiving` | `ItemGivingArgs` (`Item` settable, `Original`, `Source`, `Picture`...) | at once, when the game is about to give an item (a `ReceiptId`): give another one. `ItemSource(Kind, ChestIndex, SpriteType, Sprite, Room, Area, Dungeon)`: `Kind` Chest (the room's `ChestIndex`-th chest, 0 = first in the game's chest data), GameChest (the chest-opening game), Sprite (a person, a heart piece, a boss's heart...), Other (a prize falling after a boss, a tablet's medallion, the dug flute, the 4th piece's heart, `Game.Link.Receive`); `Room` / `Area` / `Dungeon` objects, null when not in one |
| `Game.Events.Sprites.PickingUp` | `PickingUpArgs` (`Sprite`, `Type` a `SpriteId`, `Room`, `Area`, `GiveItem` settable) | at once, when Link picks up a sprite (hearts, rupees, bombs, arrows, magic, a small or big key, a shield, a key dashed out of a torch): `GiveItem` = a `ReceiptId` shows that item over his head instead (raising ItemGiving with the sprite as source); a key still counts as taken |
| `Game.Events.Player.RupeesChanged` / `MagicChanged` | `ValueChangedArgs(int Previous, int Current)` | |
| `Game.Events.Sprites.Loading` | `SpriteLoadingArgs` (`Type` a `SpriteId`, `X`, `Y`, `Area`, `Cancel` settable) | at once: a sprite placed in the game's overworld area is about to come in as its place nears the view; `Cancel` keeps it away for now, tried again whenever its place comes near (people at home at night: Extended+'s Village/NightFolk) |
| `Game.Events.Sprites.Spawned` / `Died` / `Removed` | `SpriteArgs(Sprite Sprite, int Amount)` | appeared / began to die (8.8: the bosses and their parts too, as the game kills them) / gone (a removed sprite still tells its type and kind) |
| `Game.Events.Sprites.Damaged` | `SpriteArgs` (`Amount`: hit points lost) | a sprite lost health |
| `Game.Events.Player.Damaging` | `DamageArgs` (`Amount` settable, `Cancel`) | at once, during the frame, before Link loses health: change or cancel it |
| `Game.Events.Sprites.Damaging` | `DamageArgs` (`Sprite`, `Amount` settable, `Cancel`, `Weapon`, `BySword`, `ByHammer`, `IsUnknownSource`) | at once, before any sprite (game's or mod's) loses health |
| `Game.Events.Program.Launched` / `Quitting` | `FrameArgs` | 8.8: every mod loaded, before the first frame and the startup screens (once) / the game closing (write what the mod keeps) |
| `Game.Events.Program.Paused` / `Resumed` | `FrameArgs` | 8.8: the game paused under a menu (pause menu, options, a pausing mod screen) / runs again |
| `Game.Events.Program.WhilePaused` | `FrameArgs` | 14.3: each frame of the program while the game is paused (a connection that must go on) |
| `Game.Events.Program.FileGiven` | `FileGivenArgs` (`Name`, `Bytes`, `Kind`, `Handled` settable) | 14.3: a file the player opened with Triforge or dropped on the window, of a kind `Mod.Opens` names |
| `Game.Events.Title.Starting` | `CancelArgs` (`Cancel` settable, `Frame`) | 8.8: the intro starts (game started, reset), after its first frame; `Cancel` skips it: the file select as soon as the game is set up |
| `Game.Events.Title.Shown` | `FrameArgs` | 8.8: the title is all there and waits (logo up, Start taken) |
| `Game.Events.Title.AttractStarting` | `CancelArgs` | 8.8: at once, the title's wait ran out: `Cancel` keeps the title another while (asked again) |
| `Game.Events.Title.AttractStarted` / `Left` | `FrameArgs` | 8.8: the attract mode started / the title (or attract mode) left for the file select |
| `Game.Events.FileSelect.Opened` | `FrameArgs` | 8.8: the file select shows |
| `Game.Events.FileSelect.FileCreated` / `FileErased` | `FileArgs(int File)` | 8.8: a new file named (1-3) / a file erased |
| `Game.Events.FileSelect.FileCopied` | `FileCopiedArgs(int From, int To)` | 8.8: a file copied over another |
| `Game.Events.Bosses.Defeated` | `BossDefeatedArgs` (`Boss` the sprite, `Id` a `BossId`, `Type` its `BossType`, `Room`, `Dungeon`) | 8.8: a boss beaten, once for the fight: the last Armos knight / Lanmola / Kholdstare, Trinexx's body after its heads, Vitreous after its eyes, Agahnim, Ganon... (its parts: `Sprites.Died`). As it starts to die, before its heart or prize |
| `Game.Events.Menus.ItemMenuOpened` | `FrameArgs` | 8.8: Start opened the item menu |
| `Game.Events.Menus.ItemMenuClosed` | `ItemMenuClosedArgs(ItemId Item)` | 8.8: the item menu closed: the item on Y now |
| `Game.Events.World.ChestOpened` | `ChestArgs` (`Source`, `Room`, `Index`, `IsGameChest`, `Item` given) | 8.8: a chest opened (its item after ItemGiving's changes) |
| `Game.Events.World.DungeonEntered` / `DungeonLeft` | `DungeonArgs(Dungeon Dungeon)` | 8.8: Link came into / left a dungeon |
| `Game.Events.Player.ItemUsing` | `ItemUsingArgs` (`Item` an `ItemId`, `Cancel` settable) | 8.8: before the frame, Y pressed for the item on Y with Link free to use it: `Cancel` hides Y from the game this frame |
| `Game.Events.Player.BunnyChanged` | `BunnyArgs(bool IsBunny)` | 8.8: Link turned into a bunny or back |
| `Game.Events.Text.Closed` | `MessageClosedArgs` (`Message`, `Answer`: the choice, -1 none) | 8.8: a text box closed |
| `Game.Events.Story.Ended` | `FrameArgs` | 8.8: Ganon beaten, the ending starts |
| `Game.Events.Text.Showing` / `Shown` | `MessageShowingArgs` (`Message`, `Text` settable, `HasChoice`, `Skip` settable, `Answer` settable) | Showing: at once, when a text box is about to open in play (not the cutscenes' texts): change its text for this showing, or `Skip` it (a question then gets `Answer`, 0 = first). Shown: its box opened. One message's own: `message.Showing` / `Shown`. mods/Randomizer's "No dialogues" |

Order within a frame: StateLoaded, Game, World, Link, Sprites, Text, Game.Events.Frame.Ended (the Before... events are raised
during the frame, when the game is about to act).
`Buttons` flags: `B Y Select Start Up Down Left Right A X L R`. `GameModule`: the game's main modules
(`Dungeon = 7`, `Overworld = 9`, `Interface = 0x0e` for menus/text, `GameOver = 0x12`...).

## What a mod sees

A mod builds against `Triforge.Api` (everything, as objects: `using Triforge.Api;`, next section) and, for its HD screens
only, `Triforge.Presentation.Ui` (`UiPainter`, `UiInput`, `UiTheme`, `UiTextSize`), never the game or the
engine underneath (`mods/Mod.props`: no transitive references). What a mod needs from the game goes through here.

## The game as objects (namespace Triforge.Api, src/Triforge.Api) - ModApi 4.1

The layer above the modding layer: everything that lives in the game is an object of a kind, with its numbers and
its events. `using Triforge.Api;` next to `using Triforge.Api;` (one name in both: `Npc`; a mod using both
namespaces and the API's people writes `using Npc = Triforge.Api.Npc;` until ModApi 5.0 retires the old one).
Ids generated by `tools/scripts/gen_api_ids.py` (its tables are the source: a kind or a name changes there).

**Shape** (shared behavior in the lowest class or interface, never copied into each kind):
```
IGameObject (Name, Exists, Properties)      IPlaced (X, Y, Z, Floor)
  IActor : both (Kind, Type, VelocityX/Y/Z, Facing, IsAlive, HitBox)
    ICreature : IActor (Health, Damage(n), Kill())
Actor (abstract: IActor + Removed, Center, Touches, SetVelocityToward/AwayFrom)
  Creature (abstract: ICreature + Damaged, Died)
    Sprite (abstract) -> Enemy (Boss), Npc, Pickup, Prop, Hazard, Projectile, EffectActor
    PlayerCharacter (Link)
  Ancilla (no health)
ActorType (abstract: Name, Kind, Properties, Spawned, Removed, Instances)
  CreatureType (abstract: + Damaged, Died, Spawn(x, y))
    SpriteType -> EnemyType, BossType, NpcType, PickupType, PropType, HazardType, ProjectileType, EffectType
    ModActorType (a mod's ModSpriteType)
  AncillaType (+ CanLaunch, LaunchFromLink())
```
`ActorKind`: Enemy, Boss, Npc, Pickup, Prop, Hazard, Projectile, Effect (sprites; ancillas: Effect, Prop), Weapon,
Spell (ancillas), Player. `Facing`: Up, Down, Left, Right (the game's order). `Box(X, Y, Width, Height)`: Right,
Bottom, Overlaps, Contains. `Placement`: `a.DistanceTo(b)`, `a.DistanceTo(x, y)`, `a.FacingToward(b)` on any IPlaced.

**Game** (the entry):
- Registries `Game.Sprites` (all 243 sprite types), `Enemies` (82), `Bosses` (18), `Npcs` (51), `Pickups`, `Props`,
  `Hazards`, `Projectiles`, `Ancillas` (67 ancilla types). `Registry<TId, TType>`: `[EnemyId.Octorok]`,
  `["Octorok"]` / `["green sword soldier"]` (the id's name or in words, any case), `[index]`, `Count`,
  `Find(name)` (null if none), `Contains(id)`, foreach. Ids: `SpriteId` (all), `EnemyId`, `BossId`, `NpcId`,
  `PickupId`, `PropId`, `HazardId`, `ProjectileId` (same values as the game's sprite types), `AncillaId`.
- `Game.ModTypes`: the mods' sprite types as actor types, `["MyMod.Slime"]` (full id), `Find(id)`, `Of(myModSpriteType)`, Count.
- `Game.Actors` (`ActorQuery`, read anew each time it is walked): every sprite and ancilla there now, not Link;
  `At(spriteSlot)`, `AncillaAt(slot)`. Every filter gives an `ActorQuery<T>` again, so they chain in any order
  (`Game.Actors.Enemies.Alive.Near(Game.Link, 64).NearestTo(Game.Link)`): `Where(f)`, `Of<U>()`, `OfKind(kind)`,
  `OfType(type | SpriteId | AncillaId)`, `Near(place | x, y, radius)`, `Alive`, `Touching(box | actor)`, `Sprites`,
  `Creatures`, `Enemies` (bosses too), `Bosses`, `Npcs`, `Pickups`, `Props`, `Hazards`, `Projectiles`, `Ancillas`,
  `NearestTo(place)` (of the query's class: an `Enemy` from `.Enemies`); LINQ on top as on any list.
- `Game.Link` (`PlayerCharacter`).

**Types**:
- `SpriteType.Health` / `ContactDamage` (the damage group, 0-9) (get, set): for every sprite of the type when it is set
  up, the game's own set-up of some types included (the Octorok's health by world...); `OriginalHealth`,
  `OriginalContactDamage`; `Reset()` gives the game's back. `Id`. The groups' damage by mail: `Game.Rules.Enemies[group, mail]`.
- `CreatureType.Spawn(x, y)`: one in the world (world pixels), set up by the game as its own; null when no slot.
- `AncillaType.LaunchFromLink()`: one put in the world as Link's item does (where he stands, the way he faces):
  Bomb, Arrow, Boomerang, FireRodShot, IceRodShot, LampFlame, SomariaBlock, MagicPowder (`CanLaunch`); null when the
  game has no slot. `Id`.
- `Instances`: the actors of the type there now. `Properties`: the mods' data on the type.

**Actors** (one object per life: once the sprite is gone or its slot holds another thing, `Exists` is false and the
new one is another object; keep them across frames safely):
- All: `Name`, `Kind`, `Type`, `Exists`, `IsAlive`, `X`, `Y`, `Z`, `Floor`, `VelocityX/Y/Z`, `Facing`, `HitBox`,
  `Center`, `Touches(other)`, `SetVelocityToward(x, y | target, speed)`, `SetVelocityAwayFrom(target, speed)`,
  `BreakTerrain(rocks = false)` (14.5: the grass, bushes and pots its body touches), `Properties`, event `Removed`.
- `Sprite`: `Slot`, `Raw` (the modding layer's `Sprite`: all its members), `CreatureType`, `SpriteType` (null for a
  mod's), `ModType` (null for the game's), `GameType`, `State` (6 dying, 8 being set up, 9 active...), `Health`,
  `AiState`, `Timer`, `Timer2`, `Frame`, `Damage(n)` (hit points; dies at 0), `Kill()` (the game's death: animation,
  drop), `Remove()` (gone, no death), `Move()`, `TouchesWall()`, `CheckContactWithLink()`, `PlaySound(sfx)`,
  `Draw(image, frame, flipX, dx, dy)`; events `Damaged` (Amount), `Died`.
- `Ancilla`: `Slot`, `Id`, `AncillaType`, `Timer`, `Step`, `HitBox` (the game's, by the way it flies), `Remove()`.
- `PlayerCharacter`: `Health`, `MaxHealth`, `Rupees`, `Magic`, `State` (LinkState), `IsBunny`, `Heal(n)`,
  `Damage(n)` (as a sprite's touch, on the game's next frame: blinking, sound, the game over at 0; his mail does not
  lessen it), `Kill()` (the game over); events `Damaged` (Amount), `Died` (after that frame's `Damaged`).

**Events** (`event Action<ActorEventArgs>`, `e.Actor`, `e.Amount` for damage; a handler that throws is logged, the
others still run):
- On a type, for all its actors: `Spawned` (once the game has set it up: a number changed then holds), `Removed`;
  creatures' types also `Damaged`, `Died`. On one actor: `Removed`; creatures also `Damaged`, `Died` (no `Damaged`
  after `Died`).
- Seen when the slot is looked at and at the end of every frame, so a sprite that turns into another (an enemy into
  its drop) is the first one `Removed` and the other `Spawned`.

**Data** (`PropertyBag` on every type and actor): `static readonly PropertyKey<int> Rage = new("rage", 0);` then
`actor.Properties.Set(Rage, 3)`, `Get(Rage)` (the key's default when unset), `Has`, `Remove`, `Names`, `Clear`.

```csharp
var octo = Game.Enemies[EnemyId.Octorok];
octo.Health = 12;
octo.Died += e => Game.Link.Heal(8);
Game.Ancillas[AncillaId.Bomb].Spawned += e => e.Actor.Properties.Set(Lit, true);
foreach (var foe in Game.Actors.Alive.Enemies.Near(Game.Link, 64))
    foe.SetVelocityAwayFrom(Game.Link, 24);
var slime = Game.ModTypes["MyMod.Slime"].Spawn(Game.Link.X + 32, Game.Link.Y);
```

### Behaviors: how actors act (src/Triforge.Api/Behaviors) - ModApi 4.2

A behavior runs an actor each frame it is active (state 9 for sprites: not while dying, carried, stunned, nor with
the game paused) **instead of** the game's own code; the game's runs only when the behavior asks for it.
- Where: `type.Behavior = b` (every actor of a game sprite type, a mod's type - instead of its `Update` - or an
  ancilla type) or `actor.Behavior = b` (that one only, before its type's; Link takes none). `actor.ActiveBehavior`:
  the one running it. Setting or taking one away stops the old one at once (`Stop`); null gives the game's own back.
- `IBehavior`: `Start(actor)` (first frame it runs that actor), `Update(actor)`, `Stop(actor)` (another took its
  place, it was taken away, or the actor is gone), `Damaged(actor, amount)`, `Died(actor)`. `Behavior` (abstract):
  write `Update`, the rest when needed; `Data<T>(actor)`: this behavior's own data on that actor (made the first time,
  kept while it lives: one behavior object runs many actors). `Behavior.From(a => ...)`: one from a function.
  `Behavior<T>` (`Behavior<Enemy>`, `Behavior<Ancilla>`...): the members take that class; an actor of another class
  is left to the game's own.
- From within: `actor.RunOriginal()` - the game's behavior of this frame (a mod's sprite: its type's `Update`),
  before, after or instead of the behavior's own code; `RunOriginal(move: false)` - the same with the actor kept in
  place: the game's look, attacks and hurts with the behavior's moves. Without it a game sprite is neither drawn nor
  hurt by the game (it draws itself in its own code): use `move: false`, or draw it (`Draw`) and `CheckContactWithLink()`.
- Moves on any actor: `Move()` (by its speed, as the game moves it), `TouchesWall()` (sprites: the game's check
  ahead of its speed, which pushes it back out of the wall as the game does; ancillas: the game's check where it is;
  Link: false), `Step()` (moves and keeps out of walls, true when it ran into one: sprites as the game's do, others
  sliding), `FaceMovement()`, `SetVelocityToward(x, y | target, speed)` / `SetVelocityAwayFrom` (from its X, Y,
  as distances are counted), `DistanceTo(place | x, y)`, `FacingToward(other)`.
- A behavior that throws is logged in Mods/mods.log (`api: behavior ... no longer run, the game's own instead`) and
  no longer runs anywhere; the game's own takes over.
- `CreatureType.Spawn(x, y, onReady)`: `onReady(actor)` runs once the game has set it up (a game type's set-up runs on
  its first frame and would undo a speed or a facing given before), before its type's `Spawned`.

**States** (`StateBehavior`): each actor in one state at a time, by name.
```csharp
var b = new StateBehavior("watch")
    .On("watch", s => { s.Actor.RunOriginal(); if (s.Actor.DistanceTo(Game.Link) < 64) s.Go("charge"); })
    .On("charge", s =>
    {
        s.Actor.RunOriginal(move: false);
        s.Actor.SetVelocityToward(Game.Link, 24);
        s.Actor.Step();
        if (s.Time >= 60) s.Go("watch");
    }, enter: s => s.Sprite.PlaySound(SoundEffect.Secret))
    .On("hurt", new BackOff())                 // a state as an object: IState / State (Enter, Update, Exit)
    .WhenDamaged((s, amount) => s.Go("hurt"))
    .WhenDied(s => Log($"died in {s.State}"));
Game.Enemies[EnemyId.Octorok].Behavior = b;
```
`On(name, update, enter, exit)` or `On(name, IState)`; `First`; `States`; `StateOf(actor)`; `Go(actor, state)` (from
outside, at once). `StateContext`: `Actor`, `Sprite` (null for an ancilla), `State`, `Previous`, `Time` (frames in the
state, 0 the first), `Data` (a PropertyBag kept from state to state), `Go(state)` (within a frame: once its code is
done, Exit then the other's Enter; going to the state it is in starts it again). Unknown state: an exception (logged).

**Ready ones** (`Behaviors`; speeds in 1/16 pixel per frame, a target left out is Link). The moving ones are
`MoveBehavior`s: the game's look and fight each frame with the actor kept in place (`GameLook`, true; false: moves
only), then their steering, `Step()`, `FaceMovement()`; write one with `Steer(actor, data, blocked)`.
- `Original` (the game's own), `Still()`, `Chase(speed, target)`, `Flee(speed, from)`,
  `KeepDistance(min, max, speed, from)`, `Wander(speed, radius = 64, turnEvery = 60)` (around where it started, turning
  at a wall), `Patrol(speed, loop, params (int X, int Y)[] points)` (back to the first, or back and forth).
- `Shoot(projectileType, every, speed, range = 0, target)`: one of the type (e.g. `Game.Projectiles[ProjectileId.OctorokRock]`)
  from its place every N frames, aimed once set up; it does not move: put it with a moving one.
- 14.19: `Hunt(speed, target, reach = 512)`: a chase by a way around walls, pits and water (`Sprite.WalkTo`, `FindWay`, `WayAhead`);
  `ShootAhead(projectileType, every, speed, range, target, skill = 1)`: aimed where the target will be; `Watch(turnEvery)`: looks around.
- 14.19: `Squad(params Tactic[])`: one behavior for many that think together, each taking the first strategy that suits it (`When`, `Most`, `For`,
  `Rest`; or `Choose`): `Tactics.Rush/Flank/Surround/KeepBack/Retreat/Hide/Guard/March`, `Tactic.From(behavior | function)` or a class.
  `Sight`, `CallRange`, `Callers`, `Alert`: lookouts. `Game.Feuds`: creatures that hate each other. `Sprite.Body`: a body of any size.
  The guide: docs/wiki/Enemies-That-Think.md.
- 14.23: `Trait`s on any creature (`Sprite.Traits`, `CreatureType.Traits`): `Game.Traits.Flying/Huge/Tiny/Elite/Fire/Ice/Magic`, a mod's own by
  `ModContext.AddTrait`; `ModContext.AddBreed`: a kind made of a type and traits. The guide: docs/wiki/Enemy-Traits.md.
- 14.24: effects on creatures and Link (`Creature.Statuses`): `Game.Statuses.Burning/Frozen/Slowed/Shocked/Poisoned`, a mod's own by `ModContext.AddStatus`; given by
  code, weapons (`Game.Statuses.OnWeapon`) or traits (`Trait.Inflict`). `Game.Elements` for strengths and weaknesses. The guide: docs/wiki/Elements-and-Effects.md.
- 14.25: fights in waves (`ModContext.AddWaves`, `WaveSet`, `WaveBudget`, `WavePlaces`) and types of rooms (`Room.Types`): `Game.RoomTypes.Clear/Waves/Survive/
  TimeLimit/NoHits/TorchesInOrder/FallingFloor`, a mod's own by `ModContext.AddRoomType`. The guide: docs/wiki/Waves-and-Room-Types.md.
- 14.26: `BigRoomRules.OwnPictures/OwnColors`, `Sprite.PicturesFrom` (sprites drawn as in another room), `Room.PutObjectsBack()`,
  `Game.Events.Sound.EffectPlaying`, `Game.Sound.CancelEffect`. The guides: docs/wiki/Joined-Rooms.md, docs/wiki/Sound.md.
- 14.28: fight scores (`ModContext.AddScoring`, `Scoring`, `ScoreRule`, `FightTally`, `ScoreCard`; `WaveSet.Scoring`, `Room.Scoring`, `Scoring.Start`,
  `World.FightScored`), types of rooms in every room of a big room. The guide: docs/wiki/Fight-Scores.md.
- 14.29: `ModContext.AddHealthBars` (`BarsFor`, `BarsPlace`, `BarPart`), `AddDamageNumbers`, `AddWaveCounter`; `ResultsScreen`, `Scoring.ResultsAfter`; `ShopPage`,
  `Game.Shops.OpenPage`. `PictureStyle.FootY/Stands`, a mod's own `GameEvent<T>`, `Raise`. The guide: docs/wiki/Fight-Screens.md.
- 14.30: perks (`ModContext.AddPerk`, `Perk`, `PerkPart`), their sets and the choice of cards (`ModContext.AddPerkSet`, `PerkSet`), the numbers they change (`Game.Perks`,
  `ModContext.AddPerkNumber`), `DamageArgs.Sword` (`SwordBlow`). The guide: docs/wiki/Perks.md.
- 14.32: loot tables (`ModContext.AddLootTable`), weapons (`AddWeapon`, `WeaponStroke`), quests (`AddQuest`, `QuestGoal`), companions (`AddCompanion`, `AddCompanionClass`), random
  floors (`AddRandomFloor`, `FloorShape`), things mods offer each other (`Offer`, `Game.Mods.TryCall`), bigger cutscenes (`Cutscene.Together`, `SceneActor`), pictures and shapes of Tiled's
  tiles, `Game.Events.Input.Player`. The guides: docs/wiki/Loot-Tables.md, Weapons-of-Your-Own.md, Quests.md, Companions.md, Random-Floors.md, Mods-Working-Together.md.
- 14.34: what items do, from anything (`Game.Tools`, `Tool`, `ToolWork`, `ModContext.AddTool`), and Link's actions by code (`Game.Link.Dash`, `SpinAttack`, `SwingSword`, `Use`,
  `Dig`); `World.PegPounded`, `TorchChanged`, `ToolUsing`, `ToolDid`. The guide: docs/wiki/What-Items-Do.md.
- 14.38: puzzles of a room (`Game.World.Puzzles`, `PuzzleInput`), the things of a room told apart (`Game.World.Rooms.Blocks`, `Torches`, `Plates`, `Doors`), single shutters and locks (`RoomDoorNow.Open`), plates and
  switches of a mod's own (`ModContext.AddSpot`), what strikes (`Game.World.Blows`, `World.Struck`), why something didn't start (`Spots.Trace`), four more event triggers, seven more ready traits, `Room.Bring`.
  The guides: docs/wiki/Puzzles-and-Switches.md, docs/wiki/Enemy-Traits.md.
- 14.39: the two levels of a room told apart (`RoomThing.Layer`, a level for `PuzzleInput.Plate`, `Torch`, `BlockMoved`, `BlockOn`, `AnyBlockOn`), and a thing found by its id (`Game.World.Rooms.FindThing`).
- 14.40: what mods put in a room shows in a mod's copy of it too (`Room.ShowsWhatIsPutIn`; `Room.StandsFor` does it by itself).
- 14.37: any tiles in any room or area (`TileLook`, `TilePatch`, `Tiles.SetLookInRoom`, `SetPatch`, `SetPatchInRoom`, `RoomObject.Look`, `RoomBlock.Look`, `RoomTorch.Look`, `RoomDefinition.Floor1Look`), things to cut and lift in them (`LooseKind`), tiles changed or new (`Tiles.SetTile`, `SetTileInRooms`, `TileLook.WithTile`, `TilePatch.OfPicture`). The guide: docs/wiki/The-World.md.
- 14.36: Link drawn whole (`Game.Link.Body`, `LinkBody`), Link in parts (`Game.Link.Shown`, `HiddenParts`, `BodyPicture`, `ShieldSide`); `Tiles.BehaviorAt` on a whole joined floor; `Game.Replay.Try` (`GameTrial`, `GameMoment`);
  `Game.Graphics.ReadGamePicture`, `ReadWindow` (`ScreenCopy`), `DrawBesideHud`, `HudSide`. The guides: docs/wiki/Graphics.md, docs/wiki/Bug-Reports-and-Replays.md.
- 14.35: companions swim (`Companion.InWater`, `SwimLook`, `PersonLook.HeadRows`), line up behind the game's own follower (`Game.Companions.BehindFollower`, `Game.Link.FollowerNow`);
  what they do while Link stands still (`Companion.Idles`, `CompanionIdle`); `Sprite.IsFairTarget`, `IsFairTargetFor`. The guide: docs/wiki/Companions.md.
- `All(params parts)` (each frame in order, the game's look once), `When(test, then, otherwise = Original)`,
  `Near(range, near, far = Original, target)`.
```csharp
Game.Enemies[EnemyId.Moblin].Behavior = Behaviors.Near(96,
    near: Behaviors.All(Behaviors.KeepDistance(48, 80, 12), Behaviors.Shoot(Game.Projectiles[ProjectileId.OctorokRock], 40, 24)),
    far: Behaviors.Wander(8));

class Homing : Behavior<Ancilla>                       // Link's arrows turn toward the nearest enemy
{
    public override void Update(Ancilla a)
    {
        if (Game.Actors.Enemies.Alive.NearestTo(a) is { } foe) { a.SetVelocityToward(foe, 48); a.FaceMovement(); }
        a.RunOriginal();                                 // the game's flight: its walls, its hits
    }
}
Game.Ancillas[AncillaId.Arrow].Behavior = new Homing();
```
The game's own rules still hold under a behavior: an arrow flying over some tiles goes above the sprites (its
`objprio`) and then hits only those that take it there (`sprite_defl_bits` 2).

### Texts: every text there is (src/Triforge.Api/Texts, Presentation's Ui/EngineTexts) - ModApi 4.3

Every text, the game's and the engine's, is reached here: read it, change it, give the original back. Each is an
`IText` (namespace `Triforge.Presentation.Ui`): `Name`, `Original`, `Text` (get: shown now; set: another, everywhere
it shows; null: the original back), `IsChanged`, `Reset()`. `Game.Texts.All`: all of them (the game's messages, the
mods' texts, then the engine's).

**The text box's texts** (`Game.Texts`, a `TextRegistry`): every one is a `Message`, written in the notation of the
game's texts (zelda3 assets/dialogue.txt): letters, `[commands]` (`[Name]`, `[Choose]` / `[Choose2]` / `[Choose3]`,
`[Item]`, `[2]` / `[3]` lines 2 and 3, `[Scroll]`, `[Waitkey]`, `[Speed 02]`, `[Wait 05]`, `[Color 07]`,
`[Window 02]`, `[Position 01]`, `[Number 00]`, `[Sound 45]`...) and symbols (`[A]` `[B]` `[X]` `[Y]` `[Up]`... `[...]`
`[Ankh]` `[LinkL]` `[1HeartL]`...). A text with no `[2]`, `[3]` or `[Scroll]` is cut into the box's lines by itself
(28 letters, a wait every 3 lines). Accented Latin letters are drawn from the game's own (TextFont).
- `Game.Texts[id]` (the game's 0x000-0x18D, or a mod's), `Find(id)` (null if none), `GameCount`, foreach (the game's,
  then the mods'), `Search(words)`.
- `Message`: `Id`, `IsGame`, `Name`, `Original` (the game's as in its files - decoded exactly: encoding it back gives
  the game's own bytes -, a mod's as first given), `Text` (an unknown `[command]` throws at once), `SetText(() => ...)`
  (made each time it shows), `Reset()`, `IsChanged`, `HasChoice`, `Show()` (as the game's people do, as soon as Link
  walks around), `Properties`. What shows, from the first: this showing's text (`Showing`), a made one, a mod's, the
  original. With none of them, the game shows its own bytes exactly.
- Events, on one message or on `Game.Texts` (all): `Showing` (about to show, in play - not the cutscenes' texts:
  `e.Text` changes this showing only; `e.Skip = true` goes on as if it closed at once, a question getting
  `e.Answer`), `Shown` (its box opened).
- `Game.Texts.Add(text)` / `Add(() => ...)`: a mod's new text (from 0x1000). `Game.Texts.Show(text)`: a one-off line.
  `LastChoice`: the last question's answer (0 = the first).

**The engine's texts** (`Game.Texts.Engine`, an `EngineTextRegistry`): every text of the engine's own screens, by key,
each an `EngineText` (`Key`, `Where` - where it shows, in words -, `Original`, `Text`, `IsChanged`, `Reset()`,
`Format(parts)`): `this[key]`, `Find(key)`, `Count`, foreach, `Search(words)` (in the text, the original or the key),
`ResetAll()`. `Original` is the English; `Text`, with nothing set, the player's language when the launcher has it
(docs/dev/launcher.md, "The languages"): a text set by a mod is shown as given.
- Keys: `pause.*` (the pause menu and its questions; `pause.band` the PAUSE band), `options.title`, `options.on` /
  `options.off`, `options.restart`, `options.atonce`, `options.nextstart`, `options.original` ("Original game: {0}"),
  `options.reset*` (each tab's last line), `options.whose.*`; every setting's `options.<TAB>.<Key>.label`, `.help`,
  `.choice.<n>`, `.choicehelp.<n>`, the tabs `options.tab.<TAB>` (the MODS tab's lines: the mods' names);
  `hints.*` and `keys.*` (the keys' help at the screens' foot); `mods.*` and `modmenu.*` (a mod's page and menus);
  `savemods.*` (a game file saved with other mods); `loading.*` (the loading screen, its steps); `dungeonmap.*`,
  `items.pages.l` / `.r`, `spawn.*` (pictures the engine draws in the game's style).
- A text with `{0}`, `{1}`... gets its parts when shown (a count, a name): keep them in a changed text (one that
  does not fit them shows the original).
- Drawn in the game's pictures (the item menu's names, the title, the file select's letters): graphics, not texts.

### Graphics: every graphic, and the actors' looks (src/Triforge.Api/Graphics) - ModApi 4.4

**Every graphic** (`Game.Graphics`, a `GraphicsRegistry`): each is an `IGraphic` (`Name`, `IsChanged`, `Reset()`);
`All` holds them all, `ResetAll()` gives every one back. Colors are RGBA `uint` (0xAABBGGRR; `Colors.Rgb(r, g, b)`,
`Colors.FromSnes` / `ToSnes` for the game's 15-bit colors).
- `SpriteSheets` (108: enemies, people, items, effects; 0x67-0x6B the HUD's and menus', with the words drawn there:
  the item menu's names, PENDANTS, CRYSTALS, EQUIPMENT...), `BackgroundSheets` (115: the rooms', the world's), by
  number. A `GraphicsSheet`: `Kind`, `Index`, `Bits` (3: 64 tiles, 8 colors, a 128 x 32 picture; 2 for 0x67-0x6B:
  128 tiles, 4 colors, 128 x 64), `Height`, `Raw` / `OriginalRaw` (the game's decompressed bytes), `Indexes` /
  `OriginalIndexes` (color numbers, 0 transparent, row by row), `Picture(colors, frameWidth, frameHeight)` /
  `OriginalPicture` (null colors: greys), `Replace(indexes)`, `Replace(picture, colors)` (each pixel to the nearest
  color), `ReplaceRaw(bytes)`, `Reset()`. The game loads a place's sheets when it comes in: a change shows from the
  next place, room or area loaded. Written back, every sheet's numbers give the game's own bytes.
- `Palettes` (by name: every `kPalette_*`, `kHudPalData`, `kOverworldMapPaletteData`): a `GamePalette` - `Count`,
  `this[i]` (get / set a color), `All`, `Original`, `Set(first, colors...)`, `Reset()`; from the next place loaded.
- `ScreenColors`: the 256 colors on the screen now (0-127 the scenery's, 128-255 the sprites'), get / set at once
  (the game writes them again when a place comes in, a flash or a fade plays).
- `Link`: `Original`, `Current` (get / set a `LinkSprite`: sheet and palettes, at once), `Load(zsprPath)`,
  `Standing(mail, gloves)` (16 x 24), `IsChanged`, `Reset()`.
- `Font` (the text box's letters: 8 x 16 pixels of values 0-3, 1 the letter's color): `Picture(text, rgba)`,
  `HasLetter(c)`, `Letter(c)` (a game letter's pixels), `Redraw(c, pixels, width)` (a game letter, everywhere the box
  shows it), `Add(c, pixels, width)` (a letter the game has not), `Reset()` (the game's letters back).
- `Buttons[Buttons.A]`: a `ButtonPicture` - `Picture` (get / set a mod's in its place), `Original`, `Reset()`;
  `Buttons.All` the single buttons'.

**Looks** (`ILook`, `Look`): how an actor is drawn, in the game's place, each frame - the game still runs it (its
behavior, its body, its hurts), only its picture is the look's: what the game drew of it is hidden, the look drawn
with the game's priority.
- On a type (`type.Look`: the game's sprite types, the mods' - instead of their `Draw` -, the ancilla types) or on
  one actor (`actor.Look`, before its type's; Link's look is `Game.Graphics.Link`); `actor.ActiveLook`.
- A sprite's look shows while it is active, carried, stunned, and blinks while it dies; falling into a hole,
  drowning, burning and the like stay the game's. An ancilla's shows all its life.
- `Look(image)`: `Image` (cut in frames), `Frames` (played in turn; null all), `FrameTime` (game frames each, 8),
  `FrameOf` (the frame for an actor: by its state, facing...), `OffsetX` / `OffsetY` (from the actor's place, the top
  left of its 16 x 16 body; raised by its height), `MirrorWhenFacingLeft`, `Shadow`. Or write an `ILook`
  (`Draw(actor, priority)`, drawing with `ModGraphics` / `actor.Draw`).
- A look that throws is logged and taken away (the game's picture again).
```csharp
var slime = ModImage.Load(ctx.PathOf("Content/slime.png"), 16, 16);
Game.Enemies[EnemyId.Octorok].Look = new Look(slime) { FrameTime = 10, MirrorWhenFacingLeft = true };
Game.Ancillas[AncillaId.Arrow].Look = new Look(ModImage.Load(ctx.PathOf("Content/bolt.png"), 8, 8));

var hud = Game.Graphics.SpriteSheets[SpriteSheetId.Menu2];
var words = hud.Picture();                      // 128 x 64, 4 greys
hud.Replace(myWords, new uint[] { 0, 0xff303030, 0xff909090, 0xfff8f8f8 });
Game.Graphics.Palettes[PaletteId.MainSprites][3] = Colors.Rgb(255, 0, 0);
Game.Graphics.Font.Redraw('e', pixels, 6);
```

**Materials** (ModApi 14.48): `actor.Material = new EntityMaterial { Opacity = 55, Hue = 120, Effect = EntityPixelEffect.Pulse, Strength = 40 }` draws one sprite or effect see-through, in other colors or with an
effect; `Game.Enemies[EnemyId.Octorok].Material` does it for a whole type, `SpriteVariant.Material` for a variant. Values are absolute, never added up; `null` gives the pictures back. The palette it shares with others,
its shadow and what it does do not change. `Shader` takes a formula, `rgb(b, g, r)`: `r g b time` from 0 to 1, `+ - * /`, min, max, clamp, mix, sin, cos, abs; nothing is run.

### The world, the items, the game file (src/Triforge.Api/World) - ModApi 4.5

**The world** (`Game.World`, a `WorldRegistry`):
- `Here` (the `IPlace` Link is in: a `Room` or an `Area`; null on the title, the file select, the story's demo, the
  credits), `Area`, `Room`, `IsIndoors`, `IsPlaying`, `IsDarkWorld`, `Kind` / `Name` (the world), `ModWorld`,
  `CurrentDungeon`, `OverworldArea`; coming into a place: `Game.Events.World.AreaEntered` / `RoomEntered`.
- `Rooms[id]` (the game's 0x000-0x127, a mod's new ids; foreach the game's): a `Room` - `Definition` (what the game
  loads: a copy of its `RoomDefinition`: header, objects, doors, sprites, chests, secrets...), `Original`,
  `Change(r => ...)` / `Set(definition)` (from the next time it loads), `Reset()`, `IsChanged`, `Sprites`, `Chests`,
  `WorldX(x)` / `WorldY(y)` (a room pixel in world pixels), `Exit` (a new room's way out), `ForgetState()`, `Flags` /
  `IsChestOpened(i)` / `SetChestOpened(i, on)` (the game file's), `BigRoom`, `IsGame`, `IsHere`, `Properties`.
  `Game.World.Rooms.Checks`: the engine's door slots, a room's frame, a test arrival.
- `Areas[AreaId]` (the Light World, the Dark World, the special areas; a large one by its top left): an
  `Area` - `Tile(x, y)` (map16, a mod's included), `OriginalTile`, `SetTile`, `ResetTile`, `AddSprite(x, y, SpriteId)`,
  `RemoveSprite`, `HideGameSprite` / `ShowGameSprite`, `Flags` (the game file's), `IsLarge`, `IsDarkWorld`, `IsHere`, `Properties`; tiles in 16 x 16
  tiles from its top left; from the next time it loads.
- `Entrances[EntranceId]`: `Room`, `PlayerX`, `PlayerY` (get / set: where the door leads), `IsChanged`, `Reset()`.
- `Dungeons[DungeonId]` (`Sewers`, `HyruleCastle`, `EasternPalace`... `GanonsTower`): `Name`, `Prize`
  (get / set), `OriginalPrize`, and the game file's `Keys`, `HasBigKey`, `HasMap`, `HasCompass` (get / set), `IsHere`.
- `Exits[RoomId]` (the exit out of a game's room; `Find`: or null; `All`): an `Exit` - `Room`, `Values` (its 12 values), `Area` (an AreaId), `Set(values)`, `Reset()`; `Exits.Add(AreaId, x, y)` makes one and gives it.

**Link's items** (`Game.Items`): an `Item` per Y item (`Items[ItemId.Hookshot]`) and per piece of equipment
(`Items[Equipment.Sword]`), or by name (`Items["boots"]`): `Name` (at its level), `Level` (get / set at once - the
sword's, shield's, armor's look and colors with it), `MaxLevel`, `OwnedLevel`, `Has`, `Give(level)` (the next by default),
`Take()`, `Icon`, `IconAt(level, fromGameData)`, `Equip()` (on Y); `YItems`; `Bottles[0..3]` (`Content` a
`BottleContent` get / set, `Name`, `Icon`, `Equip()`), `Equipped`, `EquippedBottle`; `Pendants` / `Crystals` (each a
`DungeonPrize`: `Has`, `Give()`, `Take()`, `Name`, `Icon`; `DungeonPrize.Pendant(1-3)`, `DungeonPrize.Crystal(1-7)`);
the HUD's icons `RupeeIcon`, `BombIcon`, `ArrowIcon`, `KeyIcon`, `HeartPieceIcon`, `DigitIcon(n)`, `RupeePicture(SpriteId)`,
`ReceiptIcon(ReceiptId)`. Link's counters are `Game.Link`'s, the story's step `Game.Story.Progress`.

**The game file** (`Game.File`): `Number`, `HasSave(file)`, and its bytes for what the objects do not cover:
`Game.File[offset]`, `Game.File.Words[offset]` (get / set; the offsets in `docs/api`).

### JSON definitions and hot reload (src/Triforge.Api/Data) - ModApi 4.5

Content with no C#: every loaded mod's `Data/*.json` files are read once every mod is loaded (in name order),
applied through the API, and read again while the game runs whenever one changes - or a file of the mod's
`Content` folder (a picture): what a file gave is undone first, so it always gives what it says now; a file
deleted gives nothing. A bad entry is logged (Mods/mods.log: `api: Data/x.json: section.key: why`) and skipped, the
others applied. `Definitions.Applied` (path, problems), `Definitions.Files`, `Definitions.ReloadAll()`. Comments and
trailing commas are allowed; numbers may be written `"0x5C"`; colors `"#RRGGBB"` or `"#RRGGBBAA"`.
```json
{
  "types": {
    "Octorok": { "health": 12, "contactDamage": 2,
                 "look": { "image": "Content/slime.png", "frameWidth": 16, "frameHeight": 16, "frameTime": 10,
                           "frames": [0, 1], "offsetX": 0, "offsetY": 0, "mirror": true, "shadow": false },
                 "behavior": { "chase": { "speed": 16 } } },
    "Arrow": { "look": { "image": "Content/bolt.png", "frameWidth": 8, "offsetX": -4, "offsetY": -4 } }
  },
  "enemies": {
    "Slime": { "health": 6, "contactDamage": 1, "rulesFrom": "0x8F", "hitBoxShape": -1, "staysOffScreen": false,
               "look": { "image": "Content/slime.png", "frameWidth": 16 },
               "behavior": { "near": { "range": 80, "near": { "chase": { "speed": 12 } }, "far": { "wander": { "speed": 6 } } } } }
  },
  "spawns": [ { "area": "LinksHouse", "type": "Slime", "x": 360, "y": 260 }, { "room": "LinksHouse", "type": "Octorok", "x": 300, "y": 300 } ],
  "texts": { "SignLostWoods": "Ah, [Name]!" },
  "engineTexts": { "pause.continue": "Back to it" },
  "palettes": { "MainSprites": { "3": "#FF0000" } },
  "sheets": { "sprite Moldorm": { "image": "Content/sheet.png", "colors": ["#000000", "#181818", "#404040", "#686868", "#909090", "#B8B8B8", "#E0E0E0", "#F8F8F8"] } }
}
```
- `types`: a game sprite type (its id name or its name in words), an ancilla type, or a mod's sprite type (full id,
  or this mod's enemy's id): `health` and `contactDamage` (the game's sprite types), `look`, `behavior`.
- `enemies`: this mod's new sprite types (`ModSpriteType`s made from the file: `health`, `contactDamage`, `rulesFrom`,
  `hitBoxShape`, `staysOffScreen`, `look` - give one: the type draws nothing itself -, `behavior`; with no behavior it
  stays in place, hurting and hurt as the game's). Their full id is `<ModId>.<id>`.
- `behavior`: one name with its numbers, or a name alone (`"still"`), or a list (all of them): `original`, `still`,
  `chase {speed}`, `flee {speed}`, `keepDistance {min, max, speed}`, `wander {speed, radius, turnEvery}`,
  `patrol {speed, loop, points: [[x, y], ...]}`, `shoot {type, every, speed, range}`, `all {parts: [...]}`,
  `near {range, near, far}`; the moving ones take `gameLook` (true: the game's look and fight kept).
- `look`: `image` may be a drawing of Aseprite, with `tag` and `layers` in place of the frames' numbers.
- `maps`: maps of Tiled, `{ "file": "Maps/cellar.tmx", "room": "LinksHouse", "x": 0, "y": 0 }`, or `area` (`TiledMap`; see `wiki/Tiled-and-Aseprite.md`).
- `spawns`: a sprite type put in a room (`x`, `y` in the room's pixels) or an area (in the area's pixels from its top
  left) each time Link comes in.
- `texts` (the text box's messages by number), `engineTexts` (the engine's texts by key), `palettes` (by name: color
  number -> color), `sheets` (`"sprite N"` / `"background N"`: a picture of 128 x 32 - 128 x 64 for the 2-bit ones -
  and its colors).

### Several players in one file who fall - ModApi 14.45

A player with no heart left lies there five seconds, then stands again beside another one. `Game.Events.Player.GettingUp` decides otherwise:
`e.Health` (how much health they come back with) or `e.StaysOut` (they are out). Who is out is a spectator, drawn nowhere and touched by
nothing: their view goes with one of those who stand (L, R: another one) or where they look with the cross, over the whole room or area (A or B:
back), and Y or X shows a place to everybody. Their buttons do nothing else, and the game never follows them. `LinkPlayer.IsSpectator`, `Watched` (whom
they follow; null while they look around), `Watch()` and `GetUp(health)`. Nobody stands any more: the game's own end.
`Game.Players.StayTogether = true` as a file starts keeps the players of several devices together (the same doors, the same place) until the title.

14.51:
- `Game.Players.SpectatorControls = false`, said as a file starts, until the title: the game leaves the buttons of those who are out alone, and its box stays away; they come through `Input.ReadOther` (the first player's through `Input.Read`).
- `LinkPlayer.Device` (`PlayerDevice`), `ButtonName(button)`, `DrawButton(painter, button, x, middleY, draws)`: what somebody plays with, and a button as their own device has it.
- `Player.FallingBelow` with `StaysHere`: one falls, the others stay. `LinkPlayer.FellBelow` meanwhile (`IsDown` too), `FallOn()`: everybody falls after all, `GetUp(health)`: back at once. A state has who is gone, and for how long.

### Players the computer plays - ModApi 14.51

`ComputerPlayer Game.Players.AddComputer(PlayerColor color, string name = "")`: one more Link in the game file, and the mod holds his buttons (`Held`, from the next frame on). Null when four play already or no file is played.
`Link` (null until he is in, a frame later or as soon as the first player stands free), `IsPlaying`, `IsThere`, `Leave()`; `Game.Players.Computers`; `LinkPlayer.IsComputer`. He has no view, no part of the HUD and no controller, and
the camera does not stand back for him. His buttons are in the frame's `OtherPlayers` as anybody's: a replay and the other devices of the network have them from there, and there `Held` is not heard. All leave at the title and as the
mods are unloaded. Within the engine: `Engine.Play.ComputerPlayers` (who there is), `Partners.Computers.cs` (which Links), `Input.Party` (their seats, `Party.Computer`).

`LinkPlayer.Disguise`: another color for a while, a player alone too; over at the title, kept in a state.

`Game.Players.ShareOnePicture`: one picture for all from the game's own camera, as near as ever, for a scene a mod leads (`Game.Camera`, or the camera's own memory); false at the title. Where the players chose one picture, it glides there and back
(`Partners.Far`, `s_sharedFar`). `Game.Players.InOnePicture`: that choice, with two people at least; not on a split screen. `LinkPlayer.ViewZoom` (0.5 to 1): how far one player's own view stands back on a split screen
(`Partners.ViewZoom.cs`; every view that stands back is drawn as large as the farthest one and shows its part of it, one that does not at its own size: `SplitScreen`, `Ppu.ShowOwn`). `LinkPlayer.Picture()`: each one's Link as the
game drew him this frame, in his color, whoever's turn it is, and where a mod hides Link itself (`Game.Link.IsHidden`).

### Network: sessions, messages, shared actors (src/Triforge.Api/Net) - ModApi 4.6

8.9: `Game.Players` (`GamePlayers`, over `Game.Net.Session`): `All`, `Me`, `Count`, `Joined` / `Left` (`Player`),
`ShowsLinks` (this PC's Link sent - his place and the picture the game drew of him, each new picture once - and the
others' drawn where both play the same place, in their color, their name over them). `Player`: `Peer`, `Id`, `Name`,
`IsMe`, `IsHost`, `Color` (`PlayerColor` by number: Green the host, Blue, Red, Gold...), `Ping`, `Link` (their
`RemoteActor`), `Place`, `IsHere`, `Properties`. `Game.Link.Picture()`: an `ActorPicture(Image, OffsetX, OffsetY)` of
Link as the game drew him this frame (null on the first call: the game starts noting his OAM pieces).
mods/Multiplayer: hosting / joining from its home screen, `--MP_LOOPBACK=1` for tests on one PC (127.0.0.1, no announce).
9.3 - a chat's needs: `server.Print(line)` (a line in the dedicated server's console; the mods' log otherwise),
`server.ConsoleSaid` (the console's `say`: a mod's chat shows it as the server's line; with no such mod every player
gets a notice), `UiScreen.DimsGame` (false: an HD screen over the running game leaves it bright - the chat line;
with `RunsGame` and `TakesKeyboard`). The Multiplayer mod's chat: mods/Multiplayer/Chat.
9.2 - operators, as Minecraft's: `ServerConfig.Operators` (server.json), `Player.IsOperator` (the player hosting, or a name
there; known on the server and on every player's PC): a mod's server part lets operators run the game (Multiplayer: a
race from the operator's game, what is shared, the start). The dedicated server's console: `op <name>`, `deop <name>`.
A mod's world lives around every player (Living World: each player part sends where its Link is, the server draws for
each place with players and sends to the players there).
9.1 - servers as Minecraft's (docs/SERVEUR.md): `ServerConfig.Load(path)` (server.json: Port, ListenAddress, MaxPlayers,
Motd, Password, PasswordAttempts, PasswordBanMinutes, Whitelist / WhitelistNames, BannedPlayers, BannedIps, TempBans,
Announce; `ServerConfig.ProfilePath` the hosting player's), `session.Config` (applied while hosting: bans, whitelist,
password by challenge - `Join(address, port, name, password)`, the password never sent), `session.Kick(peer, why)`,
`session.Logged` (what the server does and refuses), `new ServerQuery(address, port)` + `Pump()` / `Done` / `Status`
(`ServerStatus`: Motd, Players, MaxPlayers, Names, Password, Ping, Differences) for a server list. The dedicated server
`Triforge.Server.exe [folder]` (src/Triforge.Server, Host/DedicatedServer.cs): no player of its own
(`Peer.IsDedicatedServer`, not in `Game.Players`), `server.IsDedicated` (its part keeps its world by itself: LivingWorld's
clock), `server.Command(name, help, words => answer)` adds a console command.
9.0 - the server, as Minecraft's: every mod has two parts. `Mod.LoadServer(ModServer server)` is REQUIRED (abstract):
the mod's part on the server, which decides its world - `server.Share(key, () => state, perSecond)` (sent to every
player's part while it changes, whole to each player who comes), `server.Send(key, msg)` / `Send(player, key, msg)`,
`server.On<T>(key, (player, msg) => ...)` (a player part's request; player null playing alone), `server.Frame` (its
time), `PlayerJoined` / `PlayerLeft`, `IsRunning`. The player's part, on every PC: `ctx.Server` (`ServerLink`) -
`OnShared<T>(key, apply)`, `On<T>(key, handler)`, `Send(key, msg)`, `IsRemote`. Alone or hosting the server is this game
(messages come at once); joined, the host's game is the server and this one's server part sleeps; later a dedicated
server loads the same parts from its own Mods folder. Nothing but messages goes over the network: never a file.
Joining needs the same game and exactly the same mods at their versions (`NetSession.RequireSameMods`: refused with a
line per difference). `Game.Players.IsServer` / `IsRemote`. `Game.Time` / `Game.Weather` are the server's. A mod whose
world nothing decides leaves `LoadServer` empty and says why. LivingWorld: its server part draws the weather and the
life events and shares its choices; its player part applies them. Randomizer: the server shares its seed's hash.
8.10: a shared moment - `Game.Replay.Moment()` (the game now as a replay of no frame), `record.ToBytes()` /
`ReplayRecord.FromBytes(bytes)` to send it, `Game.Replay.Play(record)` on the other PC (the reasons it cannot: another
version, mods, options, picture shape). Played from elsewhere (a replay, a moment), the game is a foreign one until
the title: nothing of it is written to the player's saves (sram.dat, autosave, mods' file data, time played,
achievements). `Game.Graphics.View`: `Current` (`ViewShape(Sides, Taller, WideCamera)`: it changes which enemies are
awake), `Impose(shape)` / `Release()` (a game played together: the host's). `Game.Ui.CloseMenus()`.
8.11: a replay recorded keeps Link's track (`record.Ghost`, a `GhostTrack`: his place and the game's picture of him each
frame; saved beside it as .tfghost, sent with `ToBytes`). Racing it: `Game.Replay.Play(record.StartOnly())` (its start
alone), then `Game.Replay.ShowGhost(record.Ghost, PlayerColor.Blue)` (drawn where he was, in the place Link is in);
`HideGhost()`, `IsShowingGhost`.
14.15: the player's own game goes back, for an item or a song that turns time. `Game.Replay.KeptForRewind = 600` in `Load`
(ten seconds; ten moments a second are kept, about 3 MB), then `Game.Replay.Rewind(frames)`: the frames it will go back, 0
when it cannot. It is shown backwards, then `Rewound` tells the player has the game again; what it costs is taken there, as
Link's magic went back too. To stop at the room's door, ask for no more frames than since `World.RoomEntered` (the frame
count of the events goes back with the game). Unlike a replay or a moment played, the game is still the player's.
mods/Multiplayer: Record from here / Stop and keep (its options page), Replays on the
title (Watch, Race ghost), `--MP_RECORD=FROM,TO` (a run recorded FROM frames after the file started, kept at TO).
mods/Multiplayer's races: `--MP_RACE=N` (host: a race N frames after its file started, `--MP_GOAL=0-3`),
`--MP_FINISH=N` (this player at the goal N frames after the start).

The foundations for mods playing together, on the local network or over the Internet: a host and the players who
join it (a star: the host passes the messages on), typed messages, actors shared, over a transport that can be
replaced. Everything arrives on the game's thread at the end of a frame; a handler that throws is logged.
- `Net.Session` (= `Game.Net`): the session the mods share. `Net.Add(new NetSession())`: a mod's own (a second
  connection; several sides in one game to test on one PC), pumped each frame; `Net.Remove`; `Net.Sessions`.
- `Host(name, port = 47631, transport, announce = true)`: hosts (announced on the local network each second, UDP
  47630). `Join(address, port, name)` (an IP or a host name: the local network's or the Internet's - the host's router
  must let its port in) or `Join(lanGame, name)`. `Leave(reason)` (a host's ends it for all). `MaxPlayers`, `Info` (a
  line for the browsers).
- `IsConnected`, `IsHost`, `Me`, `Peers` (every player, this side's included), `Others`. A `Peer`: `Id` (1 the host),
  `Name`, `Ping` (ms, measured each second), `IsHost`, `Properties`.
- Events: `Connected`, `Disconnected(why)` (left, refused - the game is full, another modding API major version -,
  unreachable, the host gone), `PeerJoined(peer)`, `PeerLeft(peer, why)`.
- Messages: any class System.Text.Json writes (public properties). `Send(msg)` (to all the others), `Send(peer, msg)`
  (to one), `On<T>((from, msg) => ...)`, `Register<T>(name)` (its name on the network, the same on every side; by
  default its full type name). Whole and in order. A message type a side has not registered nor listens to is not
  read there (so a player can send nothing a side does not expect); a player speaks only for itself (the host checks).
- Shared actors: `Share(actor, key, look, perSecond = 20)` sends an actor's place, facing and frame;
  `Share(key, () => new NetSession.SyncState { ... }, look)` a state the mod makes (`X`, `Y`, `Z`, `Facing`, `Frame`,
  `Extra`: its own values); `Unshare(key)`. The others get a `RemoteActor` (an `Actor`: `Peer`, `Key`, `X` / `Y` / `Z`
  smoothed between two states - a jump of more than 128 pixels is not slid -, `Facing`, `Frame`, `Place`, `IsHere`,
  `LookName`, `Extra`; read only), drawn while it is in Link's place with `Net.Looks[look]` (an `ILook` registered on
  that side; none: the mod draws it). `Remotes`, events `RemoteAdded` / `RemoteRemoved` (its player left, unshared, or
  no state for 3 seconds).
- The local network: `Net.Browse()` gives a `LanBrowser`: its `Games` (`LanGame`: name, address, port, players, API,
  info; heard in the last 3 seconds), `Stop()`.
- Tools: `SimulatedLatency` (ms added to every frame this side sends: a far player on one PC), `BytesSent`,
  `BytesReceived`, `Peer.Ping`.
- Transports: `INetTransport` (`Listen`, `Connect`, `Send(connection, frame)`, `Close`, `Poll` on the game's thread)
  - `TcpTransport` is given (`new TcpTransport(IPAddress.Loopback)`: this PC only); another (a relay, a platform's
  network, an MMO's server) plugs into `Host` / `Join` with nothing else changed. The first time a game listens on
  every address, Windows may ask whether its firewall lets it.
```csharp
public sealed class Chat { public string Text { get; set; } }

var s = Net.Session;
s.Host("Lejiww");                                      // or s.Join("192.168.1.20", name: "Zelda")
s.On<Chat>((from, m) => Game.Texts.Show($"{from.Name}: {m.Text}"));
s.PeerJoined += p => s.Send(p, new Chat { Text = $"Welcome, {p.Name}!" });
Net.Looks["MyMod.Ghost"] = new Look(ModImage.Load(ctx.PathOf("Content/ghost.png"), 16, 24));
s.Share(Game.Link, "link", "MyMod.Ghost");             // the others see a ghost where Link is

using var lan = Net.Browse();                           // later: lan.Games -> s.Join(lan.Games[0], "Zelda")
```

### Everything as objects: what is under Game - ModApi 6.0

Every part of the game a mod reaches is an object under `Game`, grouped by domain, each its own sealed class with one
instance (`Game.Sound` is `GameSound`'s; `src/Triforge.Api/Services/`, one file per class, `Class.Part.cs` for a part of
one; `Game.cs` gives them). The engine calls them as a mod does (`GameSound.Instance`); nothing passes the calls on.
The machinery (ModLoader, ModHooks, ModHost, the mods' sprite slots, the screens' drawing) is internal, in the
namespace `Triforge.Modding`.

```
Game.Link        Link (PlayerCharacter): place, state, counters, bonus hearts, worn gear; .Limits
Game.Items       his items and equipment (ItemRegistry); .Mods, .Functions, .Looks, .Inventory
Game.File        the game file played: its number, room and area flags, chests, bytes
Game.World       where the game is (WorldRegistry); .Rooms, .Areas, .Entrances, .Dungeons, .Exits, .Secrets, .Tiles,
                 .Overworld, .ModWorlds, .Lights, .SafeZones, .Map
Game.Actors      the actors there now, spawning, the sprite slots, the game's people
Game.Sprites, .Enemies, .Bosses, .Npcs, .Hazards, .Pickups, .Projectiles, .Props, .Ancillas, .ModTypes   the types
Game.Rules       .World, .NoSword, .Bosses, .Enemies
Game.Story       the story's rules, steps, starting points, ending; .World, .Credits, .Progress
Game.Texts       the text box's messages, the mods' texts; .Engine, .All
Game.Graphics    every graphic; .Link, .Buttons, .SpritePalettes, .SpriteSets
Game.Ui          .Screens, .Hud, .Notifications, .Debug
Game.Effects     the game's own bombs, arrows and effects for a mod
Game.Sound, Game.Events, Game.Controls, Game.Camera, Game.Cutscenes, Game.Shops, Game.Data, Game.Memory, Game.Net
Game.Time        the world's time (GameTime, World/Time.cs): Minutes (settable), Day, Hour, Season (HeldSeason), DayOfSeason,
                 Year, MoonPhase, Sunrise / Sunset, Darkness, IsNight, Twilight, MinutesPerFrame, SetHour; .Lights the
                 night's lights (Darkness %, Radius, LampRadius, Warmth) any mod may change - ModApi 7.1
Game.Weather     the world's weather (GameWeather): Kind (settable), Here (where Link is), IsRaining, SnowCover - ModApi 7.1
```
Game.Time and Game.Weather hold the state; the mod that makes time and weather pass (mods/LivingWorld) drives them each
frame, every other mod reads them (Extended+'s monsters, quests, spoils). Without it: 8:00 of a spring day, clear.
ModWorld.IsOutdoors: a mod's world under the open sky gets the night and the weather. Graphics.Grade.Fade (kept by
Reset): a scene's fade over whatever grade the hour gives.

### Tools: the debug mode, the inspector, the mod template, the dev panel - ModApi 4.7

- **The debug mode** turns the mod makers' tools on; nothing of them works without it. On when the game is started
  with `--debug` (a mod's Play in Visual Studio does) or turned on in the options' SYSTEM tab ("Debug mode": asked
  first, with what it is for and its keys; saved in settings.json `System.DebugMode`). `Game.Ui.Inspector.IsAvailable` says so.
  Its tools are made for a window of 1280 x 720 (720p) at least: in a smaller window the option offers to make it
  1280 x 720 (else it stays off); on a smaller screen it cannot be turned on.
- **The inspector** (`Triforge.Api.Inspector`, src/Triforge.Api/Tools): Ctrl+I opens and closes it. A panel on the
  window's right, the game fitted beside it, paused (a sign in its corner) or running: Run / Pause (F5), Step (F10:
  one game frame), Hitboxes (Ctrl+H), Close (Esc). Mouse and keyboard (and a controller: L R tabs, the pad, A the
  first action, B close, Start run, Select step): tabs clicked or Tab / Shift+Tab; a search typed at any time (the
  system's layout, accents too; Backspace, Esc clears it); the list (click, wheel, Up Down Page Home End); the chosen
  line's details (wheel to scroll) and its actions (buttons; Enter the first). An actor is chosen by a click on it in
  the game too (the one under the mouse framed). Tabs: Actors (Link, then every sprite and ancilla: place, speed, body,
  slot, state, health, timers, type, behavior, look, the mods' data; Kill, Hurt, Remove, Link goes there, Bring it to
  Link; Link: Heal, Hurt), Link (health, magic, rupees, bombs, arrows with their actions; pendants and crystals; every
  item: Level +1 / -1, Take; bottles), Place (the room or area: module, layout, contents, Link's tile; the dungeon:
  keys +1 / -1, big key, map, compass; the sprites, chests and entrances), Texts (every text, now and original; Show
  in the game), Graphics (each sheet's picture, palettes), Data (the mods' JSON files, their problems; apply them
  again), Network (the sessions, the players, their pings). `Game.Ui.Inspector.Open("Texts")`, `Toggle()`, `Tabs`, `Running`.
- **The debug overlay** (`Game.Ui.Debug`, `DebugOverlay`): F3 shows or hides it (released alone; Shift / Ctrl+F3 stay the
  state slot's), F3+B the hitboxes (by kind: Link green, enemies red, people teal, pickups gold, ancillas violet).
  Blocks over the game on a see-through dark ground, as Minecraft's, made 5 times a second so they can be read: on the
  left the engine (pictures and frames a second, memory), Where (the screen in words, the place, the dungeon, the
  camera), Link (position, what he does, health in hearts, what he carries, the tile, the buttons); on the right the
  actors as a table by slot (a line stays put; off screen and hidden ones marked), the mods (the ones not loaded and
  why), the network, then the mods' lines: `Game.Ui.Debug.Add("MyMod", () => $"wave {wave}")`
  (several lines with \n; `Remove("MyMod")`). `IsOn`, `Hitboxes` (only in the debug mode).
- **The mod template** (`tools/ModTemplate`): `bash tools/install-template.sh` (the NuGet package Triforge.Templates, tools/TemplatePack; Triforge's icon in Visual Studio;
  a release has it too: `ModKit\Triforge.Templates.nupkg` in Windows', Linux' and macOS' packages, `dotnet new install` it), then
  `dotnet new triforge-mod -n MyMod [--modAuthor Name]` (or Visual Studio's New project, "Triforge mod"). Opened the
  first time (Visual Studio's design-time build, or a build), it asks in a window where Triforge is installed and
  copies the strict minimum to run it into the project's `.triforge\Game` (`Triforge.Setup.ps1`: the program, its
  libraries, Branding, Content, DevPanel, Windows' runtimes; no save, settings or mod; the game's data into its
  `Assets`: the installed game's own, else what its launcher made from the player's ROM, `LauncherData\roms` - the
  chosen profile's, else the last original game added; with none the build warns and Play says what is missing;
  the folder kept in `.triforge\engine.txt`, copied again when the installed game is newer; on Linux and macOS
  `Triforge.Setup.sh` does the same, asking in the terminal: a folder, `Triforge.app`, a Flatpak's or an `.AppImage`,
  `dotnet build -t:TriforgeUpdateGame` asks again; `-p:TriforgeGame=FOLDER` answers without asking). A class
  library against that copy's libraries (not copied: the game has them), built into `.triforge\Mods\<project>\` beside the solution
  (beside the project with none) with its `Data` and `Content`. Each build writes `Properties\launchSettings.json`:
  **Play (F5) in Visual Studio** starts `Triforge.exe --debug --panel --mods <that folder> --build <the solution>
  --build-config <configuration>` under the debugger (breakpoints in the mod stop the game): the game builds every
  project of the solution first, then loads only those mods - one mod alone, or every mod of the solution.
  `dotnet run` does the same. The game's own arguments: `--mods FOLDER` (the mods from there only), `--build PATH`
  (a solution or a project built before the mods load, its output on the loading screen and in the log; the game
  passes its own folder as `-p:TriforgeGame=`), `--build-config NAME`, `--debug`, `--panel` (Windows).
- **The dev panel** (`--panel`; src/Triforge.DevPanel, `DevPanel\` beside the game): a window in Triforge's colors
  beside the game. While the game starts: its steps (game started, mods built, copied, loaded, running) with the
  build's lines live; a mod failing stops the game on its loading screen - the panel says so, with Continue anyway,
  the error, the game's window. Then the log, live: the mods' log, the build's, the engine's (hidden by default), the
  panel's; searched (text or regular expression, case, only the lines found or all with the found marked), filtered by
  level and by source (right click: that source only), an error's stack opened under it, Next error (F8), a build
  error's file opened by a double click, copied, saved. The toolbar drives the game: Rebuild (F5: the game closes, the
  mods are built again, it starts again), Restart (Ctrl+R), Stop, Pause (F9), Turbo (F10), Reset, Inspector (Ctrl+I),
  Screenshot (F12, in `.triforge\Screenshots`), Reload data, Save / Load state in a slot, the game's window, the folders.
  Beside: the mods (each with its errors and warnings; a click shows only its lines) and the game now (place, Link,
  health, rupees, frame, pictures per second, the screen open). A game the panel restarted has no debugger (Play again
  in Visual Studio for one); the panel shows which.
- **The generated reference**: `docs/api/` (above); the libraries' XML comments ship beside them, so Visual Studio
  shows them on a mod's code too.

## The game's RAM (Game.Memory)

`Memory` reads and writes the game's own RAM: what is written is what the game reads on its next frame.
- By the C's names (variables.h): scalars `Game.Memory.link_x_coord` (byte / ushort, get / set), the C's array accessors
  `Game.Memory.Get_sprite_state(k)` / `Game.Memory.Set_sprite_state(k, v)`, arrays by slot `Game.Memory.sprite_x_lo[k]`
  (`MemoryArray<T>`), constants `Game.Memory.dung_bg2_attr_table_offset`, bounds `Game.Memory.room_bounds_x` (`MemoryBounds`
  a0 b0 a1 b1, read only).
- By address: `Game.Memory.Byte(a)`, `SetByte(a, v)`, `Word(a)`, `SetWord(a, v)` (a = the WRAM address less 0x7E0000);
  the whole `Game.Memory.g_ram` (0x20000 bytes) and `Game.Memory.sram` (0x2000).
- Generated from the port's Ram by `tools/scripts/gen_memory_api.py`: run it after adding a variable to
  Variables*.cs.

## The room Link is in, for checks (Game.World.Rooms)

`DoorSlotCount`, `DoorTwin(slot)`, `DoorSlotAt(position, attribute)` (the room's door slots); `TestArrive(room, x,
y, facing)` (Link put at an arrival, as by a portal); `FrameReport(room)` (bounds, arrival quadrant, portals in one
line, null when none); `OpenShutters()` (the room's shutters go up, the game's own way). Also
`Game.Graphics.HudVScroll` (BG3's vertical scroll) and `Game.Data.Assets.DungeonFloorLayout(palace)`.

## Drawing a mod's pictures on HD screens (Screens/ModPainting.cs)

Extensions of `UiPainter`: `p.Image(ModImage, frame, dest, flipX)` and `p.PadHints(x, y, (buttons, text)...)`.

## The player and the world (Game.Link, Game.Items, Game.World)

```csharp
// Link is ONE object, Game.Link (a PlayerCharacter; events: Game.Events.Player.*).
Game.Link { int X, Y, Z (world pixels; body top left); int Floor; Facing Facing;
                      int ScreenX, ScreenY; (int X, int Y) ScreenCenter;   // on the game's 256-wide view
                      (int X, int Y) PictureCenter;   // where the picture shows him (wide camera included): for HD screens
                      bool IsIndoors; WorldKind WorldKind (LightWorld DarkWorld ModWorld); ModWorld ModWorld;
                      string WorldName; int Area (-1 indoors), Room (-1 outdoors), Dungeon (-1 outside);
                      bool IsPlaying; bool CanOpenMenu;   // Start would open the item menu now (the game's checks)
                      int Health, MaxHealth (eighths); int Magic; int MagicUse; int Rupees, Bombs, Arrows; int Keys;
                      int HeartPieces; void Heal(int eighths);
                      // 3.3: hearts a mod lends (an amulet worn...): added full, taken back with 0, NEVER written
                      // into the game's save (out of it while the game writes the file), several mods add up,
                      // kept with save states; the heart limit is lifted to make room (20 + the most lent, the
                      // HUD's extra rows). Lend them again when a file starts. mods/ExtendedPlus: the Titan Amulet
                      void SetBonusHealth(ModContext ctx, string name, int eighths); int BonusHealthOf(ctx, name);
                      int BonusHealth /*all lent*/;
                      // 3.3: an armory - wear a lesser sword / shield / armor than the best owned: the game plays
                      // with it (look, damage, beams, blocking), the story's checks (GearStory: Agahnim's barrier,
                      // tablets, webs, smiths, words, shops, music) and the save keep the best owned; a better
                      // piece given by the game is worn at once (Game.Events.Player.GearChanged). Level(e) = worn.
                      bool Wear(Equipment e, int level);   // the best owned: Game.Items[e].OwnedLevel
                      LinkLimits Limits;   // his counters past the game's limits (below)
                      bool Receive(ReceiptId item);   // held up with its text as from a chest; false while
                      int DashCharge; int SpinCharge; int StunFrames; bool IsCapeOn;   // 3.3: the Pegasus dash charge (frames left,
                                                // 29 as it starts), the spin attack charge (ready at 48), the stun after a blow, the magic cape on
                                                // he is not free (IsPlaying): call again later
                      bool ReceivePicture(ModImage image, int frame = 0);   // 3.3: a mod's 16 x 16 picture held up
                                                // as a chest's item with the item fanfare, nothing of the game's given
                                                // (receipt 0x42 without its refill, no game item event); a text shown
                                                // then (Game.Texts.Show) comes once he puts it down; false: not free now
                      // his items: Game.Items (the sword worn: Game.Items[Equipment.Sword].Level); the story's step: Game.Story.Progress
                      void ForceNotBunny();   // no longer a bunny, at once
                      // drawing Link yourself: IsHidden = true (the game no longer draws him), then from
                      // Game.Events.Frame.Ended draw at (X, Y - Z) a picture chosen from: int AnimationStep;
                      // bool IsWalking; LinkState State; int SwordFrames; bool IsCarrying; bool IsBunny;
                      // int ItemInUse; int Blinking
                      bool IsHidden; }
// The game's own bombs, arrows and effects (fuse, blast, sound, damage - Link's too -, cracked walls; Link can carry
// and throw a bomb), each the Ancilla started (null: no slot free; Game.Link.Limits.MaxAncillas for more at once):
// its Exists while it lasts, X / Y / Z where it is (a bomb's: the blast's middle). The effects are for show.
Game.Effects { Ancilla PlaceBomb();   // one set down in front of Link as the bomb item does, none of his taken
               void SetBombLook(Ancilla bomb, ModImage image, int frame = 0, bool hideBlast = false);
                      // drawn as the mod's 16 x 16 picture (flashing, shadow); hideBlast: its explosion
                      // not drawn (still hurts, opens walls), for the mod's own effects there
               bool IsExploding(Ancilla bomb);   // the frames its blast hurts
               Ancilla ShootArrow();             // the game's arrows shot from the bow, none of Link's used
               Ancilla BigBlast(int x, int y);   // the super bomb's nine explosions and sound
               Ancilla IceShatter(int x, int y); // the ice rod's shot breaking into shards
               Ancilla IceSparkle(int x, int y, int xVel, int yVel); }
Game.World.Secrets { List<(int X, int Y)> BombableWalls(); }  // 3.3: unopened breakable walls (rooms) and bombable cave mouths (overworld), read only
// The mods' items in the game's own item menu (without a ring mod): pages of 20 after the game's, turned with L / R
// (unless ItemSwitchLR binds items there) or by moving past either end; marks under the box show the pages.

// The game's items as objects (an Item per Y item and piece of equipment), the 4 bottles, the Y item, the pendants and
// crystals, and the HUD's own pictures (16 x 16, its tiles and colors as they are now).
Game.Items { Item this[ItemId]; Item this[Equipment]; Item this["name"]; IReadOnlyList<Item> YItems;
             IReadOnlyList<Bottle> Bottles; Item Equipped; Bottle EquippedBottle;
             IReadOnlyList<DungeonPrize> Pendants /*1-3*/, Crystals /*1-7*/;   // Has, Give(), Take(), Name, Icon
             ModItemRegistry Mods; ItemFunctions Functions; ItemLooks Looks; Inventory Inventory;
             ModImage RupeeIcon /*8 x 8*/, BombIcon /*16 x 8*/, ArrowIcon /*16 x 8, silver with the silver bow*/,
             KeyIcon /*8 x 8*/, HeartPieceIcon /*16 x 16*/; ModImage DigitIcon(int digit);
             ModImage RupeePicture(SpriteId type = GreenRupee); ModImage ReceiptIcon(ReceiptId item); }
Item { string Name; int Level { get; set; } /*equipment: worn*/; int MaxLevel; int OwnedLevel /*the best owned*/; bool Has;
       void Give(int level = -1); void Take(); ModImage Icon; ModImage IconAt(int level, bool fromGameData = false);
       bool Equip(); bool IsEquipment; ItemId YItem; Equipment Equipment; }
Bottle { int Number /*1-4*/; BottleContent Content { get; set; }; string Name; ModImage Icon; bool Equip(); }
enum ItemId { None, Bow, Boomerang, Hookshot, Bombs, Mushroom, FireRod, IceRod, Bombos, Ether, Quake, Lamp, Hammer,
              Flute, BugNet, Book, Bottle, CaneOfSomaria, CaneOfByrna, Cape, Mirror }   // the menu's order (1-20)
enum Equipment { Sword, Shield, Armor, Gloves, Boots, Flippers, MoonPearl }
enum BottleContent { None, Mushroom, Empty, RedPotion, GreenPotion, BluePotion, Fairy, Bee, GoodBee }
enum ReceiptId { FightersSwordAndShield = 0x00, ..., SmallKey = 0x24, BigKey = 0x32, Map = 0x33, ..., PegasusBoots = 0x4B }
Game.World { GameModule Module; bool IsPlaying; bool IsIndoors; bool IsDarkWorld; int Area (-1 indoors);
             int Room (-1 outdoors); AreaId? Area (null indoors); AreaId OverworldArea; WorldKind Kind; string Name; ModWorld ModWorld;
             Dungeon CurrentDungeon; int Floor /*0 = 1F, -1 = B1*/; IPlace Here; int FrameCounter (0-255);
             (int X, int Y, int Width, int Height) View;   // the world on screen now, wide sides included
             bool IsOnScreen(int x, int y, int w, int h);  // a world rectangle shows, even in part
             void EnterEntrance(EntranceId entrance); }   // as if Link stepped into its door (outdoors); from a room too
                                                // (the room loads at once, best behind a fade)
Game.Sound { void PlayEffect(SoundEffect effect); void PlayAmbient(AmbientSound ambient); void PlayMusic(MusicTrack track);
             void PlayMusicAfter(MusicTrack track);   // 14.45: once the one heard has ended (a fanfare), also under a page that keeps the sound
             void FadeOutMusic(); void LowerMusic(); void RaiseMusic(); MusicTrack LastMusic; MusicTrack QueuedMusic;
             Func<MusicTrack, MusicTrack> OverworldMusic;   // the music command for the overworld Link arrives in (one mod's answer)
             // a mod's music: .ogg .mp3 .wav (any rate) or MSU-1 .pcm, looping; the game's music pauses
             bool PlayMusicFile(ModContext ctx, string file, double? loopSeconds = null); void StopMusic(); }
// ModApi 2.1: the game's music and sound effects replaced by a mod's files
Game.Sound { bool ReplaceMusic(ModContext, MusicTrack track, string file, double? loopSeconds = null); void ResetMusic(MusicTrack);
                      bool ReplaceEffect(ModContext, SoundEffect effect, string file);
                      void ResetEffect(SoundEffect effect); bool PlayEffectFile(ModContext, string file, float pan = 0);
                      // music packs (MSU-1 / MSU Deluxe, as the randomizer community's), any of MusicPackFormats
                      // (.pcm .opuz .flac .ogg .opus .wav .mp3), streamed by a player like the game's MSU one: loop
                      // points (.pcm header, .opuz ranges, LOOPSTART tags, a .wav's smpl), fades F1-F3, fanfares
                      // once, the overworld's track resumed, Deluxe per-area / per-dungeon tracks 35+, resampled
                      // to the output; a track with no file keeps the game's music; null: no pack
                      void UseMusicPack(Func<int, string> trackFile); string MusicPackFilePlaying;
                      IReadOnlyList<string> MusicPackFormats;
                      bool PreviewMusic(string file); void StopPreview();   // hear a file in a menu (game paused)
                      // ModApi 2.4: how the pack changes tracks (fanfares always come in at once); with a fade
                      // the game's fade out (0xF1) of a change of place is held 2.5 s: the next track takes over
                      void SetMusicPackTransition(MusicTransition, double seconds /*0.05-10*/); }
enum MusicTransition { Cut /*the game's way*/, Crossfade, FadeOutIn /*seconds: both halves*/, FadeIn }
                      // engine side: Music/MusicSource.cs (decoders, FLAC our own), ZeldaGame/Audio_MusicPack.cs;
                      // tools/DecodeCheck checks the decoders numerically (decode to .wav, opuz encoder)
                      // tracks: music_control's values, numbered as the MSU-1 packs (their track lists name the
                      // rest): 1 Title, 2 Hyrule Field, 3 Rain, 4 Bunny, 5 Lost Woods, 6 Prologue, 7 Kakariko,
                      // 8 Mirror warp, 9 Dark World, 10 Master Sword, 11 File select, 12 Soldiers, 16 Hyrule Castle,
                      // 17 Light World dungeons, 19 Victory, 20 Sanctuary, 21 Boss, 22 Dark World dungeons,
                      // 33 Ending, 34 Credits (check by ear: Game.Sound.PlayMusic(track) plays one; FadeOutMusic, LowerMusic, RaiseMusic)
                      // effects: the values the game puts in sound_effect_1 / sound_effect_2 (Game.Sound.PlayEffect(effect,
                      // channel 1 or 2)); find one with grep -n "sound_effect_2 = " external/zelda3-reference/src/*.c
Game.Sprites[SpriteId.Octorok].Spawn(x, y)   // a game type: a game slot, else an extra one (null: none free)
Game.Actors.Sprites.Touching(new Box(x, y, w, h)).Where(s => s.IsActive)   // the sprites whose body meets a box
Game.Sprites[id].Behavior = ...             // a game type's AI changed (see Behaviors)
```
`Game.World.IsPlaying`: Link walks around (overworld or room module, submodule 0: no menu, text or transition).
A game type's `Spawn` past the game's 16 slots puts the game sprite in an extra slot (up to 200 with the mods'
sprites), run by the game's own code; extra slots draw into an extended OAM with no count or per-line limit. A
game sprite needs its graphics in the current sprite set (the area's / room header's SpriteGraphics).

## The game file's values (Game.File)

`Game.File[offset]`, `Game.File.Words[offset]` (get / set): the game file played as the game keeps it (WRAM
0x7EF000-0x7EF4FF, written to SRAM when it saves), for what the objects do not cover (Link's counters: `Game.Link`;
his items: `Game.Items`; the story: `Game.Story`; a room's or an area's flags: `Room.Flags`, `Area.Flags`). 0x340-0x35B the items (bow,
boomerang, hookshot, bombs, mushroom / powder, fire rod, ice rod, Bombos, Ether, Quake, lamp, hammer, shovel / flute,
net, book, bottle, Somaria, Byrna, cape, mirror, gloves, boots, flippers, pearl, -, sword, shield, armor), 0x35C-0x35F
bottles, 0x360 rupees, 0x364 / 0x366 / 0x368 compasses / big keys / maps (a bit per dungeon), 0x36B heart pieces,
0x36C health capacity, 0x36F keys, 0x370 / 0x371 bomb / arrow upgrades, 0x374 pendants, 0x37A crystals, 0x37B magic
use (0, 1 half, 2 quarter), 0x280 + area the overworld areas' events, 0x3C5 story (0 start, 1 uncle's sword, 2 Zelda
rescued, 3 Agahnim beaten), 0x3C6 story flags (0x01 the uncle's gift taken, 0x04 Zelda at the sanctuary, 0x10 the
uncle left the house), 0x3C7 map marker, 0x3C8 start places, 0x3CC follower.

`Game.File.HasSave(file)`: game file 1-3 holds a save (what the file select shows), e.g. to draw
something of each file there with `ctx.FileData.GetOf(file, key)` (mods/Randomizer: "RANDO" under a seeded file's
name, `Game.Graphics.DrawHud` while `Game.World.Module == GameModule.FileSelect`). A mod's file data follows the file
select: copied with a copied file, deleted with an erased one (1.7).

## Dungeons' prizes and the medallion entrances (Game.World.Dungeons, Game.World.Entrances)

```csharp
record struct DungeonPrize(PrizeKind Kind /*Pendant, Crystal*/, int Number) { static Pendant(n), Crystal(n); int Bit;
                      bool Has; void Give(); void Take(); string Name; ModImage Icon; }
Dungeon { int Id; string Name; DungeonPrize? Prize { get; set; }; DungeonPrize? OriginalPrize; int Keys; bool HasBigKey, HasMap, HasCompass; bool IsHere; }
Game.World.Dungeons { Dungeon this[int 0-13]; IReadOnlyList<Dungeon> WithPrize; void ResetPrizes();
                      bool UseUniversalKeys; int UniversalKeyCount;
                      IReadOnlyList<ModDungeon> Mods; ModDungeon CurrentMod; }
Game.World.Entrances { Entrance this[int]; Medallion MiseryMire, TurtleRock /*Bombos, Ether, Quake*/; void ResetMedallions(); }
```
Pendants: 1 Courage (green), 2 Power (blue), 3 Wisdom (red); crystals 1-7 as the game numbers them (Palace of
Darkness 1 ... Turtle Rock 7). Dungeons: 2 Eastern, 3 Desert, 5 Swamp, 6 Palace of Darkness, 7 Misery Mire, 8 Skull
Woods, 9 Ice, 10 Hera, 11 Thieves' Town, 12 Turtle Rock. Set changes what the boss drops, what counts as the dungeon
done and its bit; a crystal where no maiden waits (light world) takes Link out like a pendant. Both hold for every
game file until Reset (set them again on Game.Events.Game.FileStarted / StateLoaded if they depend on the file).

## A game without a sword (Game.Rules.NoSword) - ModApi 3.10
```
Game.Rules.NoSword.Medallions          // Ether, Bombos, Quake cast with no sword
Game.Rules.NoSword.TabletsWithHammer   // the tablets give their medallion to the Book + the hammer (the game: Master Sword+)
Game.Rules.NoSword.CurtainsOpen        // the curtains the sword slashes (rooms 0x30, 0x49) open from the start
Game.Rules.NoSword.HammerBreaksBarrier // the castle's barrier broken by the hammer, no shock
Game.Rules.NoSword.HammerHurtsGanon    // Ganon 0xD6 hurt by the hammer (class 3: 4); his last form still wants silver arrows
Game.Rules.NoSword.Set(bool)           // all at once; everything off in the original game
```
Already the game's own without a sword: the hammer and the bug net send Agahnim's energy back.

## The main story: rules, starting points, ending (Game.Story) - ModApi 2.10

```csharp
enum StoryRule { MasterSword, GanonsTower, SpawnMenu, DarkWorldRespawn, Equipment, SaveOnDeath, Intro, Rain, MoonPearl }
Game.Story {
    void SetRule(StoryRule r, Func<bool> condition);   // null: the game's answer again
    bool RuleHolds(StoryRule r); bool OriginalRuleHolds(StoryRule r); // the answer now / the game's own
    Func<StoryProgress> WorldStepRule { get; set; } // the step whose world the game shows (null: the story's step)
    StoryProgress WorldStep;              // the step whose world the game shows now
    int StartingPointCount; int AddStartingPoint(EntranceId entrance);   // a starting point made from an entrance: id 7+
    int StartingPoint { get; set; }   // the current file's (which_starting_point, saved with it)
    int? FirstStart { get; set; }     // where a file whose story has not begun starts (null: Link's bed + intro)
    IReadOnlyList<int> SpawnMenu { get; set; }   // three or four points (null: the game's 0, 1, 6)
    string[] SpawnMenuNames;   // four points in SpawnMenu: a taller box of four lines in the text box's look, these names
    void StartAgain();                // Link begins again from his starting point, as after a fall, without one (nothing saved nor counted)
    int? EndingRoom { get; set; }     // the room whose hole ends the game (game: 0; null: none)
    void Reset();                     // rules, spawn menu, first start, ending back to the game's (points stay)
}
```
What the game decides from its story step, a mod may decide otherwise; with nothing set the game is the C's.
Game answers: MasterSword = the 3 pendants; GanonsTower = the 7 crystals; SpawnMenu = step 2+ and not saved at the
old man's cave; DarkWorldRespawn = step 3 (Agahnim beaten); Equipment (sword cooldown / dash spin, shield drawn,
Select menu) and SaveOnDeath = step 1+; Intro (Link tucked into bed on entering a room) = step 0 and the uncle not
gone. A mod's FirstStart turns the intro off unless the mod answers Intro itself. Starting points: 0 house,
1 sanctuary, 2 Zelda's cell, 3 secret passage, 4 behind the mantle, 5 old man's cave, 6 dark world's mountain; a
mod's ones (from `ModEntrances`, ids past 255 too) always place Link at the entrance's spot. The spawn menu's text
(messages 0x184 / 0x185) names its three places: change it with GameText. Conditions run inside the game's frame:
keep them quick, no game changes from them. A mod's own story state goes in its FileData.
Example: `Game.Story.FirstStart = Game.Story.AddStartingPoint(myEntrance); Game.Story.SetRule(StoryRule.Equipment, () => true);`

World content by step (ModApi 2.10): `Game.Story.WorldStep` picks which of the game's worlds shows - sprites, their
graphics, music, rain (StoryRule.Rain's default is WorldStep < 2), signs' rain text, guards' chase music - without
touching the story's step (e.g. `Game.Story.WorldStepRule = () => StoryProgress.ZeldaRescued;`: daytime with soldiers on a file at step 0). Area by area:
```csharp
record struct AreaSprite(int X, int Y, int Type);   // 16-px tile from the area's top left (0-63), game sprite type
Game.Story.World {   // sprite sets 0 steps 0-1, 1 step 2, 2 step 3; areas 0x00-0x8F
    IReadOnlyList<AreaSprite> Sprites(int set, AreaId area); void SetSprites(int set, AreaId area, IEnumerable<AreaSprite> s);
    MusicTrack Music(int set, AreaId area); void SetMusic(int set, AreaId area, MusicTrack track);   // music sets 0-3 (light world)
    (int Graphics, int Palette) SpriteGraphics(int set, AreaId area); void SetSpriteGraphics(int set, AreaId area, int g, int p);
}
```
Story events and characters (ModApi 2.10):
```csharp
enum StoryEvent { UncleLeftHouse, UncleGaveSword, ZeldaFreed, ZeldaAtSanctuary, PriestDying, MantlePushed,
    OldManFollows, OldManHome, AgahnimBeaten, MasterSwordDrawn, PyramidOpened, PendantGot, CrystalGot, MaidenSpoke,
    PriestSentLink, TroughBoySpoke, SahasrahlaSpoke, HoboGaveBottle, BottleVendorSold, FluteKidDone,
    LocksmithRewarded, SmithyPartnerHome, SmithyTookSword, SmithyGaveSword }
enum StoryNpc { Uncle, Priest, Zelda, OldMan, Sage }
Game.Events.Story.Happened   // StoryEventArgs(StoryEvent Event, bool GameWrote), after the frame
Game.Story.TakeOver(StoryEvent e, bool byMod = true);   // the game no longer writes that event's story state
Game.Story.HideNpc(StoryNpc npc); Game.Story.ShowNpc(npc); bool IsNpcHidden(npc);   // the character no longer appears / back
```
Each event's story state (what TakeOver keeps the game from writing): UncleLeftHouse the uncle-gone flag (0x3C6
0x10: no more intro); UncleGaveSword step 1, flag 0x01, starting point 3; ZeldaFreed point 2; ZeldaAtSanctuary step 2,
point 1; PriestDying flag 0x02; MantlePushed point 4; OldManFollows point 5; OldManHome point 1; AgahnimBeaten step 3
+ area 2's event 0x20; MasterSwordDrawn map icon 5; PyramidOpened area 0x1B's event 0x20 + map icon 6. The rest
(items, follower, cutscene, warp) happens as in the game. Taken away characters: their room / area loads without
them (prep); give the role to a mod sprite, or a behavior to the game's type. More events: PendantGot map icon 4 with the three
(the pendant itself is an item: Game.Events.Player.ItemGiving); CrystalGot the crystal's bit (taken over: Link does not get it);
MaidenSpoke map icons 7 / 8; PriestSentLink icon 1; TroughBoySpoke icon 2; SahasrahlaSpoke icon 3; side quests
(0x3C9 bits): HoboGaveBottle 0x01, BottleVendorSold 0x02, FluteKidDone 0x08, LocksmithRewarded 0x10,
SmithyPartnerHome 0x20, SmithyTookSword 0x80 set, SmithyGaveSword 0x80 cleared.
StoryRule.MoonPearl: Link keeps his form in the dark world (game: the moon pearl); true = no bunny ever.
`Game.Story.FortuneTeller = gameMsg => myMsg ?? null` replaces the fortune teller's readings (game message or GameText id).

The intro, the file select and the ending (ModApi 2.10):
```csharp
Game.Story.FileChapter = file => "CHAPTER 2";        // a line under each game file's name (file 1-3; null / "": none)
Game.Story.Ending = () => new MyEndingScreen();       // a ModHdScreen in place of the Triforce room and the credits;
                                                 // closing it goes back to the title
Game.Story.EndGame();                                 // ends the game now (the game's ending, or Game.Story.Ending)
```
The game's credits piece by piece (Game.Story.Credits, ModApi 2.10):
```csharp
enum CreditsStyle { Small1, Small2, Small3, Big }   // three colors of small letters; big letters on two lines
Game.Story.Credits {   // Scenes 16, StaffLines 394 (the Japanese versions' 392), LineWidth 32
    void SkipScene(CreditsScene scene); void ShowScene(CreditsScene scene); bool IsSceneSkipped(CreditsScene scene);
    void SetCaption(CreditsScene scene, string title, string name = null);   // small line + big name, centered
    void SetStaffLine(int line, string text, CreditsStyle style = Small1);   // Big takes line and line + 1
    void ClearStaffRoll(); void Reset();   // Reset: every scene shown again
}
```
Scenes: 0 king's return, 1 loyal sage, 2 Sahasrahla, 3 desert vultures, 4 bully, 5 uncle, 6 Zora, 7 witch,
8 lumberjacks, 9 flute boy, 10 Venus, 11 smiths, 12 bug-catching kid, 13 old man, 14 forest thief, 15 Master Sword.
Letters: A-Z, space; Small2 also ' - ,; Small3 also .; Big also 0-9 '. The roll's last page shows the deaths per
dungeon on lines 328, 332 ... 392. The scenes' places and sprites are the game's (skip them, or Game.Story.Ending).

A new intro: `Game.Story.SetRule(StoryRule.Intro, () => false)` (no bed, house lit), `Game.Story.HideNpc(StoryNpc.Uncle)`,
`Game.Story.SetRule(StoryRule.Rain, () => false)` or WorldStep, then a Cutscene / GameText on Game.Events.Game.FileStarted
(FileData.IsNewFile). Game.Story.Reset() puts all of it back to the game's. A new adventure in the game's house:
`Game.Story.HideNpc(StoryNpc.Uncle); Game.Story.SetRule(StoryRule.Intro, () => false);` (lit house, Link standing).

Music sets: 0 steps 0-1 before the Master Sword, 1 step 2 before it, 2 steps 0-2 with it, 3 step 3; the dark world's
and special areas' music and sprite graphics are one for every set. Read when an area loads: set them in Load.

## Scenario files: a story written as data (Scenario.cs) - ModApi 2.10

`public override void Load(ModContext ctx) => Scenario.Load(ctx);` reads Content/scenario.json (or a path) and sets
everything above from it; the returned Scenario gives `Flag/Counter/SetFlag/AddCounter/SetCounter`, `StateOf(file)`
and `Check(condition)` to go on in C#. JSON with // comments; numbers as 44 or "0x2C"; every key optional.
```
state       { "name": false | true | N }        flags / counters of a new file (saved with each file: FileData)
start       { "entrance": N } | { "startingPoint": N }   a new file's first start (no intro)
rules       { "<StoryRule>": condition }          e.g. "MasterSword": "flag:pendant", "Rain": false
worldStep   N | [ { "if": condition, "step": N } ... ]   the first that holds (else the story's step)
removeNpcs  [ "<StoryNpc>" ... ]    takeOver [ "<StoryEvent>" ... ]    spawnMenu [a, b, c]
endingRoom  N | null
areas       [ { "area": N, "set": N | [..] | "all", "sprites": [[x, y, type] ...], "music": N,
                "graphics": N, "palette": N } ]
fileChapter [ { "if": condition, "text": "..." } ]   the first that holds, from that file's saved state
fortune     [ { "if": condition, "text": "..." } ]   the fortune teller's reading
credits     { "skip": [scenes], "captions": [ { "scene", "title", "name" } ], "clearStaff": true,
              "staff": [ { "line", "text", "style": "Small1|Small2|Small3|Big" } ] }
triggers    [ { "when": W, "if": condition, "once": true, "do": [ actions ] } ]
```
when: fileStarted, areaEntered:N, roomEntered:N, itemReceived:N, spriteKilled:TYPE, story:<StoryEvent>.
Same-frame order: itemReceived before story:..., then the triggers in file order.
actions: { "setFlag": n } { "clearFlag": n } { "addCounter": n, "by": N } { "setCounter": n, "value": N }
{ "give": item } { "text": "..." } (both wait until Link is free, one at a time, in order) { "startingPoint": N }
{ "warp": { "area", "x", "y" } } { "music": N } { "sound": N } { "endGame": true } { "log": "..." }.
conditions: true, false, "flag:NAME", "counter:NAME>=N", "pendants>=N", "crystals>=N", "step>=N",
"worldstep==N", "sword>=N" (ops >= <= == != > <), a leading ! negates, a list = all of them. On the file select
only flags and counters mean anything (the other values are the current file's). Each fired trigger is logged.
What data cannot say (new sprites, rooms, worlds, screens) stays C#, in the same mod.

## Sky and color grade (Game.Graphics.Sky, Game.Graphics.Grade) - for the time and weather mods

```csharp
enum Precipitation { None, Rain, Snow }
Game.Graphics.Sky {   // a Sky
    float? CloudCover;            // 0 clear .. 0.9 cloudy .. 1 overcast, no gap (HD cloud shadows, clouds in the HD water); null: engine's
                                  // 0.95+: no sun - the Lost Woods' sunlit canopy (overlay 0x9E, its patches of sun) not drawn
    float Wind;                   // 1 the engine's: clouds' drift and the slant of rain / snow (0 calm .. 4)
    void SetFall(Precipitation what, float amount /*0..1*/); Precipitation Fall; float Amount;
    void Flash(float strength = 1);   // lightning over the picture, fades in ~0.5 s
    bool HideGameRain;            // 3.5: the story's rainy night not drawn (its overlay = drops, dark, flashes: the color
                                  // math outdoors), the mod draws its own; drawing only, the game's sounds kept, Mire's rain kept
    bool HideMist;                // 14.12: the HD atmosphere's mist in the Lost Woods not drawn (the game's own fog there stays)
    float FlashScale;             // 14.12: 1, or 3/14 with the player's Dim flashes: multiply a flashing light of the mod's own by it
    float FlashLevel;             // 14.12: what is left of the last Flash, 0 .. 1.5
    void Reset();
}
Game.World.Map {   // 14.12: the world map on the picture being drawn (docs/wiki/Shaders.md#over-the-world-map for a shader over it)
    MapStyle Style;               // the player's: Original, OriginalHd, RealWorld, Parchment
    Vector2? PlaceAt(UiPainter painter, Vector2 at);   // the world's point under a point of the window, on all four (PointOn the other way round)
    float SkyPresence;            // Real world: 0..1 as its sky comes, before the marks do (Presence)
    MapLook Look { float Clouds; bool AreaWeather; }   // 0: not one cloud; false: no fog over the woods, no rain over the swamp
}
Game.Sound.AreEffectsOn;          // 14.12: the player has the sound effects on
Game.Graphics.Grade {   // a ScreenGrade: over the game's picture, never the HUD / text boxes
    float Red, Green, Blue;       // multiply (1)
    float Saturation;             // 1; 0 grey .. 2
    float Darkness;               // the night 0..1 (a dim moonlit blue), with a light around Link:
    float LightRadius, LightWarmth;   // game pixels (0 none), 0..1 warm
    float Fog; float FogRed, FogGreen, FogBlue;   // fog banks drifting with the wind
    float Autumn;                 // greens toward yellows / reds (scenery only, never the characters)
    float Snow;                   // greens and earth whitened (scenery only)
    void Reset();
}
```
Both are drawn by the engine in one HD pass (the Grade technique of Screen.fx, after the HD effects, before the
screen filters), whether or not the player has the HD effects on; the rain / snow are independent of the game's
rain (StoryRule.Rain) and its night look. Set them every frame or when they change: they stay until changed.
Also for it: `Game.World.Tiles.BehaviorAt(x, y)` (what the 8-px tile at a world pixel of the place Link is in does, the
game's or a mod's; null outside the loaded area) and `Game.Sound.PlayAmbient(n)` (the ambient loop: 1 rain, 3 rain
indoors, 5 none, 7 wind; the game sets its own again on each change of place).

### Lights in the world (Game.World.Lights) - ModApi 3.3
They light the night (`Game.Graphics.Grade.Darkness` > 0) around them as Link's light does around him; by day they show
nothing. A light belongs to a place (the game's Light / Dark World, a mod's world, a room); world pixels as Link's.
```csharp
Game.World.Lights {
    const int MaxShown = 15;      // at once besides Link's, the nearest to the view's middle
    WorldLight Outdoors(int x, int y, float radius, LightColor? color = null, float flicker = 0, bool darkWorld = false);
    WorldLight InWorld(ModWorld world, int x, int y, float radius, LightColor? color = null, float flicker = 0);
    WorldLight InRoom(RoomId room, int x, int y, float radius, LightColor? color = null, float flicker = 0);
    WorldLight Here(int x, int y, float radius, ...);   // where Link is now
    void Glow(int x, int y, float radius, LightColor? color = null, float flicker = 0, float strength = 1);  // this frame only (things that move: call each frame)
    IReadOnlyList<WorldLight> All; void Clear();
    bool GameFires;   // true: the game's fires light the night too (fire rod shot, lamp flame, bombs, explosions, Bombos, enemies' fireballs / fire bars / fire snakes)
}
class WorldLight { int X, Y; float Radius; float Strength /*0..1*/; float Flicker /*0..1*/; LightColor Color; bool On; void Remove(); }
record struct LightColor(float Red, float Green, float Blue) {   // the lit colors multiplied
    White, Lantern (default), Candle, Fire, Moon, Magic, Crystal
}
```
E.g. Extended+'s quest board: `Game.World.Lights.Outdoors(X + 60, Y + 24, 44, LightColor.Lantern, flicker: 0.4f)` at load,
`.On = Clock.IsNight` each frame. Where lights meet their light adds up and their colors mix (Screen.fx Grade).

## The game's own graphics (Game.Graphics) - ModApi 3.1

```csharp
Game.Graphics {
    IReadOnlyList<GraphicsSheet> SpriteSheets, BackgroundSheets;   // sheet.Indexes, .Picture(colors8), .ReplaceRaw...
    PaletteRegistry Palettes;   // Palettes[PaletteId.MainSprites]: its colors, .SpriteRow(first) (a sprite row as Picture takes it)
    // a game color as RGBA: Colors.FromSnes(bgr555)
}
ModImage: uint[] GetPixels(); ModImage Crop(x, y, w, h, flipX); static Compose(w, h, params pieces);
          static Strip(params ModImage[] frames); Recolor(Func<uint, uint>); Half();
DamageArgs (Game.Events.Sprites.Damaging): int Class (the game's damage class, -1 unknown), bool BySword, ByHammer, By(Weapon)
```
Read at run time from the player's game data: a mod ships only which sheet / tile / palette (numbers), never the
pictures. Find a monster's tiles with the Probe: PROBE=capture:TT PCAPROOM=RRR (or PCAPAREA=AA:X:Y) writes each frame
the game draws as (sheet, tile, size, place, flips, palette asset@color; PCAPROOM also works from a started game file:
with PSCRIPT="20-135:32" Link walks out and is taken in, the room as never visited; PCAPDBG=1 logs the sprite's oam flags,
subsets and every palette row's asset) - tools/scripts/capture_to_frames.py turns
it into C# tables (mods/ExtendedPlus/MonsterFrames.cs). Sheets 0-11 are stored plain, the others compressed; the
common sprites' tiles (chars 0x40-0xFF) are sheets misc / 6 / 7.

## Safe zones (Game.World.SafeZones) - ModApi 3.2
Places where no fight should start (the game has no such flag): mods' monsters must not spawn there. Safe by
default: the game's village Kakariko (area 0x18), a mod may remove it; the Dark World's Village of Outcasts is not.
```
Game.World.SafeZones.AddArea(AreaId area) / RemoveArea / IsAreaSafe   // a whole area (a big one by its top left index)
Game.World.SafeZones.AddRoom(RoomId room) / RemoveRoom / IsRoomSafe   // a building, a cave, a mod's room
Game.World.SafeZones.AddRect(AreaId area, int x, int y, int w, int h) / RemoveRects(area)   // part of an area, world pixels
Game.World.SafeZones.IsSafeAt(int x, int y)   // a world point of Link's area / room: before spawning a monster there
Game.World.IsSafe                       // Link is in a safe zone now
Game.World.SafeZones.Areas / Rooms / Rects    // what is safe
```

## Sprites (Sprite, Game.Actors)

8.8: every number and flag the game keeps for a sprite is a property of its object, by what it does (decoded from
the C's sprite_* tables; set at once in its slot, its own behavior may set some again): `Subtype`, `State` (settable),
`Home` (its room / area), `PlacementIndex`; `SubpixelX/Y/Z`, `RecoilX/Y`, `RecoilTimer`, `WallsHit` (`WallSides`),
`IsOffScreen`, `HeadDirection`; `Timer3`, `Timer4`, `Timer5`, `AnimationClock`, `Subtype2` (settable), `VarA/B/C/E/G`
(its behavior's own numbers); hurt: `HitFlash`, `PendingDamage`, `StunTimer`, `IsFrozen`, `Invincible`, `SwordClinks`,
`DeflectsArrows`, `IgnoresProjectiles`, `ImmuneToPowder`, `RecoilsWithoutDamage`, `KnockbackIgnoresWalls`,
`OtherHurtSound`, `ContactDamage` (class 0-9), `Harmless`, `BlockedByShield`, `BeeTarget`, `HitBoxShape` (0-31);
dying: `DiesLikeBoss`, `RunsWhileDying`, `IsBossPart`, `NeverStaysDead`, `SurvivesBossDeath`, `Drop` (`SpriteDrop`),
`PrizePack`; screen: `AlwaysActive`, `RemovedOffScreen`, `StaysOffScreenVertically`, `RemovedAtEdges`, `NotAnEnemy`;
ground: `FallsInPits`, `Swims`, `IgnoresFloor`, `SimpleWalls`, `SimplifiedTiles`, `OwnLayerWalls`, `WallProbes`;
picture: `HasShadow`, `IsSmall`, `Palette`, `SecondGraphicsPage`, `FlipX`, `FlipY`, `DrawPriority`, `PieceCount`,
`OamFlags` (settable); the raw bytes by their C names: `sprite[SpriteField.Flags3]`.
Size (any actor, 8.8): `actor.Scale = 1.5` (0.25-4, null: its type's `ActorType.Scale`, default 1): the game's picture
(or its look) drawn that much bigger around its feet, its hit box too (Sprite_SetupHitBox, Sprite_SetupHitBox00).
A real game person, enemy or boss with its own behavior: `var s = Game.Npcs[NpcId.Smithy].Spawn(x, y); s.Scale = 2;`
(`Game.Enemies[...]`, `Game.Bosses[...]` the same).

A `Sprite` is one sprite's life (an actor: `Creature`, kinds `Enemy`, `Boss`, `Npc`, `Pickup`, `Prop`, `Hazard`,
`Projectile`): once it is gone or its slot taken by another, `Exists` is false and the new one is another object. Slots
0-15: the game's sprites. Slots 16+: mods' sprites (up to `Game.Actors.MaxModSprites` = 200, grown on demand; they cost
nothing to the original game).

```csharp
abstract class Sprite : Creature
{
    int Slot; bool Exists; bool IsAlive; bool IsActive /*state 9*/; int State; SpriteId GameType; ModSpriteType ModType;
    ActorType Type; ActorKind Kind; string Name;
    int X, Y, Z; int VelocityX, VelocityY, VelocityZ; int Floor; int Health; bool IsHit; Box HitBox;
    int AiState; int Timer /*counts down*/; int Timer2; int Frame; Facing Facing; int OamFlags; int Subtype2;
    int Age /*active frames, mods' sprites*/; T Data<T>() /*per-sprite object, mods' sprites, kept in save states*/;
    void Move(); void MoveZ() /*with gravity, lands*/; void Stop(); bool Step() /*Move, then TouchesWall*/;
    bool TouchesWall(); bool BounceOffWalls();
    void SetVelocityToward(IPlaced target, int speed); int DistanceTo(IPlaced other); Facing FacingToward(IPlaced other);
    void FaceMovement();
    bool CheckContactWithLink();   // the game's contact rules both ways; call every active frame
    void CheckHitByLink();         // only Link's hits on it, its touch harmless (a monster lying down)
    void Hurt(Weapon weapon); void Damage(int amount); void Kill() /*death animation, drop*/; void Remove() /*at once*/;
    void Unload();   // as when it goes far off screen: a sprite placed in the overworld area comes in again as its place nears the view (Game.Events.Sprites.Loading)
    void PlaySound(SoundEffect effect) /*panned to the sprite's side*/; SpriteState State;
    void Draw(ModImage, int frame = 0, bool flipX = false, int offsetX = 0, int offsetY = 0);
    void DrawShadow();
    IBehavior Behavior; ILook Look; PropertyBag Properties; events Damaged, Died, Removed;
}

abstract class ModSpriteType
{
    abstract string Id { get; }            // unique inside the mod; FullId = "ModId.Id"
    virtual ActorKind Kind => ActorKind.Enemy;   // 14.5: Projectile, Pickup, Effect...: its list in Game.Actors (rules unchanged)
    virtual int Health => 4;
    virtual int ContactDamage => 1;        // game damage class: 2 none, 1 half a heart, 3 one, 5 two, 6 four...
    virtual SpriteId RulesFrom => (SpriteId)0x8f;        // game type lending weapon damage table, hit box, drops. Some types keep
                                           // game rules of their own: not a boss (0x88 Mothula etc.: boss death, heart
                                           // container), not 0x13 / 0x26 (front guard), 0x0D (zaps a sword), 0x53 / 0x54 / 0x92 / 0x4A
                                           // (own death). Its death drop becomes the game's sprite (the slot leaves the mod).
    virtual int HitBoxShape => -1;         // game hit box 0-31 instead (2: 16x16, 9: 24x24, 19: 32x28, 13: 48x48)
    virtual bool StaysOffScreen => false;  // true: not removed when far off screen (bosses, people waiting)
    virtual bool Untouchable => false;     // 3.3: true: bombs, arrows, boomerang, hookshot, thrown things go through it
    virtual void OnSpawn(Sprite s) { }
    abstract void Update(Sprite s);        // active and not paused
    virtual void Draw(Sprite s) { }        // every active frame, also while paused (menus/text)
    Sprite Spawn(int x, int y, Action<Sprite> onReady = null);   // one put at a world place (null: no slot free)
    Mod Mod; string FullId;
}
Game.Actors { ActorQuery<Sprite> Sprites, ModSprites; int MaxModSprites; }
Game.ModTypes { ModActorType this[string fullId]; ModActorType Find(string fullId); ModActorType Of(ModSpriteType); }
```
Save states keep mods' sprites: slot bytes, type, `Age` and `Data` (serialized with System.Text.Json, fields
included: keep `Data` classes plain). What the game does for a mod's sprite: timers count down, hit flash/recoil, death animation and drop
(`Kill` or health reaching 0 through `CheckContactWithLink`), falling in holes, removal when Link leaves the
area or room, arrows/boomerang/hookshot collisions. What it does not: its own movement and look (`Update`/`Draw`).

Fighting helpers: `Sprite.Hurt(Weapon)` applies what a game weapon does to that enemy (the game's damage table:
damage, stun, freeze, immune), with flash and recoil; `Sprite.HitBox` (world pixels);
`Game.Actors.Sprites.Touching(new Box(x, y, w, h))` the sprites whose hit box meets a rectangle. `Weapon`: `Boomerang Beam
Arrow Hookshot Bomb SilverArrow Powder FireRod IceRod Ether Bombos Quake` (the game's damage classes).

## The game's people anywhere (Game.Actors) - ModApi 3.3

```csharp
enum PersonId { Sahasrahla, Aginah, SweepingLady, RunningMan, TroughBoy, BottleVendor, YoungLady, OldLady, InnKeeper, Priest, Murahdahla }
enum PersonMove { Still, Wander, WalkTo }
Game.Actors {
    Person Spawn(PersonId kind, int x, int y, Facing facing = Facing.Down);   // where Link is (outdoors or a room)
    IEnumerable<Person> People;
}
Game.Graphics {
    bool PersonHasDirections(PersonId kind);   // the game's four directions, else only a front view
    PersonPicture PersonPicture(PersonId kind, Facing facing = Down, int frame = 0);   // Image, OffsetX, OffsetY: menus, scenes
}
sealed class Person {
    PersonId Kind; Sprite Sprite; bool Exists; int X, Y; Facing Facing; PersonMove Move; bool IsWalking;
    float Speed /*px a frame*/; int WanderRadius; bool LooksAtLink; bool IsSolid /*true*/; bool IsHopping;
    GameEvent Talked;   // A facing him: person.Talked.Subscribe(() => ...)
    void Face(Facing f); void FaceLink(); void Stay(); void Wander(int radius = 48); void WalkTo(int x, int y); void Remove();
}
```
Pictures made from the player's game data with the game's own frame tables (its draw code's: SpriteMain kElder_Dmd,
kRunningMan_Dmd...) and the sheets / palette rows of where the game shows each person (found with PROBE=capture and
PCAPDBG=1), so they look right in any place. Walking: one axis at a time, the game's two-step animation; a wall ends a
walk. Adding a person: his draw table, his oam flags, his place's four sprite sheets, misc sheet, palette rows 0 / 6.
Probe: PNPCS=1 puts them all in rows (front views, then the four directions).

## The game's things by name (RoomObject; the enums of GameNames.cs, generated by tools/gen_game_names.py) - ModApi 3.3

Enums instead of numbers: `SpriteId` (the 243 sprite types: `SpriteId.Poe` = 0x19...),
`RoomObjectId` / `RoomSingleObject` / `RoomSpecialObject` (room objects by family, the id at the end of the name:
`RoomSingleObject.SingleTorchLit20`), `OverworldTile` (a few map16 tiles: Grass, Bush, Path, WoodenFence).
`Game.Sprites[SpriteId.Poe].Spawn(x, y)`, `new RoomObject(RoomObjectId / RoomSingleObject / RoomSpecialObject, x, y)`,
`new RoomSprite(SpriteId, x, y)` (a room's sprite), `Game.World.Overworld.SetTile(area, x, y, OverworldTile)`.

## Items (Game.Items.Mods)

```csharp
abstract class ModItemType
{
    abstract string Id { get; }            // FullId = "ModId.Id"
    abstract string Name { get; }          // menu box: A-Z and spaces, 2 lines of 8 ("SLIME   WAND    ")
    abstract ModImage Icon { get; }        // 16x16, first frame
    virtual int MagicCost => 0;            // meter is 128; refused with the game's "not enough magic" text
    virtual int Cooldown => 20;            // frames between uses
    abstract void Use(ItemUse use);        // use.X, Y, Facing, StepX, StepY
}
Game.Items.Mods { IReadOnlyDictionary<string, ModItemType> Types; IReadOnlyList<ModItemType> Owned;
                        bool Has(t); void Give(t); void Take(t); ModItemType Equipped; void Equip(t /*null: game's*/); }
```
Owned items and the one on Y are per game file (saved with it, in save states too). In the item menu, moving
right past the game's last item (or left before its first) turns to the mods' page (5 x 4 like the game's);
equipped, the icon shows in the HUD's item box and Y calls `Use` on a new press while Link's hands are free.
Mods' items are Y-only (not on the X/L/R buttons of the "Items on L and R" option). Projectiles are mods'
sprites: spawn one in `Use` and hit enemies with `Game.Actors.Sprites.Touching(...)` + `Hurt`.

## Pictures (Game.Graphics)

```csharp
sealed class ModImage
{
    ModImage(int w, int h, uint[] rgba /*0xAABBGGRR*/, int frameW = 0, int frameH = 0);
    static ModImage Load(string path, int frameW = 0, int frameH = 0);   // PNG
    static ModImage Text(string text, uint rgba = 0xfff8f8f8);          // game letters, one line, black cells
    static ModImage Text(string text, uint rgba, bool box);              // 3.2: box false: no cells, a thin outline (10 high)
    int Width, Height, FrameWidth, FrameHeight, FrameCount; uint GetPixel(int x, int y);
}
Game.Graphics
{
    void DrawWorld(ModImage, int frame, int x, int y, int priority = 2, bool flipX = false, bool flipY = false, bool flash = false);
    void DrawWorldInFront(ModImage, int frame, int x, int y, ...);   // 3.3: in front of the game's sprites (Link) where both overlap (a post he stands behind); DrawWorld is always behind them
    void DrawScreen(ModImage, int frame, int x, int y, ...);   // x, y on the game's 256-wide view (negative = wide sides)
    void DrawShadow(int x, int y);                             // centerd on x, y
    void DrawHud(ModImage, int frame, int x, int y);           // on the HUD layer (fixed, steady when the view shifts), above everything, untouched by the HD effects; x, y in BG3's own pixels (its scroll applied: the item menu slides with it)
    // behind every layer of the game, where it shows its backdrop color (later drawn = in front):
    void DrawBackdrop(ModImage, int frame, int x, int y, bool flipX = false, bool flipY = false);   // screen position
    void DrawBackdropWorld(ModImage, int frame, int x, int y);
    void DrawBackdropStill(ModImage, int frame, int x, int y);   // 14.31: keeps its place on the screen between two frames too (motion smoothing)
    void DrawWindowInFront(ModImage, int srcX, int srcY, int width, int height, int x, int y);   // 14.31: a window in the room onto a still picture
    void DrawBackdropTiled(ModImage, int frame, int offsetX, int offsetY);   // fills the view (parallax: -CameraX / 2)
    void HideGameLayers(bool background /*BG2*/, bool foreground /*BG1*/);   // this frame; tiles still collide
}
```
Frames are cut left to right, top to bottom. Alpha < 128 is not drawn; colors are full RGB (no palette or VRAM
limit, any number of pictures). Priority 0-3 like the SNES OBJ priority (3 = above everything, 2 = normal
sprites). Pictures are sorted lower-on-screen in front, shadows behind; the game's own sprites are in front of
mods' pictures where both overlap.

## A mod's menus and screens (ModMenu.cs, ModHdScreen.cs, ModScreen.cs)

8.8: a retro `ModScreen` may let the game run under it (`RunsGame` true: its frames and music go on, the player's
buttons reach only the screen; `DimsGame` false by then); `ScreenInput.Seconds` (real time since it opened, for
animations). The title (`Game.Ui.Title`, a `TitleScreen`): `IsShown`, `IsWaiting`, `IsAttractMode`, `Stays` (keeps the
title up instead of the attract mode), `ToFileSelect()` (as Start), `Show()` (back to the title, as Reset).
`Game.Ui.OpenOptions()`, `Game.Ui.QuitGame()`, `Game.Version` (Triforge's own). mods/Multiplayer: its home screen.

The mod makes its menus; the engine draws them. Options > Mods lists the mods (HD page: name, version, author,
id, website, running or why not, description) and each line a mod adds with `ctx.AddMenu` opens over it. Three
kinds, from the simplest:

**1. A menu the mod describes, the engine draws and runs** (`ModMenu`, the engine's HD look, keyboard, controller
and mouse, scrolling and the help panel are the engine's):
```csharp
ctx.AddMenu("Settings", () => new ModMenu("My mod", "subtitle")
    .Header("Gameplay")
    .Toggle("Hard mode", () => ctx.Settings.Get("Hard", false), v => ctx.Settings.Set("Hard", v), help: "...")
    .Choice("Weather", new[] { "Sun", "Rain" }, () => w, v => w = v, help: "...")
    .Slider("Extra hearts", 0, 20, get, set, step: 1, help: "...", format: v => $"{v} hearts")
    .Button("Heal Link", () => Game.Link.Heal(160), help: "...", enabled: () => Game.World.IsPlaying)
    .Submenu("About", () => new ModMenu("About").Text("...").Image(picture, height: 64))
    .Text(() => $"Link has {Game.Link.Health / 8} hearts"));   // texts may be functions (read each time)
ModMenu.OnClose = () => ...;   Game.Ui.Screens.Open(ModMenu)   // opened from code
ModMenu.KeepsSound = true;   // the game's music / pack goes on while it is open (ModApi 2.4; else the paused game is silent)
```
Lines: `Header`, `Text`, `Image` (not selectable), `Toggle`, `Choice`, `Slider`, `Button`, `Submenu`; every
interactive line takes a help and an `enabled` function. A `Choice` may explain each of its choices too (14.45): `new[] { (Pace.Calm, "Calm", "Enemies keep
their distance."), (Pace.Wild, "Wild", "They run at you.") }`; the page shows the one the player is on, then the one in use. A throw in the mod's functions is logged under its id.

**2. An HD screen the mod draws itself** (`ModHdScreen : Ui.UiScreen`, anything at the window's size):
```csharp
sealed class MyScreen : ModHdScreen
{
    public override void Update(UiInput input) { if (input.Back) Close(); }   // Up Down Left Right Confirm Back Select (3.3)
        // PrevTab NextTab PageUp PageDown, Mouse Point, MouseMoved, Click, Wheel, raw Keyboard / Pad
    public override void Draw(UiPainter p) { p.Background(); p.Text("Hi", 40 * p.S, 40 * p.S, UiTheme.Gold, UiTextSize.Title); }
}
ctx.AddMenu("Gallery", () => new MyScreen());   Game.Ui.Screens.Open(ModHdScreen)
```
**HD drawings over the running game** (ModApi 3.3, `Game.Ui.Hud.Add(Action<UiPainter> draw)`): called at every picture
drawn, over the game's picture, under the screens (not called while one is open): notifications, trackers. Keep the
state in the mod's frame updates (the drawing may run several times per game frame); place things with
`p.GameView` / `p.GamePoint(x, y)`. A drawing that throws is logged and taken away. Example: Extended+'s Forge/Loot.cs
Toasts (cards at the right under the hearts) and Quests/QuestHud.cs (the quest tracker at the left).
ModApi 14.4: the player moves the HUD's parts (options, Video), a mod's drawings by themselves too: what is drawn with
`Game.Graphics.DrawHud` on a part of the game's goes with it, the rest is a part under the mod's name, as is each drawing of
`Game.Ui.Hud.Add`. `Game.Ui.Hud.PlaceOf(part)` says where a part shows now; `AddPart(id, name, x, y, width, height)` (Living
World's time) and `Add(id, name, draw)` (Extended+'s requests) give a part its own name; `AddFixed(draw)` is never moved (the
fishing line, in the world).
ModApi 14.5: the player chooses the HUD's size too (options, Video: 50 to 175 %). What a mod draws on it follows by itself, pictures
and HD drawings; not `AddFixed`, nor what covers the picture. `Game.Ui.Hud.PlaceOf(part)` is the part at that size. Only what an
HD drawing measures in the game's pixels to go with the HUD is multiplied by `Game.Ui.Hud.Size` (hearts drawn under the game's:
Extended+'s Fishing/KitchenHud.cs), and what starts just under it by a number asks `Game.Ui.Hud.Under(62)` where that height is now.
ModApi 14.5: `Game.Ui.Hud.AddUnder(draw)` draws into the game's picture, over the world and the HD effects, under the HUD, the texts, the
menus and the mods' `DrawHud` pictures (a darkness, a fog); `UiPainter.Veil(w, h, colors, dest)` lays a field of colors that blend into each
other. `Actor.ShownAt` and `Game.World.PointOn(p, x, y)` are where the picture being drawn has a thing, between two of the game's frames too.
ModApi 3.7: `Game.Ui.Hud.HideGameKeyIcon` (the HUD's small key icon left blank, the count kept) and
`Game.Ui.Hud.HideGameMenuBigKey` (the item menu's big key, tile (28, 27), not drawn): set them each frame they are
wanted, the mod draws its own there (Extended+'s Tower/Floors/CelestialKeys.cs). `ItemGivingArgs.Picture` /
`PictureFrame` / `PictureHd` (a ModImage held up instead of the item's look, the item still given; Hd: two pixels a
game pixel) and `PicturePhoto` (a PNG file held up in true colors, smoothed, 16 game pixels high, on the item's
middle and bottom).

`public override bool KeepsSound => true;` (ModApi 2.4): the music goes on while the screen is open (the ring menu
of mods/EnhancedInventory); by default the paused game is silent.
`UiPainter`: `Width, Height, S` (design scale: 1 at 720 pixels high), `Alpha`, `Time`; `GameView` (where the game's
picture is, window pixels), `GamePoint(x, y)` (a point of the game's view, e.g. `Game.Link.PictureCenter`, in window
pixels), `GameScale`; `Background(opacity)`,
`Glow`, `Logo(x, y, height)`, `Fill`, `Panel(rect, accent?)`, `Frame`, `Disc`, `Line`, `Arrow`, `Check`, `Toggle`,
`Text / TextRight / TextCentered (text, x, y, Color, UiTextSize Small | Normal | Large | Title)`, `Measure`,
`LineHeight`, `Paragraph` (wrapped), `Wrap`, `Ellipsis`, `Key`, `Hints((key, what)...)`, `Image(ModImage, frame,
rect)`, `Pixels(w, h, uint[] rgba, rect)` (sharp pixels). `UiTheme`: the colors (`Gold Teal Text Dim Faint Ok Bad
Warn Panel PanelLine Selection BarBack Top Bottom`), fonts, logo. Colors are premultiplied (use `color * alpha`).
The colors follow the menu style the player chose (Video, Menu style: New or Classic): read them as you draw, never keep a copy.
Example: mods/LinkSpriteSwap/SpriteScreen.cs (a list of hundreds of sprites, a large animated preview).

**3. A retro screen** in the game's pixels and letters (`ModScreen`), drawn over the dimmed game picture:
```csharp
abstract class ModScreen { bool IsClosed; void Close(); abstract void Update(ScreenInput); abstract void Draw(Canvas);
                           virtual void OnClose();
                           virtual bool ShowsPointer; virtual bool TakesKeyboard; /*14.51*/ }
sealed class ScreenInput { Buttons Held, Pressed; int Frame; bool IsPressed(Buttons); bool IsRepeated(Buttons);
                           float PointerX, PointerY; bool PointerIsOver, PointerMoved; GameMouseButton Left, Right, Middle; int Wheel; string Text; /*14.51*/ }
sealed class Canvas
{
    int Width /*game picture width, 256 or wider*/, Height /*224 or 240*/;
    static Color White, Black, Gold, Grey, Green, Red;
    void SetPixel(x, y, Color); void FillRect(x, y, w, h, Color); void DrawBox(x, y, tilesW, tilesH, Color frame);
    void DrawText(x, y, string, Color); int DrawWrappedText(x, y, string, Color, int maxChars, int maxLines = ∞, int lineHeight = 10);
    void DrawImage(ModImage, int frame, x, y, int scale = 1, bool flipX = false);
    void DrawPixels(int w, int h, Func<int,int,uint> rgba, x, y, int scale = 1, bool flipX = false);
}
Game.Ui.Screens { ModScreen Current; bool IsOpen; void Open(ModScreen); void Open(ModHdScreen); void Open(ModMenu); }
```
Text: A-Z, 0-9 and `. > < ^ : - ! ? , ' / ( ) +`; lower case is shown upper case. `Color` is
`Microsoft.Xna.Framework.Color`. The engine's own map screens (dungeons, worlds) are retro screens.

14.51: `PointerX`, `PointerY` are the canvas' own pixels; a button of the mouse that was down as the screen opened counts once it was let go. `Text` is what was typed, `'\b'` for Backspace. While `TakesKeyboard` is true the keys
that write are no buttons, whatever they are bound to. `ShowsPointer` is `Game.Mouse.ShowsPointer` unless the screen says otherwise.

The game pauses while any screen is open; Escape closes a retro screen, and is Back on the HD ones. When a
screen closes, the buttons still held are not presses for the game.

## Around the game: scenes, windows, pages — ModApi 14.46

Three places for what goes beside the game, all under `Game.Ui`. mods/Randomizer/Boards shows its trackers in the three.

- **The game's own window: `Game.Ui.Stage`.** `Show(PictureScene)`, one scene at a time. `GamePlace(width, height)` gives the place of the game's picture in the window, in pixels, asked at each picture;
  `Draw(UiPainter)` draws the scene over the game's picture and under the HUD's drawings of the mods and the menus, the game paused too. `TakesShape` (true): the game sees more or less of the world at its
  left and right to fill its place, never beyond what the widest screens show, and never in a game played together. Under 96 pixels, or outside the window: the whole window. A scene that throws is written
  in `mods.log` and goes away. `Hide()`, or `Hide(scene)` for that one only. 14.51: `Turn(width, height)` hangs the picture crooked, by 45 degrees at most, its HUD with it; `GamePoint` and `Game.Mouse` follow.
- **A window of its own: `Game.Ui.Windows`**, on a computer (`AreSupported`; `Open` gives null elsewhere). `Show(pixels, width, height, part)` shows pixels (0xAABBGGRR), only the part that changed when it is
  given. `Resized`, `Clicked` and `Closed` come on the game's thread. `Place` is where it is, to be kept in the mod's settings and given back to `Open`.
  14.51: `OpenQuietly(...)` takes the same and leaves the keyboard with the game, as does a click in it (on Windows the window is never the active one; on Linux and Mac the game is made active again at once). `GameWindow`: the place of
  the game's own; `IsGameExclusive`: an exclusive full screen, where nothing else shows.
- **Pages: `Game.Ui.LocalPages`**, for a streaming program's browser source or a second screen. `Open(port)` takes that number or one of the next four, and gives a `LocalPage`: `Put(path, kind, what)` is what
  is found at an address, `Say(what, text)` reaches every page that listens at `ws://.../live?what=NAME` (a page that comes later gets the last words first; a name line, then the text), `IsHeard(what)` tells
  whether anybody listens, so as to do no work for nobody. Open to this computer only; `toTheHome` is for when the player asked for it. What a page sends is never read.

`HdPicture` is a picture the mod writes itself: `Write(part, pixels, row)` sends only that part to the graphics card. Keep one and write in it again rather than make another.

## The player's controls (Game.Controls) — ModApi 1.6

For each SNES button (`Buttons`, one at a time) one keyboard key and one controller input; the engine reads them
for the game, its HD menus (A confirm, B back, L / R tabs, Y / X pages; the arrows, Enter, Escape, Q / E always
work too) and the mods' retro screens, and keeps them in settings.json (`controls`: `keyboard` / `gamepad`, the
C's format; `Joy Button N`, `Joy Axis N+`, `Joy Hat N Up`, `LsUp`... for what the C has no name for). Every
connected controller counts: the recognised ones (SDL game controllers: Xbox, PlayStation, Switch...) by layout,
the others by raw button / axis / hat; a recognised controller's left stick also moves like the d-pad. Changes apply
at once and are saved. The game's own screen for them is Options › Controls › Change buttons.
```csharp
Game.Controls
{
    IReadOnlyList<Buttons> All;                        // Up Down Left Right Select Start A B X Y L R
    ControlInput Keyboard(Buttons b), Controller(Buttons b);            // null: unbound
    ControlInput DefaultKeyboard(Buttons b), DefaultController(Buttons b);
    string Set(Buttons b, ControlInput input, out Buttons swappedWith); // null, or why refused (Escape, F1-F12, P...)
    void Clear(Buttons b, bool keyboard); void Reset(Buttons b); void ResetAll();
    void StartListening(); ControlInput Listen();      // each update: the first input pressed on any device, or null
    Buttons Held; bool IsHeld(Buttons b);              // as the player bound them, now
    IReadOnlyList<string> ConnectedControllers();
    event Action Changed;
    // ModApi 2.9: the pause menu (not a SNES button; Escape always opens it too)
    IReadOnlyList<ControlInput> MenuKeyboard, MenuController;   // one input, or two held together (default Escape / R3)
    string SetMenu(params ControlInput[] inputs);      // 1 or 2 inputs, same side; null, or why refused
    void ResetMenu(); bool IsHeld(ControlInput input);
}
sealed class ControlInput { bool IsKeyboard; Keys? Key; string Name; static ControlInput OfKey(Keys key);
                            static ControlInput OfController(string name); }   // 3.3: "L3", "R3", "Lb", "Back", "LsUp"... (zelda3.ini names); read with Game.Controls.IsHeld(input)
```
`Set` swaps: the button that had the input gets the other one's old input. Call `StartListening` when the player
asks to change a button (what is held then is ignored), then `Listen` every update until it returns an input.
The pause menu's inputs are kept in settings.json as `keyboardMenu` / `gamepadMenu` = "A & B"; a single input already
on a SNES button is refused (it can be part of a combination: Select + Start, the game also sees it).

Another player's controller, read apart from Link's (ModApi 14.22): `ctx.AddPlayer(2..4)`, a `PlayerController`. See
[Other players on this computer](wiki/Other-Players.md).

## Game data (Game.Data)

```csharp
Game.Data.Assets { IReadOnlyCollection<string> Names; byte[] Get(name) /*copy*/;
                               void Replace(name, byte[]); void Restore(name); }
Game.Data.Tables { IReadOnlyCollection<string> Names; T[] Get<T>(name) /*the game's own array*/;
                               Type ElementType(name); }
SpriteTypeRules Game.Data.SpriteType(int type) { int Health; int ContactDamage; }
```
Assets: the 165 blocks of zelda3_assets.dat, named as in the C (`kDungeonRoom`, `kOverworldMapGfx`,
`kPalette_ArmorAndGloves`...). Replace keeps the format of the original. Tables: every static `k...` array of the
game code (`"kSpriteInit_Health"`, or `"Class.kName"` when the short name is ambiguous); change values in place,
the size is fixed. Change data in `Load` (before the game uses it) or know when the game reads it again.

## Dungeon rooms and entrances (Game.World.Rooms)

```csharp
sealed class RoomDefinition
{
    byte[] Header;   // 14 bytes; properties: LightsOut, RoomCollision Collision, RoomBackground Background, Palette, TileSet,
                     // SpriteGraphics, RoomEffect Effect, RoomTag Tag1, RoomTag Tag2, HoleDestination, StairDestination(i) / SetStairDestination(i, room)  (low bytes)
    int Floor1, Floor2, Layout, StartQuadrant;
    List<RoomObject>[] Objects;   // 3 layers          List<RoomDoor>[] Doors;   // after each layer
    bool SortsSpritesByFloor; List<RoomSprite> Sprites; List<RoomSecret> Secrets; List<RoomChest> Chests;
    List<RoomModSprite> ModSprites;   // mods' sprites spawned at each entry: (ModSpriteType, x, y room pixels)
    List<RoomBlock> Blocks; List<RoomTorch> Torches;   // up to 64 together, the pots with them (the room's object slots)
    ushort Telepathy; bool PitsHurt; RoomDefinition Clone();
}
new RoomObject(RoomObjectId, x, y, sizeX, sizeY) / new RoomObject(RoomSingleObject, x, y) / new RoomObject(RoomSpecialObject, x, y) / Chest / BigChest / Pot
new RoomDoor(Facing side /*Up the top wall...*/, position 0-11, RoomDoorType type); door.Side, door.DoorType
new RoomSprite(SpriteId type, x, y, subtype: 0) { Floor = 1 /*the lower one*/ }; sprite.Sprite
//   Doors of a mod's room: no limit on locks — every one of its door objects keeps its own opened state
//   (RoomStore.ExtDoors, saved with the game file; the game's rooms keep 4 and start the 5th-8th open). A door
//   through an inner wall is ONE entry: a top / left door on the middle wall (positions 6-11) makes its other face
//   itself (the bottom / right one at position - 6, in the next free slot) and both open together; list the other
//   face too only when it is a different door (a one-way's trap). Up to DoorSlots.Max (64) objects a room (doors + inner doors' faces; the game's WRAM holds 16, slots 16+ are the port's DoorSlots, their locked tiles 0xF0 + slot & 15).
new RoomSprite(type, x, y /*16-px cells 0-31*/, subtype: 0) { Floor = 1 } / OfTrap(kind, x, y, floor) / KeyDrop(big)
new RoomSecret(x, y /*8-px tiles*/, data /*game item code*/)     RoomChest(item, big)
Game.World.Rooms { Room this[int id]; int FirstFreeRoom = 0x128, LastRoom = 0x7FFF; bool IsNewRoomId(room);
    IEnumerable<Room> Changed; RoomChecks Checks; }
Room { RoomDefinition Definition, Original; void Set(def); void Change(Action<RoomDefinition>); void Reset(); bool IsChanged;
    int? Exit { get; set; } /*null: the door Link came in by*/; int WorldX(x); int WorldY(y);
    void ForgetState();   // what the game file keeps of a new room (doors, chests, keys, pots, visited)
    int Flags { get; set; }; bool IsChestOpened(i); void SetChestOpened(i, on); void SetDrawnTile(x, y, tile);
    void SetBigRoom(int topLeftRoom, int widthRooms, int heightRooms);           // ModApi 2.7 (1 x 1: none)
    void SetBigRoom(int topLeftRoom, int widthRooms, int heightRooms, bool openSeams);   // ModApi 2.9
    (RoomId TopLeftRoom, int WidthRooms, int HeightRooms)? BigRoomOf(RoomId room); }
Game.World.Exits { int Count; int Add(area, tileX, tileY); }   // new exit spots (Link facing down)
RoomBlock(x, y /*8-px tiles*/, upper)   RoomTorch(x, y, lit, upper)
ModDungeon ctx.CreateDungeon(id): Number (0x20+), DungeonId (give as AddLike's dungeon), Keys, HasBigKey,
    HasMap, HasCompass, IsCurrent; Game.World.Dungeons.Mods / Current   // own keys etc., kept with the game file
    string Name; RoomId? BossRoom; void AddRoom(RoomId room, int floor = 0 /*1F; -1 = B1*/)
    void ClearRooms();   // ModApi 3.5: every room off its map (a dungeon whose rooms change)
    // X in it opens its map screen: its floors (Up / Down), the rooms Link has been in (on the floor he was on),
    // with its map all the rooms given by AddRoom, where Link is, with its compass the boss's room and the rooms
    // whose chests are not all open (rooms placed by id: 16 x 16 a bank)
RoomDefinition: HoleDestination / StairDestination(i) / SetStairDestination(i, room) take full room ids
    (CopyDestinationsFrom(room) takes another room's); staircases 2 and 3 are also the left / right teleport edges
Game.World.Entrances { int Count; EntranceId AddLike(EntranceId existing, room, DungeonId? dungeon /*None: none*/, MusicTrack? music);
    int RoomOf(EntranceId); void Redirect(EntranceId from, EntranceId to); void AddOverworldDoor(AreaId area, tileX, tileY, EntranceId);
    EntranceId RedirectDoor(door, EntranceId to, label); EntranceId RedirectHole(hole, EntranceId to); EntranceId DoorEntrance(door); }
```
- `Get` decodes any game room (all 296 decode and encode back byte for byte); `Set` replaces a game room or adds
  rooms 0x128-0x17F, 0x200-0xFFF and 0x1100-0x7FFF (0x180-0x1FF are the game's special rooms, 0x1000-0x10FF its
  special exits' ids). Rooms come in banks of 256 (the
  high byte), each a 16 x 16 grid: neighbours are ±1 across, ±16 down/up inside the bank. Stairs, holes and
  teleport edges lead anywhere (full room ids in the RoomDefinition). A new room's outdoor exit brings Link back
  to the door he came in by, or to the exit `SetExit` gave it. A mod's room sits at grid place room & 0x7FF for
  coordinates: use `WorldX/WorldY(room, x, y)` for sprite and Link positions. The game's tests on the low byte
  of a room id (special rooms like 0x89) only apply to its rooms. New rooms' blocks and torches are theirs
  (RoomDefinition.Blocks / Torches), and a game room's follow what its mod gives it; a room defined or changed while Link is in a
  dungeon has them at once (blocks already pushed stay). A door out to the overworld is a normal door
  (type 0x00) with an exit door (0x12) at the same place, like the game's. A full 512 x 512 room is layout 7; its
  outer doors in the middle of each side are top 1, bottom 7, left 1, right 7; copy entrance 9 (a full room by its
  bottom door) with AddLike so the view scrolls over the whole room.
- Big rooms (ModApi 2.7): `SetBigRoom(topLeft, w, h)` makes the new rooms topLeft + dx + dy * 16 (dx < w, dy < h,
  inside the bank's 16 x 16 grid) ONE room: the camera scrolls over the whole rectangle (stopping at its outer
  edges only), Link, sprites and shots cross between the parts with no transition, walls and floors collide across
  them, every part's sprites (in the game's or extra slots, frozen off screen as usual), chests, doors, blocks,
  torches and tags keep working, and the doors / edges / stairs / holes on its outside lead out as from any room.
  Each part stays an ordinary 512 x 512 room (its own objects, doors, sprite list, secrets, chests, tags): give
  every part the same header look (Bg2Mode, Palette, TileSet, SpriteGraphics, LightsOut).
  - Joining the parts. The layout draws walls all around each part. Seamless joins (open seams):
    `SetBigRoom(topLeft, w, h, openSeams: true)` (ModApi 2.9) takes the inner walls away for you: the lower
    layer's floor (object 0xDB, the `Floor2` pattern: keep `Floor1` = `Floor2`) is drawn over the 64 pixels of
    every inner side before the room's own objects, and where an outer wall meets an inner side its 8 x 8 corner
    tiles are drawn again from a straight piece of that wall (20 tiles along it, between the doors' places), so the
    outer walls run straight across the seams with no gap. Without it, cover the inner sides yourself with floor
    objects (the outer walls then show a gap at each seam) or put doorways there: doorways keep both parts' walls
    (two walls and the dark gap between them show, like two rooms side by side) and are walked through with no
    transition.
  - Objects at seams act on the part they belong to wherever Link stands: the part of the object Link faces
    (chest, pot, block, key door, torch, sign...) becomes the current room for the game's code; a torch lit from
    afar is lit in its own part; a block pushed across a seam lands in the part past it (on a pit there it falls
    to that part's room below). Every part's room tags (Tag1 / Tag2: kill-all doors, floor switches and star
    tiles, water, moving walls...) and torch timers run all the time, whichever part Link is in (the tags testing
    which quarter Link is in only in his part), so a floor switch under Link works together with the object he
    faces. Crystal switches flip the pegs of every part. In a dark big room every part's lit torches count for
    the light, as one room's. Every part keeps its state while Link stays in the big room (pushed blocks, lit
    torches, opened doors and chests, lifted pots, killed enemies, pegs); once he leaves it the game's rules apply
    again (its save flags). Save states keep every part's state.
    Each part has its own flags too: what a sprite, a shot or a bomb does counts for the part it is in, not Link's (a key or a piece of
    heart taken, the key an enemy drops, a weak wall blown, a statue or a block of Somaria on a switch, a star tile, rupees on
    the floor, a floor that falls past a seam). A sprite the mod spawns itself belongs to no part: Link's applies. A door on a part's inner side opens from inside
    that part, as any door.
  - A boss of the game in a part's list waits, drawn but still, until Link comes into its part (`Kill()` ends it at once). Its end, its heart container and its
    room's mark are that part's: the enemies of the other parts do not die with it nor hold them back. What a room has fall or appear by
    itself (a Wallmaster, flying tiles, cannon balls, the archery game's targets) does so while Link is in its part.
  - Exits: leaving by an outer edge, an outer doorway, stairs or a warp tile while the view straddles a seam, the
    view first glides into Link's part (4 pixels a frame, Link held), then the game's transition runs; falls,
    the mirror and continuing after a game over leave once the screen is dark. Holes lead to the room below as
    from any room; pits that hurt put Link back where he came into the big room.
  - Each part read and changed as he plays (ModApi 14.20): `Game.World.BigRoom` (null outside one), `BigRoomPart`: tiles, pushed blocks, fallen
    floor, doors, locks, shutters, ways, sprites. `SetBigRoom(..., openSeams, BigRoomRules)`: what each part does by itself as Link goes to another.
    See `docs/wiki/Joined-Rooms.md`.
  - `Game.Events.World.RoomEntered` is raised once, for the part entered (its mods' sprites and every other part's spawn
    then); `Game.World.Room` is the current part (usually the one Link's center is in). Kill-all tags count the enemies of
    the whole big room. A room is part of one big room at a time (a new one over it replaces the old).
- Object ids and names: `docs/MODDING-ROOM-OBJECTS.md`. Build from a game room: `Get` it, change, `Set` it.
- Limits learned on the tower (mods/ExtendedPlus/Tower/Floors): at most 64 pots + blocks + torches together in a room
  (dung_misc_objs: 16 before 14.22; what is past the 64th is only a picture); a room tag needs its pieces (a "clear the
  room for a chest" tag 0x32 with no chest and no enemy corrupts memory as the room loads); the torch door (tag 0x33)
  opens with four torches lit; no new room id ending in 00 (low byte 0 is Ganon's room for some of the game's tests);
  a room's floor stairs (0x12D / 0x12E) follow its header's stair destinations (SetStairDestination); teleporting Link
  across a full room's middle leaves the game's quadrant behind (its next door edge acts as an inner one).
- Building a room's shape from a floor mask with the game's own wall kit: see Tower/Floors/RoomKit.cs (walls 4 tiles
  thick outside the floor's edges, corner pieces in the empty quarter at each corner, ceiling 0xC0 / 0x00 elsewhere).
- Save flags (opened doors, chests, keys) of rooms 0x140+ are kept with the game file (only the rooms used).
- Chests: any number in a mod's room (the game: 6). The 7th and on keep their places and opened state outside the
  game's RAM (`RoomStore`), with the game file; the n-th chest or big chest object gets the n-th `RoomChest`.
- Entrance ids: any number (the game keeps one byte; ids past 255 keep their high part in `RoomStore.EntranceHi`,
  their doors' in `RoomStore.DoorEntranceHi`).
- `AddLike` copies an entrance (position in its room, camera, quadrant, floor, dungeon, music) into another room,
  shifting the coordinates; dungeon = the game's palace number (keys, map, compass), music = track.
- `AddOverworldDoor(area, x, y, entrance)`: the tile at (x, y) (16-px tiles from the area's top left) must look
  like a door to the game (copy door tiles with ModOverworld). Doors added later are found first.

### Rooms of any size, doors anywhere (ModApi 3.6; engine: ZeldaGame/Extensions/RoomFrame.cs)
```csharp
record struct RoomArea(int X, int Y, int Width, int Height);              // room pixels (0-511)
record struct RoomPortal(RoomArea Area, Facing Out, int ToRoom, int ToX, int ToY, Facing Facing);
record struct RoomDoorway(Facing Side, int TileX, int TileY);            // the wall: Up the top one, Down, Left, Right
RoomDefinition.Bounds   // RoomArea?: the room's own rectangle in its 512 x 512
RoomDefinition.Portals  // List<RoomPortal>: ways out anywhere
RoomDefinition.Doorways // List<RoomDoorway>: the game's regular doorway drawn at any 8-px tile (4 x 3 / 3 x 4)
```
- Bounds: the view follows Link inside them (the game's quadrant camera does not run there); narrower than the
  view: centerd; lower than the view minus the HUD (40 px): centerd below the HUD; the top may come under the HUD.
- A portal: Link's body (x + 8, y + 12) in `Area`, moving `Out` -> the screen fades out (two steps a frame), the
  room `ToRoom` loads as from an entrance (made once per room and dungeon like entrance 9, the music kept: 0xF3),
  Link stands at (`ToX`, `ToY`) (room pixels, top left) facing `Facing`, the view placed, a plain fade in (not the
  iris). A room come into by a portal without bounds gets the whole room as bounds. Put the arrival point outside
  the target's own portal area (else he goes straight back).
- A doorway is only the picture (on the main layer, after the room's objects; its tiles' attributes from the
  game's tables): pair it with a portal; the game's door list is untouched.
- The game's edge transitions stay: keep a bounded room's walls away from the 512 edges it should not leave by,
  or put its ways out as portals. Tower example: mods/ExtendedPlus/Tower/Floors/TowerRun.cs (the vestibule).
- `RoomDefinition.ArrivalQuadrant` (3.7, int? 0-3): a room come into by stairs from another one puts Link in that
  quadrant at the same place within it (the game keeps his place in the room); set, the room also keeps the game's
  quadrant camera fitted to its own layout when entered by any entrance or portal (the camera bounds rewritten as the
  game's entrances write them; a portal gives it no `Bounds`). For rooms of 1-4 quadrants made with the game's
  layouts: see the tower-space skill, "Moving between rooms".
- `UiPainter.TextCentered(text, cx, y, color, size, zoom)` (3.6): HD letters `zoom` times bigger; returns the height.

## Cutscenes and the camera (Cutscene.cs)

```csharp
sealed class Cutscene   // steps one after the other, a game frame at a time; the player's buttons are ignored
{                       // (except to read a text); Start() queues it after the one running; it can run again
    Cutscene Walk(int x, int y);  Cutscene WalkBy(int dx, int dy);   // the game's walking (walls, animations)
    Cutscene Face(Facing f);      Cutscene Wait(int frames);   Cutscene Press(Buttons b, int frames = 1);
    Cutscene Say(int message);    Cutscene Say(string text);   // waits until the player closed it
    Cutscene CameraTo(int x, int y, int speed = 2);   Cutscene CameraBack(int speed = 2);
    Cutscene Zoom(double zoom, int frames = 30);   // 14.16
    Cutscene Camera(params CameraShot[] shots);    // 14.16: a smooth way through places, waits until the last one
    Cutscene Victory(int frames = 75);   // 14.45: a dungeon's end, all the players' Links (or the game's own, when it plays just then)
    Cutscene Do(Action a);        Cutscene WaitUntil(Func<bool> c);   void Start();
}
enum Facing { Up, Down, Left, Right }
Game.Cutscenes { Cutscene Current; bool IsRunning; void StopAll(); }
Game.Camera {
    void PanTo(int x, int y, int speed = 2); void Follow(int speed = 2); bool IsLed; bool Arrived;
    // 14.16: one smooth curve through the shots; stays at the last one until Follow, or follows Link when it is OnLink
    void Play(params CameraShot[] shots);
    // 14.16: nearer or farther away (0.5 .. 8; the HUD, texts and menus keep their size); below 1 no farther than FarthestZoom
    void ZoomTo(double zoom, int frames = 30); void ZoomOn(int x, int y, int frames = 30); void ZoomOnFollowed(int frames = 30);
    double Zoom; double FarthestZoom; float ShownZoom; bool IsZooming;
    // 14.16: the point to look at, asked each frame (null: Link); FollowWith(null): the game's own way
    void FollowWith(Func<(int X, int Y)?> point, int speed = 4); bool HasOwnFollow;
}
record struct CameraShot(int X, int Y, int Frames, double? Zoom = null) { static CameraShot OnLink(int frames, double? zoom = null); }
```
Walk steps wait until Link can walk (coming in through a door...) and end if he cannot go on (30 frames without
moving). The camera travels with the game's own scrolling (engine: `ZeldaGame/Extensions/ExtCamera.cs`: the game's camera
functions run on a point of the mod's instead of Link), so it stays inside the area (with Open world, the land around it), or the room (all its parts
in a room of several), and the overworld's tiles stream in as usual; Link is not drawn while the view is away from
him. Cutscenes pause during menus and transitions; a reset or a loaded state stops them.

## Limits: Link's counters past the game's (Game.Link.Limits)

```csharp
Game.Link.Limits
{
    int MaxHearts;      // heart containers and pieces stop there (game: 20)
    int MaxMagic;       // magic units in a full meter (game: 128): costs stay the game's, jars fill the same share
    int MaxRupees;      // game: 999 (9999 with the option)
    int? MaxBombs, MaxArrows;   // null: the game's, by upgrade level
    bool Lifted;
}
```
Set them in `Load`; they hold for every game file. Once one is set, `Game.Link.Health / MaxHealth / Magic / Rupees /
Bombs / Arrows` are the real values, any size (kept with the game file and save states), `Game.Link.Heal` goes through
the game's refill, and the HUD makes room: as many digits as the limits need, the hearts moved right when the
numbers need it, rows of hearts below the game's two (pictures of its own heart tiles). The game's code works on a
stand-in of each value in its own range (engine: `ZeldaGame/Extensions/ExtStats.cs`): health and magic scaled to its 20 hearts
/ 128 units (full only when really full, empty only when really empty), counts at most just under its maximum; the
places that hurt Link, spend magic or add heart containers use the real values.

## Breaking grass, bushes and pots (Game.World.Break, ModApi 14.5)

```csharp
Terrain? Game.World.Break(int x, int y /*world px*/, int? floor = null, bool rocks = false);   // null: nothing broken
int      Game.World.Break(Box area, int? floor = null, bool rocks = false);                    // all a box touches: how many
Terrain? Game.World.BreakableAt(int x, int y, int? floor = null);                              // looks only
int      actor.BreakTerrain(bool rocks = false);                                               // its hit box, on its floor
```
What Link's sword cuts outdoors (tall grass, bushes, the desert's too) and the pots of the rooms, for any attack of a mod, by the
game's own code (`Breakables.cs`: Overworld_ToolAndTileInteraction, HandleItemTileAction_Dungeon as under the hammer): pieces, sound, what is
hidden there (secrets, holes, switches), `TerrainBroken` raised. `rocks`: the small rocks too. Only in the area or the room Link is in, while
he plays. At most ten bushes or seven pots a frame (the video memory's changes of a frame): call it each frame the attack lasts. The
pieces and what comes out take the game's 16 sprite places: with none left a bush breaks without them (as under the sword), a
pot waits (a key would be lost). Example: the wiki's New-Enemies-and-Bosses, "A shot of your own"; trial: the Probe's PBREAK.

## Tile behaviors (Game.World.Tiles)

```csharp
enum TileBehavior : byte { Floor, Solid, ThickGrass, DeepWater, ShallowWater, MovingFloor, Spikes, Ice, Pit }  // game attributes
Game.World.Tiles {
    void SetOutdoors(ModWorld world /*null: the game's*/, int x, int y, TileBehavior? b);          // world pixels, 8-px tile
    void SetOutdoors(ModWorld world, int x, int y, int w, int h, TileBehavior? b);                // w x h tiles
    void SetInRoom(RoomId room, int x, int y /*room tiles 0-63*/, TileBehavior? b, bool upper = false); }
```
```csharp
enum TileLayer { Ground /*BG2*/, GroundHigh, Upper /*BG1*/, Top /*BG1 high: over Link*/ }
Game.World.Tiles.SetPicture(ModWorld world, int x, int y /*world px, multiples of 8*/, ModImage, int frame = 0,
                    TileLayer layer = Ground, TileBehavior? behavior = null, bool darkWorld = false);
Game.World.Tiles.SetPictureInRoom(RoomId room, int x, int y /*room px*/, ModImage, frame, layer, behavior);
Game.World.Tiles.ClearPicture(world, x, y, w, h, darkWorld) / ClearPictureInRoom(room, x, y, w, h);
Game.World.Tiles.SetLook(world, x, y, w, h /*world px*/, AreaId? look, bool darkWorld = false);   // 14.18: the game's tiles there as that area shows them
```
New tiles beyond the game's graphics: a picture (any size, cut in 8 x 8 tiles, true colors, no palette or VRAM)
becomes part of one of the game's layers at a world place, replacing the game's tiles it covers (its transparent
pixels show what is behind that layer); it scrolls and sits under or over Link as that layer. Outdoors the
foreground ones show even where the game has no BG1 (they follow the ground's scroll). Engine: `Ppu.extBgTiles`
(both renderers, main and sub screens: where the game puts that layer on the sub screen for its color math, the blend mixes the mod's tile).

```csharp
TileRecolor Game.World.Tiles.Recolor(Func<uint, uint> color, Func<ShownTile, bool> where = null);
TileRecolor RecolorOutdoors(ModWorld world, int x, int y, int width, int height /*world px*/, Func<uint, uint> color, bool darkWorld = false);
TileRecolor RecolorInRoom(RoomId room, int x, int y, int width, int height /*room px*/, Func<uint, uint> color);
TileRecolor RecolorTiles(Action<ShownTile> paint, Func<ShownTile, bool> where = null);      // pixel by pixel
ShownTile ShownAt(int x, int y, TileLayer layer = Ground);  bool ReadShown(int x, int y, ShownTile into, TileLayer layer = Ground);
```
ModApi 14.7: the game's own tiles in other colors than their palettes hold (`TileRecolor`: `On`, `Overlays`, `Refresh()`, `Remove()`), and read as they
are shown (`ShownTile`). Engine: `Ppu.ReadTile`, `Ppu.extRecolored`, made again just before each picture's lines (`TileRegistry.BeforeLines`) from what
is shown at that moment, so that animations and palettes changed by the game follow; the colors given to a mod are those
before `PaletteFade`'s fade, played on its answers. Nothing is done without a `TileRecolor` that is on. The Super Nintendo's mosaic shows them too.

```csharp
void Game.Graphics.DrawWorld(ModImage, int frame, double x, double y, PictureStyle style);    // DrawScreen: the same on the screen
ParticleSystem Game.Graphics.AddParticles(ModImage image);                                    // Rate, Emit(count[, x, y]), Clear(), Remove()
```
ModApi 14.9: pictures see-through, as light, turned, resized, tinted (`PictureStyle`) and particles (`ParticleSystem`, moved once a game frame in
`GraphicsRegistry.RunParticles`, with their own random numbers so that replays hold). Engine: `Ppu.ExtObj.Style`, `Ppu.Mix.cs`: what is
opaque goes among the line's sprites as any mod's picture; the rest is kept in `Ppu.extMix`, a pixel of the console's each, and laid over the
finished picture (`Ppu.EndDrawing`), or after the HD water where some is in view (`HdLayers.HasOver`, `ShaderPipeline.DrawOver`).

```csharp
LinkMove ctx.AddMove(string id);                  // Control, CanStart, WhileDashing, Started, Moving, Ended, Start(), End(), IsRunning
bool Game.Link.CanStandAt(int x, int y);          // Game.Link.CurrentMove: the move that has him
```
With several players each Link has his own move (14.45), as he has his own weapon, charge and combo (`WeaponRunner`): what runs is kept by player.
ModApi 14.11: moves of a mod's own for Link (`LinkMove`, `LinkMoves`). Engine: `Player.Link_ControlHandler` asks `GameHost.Player.RunMove` after the
damage and before its own handlers; `LinkMoving.Step` moves him through the game's collisions. The game's memory stays that of a Link on the
ground, so a state saved in a move is good without the mod. What he goes over is hidden from him in `TileDetect.TileDetection_Execute` alone.

Any picture with any behavior: draw it with Game.Graphics.DrawWorld and give its tiles the matching behavior (null
puts the game's back). Outdoors through GameHost.World.TileAttrAt (Link, enemies, shots); in a room written into
its behavior table once Link is in (after the game built it). Any game attribute value can be cast to TileBehavior.

## Overworld tiles (Game.World.Overworld)

```csharp
Game.World.Overworld { void SetTile(area, x, y, map16); void SetTiles(area, x, y, int[,] rows);
    void ResetTile(area, x, y); AreaId? CurrentArea; int GetTile(x, y); int[,] Snapshot(); }   // areas: AreaId
```
Any area (its top left area index if large, +0x40 in the Dark World), tiles 0-63 from its top left. Applied
when the game decodes the area (next time it loads); the game draws and collides with them as its own
(map16 ids: log `GetTile` / `Snapshot` in the game to find the tiles of a door, a bush, water...).
ModApi 3.3, for map editors (mods/MapEditor): `KeepBase()` (from Load) keeps each decoded area's tiles before the
mods' ones, `BaseTile(x, y)` reads them (-1 unknown); `Map16Count`; `ModImage Map16Picture(tile)` a map16 tile drawn
from the loaded area's graphics and colors (VRAM / CGRAM: another area's tiles look wrong); `int[] Map16Behaviors(tile)`
the game's attribute of its four 8 x 8 quarters; `int[,] GameScreenMap(screen)` (32 x 32) / `GameAreaMap(area)` (64 x
64 for a large one) a game area's map16 tiles from its map data, without loading it; `int GameAreaLook(area)` its
tile set (same value: the same tiles look alike); `ModWorld.LookOf(area)` / `MapOf(cell)` the game area / cell a
world's area takes its look / map from; `Game.World.Overworld.AddSprite(area, x, y, type)` / `RemoveSprite(area, x, y)` one of
the game's sprites on a tile of a game area (loaded with the area's own; it shows where the area's sprite graphics
have it); `Game.Graphics.TilePixels(area, tile, transparent)` / `Tile(...)` a map16 tile in the graphics and
colors of any game area (not the loaded one; 2026-10-20: with the animated tiles' first frame, Death Mountain's
and the Pyramid's black backdrop, a negative aux palette taken from the other world's twin area: 79 of the 82 areas
pixel-identical to the game, Room Forge --owcheck), `Game.Graphics.Colors(area)` its 256 colors;
`Game.Graphics.Object(room, obj, layer)` (ModApi 3.8, the dungeon twin; ModApi 13.0: a `RoomObject`, or a `RoomObjectId`
+ its size, a `RoomSingleObject`, a `RoomSpecialObject`) one of the game's room objects as game room `room` (a `RoomId`)'s look draws it - drawn by the game's own routines apart from the game
(Dungeon.DrawRoomApart: its memory put back), its pixels from that room's tile set (entrance 9's main one, the
header's aux one, the animated tiles' first frame) and palette - an `ObjectPicture` (X0, Y0, W, H tiles from the
object's own tile, `Image` / `Rgba` see-through where the room's bare floor shows the same, `Drawn`, `Solid` from the
room's tile attributes): put it in a room with `Game.World.Tiles.SetPictureInRoom` (+ `SetInRoom` for its solid tiles; 319 of
328 objects pixel-identical to Room Forge's engine pictures, --piccheck); `Game.Graphics.Background(x, y, w, h)` the loaded place's background
layers 1 + 2 (no sprites) in view pixels, `Game.Graphics.SpriteChars(ch, size, palette, flipX)` sprite graphics loaded
now (to animate a game character with its own poses: `Sprite.OamFlags`, `Sprite.Subtype2`), `sprite.Picture(reach = 20)` a game sprite as drawn now
(its OAM pieces nearby, the shadow left out; null when not drawn; take it when it stands alone); `Game.World.Map.IsOpen`,
`Game.World.Map.IsDarkWorld`, `Game.World.Map.ScreenPoint(x, y, out sx, out sy)` the game's map of the world (X): where a world
point shows on it now (zoomed or not, the wide sides too), for marks drawn with `Game.Graphics.DrawScreen` (blink on
your own counter: the game's frame counter stands still there); ModApi 3.4: `Game.World.Map.SetPicture(worldX, worldY, image, frame = 0, darkWorld = false)`
draws a picture INTO the map itself (the mode 7 plane: zoom, perspective, HD smoothing like the rest; 1 picture pixel =
`Game.World.Map.Scale` = 16 world pixels; the world spans plane 128-383), `Game.World.Map.ClearPicture(worldX, worldY, w, h, dark)`
(draw in the map's style: outline (0, 65, 0), its few colors, so it looks the game's own; old renderer not covered);
`ModWorld.ShowGameMap(x, y, darkWorld = false)` / `ShowOwnMap()` a mod world standing for a place of the overworld: X
there opens the game's own map with Link at that world point (0-4095), on that side; `Game.Events.World.MapOpening` (X pressed
for the map: `Cancel` keeps the game's map or a mod world's map screen from opening, show your own; `World`, `GameMap`);
whole-map edits: Probe PMAP7 exports the plane, tools/worldmap_import.py makes the changed pixels a picture for
`Game.World.Map.SetPicture(-2048, -2048, image)`;
ModApi 14.5: `Game.World.Map.DrawOnPanel((p, place) => ...)` the same marks on the map of the panel beside the game (`place(x, y)`: a world
point's place there); `Game.World.ModWorlds.Warp(to, exit, facing)` arrives as across an area's edge (Link keeps facing, no door walk); `Game.Items.RupeePicture(type)`
the rupee lying on the ground (8 x 16); HD screens: `UiPainter.Clip(Rectangle?)` draws only inside a rectangle (a scrolled panel), null ends it.
Map packs (mods/MapPacks): the Map Editor's zips, put on the game by the Map Packs mod (docs/dev/map-editor.md).
Taking things away: `ModWorld.ResetTile / RemoveSprite / RemoveDoor /
RemoveWarp(area, x, y)`, `ModWorlds.RemoveWarp(gameArea, x, y)`, `ModEntrances.RemoveOverworldDoor(area, x, y)`.
`EntranceArgs.WarpTo(world, exit)` (Events.World.EntranceEntering): the door sends Link to a world's exit instead.

## Worlds: new overworlds (Game.World.ModWorlds)

```csharp
sealed class ModWorld
{
    string Id; Mod Mod; string FullId; int Number; string Name; ModImage MapPicture;
    // layout: cells of 512 x 512 (cell = x + y * 8), areas of any rectangle of cells; default the Light World's
    int Width, Height; void SetSize(int w, int h /*1-8*/);
    void SetArea(int headCell, int widthCells, int heightCells);   // ModApi 2.6: 1 x 2, 3 x 3 ... up to the world's size
    void SetLarge(int area) /* SetArea(area, 2, 2) */; void SetSmall(int area) /* its cells 1 x 1 each */;
    (int Width, int Height) AreaSize(int area); bool IsLarge(int area) /* not 1 x 1 */; bool IsArea(int area);
    static int AreaX(int area), AreaY(int area);
    // maps and look
    void SetMapFrom(int area, AreaId gameArea);  void SetCellMapFrom(int cell, int gameCell);
    void SetLookFrom(int area, AreaId gameArea); void CopyArea(int area, AreaId gameArea); AreaId LookOf(int area);
    void SetTile(area, x, y, map16); void SetTiles(area, x, y, int[,]); void Fill(area, x, y, w, h, map16);
    void AddSprite(int area, int x, int y, SpriteId type);   // ModApi 2.8: a game sprite (0xF3 + n - 1: overlord n) on a tile
    void SetPicture(int area, int x, int y, ModImage, int frame = 0, TileLayer = Ground, TileBehavior? = null);
    void SetColor(int area /*-1 all*/, int index /*CGRAM*/, uint rgba); void SetColors(area, first, params uint[]);
    void SetColorFilter(int area /*-1 all*/, Func<int, uint, uint> filter /*(index, rgba) -> rgba*/);
    // ways in and out
    void AddDoor(area, x, y, EntranceId entrance); void AddWarp(area, x, y, w, h, ModWorld to /*null: game's*/, Exit exit, Func<bool> when = null);
    int AddExit(int area, int tileX, int tileY);   // an arrival place in this world
    void JoinEdge(int area, Facing side, ModWorld to /*null: game's*/, int toArea);
}
Game.World.ModWorlds { ModWorld Create(mod, id) /* or ctx.CreateWorld(id) */; IReadOnlyList<ModWorld> All;
    ModWorld Current; void AddWarp(AreaId gameArea, x, y, w, h, ModWorld to, exit, when = null); void Warp(ModWorld to, exit);
    void Warp(ModWorld to, int area, int tileX, int tileY); int ExitCount; IEnumerable<Exit> Exits; }
Game.World.ModWorld   // the world Link is in, null in the game's
Game.World.Project {   // 14.48: the maps and rooms of the game data played (made in the GD Editor); empty lists and null without
    string Name; IReadOnlyList<ProjectMap> Maps; IReadOnlyList<ProjectPlace> Places; IReadOnlyList<ProjectRoom> Rooms;
    ProjectMap Map(int id) / Map(string name); ProjectPlace Place(string name); ProjectRoom Room(RoomId id) / Room(string name);
    ProjectMap CurrentMap; ProjectRoom CurrentRoom; }   // where Link is
ProjectMap { int Id; string Name; int Width, Height /*tiles*/; ModWorld World /*null until the game has it*/; bool IsHere;
    void AddSprite(int x, int y, ModSpriteType type); void RemoveSprite(int x, int y); }   // tiles of 16 pixels; from Load on
ProjectPlace { int Id; string Name; ProjectPlaceKind Kind /*Dungeon, House, Cave*/; Rooms; ProjectRoom BossRoom; ProjectRoom Room(string name); }
ProjectRoom { RoomId Id; string Name; int Floor; ProjectPlace Place; Room Room; bool IsHere; AddSprite / RemoveSprite as a map's, 0-31 }
```
A world is laid out on the game's grid of 512-pixel cells, with its own layout: `SetSize` (Link cannot walk out of
it; its edge holds him) and its areas where the mod likes (default: the Light World's 8 x 8 and areas):
`SetArea(head, w, h)` makes an area of any w x h cells with its top left cell `head` (inside the world; areas it
overlaps are made small first), `SetLarge` / `SetSmall` are its 2 x 2 / 1 x 1 cases, `AreaSize` gives an area's.
Set an area's shape before its tiles, doors and exits: `SetTile` / `Fill` take tiles up to w * 32 - 1, h * 32 - 1;
`SetMapFrom(area, gameArea)` takes the game's cells to the right of and below `gameArea`, as many as the area has
(or `SetCellMapFrom` per cell); `AddExit` / `Warp(to, area, x, y)` / `AddWarp` rectangles and `AddDoor` work
anywhere in it; `Game.World.Overworld.GetTile` / `Snapshot` read the whole area loaded. The game's per-area tables (positions, scroll targets, map loading of transitions) come from that layout
(engine: `IModWorldHost.AreaHead / IsSmall / SwitchAreaOffset / EnterCell`), so scrolling, the camera and the
transitions are the game's own. `JoinEdge` joins a side of an area on the edge to an area of another world (or of
the game's overworld): Link arrives at the same place along the edge (a quick fade): worlds joined this way make
lands of any size. Each cell's map comes from any game cell (`SetMapFrom`: an area's cells from the game area's;
`SetCellMapFrom`: one cell), then the mod's map16 tiles and pictures (true color tiles, see ModTiles); its look
(graphics, palettes, sprite set, music, and its overlay: the Lost Woods' fog, Death Mountain's clouds...) from a
game area (`SetLookFrom`), its colors over that (`SetColor`: CGRAM 32-127 the area's background colors, 0 the
backdrop, 0-31 the HUD; `SetColorFilter`: a function over the background colors it loads, e.g. an autumn). No game
sprites, secrets or overlays of events in a world unless the mod puts them there: `AddSprite(area, x, y, type)`
(ModApi 2.8; tiles from the area's top left) places a game sprite that the game loads as its own areas' ones, when
Link comes near the view's edge, anywhere in an area of any size; it goes when far out of view and comes back when
Link returns (save states keep them). Sprites a mod spawns in its world outdoors (`Game.Actors.Spawn`, and
`Game.Actors.Spawn` unless the type `StaysOffScreen`) follow the same rule: removed far out of view (at once when spawned
there), they come back as new at the place they were spawned when Link comes near, until killed or removed (ModApi
2.8; the game's overworld keeps the game's rule for spawned sprites: gone for good). Game.Events.World.AreaEntered tells
the world. X opens its map screen (`MapPicture`, else a plan of its areas, the ones Link has seen lighter, with his
place). Warps: stepping into a rectangle (tiles) of an area goes to a world at an exit (`Game.World.ModWorlds.Exits` lists the
game's; `AddExit` / `Game.World.Exits.Add` make new ones; `Warp(to, area, x, y)` makes it for you). Flute, mirror and
whirlpools bring Link back to the game's overworld; a game file always starts in it.

## Texts in the game's text box (Game.Texts)

```csharp
Game.Texts
{
    int FirstId = 0x1000, LineLength = 28;
    Message Add(string text);           // a mod's text (Id from 0x1000); throws FormatException on an unknown [command]
    Message Add(Func<string> make);     // made each time it shows
    Message this[int id];               // a mod's id or a game message number (0x000-0x18D)
    void Show(string text);             // a one-off line; waits until Link walks around
    int LastChoice;                     // answer of the last [Choose]/[Choose2]/[Choose3] text (0 = first)
    EngineTextRegistry Engine; IEnumerable<IText> All;   // the engine's screens' texts; every text there is
}
// a message: string Text { get; set; } (set: shown instead, everywhere); void SetText(Func<string>); void Reset();
// void Show(); events Showing, Shown
```
Plain text is laid out automatically (3 lines, then a scrolled line at a time, a button wait every 3 lines).
Bracket commands as in zelda3 `assets/dialogue.txt`: `[Name] [Waitkey] [Scroll] [2] [3] [Speed nn] [Wait nn]
[Color nn] [Window nn] [Choose] [Choose2] [Choose3]` and symbols `[A] [B] [X] [Y] [Up] [Down] [Left] [Right]
[...] [Ankh] [Waves] [Snake] [LinkL] [LinkR] [1HeartL]...`; a text holding `[2]`, `[3]` or `[Scroll]` is used as
written. US letters only (a letter the game lacks shows as `?`). Engine side: `GameHost.Story.CustomMessageText` in
`Text_LoadCharacterBuffer`.

- `Game.Texts[gameMessage].Text = text` / `.Reset()`: change one of the game's own texts (0x000-0x18D).
- Any letter: accented Latin letters (é è ê ë à â ä î ï ô ö ù û ü ÿ ç ñ á í ó ú ã õ and capitals) are made from the
  game's letters with the accent drawn over them; ':' and ';' too; œ æ ß « » … fall back to oe ae ss " ... ;
  French spacing (" ?", " !", " :") keeps the mark with its word. Other scripts or symbols:
  `Game.Texts.AddLetter(char, byte[8 * 16] pixels (0 empty, 1-3 the text colors), width 1-8)` (128 extra letters
  in all, ExtFont in the engine: text buffer bytes 0x80-0xFF, escape 0x80 in a mod's encoded text).

Game.Texts.Picture(text, rgba) (ModApi 3.3): a line in the text box's own letters as a 16-pixel-high picture
(the game's font and widths, accented and mods' letters too), for a mod's own boxes that must look like the game's.

## Link's look (Game.Graphics.Link)

```csharp
sealed class LinkSprite
{
    const int SheetSize = 0x7000, PaletteSize = 120;
    string Name, Author, Description; byte[] Sheet; byte[] Palette /*4 mails x 15 BGR555*/; ushort[] Gloves;
    LinkSprite(byte[] sheet, byte[] palette, ushort[] gloves = null);
    static LinkSprite LoadZspr(string path); void SaveZspr(string path);
    int PixelIndex(int tileOffset, int x, int y); uint Color(int mail, int index); LinkSprite WithPalette(byte[], string);
}
Game.Graphics.Link { LinkSprite Original; LinkSprite Current; void Apply(LinkSprite); void Restore();
                            Func<int, LinkSprite> FileLook /*game file 1-3 -> its look on the file select, null: Current*/; }
// true colors (any of 32768 a pixel): Link's body from a sheet laid out like the game's, his sword / shield / items
// from a sheet laid out like their graphics in the game's memory (WRAM 0x9000-0xBFFF, 16 tiles a row)
LinkGraphics { void ApplyColors(ModImage 128 x 448); ModImage ColorSheet(LinkSprite, int mail = 0); void ClearColors();
               void ApplyItemColors(ModImage 128 x 192); ModImage ItemColorSheet(int palette /*sword, shield: 5*/);
               void ClearItemColors(); }
```
`Apply` changes the tiles at once and reloads Link's palette as soon as he is shown (also after a save state).
`FileLook`: the file select shows each game file's Link in its own look (same pose, the file's mail and gloves); the
mod puts the file's look on with `Apply` when the file starts (`Game.Events.Game.FileStarted`). Called every frame of the file
select: answer from a cache (LinkSpriteSwap reads its files' choices on `ModuleChanged` to `FileSelect`).
The engine also reads a .zspr given by `system.linkGraphics` = "file.zspr" in settings.json (the C's LinkGraphics).

## Inventory pages (Game.Items.Inventory) - ModApi 3.11

A mod adds its own page to the inventory, drawn as it likes (texts, its pictures, the game's icons):

```csharp
sealed class QuestPage : InventoryPage
{
    public override string Title => "Quests";
    public override bool IsShown => true;                             // asked each time the pages are counted
    public override void Update(Buttons pressed, Buttons held) { }    // the frames it is shown (L / R / Start are the engine's)
    public override void Draw(UiPainter p, Rectangle area) =>
        p.Text("Find the three pendants", area.X, area.Y, UiTheme.Text);
}
Game.Items.Inventory.AddPage(new QuestPage());
```

- The game's item menu: with a mod's page shown, L / R turn the pages (the game's first), the pagination at the top
  of the menu (the L / R buttons' pictures, the page's title, a mark per page), each turn sliding the pages. On a mod's
  page the game's menu waits; Start closes it. With ItemSwitchLR (L / R hold items) a press of L or R alone turns.
  The mods' items' pages (ModItems) are then turned by the d-pad only. Nothing changes without a mod's page.
- A mod that replaces the item menu reads `Game.Items.Inventory.Pages` (the pages shown now) and turns them its own way;
  `Game.Items.Inventory.DrawPagination(p, cx, cy, unit, page, titles)` draws the same pagination, `Game.Items.Inventory.ShoulderButton(Buttons.L)`
  the button's picture, `Game.Items.Inventory.GamePageTitle` the game's page's name. Enhanced inventory: L / R from the ring.
- The game's own pictures for a page: `Game.Items.ReceiptIcon(item)` (a game item as Link holds it up: 0x24 small key,
  0x32 big key, 0x33 map, 0x25 compass...; decoded from the game's data, its buffers untouched; not swords and
  shields), `Game.Items.DigitIcon(0-9)` (the HUD counters' digits), the other icons of GameItems.

## Item functionality (Game.Items.Functions) - ModApi 3.12

How strong the items are (the randomizers' "item functionality"); all the game's own until a mod changes them, for
every game file until `Game.Items.Functions.Reset()`:

- `PotionHealth` (1/8 hearts, 0xA0 and over: all) and `PotionMagic` (0x80: the whole bar): what a potion gives back
  (red, green, blue: the game's potion modules stop there).
- `CapeDepletion`: the cape's frames per point of magic by magic consumption (null: the game's 4, 8, 8).
- `ByrnaProtects` (its sparks keep enemies and spikes off Link), `CatchFairies` (the bug net), `BoomerangStuns`,
  `HookshotStuns` (a stun taken away does nothing to the enemy).
- `PowderedBubble`: what the powder turns a bubble into (a SpriteId; the game's: a fairy). `CrabPrize`, `StunPrize`... `SpriteId?` (null: the game's). `SilverArrowsOnlyOnGanon`: elsewhere they hurt
  as normal arrows. `Prizes`: a function changing the prizes enemies drop and bushes / rocks hide (0xE0 full magic,
  0xE3 fairy...).

Probe: `PFUNC=1` runs them through the game's own functions (a soldier hit by the boomerang, the hookshot, arrows,
the powder; potions drunk from 1 heart / no magic) and logs the results.

## Shops, rupee bow, universal keys - ModApi 3.13

- `Game.Shops.Wares = place => ware`: asked as a shopkeeper puts out his three items (`ShopPlace`: Room, Area of the
  door, Place 0-2, GameItem the shopkeeper's subtype 7-13). A `ShopWare` (Picture, Price drawn under it in the HUD's
  digits, none when free, CanBuy, Bought, Gone) takes the game's item's place; `ShopWare.Nothing` an empty place;
  null keeps the game's. A copy of a shop's room whose id has the shop's low byte gets a shopkeeper and his items too.
- `Game.Items.Functions.ArrowRupees` / `SilverArrowRupees` / `RupeeQuiver`: the bow paid in rupees once the quiver is had.
- `Game.World.Dungeons.UseUniversalKeys`: one count of small keys for every dungeon of the game, shown and kept outside them; `Count`.

