using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Triforge.RomData;

/// <summary>
/// The overworld's areas: what the asset tool extracts of each (extract_resources.py, print_overworld_area: its
/// overworld-N.yaml, here kept in memory), then the tables it compiles from them (compile_resources.py,
/// print_overworld_tables).
/// </summary>
internal static class Overworld
{
    internal sealed class Travel
    {
        public int? BirdTravelId, WhirlpoolSrcArea;
        public int[] Xy, ScrollXy, CameraXy, LoadXy, Unk;
    }

    internal sealed class Entrance { public int Index, X, Y, EntranceId; }

    internal sealed class Hole { public int X, Y, EntranceId; }

    internal sealed class SpecialExit
    {
        public int Dir, SprGfx, AuxGfx, PalBg, PalSpr, Top, Bottom, Left, Right, LeftEdgeOfMap, Unk4, Unk6, Unk5, Unk7;
    }

    internal sealed class Exit
    {
        public int Index, Room;
        public int[] Xy, ScrollXy, CameraXy, LoadXy, Unk;
        public SpecialExit Special;
        /// <summary>(kind, x, y) or null.</summary>
        public (string Kind, int X, int Y)? Door;
    }

    internal sealed class SpriteStage
    {
        /// <summary>null: the tool's empty info ({}).</summary>
        public (int Gfx, int Palette)? Info;
        public List<(int X, int Y, string Name)> Sprites = new();
    }

    internal sealed class Area
    {
        public string Size;
        public int Gfx, Palette, SignText;
        public Dictionary<string, string> Music = new(), Ambient = new();
        public List<Travel> Travel = new();
        public List<Entrance> Entrances = new();
        public List<Hole> Holes;
        public List<Exit> Exits = new();
        public List<(int X, int Y, string Name)> Items = new();
        public Dictionary<string, SpriteStage> Sprites = new();
    }

    // ------------------------------------------------------------------ extraction

    public static bool IsAreaHead(Rom rom, RomLayout L, int i) => i >= 128 || rom.GetByte(L.OwAreaHeads + (i & 63)) == (i & 63);

    public static Dictionary<int, Area> Extract(Rom rom, RomLayout L)
    {
        var exits = ExitDatas(rom, L);
        var travels = TravelInfos(rom, L);
        var entrances = EntranceInfos(rom, L);
        var holes = HoleInfos(rom, L);
        var areas = new Dictionary<int, Area>();
        byte[] areaHeads = rom.GetBytes(L.OwAreaHeads, 64);
        for (int i = 0; i < 160; i++)
            if (i >= 128 || areaHeads[i & 63] == (i & 63))
                areas[i] = ExtractArea(rom, L, i, exits, travels, entrances, holes);
        return areas;
    }

    private static Area ExtractArea(Rom rom, RomLayout L, int area, Dictionary<int, List<Exit>> exits, Dictionary<int, List<Travel>> travels,
        Dictionary<int, List<Entrance>> entrances, Dictionary<int, List<Hole>> holes)
    {
        byte[] isSmall = rom.GetBytes(L.OwIsSmall, 192);
        var y = new Area
        {
            Size = isSmall[area] != 0 ? "small" : "big",
            Gfx = area < 128 ? rom.GetByte(L.OwAuxTileTheme + area) : -1,
            Palette = area < 136 ? rom.GetByte(L.OwBgPalettes + area) : -1,
            SignText = area < 128 ? Text.MessageId(rom.GetWord(L.OwSignText + area * 2), L) : -1,
        };
        void Music(Dictionary<string, string> d, bool ambient)
        {
            string Fn(int x) => ambient ? Names.AmbientSoundNames[x >> 4] : Names.MusicNames[x & 0xf];
            // a version with no song list (its code chooses the music by rules: RomLayout.OwMusicSets 0): none
            int Get(int ea) => L.OwMusicSets == 0 ? 0 : rom.GetByte(ea);
            if (area < 64)
            {
                d["beginning"] = Fn(Get(L.OwMusicSets + area));
                d["zelda"] = Fn(Get(L.OwMusicSets + area + 64));
                d["sword"] = Fn(Get(L.OwMusicSets + area + 128));
                d["agahnim"] = Fn(Get(L.OwMusicSets + area + 192));
            }
            else
            {
                if (area >= 64 + 96)
                    throw new InvalidDataException("area");
                d["agahnim"] = Fn(Get(L.OwMusicSets2 + area - 64));
            }
        }
        Music(y.Music, false);
        Music(y.Ambient, true);
        y.Travel = travels.GetValueOrDefault(area) ?? new List<Travel>();
        y.Entrances = entrances.GetValueOrDefault(area) ?? new List<Entrance>();
        if (holes.TryGetValue(area, out var h))
            y.Holes = h;
        y.Exits = exits.GetValueOrDefault(area) ?? new List<Exit>();
        if (area < 128)
        {
            int ea = 0x9b0000 | rom.GetWord(L.OwSecretsOffs + area * 2);
            while (rom.GetWord(ea) != 0xffff)
            {
                int pos = rom.GetWord(ea);
                if (pos % 2 != 0)
                    throw new InvalidDataException("overworld secret");
                y.Items.Add((pos / 2 % 64, pos / 2 / 64, Names.SecretNames[rom.GetByte(ea + 2)]));
                ea += 3;
            }
        }
        List<(int, int, string)> DecodeSprites(int baseAddr)
        {
            var r = new List<(int, int, string)>();
            int ea = 0x890000 + rom.GetWord(baseAddr + area * 2);
            while (rom.GetByte(ea) != 0xff)
            {
                int yy = rom.GetByte(ea), xx = rom.GetByte(ea + 1), w = rom.GetByte(ea + 2);
                r.Add((xx, yy, Names.SpriteNames[w]));
                ea += 3;
            }
            return r;
        }
        (int, int)? Info(int stage)
        {
            if (area >= 128)
                return null;
            if (area >= 64)
                stage = 3;
            return (rom.GetByte(L.OwSpriteGfx + (area & 63) + stage * 64), rom.GetByte(L.OwSpritePalettes + (area & 63) + stage * 64));
        }
        if (area < 64)
        {
            y.Sprites["Sprites.Beginning"] = new SpriteStage { Info = Info(0), Sprites = DecodeSprites(L.OwSpritesBeginning) };
            y.Sprites["Sprites.FirstPart"] = new SpriteStage { Info = Info(1), Sprites = DecodeSprites(L.OwSpritesFirstPart) };
            y.Sprites["Sprites.SecondPart"] = new SpriteStage { Info = Info(2), Sprites = DecodeSprites(L.OwSpritesSecondPart) };
        }
        else if (area < 144)
            y.Sprites["Sprites"] = new SpriteStage { Info = Info(2), Sprites = DecodeSprites(L.OwSpritesSecondPart) };
        return y;
    }

    private static int[] LoadXy(int loadOffs, int[] scrollXy) =>
        new[] { ((loadOffs >> 1) - (scrollXy[0] >> 4)) & 0x3f, ((loadOffs >> 7) - (scrollXy[1] >> 4)) & 0x3f };

    private static int GetLoadOffs(int[] c, int[] d)
    {
        int x = c[0] >> 4, y = c[1] >> 4;
        x += d[0];
        y += d[1];
        return (y & 0x3f) << 7 | (x & 0x3f) << 1;
    }

    private static Dictionary<int, List<Exit>> ExitDatas(Rom rom, RomLayout L)
    {
        var r = new Dictionary<int, List<Exit>>();
        var X = L.OwExits;
        for (int i = 0; i < 79; i++)
        {
            int room = rom.GetWord(X.Room + i * 2);
            int screenIndex = rom.GetByte(X.ScreenIndex + i);
            int loadOffs = rom.GetWord(X.LoadOffs + i * 2);
            int scrollY = rom.GetWord(X.ScrollY + i * 2), scrollX = rom.GetWord(X.ScrollX + i * 2);
            int posY = rom.GetWord(X.PosY + i * 2), posX = rom.GetWord(X.PosX + i * 2);
            int cameraY = rom.GetWord(X.CameraY + i * 2), cameraX = rom.GetWord(X.CameraX + i * 2);
            int unk1 = rom.GetInt8(X.Unk1 + i), unk3 = rom.GetInt8(X.Unk3 + i);
            int ndoor = rom.GetWord(X.NormalDoor + i * 2), fdoor = rom.GetWord(X.FancyDoor + i * 2);
            int baseX = (screenIndex & 7) << 9, baseY = (screenIndex & 56) << 6;
            var y = new Exit
            {
                Index = i, Room = room,
                Xy = new[] { posX - baseX, posY - baseY },
                ScrollXy = new[] { scrollX - baseX, scrollY - baseY },
                CameraXy = new[] { cameraX - baseX, cameraY - baseY },
            };
            y.LoadXy = LoadXy(loadOffs, y.ScrollXy);
            y.Unk = new[] { unk1, unk3 };
            if (room >= 0x180 && room < 0x190)
            {
                int j = room - 0x180;
                var S = L.OwSpecialExits;
                y.Special = new SpecialExit
                {
                    Dir = rom.GetByte(S.Dir + j) >> 1, SprGfx = rom.GetByte(S.SprGfx + j), AuxGfx = rom.GetByte(S.AuxGfx + j),
                    PalBg = rom.GetByte(S.PalBg + j), PalSpr = rom.GetByte(S.PalSpr + j),
                    Top = rom.GetWord(S.Top + j * 2), Bottom = rom.GetWord(S.Bottom + j * 2), Left = rom.GetWord(S.Left + j * 2),
                    Right = rom.GetWord(S.Right + j * 2), LeftEdgeOfMap = rom.GetWord(S.LeftEdgeOfMap + j * 2),
                    Unk4 = rom.GetInt16(S.Unk4 + j * 2), Unk6 = rom.GetInt16(S.Unk6 + j * 2),
                    Unk5 = rom.GetInt16(S.Unk5 + j * 2), Unk7 = rom.GetInt16(S.Unk7 + j * 2),
                };
            }
            if (ndoor != 0)
            {
                if (fdoor != 0)
                    throw new InvalidDataException("exit with two doors");
                y.Door = ((ndoor & 0x8000) != 0 ? "bombable" : "wooden", (ndoor & 0x7e) >> 1, (ndoor & 0x3f80) >> 7);
            }
            if (fdoor != 0)
                y.Door = ((fdoor & 0x8000) != 0 ? "palace" : "sanctuary", (fdoor & 0x7e) >> 1, (fdoor & 0x3f80) >> 7);
            Add(r, screenIndex, y);
        }
        return r;
    }

    private static Dictionary<int, List<Travel>> TravelInfos(Rom rom, RomLayout L)
    {
        var r = new Dictionary<int, List<Travel>>();
        var T = L.OwTravel;
        for (int i = 0; i < 17; i++)
        {
            int screenIndex = rom.GetWord(T.ScreenIndex + i * 2);
            int loadOffs = rom.GetWord(T.LoadOffs + i * 2);
            int scrollY = rom.GetWord(T.ScrollY + i * 2), scrollX = rom.GetWord(T.ScrollX + i * 2);
            int posY = rom.GetWord(T.PosY + i * 2), posX = rom.GetWord(T.PosX + i * 2);
            int cameraY = rom.GetWord(T.CameraY + i * 2), cameraX = rom.GetWord(T.CameraX + i * 2);
            int unk1 = rom.GetInt8(T.Unk1 + i * 2), unk3 = rom.GetInt8(T.Unk3 + i * 2);
            int baseX = (screenIndex & 7) << 9, baseY = (screenIndex & 56) << 6;
            var y = new Travel();
            if (i < 9)
                y.BirdTravelId = i;
            else
                y.WhirlpoolSrcArea = rom.GetWord(T.WhirlpoolSrcArea + (i - 9) * 2);
            y.Xy = new[] { posX - baseX, posY - baseY };
            y.ScrollXy = new[] { scrollX - baseX, scrollY - baseY };
            y.CameraXy = new[] { cameraX - baseX, cameraY - baseY };
            y.LoadXy = LoadXy(loadOffs, y.ScrollXy);
            if (GetLoadOffs(y.ScrollXy, y.LoadXy) != loadOffs)
                throw new InvalidDataException("travel load offset");
            y.Unk = new[] { unk1, unk3 };
            Add(r, screenIndex, y);
        }
        return r;
    }

    private static Dictionary<int, List<Entrance>> EntranceInfos(Rom rom, RomLayout L)
    {
        var r = new Dictionary<int, List<Entrance>>();
        for (int i = 0; i < 129; i++)
        {
            int area = rom.GetWord(L.OwEntranceArea + i * 2);
            int pos = rom.GetWord(L.OwEntrancePos + i * 2);
            int id = rom.GetByte(L.OwEntranceId + i);
            Add(r, area, new Entrance { Index = i, X = (pos >> 1) & 0x3f, Y = (pos >> 7) & 0x3f, EntranceId = id });
        }
        return r;
    }

    private static Dictionary<int, List<Hole>> HoleInfos(Rom rom, RomLayout L)
    {
        var r = new Dictionary<int, List<Hole>>();
        for (int i = 0; i < 19; i++)
        {
            int pos = rom.GetWord(L.OwHolePos + i * 2) + 0x400;
            int area = rom.GetWord(L.OwHoleArea + i * 2);
            int id = rom.GetByte(L.OwHoleEntrance + i);
            Add(r, area, new Hole { X = (pos >> 1) & 0x3f, Y = (pos >> 7) & 0x3f, EntranceId = id });
        }
        return r;
    }

    private static void Add<T>(Dictionary<int, List<T>> d, int key, T v)
    {
        if (!d.TryGetValue(key, out var l))
            d[key] = l = new List<T>();
        l.Add(v);
    }

    // ------------------------------------------------------------------ compilation

    /// <summary>A table of the compilation (OutArrays): its type, its values (null: not set yet).</summary>
    private sealed class OutArray
    {
        public string Type, Name;
        public List<int?> Values;
    }

    public static void Compile(AssetFile assets, Rom rom, RomLayout L, Dictionary<int, Area> areas)
    {
        var arrs = new List<OutArray>();
        List<int?> Add(string type, string name, int size, int? init = null)
        {
            var a = new OutArray { Type = type, Name = name, Values = Enumerable.Repeat(init, size).ToList() };
            arrs.Add(a);
            return a.Values;
        }
        var musicRev = Names.MusicNames.ToDictionary(kv => kv.Value, kv => kv.Key);
        var ambientRev = Names.AmbientSoundNames.ToDictionary(kv => kv.Value, kv => kv.Key);
        var secretRev = Names.SecretNames.ToDictionary(kv => kv.Value, kv => kv.Key);
        var spriteRev = Rev(Names.SpriteNames);

        var isSmall = Add("uint8", "kOverworldMapIsSmall", 192, 0);
        var auxTile = Add("uint8", "kOverworldAuxTileThemeIndexes", 128);
        var bgPal = Add("uint8", "kOverworldBgPalettes", 136);
        var sign = Add("uint16", "kOverworld_SignText", 128);
        var music = Add("uint8", "kOwMusicSets", 256);
        var music2 = Add("uint8", "kOwMusicSets2", 96);

        int MusicByte(Area h, string tag) => musicRev[h.Music[tag]] | ambientRev[h.Ambient[tag]] << 4;
        void AWrite(List<int?> arr, int area, int key, int value)
        {
            arr[key] = value;
            if (area < 128 && isSmall[area] == 0)
                arr[key + 1] = arr[key + 8] = arr[key + 9] = value;
        }

        var loaded = areas.OrderBy(kv => kv.Key).ToList();
        foreach (var (i, h) in loaded)
        {
            isSmall[i] = h.Size switch { "small" => 1, "big" => 0, _ => throw new InvalidDataException("size") };
            if (i < auxTile.Count) AWrite(auxTile, i, i, h.Gfx);
            if (i < bgPal.Count) AWrite(bgPal, i, i, h.Palette);
            if (i < sign.Count) AWrite(sign, i, i, h.SignText);
            if (i < 64)
            {
                AWrite(music, i, i, MusicByte(h, "beginning"));
                AWrite(music, i, i + 64, MusicByte(h, "zelda"));
                AWrite(music, i, i + 128, MusicByte(h, "sword"));
                AWrite(music, i, i + 192, MusicByte(h, "agahnim"));
            }
            else if (i < 64 + 96)
                AWrite(music2, i, i - 64, MusicByte(h, "agahnim"));
        }

        var bScreen = Add("uint16", "kBirdTravel_ScreenIndex", 17);
        var bLoad = Add("uint16", "kBirdTravel_Map16LoadSrcOff", 17);
        var bScrollX = Add("uint16", "kBirdTravel_ScrollX", 17);
        var bScrollY = Add("uint16", "kBirdTravel_ScrollY", 17);
        var bLinkX = Add("uint16", "kBirdTravel_LinkXCoord", 17);
        var bLinkY = Add("uint16", "kBirdTravel_LinkYCoord", 17);
        var bCamX = Add("uint16", "kBirdTravel_CameraXScroll", 17);
        var bCamY = Add("uint16", "kBirdTravel_CameraYScroll", 17);
        var bUnk1 = Add("int8", "kBirdTravel_Unk1", 17);
        var bUnk3 = Add("int8", "kBirdTravel_Unk3", 17);
        var whirl = Add("uint16", "kWhirlpoolAreas", 8);
        int nextWhirlpool = 0;
        foreach (var (i, y) in loaded)
            foreach (var t in y.Travel)
            {
                int j;
                if (t.BirdTravelId != null)
                    j = t.BirdTravelId.Value;
                else
                {
                    whirl[nextWhirlpool] = t.WhirlpoolSrcArea;
                    j = nextWhirlpool + 9;
                    nextWhirlpool++;
                }
                int baseX = (i & 7) << 9, baseY = (i & 56) << 6;
                bScreen[j] = i;
                bLoad[j] = GetLoadOffs(t.ScrollXy, t.LoadXy);
                bScrollX[j] = t.ScrollXy[0] + baseX;
                bScrollY[j] = t.ScrollXy[1] + baseY;
                bLinkX[j] = t.Xy[0] + baseX;
                bLinkY[j] = t.Xy[1] + baseY;
                bCamX[j] = t.CameraXy[0] + baseX;
                bCamY[j] = t.CameraXy[1] + baseY;
                bUnk1[j] = t.Unk[0];
                bUnk3[j] = t.Unk[1];
            }

        var eArea = Add("uint16", "kOverworld_Entrance_Area", 129);
        var ePos = Add("uint16", "kOverworld_Entrance_Pos", 129);
        var eId = Add("uint8", "kOverworld_Entrance_Id", 129);
        foreach (var (i, y) in loaded)
            foreach (var e in y.Entrances)
            {
                int j = e.Index;
                if (eId[j] != null)
                    throw new InvalidDataException("entrance twice");
                eArea[j] = i;
                eId[j] = e.EntranceId;
                ePos[j] = e.X << 1 | e.Y << 7;
            }

        var hArea = Add("uint16", "kFallHole_Area", 19);
        var hPos = Add("uint16", "kFallHole_Pos", 19);
        var hEnt = Add("uint8", "kFallHole_Entrances", 19);
        var holes = new List<(int Entrance, int Pos, int Area)>();
        foreach (var (i, y) in loaded)
            if (y.Holes != null)
                foreach (var e in y.Holes)
                    holes.Add((e.EntranceId, e.X << 1 | ((e.Y - 8) & 0x3f) << 7, i));
        int hi = 0;
        foreach (var (entrance, pos, area) in holes.OrderBy(x => x.Entrance).ThenBy(x => x.Pos).ThenBy(x => x.Area))
        {
            hArea[hi] = area;
            hPos[hi] = pos;
            hEnt[hi] = entrance;
            hi++;
        }

        var xScreen = Add("uint8", "kExitData_ScreenIndex", 79);
        var xRooms = Add("uint16", "kExitDataRooms", 79);
        var xLoad = Add("uint16", "kExitData_Map16LoadSrcOff", 79);
        var xScrollX = Add("uint16", "kExitData_ScrollX", 79);
        var xScrollY = Add("uint16", "kExitData_ScrollY", 79);
        var xX = Add("uint16", "kExitData_XCoord", 79);
        var xY = Add("uint16", "kExitData_YCoord", 79);
        var xCamX = Add("uint16", "kExitData_CameraXScroll", 79);
        var xCamY = Add("uint16", "kExitData_CameraYScroll", 79);
        var xNormal = Add("uint16", "kExitData_NormalDoor", 79, 0);
        var xFancy = Add("uint16", "kExitData_FancyDoor", 79, 0);
        var xUnk1 = Add("int8", "kExitData_Unk1", 79);
        var xUnk3 = Add("int8", "kExitData_Unk3", 79);

        var sTop = Add("uint16", "kSpExit_Top", 16, 0);
        var sBottom = Add("uint16", "kSpExit_Bottom", 16, 0);
        var sLeft = Add("uint16", "kSpExit_Left", 16, 0);
        var sRight = Add("uint16", "kSpExit_Right", 16, 0);
        var sTab4 = Add("int16", "kSpExit_Tab4", 16, 0);
        var sTab5 = Add("int16", "kSpExit_Tab5", 16, 0);
        var sTab6 = Add("int16", "kSpExit_Tab6", 16, 0);
        var sTab7 = Add("int16", "kSpExit_Tab7", 16, 0);
        var sEdge = Add("uint16", "kSpExit_LeftEdgeOfMap", 16, 0);
        var sDir = Add("uint8", "kSpExit_Dir", 16, 0);
        var sSpr = Add("uint8", "kSpExit_SprGfx", 16, 0);
        var sAux = Add("uint8", "kSpExit_AuxGfx", 16, 0);
        var sPalBg = Add("uint8", "kSpExit_PalBg", 16, 0);
        var sPalSpr = Add("uint8", "kSpExit_PalSpr", 16, 0);

        foreach (var (i, y) in loaded)
            foreach (var e in y.Exits)
            {
                int j = e.Index;
                int baseX = (i & 7) << 9, baseY = (i & 56) << 6;
                if (xScreen[j] != null)
                    throw new InvalidDataException("exit twice");
                xScreen[j] = i;
                int room = e.Room;
                xRooms[j] = e.Room;
                xLoad[j] = GetLoadOffs(e.ScrollXy, e.LoadXy);
                xScrollX[j] = e.ScrollXy[0] + baseX;
                xScrollY[j] = e.ScrollXy[1] + baseY;
                xX[j] = e.Xy[0] + baseX;
                xY[j] = e.Xy[1] + baseY;
                xCamX[j] = e.CameraXy[0] + baseX;
                xCamY[j] = e.CameraXy[1] + baseY;
                xUnk1[j] = e.Unk[0];
                xUnk3[j] = e.Unk[1];
                if (e.Door is { } door)
                {
                    if (door.Kind is "bombable" or "wooden")
                        xNormal[j] = door.X << 1 | door.Y << 7 | (door.Kind == "bombable" ? 0x8000 : 0);
                    else if (door.Kind is "palace" or "sanctuary")
                        xFancy[j] = door.X << 1 | door.Y << 7 | (door.Kind == "palace" ? 0x8000 : 0);
                    else
                        throw new InvalidDataException("door");
                }
                if (e.Special is { } se)
                {
                    j = room - 0x180;
                    sDir[j] = se.Dir * 2;
                    sSpr[j] = se.SprGfx;
                    sAux[j] = se.AuxGfx;
                    sPalBg[j] = se.PalBg;
                    sPalSpr[j] = se.PalSpr;
                    sTop[j] = se.Top;
                    sBottom[j] = se.Bottom;
                    sLeft[j] = se.Left;
                    sRight[j] = se.Right;
                    sEdge[j] = se.LeftEdgeOfMap;
                    sTab4[j] = se.Unk4;
                    sTab5[j] = se.Unk5;
                    sTab6[j] = se.Unk6;
                    sTab7[j] = se.Unk7;
                }
            }

        var secOffs = Add("uint16", "kOverworldSecrets_Offs", 128);
        var secrets = Add("uint8", "kOverworldSecrets", 0);
        foreach (var (i, y) in loaded)
            if (y.Items.Count > 0)
            {
                if (i >= 128)
                    throw new InvalidDataException("secrets");
                int j = secrets.Count;
                AWrite(secOffs, i, i, j);
                foreach (var e in y.Items)
                {
                    int pos = e.X << 1 | e.Y << 7;
                    int item = secretRev[e.Name];
                    secrets.Add(pos & 0xff);
                    secrets.Add(pos >> 8);
                    secrets.Add(item);
                }
                secrets.Add(0xff);
                secrets.Add(0xff);
            }
        for (int i = 0; i < 128; i++)
            if (secOffs[i] == null)
                secOffs[i] = secrets.Count - 2;

        var sprOffs = Add("uint16", "kOverworldSpriteOffs", 144 * 3, 0);
        var sprites = Add("uint8", "kOverworldSprites", 0);
        var sprGfx = Add("uint8", "kOverworldSpriteGfx", 256);
        var sprPal = Add("uint8", "kOverworldSpritePalettes", 256);
        sprites.Add(0xff);
        void DoSpriteRange(int start, int end, string stageName, int[] stageIdxs, int infoStage)
        {
            foreach (var (i, y) in loaded)
            {
                if (i < start || i >= end)
                    continue;
                var stage = y.Sprites[stageName];
                if (i < 128)
                {
                    var info = stage.Info ?? throw new InvalidDataException("sprite info");
                    AWrite(sprGfx, i, (i & 63) + infoStage * 64, info.Gfx);
                    AWrite(sprPal, i, (i & 63) + infoStage * 64, info.Palette);
                }
                if (stage.Sprites.Count > 0)
                {
                    foreach (int s in stageIdxs)
                        sprOffs[s * 144 + i] = sprites.Count;
                    foreach (var e in stage.Sprites)
                    {
                        sprites.Add(e.Y);
                        sprites.Add(e.X);
                        sprites.Add(spriteRev[e.Name]);
                    }
                    sprites.Add(0xff);
                }
            }
        }
        DoSpriteRange(0, 64, "Sprites.Beginning", new[] { 0 }, 0);
        DoSpriteRange(0, 64, "Sprites.FirstPart", new[] { 1 }, 1);
        DoSpriteRange(0, 64, "Sprites.SecondPart", new[] { 2 }, 2);
        DoSpriteRange(64, 144, "Sprites", new[] { 1, 2 }, 3);

        foreach (var a in arrs)
        {
            if (a.Values.Any(v => v == null))
                throw new InvalidDataException($"{a.Name}: a value was never set.");
            var vals = a.Values.Select(v => v.Value);
            switch (a.Type)
            {
                case "uint8": assets.Uint8(a.Name, vals); break;
                case "uint16": assets.Uint16(a.Name, vals); break;
                case "int8": assets.Int8(a.Name, vals); break;
                case "int16": assets.Int16(a.Name, vals); break;
            }
        }
        assets.Uint8("kMap8DataToTileAttr", rom.GetBytes(L.Map8DataToTileAttr, 512));
        assets.Uint8("kSomeTileAttr", rom.GetBytes(L.SomeTileAttr, 3824));
    }

    /// <summary>A list's names to their index (the tool's invert_list: a name twice is its last index).</summary>
    public static Dictionary<string, int> Rev(string[] names)
    {
        var d = new Dictionary<string, int>();
        for (int i = 0; i < names.Length; i++)
            d[names[i]] = i;
        return d;
    }
}
