# Modding API changes

One section per version of the modding API (`ModApi.Version`). A major version may break mods; a minor one only adds.

## 14.51

- **Players the computer plays.** `Game.Players.AddComputer(color, name)` brings in a Link of his own, and the mod says what he holds (`ComputerPlayer.Held`): a visitor, a rival, a friend who helps. `Link` is his
  `LinkPlayer` once he is in the game, `IsPlaying`, `IsThere` and `Leave()` go with it, `Game.Players.Computers` lists them and `LinkPlayer.IsComputer` tells them from people. The picture, the HUD and the
  menus stay those of the people who play. His buttons are kept in replays and states as the other players' are; he leaves at the title and with his mod.
- `LinkPlayer.Disguise`: another color for a while, for any Link, the first one and a player alone too.
- **One falls, the others stay.** `Game.Events.Player.FallingBelow`, with several players, as one of them falls to the room below: `StaysHere`, and that one alone is gone for `Frames`, then stands beside the
  others with `Health`. `LinkPlayer.FellBelow` says it, `FallOn()` lets everybody fall after all, `GetUp(health)` ends the waiting. `GettingUpArgs.FellBelow` tells it from a last heart.
- **One picture for a scene.** `Game.Players.ShareOnePicture`: no split screen and no camera that stands back, all see what the game's own camera shows, while a mod leads it. Where the players chose one picture
  for all, it glides there and back in less than half a second.
- `Game.Players.InOnePicture`: the players share one picture by their own choice, with a corner for each one's hearts. What a mod draws in a corner asks it first.
- `LinkPlayer.ViewZoom`: how far a player's own picture stands back on a split screen, 0.5 to 1: one who watches can see the whole room, and the others' views stay as they are, and cost no more.
- **Who watches.** `Game.Players.SpectatorControls = false` leaves the buttons of those who are out to the mod, and in one picture for all their corner of it, without their empty hearts. `LinkPlayer.Device` (`PlayerDevice`) is what somebody plays with, `ButtonName` and `DrawButton` say
  and draw a button as their own device has it.
- **The mouse in a split screen.** `Game.Mouse.Over` is the player whose view it is over, and `X` and `Y` are what that view shows there.
- **In one player's view only.** `Game.Graphics.DrawFor(player, ...)`: pictures that show in that player's own view alone. `Game.Players.Viewer` is whose view is being drawn, for a drawing at the window's size
  (`Game.Ui.Hud.AddFixed`, `AddUnder`).
- `LinkPlayer.Picture()`: each player's Link as the game drew him this frame, in his color, whoever's turn it is.
- **The picture hangs crooked.** `PictureScene.Turn(width, height)`: the game's picture turned around its middle by some degrees, 45 at most. `GamePoint` and `Game.Mouse` go with it.
- **The mouse and letters in a retro screen.** `ScreenInput` has `PointerX`, `PointerY`, `PointerIsOver`, `PointerMoved`, `Left`, `Right`, `Middle`, `Wheel` and `Text`. `ModScreen.ShowsPointer` shows the
  system's pointer, `ModScreen.TakesKeyboard` keeps the letters from being buttons.
- **Windows that do not disturb.** `Game.Ui.Windows.OpenQuietly(...)`: as `Open`, without taking the keyboard from the game, nor does a click in it. `GameWindow` is where the game's own window is,
  `IsGameExclusive` says that it has an exclusive full screen.
- **Fixed.** A picture drawn with `InFront` did not cover Link, nor a sprite, where these have colors of their own (a player's color, a recolor, a material).
- **Fixed.** In a picture that stands back (several players far apart), rows of stray signs showed under the console's own lines where no ground is: holes, and what a mod draws behind the room.
- **Fixed.** `Game.Link.Picture()` was too far to the side when several play or the camera stands back.
- **Fixed.** With one screen for all, a camera led by a mod (`Game.Camera.PanTo`, `Play`) did not show: the common camera stayed where it was.
- **Fixed.** With one screen for all, the picture was missing or stood still for some frames as a mod took everybody to a room far away (`Game.World.Rooms.Enter`). The camera goes there at once now instead of
  sliding all the way.
- **Fixed.** A song a mod started with `Game.Sound.PlayMusic` could fall silent at the next door, or begin again: the game loaded the same songs once more. It goes on now until the game starts another one.
- **Fixed.** The HUD was missing in a picture that stands back (`Game.Camera.ZoomTo`) where nothing is above the place.
- **Fixed.** On a split screen, a mod's `Game.Camera.ZoomTo` brought every view nearer to the same player's place. Each view has its own Link in the middle now, and what is drawn over a view is where it belongs.
- **Fixed.** `Game.Camera.ZoomTo(zoom, 0)` takes effect at once now, also while a room loads or right after a saved state: the picture from far away stayed until the room was there, with black around it.
- **Fixed.** `SpritePictures.Frame` was asked for the picture of a soldier's lookout (`Sprite.IsLookout`: of the blue soldier's type, never seen) or for a direction a sprite has not, and wrote an error to `mods.log` each time. It gives null as before and says why once.
- **Fixed.** As a replay starts, `Game.Replay.IsPlaying` is true by the time `Game.Events.Game.StateLoaded` is told.
- **Fixed.** A saved state or a replay's start loaded while Link was between two rooms put the next room's mod sprites into the room loaded. One taken between two rooms came back without them, and without what a mod had its tiles do. What waits for the next room is part of the state now.
- **Fixed.** `Game.Mouse.X` and `Y` were right only for one player, and while the picture was as near as ever. They count the common camera of several players and a picture from far away or nearer now (`Game.Camera.ZoomTo`, `LinkPlayer.ViewZoom`), and the part of the
  window a view has. A replay keeps the place in the world, so it is the same in a window of another size.

## 14.50

- **Attack plans.** `EnemyAttackPhase.Off`: the attack is left out, its settings are kept. `EnemyAttackPhase.MailHelps`: it takes half in the blue mail and a quarter in the red one; `DamageIn(mail)` tells how
  much. `EnemyAttackPlan.ReachesGround`: an enemy that is up in the air strikes Link on the ground too. All three are off unless a plan says so: older plans run as they did.
- **Fixed.** With several players on one device, an enemy's attack plan aimed at the first player only and hurt no other. It goes for the nearest now and hurts everyone in its way.
- **Fixed.** The attacks of an enemy that is up in the air were drawn twice as high as they were.

## 14.49

- **Materials.** `Actor.Material`, or `Material` of its type, of a `SpriteVariant` or of an event's page: an `EntityMaterial` changes how an actor's own pictures are drawn (opacity, hue, saturation, contrast,
  brightness, an effect, a formula for the colors) and nothing else: no palette, no other actor, no behavior. `Actor.ActiveMaterial` is the one in use. `EntityShader.Problem` says what is wrong with a formula.
- `SpritePalettes.SetHueSaturation`, `ClearHueSaturation` and `GradeOf`: a grade for the colors of one of the game's sprites. `Colors.ShiftSnes` does the same to a color.
- **The behavior of another enemy.** `SpriteVariant.BehaviorType`: a variant keeps its own look and moves and fights as another enemy of the game. `NativeType` is the enemy the game then runs, `Spawn` makes
  one, `CanBorrowBehavior` tells what goes together.
- **Attack plans.** New formations (`Cross`, `AlternatingFan`, `GapRing`), the aim and the maneuver `Feint`, `Dodge`, the flight `DelayedHoming`, more pictures, a sound (`AttackCue`), and `TurnRate`, `SeekDelay`,
  `LeadStrength` and `LaunchOffset` for the shots.
- **Events.** `EventPage.Effects` (`EventEffects`: light, particles and a sound that goes on), `Material`, `StandingAnimation` and `Prefab`; `MapPrefabs` has the ready-made objects
  and their pictures.
- **Pictures to draw yourself.** `SpritePictures.WalkAt`, `MotionAt` and `Seen` give one picture of how the game moves a sprite, `HasMotion` says whether it does, `Walk` is an animation for an actor of yours.
  `Sprite.MovesTo` is the way a sprite goes. `ModImage.HasSoftPixels`: some of its pixels are half see-through.
- `GameSound.PlayLoopAt(path)`: a sound file anywhere, on in a loop, as `PlayEffectAt` and `PlayMusicAt`.
- `WeaponSwing.GoOn()`: the weapon's next stroke follows, as if the player pressed the button again.
- **Fixed.** `OverworldMap.GameAreaLook` read past the game's table for the special areas (0x80 and up: the Master Sword's glade, Zora's Domain), so one could pass for another area's look. Each has its own now.

## 14.48

- **The worlds made in the GD Editor, for mods.** `Game.World.Project` lists the maps, the dungeons, houses and caves and the rooms of the game data played, by name or by number. `Map("Misty Hollow")`,
  `Place("Ember Den")` and `Room("Hall")` give null for what it does not have. `CurrentMap` and `CurrentRoom` tell where Link is, null in the game's own places.
- `ProjectMap.AddSprite` and `ProjectRoom.AddSprite` put a mod's enemy, boss or person there, on a tile, as in the game's own places: it appears each time Link comes in. They can be called as the mod loads.
- **Attacks that depend on health.** A phase of an `EnemyAttackPlan` can begin only when the enemy has at most so many percent of its health (`HealthAtMost`), or only while it has more (`HealthAbove`). 0, as
  before: whatever it has. A phase that may not begin is passed over; with none that may, the plan waits. `EnemyAttackSimulation.Advance` takes the health, `EnemyAttackPhase.CanStartAt` asks for it.
- The event command `if` has a new condition, 21: an enemy has at most so many percent of its health (this event's, the selected one or another event's).
- **Materials.** `Actor.Material`, `ActorType.Material` and `SpriteVariant.Material`, an `EntityMaterial`: an actor's pictures see-through, in other colors (`Hue`, `Saturation`, `Contrast`, `Brightness`), with an
  effect (`EntityPixelEffect`: a pulse, a ghost, a white shape) or by a formula of one's own (`Shader`, checked by `EntityShader.Problem`). Only that actor changes, not those that share its palette. Null gives it
  back as it was. For sprites and effects, not for Link nor the HUD.
- **An enemy that behaves as another.** `SpriteVariant.BehaviorType`: a soldier that moves as a Stalfos, with its own pictures, place and figures. `SupportsBorrowedBehavior` and `CanBorrowBehavior` say which ones may,
  `NativeType` what it is made as, `Spawn(x, y)` makes one appear.
- **Fixed.** `Sprite.MaxHealth` of an enemy of the game could be what the one before it in its slot had left.
- **Fixed.** An event's enemy with the game's own behavior came back at once after it was beaten. It stays gone until Link comes to the map again.

## 14.46

- **The game in a scene.** `Game.Ui.Stage.Show(scene)`: a `PictureScene` says where the game's picture goes in the window (`GamePlace`) and draws what is around it or over it (`Draw`, a `UiPainter`): a
  tracker beside the game, a frame, the room of a streamer's camera. The game takes the shape of its place unless `TakesShape` is false. `Hide()` gives it the whole window again.
- **Windows beside the game's.** `Game.Ui.Windows.Open(title, width, height)`, on a computer (`AreSupported`): a `ModWindow` that shows pixels (`Show`), tells when the player makes it larger, clicks
  in it or closes it (`Resized`, `Clicked`, `Closed`), and where it is (`Place`), to open it there the next time.
- **Pages for a browser of this computer.** `Game.Ui.LocalPages.Open(port)`: a `LocalPage` with files (`Put`) and words every page open hears at once (`Say`, by `/live?what=NAME`): what a streaming
  program shows as a browser source. On this computer only, unless the player opens it to the home. A page only shows: what comes from it is never read.
- `HdPicture`: a picture in all its colors that a mod writes pixel by pixel, whole or in parts, drawn by `UiPainter.Picture(picture, dest)`.
- `Game.Rules.World.LampLights` is asked outdoors too, for the light of Link's lamp in the storm the story opens with, drawn by Triforge or by a mod's sky: a mod can take it away.
- The keys at the foot of a screen know `"Select"`, which `UiInput.Select` already told.

## 14.45

- **Link's health, before it changes.** `Game.Events.Player.HealthChanging`, up or down, whoever changes it: a hit, a fall, a heart, a potion, a fairy, a new container, or a mod by any way it has.
  `Change` can be changed, `Cancel` keeps his health as it was. `IsHealing`, `IsByMod`, `FillsAll`, `NewHearts` and `IsWaitedFor` say what it is.
- **Players who watch.** With several players in one file, `Game.Events.Player.GettingUp` comes as one of them is about to stand among the others, after their last heart or as they come into the game:
  `StaysOut` and they are out. They watch the others until the end: L and R go to another player, the cross looks around the whole room or area, Y shows a place to everybody. `LinkPlayer.IsSpectator`,
  `Watched`, `Watch()` (out at once) and `GetUp(health)` (standing again).
- `Game.Players.StayTogether`: on several devices, the players take the same doors together, as around one screen. For a rule whose figures must be the same for all.
- `Game.Players.HaveViews`: each player of this device has a view of their own.
- **What was played with what.** `Game.Mods.Fingerprints`: each mod that runs, its version and a print of its code. `Game.Data.Fingerprint`: the same for the game data.
- `ModFileData.WasPlayedWithout`: the game file was saved without the mod since it last kept something there. `ModFileData.IsOwn`: false in a replay and in a game joined on another device.
- `ModMenu.Choice` also takes what each choice does, `(value, name, help)`: it shows beside the list as the player goes through it, then under the line's own help for the one in use.
- `Game.Story.StartAgain()`: Link begins again from his starting point, as after a fall, without one: nothing is saved nor counted. For a mod that changes where the story is as a file begins.
  What the game's own achievements ask for and that such a change gave is not won by it.
- `UiPainter.Larger(times, draw)`: what is drawn there is so many times larger, its letters drawn at that size.
- **The end of a dungeon, in a scene.** `Cutscene.Victory(frames)`: its tune, the hearts and the magic filled up, the turn with the sword, the sword held up, wherever Link is, all the players' Links with
  him. When the game plays its own just then, that one is it. The steps that follow can open a page over it.
- `Game.Sound.PlayMusicAfter(track)`: a track that starts by itself once the one heard has ended, under a page too. What follows a tune that is played once.
- **Each player their own weapons and moves.** With several players, a mod's weapon (`ModWeapon`), its charge and its combo, and a move of a mod's (`LinkMove`) are of the Link whose player asked for them:
  before, only the first player had them, and one blow was everybody's. The cards of the perks and the companions' order button answer to any of the players. Nothing to change in a mod.
- **Lift things from anywhere.** `Game.World.Lift(x, y)` takes a bush, a rock, a big rock, a sign or a pot off the ground and gives a `LiftedThing`: `MoveTo`, `Throw`, `ThrowAt`, `Drop`, `GiveToLink`. `CanLift` asks before.
- `Game.Events.Player.Lifting`: Link takes hold of something; `CanLift` can be changed for this one thing, whatever gloves he wears.
- `Game.World.Graves.Push(x, y)` slides a gravestone aside from anywhere, `Stands` tells whether it is still in its place.
- `ToolWork.SuperBombWalls`: a tool opens the Pyramid's crack without a Super Bomb. `ToolUse.AlreadyDone`: what was so before (a torch that burns, a peg driven in, earth dug up).
- **Fixed.** A mod's bomb did not open the hidden caves outdoors. Tools lit and put out torches of a room's other floor. `Dig` in the digging game gave none of its prizes. With several blocks of the
  Cane of Somaria, a switch came up when one of two blocks on it went away. "Soft shadows" drew a shadow under what gives light itself: fireballs, fire bars, antifairies, sparks.
- **Attack plans: looks, flights and moves.** A phase of an `EnemyAttackPlan` has pictures of its own (`Art`: slash, bite, claw, fire, ice...), its shots fly straight, turn toward Link, come back or zigzag
  (`Flight`), or turn around the enemy (`AttackFormation.Orbit`, `OrbitRadius`, `OrbitSpeed`). `AttackPhaseKind.Maneuver` moves the enemy for a moment (`Maneuver`, `SpeedVariation`) and gives it back to its own way
  of fighting; `Shielded` keeps it from harm meanwhile. `MeleePattern.Bite` and `Claw`. An enemy that a plan or an event drives shows its own walking pictures, the way it goes.
- The event command `stamp` changes a part of the map for good (`EventTileStamp`).
- A guide: [What items do](wiki/What-Items-Do.md).
- Corrected: `Player.ItemUsing` and `ItemMenuClosed` told another item than the one on Y for most of them. `Game.Version` gave the API's number, not Triforge's.

## 14.44

- **Players anywhere in the world.** Each player of a file may be in a place of their own: another area, another dungeon, the other world. `Game.Players.Links` holds those who are where `Current` is, and
  `Game.Players.Elsewhere` the others (`PlayerElsewhere`: `Number`, `Color`, `Name`, `Head`, `Health`, `Magic`, `Place`, `Room`, `IsIndoors`, `IsDarkWorld`, `Dungeon`, `ModDungeon`, `X`, `Y`, and `MapX`, `MapY` on
  the world's map). It is for what is shown, never for what the game does. `LinkPlayer.Number` is the player's own wherever the others are: it is not a place in `Links`.
- `Game.Players.GoTo(number)` takes this device's player to another one, wherever they are, and `CanGoTo(number)` says whether he can now, or why not (`PlayerReach`).
- The items of the GD Editor's Item Maker: what one shows at the hand and where it hits (`ItemFlair`, `ItemBurst`), and the ally it calls (`ItemSummon`, `AllyAbility`).
- `Companion.Scale`: a companion's size, its picture and its hit box together. `CompanionRegistry.Add(mod, id, name)`: a companion that a mod or a game made with the GD Editor owns.

## 14.43

- **Two fingers on every map.** Triforge reads a pinch and a sweep of two fingers up or down (a floor of a dungeon) the same everywhere: on its own maps, and for the mods. A mod's screen has them in
  `UiInput` (`TwoFingers`, `Pinch`, `PinchFrom`, `PinchTo`, `FloorSwipe`); one that isn't made for touch and doesn't look at them gets the wheel's turns and Up or Down.
- `LowerScreenDrawing.OnFingers` (`LowerScreenFingers`): a page of the lower screen that is dragged, pinched or swept. `DrawAgain`: it is drawn with every picture while something on it moves.

## 14.42

- **Several players in one file.** Triforge plays with two to four Links: on one computer, or each on their own device on the same network. `Game.Players.Links` gives them all (`LinkPlayer`: `Number`,
  `Color`, `X`, `Y`, `Facing`, `Floor`, `HitBox`, `Health`, `Magic`, `IsDown`, `DistanceTo`), `Current` the one `Game.Link` is now, `Nearest(x, y)` the closest one standing. One player alone: a list of one.
- `LinkPlayer.Do(link => ...)`: anything `Game.Link` can do, for that one. In an event about Link, `Game.Link` is already the one it happens to: a mod that knows nothing of this keeps working.
- With the game's limits lifted (`Game.Link.Limits`), each player has their own hearts and magic, and the hearts past the first two rows show in every HUD layout, one player too: some of them were on
  the other side of the picture with the hearts at the left.
- **Every player on the maps.** The game's maps show all of them, each a head or a spot of their color: the world's, the flute's, the dungeons', the lower screen's, and those the engine draws for a mod's
  world or dungeon. For a map a mod draws itself: `LinkPlayer.Head` (their head, 16 x 16, in their color) and `LinkPlayer.Room` (the room they are in; in a big room, the part of it under their feet).
- On one screen for all, the camera stands back by itself as the players spread out (`Game.Camera.Zoom` says how far), and comes back as they gather. A mod's own `ZoomTo` still counts: the farther of the two shows.
- `GameShortcut.Talk`: what a player presses to talk to the players of the other devices.
- **The other players' buttons.** `Game.Events.Input.ReadOther` gives what each other player presses, once a frame each (`InputArgs.Player` says who, `Held` can be changed); `Input.Read` stays the first
  player's. `LinkPlayer.Held`: what one of them holds now. `Player.ItemUsing` is raised for every player, with their own item.
- `LinkPlayer.Name`: the name a player goes by on the same network, the one they wrote or their device's; empty around one screen, where the color tells who is who.
- `InputArgs.MapButton`: of the buttons held, the one that opens the map for that player. X, or Select while X uses an item ("Items on L and R"): a mod with its own map asks this, never X.
- **The fourth item on a button of its own** ("Items on L and R"): `GameShortcut.FourthItem` and `Buttons.FourthItem`. X is then the map's again. A mod that takes every button away (`Held = Buttons.None`) takes this one too.
- **A mod that is a game of its own** (guide: A game that is not Zelda's). `Game.Ui.Title.StraightToFile`: the game goes straight into a file, with no title nor file select. `Game.Ui.Title.ToFile`: the same from a
  title the mod draws. `Game.Sound.GameOff`: nothing of the original is heard, only what the mods play. `ModContext.KeepState`: a block of bytes of the mod's in the save states, the rewind and the replays.
- **The lower screen, drawn by a mod.** `Game.Ui.LowerScreen`: `Items`, `Map` and `Status`, each with `Replace` and `Restore` (`LowerScreenDrawing`: its painter, its place, what a touch does); `IsShown`, `HasStatus`.
- **Enemies that attack another way.** `Game.Sprites[type].Combat` (and `SpriteVariant.Combat`, `EventPage.Combat`): an `EnemyCombatSettings`, with how it moves (`Tactic`) and an
  `EnemyAttackPlan`: phases of shots, strikes and rests, the same the GD Editor makes (`EnemyAttackPlan.Preset`, `Shared` for those several enemies use).
- `SpriteVariant.GiveTo` (a sprite already on the map becomes that variant), `Of`, `Register`, `Find`, `ClearNumbers`.
- `SpritePictures.Play` and `Hold` give a look that plays an animation of the game's or holds one of its pictures; `IActorAnimation` says when it is over. `SpriteFrame.Graphics`, `Direction`, `Colors`.
- `EventBook.DoorGroups` (`DoorGroup`), `TileLook.IsOfArea`, `IsHere`, `Behaviors.BodyFrom`, `new Tool(id, name)`, `Game.Graphics.SpriteSheet`, `SpriteColors` and `Palette(asset, first, count)`.

## 14.41

- **A mod's picture in the place of a game's one is under the rain, the mist and the darkness as that one is.** Looks (`Look`, `Recolor`, `DrawGamePicture`, the pictures imported in the GD Editor), `Game.Link.BodyPicture`
  and `Body`, and companions stayed bright in the storm of the beginning and in Misery Mire's rain, which passed behind them.
- `PictureStyle.Blended`: the same for a picture a mod draws by itself. Off by default: it keeps its own colors, as a light does.
- **`DrawWorldStanding` and `PictureStyle.Stands` count Link's feet where they are** (24 below `Link.Y`, as the game does; it was 16): what stands up to 8 pixels behind his feet was drawn over him.

## 14.40

- **What mods put in a room shows in its copies too.** `Room.ShowsWhatIsPutIn`: a mod's room that is another one under a number of its own (a part of a joined floor, say) shows the tiles, patches, looks,
  pictures, recolors, Tiled maps, spots and puzzles that mods put in that one, before or after. Nothing else is shared: chests, keys, doors, flags and saves stay its own. `Room.StandsFor` does it by itself.
- `RoomThing.Room` and `Id` name that room, so an id kept in a puzzle is the same with and without the mod that joins the rooms.
- A puzzle in a joined floor was solved twice when the shutters of the floor's other rooms moved just then (14.38 and 14.39): it stays solved now.

## 14.39

- **The two levels of a room told apart.** Blocks, torches and floor plates at the same place on two levels, one over the other, are different things now: `RoomThing.Layer` (0 the upper one, 1 the lower
  one), and an `Id` that ends in `,1` on the lower one (`"plate 12:20,30,1"`). Ids of the upper level are as before.
- `Game.World.Rooms.FindThing(id)` finds a thing by its id. An id without a level, as 14.38 gave it, still finds what is at that place: the upper one first, then the lower one.
- `PuzzleInput.Plate`, `Torch`, `BlockMoved`, `BlockOn`, `AnyBlockOn` take a level as their last argument. Without one, a thing on either level counts (14.38 looked at the first alone).
- A spot with `Spot.OnFloor` answers only to blocks and torches of its own level, and is remembered by it. `RoomPlateNow.Under` and `Game.World.Spots.WhatIsOn` tell the blocks of the two levels apart too.
- A plate of the game with one of the room's blocks pushed onto it stays in `Game.World.Rooms.Plates` and counts as held down (14.38 lost it).
- `RoomBlock` and `RoomTorch` keep the lower level (`Y` 64 to 127) as a room is written: a copy of a room of the game had such a block on the upper one. `Room.Bring` brings them too.

## 14.38

- **Puzzles of a room.** `Game.World.Puzzles`, `Puzzle`, `PuzzleInput`: torches, floor plates, blocks, beaten enemies, spots or a mod's own condition; all, any or so many of them (`Needs`).
  Once solved it opens single doors (`OpensDoors`), starts an event of the Story Studio (`StartsCommonEvent`, `StartsEvent`) and, with `Remembers`, stays solved in the game file
  (`GameScripts.SavedValues`, key `"Puzzle:"` and its id). Events `PuzzleSolved`, `PuzzleUndone`.
- **The things of the room Link is in, told apart**: `Game.World.Rooms.Blocks`, `Torches`, `Plates`, `Doors`, each with an `Id` that stays. `RoomDoorNow.Open`, `Shut`, `Release`: one shutter or one
  lock by itself. `Game.Events.World.Unlocking`: a mod may keep a lock shut.
- **Things that answer to Link.** `ModContext.AddSpot` (`SpotKind`, `Spot`, `SpotGroup`): plates and switches with their own causes, conditions, effects and looks, placed anywhere, counted in groups.
- **What strikes.** `Game.World.Blows` (`Blow`, `BlowKind`), `Game.Events.World.Struck`: Link's weapons and items, a mod's tools and weapons, companions. Also `BlockPushed`, `BlockRested`, `Stepped`,
  `GroupChanged`.
- **Why something didn't start**: `Game.World.Spots.Trace`, `LogsTrace`, `Tell`, `Game.Events.World.Traced`. `Game.World.Spots.WhatIsOn` tells what stands on a place: Link, a block.
- **Events with commands** start when hit (`EventTrigger.Hit`, `EventPage.HitBy`), stepped off, with a block on them, or when the enemies are beaten. `Game.Scripts.StartEvent` starts any event of the map.
- **Seven more ready traits**: `Charging`, `Shielded`, `Summoning`, `Splitting`, `Bursting`, `Thieving`, `Draining`, and the parts they are made of (`Trait.RushSpeed`, `Shield`, `Summons`, `SplitsInto`,
  `BurstDamage`, `TakesMagic`, `TakesRupees`...), in data files too.
- **A piece of a room with all that is in it**: `Room.Bring` brings chests with their contents, torches, blocks and pots as real ones, in the look of their room.

## 14.37

- **Any tiles in any room or area.** `TileLook` says where a tile's drawing and its colors come from: an area, a room, or a tile set and a palette by number (`Of`, `Dungeon`), the colors
  from another place (`WithColorsOf`), another row of the palette (`WithPalette`) or a rule of the mod's (`WithColors`). As text: `ToString`, `Parse`, `TryParse`. All its tiles as a picture: `Sheet`.
- **A look for a part of a room**: `Game.World.Tiles.SetLookInRoom`, `LookInRoomAt`. Outdoors `SetLook` takes a `TileLook` too, `TileLookAt` tells it.
- **A look for single pieces of a room**: `RoomObject.Look`, `RoomDoor.Look`, `RoomDefinition.Floor1Look`, `Floor2Look`, `LayoutLook`. `Game.Graphics.RoomDrawing` shows them.
- **Pieces of ground from anywhere.** `TilePatch` (`OfArea`, `OfRoom`, or laid tile by tile), put down with `Tiles.SetPatch` outdoors and `SetPatchInRoom` in a room, also one Link isn't in of a joined floor.
  The ground does what those tiles do where they come from.
- **Bushes, pots and rocks brought along stay what they are**: cut, lifted, thrown, bombed, dug up, in a room as outdoors, and back when Link comes again. `TilePatch.LooseAt`, `SetLoose`, `ClearLoose`
  (`LooseKind`) make any tiles such a thing or no longer; `Hide` puts something under it.
- **Blocks and torches with a look**: `RoomBlock.Look`, `RoomTorch.Look`, at rest, sliding and lit. A pot or a bush under another look is carried in that look.
- **Changing single tiles**: `Tiles.SetTile` (a map tile everywhere or in one area), `Tiles.SetTileInRooms` (a tile of a tile set's rooms), and for one look alone, copies and new tiles
  `TileLook.WithTile`, `WithTileColors`, `TilePicture`, `FirstFreeTile`. Tiles drawn by the mod: `TilePatch.OfPicture`, in any colors, moving. `TilePatch.OfTile`, `Paste`.
- **`Player.ItemUsing` for X, L and R too**, the items a player puts there in the item menu: `ItemUsingArgs.Item` is the button's, `Cancel` keeps that button from the game. Before, it was raised for Y only.
- **The light of the houses' windows.** `Game.Graphics.HouseWindows`: its `Color`, how far it leans (`Lean`), how strong it is (`Strength`), and how much of it comes in by each window (`Share`), for the sun
  of a mod that makes the hours pass.
- **A new game file made while another is played** (the options, "New game with what you won"): `Game.Events.FileSelect.FileCreated` is raised for it too, and `ModFileData.IsNewFile` is true the first time it is
  played. It is now true as well for a file named on the file select, then played after Triforge was closed. Before, such a file was not a new one for the mods.
- **Pendants and crystals together** in the item menu: `Game.Items.Inventory.PrizesTogether`, for a game where they come in any order.
- **A mod's controls on a phone.** The player can put a button on the touch screen for any control of `ModContext.AddControl`. `ModControl.IsOnTouchScreen` tells whether there is one: without it, nor a controller, a phone has nothing to press for that control.
- **The world in a mirror** (the player's options "Mirrored Light World", "Mirrored Dark World", "Mirrored dungeons"): `Game.Camera.IsMirrored`. Nothing to do in most mods. Places, buttons and pictures are given and taken as ever; a map a mod draws can turn around with it.

## 14.36

- **Link in parts.** `Game.Link.Shown` (`LinkShown`) tells the pose and the step the game shows him in, and where. `Game.Link.HiddenParts` (`LinkParts`: `Body`, `Held`, `Shield`, `Ground`) leaves out
  only what a mod draws itself, and `Game.Link.BodyPicture` puts a body of the mod's own in its place, between his sword and his shield as the game sorts them.
- **Link drawn whole.** `Game.Link.Body` (`LinkBody`, `PosePictures`): one picture for each pose instead of a head, a body and arms, of any size, with as many frames as wished, at their own speed or in
  step with the game's. Different ones while he stands, walks or runs, with a shield and without. `ModContext.LoadLinkBody` reads it from a drawing of Aseprite, whose tags are the poses, or from a PNG with a
  `.json` file, again each time it is saved. `LinkBody.SaveTemplate` writes all of his poses put together, to paint over. `ModImage.SavePng`.
- **While Link is hidden** he goes on blinking down after a hit, and his sword goes on reaching where it points. Before, both stood still until he was shown again.
- **His shield's side.** `Game.Link.ShieldSide` and `PlayerCharacter.ShieldSideWhen`.
- **What the ground is, anywhere on a joined floor.** `Game.World.Tiles.BehaviorAt(x, y)` is right in all of its rooms. Before, only the room Link was in counted. `BehaviorAt(x, y, floor)` asks about the upper or the lower floor.
- **Try something and put it back.** `Game.Replay.Try()` puts the player's game aside until `GameTrial.End`; `Remember`, `PutBack` and `Again` go back within it. Nothing of it reaches the save.
- **Reading the picture.** `Game.Graphics.ReadGamePicture()` and `ReadWindow` give a `ScreenCopy`: its colors, an average, a `ModImage` of a piece, a PNG.
- **Beside the HUD.** `Game.Graphics.DrawBesideHud` and `HudSide`: the space a wide picture has left and right of it.

## 14.35

- **Companions in the water.** They swim after Link: people of the game and second Links with their own head on Link's swimming body, turning the way they swim (seven the game has no side or back view of got one), others with pictures of their own
  (`Companion.SwimLook`, `PersonLook.HeadRows`). `Companion.InWater` (`CompanionInWater`: `Swims`, `StaysDry`, `Hides`), `IsSwimming`. One who falls there can be helped up there.
  Before, they were out of sight while Link swam; one without such pictures still is.
- **Down a ledge** they jump after Link one by one. Before, they all stood at its foot at once.
- **Behind Zelda or the old man.** Companions line up behind whom the game has follow Link, and are drawn before or behind them by where they stand: `Game.Companions.BehindFollower`,
  `Game.Link.FollowerNow` (`FollowerPlace`).
- **While Link stands still** companions do what a mod gives them (`Companion.Idles`, `CompanionIdle`): stroll, look around, look at Link, hop, chat, nap, or anything of its own.
  `IdleAfter`, `IdleRest`, `Strays`, `ChooseIdle`, `StartIdle`, `StopIdle`, `Idling`, `FindIdleSpot`, `IdleSpot`, `CompanionClass.Idles`. Without any they stand, as before.
- **May this be hit?** `Sprite.IsFairTarget` and `IsFairTargetFor(Weapon)`: false for people, shots and what only belongs to a boss's fight, such as Ganon's trident.

## 14.34

- **What items do, from anything.** `Game.Tools` (`Tool`, `ToolWork`): the hammer, fire, ice, the shovel, a bomb, a dash, the gloves, the boomerang, the hookshot, the powder and the
  sword, used by a mod anywhere, by anybody. They drive in pegs, light torches and put them out, dig, open cracked walls and floors, burst rocks, shake trees, turn switches, hit enemies
  and bring what lies there. `ModContext.AddTool`: a mod's own. `ModWeapon.Tool`, `WeaponStroke.Tool`, `CompanionAttack.Tool`.
- **Link's actions by code.** `Game.Link.Dash`, `StopDash`, `SpinAttack`, `SwingSword`, `Use(ItemId)`, `Dig`, `CanAct`: without the button and without having the item.
- `Game.Events.World.PegPounded`, `TorchChanged`, `ToolUsing`, `ToolDid`. See [What items do](wiki/What-Items-Do.md).

## 14.33

- **Big files and folders of the player.** `Game.Ui.Files.Choose(title, kinds, file => ..., foldersWith)`: a file of any size, or a folder, given as a `PlayerFile` that is read where it is
  (`Open`, `Length`, `IsFolder`). On every system, phones too. The choice that gives the bytes is unchanged, for small files.
- **Archives.** `PlayerFile.Unpack(folder, place, done)`: takes files out of a .zip, .7z, .rar or .tar, or out of a folder, beside the game; `FileUnpacking` tells how far it is (`Progress`),
  what went wrong in words for the player (`Error`), and stops it (`Cancel`). The folder appears once it is whole, and nothing is written outside it. `PlayerFile.FromPath` for a file in the mod's own folder.
- **Dropped on the window:** folders and files of more than 64 MB are given too. `FileGivenArgs.File` reads them; `Bytes` is empty for those.
- `ModContext.OpenFolder`: shows a folder of the mod's in the window the system has for files.
- `ModMenu.RemadeWhen`: a page whose lines come and go while it is open. `ModMenu.Close`.

See [Data files](wiki/Data-Files.md).

## 14.32

- **Loot tables.** `ModContext.AddLootTable` (`LootTable`, `Game.Loot`): what may drop, how often, and from where (`LootSource`). Things (`LootThing`) are the game's items, a mod's,
  creatures, perks or a mod's own; rarities (`LootRarity`), luck, tables in tables. See [Loot tables](wiki/Loot-Tables.md).
- **Weapons of a mod's own.** `ModContext.AddWeapon` (`ModWeapon`, `Game.Weapons`): a picture and strokes (`WeaponStroke`: slash, thrust, slam, spin, lash, or any path), one after another,
  charged and dashing ones, on a button or in the item menu (`WeaponItem`). `DamageArgs.OwnWeapon` and `Swing`. See [Weapons of your own](wiki/Weapons-of-Your-Own.md).
- **Quests.** `ModContext.AddQuest` (`Quest`, `QuestStep`, `QuestGoal`, `QuestPlace`, `Game.Quests`): goals that count by themselves, shown on the HUD and the map, with a page for them.
  See [Quests](wiki/Quests.md). `ModWeapon.Equip`, `Companion.Join` and `Quest.Start` called while a mod loads are for every game file, once.
- **Companions.** `ModContext.AddCompanion` (`Companion`, `Game.Companions`): they follow Link through doors, fight, take orders and can be helped up. Classes, also a mod's own
  (`ModContext.AddCompanionClass`, `CompanionClass`), attacks (`CompanionAttack`), tactics, scripts, and what they know about an enemy (`EnemyGuide`). Enemies choose between them and Link.
  `LinkLook`: Link's pictures in other colors. See [Companions](wiki/Companions.md).
- **Random floors.** `ModContext.AddRandomFloor` (`RandomFloor`, `FloorRoom`, `FloorShape`, `RandomFloorPlan`, `Game.Floors`): floors that differ each time, of rooms the mod makes, in many shapes,
  with doors, keys, open halls and a map. `RandomFloor.Dungeon` has a floor's own keys, map and compass. See [Random floors](wiki/Random-Floors.md).
- **Mods working together.** `ModContext.Offer`, `OfferEvent` and `Ask`; `Game.Mods.Get`, `TryCall`, `OfferedBy`, `IsRunning`, `Event` and `Change`; `ModBridge`.
  See [Mods working together](wiki/Mods-Working-Together.md).
- **Bigger cutscenes.** `Cutscene.Together`, `Meanwhile`, `Ask`, `Skippable`, `Safe`, `Bars`, `Fade`, `Caption`, `Emote`, `Jump`, `At`, `AtBeat`, `Over`, and `SceneActor`: Link, people,
  companions, enemies or a mod's own as actors. `Game.Cutscenes.SkipButton`, `Skip`. See [Story and cutscenes](wiki/Story-and-Cutscenes.md).
- **Tiled.** `TiledTileset.Load`, `Image`, `ImageOf`, `AnimationOf`, `TileAt`, `ShapesOf`, `BehaviorOf` with the shapes drawn on a tile; `TiledLayer.Opacity`, `Tint`, `OffsetX`, `OffsetY`,
  `CellAt`; `TiledObject.IsEllipse`, `Contains`. They work outside a running game too. See [Tiled and Aseprite](wiki/Tiled-and-Aseprite.md).
- `Game.Events.Input.Player`: buttons a mod presses in the player's place, before a replay or a bug report keeps them.
- `Behaviors` and squads stand still while a menu or a text is open.
- `Sprite.IsShot` is false for what a trap of the room makes, such as Stalfos that drop.
- Helmasaur King keeps his place in another room, and may have more health than his own.
- A room's type starts once Link is through the door, not in it.
- `Game.World.ModWorlds.Warp` and `Game.World.EnterEntrance` out of a dungeon keep its small keys, and its room as Link leaves it.

## 14.31

- **A mod for the original game only.** `Mod.OriginalGameOnly` (`originalGameOnly` in mod.json): with `true` the mod stays off when a hack
  (Parallel Worlds) is played; the launcher and the log say so. See [How a mod works](wiki/How-a-Mod-Works.md).
- **The card of an achievement is at the right now**, under the HUD, and smaller. `UiPainter.UnderAchievement(y, left, right)`: the height of what a
  mod draws between these two, lower while the card is over it; `UnderAchievement(y)` stays for what is in the middle.
- In Parallel Worlds `Dungeon.Map` has no floors: its dungeons have no map. Its shovel is an item of its own, with the flute: `Game.Items.Shovel`.
- **Pictures that stay still with motion smoothing.** `Game.Graphics.DrawBackdropStill`: a backdrop that keeps its place on the screen in the
  pictures between two of the game's frames too (land far below, a sky). `DrawWindowInFront`: a window in the room onto such a picture.
- Sprites that work anywhere: a Geldman, Leever, Blob, Wizzrobe and StalfosKnight have their own graphics too, and a pot Link lifts near a
  foe keeps the place's.

## 14.30

- **Perks.** `ModContext.AddPerk` (`Perk`): something that makes Link better, made of parts (`PerkPart`) any mod can change, add or remove, also while he has it. Ready parts:
  `NumberPart`, `BlastPart`, `OrbitPart`, `StatusPart`, `HealPart`, `DecoyPart`, `DashPart`, `BeamPart`, `CatchPart`; others are a mod's own code. `ModContext.AddPerkSet` (`PerkSet`): the
  perks of a run and the choice of cards, with a look and rules of the mod's own. Kept in save states, and in the game file if wanted. See [Perks](wiki/Perks.md).
- **Numbers perks change** (`PerkNumber`, `Game.Perks`): damage, luck, push, speed, magic, reach... `ModContext.AddPerkNumber`: a mod's own.
- `DamageArgs.Sword`: which kind of sword blow it is (`SwordBlow`). `DamageArgs.Perk`, `PerkPart`, `Cuts` and `IsLucky`.

## 14.29

- **Health bars.** `ModContext.AddHealthBars` (`HealthBars`): for all enemies, only bosses, the one attacked, or a rule of the mod's own (`BarsFor`); over the enemy or in a list at
  a side of the screen, which Move the HUD moves (`BarsPlace`); with the parts the mod picks (`BarPart`: name, health, elements, effects, crown, banner, or its own). `AddOptions`
  gives the choice to the player, `Draw` draws them another way. See [Fight screens](wiki/Fight-Screens.md).
- `ModContext.AddDamageNumbers` (`DamageNumbers`) and `AddWaveCounter` (`WaveCounter`). `FightIcons`: small pictures. `Sprite.MaxHealth`, `Trait.Element`, `Trait.Icon`,
  `Element.Icon`, `StatusEffect.Icon`, `StatusEffect.IsGood`.
- **Results.** `ResultsScreen`: a `ScoreCard` on a page, with more lines and buttons. `Scoring.ResultsAfter` and `Scoring.Results`: it opens by itself. `ScoreCard.BestBefore`.
- **A page for a shop.** `ShopPage`, `Game.Shops.OpenPage`; `ShopOffer.Picture`, `Description`, `Stock`.
- **Depth.** `PictureStyle.FootY`: where a picture stands, whatever its height and size; `PictureStyle.Stands`: among the game's sprites too.
- **Events of a mod's own.** `new GameEvent<T>("MyMod.Something")`, `Raise`, which also raises the game's events.
- `ItemGivingArgs.Source`, `PickingUpArgs.Room` and `Area` can be set. `Game.Graphics.SpritePalettes.ColorsSet`: the colors a mod has set, read back.
- `Sprite.Maker` and `IsShot` are right for shots put there with `SpriteType.Spawn` or by a trait.

## 14.28

- **Fight scores.** `ModContext.AddScoring` (`Scoring`, `Game.Scorings`): what Link does in a fight is counted (`FightTally`: time, hits taken, hearts lost, attacks and how many landed,
  combos, shots blocked, enemies beaten, weapons used, and a mod's own counts), rules (`ScoreRule`, ready ones or a mod's own) turn it into points, and the points into a grade.
  For waves (`WaveSet.Scoring`), a room (`Room.Scoring`) or any other fight (`Scoring.Start`). `ScoreCard`: the results; `Scoring.Best`: the best in the game file.
  Kept in save states. See [Fight scores](wiki/Fight-Scores.md).
- `Game.Events.World.FightScored`. `"scorings"` in the data files, and `"scoring"` in `waves` and `rooms`.
- Types of rooms work in every room of a big room, not only the first one: each room starts when Link walks into it, and moves its own doors only.
- An enemy beaten while an effect holds it falls at once.
- `Behaviors.Shoot`, `ShootAhead` and `Fighter.Shoot` aim at the middle of the target's body: arrows flew over Link.
- `BigRoomRules.LocksOpenBothSides` also holds for a lock opened at once (`BigRoomDoor.Unlock`).
- In a picture zoomed out, actors with a look, a trait or a size of their own that stand far from the view are drawn where they are.

## 14.26

- **Joined rooms with other enemies.** `BigRoomRules.OwnPictures` (in `RoomByRoom` too) and `OwnColors`: the sprites of each room of a big room are drawn with their own room's pictures,
  and in its colors. `Sprite.PicturesFrom`: one sprite drawn as in any room. Kept in save states. See [Joined rooms](wiki/Joined-Rooms.md).
- `Room.PutObjectsBack()`: its pushed blocks and torches as its definition has them.
- **Sounds before they are heard.** `Game.Events.Sound.EffectPlaying`: change or cancel each sound effect that is about to play. `Game.Sound.CancelEffect`: take back one asked for in this frame.

## 14.25

- **Fights in waves.** `ModContext.AddWaves` (`WaveSet`, `Game.Waves`): waves listed (`Wave.With(kind, count, traits)`), or picked by a `WaveBudget` that grows; where they appear
  (`WavePlaces.Anywhere`, `Around`, `At`, `By`), rest, most at once, time limit, a behavior for all. `WaveRun`: the fight going on. In any room or area. See
  [Waves and room types](wiki/Waves-and-Room-Types.md).
- **Types of rooms.** `RoomType`, given to rooms with `Room.Types`, as many as wanted, each with settings there. Ready ones in `Game.RoomTypes`: `Clear`, `Waves`, `Survive`, `TimeLimit`,
  `NoHits`, `TorchesInOrder`, `FallingFloor`; a mod's own by `ModContext.AddRoomType`. `Once`, `WhenLost`. `RoomPlay`: the room as it is played (`Win`, `Lose`, `ShutDoors`,
  `ShowChests`, `DropFloor`, `MendFloor`...). Kept in save states, as the waves are.
- `Game.Events.World`: `WaveStarted`, `WaveCleared`, `WavesCleared`, `RoomStarted`, `RoomWon`, `RoomLost`.
- `"waves"`, `"roomTypes"` and `"rooms"` in the data files.

## 14.24

- **Effects.** `StatusEffect`: something on a creature or on Link for a while, which hurts (`Every`, `Damage`), slows (`Speed`), holds (`Holds`), makes one easier to hurt (`Harm`),
  colors, and runs the mod's code. Ready ones in `Game.Statuses`: `Burning`, `Frozen`, `Slowed`, `Shocked`, `Poisoned`; a mod's own by `ModContext.AddStatus`.
  `Creature.Statuses` (`StatusSet`) gives, takes away and asks. Kept in save states. See [Elements and effects](wiki/Elements-and-Effects.md).
- **Who gives them.** Link's weapons (`Game.Statuses.OnWeapon`, `OnSword`, `OnHammer`, `OnThrown`), traits (`Trait.Inflict`). `Game.Statuses.Giving`: change or cancel one about to come.
- **Elements.** `Element`, `Game.Elements` (`Fire`, `Ice`, `Lightning`, `Poison`, `Magic`), `ModContext.AddElement`; `Trait.Against` takes an element or an effect too.
- The ready traits `Fire` and `Ice` now set Link on fire and slow him, and take nothing from all of their own element.
- `DamageArgs.Status`: the effect that hurts. `"statuses"` in the data files; `inflicts` in `traits`, and elements and effects in their `against`.

## 14.23

- **Enemy traits.** `Trait`: something added to a creature that changes what it is, as many at once as wanted: numbers (`Health`, `Speed`, `Damage`, `Scale`), flying (`Hover`),
  what it shoots, what hurts it (`Against`, `AgainstSword`...), its colors (`Color`, `Trait.Tint`), and its own code (`Updated`, `Damaging`, `HurtingLink`, `Died`...).
  Ready ones in `Game.Traits`: `Flying`, `Huge`, `Tiny`, `Elite`, `Fire`, `Ice`, `Magic`; a mod's own by `ModContext.AddTrait`. On one sprite (`Sprite.Traits`), a type
  (`CreatureType.Traits`) or a variant (`SpriteVariant.Traits`). Kept in save states. See [Enemy traits](wiki/Enemy-Traits.md).
- **Breeds.** `ModContext.AddBreed` (`Breed`, `Game.Breeds`): a kind of creature made of a type and traits, with a name, a behavior and a look of its own. `ICreatureKind`: a type or a breed.
- `Sprite.Title` (a name to show), `Sprite.Breed`, `Sprite.Abilities`; `Fighter.Has(trait)`, and `Fighter.Abilities` counts what traits give and take.
- `"traits"` and `"breeds"` in the data files, `traits` in `types` and `spawns`; a spawn may be a breed.

## 14.22

- **64 pots, blocks and torches in a room**, instead of 16. No new call: `RoomDefinition.Objects`, `Blocks` and `Torches` take them, in a new room, a changed one or a part of a big room.
  Before, the 17th wrote over other memory of the game. The game's own rooms (16 at most) are as they were. The GD Editor takes as many.
- **Other players' controllers.** `ModContext.AddPlayer(2 to 4)` (`PlayerController`): a second controller read apart from Link's, with its buttons, sticks and triggers (`Held`, `Pressed`,
  `Direction`, `LeftStick`...), `Connected` / `Disconnected`, `IsUsed` (they join when the mod says so), `TakesTheOnlyOne`, `SwapWith`, `Vibrate`. Kept in replays and bug reports.
  See [Other players on this computer](wiki/Other-Players.md).
- A benchmark made from a replay keeps the mouse too (`Game.Mouse`).

## 14.21

- **Maps drawn in Tiled.** `ModContext.LoadTiledMap` (`TiledMap`): a map as it was saved (`.tmx`, `.tmj`), put in a room (`PutInRoom`), outdoors (`PutOutdoors`) or made a world of
  its own (`MakeWorld`): its layers, what its tiles do, its animated tiles, its creatures. `TiledPlace`: `Spawned`, `LinkEntered`, `LinkLeft`, `PlaceOf`, `Remove`. All that is in the
  file can be read (`Layers`, `Objects`, `Tilesets`, `TiledProperties`). `"maps"` in the data files. See [Tiled and Aseprite](wiki/Tiled-and-Aseprite.md).
- **Drawings of Aseprite.** `ModContext.LoadAseprite` (`AsepriteFile`): frames with their times, tags, layers, slices; `Look(tag)` (`AsepriteLook`) plays them on any creature, in four
  directions if they are drawn. `LoadImage` takes them too, and `"look"` in the data files (`tag`, `layers`).
- Both are read again when the file is saved while the game runs (`Changed`).
- A saved state loaded in a place where the engine puts a mod's creatures (`AddSprite`, a data file's `spawns`) had them twice: those of the state, and new ones.
- `spawns` in a room are put once the room is ready: on the way through a door they were cleared with the old room's. A file's `enemies` are read first, wherever they stand in it.

## 14.20

- **The rooms of a big room, each by itself.** `Game.World.BigRoom` (`BigRoom`: `Parts`, `LinksPart`, `PartAt`, `this[RoomId]`): every room of the big room Link is in, wherever
  he stands in it, to read and change while he plays (`BigRoomPart`). See [Joined rooms](wiki/Joined-Rooms.md).
  - Its tiles: `Tile`, `SetTile` (`RoomTile`), `SetTileBehavior`: shown at once, as many as wanted.
  - What Link did there: `PushedBlocks`, `PutBlocksBack`, `HasFallenFloor`, `MendFloor`, `AreStarsTurned`, `WasVisited`.
  - Where it leads: `HoleDestination`, `StairDestination`, `SetStairDestination`.
  - Its doors: `Doors` (`BigRoomDoor`: `IsOpen`, `HasLock`, `Unlock`, `OtherSide`), `AreShuttersDown`, `OpenShutters`, `ShutShutters`.
  - Its sprites: `Sprites`, `IsCleared`, `IsAsleep`, `ResetSprites`, `IsBeaten`, `SetBeaten`.
  - Any other byte that each room has its own value of: `part[address]`, `BigRoomPart.Keeps(address)`.
- **Rules for a big room.** `SetBigRoom(room, w, h, openSeams, rules)` (`BigRoomRules`): blocks and floors go back, enemies wait and return, only a room's own enemies count for its
  doors, a lock opens on both sides; `RoomByRoom`: all of them. Without rules it is as before.
- `Sprite.HomePart` (the room it belongs to, to set too), `ListPlace`, `TakeGameSlot` (the contrary of `LeaveGameSlot`); `Game.Actors.FreeGameSlots`.
- A Mini-Moldorm in a big room's part takes one of the game's own places, which its code needs: it was taken away.
- All that is drawn in a big room goes by the order of the room Link is in: with rooms of both orders side by side, sprites could show over or under one another wrongly.

## 14.19

- **Creatures that find their way.** `Behaviors.Hunt(speed)`, `Sprite.WalkTo` and `SteerTo` (`WalkState`), `Sprite.FindWay`, `Game.World.FindWay` (`Way`),
  `Sprite.WayAhead`, `CanSee`, `CanStandAt`; `"hunt"` in the data files. See [Enemies that think](wiki/Enemies-That-Think.md).
- **Bodies of any size.** `Sprite.Body`, `CreatureType.Body`, `ModSpriteType.Body` (a `Box`), `ActiveBody`; `"body"` in the data files.
- **Squads.** `Squad`, a behavior for many creatures that think together: `Tactics` (`Rush`, `Flank`, `Surround`, `KeepBack`, `Retreat`, `Hide`, `Guard`,
  `March`) or strategies of the mod's own (`Tactic`), by what each `Fighter` is, can do (`Abilities`), how it fares and who is around; lookouts (`Sight`,
  `CallRange`, `Callers`, `Alert`, `Alerted`); `Space` between them, `Hatred` for the ones they hate.
- **Formations.** `Formation` (`Column`, `Line`, `Wedge`, `Block`, `Circle`, or the mod's own) with `Tactics.March`.
- **Creatures that hate each other.** `Game.Feuds`: two of them, whole kinds, or a `Rule`. `Sprite.HurtBy`, `Maker`, `MakerType`, `IsShot`.
- **Shots ahead of the target.** `Behaviors.ShootAhead`, `Fighter.Shoot` and `Ahead`; any type, or a `Shot`: `Fireball`, `Bone`, or with a set-up of the mod's own. `Behaviors.Watch`: stays and looks around.
- A creature made in the place of one of the same kind that went away in the same frame is taken as a new one: what a mod set as it was made (health, look, behavior) was lost.
- What a guard sends ahead of him to look for Link (invisible, of the blue soldier's own type) keeps to the game's code whatever behavior that kind is given,
  and is no longer among `Game.Actors.Enemies`.
- Since Triforge 1.0.8, `Game.World.Rooms.ShowObjectFrom` works again: since 11.0 it left the shells of Kholdstare and Trinexx with the tiles of the room they were put in. In a room a mod made or changed,
  Trinexx's shell is taken away when it breaks: the game moves it 256 pixels up, where such a room may go on.
- `RunOriginal(move: false)` now keeps the parts of a pixel of a sprite's place too: a slow walk in a behavior went too fast one way and stood still the other.

## 14.18

- **A map's tile as another area shows it.** `Game.World.Tiles.SetLook(world, x, y, width, height, look, darkWorld)`: the 16-pixel tiles of a
  rectangle outdoors (a mod's world, or the game's) keep the graphics, the colors and the moving water another area of the game gives them.
  They stay the game's tiles: what Link meets there does not change. `LookAt` tells which; `ModWorld.SetTile(area, x, y, tile, look)` and
  `Area.SetTile(x, y, tile, look)` put a tile so at once. See [The world](wiki/The-World.md#tiles-of-another-area).

## 14.17

- **Benchmarks.** A recorded playthrough that plays by itself and tells how fast the device draws it, made in the benchmark editor from what was just played or from a replay (options, SYSTEM).
  A mod gives its own: `.tfbench` files in its `Benchmarks` folder, or `ModContext.AddBenchmark(path, help)`. `Game.Benchmarks` (`GameBenchmarks`): `All`, `Open`,
  `Run(benchmark, options)`, `Stop`, `Running`, `IsRunning`; `Started`, `SectionStarted`, `Finished`, `Ended`. `BenchmarkOptions`: `Picture`, `Unlimited`, `Passes`, `WeighsSettings`, `ShowsResults`.
- **A part of a mod timed in one.** `Game.Benchmarks.Measure(name)` (`using`), `Count(name, value)`: in the results' Mods page. They do nothing otherwise.
- **A mod's settings weighed.** A benchmark turns them off and on, tells what each costs under the mod's name, and advises to turn it off where the device needs it.
  They are chosen in the game with no code, from the mod's `ModMenu`s and option lines (Benchmark, For mod makers). For a setting that is in no menu:
  `ModContext.AddBenchmarkSetting(name, get, set, enabled)`, or with several choices.
- **Benchmarks are published with the mod.** `Package/Benchmarks` goes in the `.tfmod`; Publish reminds of a mod with none, or with one made with another version. In a mod
  installed from a `.tfmod`, only the files its `mod.json` lists count. Triforge's own are in `src/Triforge/Benchmarks` (`Benchmark.IsTriforges`), part of the program.
- **The results as objects.** `BenchmarkResult`: `Overall`, `Sections` (`BenchmarkFigures`: FPS, lows, stutters, frame times, each step of the picture, each mod, memory), `Device`, `IsComparable`, and `Targets` (`BenchmarkTarget`):
  for 30, 60, 90, 120 and 144 FPS, if the device holds it and which settings to change (`BenchmarkAdvice`). `BenchmarkFigures.Settings` (`BenchmarkSetting`):
  what each HD effect's setting, the filter and the screen effect cost by themselves.

## 14.16

- **The camera nearer and farther away.** `Game.Camera.ZoomTo(zoom, frames)` (0.5 to 8), `FarthestZoom`, `ZoomOn(x, y)`,
  `ZoomOnFollowed()`, `Zoom`, `ShownZoom`, `IsZooming`; in a cutscene `Zoom(zoom, frames)`. The HUD, the texts and the item menu keep their
  size. Farther away, the enemies of all that shows are awake. `Game.World.PointOn` counts it. In `Triforge.fxh`: `ZoomView`,
  `BeforeZoom(uv)`. See [Story and cutscenes](wiki/Story-and-Cutscenes.md#nearer-and-farther-away).
- **Camera shots.** `Game.Camera.Play(shots)`, in a cutscene `Camera(shots)`: a smooth way through places, each `CameraShot` with its own
  time and zoom; `CameraShot.OnLink`. See [Shots](wiki/Story-and-Cutscenes.md#shots).
- **A mod's own way of following Link.** `Game.Camera.FollowWith(point, speed)`: ahead of him, between him and an enemy... `HasOwnFollow`.

## 14.15

- **The player's own game goes back.** `Game.Replay.KeptForRewind` (how many of the last frames to keep; none until a mod asks),
  `Rewind(frames)`: the last seconds are shown backwards and the player has the game from there, still their own (it saves, it
  earns achievements). `CanRewind`, `IsRewinding`, `Rewound`.
- **A screen played with the game's own touch buttons.** `ModHdScreen.KeepsGameButtons`: a phone's buttons stay where and as big as they
  are in the game, instead of the two narrow columns beside a mod's screen.

## 14.14

- **A dungeon's prize can be any item.** `Dungeon.OwnPrize` (`OwnPrize`: the item, whether it was taken, `Touched`, `Picture`): it falls where the
  pendant or the crystal does, with the fanfare and the way out. See [The world](wiki/The-World.md#dungeons).
- **What each weapon does to one kind of enemy.** `SpriteType.WeaponRows`: for each class of weapons, the row of `ItemFunctions.WeaponDamages`.
- **Two puzzles.** `Game.Rules.World.TurtleRockPegs` (the order of the three pegs), `StarTilesHoldDoors`.

## 14.13

- **The places of a randomizer's seed, for the other mods.** `Game.Items.Places` (`ItemPlaces`, `ItemPlace`, `PlaceReach`): their name, their point of the
  map, emptied or not, within reach or not, the item the player saw there. `Tell` gives a mod's own.
  See [Items](wiki/Items-and-the-Game-File.md#the-places-of-a-randomizers-seed).
## 14.12

- **Shaders over the HD world map.** `ShaderStep.Map` with `ShaderPlace.After`, and in `Triforge.fxh` `MapPlaceAt(uv)` (the world's place under a
  pixel), `MapMarkAt(uv)`, `MapSky`, `MapRise`, `MapParchment`. See [Shaders](wiki/Shaders.md#over-the-world-map).
- **The map read.** `Game.World.Map.PlaceAt(painter, at)` (`PointOn` the other way round, on every map), `Style` (`MapStyle`), `SkyPresence`.
- **The engine's own weather away.** `MapLook.AreaWeather` (the woods' fog and the swamp's rain on the map), `Game.Graphics.Sky.HideMist` (the HD
  atmosphere's mist in the Lost Woods).
- `MapLook.Clouds = 0` now draws no cloud, as it said: some were left. From 0.05 up nothing changed.
- **What the player chose.** `Game.Graphics.Sky.FlashScale` (Dim flashes) and `FlashLevel`, `Game.Sound.AreEffectsOn`.

## 14.11

- **Moves of a mod's own for Link.** `ModContext.AddMove(id)` (`LinkMove`): a jump, a roll, a climb, a glide. `Control`, `CanStart`, `WhileDashing`,
  `Start`, `End`; `Started`, `Moving`, `Ended` (`LinkMoveEnd`); `SpeedX`, `SpeedY`, `Steer`, `Height`, `Rise`, `Gravity`, `Over` (`LinkOver`), `Hovers`,
  `Pose`, `PoseStep`, `Untouchable`. The game keeps him out of walls, and pits, water and enemies take him as always.
  See [New moves for Link](wiki/Moves-for-Link.md).
- `Game.Link.CurrentMove`, `Game.Link.CanStandAt(x, y)`.

## 14.9

- **Pictures see-through, turned, resized.** `Game.Graphics.DrawWorld` and `DrawScreen` with a `PictureStyle`: `Opacity`, `Adds` (as light),
  `Angle`, `Scale`, `ScaleX`, `ScaleY`, `PivotX`, `PivotY`, `Tint`, `Priority`, `InFront`, `FlipX`, `FlipY`, `Flash`. A picture's
  half-transparent pixels show as they are when it is drawn with one; `ModImage.Crop`, `Strip` and `Recolor` keep them.
  See [Graphics](wiki/Graphics.md#see-through-turned-resized).
- **Particles.** `Game.Graphics.AddParticles(image)` (`ParticleSystem`, `Particle`): smoke, sparks, leaves, magic, a number each second or in
  bursts (`Emit`), with `Appearing` and `Moving` for a mod's own way of moving them.
- **An area's palettes.** `Game.Graphics.AreaPalette(area)`: its eight background palettes, sixteen colors each, ready for a `ModImage`.

## 14.7

- **The scenery in other colors.** `Game.World.Tiles.Recolor(color, where)`, `RecolorOutdoors`, `RecolorInRoom`, `RecolorTiles` (`TileRecolor`: `On`,
  `Overlays`, `Refresh`, `Remove`): the game's own tiles drawn in colors their palettes do not have, those chosen and no others, through its
  animations and fades. See [Graphics](wiki/Graphics.md#the-scenery-in-other-colors).
- **The scenery read as it is shown.** `Game.World.Tiles.ShownAt(x, y, layer)`, `ReadShown` (`ShownTile`): a tile's colors now, the ground's
  behind it, its graphics, palette and flips, its area, room and map tile, whether a mod or the open world put it there.

## 14.6

- **The mouse over the game.** `Game.Mouse` (`GameMouse`): where it points in the world (`X`, `Y`) and in the picture (`PictureX`, `PictureY`), `IsOver`, its buttons
  (`Left`, `Right`, `Middle`: `GameMouseButton`) and `Wheel`; `FacingFrom`, `WayFrom`, `AngleFrom` an actor toward it; `ShowsPointer`. Kept in the replays once a mod reads it.
- **`SpriteVariant.Scale`**: a variant's own size, as `Actor.Scale`. In the GD Editor: a character's Stats, Size.
- **A size or a `Recolor` on a sprite out of its place**, or with colors of its own (`SpritePalettes`), or of another area in the open world: drawn with its own
  graphics and colors, where it took the ones loaded there. `Game.Graphics.SpriteChars` in a look's drawing too, and `Sprite.Picture`.
- **The music after a saved state.** Saved (the autosave too) while a mod's music, a pack's or MSU-1's played in the place of the game's, and nothing
  plays it when it is loaded: the game's own comes back, where it stayed silent until another track.
- **`LinkSprite.ReadZspr`**: a .zspr file already in memory, given by the player (`Game.Ui.Files.Choose`) or fetched.
- **One music at a time.** A mod's music (`PlayMusicFile`, `ReplaceMusic`) stops the music pack's track, which comes back with the game's; it waits while a
  file is heard with `PreviewMusic`.
- **`Game.Sound.ReplaceMusic` on the track playing now**: the file takes its place at once, no longer the next time the game asks for it.
- **The player's language.** The engine's texts can be translated by the players: `Game.Texts.Engine[key].Text` is in the language chosen in the launcher, `Original` always
  in English. A text a mod sets is shown as given.
- **The soldier with a cannon** (`SpriteId.CannonTrooper`), whom the original game holds but never places: put somewhere (a mod, the Randomizer's enemies shuffled, the GD Editor), he is seen,
  turns to Link, fires, and the sword beats him. He was invisible, did nothing, and kept a room's doors shut.
- **A mod's room that is one of the game's.** `Room.StandsFor`: the same room drawn another way, put elsewhere, joined with others. Its chests, keys, doors, pots, beaten
  enemies and boss are those of the game's room, both ways, and `Game.World.Room`, the events, the items' sources, the shops and the sprites' colors name that one: a randomizer
  or a tracker works in it as it is. `Game.World.LoadedRoom`: the mod's room itself.
- **`Game.Events.World.RoomChanged`**: Link is in another room, a part of joined rooms (`Rooms.SetBigRoom`) included.
- **The hidden traps.** `Game.World.Traps` (`TrapRegistry`, `Trap`, `TrapKind`): the falling floors, the Wallmasters, the cannon balls, the ambushes... of the place Link is in:
  read, changed, taken away, put. `Trap.Room`: in joined rooms, the one it belongs to. In a room's list: `RoomSprite.OfTrap`, `IsTrap`, `Trap`.
  Joined rooms with more than the game's eight traps lose none: the others come once Link is in their room.
- **Out of the game's sixteen sprites.** `Sprite.LeaveGameSlot`, `IsInGameSlot`: a sprite goes on past them, the same object, and leaves its place to what the game makes.
  In joined rooms, what an enemy throws or drops always finds one.
- **`RoomSprite.Floor`**: 0 the upper floor, 1 the lower, as everywhere (`new RoomSprite(SpriteId.Stalfos, 5, 8) { Floor = 1 }`). `IsUpperFloor` and the constructor's `upperFloor` say the
  contrary of their name (true: the lower floor); they stay as they are for the mods made with them.
- **`Game.Graphics.DrawBackdropWorld`** goes with the ground in the pictures between two of the game's frames too (motion smoothing).
- **`Room.Flags`, `SetChestOpened`** for the room Link is in: kept when he leaves it, where the game wrote its own over them.
- **An ambience started while another fades out** (`Game.Sound.PlayAmbient`): the ones after it are heard as they should. It left the sound program out of order for good: the wind, a wall
  that moves, a crystal sounded wrong until the game was started anew.
- Events with commands (`Game.Scripts`, the GD Editor): a "Transfer Link" to the front of one of the game's houses leaves him in the middle of its door, open; an event on either half of the doorway is walked onto.
- **Shaders.** `ModContext.AddShader(file, step, place)` (`ModShader`): a mod's shader before a step of the picture, after it or in its place
  (`ShaderStep`: the filter, the HD water, the lights, the atmosphere, the grade, the HUD, the screen effect; `ShaderPlace`). `Set` gives it
  values and pictures, `Drawing` is called before each picture, `On`, `Technique`, `Reload`, `Failed`. One that fails is left out, and the
  engine's own step comes back.
- **Pictures for shaders.** `ModContext.LoadShaderTexture` and `ShaderTexture` (the mod's pixels or numbers, with mipmaps if asked); `ModContext.AddShaderMap`
  (`ShaderMap`): a picture drawn by a shader first, which may carry on from what it drew before.
- **The mod template** compiles the `.fx` files of the `Shaders` folder; `Shaders/Triforge.fxh` holds what a shader may read. See the
  [Shaders](wiki/Shaders.md) guide.

## 14.5

- **A mod's own keys and buttons.** `ModContext.AddControl` (`ModControl`): a key and a controller's input with a name, which the player
  changes in « Change buttons »; a replay gives them back. `Game.Controls`: `Shortcut`, `SetShortcut`, `ClearShortcut`, `ResetShortcuts`
  (`GameShortcut`: pause menu, turbo, save states...), `KeptFor`, `SetAll`, `OfMods`, `ChangeScreen`, `Turbo`, `RunsFaster`, `HeldInputs`,
  `HeldByTouch`, `KeyboardActive`, `ControllersActive`. `ControlInput.Word` and `Parse`, to keep one in a file.
- **What A would do.** `Game.Link.ActionOfA`, `ActionTarget`, `TellAction` (`LinkAction`).
- **A mod's lines in the options' tabs.** `ModContext.AddOption` (`OptionsPage`): a choice, on and off, a menu, a screen.
- **Before or after the other mods.** `Subscribe(handler, HandlerOrder)`.
- **The mods that run.** `Game.Mods`: `All`, `Find`, `IsRunning(id, atLeast)`.
- **Screens and recordings.** A screen a mod opens during the game is not shown in a replay, and what was chosen on it is put back:
  `ModScreen.OpensInReplays`, `ModHdScreen.OpensInReplays` for one that must be seen.
- **Bushes, grass, pots and rocks broken by a mod.** `Game.World.Break`, `BreakableAt`, `Actor.BreakTerrain`; `ModSpriteType.Kind`.
- **A mod's marks on any map of the world.** `Game.World.Map.PointOn(painter, x, y)`, `Presence`, `Zoom`.
- **Drawn into the game's picture, under its HUD.** `Game.Ui.Hud.AddUnder(draw)`: over the world and the HD effects, under the HUD, the
  texts and the menus: a darkness with lights, a fog, a mark on the ground. `UiPainter.Veil`: colors that blend from one to the next.
- **A dungeon's map as objects.** `Dungeon.Map` and `ModDungeon.Map` (`DungeonMap`): `Floors`, `Rooms`, `Find`, `BossRoom`, `BossAt`,
  `IsBossBeaten`; a floor's `Number`, `Name`, `Picture`; a room's `Column`, `Row`, `Quarters`, `Seen`, `Shown` (`RoomQuarters`).
  `Game.World.Floor`: the floor Link is on.
- **A room drawn apart.** `Game.Graphics.RoomDrawing(definition)` or `(room)` (`RoomDrawing`): `Picture`, `Pixels` (one layer alone), `TileAt`,
  `BehaviorAt`, `DrawTile`, `Lamp`; read on any thread once made.
- **The squares of the game's pictures.** In a look: `Game.Graphics.GamePieces`, `DrawGamePicture(change)`, `Recolor.Piece` (`GamePiece`): moved,
  turned, left out. `SpriteFrame.SpriteChars`: any square of the graphics a sprite's picture was made from. A character with a look keeps
  the soft shadow of the HD effects.
- **`Game.Sound.PlayMusic` plays any track anywhere**: the overworld's in a room, the credits' in a dungeon... were silent there (the events and
  the maps of an edited game data too).
- **Where the picture shows things.** `Actor.ShownAt`, `Game.World.PointOn(painter, x, y)`, `ShownView`: right in the pictures between two
  of the game's frames too (motion smoothing), where a mark placed by `X` and `Y` trembles.
- **The HUD's size**, chosen by the player: `Game.Ui.Hud.Size`, `Under`.
- A boss a mod or an edited game data puts elsewhere keeps its object (`Sprite`) when the game gives it the slot it expects.
- **Rooms joined into one (`Rooms.SetBigRoom`): each part has its own flags.** Keys, pieces of heart, bombed walls, statues and blocks on
  switches, star tiles, rupees on the floor, falling floors and crystal pegs act on the part they are in, wherever Link stands.
  `Game.World.Here`, `Game.World.Room` and `Room.IsHere` always tell the part Link is in.
- **The sprites past the game's sixteen** (a big room's other parts, many enemies in one place) are as the others: drawn whole (Mini-Moldorms,
  Swamolas, Chain Chomps), with their looks, their colors, their shadow and their reflection, and reached by what reaches the others: a
  statue or a block pushed onto them, bumpers, the fire rod's burst, a block of Somaria, a guard's bomb, a boss's death, thieves. A mod's own
  sprites only get the blows and the pushes.
- **A boss in a part of a big room**, or in a room whose sixteen places are taken, is given the place its code expects. It waits, drawn but
  still, until Link comes into its part; its end, its heart container and its room's mark are that part's, whose neighbors stay as they
  are. What a room has fall or appear by itself (a Wallmaster, flying tiles, cannon balls) does so while Link is in its part.
- **`Sprite.Kill()` on one of the game's bosses** ends it as Link's last blow does: its explosions, its heart container once its other parts are
  beaten too, its room marked. It vanished in a puff, and its room stayed as if it was alive.
- **`Game.World.EnterEntrance` and `Rooms.Enter` from inside a room** keep what was done in it (chests, doors, enemies) and the dungeon's keys, as a
  door does; a room just forgotten (`ForgetState`) stays forgotten. The "Transfer" of an edited game data's events too.
- **Blocks and lamps.** `RoomDefinition.Blocks` and `Torches` of a room of the game are followed when a mod changes them, and a room
  defined while Link is in a dungeon has its own at once (blocks already pushed stay where they are).
- `Room.ForgetState` forgets the enemies beaten, the blocks pushed and the lamps lit too.
- A save state made in a mod's dungeon keeps the enemies beaten, the pots searched, the blocks and the lamps of its rooms.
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
