# Modding API changes

One section per version of the modding API (`ModApi.Version`). A major version may break mods; a minor one only adds.

## 14.5

- **The panel beside the game** (a second screen, a phone held upright). `Game.World.Map.DrawOnPanel(draw)`: a mod's marks on
  the panel's map of the overworld, with the way from a world point to its place there. The menus of `ModContext.AddMenu` (HD or
  described) can be kept on the panel while the game is played, with nothing to change in them.

## 14.4

- **The HUD where the player wants it.** The options' Video tab has "Spread the HUD" (a wide screen: the magic and the item at the
  left, the counters in the middle, the hearts at the right) and "Move the HUD" (each part put anywhere, with the controller,
  the mouse or a finger). What the mods draw is moved like the game's own, with nothing to change in them: pictures of
  `Game.Graphics.DrawHud` on a part of the game's HUD go with it, the others and each drawing of `Game.Ui.Hud.Add` are parts under
  the mod's name.
- `Game.Ui.Hud.PlaceOf(part)`: where a part of the game's shows now. `Game.Ui.Hud.AddPart(id, name, x, y, width, height)` and
  `Game.Ui.Hud.Add(id, name, draw)` (`ModHudPart`): a part with a name of its own, pictures or a drawing in HD.
  `Game.Ui.Hud.AddFixed(draw)`: a drawing the player does not move. `UiPainter.Moved`, `UiPainter.WhereShown(box)`.
- `Game.Controls.SetMenu` takes up to four inputs held together (it was two).

## 14.3

- **The player's files.** `Game.Ui.Files`: `Choose` (a file the player picks) and `Keep` (one written where they want), with
  the system's own screens on a phone. `Mod.Opens` names the kinds of files a mod opens; `Program.FileGiven` gives it the one
  dropped on the window or opened with Triforge, and `FileGivenArgs.RomFile` the player's own ROM of a version.
  `Game.Ui.ClipboardText`.
- **Faults of the original game** a mod may put right: `Game.Rules.World.Corrected` (`GameFaults`). All of them stay while no
  mod does.
- **Rules of the world.** `Game.Rules.World`: `FightDraws` (the numbers the bosses draw), `NoFlashes`, `DigsForPrize`,
  `ChestGameLastWins`, `SmithsGive`, `MantleMoves`, `LampLights`, `BirdAfterAgahnim`, `SpikeFloorDamage`, `MenuAfterBoss`,
  `PondsTakeOnlyBottles`, `UncleHasSword`, `UncleHasShield`.
- **What Link carries and uses.** `Game.Items.Functions`: `ArrowCapacity`, `BombCapacity`, `RupeeCapacity`, `EndlessArrows`,
  `EndlessBombs`, `DashWithoutBoots`, `BonksNeedBoots`, `ByrnaDepletion`, `HiddenPrizes`, `SecretGives`, `BushSecrets`.
- **How items look.** `ItemLooks.Standing` and `StandingPicture` (an item lying there shown as another),
  `ItemGivingArgs.GivesNothing`, and pictures drawn from the game's data at any time: `HeartIcon`, `MenuIcon`, `ReceiptIcon`,
  `AreaPicture`, `RoomPicture`.
- **Enemies and bosses.** `EnemyRules.CopyingEyegores`, `TerrorpinsWander`, `KodongosGiveUp`, `SetUpNumbersStay`,
  `FlyingTiles`, `GroveRabbitSays`; `BossRules.MoldormEyes`, `VitreousEyesEmpty`; `SpriteType.HurtLike`, `ContactTraits`;
  `Sprite.Untouchable`.
- **Shops.** `ShopWare.Cost` (`ShopCost`: anything but rupees), `Refusal`, `Shown`, `Stays`; `GameShops.HappinessPondSells`,
  `KeeperDark`, `KeeperSilent`.
- **Maps and HUD.** `GameMap.MarksNow` (marks asked as the map shows, with a `MapIcon` or a crystal's `Number`), `BossPicture`;
  `HudDrawings.HeartColor`, `ArrowsPicture`, the magic meter's color; `Inventory.MenuSpeed`, `SwapWithShoulders`.
- **Music.** `Game.Sound`: `MusicByPlace`, `KakarikoMusicStays`, `OverworldMusicAt` (`MusicMoment`), `Recordings`,
  `HasRecording`, `MusicOff`, `ShortFanfares`, `SetEffectOrder`.
- **Events.** `Player.Bonked`, `Player.Reviving`, `World.SignReading`, `Program.WhilePaused`.
- **Screens.** `UiInput.PressedAt`, `HoldsPageUp`; a right click is `Back`; `UiPainter.HintArea` (a line of help the mouse
  presses as its key), `FingerHeight`, `Corner`, `Foot`, `UnderAchievement`, `Text` with a zoom; `ModMenu.Screen` (a line that
  opens a mod's own screen). A mod's page longer than the window scrolls with the controller too.
- **The credits.** `StoryCredits.SetCaption`, `Captions`, `IsFast`, `TellsDeaths`.
- **And** `Game.Link.ForceBunny()`, `PaletteRegistry.GroundColor`, `Game.Rules.World.LinkOnMedallionSign`.

## 14.2

- **A sprite that has lost Link.** `Sprite.LoseLink(frames)` / `HasLostLink`: it wanders, looks for him elsewhere, cannot
  touch him; his blows still reach it.
- **A mod's thing in a bottle.** `Bottle.Hold(mod, what, name)`, `Bottle.Holds(mod)`, `BottleContent.Held`: the game takes
  the bottle for a full one and shows it so; `Game.Events.Player.BottleUsing` when Link uses it. Without the mod the
  bottle is empty. The picture of the bottle on Y follows its content at once.
- **Dark rooms and hidden floors.** `Game.World.Lights.DarkRoomsLit` and `InvisibleFloorsShown`,
  `Game.World.Rooms.DarkRoomLight` (never quite dark); a mod's lights light the dungeons' dark rooms too, in HD, beside
  the lamp and the torches.
- **Whirlpools.** `World.WhirlpoolEntering` (`Cancel` keeps it from taking Link) and
  `Game.World.Map.TakeWhirlpool(area, x, y)`: the whirlpool's passage to any place, of the other world too. Link needs to be
  able to stand or swim there.
- **What guards a sprite.** `Sprite.Unguarded` (a soldier without his shield, a Helmasaur without its mask),
  `Sprite.PullLever()` (a lever pulled from afar), `Sprite.Push(dx, dy)` (moved by something else than a blow, into pits or
  not), `Sprite.IsLookout` (what a soldier sends ahead of him to look for Link: no enemy).
- **A sprite put in the world anyway.** `SpriteType.SpawnAnyway(x, y)`: kept even when its own preparation would take it away
  (King Zora, his flippers sold). A heart, a bomb or arrows spawned outdoors are seen and can be taken.
- **The sword while swimming.** `Game.Items.Functions.SwordWhileSwimming`.
- **The buttons drawn.** `UiPainter.GameButton(button, x, y)`: the player's own button, of the controller, the keyboard or the
  touch screen, wherever the eye looks for it; `UiPainter.Swipe`: a finger swept the screen aside.
- **Fingers.** `Game.Controls.Fingers` (those that are on no button) and `ByTouch` (the game is played on the touch screen).
- **Two texts asked one after the other** are read one after the other, a question included; a command with a number
  (`[Position 01]`) no longer counts as letters when a text is laid out in lines.
- **Long questions.** `Game.Texts.Ask` takes a question of any length: with two answers, it is read first and its last line
  stays above them (it ran into them before).
- **Long titles.** A card of `Game.Ui.Notifications` with a title alone, too long for it, folds it onto two lines.
- **Events.** `World.GroundDug` (the shovel turned the earth over), `Player.FallHurting` (the heart a pit costs),
  `Player.ShieldStopped` (the projectile the shield stopped); `DamageArgs.Attacker` (the sprite that hurts Link).
- **What is thrown is no longer the sword.** `DamageArgs.ByThrown` (a pot, a bush, a stone, a stunned enemy); `BySword` was
  true for them, and no longer is. Medallions, bombs and thrown things now reach the mods' sprites in the extra slots too.
- **Open world.** What Link carries, throws or lets fall over the border of two areas goes on by itself (it hung in the
  air; a big stone kept him from moving).

## 14.1

- **Vibration.** `Game.Controls.Vibrate(strong, weak, milliseconds)` and `StopVibration()`: the controller in the player's
  hands, or the phone. The player's setting (Controls, Vibration) turns it off.
- **Link's pose.** `Game.Link.Pose` (`BodyPose`) and `PoseStep`: the game draws his body in the pose the mod chooses.
- **Every sprite waiting.** `Game.Actors.AreHeld`: drawn, their code not run, as while Link holds up what he found.
- **Swimming.** `Game.Link.Speeds.Swimming`.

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
