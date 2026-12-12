using Triforge.Api;

namespace SmallQuest;

/// <summary>
/// A small complete game written only with the API, no game data of its own: its title, a world of its own where every
/// new file begins, an elder who tells the story, a dungeon of two rooms with a chest and a boss, an item of its own
/// that the boss fears, and an ending of its own.
///   The Meadow: a world of the mod, one area made from the game's area around Link's house, its own music track.
///   The elder (by the cave) speaks of the Warden; once it is beaten, he thanks Link and the game ends.
///   The Hollow (rooms 0x2210 then 0x2200): its first room's chest holds the Bell; the Warden waits in the second.
///   The Bell (an item of the mod, Y): rung near the Warden, it stuns it for a while; only then do weapons hurt it.
/// </summary>
public sealed class SmallQuestMod : Mod
{
    public override string Id => "SmallQuest";
    public override string Name => "Small Quest";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Triforge";
    public override string Description => "A small complete game made only with the API: a world, a dungeon, a boss, a story, its title and its ending.";

    // Its part on the server: none, a game for one player.
    public override void LoadServer(ModServer server) { }

    internal const int Meadow = (int)AreaId.LinksHouse;   // the world's one area (its place in the grid: the house area's)
    // the Hollow's two rooms, one above the other in a bank of rooms of the mod's own
    internal static RoomId BossRoom => Game.World.Rooms.NewId(bank: 34, column: 0, row: 0);
    internal static RoomId FirstRoom => BossRoom + 16;
    private const int CaveX = 8, CaveY = 21, ElderX = 11, ElderY = 23, StartX = 10, StartY = 25;
    private const int WardenBeaten = 1;   // the story's switch (Game.Scripts): on once the Warden is beaten

    private ModWorld _meadow;
    private Bell _bell;
    private Person _elder;

    public override void Load(ModContext ctx)
    {
        ctx.Progress("The title", 0, 5);
        Game.Ui.Title.ReplaceWithName("Small Quest");

        ctx.Progress("The Meadow", 1, 5);
        BuildMeadow(ctx);

        ctx.Progress("The Hollow", 2, 5);
        _bell = ctx.RegisterItem(new Bell());
        var warden = ctx.RegisterSprite(new Warden());
        BuildHollow(ctx, warden);

        ctx.Progress("The story", 3, 5);
        BuildStory();

        ctx.Progress("The ending", 4, 5);
        Game.Story.Ending = () => new EndingScreen();
    }

    // ---------------------------------------------------------------- the world

    private void BuildMeadow(ModContext ctx)
    {
        _meadow = ctx.CreateWorld("Meadow");
        _meadow.Name = "Meadow";
        _meadow.CopyArea(Meadow, AreaId.LinksHouse);
        _meadow.SetMusic(Meadow, MusicTrack.LightWorld);
        // the cave into the Hollow, drawn with the game's own tiles of a cave mouth
        _meadow.SetTiles(Meadow, CaveX, CaveY, new int[,]
        {
            { 0x0DD, 0x0DD },
            { 0x0DF, 0x0E0 },
            { 0x0E4, 0x0E5 },
        });

        // every new file begins in the Meadow, with three hearts, a sword and a shield
        Game.Story.NewFile.StartOutdoors(_meadow, Meadow, StartX, StartY);
        Game.Story.NewFile.Hearts = 3;
        Game.Story.NewFile.SetEquipment(Equipment.Sword, 1);
        Game.Story.NewFile.SetEquipment(Equipment.Shield, 1);
    }

    // ---------------------------------------------------------------- the dungeon

    private void BuildHollow(ModContext ctx, Warden warden)
    {
        var header = Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition.Header;   // the look of a plain room of the game's

        var first = new RoomDefinition();
        header.CopyTo(first.Header, 0);
        first.Layout = RoomLayout.OneRoom;
        first.Floor1 = 1;
        first.Floor2 = 14;
        first.Doors[2].Add(new RoomDoor(Facing.Up, 1, RoomDoorType.Normal));
        first.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
        first.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
        first.Objects[2].Add(RoomObject.Chest(31, 30));
        first.Chests.Add(new RoomChest(_bell, isBig: false));
        Game.World.Rooms[FirstRoom].Set(first);

        var boss = new RoomDefinition();
        header.CopyTo(boss.Header, 0);
        boss.Layout = RoomLayout.OneRoom;
        boss.Floor1 = 1;
        boss.Floor2 = 14;
        boss.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
        boss.ModSprites.Add(new RoomModSprite(warden, 248, 160));   // it appears each time Link comes in (gone once beaten: Warden.OnSpawn)
        Game.World.Rooms[BossRoom].Set(boss);

        var hollow = ctx.CreateDungeon("Hollow");
        hollow.Name = "The Hollow";
        hollow.BossRoom = BossRoom;
        hollow.AddRoom(FirstRoom, floor: -1);
        hollow.AddRoom(BossRoom, floor: -1);

        // in by the cave, out back in front of it
        var entrance = Game.World.Entrances.Add(FirstRoom, 15, 26, dungeon: hollow.DungeonId, music: MusicTrack.Cave);
        _meadow.AddDoor(Meadow, CaveX, CaveY + 1, entrance);
        var exit = _meadow.AddExit(Meadow, CaveX, CaveY + 3);
        Game.World.Rooms[FirstRoom].Exit = exit;
        Game.World.Rooms[BossRoom].Exit = exit;

        // the Warden waits in its room until beaten (kept in the game file: the story's switch)
        warden.IsBeaten = () => Game.Scripts.Switch(WardenBeaten);
        warden.Beaten += () =>
        {
            Game.Scripts.SetSwitch(WardenBeaten, true);
            Game.Scripts.Run(new[] { new EventCommand("text", "The Warden is gone. The elder will want to hear it.") });
        };
    }

    // ---------------------------------------------------------------- the story

    private void BuildStory()
    {
        Game.Events.World.AreaEntered.Subscribe(e =>
        {
            if (e.World != _meadow || _elder is { Exists: true }) return;
            _elder = Game.Actors.Spawn(PersonId.Sahasrahla, AreaX(ElderX), AreaY(ElderY));
            if (_elder == null) return;
            _elder.LooksAtLink = true;
            _elder.Talked.Subscribe(Talk);
        });
    }

    // what the elder says, as the story goes: events with commands, run from code
    private void Talk()
    {
        if (!Game.Scripts.Switch(WardenBeaten))
        {
            Game.Scripts.Run(new[]
            {
                new EventCommand("text", "A Warden has taken the Hollow, [Name]. Weapons cannot touch it..."),
                new EventCommand("text", "It fears the old Bell, kept in the Hollow's first room."),
            });
            return;
        }
        Game.Scripts.Run(new[]
        {
            new EventCommand("text", "The Hollow is quiet again. Thank you, [Name]."),
            new EventCommand("endgame"),
        });
    }

    // a world pixel of a tile of the Meadow (its place in the grid: the house area's, 4 across and 5 down)
    internal static int AreaX(int tile) => 4 * 512 + tile * 16;
    internal static int AreaY(int tile) => 5 * 512 + tile * 16;

    // a picture of one colour with a dark border
    internal static ModImage Square(int width, int height, uint rgba)
    {
        var px = new uint[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                px[y * width + x] = x < 2 || y < 2 || x >= width - 2 || y >= height - 2 ? 0xff000000 : rgba;
        return new ModImage(width, height, px);
    }
}
