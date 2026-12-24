using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>A mark of the world map (X outdoors) at a step of the story: its place (world pixels) and its icon.</summary>
/// <param name="X">Its place, x (world pixels).</param>
/// <param name="Y">Its place, y (world pixels).</param>
/// <param name="Icon">Its icon as the game's mark tables hold it (0: the blinking X; the game's: <see cref="GameMap.OriginalMarks"/>).</param>
public readonly record struct MapMark(int X, int Y, int Icon)
{
    /// <summary>A mark with one of the game's icons.</summary>
    public MapMark(int x, int y, MapIcon icon) : this(x, y, (int)icon) { }

    /// <summary>The number that blinks with a crystal (1-7; <see cref="GameMap.MarksNow"/>), 0: the game's, by the mark's place in the list.</summary>
    public int Number { get; init; }
}

/// <summary>The icons of the world map's marks.</summary>
public enum MapIcon
{
    /// <summary>The red X that blinks.</summary>
    BlinkingCross = 0,
    /// <summary>The green pendant (it blinks, as the other two).</summary>
    GreenPendant = 0x6038,
    /// <summary>The blue pendant.</summary>
    BluePendant = 0x6034,
    /// <summary>The red pendant.</summary>
    RedPendant = 0x6032,
    /// <summary>The Master Sword.</summary>
    MasterSword = 0x6234,
    /// <summary>A crystal.</summary>
    Crystal = 0x6434,
    /// <summary>A red crystal.</summary>
    RedCrystal = 0x6432,
    /// <summary>The castle's tower and the pyramid's mark.</summary>
    Skull = 0x6632,
}

/// <summary>A place's name on the world map (the Place names effect): the middle of the name (world pixels) and the name.</summary>
/// <param name="X">The name's middle, x (world pixels).</param>
/// <param name="Y">The name's middle, y (world pixels).</param>
/// <param name="Name">The name.</param>
public readonly record struct MapPlaceName(int X, int Y, string Name);

// Where the bird puts Link (the flute's places, the pyramid, the whirlpools), the flute map's icons, the world map's
// marks and place names.
public sealed partial class GameMap
{
    /// <summary>The flute's places (the bird's first 8).</summary>
    public const int FluteSpotCount = 8;

    private const int kPyramidRow = 8, kWhirlpoolFirstRow = 9;

    /// <summary>
    /// Where the bird puts Link when the flute's place <paramref name="spot"/> (0-7) is chosen: tile (x, y) of an area
    /// (16-pixel tiles from its top left; 0-63 in a large area), the view around him.
    /// </summary>
    public void SetFluteDestination(int spot, AreaId area, int tileX, int tileY)
    {
        if (spot is < 0 or >= FluteSpotCount) throw new ArgumentOutOfRangeException(nameof(spot));
        PlaceBird(spot, area, tileX, tileY);
    }

    /// <summary>Where the bird puts Link for the flute's place <paramref name="spot"/>: the area and Link's place (world pixels).</summary>
    public (AreaId Area, int X, int Y) FluteDestination(int spot) => BirdRow(spot);

    /// <summary>Where Link lands when he falls from the pyramid's top (Ganon's bat) - as a flute's place.</summary>
    public void SetPyramidLanding(AreaId area, int tileX, int tileY) => PlaceBird(kPyramidRow, area, tileX, tileY);

    /// <summary>
    /// The flute map's icon of place <paramref name="spot"/> (0-7), world pixels. Moved with
    /// <see cref="SetFluteIcon"/>; the game's: <see cref="OriginalFluteIcon"/>.
    /// </summary>
    public (int X, int Y) FluteIcon(int spot) =>
        Messaging.FluteIcons is { } own ? (own[spot][0], own[spot][1]) : Messaging.GameFluteIcon(spot);

    /// <summary>The game's own flute map icon of place <paramref name="spot"/>.</summary>
    public (int X, int Y) OriginalFluteIcon(int spot) => Messaging.GameFluteIcon(spot);

    /// <summary>The flute map's icon of place <paramref name="spot"/> moved (world pixels).</summary>
    public void SetFluteIcon(int spot, int x, int y)
    {
        if (spot is < 0 or >= FluteSpotCount) throw new ArgumentOutOfRangeException(nameof(spot));
        var icons = Enumerable.Range(0, FluteSpotCount).Select(i => { var (ix, iy) = FluteIcon(i); return new[] { ix, iy }; }).ToArray();
        icons[spot] = new[] { x, y };
        Messaging.FluteIcons = icons;
    }

    /// <summary>The flute map's icons back to the game's.</summary>
    public void ResetFluteIcons() => Messaging.FluteIcons = null;

    /// <summary>The areas that have a whirlpool, in the game's order.</summary>
    public IReadOnlyList<AreaId> Whirlpools
    {
        get
        {
            var a = GameData.Instance.Assets.Get("kWhirlpoolAreas");
            return Enumerable.Range(0, a.Length / 2).Select(i => (AreaId)BitConverter.ToUInt16(a, i * 2)).ToList();
        }
    }

    /// <summary>
    /// The whirlpool of area <paramref name="from"/> takes Link to tile (x, y) of area <paramref name="to"/>. An area with
    /// no whirlpool yet gets one in the list (its sprite placed on the map: <see cref="Area.AddSprite"/>).
    /// </summary>
    public void SetWhirlpool(AreaId from, AreaId to, int tileX, int tileY)
    {
        var list = Whirlpools.ToList();
        int j = list.IndexOf(from);
        if (j < 0)
        {
            var a = GameData.Instance.Assets.Get("kWhirlpoolAreas");
            var b = new byte[a.Length + 2];
            a.CopyTo(b, 0);
            b[a.Length] = (byte)(int)from;
            b[a.Length + 1] = (byte)((int)from >> 8);
            GameData.Instance.Assets.Replace("kWhirlpoolAreas", b);
            j = list.Count;
        }
        while (BirdRows <= kWhirlpoolFirstRow + j) AddBirdRow();
        PlaceBird(kWhirlpoolFirstRow + j, to, tileX, tileY);
    }

    /// <summary>Where the whirlpool of an area leads (the area and Link's place, world pixels), or null when it has none.</summary>
    public (AreaId Area, int X, int Y)? WhirlpoolDestination(AreaId from) =>
        Whirlpools.ToList().IndexOf(from) is var j and >= 0 ? BirdRow(kWhirlpoolFirstRow + j) : null;

    /// <summary>
    /// A whirlpool swallows Link here and now (outdoors, in play) and leaves him at (x, y), world pixels, of area
    /// <paramref name="to"/>, in either world: in the water he swims (with the flippers), on a bank he stands. The
    /// passage is the game's own (the whirl's sound, all blue, the other place). What whirlpools do when he touches
    /// them: <see cref="EventHub.WorldEvents.WhirlpoolEntering"/>. False: not now (indoors, a text, a transition).
    /// </summary>
    public bool TakeWhirlpool(AreaId to, int x, int y)
    {
        if (!WorldRegistry.Instance.IsPlaying || WorldRegistry.Instance.IsIndoors) return false;
        int row = kWhirlpoolFirstRow + Whirlpools.Count;   // the first row no whirlpool of the list uses
        while (BirdRows <= row) AddBirdRow();
        PlaceBirdAt(row, to, x, y);
        ModHost.World.WhirlpoolRow = row;
        Ram.submodule_index = 46;
        Ram.subsubmodule_index = 0;
        return true;
    }

    // ---- the world map's marks and names

    /// <summary>The steps of the story the world map has marks for (savegame_map_icons_indicator 0-8).</summary>
    public const int MarkStepCount = 9;

    /// <summary>The world map's marks at a step of the story (0-8; up to 7).</summary>
    public IReadOnlyList<MapMark> Marks(int step) => ToMarks((Messaging.MapMarks ?? Messaging.GameMapMarks())[step]);

    /// <summary>The game's own marks at a step of the story.</summary>
    public IReadOnlyList<MapMark> OriginalMarks(int step) => ToMarks(Messaging.GameMapMarks()[step]);

    /// <summary>The world map's marks at a step of the story (0-8), up to 7.</summary>
    public void SetMarks(int step, IEnumerable<MapMark> marks)
    {
        if (step is < 0 or >= MarkStepCount) throw new ArgumentOutOfRangeException(nameof(step));
        var all = (Messaging.MapMarks ?? Messaging.GameMapMarks()).Select(s => s.Select(m => (int[])m.Clone()).ToArray()).ToArray();
        var list = marks.Take(7).ToList();
        all[step] = Enumerable.Range(0, 7).Select(i => i < list.Count ? new[] { list[i].X, list[i].Y, list[i].Icon } : new[] { -1, 0, 0 }).ToArray();
        Messaging.MapMarks = all;
    }

    /// <summary>The world map's marks back to the game's.</summary>
    public void ResetMarks() => Messaging.MapMarks = null;

    /// <summary>
    /// The marks a world's map shows, asked each time it is drawn (true: the Dark World's; up to 7), whatever the step of
    /// the story; null, or an answer of null: those of the story (<see cref="Marks"/>).
    /// </summary>
    public Func<bool, IEnumerable<MapMark>> MarksNow
    {
        get => ModHost.World.MapMarksNow;
        set => ModHost.World.MapMarksNow = value;
    }

    /// <summary>
    /// The picture of a dungeon's boss beside his floor on the dungeon's map, asked while it shows (Link has the compass
    /// and the boss is not beaten); null, or an answer of null: the game's blinking skull.
    /// </summary>
    public Func<DungeonId, ModImage> BossPicture
    {
        get => ModHost.Menus.FloorBoss;
        set => ModHost.Menus.FloorBoss = value;
    }

    private static IReadOnlyList<MapMark> ToMarks(int[][] step) =>
        step.Where(m => m is { Length: 3 } && m[0] >= 0).Select(m => new MapMark(m[0], m[1], m[2])).ToList();

    /// <summary>The places' names of a world on the world map (the Place names effect): the Light World's or the Dark World's.</summary>
    public IReadOnlyList<MapPlaceName> PlaceNames(bool darkWorld) =>
        Triforge.Presentation.Hd.MapPlaceNames.Now[darkWorld ? 1 : 0].Select(n => new MapPlaceName(n.X, n.Y, n.Name)).ToList();

    /// <summary>The places' names of a world on the world map.</summary>
    public void SetPlaceNames(bool darkWorld, IEnumerable<MapPlaceName> names)
    {
        var now = Triforge.Presentation.Hd.MapPlaceNames.Now;
        var own = new[] { now[0], now[1] };
        own[darkWorld ? 1 : 0] = names.Select(n => (n.X, n.Y, n.Name ?? "")).ToArray();
        Triforge.Presentation.Hd.MapPlaceNames.Own = own;
    }

    /// <summary>The places' names back to the engine's.</summary>
    public void ResetPlaceNames() => Triforge.Presentation.Hd.MapPlaceNames.Own = null;

    // ---- the bird's table (kBirdTravel_*: a row a place)

    private static readonly (string Name, int Width)[] kBird =
    {
        ("ScreenIndex", 2), ("Map16LoadSrcOff", 2), ("ScrollX", 2), ("ScrollY", 2), ("LinkXCoord", 2), ("LinkYCoord", 2),
        ("CameraXScroll", 2), ("CameraYScroll", 2), ("Unk1", 1), ("Unk3", 1),
    };

    private static int BirdRows => GameData.Instance.Assets.Get("kBirdTravel_ScreenIndex").Length / 2;

    private static void AddBirdRow()
    {
        foreach (var (name, w) in kBird)
        {
            var a = GameData.Instance.Assets.Get("kBirdTravel_" + name);
            var b = new byte[a.Length + w];
            a.CopyTo(b, 0);
            GameData.Instance.Assets.Replace("kBirdTravel_" + name, b);
        }
    }

    private static (AreaId, int, int) BirdRow(int row)
    {
        int Get(string n) { var a = GameData.Instance.Assets.Get("kBirdTravel_" + n); return a[row * 2] | a[row * 2 + 1] << 8; }
        return ((AreaId)Get("ScreenIndex"), Get("LinkXCoord"), Get("LinkYCoord"));
    }

    // Link on a tile of an area and the view around him inside it, as the game's own rows place it.
    private static void PlaceBird(int row, AreaId area, int tileX, int tileY)
    {
        int a = (int)area, last = (WorldRegistry.Instance.Areas[area].IsLarge ? 1024 : 512) / 16 - 1;
        PlaceBirdAt(row, area, (a & 7) * 512 + Math.Clamp(tileX, 0, last) * 16, (a >> 3 & 7) * 512 + Math.Clamp(tileY, 0, last) * 16);
    }

    // The same, Link at world pixel (x, y).
    private static void PlaceBirdAt(int row, AreaId area, int x, int y)
    {
        int a = (int)area;
        int size = WorldRegistry.Instance.Areas[area].IsLarge ? 1024 : 512;
        int ox = (a & 7) * 512, oy = (a >> 3 & 7) * 512;
        x = Math.Clamp(x, ox, ox + size - 16);
        y = Math.Clamp(y, oy, oy + size - 16);
        int sx = Math.Clamp(x - 0x78, ox, ox + size - 0x100) & ~15;
        int sy = Math.Clamp(y - 0x70, oy, oy + size - 0xe2) & ~15;   // (0xe2: the lowest view the game knows; below it, a walk south would never end)
        int src = (sy - oy) / 16 * 0x80 + (sx - ox) / 16 * 2;
        void Set(string n, int v, int w)
        {
            var b = GameData.Instance.Assets.Get("kBirdTravel_" + n);
            b[row * w] = (byte)v;
            if (w == 2) b[row * 2 + 1] = (byte)(v >> 8);
            GameData.Instance.Assets.Replace("kBirdTravel_" + n, b);
        }
        Set("ScreenIndex", a, 2);
        Set("LinkXCoord", x, 2);
        Set("LinkYCoord", y, 2);
        Set("ScrollX", sx, 2);
        Set("ScrollY", sy, 2);
        Set("Map16LoadSrcOff", src, 2);
        Set("CameraXScroll", sx + 0x85, 2);
        Set("CameraYScroll", sy + 0x6d, 2);
        Set("Unk1", 0, 1);
        Set("Unk3", 0, 1);
    }
}
