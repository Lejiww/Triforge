using Triforge.Api;

namespace TestWorld;

/// <summary>
/// A plain test ground for the engine (no enemies): a cave below Link's house leads into a 3 x 3 grid of identical
/// square rooms (one 512 x 512 room each, a door in the middle of each side that has a neighbour), and a portal
/// next to the house leads to a world of its own and back.
///   Rooms: 0x2000 + row * 16 + col (row, col 0-2). Entered at the bottom door of the bottom middle room (0x2021).
///   The grid is a dungeon of the mod: the first room's chest holds a small key for the locked door between the
///   middle room (0x2011: two torches and a block) and the top middle one; the left room's chest holds the big key
///   for the right room's big chest.
///   Leaving the grid outdoors puts Link in front of the cave.
///   Portal: area 0x2C (Link's house), tile (19, 18); the world is the Light World's house area.
///   Orange portal: tile (22, 18) of the house area, to the Autumn Isle: a world of its own layout (2 x 2 cells, one
///   large area), autumn colors, its map with X; its bottom edge leads back above the house.
///   Tile behaviors: a pool of deep water in the world before the house, ice across the grid's middle room.
///   New tiles in the game's layers: a paved square left of the house in the world, under a striped awning.
///   In the world Link is drawn in true colors (a rainbow, sword and shield too), and plays the mod's own music (land.wav, written in the mod's folder the first time).
///   Items (given in the first room): the Charge Orb (Y, hold to charge) and 24 numbered ones (menu pages).
///   Limits past the game's: up to 40 hearts, a double magic meter, 99999 rupees, 150 bombs and arrows; the first
///   room gives heart containers once (10, see its settings), and fills the bombs and arrows.
///   Its settings (Options > Mods > Test World > Settings): a menu it describes and the engine draws.
///   The top left room holds ten chests of 20 rupees (the game allows 6 in a room); the top right one floats in a
///   starry sky (the mod's backdrop layer under the game's hidden floor). Entering the middle room the first time
///   plays a cutscene (the camera shows its locked door).
/// </summary>
public sealed class TestWorldMod : Mod
{
    public override string Id => "TestWorld";
    public override string Name => "Test World";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Triforge";
    public override string Description => "A plain test ground: a cave below Link's house leads to a grid of 3 x 3 square rooms, a portal by the house to a world of its own. No enemies.";

    internal const AreaId HouseArea = AreaId.LinksHouse;
    internal const int CaveX = 8, CaveY = 21, PortalX = 19, PortalY = 18;
    internal const int Grid = 0x2000;
    internal static Exit HouseExit => Game.World.Exits[RoomId.LinksHouse];
    internal const EntranceId BigRoomEntrance = EntranceId.DesertPalaceMain;

    // Sides of RoomDoor.Make and the door positions in the middle of the room's outer walls.
    private const Facing Top = Facing.Up, Bottom = Facing.Down, Left = Facing.Left, Right = Facing.Right;
    private const RoomLayout Layout = RoomLayout.OneRoom;
    private const RoomDoorType NormalDoor = RoomDoorType.Normal, ExitDoor = RoomDoorType.ExitToOverworld, KeyDoor = RoomDoorType.SmallKey;
    private const int SmallKey = 0x24, BigKey = 0x32, ThreeHundredRupees = 0x46, TwentyRupees = 0x36;

    private ModWorld _world;
    private ModDungeon _dungeon;
    private ModImage _portal;

    // Initialization: what the mod adds to the game (each step shown under its name on the loading screen).
    // The game saves the file: its flags are already in it (set as they happen).
    public override void OnSaving(ModFileData data) { }

    // Its part on the server: none - the test ground is this game's own.
    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext ctx)
    {
        _ctx = ctx;
        ctx.Progress("The cave and the grid of rooms", 0, 8);
        BuildCave();
        BuildGrid(ctx);
        ctx.Progress("Its world", 1, 8);
        _world = ctx.CreateWorld("Land");
        _world.CopyArea((int)HouseArea, HouseArea);
        Game.World.ModWorlds.AddWarp(HouseArea, PortalX, PortalY, 1, 1, _world, HouseExit);
        _world.AddWarp((int)HouseArea, PortalX, PortalY, 1, 1, null, HouseExit);
        _portal = Square(32, 0xffe060e0);
        ctx.Progress("Items", 2, 8);
        BuildItems(ctx);
        ctx.Progress("Tiles", 3, 8);
        BuildTiles();
        ctx.Progress("Limits and rooms of its own", 4, 8);
        BuildLimits(ctx);
        BuildStarRoom();
        BuildCutscene(ctx);
        ctx.Progress("The Autumn Isle", 5, 8);
        BuildIsle(ctx);
        BuildMenu(ctx);
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (!Game.World.IsIndoors && Game.World.Area == HouseArea && ShowPortals)
                Game.Graphics.DrawWorld(_portal, 0, AreaX(PortalX) - 8, AreaY(PortalY) - 8);
        });
    }

    // The mod's settings (Options > Mods > Test World > Settings), kept in its settings.json.
    private ModContext _ctx;
    private bool ShowPortals => _ctx.Settings.Get("Portals", true);
    private bool StarrySky => _ctx.Settings.Get("Stars", true);
    private int FirstRoomHearts => _ctx.Settings.Get("FirstRoomHearts", 10);
    private int Season => _ctx.Settings.Get("Season", 0);
    private static readonly string[] kSeasons = { "Autumn", "Winter", "Summer" };

    // A menu the mod describes and the engine draws: switches, a slider, a choice, a button, a live text, a submenu.
    private void BuildMenu(ModContext ctx)
    {
        ctx.AddMenu("Settings", () => new ModMenu("Test World", "the test ground's settings")
            .Header("The house area")
            .Toggle("Show the portals", () => ShowPortals, v => ctx.Settings.Set("Portals", v),
                    "The pink and orange squares by Link's house, where the warps to the mod's worlds are. The warps work either way.")
            .Header("The grid of rooms")
            .Toggle("Starry sky", () => StarrySky, v => ctx.Settings.Set("Stars", v),
                    "The top right room floats in a starry sky (the mod's backdrop under the game's hidden floor). Off: the game's floor.")
            .Slider("Hearts in the first room", 0, 20, () => FirstRoomHearts, v => ctx.Settings.Set("FirstRoomHearts", v),
                    help: "Heart containers the first room gives, once per game file (the hearts can go up to 40).",
                    format: v => v == 1 ? "1 heart" : $"{v} hearts")
            .Header("The Autumn Isle")
            .Choice("Season", kSeasons, () => Season, v => ctx.Settings.Set("Season", v),
                    "The colors of the isle (a filter over the game's): it shows the next time the isle is loaded.")
            .Header("Link")
            .Text(() => Game.World.IsPlaying ? $"Link has {Game.Link.Health / 8} of his {Game.Link.MaxHealth / 8} hearts." : "No game is played.")
            .Button("Fill his health", () => Game.Link.Heal(Game.Link.MaxHealth), "His hearts fill up (the game's refill) once the menu closes.",
                    enabled: () => Game.World.IsPlaying)
            .Submenu("About", () => new ModMenu("About Test World")
                .Text("A plain test ground for the engine: rooms, a dungeon, worlds, items, limits, cutscenes and more.")
                .Image(_portal, height: 64)
                .Text("Made with Triforge by Lejiww.")));
    }

    // Content: what the mod makes or reads from its folder (pictures, sounds).
    public override void LoadContent(ModContext ctx)
    {
        ctx.Progress("Link's colors", 6, 8);
        BuildRainbowLink();
        ctx.Progress("Music", 7, 8);
        BuildMusic(ctx);
    }

    // Tile behaviors under pictures: a pool of deep water in the world, in front of the house (16-pixel tiles
    // (14, 16) to (18, 18)), and a strip of ice across the grid's middle room (8-pixel room tiles 20-43, 44-47).
    private ModImage _pool, _ice;

    private void BuildTiles()
    {
        _pool = Rect(80, 48, 0xffc06020);   // the pictures' color is 0xAABBGGRR: blue
        _ice = Rect(192, 32, 0xfff0e0a0);
        Game.World.Tiles.SetOutdoors(_world, AreaX(14), AreaY(16), 10, 6, TileBehavior.DeepWater);
        // New tiles in the game's own layers (true colors, none of the game's graphics): a paved square left of
        // the house (ground: Link walks on it) under a striped awning (the top layer: over Link).
        var paving = Picture(64, 64, (x, y) => (x % 16 == 0 || y % 16 == 0) ? 0xff405060u
            : 0xff000000u | (uint)(120 + (x / 16 + y / 16) % 2 * 40) << 16 | (uint)(150 + y) << 8 | (uint)(180 - x));
        var awning = Picture(64, 24, (x, y) => y > 18 ? 0 : (x / 8) % 2 == 0 ? 0xff2020d0u : 0xfff0f0f0u);
        Game.World.Tiles.SetPicture(_world, AreaX(4), AreaY(14), paving);
        Game.World.Tiles.SetPicture(_world, AreaX(4), AreaY(13), awning, layer: TileLayer.Top);
        for (int y = 44; y < 48; y++)
            for (int x = 20; x < 44; x++)
                Game.World.Tiles.SetInRoom((RoomId)RoomAt(1, 1), x, y, TileBehavior.Ice);
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (Game.World.ModWorld == _world && Game.World.Area == HouseArea)
                Game.Graphics.DrawWorld(_pool, 0, AreaX(14), AreaY(16));   // over the ground, under Link (the game's sprites come first)
            if (RoomNumbers.Now == RoomAt(1, 1))
                Game.Graphics.DrawWorld(_ice, 0, Game.World.Rooms[(RoomId)RoomNumbers.Now].WorldX(160), Game.World.Rooms[(RoomId)RoomNumbers.Now].WorldY(352));
        });
    }

    private static ModImage Picture(int w, int h, Func<int, int, uint> rgba)
    {
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = rgba(x, y);
        return new ModImage(w, h, px);
    }

    private static ModImage Rect(int w, int h, uint rgba)
    {
        var px = new uint[w * h];
        Array.Fill(px, rgba);
        return new ModImage(w, h, px);
    }

    // Link in true colors in the world: the game's sheet repainted with a rainbow from top to bottom of each tile row
    // (colors no palette of the game could hold), his sword, shield and items too; the game's look back elsewhere.
    private void BuildRainbowLink()
    {
        var rainbow = Rainbow(Game.Graphics.Link.ColorSheet(Game.Graphics.Link.Original));
        Game.Events.World.AreaEntered.Subscribe(e =>
        {
            if (e.World == _world)
            {
                Game.Graphics.Link.ApplyColors(rainbow);
                // The sword and shield the game has loaded now (palette 5), repainted the same way.
                Game.Graphics.Link.ApplyItemColors(Rainbow(Game.Graphics.Link.ItemColorSheet(5)));
            }
            else
            {
                Game.Graphics.Link.ClearColors();
                Game.Graphics.Link.ClearItemColors();
            }
        });
        Game.Events.World.RoomEntered.Subscribe(_ =>
        {
            Game.Graphics.Link.ClearColors();
            Game.Graphics.Link.ClearItemColors();
        });
    }

    private static ModImage Rainbow(ModImage sheet)
    {
        var px = new uint[sheet.Width * sheet.Height];
        for (int y = 0; y < sheet.Height; y++)
            for (int x = 0; x < sheet.Width; x++)
            {
                uint c = sheet.GetPixel(x, y);
                if (c == 0)
                    continue;
                // Keep the shading (the gray level) and give it the hue of the row.
                double lum = ((c & 0xff) + (c >> 8 & 0xff) + (c >> 16 & 0xff)) / (3 * 255.0);
                double h = (y % 32) / 32.0 * 6;
                double r = Math.Clamp(Math.Abs(h - 3) - 1, 0, 1), g = Math.Clamp(2 - Math.Abs(h - 2), 0, 1), b = Math.Clamp(2 - Math.Abs(h - 4), 0, 1);
                double k = 0.35 + 0.65 * lum;
                px[y * sheet.Width + x] = 0xff000000 | (uint)(b * k * 255) << 16 | (uint)(g * k * 255) << 8 | (uint)(r * k * 255);
            }
        return new ModImage(sheet.Width, sheet.Height, px);
    }

    // The world's own music: a looping arpeggio, written once as a .wav file in the mod's folder.
    private void BuildMusic(ModContext ctx)
    {
        string path = ctx.PathOf("land.wav");
        if (!File.Exists(path))
            WriteArpeggio(path);
        Game.Events.World.AreaEntered.Subscribe(e =>
        {
            if (e.World == _world)
                Game.Sound.PlayMusicFile(ctx, "land.wav");
            else
                Game.Sound.StopMusic();
        });
        Game.Events.World.RoomEntered.Subscribe(_ => Game.Sound.StopMusic());
    }

    // 22.05 kHz mono 16-bit: the game converts any rate and channel count.
    private static void WriteArpeggio(string path)
    {
        const int rate = 22050, noteLen = rate / 6;
        double[] notes = { 261.6, 329.6, 392.0, 523.3, 392.0, 329.6, 293.7, 349.2, 440.0, 587.3, 440.0, 349.2 };
        int dataBytes = notes.Length * noteLen * 2;
        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8.ToArray()); w.Write(36 + dataBytes); w.Write("WAVE"u8.ToArray());
        w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2);
        w.Write((short)2); w.Write((short)16);
        w.Write("data"u8.ToArray()); w.Write(dataBytes);
        foreach (double f in notes)
            for (int i = 0; i < noteLen; i++)
            {
                double env = Math.Min(1, i / 200.0) * (1 - (double)i / noteLen);
                w.Write((short)(Math.Sin(2 * Math.PI * f * i / rate) * 6000 * env));
            }
    }

    // Test items, given on entering the grid (see TestItems.cs); X stays the game's map key.
    private void BuildItems(ModContext ctx)
    {
        var orb = ctx.RegisterItem(new ChargeOrb());
        var items = new List<ModItemType> { orb };
        for (int n = 1; n <= 24; n++)
            items.Add(ctx.RegisterItem(new NumberedItem(n)));
        // A welcome in French, each time (accented letters: made from the game's own).
        var welcome = Game.Texts.Add("Bienvenue dans la grille d'essai, [Name] ! Ici : clés, trésor, épreuves… "
            + "À gauche la grosse clé, à droite le coffre. Ça marche ? Où êtes-vous ? Noël, maïs, cœur, Ÿ, ñ.");
        Game.Events.World.RoomEntered.Subscribe(e =>
        {
            if ((int)e.Room.Id != RoomAt(2, 1))
                return;
            foreach (var it in items)
                if (!Game.Items.Mods.Has(it))
                    Game.Items.Mods.Give(it);
            welcome.Show();
        });
    }

    // The grid's top right room floats in a starry sky: the game's floor is hidden (its tiles still hold Link up)
    // and the mod's backdrop shows, moving at half the camera's speed for depth.
    private void BuildStarRoom()
    {
        var px = new uint[128 * 128];
        var rnd = new Random(7);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
                px[y * 128 + x] = 0xff000000u | (uint)(40 + y / 4) << 16 | (uint)(8 + y / 16) << 8 | 10;
        for (int i = 0; i < 60; i++)
            px[rnd.Next(128) * 128 + rnd.Next(128)] = rnd.Next(3) == 0 ? 0xff80e0ff : 0xfff0f0f0;
        var sky = new ModImage(128, 128, px);
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (RoomNumbers.Now != RoomAt(0, 2) || !StarrySky)
                return;
            Game.Graphics.HideGameLayers(background: true, foreground: false);
            Game.Graphics.DrawBackdropTiled(sky, 0, -Game.Camera.X / 2, -Game.Camera.Y / 2);
        });
    }

    // A second world with a layout of its own: 2 x 2 cells making one large area (the four cells around Link's
    // house), in autumn colors (a filter over the game's), with its map screen (X). An orange portal by the house
    // leads there; walking out of its bottom edge brings Link back above the house.
    private const int IslePortalX = PortalX + 3;
    private ModImage _islePortal;

    private void BuildIsle(ModContext ctx)
    {
        var isle = ctx.CreateWorld("Isle");
        isle.Name = "Ile d'automne";
        isle.SetSize(2, 2);
        isle.SetLarge(0x00);
        isle.SetMapFrom(0x00, HouseArea);
        isle.SetLookFrom(0x00, HouseArea);
        isle.SetColorFilter(-1, (i, c) => Season switch { 1 => Winter(c), 2 => c, _ => Autumn(c) });
        isle.JoinEdge(0x00, Facing.Down, null, (int)HouseArea);
        Game.World.ModWorlds.AddWarp(HouseArea, IslePortalX, PortalY, 1, 1, isle, isle.AddExit(0x00, 11, 18));
        _islePortal = Square(32, 0xff2090f0);
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (!Game.World.IsIndoors && Game.World.ModWorld == null && Game.World.Area == HouseArea && ShowPortals)
                Game.Graphics.DrawWorld(_islePortal, 0, AreaX(IslePortalX) - 8, AreaY(PortalY) - 8);
        });
    }

    // Greens turned to the reds and golds of autumn, other colors kept.
    private static uint Autumn(uint c)
    {
        int r = (int)(c & 0xff), g = (int)(c >> 8 & 0xff), b = (int)(c >> 16 & 0xff);
        if (g <= r || g <= b)
            return c;
        int nr = Math.Min(255, g + 40), ng = Math.Min(255, r + (g - r) / 3), nb = b / 2;
        return 0xff000000u | (uint)nb << 16 | (uint)ng << 8 | (uint)nr;
    }

    // Greens turned to the whites and pale blues of winter.
    private static uint Winter(uint c)
    {
        int r = (int)(c & 0xff), g = (int)(c >> 8 & 0xff), b = (int)(c >> 16 & 0xff);
        if (g <= r || g <= b)
            return c;
        int v = Math.Min(255, 150 + g / 2);
        return 0xff000000u | (uint)Math.Min(255, v + 20) << 16 | (uint)v << 8 | (uint)(v - 10);
    }

    // The first time Link enters the middle room, a cutscene: he steps in, the camera shows the locked door at the
    // top, a text, the camera comes back.
    private void BuildCutscene(ModContext ctx)
    {
        var scene = new Cutscene()
            .WalkBy(0, -56)
            .Face(Facing.Up)
            .CameraTo(Game.World.Rooms[(RoomId)RoomAt(1, 1)].WorldX(256), Game.World.Rooms[(RoomId)RoomAt(1, 1)].WorldY(40), 3)
            .Wait(40)
            .Say("La porte du haut est fermée à clé. La clé est dans la première salle.")
            .CameraBack(3);
        Game.Events.World.RoomEntered.Subscribe(e =>
        {
            if ((int)e.Room.Id != RoomAt(1, 1) || ctx.FileData.Get("SawDoor", false))
                return;
            ctx.FileData.Set("SawDoor", true);
            scene.Start();
        });
    }

    private void BuildLimits(ModContext ctx)
    {
        Game.Link.Limits.MaxHearts = 40;
        Game.Link.Limits.MaxMagic = 256;
        Game.Link.Limits.MaxRupees = 99999;
        Game.Link.Limits.MaxBombs = 150;
        Game.Link.Limits.MaxArrows = 150;
        Game.Events.World.RoomEntered.Subscribe(e =>
        {
            if ((int)e.Room.Id != RoomAt(2, 1))
                return;
            if (!ctx.FileData.Get("HeartsGiven", false))
            {
                ctx.FileData.Set("HeartsGiven", true);
                Game.Link.MaxHealth += FirstRoomHearts * 8;
                Game.Link.Heal(Game.Link.MaxHealth);
            }
            Game.Link.Bombs = 150;
            Game.Link.Arrows = 150;
        });
    }

    private void BuildCave()
    {
        Game.World.Overworld.SetTiles(HouseArea, CaveX, CaveY, new int[,]
        {
            { 0x0DD, 0x0DD },
            { 0x0DF, 0x0E0 },
            { 0x0E4, 0x0E5 },
        });
    }

    private static int RoomAt(int row, int col) => Grid + row * 16 + col;

    private void BuildGrid(ModContext ctx)
    {
        var header = Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition.Header;
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                var d = new RoomDefinition();
                header.CopyTo(d.Header, 0);
                d.Layout = Layout;
                d.Floor1 = 1;
                d.Floor2 = 14;
                // The door between the middle room and the top middle room is locked (both sides).
                bool lockedUp = row == 1 && col == 1, lockedDown = row == 0 && col == 1;
                if (row > 0) d.Doors[2].Add(new RoomDoor(Top, 1, lockedUp ? KeyDoor : NormalDoor));
                if (row < 2) d.Doors[2].Add(new RoomDoor(Bottom, 7, lockedDown ? KeyDoor : NormalDoor));
                if (row == 2 && col == 1)   // the way out: like the game's, a normal door with an exit door on it
                {
                    d.Doors[2].Add(new RoomDoor(Bottom, 7, NormalDoor));
                    d.Doors[2].Add(new RoomDoor(Bottom, 7, ExitDoor));
                }
                if (col > 0) d.Doors[2].Add(new RoomDoor(Left, 1, NormalDoor));
                if (col < 2) d.Doors[2].Add(new RoomDoor(Right, 7, NormalDoor));
                if (row == 2 && col == 1)   // the first room: a chest with a small key
                {
                    d.Objects[2].Add(RoomObject.Chest(31, 30));
                    d.Chests.Add(new RoomChest((ReceiptId)SmallKey));
                }
                if (row == 1 && col == 0)   // left: the big key
                {
                    d.Objects[2].Add(RoomObject.Chest(31, 30));
                    d.Chests.Add(new RoomChest((ReceiptId)BigKey));
                }
                if (row == 1 && col == 2)   // right: a big chest that needs it
                {
                    d.Objects[2].Add(RoomObject.BigChest(30, 30));
                    d.Chests.Add(new RoomChest((ReceiptId)ThreeHundredRupees, IsBig: true));
                }
                if (row == 0 && col == 0)   // top left: ten chests of 20 rupees (more than the game's 6 in a room)
                    for (int k = 0; k < 10; k++)
                    {
                        d.Objects[2].Add(RoomObject.Chest(18 + k % 5 * 6, 24 + k / 5 * 8));
                        d.Chests.Add(new RoomChest((ReceiptId)TwentyRupees));
                    }
                if (row == 1 && col == 1)
                {
                    d.Torches.Add(new RoomTorch(24, 24));
                    d.Torches.Add(new RoomTorch(38, 24));
                    d.Blocks.Add(new RoomBlock(31, 40));
                }
                Game.World.Rooms[(RoomId)RoomAt(row, col)].Set(d);
            }
        _dungeon = ctx.CreateDungeon("Grid");
        _dungeon.Name = "Grille d'essai";
        _dungeon.BossRoom = (RoomId)RoomAt(0, 1);   // no boss: the compass marks the top middle room, behind the locked door
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
                _dungeon.AddRoom((RoomId)RoomAt(row, col), floor: -1);   // B1, as entrance 9; shown on its map screen (X) once Link has its map
        var entrance = Game.World.Entrances.AddLike(BigRoomEntrance, (RoomId)RoomAt(2, 1), dungeon: _dungeon.DungeonId);   // entrance 9: a full 512 x 512 room, by its bottom door
        Game.World.Entrances.AddOverworldDoor(HouseArea, CaveX, CaveY + 1, entrance);
        var exit = Game.World.Exits.Add(HouseArea, CaveX, CaveY + 2);
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
                Game.World.Rooms[(RoomId)RoomAt(row, col)].Exit = exit;
    }

    internal static ModImage Square(int size, uint rgba)
    {
        var px = new uint[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = x < 2 || y < 2 || x >= size - 2 || y >= size - 2 ? 0xff000000 : rgba;
        return new ModImage(size, size, px);
    }

    // World pixel of a tile of the house area (its top left is 2048, 2560).
    private static int AreaX(int tile) => 4 * 512 + tile * 16;
    private static int AreaY(int tile) => 5 * 512 + tile * 16;
}
