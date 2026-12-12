# The world

`Game.World` ([WorldRegistry](WorldRegistry)) is the place Link is in, and every place there is: the dungeon rooms,
the overworld's areas, the entrances, the dungeons, and the worlds mods add.

## Where Link is

```csharp
var world = Game.World;
if (world.IsPlaying)
{
    string where = world.IsIndoors ? $"room {world.Room}" : $"area {world.Area}";
    context.Log($"{world.Name}: {where}, dark world: {world.IsDarkWorld}");
}
Game.Events.World.RoomEntered.Subscribe(e => context.Log($"entered {e.Room.Name}"));
Game.Events.World.AreaEntered.Subscribe(e => context.Log($"entered {e.Area.Name}"));
Game.Events.World.DungeonEntered.Subscribe(e => context.Log($"in {e.Dungeon.Name}"));
```

`IsPlaying` is true while Link walks around: not on the title screen, not in a menu. Most mods check it before
drawing or changing things each frame.

## Rooms

Every room of the game has a name ([RoomId](RoomId)) and can be read and changed: its objects, doors, sprites, chests, pots, its look. A change shows
the next time the room loads.

```csharp
var house = Game.World.Rooms[RoomId.LinksHouse];
context.Log($"{house.Name}: {house.Sprites.Count} sprites, {house.Chests.Count} chests");

house.Change(room =>
{
    room.Sprites.Add(new RoomSprite(SpriteId.Cucco, 18, 20));       // a hen in Link's house
    room.Tag1 = RoomTag.ClearRoomToOpen;
});
house.Reset();                                                       // the game's room again
```

[RoomDefinition](RoomDefinition) is what a room is made of. Its content is made with constructors:
`new RoomObject(...)`, `new RoomDoor(...)`, `new RoomSprite(...)`, `new RoomChest(...)`, `new RoomSecret(...)`. The
catalogue of room objects is `docs/MODDING-ROOM-OBJECTS.md` in the repository.

### New rooms

Rooms come in banks, each a grid 16 rooms wide and 16 high. A mod takes a bank for its rooms (2 to 15, or 17 to
127) and asks for their ids with `NewId`: the same bank at every run, since the game file keeps what Link did in a
room by its id. The room right of one is `id + 1`, the room below `id + 16`.

```csharp
var cave = Game.World.Rooms.NewId(bank: 34);                 // the first room of bank 34
var header = Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition.Header;   // the look of a plain room of the game

var room = new RoomDefinition();
header.CopyTo(room.Header, 0);
room.Layout = RoomLayout.OneRoom;
room.Floor1 = 1;
room.Floor2 = 14;
room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
room.Objects[2].Add(RoomObject.Chest(31, 30));
room.Chests.Add(new RoomChest(ReceiptId.OneHundredRupees));
room.Sprites.Add(new RoomSprite(SpriteId.Stalfos, 12, 10));
Game.World.Rooms[cave].Set(room);
```

A room is 512 x 512 pixels. A bigger one joins several, played as one: `Game.World.Rooms.SetBigRoom`.

## Entrances and exits

An entrance is a way into a room; an overworld door is a tile that takes it. An exit is where Link comes out.

```csharp
// into the new room by a door on Link's house area, and out again in front of it
var cave = Game.World.Rooms.NewId(bank: 34);
var entrance = Game.World.Entrances.Add(cave, 15, 26, music: MusicTrack.Cave);
Game.World.Entrances.AddOverworldDoor(AreaId.LinksHouse, 8, 22, entrance);
Game.World.Rooms[cave].Exit = Game.World.Exits.Add(AreaId.LinksHouse, 8, 24);

// a door of the game leading somewhere else
Game.World.Entrances[EntranceId.LinksHouseIntro].Room = RoomId.SahasrahlasHouse;
```

`AddLike` makes an entrance as an existing one (its music, its dungeon), into another room.

## The overworld

An area's tiles are 16 x 16 pixels; the game draws a changed tile and handles its collisions as its own.

```csharp
var area = Game.World.Areas[AreaId.LinksHouse];
area.SetTile(20, 30, 0x0021);
area.AddSprite(24, 30, SpriteId.Cucco);
area.SetMusic(MusicTrack.Kakariko);
context.Log($"{area.Name}: {area.Biome}, large: {area.IsLarge}");
area.ResetTile(20, 30);
```

A mod's own picture can be a tile too, with what the tile does:

```csharp
var plank = context.LoadImage("Content/plank.png", 16, 16);
Game.World.Areas[AreaId.LinksHouse].SetPicture(22, 30, plank, behavior: TileBehavior.Floor);
```

`Game.World.Tiles.BehaviorAt(x, y)` says what the tile at a world pixel does, the game's or a mod's.

## Dungeons

```csharp
var palace = Game.World.Dungeons[DungeonId.EasternPalace];
palace.HasBigKey = true;
palace.HasMap = true;
context.Log($"{palace.Name}: {palace.Keys} keys, prize {palace.Prize}");
```

A dungeon of a mod's own is made with `context.CreateDungeon`: its name, its rooms by floor, its boss room.

```csharp
var hollow = context.CreateDungeon("Hollow");
hollow.Name = "The Hollow";
var bossRoom = Game.World.Rooms.NewId(bank: 34);
hollow.AddRoom(bossRoom + 16, floor: -1);
hollow.AddRoom(bossRoom, floor: -1);
hollow.BossRoom = bossRoom;
```

## Worlds of your own

A [ModWorld](ModWorld) is a whole overworld of the mod's: a grid of 8 x 8 cells of 512 pixels, laid out as the
Light World. Each area starts as a copy of an area of the game, then is changed.

```csharp
var meadow = context.CreateWorld("Meadow");
meadow.Name = "Meadow";
int cell = (int)AreaId.LinksHouse;                         // its place in the grid: the house area's
meadow.CopyArea(cell, AreaId.LinksHouse);
meadow.SetMusic(cell, MusicTrack.LightWorld);
meadow.SetTiles(cell, 8, 21, new int[,] { { 0x0DD, 0x0DD }, { 0x0DF, 0x0E0 } });

// every new game file begins there
Game.Story.NewFile.StartOutdoors(meadow, cell, 10, 25);
```

Doors and exits of a mod's world are added on the world itself (`meadow.AddDoor`, `meadow.AddExit`). The flute, the
mirror and the whirlpools lead back to the game's world. `Game.World.ModWorld` is the mod's world Link is in, or
null in the game's own.

## Time, weather, biomes

`Game.Time` (the hour, the days, the seasons, the moon, the night) and `Game.Weather` are shared by all mods. One
mod drives them, the others read them; with no such mod it is 8:00 on the first day of spring under a clear sky.

```csharp
Game.Events.Time.HourChanged.Subscribe(e => context.Log($"{(int)Game.Time.Hour}:00, night: {Game.Time.IsNight}"));
Game.Events.Weather.Changed.Subscribe(e => context.Log($"{e.Previous} -> {e.Current}"));
if (Game.World.Biome == Biome.Forest && Game.Weather.Here == WeatherKind.Rain)
    context.Log("rain in the woods");
```

## Good to know

- Rooms and areas changed show the next time the place loads.
- In a room: 16 pots, blocks and torches at most, together.
- A world bigger than 8 x 8 cells is several worlds joined by their edges.
- Lights of the world are in [Graphics](Graphics); the story's starting points in
  [Story and cutscenes](Story-and-Cutscenes).
