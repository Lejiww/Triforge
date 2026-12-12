# A complete game

A mod can be a whole game of its own: its title, its world, its dungeons, its items, its bosses, its story and its
ending, with nothing left of the original adventure. This page builds one, piece by piece. It is Small Quest, the
example of the repository (`mods/SmallQuest`), made with the API alone and no game data of its own.

| | |
|---|---|
| The Meadow | A world of the mod, where every new file begins. |
| The elder | He tells of the Warden; once it is beaten, he thanks Link and the game ends. |
| The Hollow | A dungeon of two rooms: a chest with the Bell, then the Warden. |
| The Bell | An item of the mod: rung near the Warden, it stuns it. Only then do weapons hurt it. |

## The mod

`Load` builds everything, telling the loading screen where it is.

```csharp
public sealed class SmallQuestMod : Mod
{
    public override string Id => "SmallQuest";
    public override string Name => "Small Quest";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Triforge";
    public override string Description => "A small complete game: a world, a dungeon, a boss, a story.";

    public override void LoadServer(ModServer server) { }      // a game for one player

    private const int Cell = (int)AreaId.LinksHouse;           // the Meadow's one area, at the house area's place
    // the Hollow's two rooms, one above the other in a bank of rooms of the mod's own
    private static RoomId BossRoom => Game.World.Rooms.NewId(bank: 34, column: 0, row: 0);
    private static RoomId FirstRoom => BossRoom + 16;
    private const int WardenBeaten = 1;                        // the story's switch

    private ModWorld _meadow;
    private Bell _bell;
    private Person _elder;

    public override void Load(ModContext context)
    {
        context.Progress("The title", 0, 4);
        Game.Ui.Title.ReplaceWithName("Small Quest");

        context.Progress("The Meadow", 1, 4);
        BuildMeadow(context);

        context.Progress("The Hollow", 2, 4);
        _bell = context.RegisterItem(new Bell());
        BuildHollow(context, context.RegisterSprite(new Warden()));

        context.Progress("The story", 3, 4);
        BuildStory();
    }

    // The world: one area made from an area of the game, and how a new file starts.
    private void BuildMeadow(ModContext context)
    {
        _meadow = context.CreateWorld("Meadow");
        _meadow.Name = "Meadow";
        _meadow.CopyArea(Cell, AreaId.LinksHouse);
        _meadow.SetMusic(Cell, MusicTrack.LightWorld);

        Game.Story.NewFile.StartOutdoors(_meadow, Cell, 10, 25);
        Game.Story.NewFile.Hearts = 3;
        Game.Story.NewFile.SetEquipment(Equipment.Sword, 1);
        Game.Story.NewFile.SetEquipment(Equipment.Shield, 1);
    }

    // The dungeon: two new rooms, a chest, the boss, the way in and the way out.
    private void BuildHollow(ModContext context, Warden warden)
    {
        var header = Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition.Header;     // the look of a plain room of the game

        var first = new RoomDefinition { Layout = RoomLayout.OneRoom, Floor1 = 1, Floor2 = 14 };
        header.CopyTo(first.Header, 0);
        first.Doors[2].Add(new RoomDoor(Facing.Up, 1, RoomDoorType.Normal));
        first.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
        first.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
        first.Objects[2].Add(RoomObject.Chest(31, 30));
        first.Chests.Add(new RoomChest(_bell));
        Game.World.Rooms[FirstRoom].Set(first);

        var boss = new RoomDefinition { Layout = RoomLayout.OneRoom, Floor1 = 1, Floor2 = 14 };
        header.CopyTo(boss.Header, 0);
        boss.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
        boss.ModSprites.Add(new RoomModSprite(warden, 248, 160));
        Game.World.Rooms[BossRoom].Set(boss);

        var hollow = context.CreateDungeon("Hollow");
        hollow.Name = "The Hollow";
        hollow.BossRoom = BossRoom;
        hollow.AddRoom(FirstRoom, floor: -1);
        hollow.AddRoom(BossRoom, floor: -1);

        var entrance = Game.World.Entrances.Add(FirstRoom, 15, 26, dungeon: hollow.DungeonId, music: MusicTrack.Cave);
        _meadow.AddDoor(Cell, 8, 22, entrance);
        Exit exit = _meadow.AddExit(Cell, 8, 24);
        Game.World.Rooms[FirstRoom].Exit = exit;
        Game.World.Rooms[BossRoom].Exit = exit;

        // beaten once, for good: kept in the game file by the story's switch
        warden.IsBeaten = () => Game.Scripts.Switch(WardenBeaten);
        warden.Beaten += () => Game.Scripts.SetSwitch(WardenBeaten, true);
    }

    // The story: the elder appears in the Meadow and says what the switch tells him to.
    private void BuildStory()
    {
        Game.Events.World.AreaEntered.Subscribe(e =>
        {
            if (e.World != _meadow || _elder is { Exists: true }) return;
            _elder = Game.Actors.Spawn(PersonId.Sahasrahla, 4 * 512 + 11 * 16, 5 * 512 + 23 * 16);
            if (_elder == null) return;
            _elder.LooksAtLink = true;
            _elder.Talked.Subscribe(Talk);
        });
    }

    private void Talk()
    {
        if (!Game.Scripts.Switch(WardenBeaten))
            Game.Scripts.Run(new[]
            {
                new EventCommand("text", "A Warden has taken the Hollow, [Name]. Weapons cannot touch it..."),
                new EventCommand("text", "It fears the old Bell, kept in the Hollow's first room."),
            });
        else
            Game.Scripts.Run(new[]
            {
                new EventCommand("text", "The Hollow is quiet again. Thank you, [Name]."),
                new EventCommand("endgame"),
            });
    }
}
```

## The item

```csharp
public sealed class Bell : ModItemType
{
    private readonly ModImage _icon = new(16, 16, Enumerable.Repeat(0xFF30C0F0u, 256).ToArray());   // a gold square

    public override string Id => "Bell";
    public override string Name => "BELL";
    public override ModImage Icon => _icon;
    public override int Cooldown => 40;

    public override void Use(ItemUse use)
    {
        Game.Sound.PlayEffect(SoundEffect.SwordShine);
        Warden.Ring(use.X, use.Y);
    }
}
```

## The boss

The Warden keeps its own hit points: the game's health is kept full and each hit taken off its own, so that it
ends as the game's bosses do rather than as a common enemy.

```csharp
public sealed class Warden : ModSpriteType
{
    private const int HitPoints = 24, Full = 200, StunFrames = 180;
    private sealed class State { public int Hits = HitPoints, Stunned, Step; public bool Beaten; }

    private static readonly List<Sprite> Live = new();
    private readonly ModImage _calm = new(32, 32, Enumerable.Repeat(0xFF8030A0u, 1024).ToArray());
    private readonly ModImage _stunned = new(32, 32, Enumerable.Repeat(0xFFC0C0C0u, 1024).ToArray());

    public override string Id => "Warden";
    public override int Health => Full;
    public override int ContactDamage => 2;
    public override HitBoxShape? HitBoxShape => Triforge.Api.HitBoxShape.Box32x28;
    public override bool StaysOffScreen => true;

    public event Action Beaten;
    public Func<bool> IsBeaten { get; set; } = () => false;

    // the Bell rung at (x, y): a Warden within six tiles is stunned
    public static void Ring(int x, int y)
    {
        foreach (var sprite in Live)
            if (sprite.Exists && Math.Abs(sprite.X - x) < 96 && Math.Abs(sprite.Y - y) < 96)
                sprite.Data<State>().Stunned = StunFrames;
    }

    public override void OnSpawn(Sprite sprite)
    {
        if (IsBeaten()) { sprite.Remove(); return; }    // it does not come back
        Live.RemoveAll(s => !s.Exists);
        Live.Add(sprite);
        sprite.Invincible = true;
    }

    public override void Update(Sprite sprite)
    {
        var state = sprite.Data<State>();
        if (state.Beaten) return;
        if (state.Stunned > 0) state.Stunned--;
        sprite.Invincible = state.Stunned == 0;         // weapons go through it unless it is stunned
        sprite.CheckContactWithLink();
        if (sprite.Health < Full)                       // hits taken this frame
        {
            state.Hits -= Full - sprite.Health;
            sprite.Health = Full;
            if (state.Hits <= 0)
            {
                state.Beaten = true;
                Game.Effects.DefeatBoss(sprite, heartContainer: true, died: () => Beaten?.Invoke());
                return;
            }
        }
        if (state.Stunned > 0 || ++state.Step % 2 != 0) return;
        sprite.X += Math.Sign(Game.Link.X - sprite.X);  // it floats toward Link
        sprite.Y += Math.Sign(Game.Link.Y - sprite.Y);
    }

    public override void Draw(Sprite sprite) =>
        Game.Graphics.DrawWorld(sprite.Data<State>().Stunned > 0 ? _stunned : _calm, 0, sprite.X - 8, sprite.Y - 16);
}
```

## The ending

The `endgame` command plays the game's ending. Small Quest shows its own instead, a screen of the mod
([Screens and menus](Screens-and-Menus)), set in `Load`:

```text
Game.Story.Ending = () => new EndingScreen();
```

## What makes it a game of its own

- **Its title** (`Game.Ui.Title`) and **its ending** (`Game.Story.Ending`).
- **Where a new file begins and with what** (`Game.Story.NewFile`): the original story is never started.
- **Its world** (`context.CreateWorld`), **its rooms** (`Game.World.Rooms`), **its dungeon**
  (`context.CreateDungeon`).
- **Its memory**: the story's switches and variables (`Game.Scripts`), kept in the game file.
- **Nothing of the game in its files**: the Meadow is copied from the player's own game as the mod loads.

## With no code

The same game can be made in the GD Editor, started from Triforge's launcher: maps painted, events written as
lists of commands, a database of enemies, items and texts. It works on game data of its own and uses what this
page uses.
