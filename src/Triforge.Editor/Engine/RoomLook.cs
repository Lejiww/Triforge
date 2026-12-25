using System.Text.RegularExpressions;
using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>
/// An object of the Rooms tool's palette: the game's object (family, id, the size the game's rooms most use), its name
/// and kind, how many of the game's rooms use it, and its picture as this room's look draws it (RGBA 0xAABBGGRR,
/// W x H tiles of 8 pixels from (X0, Y0) tiles of its place; see-through where the room's bare floor shows).
/// </summary>
public sealed record RoomPiece(int Family, int Id, int Sx, int Sy, string Name, string Kind, int Count, int X0, int Y0, int W, int H, uint[] Rgba)
{
    /// <summary>Words to find it by (besides its name and heading).</summary>
    public string Words { get; init; } = "";
    /// <summary>Used by the game's rooms of this room's style (its graphics).</summary>
    public bool Here { get; init; }
}

/// <summary>What a frame of the Rooms tool is on the room: an object, a door, a pushable block, a torch.</summary>
public enum RoomItemKind { Object, Door, Block, Torch }

/// <summary>A thing of the room open and its frame (pixels of the room): which layer's, which one of its list.</summary>
public sealed record RoomItem(RoomItemKind Kind, int Layer, int Index, int X, int Y, int W, int H, string Name)
{
    public bool Contains(int px, int py) => px >= X && py >= Y && px < X + W && py < Y + H;
}

/// <summary>
/// The rooms' objects as the game draws them (call on the engine's thread through its methods): the palette of a
/// room's look and the frames of its objects, each object drawn alone by the game's own routines in that look
/// (Game.Graphics.Object).
/// </summary>
public static class RoomLook
{
    public static readonly string[] Kinds =
    {
        "Walls & ceilings", "Floors & carpets", "Pits, water & edges", "Stairs & ladders", "Chests, pots & blocks",
        "Rails & rides", "Decor & others",
    };

    // the game's door places (Dungeon.cs's kDoorPositionToTilemapOffs_*: byte offsets in the room's 64-wide tilemap)
    public static readonly ushort[][] DoorPlaces =
    {
        new ushort[] { 0x21c, 0x23c, 0x25c, 0x39c, 0x3bc, 0x3dc, 0x121c, 0x123c, 0x125c, 0x139c, 0x13bc, 0x13dc },
        new ushort[] { 0xd1c, 0xd3c, 0xd5c, 0xb9c, 0xbbc, 0xbdc, 0x1d1c, 0x1d3c, 0x1d5c, 0x1b9c, 0x1bbc, 0x1bdc },
        new ushort[] { 0x784, 0xf84, 0x1784, 0x78a, 0xf8a, 0x178a, 0x7c4, 0xfc4, 0x17c4, 0x7ca, 0xfca, 0x17ca },
        new ushort[] { 0x7b4, 0xfb4, 0x17b4, 0x7ae, 0xfae, 0x17ae, 0x7f4, 0xff4, 0x17f4, 0x7ee, 0xfee, 0x17ee },
    };

    public static readonly string[] Sides = { "Top wall", "Bottom wall", "Left wall", "Right wall" };

    /// <summary>A door's frame (pixels): 4 tiles wide and 3 high in a top or bottom wall, 3 wide and 4 high in a side wall.</summary>
    public static (int X, int Y, int W, int H) DoorFrame(int side, int pos)
    {
        int t = DoorPlaces[side & 3][Math.Clamp(pos, 0, 11)] / 2;
        return (t % 64 * 8, t / 64 * 8, side < 2 ? 32 : 24, side < 2 ? 24 : 32);
    }

    // ---------------------------------------------------------------- names

    /// <summary>An object's name in plain words (PieceNames), else from the game's code names ("WallWoodBotHIGHNW09" is "Wall wood bot high NW").</summary>
    public static string Name(int family, int id) => PieceNames.Of(family, id)?.Name ?? CodeName(family, id);

    /// <summary>An object's heading in the palette.</summary>
    public static string KindOf(int family, int id) => PieceNames.Of(family, id)?.Kind ?? KindOf(CodeName(family, id));

    /// <summary>An object's search words: its plain ones and its code name.</summary>
    public static string WordsOf(int family, int id) => (PieceNames.Of(family, id)?.Words ?? "") + " " + CodeName(family, id);

    private static string CodeName(int family, int id)
    {
        string raw = family switch
        {
            1 => Enum.GetName(typeof(RoomObjectId), id),
            2 => Enum.GetName(typeof(RoomSingleObject), id),
            _ => Enum.GetName(typeof(RoomSpecialObject), id),
        };
        if (raw == null) return $"Object {family}-{id:X2}";
        raw = Regex.Replace(raw, "(LR|UD|4Way)?[0-9A-F]{2}$", "");
        raw = Regex.Replace(raw, "^(Single|Special)_?", "");
        raw = raw.Replace("HIGH", "High").Replace("LOW", "Low").Replace("NA", "Unnamed").Replace("BG2", "Layer2").Trim('_');
        if (raw.Length == 0) return $"Object {family}-{id:X2}";
        string w = Events.Words(raw);
        return char.ToUpperInvariant(w[0]) + w[1..];
    }

    public static string KindOf(string name)
    {
        string n = name.ToLowerInvariant();
        if (n.Contains("chest") || n.Contains("pot") || n.Contains("block") || n.Contains("peg") || n.Contains("switch")) return Kinds[4];
        if (n.Contains("stair") || n.Contains("ladder")) return Kinds[3];
        if (n.Contains("pit") || n.Contains("water") || n.Contains("hole") || n.Contains("edge") || n.Contains("jump") || n.Contains("falling")) return Kinds[2];
        if (n.Contains("floor") || n.Contains("carpet")) return Kinds[1];
        if (n.Contains("wall") || n.Contains("ceiling") || n.Contains("corner") || n.Contains("column") || n.Contains("curtain")) return Kinds[0];
        if (n.Contains("rail") || n.Contains("ride") || n.Contains("cane") || n.Contains("pipe")) return Kinds[5];
        return Kinds[6];
    }

    public static string NameOf(RoomObject o) => Name(RoomObjectBytes.Family(o), RoomObjectBytes.Id(o));

    // ---------------------------------------------------------------- the game's use of its objects

    private sealed class Use
    {
        public int Count;
        public readonly Dictionary<int, int> ByTileSet = new();
        public readonly Dictionary<(int, int), int> Sizes = new();
    }

    private static Dictionary<(int Family, int Id), Use> s_use;

    // how the game's rooms use each object: in all, by tile set, at which size (once)
    private static Dictionary<(int, int), Use> Uses()
    {
        if (s_use != null) return s_use;
        s_use = new();
        for (int r = 0; r < MapCatalog.RoomCount; r++)
        {
            var d = Game.World.Rooms[r].Original;
            foreach (var layer in d.Objects)
                foreach (var o in layer)
                {
                    var key = (RoomObjectBytes.Family(o), RoomObjectBytes.Id(o));
                    if (!s_use.TryGetValue(key, out var u)) s_use[key] = u = new Use();
                    u.Count++;
                    u.ByTileSet[d.TileSet] = u.ByTileSet.GetValueOrDefault(d.TileSet) + 1;
                    var size = (RoomObjectBytes.SizeX(o), RoomObjectBytes.SizeY(o));
                    u.Sizes[size] = u.Sizes.GetValueOrDefault(size) + 1;
                }
        }
        return s_use;
    }

    /// <summary>
    /// The palette of a room's look: every object the game's rooms use, drawn as this room draws it (those that draw
    /// nothing here left out), the ones of the rooms with its tile set first, then the most used. Its look: its header and
    /// floor as they are now (a room made here is not in the game's data).
    /// </summary>
    public static Task<List<RoomPiece>> Palette(int room, byte[] header, int floor) => GameEngine.Run(() =>
    {
        var uses = Uses();
        int tileSet = header[2];
        Game.Graphics.UseLook(room, header, floor);
        var list = new List<(RoomPiece Piece, int Here)>();
        foreach (var ((fam, id), u) in uses)
        {
            var (sx, sy) = u.Sizes.OrderByDescending(s => s.Value).First().Key;
            var p = Game.Graphics.Object(room, fam, id, sx, sy, 0);
            if (p.IsEmpty || p.Rgba.All(c => c == 0)) continue;
            int here = u.ByTileSet.GetValueOrDefault(tileSet);
            list.Add((new RoomPiece(fam, id, sx, sy, Name(fam, id), KindOf(fam, id), u.Count, p.X0, p.Y0, p.W, p.H, p.Rgba)
            { Words = WordsOf(fam, id), Here = here > 0 }, here));
        }
        return list.OrderByDescending(x => x.Here).ThenByDescending(x => x.Piece.Count).Select(x => x.Piece).ToList();
    });

    /// <summary>
    /// The frames of a room's things (pixels of the room): each object as the game draws it alone (one that draws
    /// nothing: a tile at its place, to choose it), each door, pushable block (16 x 16) and torch.
    /// </summary>
    public static Task<List<RoomItem>> Items(int room, RoomShape shape) => GameEngine.Run(() =>
    {
        var list = new List<RoomItem>();
        for (int l = 0; l < 3; l++)
            for (int i = 0; i < shape.Objects[l].Count; i++)
            {
                var o = shape.Objects[l][i];
                var p = Game.Graphics.Object(room, RoomObjectBytes.Family(o), RoomObjectBytes.Id(o), RoomObjectBytes.SizeX(o), RoomObjectBytes.SizeY(o), Math.Min(l, 1));
                var (x, y, w, h) = p.IsEmpty ? (o.X * 8, o.Y * 8, 8, 8) : ((o.X + p.X0) * 8, (o.Y + p.Y0) * 8, p.W * 8, p.H * 8);
                list.Add(new RoomItem(RoomItemKind.Object, l, i, x, y, w, h, NameOf(o)));
            }
        for (int l = 0; l < 3; l++)
            for (int i = 0; i < shape.Doors[l].Count; i++)
            {
                var d = shape.Doors[l][i];
                if (d.Position >= 12) continue;
                var (x, y, w, h) = DoorFrame((int)d.Side & 3, d.Position);
                list.Add(new RoomItem(RoomItemKind.Door, l, i, x, y, w, h, DoorTypeName(d.Type)));
            }
        for (int i = 0; i < shape.Blocks.Count; i++)
        {
            int t = (shape.Blocks[i] & 0x3fff) / 2;
            list.Add(new RoomItem(RoomItemKind.Block, (shape.Blocks[i] & 0x4000) != 0 ? 2 : 0, i, t % 64 * 8, t / 64 * 8, 16, 16, "Pushable block"));
        }
        for (int i = 0; i < shape.Torches.Count; i++)
        {
            int t = (shape.Torches[i] & 0x3fff) / 2;
            list.Add(new RoomItem(RoomItemKind.Torch, (shape.Torches[i] & 0x4000) != 0 ? 2 : 0, i, t % 64 * 8, t / 64 * 8, 16, 16,
                (shape.Torches[i] & 0x8000) != 0 ? "Torch (lit)" : "Torch"));
        }
        return list;
    });

    /// <summary>
    /// Every object the game's rooms use, at the size they most use it, with the game room whose look uses it most
    /// (its tile set's): to see and name them all (the self test's sheets).
    /// </summary>
    internal static Task<List<(int Family, int Id, int Sx, int Sy, int Room, int Count, string Name)>> AllPieces() => GameEngine.Run(() =>
    {
        var list = new List<(int, int, int, int, int, int, string)>();
        foreach (var ((fam, id), u) in Uses().OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item2))
        {
            var (sx, sy) = u.Sizes.OrderByDescending(s => s.Value).First().Key;
            int set = u.ByTileSet.OrderByDescending(s => s.Value).First().Key;
            int room = Enumerable.Range(0, MapCatalog.RoomCount).First(r => Game.World.Rooms[r].Original.TileSet == set);
            list.Add((fam, id, sx, sy, room, u.Count, Name(fam, id)));
        }
        return list;
    });

    // the door types in plain words, the most used first
    private static readonly (RoomDoorType Type, string Name)[] kDoorNames =
    {
        (RoomDoorType.Normal, "Doorway"), (RoomDoorType.SmallKey, "Locked door (a small key opens it)"),
        (RoomDoorType.BigKey, "Big key door"), (RoomDoorType.Shutters, "Shutters (open when the room is cleared)"),
        (RoomDoorType.Shutter, "Shutter"), (RoomDoorType.ShutterTrapUpRight, "Shutter closing behind Link (going up or right)"),
        (RoomDoorType.ShutterTrapDownLeft, "Shutter closing behind Link (going down or left)"), (RoomDoorType.Bombable, "Cracked wall (a bomb opens it)"),
        (RoomDoorType.LargeExplosion, "Wall a big explosion breaks"), (RoomDoorType.Slashable, "Curtain (the sword cuts it)"),
        (RoomDoorType.LayerChange, "Doorway to the other layer"), (RoomDoorType.ExitToOverworld, "Way out to the overworld"),
        (RoomDoorType.Entrance, "Building entrance"), (RoomDoorType.LargeEntrance, "Large entrance"), (RoomDoorType.LargeEntrance2, "Large entrance (2)"),
        (RoomDoorType.CaveEntrance, "Cave entrance"), (RoomDoorType.CaveEntrance2, "Cave entrance (2)"), (RoomDoorType.WaterfallTunnel, "Waterfall tunnel"),
        (RoomDoorType.ThroneRoom, "Throne room door"), (RoomDoorType.WarpRoom, "Warp room door"),
        (RoomDoorType.SmallKeyStairs1, "Locked stairs (small key)"), (RoomDoorType.SmallKeyStairs2, "Locked stairs (small key, 2)"),
        (RoomDoorType.SmallKeyStairs3, "Locked stairs (small key, 3)"), (RoomDoorType.SmallKeyStairs4, "Locked stairs (small key, 4)"),
        (RoomDoorType.Invisible, "Invisible doorway"), (RoomDoorType.Normal2, "Doorway (2)"), (RoomDoorType.Normal3, "Doorway (3)"),
        (RoomDoorType.Type04, "Doorway (4)"), (RoomDoorType.Type36, "Special door (36)"), (RoomDoorType.Type38, "Special door (38)"),
    };

    /// <summary>A door type in plain words.</summary>
    public static string DoorTypeName(int type) => kDoorNames.FirstOrDefault(n => (int)n.Type == type).Name ?? $"Door (type {type:X2})";

    /// <summary>The door types offered, the most used first.</summary>
    public static readonly (int Type, string Name)[] DoorTypes = kDoorNames.Select(n => ((int)n.Type, n.Name))
        .Concat(Enum.GetValues<RoomDoorType>().Distinct().Where(t => kDoorNames.All(n => n.Type != t)).Select(t => ((int)t, Events.Words(t.ToString())))).ToArray();
}
