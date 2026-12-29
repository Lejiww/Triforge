using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Triforge.RomData;

/// <summary>
/// The dungeons' rooms: what the asset tool extracts of each (extract_resources.py, print_room: its dungeon-N.yaml,
/// default_rooms.yaml and overlay_rooms.yaml, here kept in memory), then what it compiles from them
/// (compile_resources.py: print_dungeon_rooms, print_dungeon_sprites, print_dungeon_secrets).
/// </summary>
internal static class Dungeon
{
    internal sealed class Obj
    {
        public int X, Y;
        /// <summary>"W*H" (the first kind only), else null.</summary>
        public string S;
        public string N;
    }

    internal sealed class Door { public int Type, Pos, Dir; }

    internal sealed class Layer
    {
        public List<Obj> Objs = new();
        /// <summary>null: none written (the tool drops an empty list).</summary>
        public List<Door> Doors;
    }

    internal sealed class Header
    {
        public int Floor1, Floor2, Layout, StartQuadrant, LightsOut, Palette, Blockset, Enemyblk, TeleMsg, SortSprites;
        public string Bg2, Collision, Effect, Tag0, Tag1;
        public (int Room, int Plane) Hole0Dest, Stair0Dest, Stair1Dest, Stair2Dest, Stair3Dest;
        public bool PitsHurtPlayer;
    }

    internal sealed class Entrance
    {
        public int Index, Room;
        public int[] ScrollXy, PlayerXy, CameraXy;
        public int Blockset, DoorwayOrientation, Plane, LadderLevel, Floor, AssociatedEntranceIndex;
        public string Music, Palace;
        public string[] Quadrants;
        public int[] RepairScrollBounds;
        /// <summary>("none") / ("none_0xffff") / (kind, x, y).</summary>
        public (string Kind, int X, int Y) HouseExitDoor;
    }

    internal sealed class Room
    {
        public Header Header;
        /// <summary>(x, y, upper/lower, name, drop or null).</summary>
        public List<(int X, int Y, string Floor, string Name, string Drop)> Sprites = new();
        public List<(int X, int Y, string Name)> Secrets = new();
        /// <summary>A chest: its content, big ("N!" in the tool).</summary>
        public List<(int Data, bool Big)> Chests = new();
        public List<Entrance> Entrances = new();
        public List<Entrance> StartingPoints;
        public Layer[] Layers = new Layer[3];
    }

    internal sealed class All
    {
        public Room[] Rooms;
        public List<Obj>[] Default, Overlay;
    }

    // ------------------------------------------------------------------ extraction

    public static All Extract(Rom rom, RomLayout L)
    {
        var chestInfo = ChestInfo(rom, L);
        var entrances0 = EntranceInfo(rom, L, 0);
        var entrances1 = EntranceInfo(rom, L, 1);
        var pits = new HashSet<int>(Enumerable.Range(0, 57).Select(i => rom.GetWord(L.PitsHurtPlayer + i * 2)));
        var all = new All { Rooms = new Room[320], Default = new List<Obj>[8], Overlay = new List<Obj>[19] };
        for (int i = 0; i < 320; i++)
            all.Rooms[i] = ExtractRoom(rom, L, i, chestInfo, entrances0, entrances1, pits);
        for (int i = 0; i < 19; i++)
        {
            int p = L.OverlayRooms + i * 3;
            var (_, objs, doors) = DecodeRoomObjects(rom, rom.GetByte(p) | rom.GetByte(p + 1) << 8 | rom.GetByte(p + 2) << 16);
            if (doors != null)
                throw new InvalidDataException("overlay room with doors");
            all.Overlay[i] = objs;
        }
        for (int i = 0; i < 8; i++)
        {
            int p = L.DefaultRooms + i * 3;
            var (_, objs, doors) = DecodeRoomObjects(rom, rom.GetByte(p) | rom.GetByte(p + 1) << 8 | rom.GetByte(p + 2) << 16);
            if (doors != null)
                throw new InvalidDataException("default room with doors");
            all.Default[i] = objs;
        }
        return all;
    }

    private static (int P, List<Obj> Objs, List<Door> Doors) DecodeRoomObjects(Rom rom, int p)
    {
        var objs = new List<Obj>();
        while (true)
        {
            int p0 = rom.GetByte(p), p1 = rom.GetByte(p + 1), p2 = rom.GetByte(p + 2);
            int A = p0 | p1 << 8;
            if (A == 0xffff)
                return (p + 2, objs, null);
            if (A == 0xfff0)
            {
                p += 2;
                break;
            }
            if ((A & 0xfc) != 0xfc)
            {
                int index = p2;
                int dst = (p1 >> 2) << 7;
                dst |= (p0 & 0xfc) >> 1;
                int X = (dst >> 1) & 0x3f, Y = (dst >> 7) & 0x3f;
                int W = p0 & 3, H = p1 & 3;
                if (index < 0xf8)
                    objs.Add(new Obj { X = X, Y = Y, S = $"{W}*{H}", N = Names.Type0Names[index] });
                else
                {
                    int index2 = (index & 7) << 4 | H << 2 | W;
                    objs.Add(new Obj { X = X, Y = Y, N = Names.Type1Names[index2] });
                }
            }
            else
            {
                // subtype 2: 111111xx xxxxyyyy yyiiiiii
                int X = (p0 << 4 | p1 >> 4) & 0x3f;
                int Y = (p1 << 2 | p2 >> 6) & 0x3f;
                objs.Add(new Obj { X = X, Y = Y, N = Names.Type2Names[p2 & 0x3f] });
            }
            p += 3;
        }
        var doors = new List<Door>();
        while (true)
        {
            int A = rom.GetByte(p) | rom.GetByte(p + 1) << 8;
            if (A == 0xffff)
                return (p + 2, objs, doors);
            doors.Add(new Door { Type = rom.GetByte(p + 1), Pos = rom.GetByte(p) >> 4, Dir = A & 3 });
            p += 2;
        }
    }

    private static Dictionary<int, List<(int, bool)>> ChestInfo(Rom rom, RomLayout L)
    {
        var all = new Dictionary<int, List<(int, bool)>>();
        int ea = L.Chests;
        for (int i = 0; i < 504 / 3; i++)
        {
            int room = rom.GetWord(ea + i * 3);
            int data = rom.GetByte(ea + i * 3 + 2);
            if (!all.TryGetValue(room & 0x7fff, out var l))
                all[room & 0x7fff] = l = new List<(int, bool)>();
            l.Add((data, (room & 0x8000) != 0));
        }
        return all;
    }

    private static readonly Dictionary<int, string> kQuadrantNames = new() { [0] = "upper_left", [2] = "lower_left", [16] = "upper_right", [18] = "lower_right" };

    private static (int Room, Entrance E) EntranceOne(Rom rom, RomLayout L, int i, int set)
    {
        var T = set == 0 ? L.Entrances : L.StartingPoints;
        int room = rom.GetWord(T.Room + i * 2);
        int playerX = rom.GetWord(T.PlayerX + i * 2) - ((room & 0x00f) << 9);
        int playerY = rom.GetWord(T.PlayerY + i * 2) - ((room & 0x1f0) << 5);
        int q = rom.GetByte(T.Quadrant1 + i);
        var y = new Entrance
        {
            Index = i,
            ScrollXy = new[] { rom.GetWord(T.ScrollX + i * 2) - ((room & 0x00f) << 9), rom.GetWord(T.ScrollY + i * 2) - ((room & 0x1f0) << 5) },
            PlayerXy = new[] { playerX, playerY },
            CameraXy = new[] { rom.GetWord(T.CameraX + i * 2), rom.GetWord(T.CameraY + i * 2) },
            Blockset = rom.GetByte(T.Blockset + i),
            Music = Names.MusicNames[rom.GetByte(T.Music + i)],
            Palace = Names.PalaceNames[(rom.GetInt8(T.Palace + i) + 2) >> 1],
            DoorwayOrientation = set == 0 ? rom.GetInt8(T.DoorwayOrientation + i) : 0,
            Plane = rom.GetByte(T.StartingBg + i) & 0xf,
            LadderLevel = rom.GetByte(T.StartingBg + i) >> 4,
            Quadrants = new[] { (q & 0x20) != 0 ? "double_x" : "single_x", (q & 0x2) != 0 ? "double_y" : "single_y", kQuadrantNames[rom.GetByte(T.Quadrant2 + i)] },
            Floor = rom.GetInt8(T.Floor + i),
        };
        // get_se
        {
            int baseX = (room & 0xf) * 2, baseY = (room >> 4) * 2;
            int ym = (y.PlayerXy[1] & 0x100) >> 8, xm = (y.PlayerXy[0] & 0x100) >> 8;
            int se = T.RelativeCoords;
            int hu = rom.GetByte(se + i * 8 + 0) - baseY - ym;
            int fu = rom.GetByte(se + i * 8 + 1) - baseY;
            int hd = rom.GetByte(se + i * 8 + 2) - baseY - ym;
            int fd = rom.GetByte(se + i * 8 + 3) - baseY - 1;
            int qqq = room >= 242 && y.Quadrants[0] == "single_x" ? xm : 0;
            int hl = rom.GetByte(se + i * 8 + 4) - baseX - xm;
            int fl = rom.GetByte(se + i * 8 + 5) - baseX - qqq;
            int hr = rom.GetByte(se + i * 8 + 6) - baseX - xm;
            int fr = rom.GetByte(se + i * 8 + 7) - baseX - 1 - qqq;
            int[] r = { hu, fu, hd, fd, hl, fl, hr, fr };
            if (r.Any(v => v != 0))
                y.RepairScrollBounds = r;
        }
        int x = rom.GetWord(T.DoorSettings + i * 2);
        y.HouseExitDoor = x == 0 ? ("none", 0, 0) : x == 0xffff ? ("none_0xffff", 0, 0)
            : ((x & 0x8000) != 0 ? "bombable" : "wooden", (x & 0x7e) >> 1, (x & 0x3f80) >> 7);
        if (set != 0)
            y.AssociatedEntranceIndex = rom.GetWord(L.StartingPointEntrance + i * 2);
        return (room, y);
    }

    private static Dictionary<int, List<Entrance>> EntranceInfo(Rom rom, RomLayout L, int set)
    {
        var r = new Dictionary<int, List<Entrance>>();
        for (int i = 0; i < (set == 0 ? 133 : 7); i++)
        {
            var (room, y) = EntranceOne(rom, L, i, set);
            if (!r.TryGetValue(room, out var l))
                r[room] = l = new List<Entrance>();
            l.Add(y);
        }
        return r;
    }

    /// <summary>A header's value by its name; one the game has none for (a hack's unused rooms: any bytes) is the first, nothing.</summary>
    private static string NameOrFirst(string[] names, int value) => names[value < names.Length ? value : 0];

    private static Room ExtractRoom(Rom rom, RomLayout L, int roomIndex, Dictionary<int, List<(int, bool)>> chestInfo,
        Dictionary<int, List<Entrance>> entrances0, Dictionary<int, List<Entrance>> entrances1, HashSet<int> pits)
    {
        int p = L.RoomData + roomIndex * 3;
        int roomAddr = rom.GetByte(p) | rom.GetByte(p + 1) << 8 | rom.GetByte(p + 2) << 16;
        p = L.RoomHeaderBank | rom.GetWord(L.RoomHeaderOffs + roomIndex * 2);
        if (p == L.RoomHeaderNone || (p & 0xffff) is < 0x8000 or > 0x10000 - 14)   // (or out of its bank: a hack's unused rooms)
            p = L.RoomHeaderZeros;   // just some place with zeros
        int floor = rom.GetByte(roomAddr), layout = rom.GetByte(roomAddr + 1);
        int flags = rom.GetByte(p + 0);
        int p7 = rom.GetByte(p + 7), p8 = rom.GetByte(p + 8);
        int sprEa = 0x890000 + rom.GetWord(L.RoomSprites + roomIndex * 2);

        var room = new Room
        {
            Header = new Header
            {
                Floor1 = floor & 0xf, Floor2 = floor >> 4, Layout = layout >> 2, StartQuadrant = layout & 3,
                Bg2 = Names.Bg2[flags >> 5],
                Collision = NameOrFirst(Names.CollisionNames, flags >> 2 & 7),
                LightsOut = flags & 1,
                Palette = rom.GetByte(p + 1), Blockset = rom.GetByte(p + 2), Enemyblk = L.RoomSpriteSets.TryGetValue(roomIndex, out int set) ? set : rom.GetByte(p + 3),
                Effect = NameOrFirst(Names.EffectNames, rom.GetByte(p + 4)),
                Tag0 = NameOrFirst(Names.TagNames, rom.GetByte(p + 5)), Tag1 = NameOrFirst(Names.TagNames, rom.GetByte(p + 6)),
                Hole0Dest = (rom.GetByte(p + 9), p7 & 3),
                Stair0Dest = (rom.GetByte(p + 10), p7 >> 2 & 3),
                Stair1Dest = (rom.GetByte(p + 11), p7 >> 4 & 3),
                Stair2Dest = (rom.GetByte(p + 12), p7 >> 6 & 3),
                Stair3Dest = (rom.GetByte(p + 13), p8 & 3),
                TeleMsg = Text.MessageId(rom.GetWord(L.RoomTeleMsg + roomIndex * 2), L),
                SortSprites = rom.GetByte(sprEa),
                PitsHurtPlayer = pits.Contains(roomIndex),
            },
        };

        // get_sprites
        int ea = sprEa + 1;
        while (rom.GetByte(ea) != 0xff)
        {
            int y = rom.GetByte(ea), x = rom.GetByte(ea + 1), type = rom.GetByte(ea + 2);
            if (type == 0xe4)
            {
                if (y == 0xfe || y == 0xfd)
                {
                    var last = room.Sprites[^1];
                    room.Sprites[^1] = (last.X, last.Y, last.Floor, last.Name, y == 0xfe ? "drop_key" : "drop_big_key");
                    ea += 3;
                    continue;
                }
            }
            else if (x >= 0xe0)
            {
                room.Sprites.Add((x & 0x1f, y & 0x1f, (y >> 7) != 0 ? "lower" : "upper", Names.SpriteNames[type + 0x100], null));
                ea += 3;
                continue;
            }
            int subtype = (x >> 5) | ((y >> 5) & 3) << 3;
            string name = Names.SpriteNames[type];
            if (subtype != 0)
            {
                int k = name.IndexOf('-');
                if (k < 0)
                    throw new InvalidDataException($"sprite {name}");
                name = name.Substring(0, k) + "." + subtype + name.Substring(k);
            }
            room.Sprites.Add((x & 0x1f, y & 0x1f, (y >> 7) != 0 ? "lower" : "upper", name, null));
            ea += 3;
        }

        // get_secrets
        ea = 0x810000 | rom.GetWord(L.RoomSecrets + roomIndex * 2);
        while (rom.GetWord(ea) != 0xffff)
        {
            int pos = rom.GetWord(ea);
            if (pos % 2 != 0)
                throw new InvalidDataException("room secret");
            room.Secrets.Add((pos / 2 % 64, pos / 2 / 64, Names.SecretNames[rom.GetByte(ea + 2)]));
            ea += 3;
        }

        if (chestInfo.TryGetValue(roomIndex, out var chests))
            room.Chests.AddRange(chests);
        room.Entrances = entrances0.GetValueOrDefault(roomIndex) ?? new List<Entrance>();
        if (entrances1.TryGetValue(roomIndex, out var sp))
            room.StartingPoints = sp;

        p = roomAddr + 2;
        for (int l = 0; l < 3; l++)
        {
            var (np, objs, doors) = DecodeRoomObjects(rom, p);
            p = np;
            room.Layers[l] = new Layer { Objs = objs, Doors = doors is { Count: > 0 } ? doors : null };
        }
        return room;
    }

    // ------------------------------------------------------------------ compilation

    private static readonly Dictionary<string, int> kType0Rev = Overworld.Rev(Names.Type0Names);
    private static readonly Dictionary<string, int> kType1Rev = Overworld.Rev(Names.Type1Names);
    private static readonly Dictionary<string, int> kType2Rev = Overworld.Rev(Names.Type2Names);

    private static int? PrintLayer(List<int> data, List<Obj> objs, List<Door> doors)
    {
        int? doorOffset = null;
        foreach (var o in objs)
        {
            int p0, p1, p2;
            if (kType0Rev.TryGetValue(o.N, out int index))   // 0 - 0xf7
            {
                int w = o.S[0] - '0', h = o.S[2] - '0';
                if (w is < 0 or > 3 || h is < 0 or > 3)
                    throw new InvalidDataException("object size");
                p0 = o.X * 4 + w;
                p1 = o.Y * 4 + h;
                p2 = index;
            }
            else if (kType1Rev.TryGetValue(o.N, out index))
            {
                p0 = o.X * 4 + (index >> 0 & 3);
                p1 = o.Y * 4 + (index >> 2 & 3);
                p2 = (index >> 4) + 0xf8;
            }
            else if (kType2Rev.TryGetValue(o.N, out index))
            {
                int x = o.X, y = o.Y;
                // 111111xx xxxxyyyy yyiiiiii
                p0 = 0xfc + (x >> 4 & 3);
                p1 = (x << 4 & 0xf0) | (y >> 2 & 0x0f);
                p2 = index | (y << 6 & 0xc0);
            }
            else
                throw new InvalidDataException($"item {o.N} not found");
            data.Add(p0);
            data.Add(p1);
            data.Add(p2);
        }
        if (doors != null)
        {
            data.Add(0xf0);
            data.Add(0xff);
            doorOffset = data.Count;
            foreach (var d in doors)
            {
                data.Add(d.Dir | d.Pos << 4);
                data.Add(d.Type);
            }
        }
        data.Add(0xff);
        data.Add(0xff);
        return doorOffset;
    }

    private static int AppendScanBytes(List<int> big, int[] little)
    {
        for (int n = little.Length; n >= 0; n--)
        {
            bool match = n == 0 || (n <= big.Count && Enumerable.Range(0, n).All(k => big[big.Count - n + k] == little[k]));
            if (match)
            {
                int offset = big.Count - n;
                big.AddRange(little.Skip(n));
                return offset;
            }
        }
        throw new InvalidOperationException();
    }

    public static void CompileRooms(AssetFile assets, Rom rom, RomLayout L, All all)
    {
        var bg2Rev = Overworld.Rev(Names.Bg2);
        var collisionRev = Overworld.Rev(Names.CollisionNames);
        var effectRev = Overworld.Rev(Names.EffectNames);
        var tagRev = Overworld.Rev(Names.TagNames);

        int[] RoomHeader(Header h)
        {
            int p7 = h.Hole0Dest.Plane | h.Stair0Dest.Plane << 2 | h.Stair1Dest.Plane << 4 | h.Stair2Dest.Plane << 6;
            int p8 = h.Stair3Dest.Plane;
            return new[]
            {
                bg2Rev[h.Bg2] << 5 | collisionRev[h.Collision] << 2 | h.LightsOut,
                h.Palette, h.Blockset, h.Enemyblk,
                effectRev[h.Effect], tagRev[h.Tag0], tagRev[h.Tag1],
                p7, p8,
                h.Hole0Dest.Room, h.Stair0Dest.Room, h.Stair1Dest.Room, h.Stair2Dest.Room, h.Stair3Dest.Room,
            };
        }

        var data = new List<int>();
        var offsets = new int[320];
        var doorOffsets = new int[320];
        var roomHeaders = new List<int>();
        var headerOffsets = new int[320];
        var chests = new List<int>();
        var entrances = new Entrance[133];
        var startingPoints = new Entrance[7];
        var signTexts = new int[320];
        var pitsHurtPlayer = new List<int>();

        for (int i = 0; i < 320; i++)
        {
            var y = all.Rooms[i];
            var h = y.Header;
            if (h.PitsHurtPlayer)
                pitsHurtPlayer.Add(i);
            offsets[i] = data.Count;
            data.Add(h.Floor1 + h.Floor2 * 16);
            data.Add(h.Layout * 4 + h.StartQuadrant);
            PrintLayer(data, y.Layers[0].Objs, y.Layers[0].Doors);
            PrintLayer(data, y.Layers[1].Objs, y.Layers[1].Doors);
            doorOffsets[i] = PrintLayer(data, y.Layers[2].Objs, y.Layers[2].Doors ?? new List<Door>()).Value;
            headerOffsets[i] = AppendScanBytes(roomHeaders, RoomHeader(h));
            signTexts[i] = h.TeleMsg;
            foreach (var (d, big) in y.Chests)
            {
                chests.Add(i & 0xff);
                chests.Add(big ? (i >> 8) | 0x80 : i >> 8);
                chests.Add(d);
            }
            foreach (var e in y.Entrances)
            {
                e.Room = i;
                if (entrances[e.Index] != null)
                    throw new InvalidDataException("entrance twice");
                entrances[e.Index] = e;
            }
            if (y.StartingPoints != null)
                foreach (var e in y.StartingPoints)
                {
                    e.Room = i;
                    if (startingPoints[e.Index] != null)
                        throw new InvalidDataException("starting point twice");
                    startingPoints[e.Index] = e;
                }
        }
        for (int i = 0; i < 133; i++)
            if (entrances[i] == null)
                throw new InvalidDataException($"Entrance {i} not defined");
        for (int i = 0; i < 7; i++)
            if (startingPoints[i] == null)
                throw new InvalidDataException($"Starting point {i} not defined");

        var musicRev = Names.MusicNames.ToDictionary(kv => kv.Value, kv => kv.Key);
        void EntranceInfo(Entrance[] es, string prefix)
        {
            int[] Rc(Entrance a)
            {
                int[] rep = a.RepairScrollBounds ?? new int[8];
                int room = a.Room;
                int baseX = (room & 0xf) * 2, baseY = (room >> 4) * 2;
                int ym = (a.PlayerXy[1] & 0x100) >> 8, xm = (a.PlayerXy[0] & 0x100) >> 8;
                int qqq = room >= 242 && a.Quadrants[0] == "single_x" ? xm : 0;
                int[] l = { baseY + ym, baseY, baseY + ym, baseY + 1, baseX + xm, baseX + qqq, baseX + xm, baseX + qqq + 1 };
                return l.Zip(rep, (u, v) => u + v).ToArray();
            }
            int Palace(string a)
            {
                int i = Array.IndexOf(Names.PalaceNames, a);
                return i == 0 ? -1 : (i - 1) * 2;
            }
            int Quadrant1(string[] a) => Array.IndexOf(new[] { "single_x", "double_x" }, a[0]) * 0x20 + Array.IndexOf(new[] { "single_y", "double_y" }, a[1]) * 0x2;
            int Quadrant2(string[] a) => a[2] switch { "upper_left" => 0, "lower_left" => 2, "upper_right" => 16, "lower_right" => 18, _ => throw new InvalidDataException("quadrant") };
            int ExitDoor((string Kind, int X, int Y) a)
            {
                if (a.Kind == "none") return 0;
                if (a.Kind == "none_0xffff") return 65535;
                return Array.IndexOf(new[] { "wooden", "bombable" }, a.Kind) << 15 | a.X << 1 | a.Y << 7;
            }
            int BaseX(Entrance a) => (a.Room & 0x00f) << 9;
            int BaseY(Entrance a) => (a.Room & 0x1f0) << 5;
            assets.Uint16(prefix + "rooms", es.Select(a => a.Room));
            assets.Uint8(prefix + "relativeCoords", es.SelectMany(Rc));
            assets.Uint16(prefix + "scrollX", es.Select(a => a.ScrollXy[0] + BaseX(a)));
            assets.Uint16(prefix + "scrollY", es.Select(a => a.ScrollXy[1] + BaseY(a)));
            assets.Uint16(prefix + "playerX", es.Select(a => a.PlayerXy[0] + BaseX(a)));
            assets.Uint16(prefix + "playerY", es.Select(a => a.PlayerXy[1] + BaseY(a)));
            assets.Uint16(prefix + "cameraX", es.Select(a => a.CameraXy[0]));
            assets.Uint16(prefix + "cameraY", es.Select(a => a.CameraXy[1]));
            assets.Uint8(prefix + "blockset", es.Select(a => a.Blockset));
            assets.Int8(prefix + "floor", es.Select(a => a.Floor));
            assets.Int8(prefix + "palace", es.Select(a => Palace(a.Palace)));
            assets.Uint8(prefix + "doorwayOrientation", es.Select(a => a.DoorwayOrientation));
            assets.Uint8(prefix + "startingBg", es.Select(a => a.Plane + a.LadderLevel * 16));
            assets.Uint8(prefix + "quadrant1", es.Select(a => Quadrant1(a.Quadrants)));
            assets.Uint8(prefix + "quadrant2", es.Select(a => Quadrant2(a.Quadrants)));
            assets.Uint16(prefix + "doorSettings", es.Select(a => ExitDoor(a.HouseExitDoor)));
            if (prefix == "kStartingPoint_")
                assets.Uint8(prefix + "entrance", es.Select(a => a.AssociatedEntranceIndex));
            assets.Uint8(prefix + "musicTrack", es.Select(a => musicRev[a.Music]));
        }

        assets.Uint8("kDungeonRoom", data);
        assets.Uint16("kDungeonRoomOffs", offsets);
        assets.Uint16("kDungeonRoomDoorOffs", doorOffsets);
        assets.Uint8("kDungeonRoomHeaders", roomHeaders);
        assets.Uint16("kDungeonRoomHeadersOffs", headerOffsets);
        assets.Uint8("kDungeonRoomChests", chests);
        assets.Uint16("kDungeonRoomTeleMsg", signTexts);
        assets.Uint16("kDungeonPitsHurtPlayer", pitsHurtPlayer);

        EntranceInfo(entrances, "kEntranceData_");
        EntranceInfo(startingPoints, "kStartingPoint_");

        data = new List<int>();
        offsets = new int[8];
        for (int i = 0; i < 8; i++)
        {
            offsets[i] = data.Count;
            PrintLayer(data, all.Default[i], null);
        }
        assets.Uint8("kDungeonRoomDefault", data);
        assets.Uint16("kDungeonRoomDefaultOffs", offsets);

        data = new List<int>();
        offsets = new int[19];
        for (int i = 0; i < 19; i++)
        {
            offsets[i] = data.Count;
            PrintLayer(data, all.Overlay[i], null);
        }
        assets.Uint8("kDungeonRoomOverlay", data);
        assets.Uint16("kDungeonRoomOverlayOffs", offsets);

        CompileSecrets(assets, all);

        assets.Uint16("kDungAttrsForTile_Offs", rom.GetWords(L.DungAttrsForTileOffs, 21));
        assets.Uint8("kDungAttrsForTile", rom.GetBytes(L.DungAttrsForTile, 1024));
        assets.Uint16("kMovableBlockDataInit", rom.GetWords(L.MovableBlockDataInit, 198));
        assets.Uint16("kTorchDataInit", rom.GetWords(L.TorchDataInit, 144));
        assets.Uint16("kTorchDataJunk", rom.GetWords(L.TorchDataJunk, 48));
    }

    private static void CompileSecrets(AssetFile assets, All all)
    {
        var secretRev = Names.SecretNames.ToDictionary(kv => kv.Value, kv => kv.Key);
        var result = new List<int?>(Enumerable.Repeat((int?)null, 640));
        for (int i = 0; i < 320; i++)
        {
            var y = all.Rooms[i];
            if (y.Secrets.Count > 0)
            {
                result[i * 2 + 0] = result.Count & 0xff;
                result[i * 2 + 1] = result.Count >> 8;
                foreach (var s in y.Secrets)
                {
                    int pos = (s.X + s.Y * 64) * 2;
                    result.Add(pos & 0xff);
                    result.Add(pos >> 8);
                    result.Add(secretRev[s.Name]);
                }
                result.Add(0xff);
                result.Add(0xff);
            }
        }
        for (int i = 0; i < 320; i++)
            if (result[i * 2 + 0] == null)
            {
                int l = result.Count - 2;
                result[i * 2 + 0] = l & 0xff;
                result[i * 2 + 1] = l >> 8;
            }
        assets.Uint8("kDungeonSecrets", result.Select(v => v.Value));
    }

    public static void CompileSprites(AssetFile assets, All all)
    {
        var name2Idx = Overworld.Rev(Names.SpriteNames);
        var offsets = new int[320];
        var data = new List<int> { 0, 0xff };
        for (int i = 0; i < 320; i++)
        {
            var y = all.Rooms[i];
            int sortmode = y.Header.SortSprites;
            if (y.Sprites.Count == 0 && sortmode == 0)
                continue;
            offsets[i] = data.Count;
            data.Add(sortmode);
            foreach (var s in y.Sprites)
            {
                int xx = s.X, yy = s.Y;
                int f = s.Floor switch { "upper" => 0, "lower" => 1, _ => throw new InvalidDataException("floor") };
                if (xx is < 0 or > 0x1f || yy is < 0 or > 0x1f)
                    throw new InvalidDataException("sprite position");
                string name = s.Name;
                // parse out subcode
                int ss = 0;
                if (name.Length > 2 && name[2] == '.')
                {
                    int j = name.IndexOf('-');
                    ss = int.Parse(name.Substring(3, j - 3));
                    name = name.Substring(0, 2) + name.Substring(j);
                }
                int idx = name2Idx[name];
                if (idx >= 0x100)
                {
                    data.Add(f << 7 | 0 << 5 | yy);
                    data.Add(xx | 7 << 5);
                    data.Add(idx & 0xff);
                }
                else
                {
                    data.Add(f << 7 | (ss >> 3) << 5 | yy);
                    data.Add(xx | (ss & 7) << 5);
                    data.Add(idx);
                }
                if (s.Drop != null)
                    data.AddRange(s.Drop switch
                    {
                        "drop_key" => new[] { 0xfe, 0, 0xe4 },
                        "drop_big_key" => new[] { 0xfd, 0, 0xe4 },
                        _ => throw new InvalidDataException("drop"),
                    });
            }
            data.Add(0xff);
        }
        assets.Uint8("kDungeonSprites", data);
        assets.Uint16("kDungeonSpriteOffs", offsets);
    }
}
