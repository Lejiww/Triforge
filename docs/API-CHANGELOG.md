# Modding API changes

One section per version of the modding API (`ModApi.Version`). A major version may break mods; a minor one only adds.

## 14.0

- **The API's version is the library's own.** `Triforge.Api`'s assembly version is the modding API's; a mod's library
  records the one it was built with. `Mod.ApiVersion` reads it and can no longer be overridden; the game refuses a mod
  of another major version, or of a newer minor one, when its package is installed and when it loads
  (`ModApi.IsCompatible`, `ModApi.WhyNot`, `ModApi.BuiltWith`).
- **A package goes through the API alone.** A mod whose library references the game's own code (`Triforge.Game`,
  `Triforge.Engine`, the program) is refused when packed, and named in the log when loaded (`ModApi.ReachesBeneath`).
- **`Weapon.Ether` and `Weapon.Bombos`** name the right medallion: their two numbers were exchanged (Bombos is 13, Ether 14,
  as in the game's own damage table).
- **Ids kept by the game**: `Triforge`, `MapEvents` and the system's device names (`Mod.IsReservedId`).
- **Room content.** `RoomObject`, `RoomDoor`, `RoomSprite` and `RoomSecret` are made by their named constructors; the
  bytes the game stores them as are read by `B0`, `B1`... and given by `FromStored(...)` (the constructors taking bytes
  are gone). `RoomBlock.From` / `RoomTorch.From` become `FromStored`. Coordinates are named by their unit: `tileX`,
  `tileY` (8 pixels), `cellX`, `cellY` (16 pixels).
- **`RoomDefinition`**: every field is a property; `CopyLookFrom(room)`, `CopyDestinationsFrom(room)`;
  `Telepathy` becomes `TelepathyMessage` (a `MessageId`), `SpriteSort` becomes `SortsSpritesByFloor`; `TravelHigh` is gone
  (`HoleDestination`, `StairDestination`, `SetStairDestination`).
- **Mod worlds.** An area is named by a `WorldCell` (`new WorldCell(column, row)`, or one of the game's areas for the
  cell at its place) wherever a number was asked: `ModWorld`'s members, `Story.NewFile.StartOutdoors`,
  `ModWorlds.Warp`. A cell's number is still taken.
- **Events with commands.** One book runs at a time, the game's project; a book given while another runs takes its
  place and the log says so. `EventCommand.Say`, `ShowMessage`, `Wait`, `Give`, `SetSwitch`, `ToggleSwitch`,
  `ChangeRupees`, `ChangeHealth`, `CallCommon`, `Comment`; `Scripts.CallCommon(CommonEvent)` (the number form gone).
- **Events renamed**: `World.RoomLeft` is `World.CameOutdoors`; `Player.BeforeDamage` and `Sprites.BeforeDamage` are
  `Damaging`. `DamageArgs.DamageClass` is gone (`BySword`, `ByHammer`, `Weapon`, `IsUnknownSource`).
- **Removed**: `NightLights.Radius` (obsolete since 8.1); the editor's own tables (`OverworldPlaces.OwnSecrets`,
  `OverworldTiles.OwnTypes`, `EventCommands.OwnItemNames`).
- **Screens made for the fingers.** `ModHdScreen.MadeForTouch` (true: the whole screen of a phone, bigger, with a Back
  button; `HasTouchBack`), `UiPainter.Touching`, `UiInput.Drag` (a finger's scroll, in pixels) and `UiInput.Touch`. A
  screen that says nothing is still drawn between two columns of buttons. `UiPainter.Wrap` cuts a word longer than its line.
- `Game.Version` is Triforge's own version, whatever the API's.
- **The open world.** `AreaArgs.WalkedOn` (`World.AreaEntered`: Link walked on into the area with no transition, the one
  he left still in sight: what a mod shows can go on); `Game.World.Overworld.TileAt(x, y)` (the tile at a place of the
  world, in the areas around Link's too).

## 13.0

every sheet named (SpriteSheetId, BackgroundSheetId: no SheetNNN left; DarkWorldCommon4 / LightWorldCommon4 become MountainAnimatedTiles2 / WaterAnimatedTiles2), Graphics.Object by RoomObject or its id's enum (the family number gone), EventBook.MapKey(AreaId / RoomId) (the number form gone), Scripts.CallCommon(name).

## 12.0

names for every number of the game's the API asked (MessageId, SpriteSheetId, BackgroundSheetId, PaletteId, HitBoxShape, RoomLayout, FileField; exits as objects: Exits[RoomId], Add / AddExit give the Exit, AddWarp / Warp / Room.Exit take it; Area.SignMessage a Message).

## 11.0

the rooms by name (RoomId: Game.World.Rooms[RoomId.LinksHouse], every member that took a room's number; a mod's rooms: Rooms.NewId).

## 10.0

a complete game through the API alone (what the GD Editor does, a mod does: its database, maps, rooms and events go through the public API, checked by tools/ApiCheck) - one way to make room content (new RoomObject / RoomDoor / RoomSprite / RoomSecret, the Make factories gone), Game.Edition; tiles and looks (Area.Graphics, Colours, SignMessage, MusicAt / SetMusic, SpriteSetAt, SetLarge, SetPicture, SetBehavior, AddSprite(ModSpriteType); OverworldTiles, OverworldPlaces, GameDataFile, IGameTables); mod worlds as real places (ModWorld.AddSecret, SetMusic, SetBiome, AddSprite(ModSpriteType), AddFluteSpot, MirrorSide, AddWhirlpool, SetTileSize, PixelWidth / PixelHeight; Story.NewFile.StartOutdoors); rewards and people (mod items in chests and gifts: RoomChest(ModItemType), ModItemRegistry.SetGift; ModDungeon.Prize; Effects.DefeatBoss, BossExplosion, BossHeartContainer; PersonLook; Texts.Ask; Shops.Open / OpenInn; Link.Receive(ModItemType); Entrances.Add); screens (title, file select, game over, a mod dungeon's map); every database setting public; the events with commands public (Game.Scripts, EventBook, ScriptEvent, EventPage, EventCommand, CommonEvent, StoryGate, EventCommands); Game.Log; Sound.PlayMusicAt / PlayEffectAt; Data.AssetsFile / Folder; Effects.Tremor; Ui.ShowSelectMenu; Controls.HeldBefore; World.IsOpenWorld, Overworld.ShowTile, Rooms.ShowTile / Enter / WorldX / WorldY, Dungeons.PrizeBitHere / CreateForData, ModWorlds.CreateForData; Graphics.DrawGamePicture / DrawScreenInFront / FitSprites; Events.World.RoomReady (a room's sprites put once it is ready); every version of the game the same for the mods (an area's song set on the Japanese versions, the credits' letters of each version, letters drawn where a version's HUD has kana); Actors.Register(Mod, ModSpriteType), Items.Mods.Register(Mod, ModItemType).

## 9.4

StoryRule.CastleBarrier (the castle's barrier lets Link through).

## 9.3

ModServer.Print (the dedicated server's console) and ConsoleSaid (its say, for a chat), UiScreen.DimsGame (a screen over the bright running game).

## 9.2

operators (ServerConfig.Operators, Player.IsOperator; the console's op / deop).

## 9.1

servers as Minecraft's - ServerConfig (server.json: port, listen address, players, message, password, whitelist, bans, wrong passwords' ban), NetSession.Config / Kick / Logged / Join with a password (a challenge, never sent), ServerQuery / ServerStatus (a server list's status), the dedicated server (Triforge.Server; Peer.IsDedicatedServer, ModServer.IsDedicated / Command).

## 9.0

every mod has a part on the server (Mod.LoadServer, required; ModServer: Share, Send, On, Frame, PlayerJoined/Left) and its player's part follows it (ModContext.Server: ServerLink OnShared, On, Send) - as Minecraft's, the server (alone or hosting: this game) decides the world; Game.Players.IsServer / IsRemote; joining needs the same game and the same mods at their versions (NetSession.RequireSameMods); the time and the weather are the server's.

## 8.11

replays keep Link's track (ReplayRecord.Ghost, GhostTrack; saved beside as .tfghost, sent with ToBytes), ReplayRecord.StartOnly(), Game.Replay.ShowGhost / HideGhost / IsShowingGhost.

## 8.10

Game.Graphics.View (ViewShape: Current, Impose, Release), Game.Replay.Moment(), ReplayRecord.ToBytes / FromBytes, Game.Ui.CloseMenus(); a replay or another player's moment is a foreign game (its saves, autosave, mods' file data, time played and achievements not the player's).

## 8.9

Game.Players (Player, PlayerColor, ShowsLinks: the players' Links on each other's screens), Game.Link.Picture() (ActorPicture).

## 8.8

the game's moments as events (Game.Events.Program, Title, FileSelect, Bosses.Defeated, Menus; World.ChestOpened, DungeonEntered / Left; Player.ItemUsing, BunnyChanged; Text.Closed; Story.Ended; ItemArgs.Source; Sprites.Died for the bosses too), Game.Ui.Title (TitleScreen), Game.Ui.OpenOptions / QuitGame, Game.Version, ModScreen.RunsGame / DimsGame, ScreenInput.Seconds, Actor.Scale / ActorType.Scale (picture and hit box), every number and flag of a sprite as a property (Sprite.Invincible, Harmless, PrizePack, Drop, HitBoxShape...; State, Subtype2, OamFlags settable).

## 8.7

Game.Replay (record, play back: ReplayRecord), UdpTransport (the default transport), INetTransport.SendUnreliable / RoundTrip / PacketLoss, NetSession.SendUnreliable, RequireSameGame, Peer.Differences.

## 8.6

Game.Graphics.Sky.SetRainbow (an HD rainbow), WeatherKind.Blizzard.

## 8.5

Game.Weather.Wind (signed: its way), Sky.Wind negative blows left.

## 8.4

Game.Link.IsSwingingSword.

## 8.3

Game.Sound.PlayLoop (SoundLoop: volume, pan, Stop), PlayEffectFile with a volume.

## 8.2

Biome (Game.World.Areas[...].Biome, Game.World.Biome), ModMenu.Entry; SpriteType.Pictures (SpritePictures, SpriteFrame: a game sprite's pictures by its name, made by the game's code from the player's data, any version).

## 8.1

Game.Events.Time (HourChanged, DayChanged, SeasonChanged) and Game.Events.Weather.Changed, Game.Sound.Ambient, Game.World.Map.IsShown, Game.World.IsOutdoorsOnScreen, Game.Graphics.IsHudShown, Game.Launch.TryGet/Get<T>, ModMenu.Choice by values, OnSaving before a save state, NightLights.Radius obsolete.

## 8.0

the game's codes as enums (SoundEffect, MusicTrack, AmbientSound, AreaId, EntranceId, DungeonId, RoomTag, RoomDoorType...).

## 7.7

sound buses (Game.Sound.CreateBus, SoundBus).

## 7.6

Dependencies "Id>=version" (.tfmod packages).

## 7.5

achievement sounds (AchievementSound).

## 7.4

Game.Launch (7.3: Game.Achievements, ModContext.Achievements).
