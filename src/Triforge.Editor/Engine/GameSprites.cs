using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor.Engine;

/// <summary>
/// A look of the database's own (the Animations tab): its pictures in free colours (RGBA, each FrameWidth x FrameHeight),
/// the sprite's place in a picture, its animations, which one each of the game's pictures ("graphics:direction") is shown
/// as, and the one shown otherwise ("": the game's picture).
/// </summary>
public sealed class LookModel
{
    public int FrameWidth { get; set; } = 16;
    public int FrameHeight { get; set; } = 16;
    public int OriginX { get; set; }
    public int OriginY { get; set; }
    public List<uint[]> Pictures { get; set; } = new();
    public List<AnimationModel> Animations { get; set; } = new();
    public Dictionary<string, string> Shows { get; set; } = new();
    public string Otherwise { get; set; } = "";

    public LookModel Clone() => new()
    {
        FrameWidth = FrameWidth, FrameHeight = FrameHeight, OriginX = OriginX, OriginY = OriginY,
        Pictures = Pictures.Select(p => p.ToArray()).ToList(),
        Animations = Animations.Select(a => new AnimationModel { Name = a.Name, Frames = a.Frames.ToList(), Times = a.Times.ToList() }).ToList(),
        Shows = new Dictionary<string, string>(Shows), Otherwise = Otherwise,
    };

    /// <summary>Everything of it as one text (to see whether it changed).</summary>
    public string Key() =>
        $"{FrameWidth}x{FrameHeight}@{OriginX},{OriginY}|{string.Join(";", Animations.Select(a => a.Name + ":" + string.Join(",", a.Frames) + "/" + string.Join(",", a.Times)))}|"
        + string.Join(";", Shows.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)) + "|" + Otherwise + "|"
        + string.Join(";", Pictures.Select(p => Convert.ToBase64String(System.Security.Cryptography.SHA1.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(p.AsSpan())))));

    internal GameDatabase.LookData Data(string picture) => new()
    {
        Picture = picture, FrameWidth = FrameWidth, FrameHeight = FrameHeight, OriginX = OriginX, OriginY = OriginY,
        Animations = Animations.Select(a => new GameDatabase.Animation { Name = a.Name, Frames = a.Frames.ToList(), Times = a.Times.ToList() }).ToList(),
        Shows = new SortedDictionary<string, string>(Shows), Otherwise = Otherwise,
    };

    /// <summary>The pictures side by side, as the game data keeps them.</summary>
    public uint[] Strip()
    {
        int n = Math.Max(1, Pictures.Count), w = FrameWidth * n;
        var px = new uint[w * FrameHeight];
        for (int i = 0; i < Pictures.Count; i++)
            for (int y = 0; y < FrameHeight; y++)
                Array.Copy(Pictures[i], y * FrameWidth, px, y * w + i * FrameWidth, FrameWidth);
        return px;
    }

    internal static LookModel From(GameDatabase.LookData d, string folder)
    {
        var m = new LookModel
        {
            FrameWidth = Math.Max(1, d.FrameWidth), FrameHeight = Math.Max(1, d.FrameHeight), OriginX = d.OriginX, OriginY = d.OriginY,
            Animations = d.Animations.Select(a => new AnimationModel { Name = a.Name, Frames = a.Frames.ToList(), Times = a.Times.ToList() }).ToList(),
            Shows = new Dictionary<string, string>(d.Shows), Otherwise = d.Otherwise ?? "",
        };
        string path = Path.Combine(folder, d.Picture ?? "");
        if (File.Exists(path))
        {
            var (px, w, h) = Controls.Png.Read(path);
            for (int i = 0; i + m.FrameWidth <= w; i += m.FrameWidth)
            {
                var pic = new uint[m.FrameWidth * m.FrameHeight];
                for (int y = 0; y < Math.Min(h, m.FrameHeight); y++) Array.Copy(px, y * w + i, pic, y * m.FrameWidth, m.FrameWidth);
                m.Pictures.Add(pic);
            }
        }
        return m;
    }
}

/// <summary>An animation of a look: its pictures in turn, each its time (60ths of a second).</summary>
public sealed class AnimationModel
{
    public string Name { get; set; } = "";
    public List<int> Frames { get; set; } = new();
    public List<int> Times { get; set; } = new();
}

/// <summary>An effect of the game (an ancilla type: Link's items' shots, explosions, sparkles...) and its look of the database's own.</summary>
public sealed class EffectEntry
{
    public int Id { get; init; }
    public string Name { get; init; }
    public LookModel Look { get; set; }
}

/// <summary>A sprite type of the game for the database: its name, kind, and numbers (the game's and now).</summary>
public sealed class SpriteEntry
{
    /// <summary>The game data's own sprite made from this type (its number in the database's "variants"), 0: the game's own type.</summary>
    public int Variant { get; init; }
    public LookModel Look { get; set; }
    public int Id { get; init; }
    /// <summary>Its name: the game's, or the game data's own.</summary>
    public string Name { get; set; }
    public string OriginalName { get; init; }
    /// <summary>Colours of its own (its palette's 1-15, BGR555, -1 the palette's), null: the game's.</summary>
    public int[] Colors { get; set; }
    public ActorKind Kind { get; init; }
    public int OriginalHealth { get; init; }
    public int OriginalDamage { get; init; }
    /// <summary>What it drops: the game's prize pack (0 none, 1-7).</summary>
    public int Prize { get; set; }
    public int OriginalPrize { get; init; }
    public int Health { get; set; }
    public int Damage { get; set; }
    /// <summary>How fast it moves, in percent of the game's (100: the game's).</summary>
    public int Speed { get; set; } = 100;
    public bool Changed => Variant > 0 || Health != OriginalHealth || Damage != OriginalDamage || Prize != OriginalPrize || Look != null || Name != OriginalName || Colors != null || Speed != 100;
}

/// <summary>
/// One frame of a sprite as the game draws it, with what the database needs to change it as the sprite alone: its
/// pieces (the game's OAM: a tile, a palette, mirrors, a size), the colours it was drawn with, and the sheet each block
/// of 64 tiles held (block 0 Link's own: not a sheet).
/// </summary>
public sealed class FramePicture
{
    public int Graphics { get; init; }
    public int Direction { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    /// <summary>The sprite's place in the picture (where the game's sprite x, y is).</summary>
    public int OriginX { get; init; }
    public int OriginY { get; init; }
    /// <summary>The game's picture of it (RGBA 0xAABBGGRR).</summary>
    public uint[] Pixels { get; init; }
    internal SpriteFrame.Piece[] Pieces { get; init; }
    public ushort[] Colours { get; init; }
    public int[] BlockSheets { get; init; }
    public bool[] BlockHigh { get; init; }
    public string Label => !Technical ? $"Picture {Graphics + 1}" : Direction == 0 ? $"Frame {Graphics}" : $"Frame {Graphics} · facing {Direction}";

    /// <summary>The database in Advanced: the game's numbers in the labels (else plain words).</summary>
    public static bool Technical;

    /// <summary>Where a pixel of the frame comes from: the front piece over it, its sheet and the pixel in the sheet.</summary>
    public (int Piece, int Sheet, int SheetX, int SheetY)? Source(int x, int y)
    {
        for (int n = 0; n < Pieces.Length; n++)
        {
            var p = Pieces[n];
            if (x < p.X || y < p.Y || x >= p.X + p.Size || y >= p.Y + p.Size) continue;
            int xx = x - p.X, yy = y - p.Y;
            int sx = p.H ? p.Size - 1 - xx : xx, sy = p.V ? p.Size - 1 - yy : yy;
            int col = ((p.Char & 0xf) + (sx >> 3)) & 0xf, row = ((p.Char >> 4 & 0xf) + (sy >> 3)) & 0xf;
            int tile = (p.Char & 0x100) | row << 4 | col;
            int block = tile >> 6, t = tile & 63;
            return (n, BlockSheets.Length > block ? BlockSheets[block] : -1, t % 16 * 8 + (sx & 7), t / 16 * 8 + (sy & 7));
        }
        return null;
    }

    /// <summary>The sprite palette (0-7) most of its pieces draw in: its type's own.</summary>
    public int MainPalette => Pieces.Length == 0 ? 0 : Pieces.GroupBy(p => p.Pal).OrderByDescending(g => g.Count()).First().Key;

    /// <summary>The same frame with colours of its own in a palette (1-15, BGR555; -1 the palette's).</summary>
    public FramePicture WithColours(int pal, int[] own)
    {
        var c = Colours.ToArray();
        for (int i = 0; own != null && i < 15 && i < own.Length; i++) if (own[i] >= 0) c[pal * 16 + i + 1] = (ushort)own[i];
        return new FramePicture
        {
            Graphics = Graphics, Direction = Direction, Width = Width, Height = Height, OriginX = OriginX, OriginY = OriginY,
            Pixels = Pixels, Pieces = Pieces, Colours = c, BlockSheets = BlockSheets, BlockHigh = BlockHigh,
        };
    }

    /// <summary>A piece's 8 colours (RGBA; [0] transparent) as the frame was drawn.</summary>
    public uint[] PieceColours(int piece)
    {
        var p = Pieces[piece];
        var src = PieceBlockHigh(piece) ? 8 : 0;
        var c = new uint[8];
        for (int i = 1; i < 8; i++) c[i] = GameSheets.FromSnes(Colours[p.Pal * 16 + src + i]);
        return c;
    }

    private bool PieceBlockHigh(int piece)
    {
        var p = Pieces[piece];
        int block = ((p.Char & 0x100) | (p.Char & 0xff)) >> 6;
        return BlockHigh.Length > block && BlockHigh[block];
    }

    /// <summary>
    /// The frame drawn again from the sheets as they are now (the last piece behind, the first in front): a pixel of a
    /// block that is not a sheet (Link's own tiles) as the game drew it.
    /// </summary>
    public uint[] Draw(Func<int, byte[]> sheet)
    {
        var px = new uint[Width * Height];
        for (int n = Pieces.Length - 1; n >= 0; n--)
        {
            var p = Pieces[n];
            for (int yy = 0; yy < p.Size; yy++)
                for (int xx = 0; xx < p.Size; xx++)
                {
                    int x = p.X + xx, y = p.Y + yy;
                    if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                    int sx = p.H ? p.Size - 1 - xx : xx, sy = p.V ? p.Size - 1 - yy : yy;
                    int col = ((p.Char & 0xf) + (sx >> 3)) & 0xf, row = ((p.Char >> 4 & 0xf) + (sy >> 3)) & 0xf;
                    int tile = (p.Char & 0x100) | row << 4 | col;
                    int block = tile >> 6, t = tile & 63;
                    int sh = BlockSheets.Length > block ? BlockSheets[block] : -1;
                    byte[] idx = sh >= 0 ? sheet(sh) : null;
                    if (idx == null) { if (Pixels[y * Width + x] != 0) px[y * Width + x] = Pixels[y * Width + x]; continue; }
                    int v = idx[(t / 16 * 8 + (sy & 7)) * 128 + t % 16 * 8 + (sx & 7)];
                    if (v == 0) continue;
                    px[y * Width + x] = GameSheets.FromSnes(Colours[p.Pal * 16 + (BlockHigh[block] ? 8 : 0) + v]);
                }
        }
        return px;
    }
}

/// <summary>
/// The game's sprite types for the database (Sprites tab): every type's name, kind and numbers, the numbers changed kept
/// in the game data's database file (<see cref="GameDatabase"/>, beside its zelda3_assets.dat: the game keeps them in
/// its code), and each sprite's frames as the game draws them (Game.Sprites[id].Pictures).
/// </summary>
public sealed class GameSprites
{
    public List<SpriteEntry> All { get; } = new();
    /// <summary>The game data's own sprites made from the game's (Duplicate), by number.</summary>
    public List<SpriteEntry> Variants { get; private set; } = new();
    /// <summary>Where the variants are put ("r:C8:12:7" / "a:18:10:20" to a number): the editor's maps give it before a save.</summary>
    public Dictionary<string, int> Placed { get; set; } = new();

    /// <summary>A new variant of a sprite (a variant: of its type), with its numbers, named "... 2".</summary>
    public SpriteEntry Duplicate(SpriteEntry s)
    {
        var b = All.First(x => x.Id == s.Id);
        int id = Variants.Count == 0 ? 1 : Variants.Max(v => v.Variant) + 1;
        var v = new SpriteEntry
        {
            Variant = id, Id = s.Id, Kind = b.Kind, Name = NextName(s.Name), OriginalName = b.OriginalName,
            OriginalHealth = b.OriginalHealth, OriginalDamage = b.OriginalDamage, OriginalPrize = b.OriginalPrize,
            Health = s.Health, Damage = s.Damage, Prize = s.Prize, Speed = s.Speed, Colors = s.Colors?.ToArray(), Look = s.Look?.Clone(),
        };
        Variants.Add(v);
        return v;
    }

    /// <summary>The name itself when no sprite has it, else with the first number free.</summary>
    public string FreeName(string name) => All.Concat(Variants).Any(x => x.Name == name) ? NextName(name) : name;

    private string NextName(string name)
    {
        var m = System.Text.RegularExpressions.Regex.Match(name, @"^(.*) (\d+)$");
        string stem = m.Success ? m.Groups[1].Value : name;
        int n = 2;
        while (All.Concat(Variants).Any(x => x.Name == $"{stem} {n}")) n++;
        return $"{stem} {n}";
    }

    private static List<SpriteEntry> VariantsFrom(SortedDictionary<string, GameDatabase.VariantData> data, List<SpriteEntry> all, Func<int, GameDatabase.LookData, LookModel> look = null) =>
        (data ?? new()).Where(kv => int.TryParse(kv.Key, out int n) && n > 0 && all.Any(x => x.Id == kv.Value.Base))
            .Select(kv =>
            {
                var b = all.First(x => x.Id == kv.Value.Base);
                var v = kv.Value;
                return new SpriteEntry
                {
                    Variant = int.Parse(kv.Key), Id = v.Base, Kind = b.Kind, Name = string.IsNullOrWhiteSpace(v.Name) ? b.OriginalName + " " + kv.Key : v.Name, OriginalName = b.OriginalName,
                    OriginalHealth = b.OriginalHealth, OriginalDamage = b.OriginalDamage, OriginalPrize = b.OriginalPrize,
                    Health = v.Health ?? b.OriginalHealth, Damage = v.Damage ?? b.OriginalDamage, Prize = v.Prize ?? b.OriginalPrize, Speed = v.Speed ?? 100,
                    Colors = v.Colors is { Length: 15 } c ? c.ToArray() : null,
                    Look = look?.Invoke(int.Parse(kv.Key), v.Look),
                };
            }).OrderBy(v => v.Variant).ToList();

    private SortedDictionary<string, GameDatabase.VariantData> VariantsData() => Variants.Count == 0 ? null : new(Variants.ToDictionary(v => v.Variant.ToString(), v => new GameDatabase.VariantData
    {
        Base = v.Id, Name = v.Name, Health = v.Health != v.OriginalHealth ? v.Health : null, Damage = v.Damage != v.OriginalDamage ? v.Damage : null,
        Prize = v.Prize != v.OriginalPrize ? v.Prize : null, Speed = v.Speed != 100 ? v.Speed : null, Colors = v.Colors?.ToArray(),
        Look = v.Look?.Data(VariantPicture(v.Variant)),
    }));
    public List<EffectEntry> Effects { get; } = new();
    /// <summary>The gloves' colours (Super Nintendo words): the game's, and now.</summary>
    public int[] OriginalGloves { get; private set; }
    /// <summary>The prize packs' things (7 packs of 8 sprite types), the game's and as changed.</summary>
    public int[] OriginalPrizePacks { get; private set; }
    public int[] PrizePacks { get; set; }
    /// <summary>The game's music tracks played from a file instead: the file (where it is now) and where it loops back to.</summary>
    public Dictionary<int, (string File, double? Loop)> Music { get; set; } = new();
    /// <summary>The game's sound effects (0x101...) played from a file instead.</summary>
    public Dictionary<int, string> Sounds { get; set; } = new();

    /// <summary>The HUD's parts moved or hidden (by HudPart's name): tiles moved by, hidden.</summary>
    public Dictionary<string, (int Dx, int Dy, bool Hidden)> Hud { get; set; } = new();

    /// <summary>The shops' prices (7 wares), the game's and as changed.</summary>
    public static readonly int[] OriginalShopPrices = { 150, 50, 500, 10, 30, 50, 10 };
    public int[] ShopPrices { get; set; }
    /// <summary>Each shop's own wares and prices (only the shops changed).</summary>
    internal List<GameDatabase.ShopData> Shops { get; set; } = new();

    /// <summary>The game's shops that put out wares: by the overworld's doors into them (its room, the area of the door).</summary>
    public static List<(int Room, int Area, int[] Wares)> GameShops()
    {
        var list = new List<(int, int, int[])>();
        int doors = (int)Triforge.ZeldaGame.Assets.GetAssetSize(Triforge.ZeldaGame.Assets.kOverworld_Entrance_Pos_idx) / 2;
        for (int i = 0; i < doors; i++)
        {
            int area = Triforge.ZeldaGame.Assets.GetAssetU16(Triforge.ZeldaGame.Assets.kOverworld_Entrance_Area_idx, i);
            int entrance = Triforge.ZeldaGame.Assets.GetAssetU8(Triforge.ZeldaGame.Assets.kOverworld_Entrance_Id_idx, i);
            int room = Triforge.ZeldaGame.Assets.GetAssetU16(Triforge.ZeldaGame.Assets.kEntranceData_rooms_idx, entrance);
            if (room < 0x100) continue;   // (the shopkeeper's rooms are houses: 0x100 and on)
            // the shopkeeper's wares by his room (SpritePrep_Shopkeeper)
            int[] w = (room & 0xff) switch { 0x0f => new[] { 7, 8, 12 }, 0x10 => new[] { 9, 13, 11 }, 0x12 or 0xff or 0x1f => new[] { 7, 10, 12 }, _ => null };
            if (w != null && !list.Any(s => s.Item1 == room && s.Item2 == area)) list.Add((room, area, w));
        }
        return list.OrderBy(s => s.Item2).ToList();
    }

    /// <summary>A shop's own data (made when asked).</summary>
    internal GameDatabase.ShopData Shop(int room, int area)
    {
        var s = Shops.FirstOrDefault(x => x.Room == room && x.Area == area);
        if (s == null) Shops.Add(s = new GameDatabase.ShopData { Room = room, Area = area });
        return s;
    }
    /// <summary>The items' magic costs (9 rows, full magic), the game's and as changed.</summary>
    public int[] OriginalMagicCosts { get; private set; }
    public int[] MagicCosts { get; set; }
    /// <summary>What each weapon's damage class does to each row of enemies (class * 8 + row), the game's and now.</summary>
    public int[] OriginalWeaponDamages { get; private set; }
    public int[] WeaponDamages { get; set; }
    /// <summary>Link's counters' limits (each null: the game's).</summary>
    internal GameDatabase.LimitsData Limits { get; set; } = new();
    /// <summary>The dungeons' rewards ("pendant 1", "crystal 3"...), the game's and as changed, by dungeon number.</summary>
    public Dictionary<int, string> OriginalPrizes { get; private set; } = new();
    public Dictionary<int, string> Prizes { get; set; } = new();
    /// <summary>What a new game file begins with (null values: the game's).</summary>
    internal GameDatabase.StartData Start { get; set; } = new();
    /// <summary>The overworld's things kept in the game's code, as changed (what an area shows after its event).</summary>
    internal GameDatabase.WorldData World { get; set; } = new();
    public int[] Gloves { get; set; }
    /// <summary>Link's speeds (kSpeedMod, 1/16 pixel a frame by speed setting): the version's and now.</summary>
    public int[] OriginalSpeeds { get; private set; }
    /// <summary>The rest of the game data's own: Link's speeds, his sword beam, the dungeons' names (kept, undone, saved together).</summary>
    public Extras More { get; set; } = new();

    /// <summary>An own item: its number, name, 16 x 16 icon (a PNG), what it does ("arrow", ..., "common"), its common event, its magic.</summary>
    public sealed class OwnItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Icon { get; set; }
        public string Does { get; set; } = "arrow";
        public int Common { get; set; }
        public int Magic { get; set; }
    }

    /// <summary>The own items' names given to the events' lists.</summary>
    public void NameOwnItems()
    {
        EventCommands.OwnItemNames.Clear();
        foreach (var o in More.OwnItems) EventCommands.OwnItemNames[o.Id] = string.IsNullOrWhiteSpace(o.Name) ? $"Item {o.Id}" : o.Name;
    }

    public sealed class Extras
    {
        /// <summary>The title screen: "" the project's default (an empty project: its name; the real game: the game's), "game", "simple", "picture".</summary>
        public string TitleMode { get; set; } = "";
        /// <summary>The title's picture (a PNG: where it is; copied beside the game data on Save).</summary>
        public string TitlePicture { get; set; }
        /// <summary>The project's own items (their icons: where they are; copied beside the game data on Save).</summary>
        public List<OwnItem> OwnItems { get; set; } = new();
        public int[] Speeds { get; set; }
        /// <summary>The first sword with a beam (0 none, 1-4), -1 the game's (the Master Sword).</summary>
        public int BeamFrom { get; set; } = -1;
        public bool BeamAnyHealth { get; set; }
        /// <summary>The dungeons' own names by DungeonId.</summary>
        public Dictionary<int, string> DungeonNames { get; set; } = new();
        /// <summary>The areas' own names.</summary>
        public Dictionary<int, string> AreaNames { get; set; } = new();
        /// <summary>What people give instead ("36:18" - People.GiftKey - to a receipt id).</summary>
        public Dictionary<string, int> Gifts { get; set; } = new();
        /// <summary>The items' own names, by receipt id.</summary>
        public Dictionary<int, string> ItemNames { get; set; } = new();
        /// <summary>Each pack's chance (the random number's mask; 255 never), -1 the game's.</summary>
        public int[] DropChances { get; set; } = Enumerable.Repeat(-1, 7).ToArray();
        /// <summary>What each secret code (1-22) gives: a sprite type, 0 nothing, -1 the game's.</summary>
        public int[] Secrets { get; set; } = Enumerable.Repeat(-1, 22).ToArray();
        /// <summary>Outdoors, the mask a secret comes out with (the game's 8), null the game's.</summary>
        public int? SecretsOutdoor { get; set; }
        /// <summary>The digging game's four prizes, -1 the game's.</summary>
        public int[] DigPrizes { get; set; } = Enumerable.Repeat(-1, 4).ToArray();
        /// <summary>The music files' and sound files' volumes in percent (by track, by effect); 100 when not there.</summary>
        public Dictionary<int, int> MusicVolumes { get; set; } = new();
        public Dictionary<int, int> SoundVolumes { get; set; } = new();
        /// <summary>The ending's scenes skipped, their own captions (title, name), the whole staff roll in StoryCredits' notation (null: the game's).</summary>
        public List<int> CreditsSkip { get; set; } = new();
        public Dictionary<int, string[]> Captions { get; set; } = new();
        public string[] Staff { get; set; }
        /// <summary>The items' own pictures held up (a receipt id to a PNG file: where it is, copied beside the game data on Save).</summary>
        public Dictionary<int, string> ItemPictures { get; set; } = new();
    }
    private readonly Dictionary<int, List<FramePicture>> _frames = new();
    private string _saved;

    public bool Changed => Json() != _saved;

    public static Task<GameSprites> Load(string assetsFile) => GameEngine.Run(() =>
    {
        var g = new GameSprites();
        var db = GameDatabase.Read(assetsFile);
        string folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "", GameDatabase.PicturesFolder);
        for (int id = 0; id <= 0xF2; id++)
        {
            var t = Game.Sprites[(SpriteId)id];
            var s = db.Sprites.TryGetValue(GameDatabase.Key(id), out var n) ? n : null;
            g.All.Add(new SpriteEntry
            {
                Id = id, Name = string.IsNullOrWhiteSpace(s?.Name) ? t.Name : s.Name, OriginalName = t.Name, Colors = s?.Colors is { Length: 15 } sc ? sc.ToArray() : null,
                Kind = t.Kind, OriginalHealth = t.OriginalHealth, OriginalDamage = t.OriginalContactDamage,
                Health = s?.Health ?? t.OriginalHealth, Damage = s?.Damage ?? t.OriginalContactDamage,
                OriginalPrize = t.OriginalPrizePack, Prize = s?.Prize ?? t.OriginalPrizePack, Speed = s?.Speed is int sp0 && sp0 > 0 ? sp0 : 100,
                Look = s?.Look != null ? LookModel.From(s.Look, folder) : null,
            });
        }
        for (int id = 1; id <= 0x43; id++)
        {
            var e = db.Effects.TryGetValue(GameDatabase.Key(id), out var el) ? el : null;
            g.Effects.Add(new EffectEntry { Id = id, Name = Game.Ancillas[(AncillaId)id].Name, Look = e?.Look != null ? LookModel.From(e.Look, folder) : null });
        }
        g.OriginalGloves = Triforge.ZeldaGame.LoadGfx.kGlovesColor.Select(c => (int)c).ToArray();
        g.Gloves = db.Link?.Gloves is { Length: 2 } gl ? gl.ToArray() : g.OriginalGloves.ToArray();
        g.OriginalSpeeds = Triforge.ZeldaGame.Player.GameSpeeds.Select(b => (int)b).ToArray();
        g.More = new Extras
        {
            Speeds = g.OriginalSpeeds.Select((v, i) => db.Link?.Speeds is { } sp && i < sp.Length && sp[i] >= 0 ? sp[i] : v).ToArray(),
            BeamFrom = db.Link?.BeamFrom ?? -1, BeamAnyHealth = db.Link?.BeamAnyHealth ?? false,
            DungeonNames = (db.DungeonNames ?? new()).Where(kv => int.TryParse(kv.Key, out _)).ToDictionary(kv => int.Parse(kv.Key), kv => kv.Value),
            AreaNames = (db.AreaNames ?? new()).Where(kv => GameDatabase.Number(kv.Key) != null).ToDictionary(kv => GameDatabase.Number(kv.Key).Value, kv => kv.Value),
            Gifts = (db.Gifts ?? new()).ToDictionary(kv => kv.Key.ToUpperInvariant(), kv => kv.Value),
            ItemNames = (db.ItemNames ?? new()).Where(kv => GameDatabase.Number(kv.Key) != null).ToDictionary(kv => GameDatabase.Number(kv.Key).Value, kv => kv.Value),
            ItemPictures = (db.ItemPictures ?? new()).Where(kv => GameDatabase.Number(kv.Key) != null).ToDictionary(kv => GameDatabase.Number(kv.Key).Value, kv => Path.Combine(folder, kv.Value)),
            MusicVolumes = (db.Music ?? new()).Where(kv => int.TryParse(kv.Key, out _) && kv.Value.Volume != null).ToDictionary(kv => int.Parse(kv.Key), kv => kv.Value.Volume.Value),
            SoundVolumes = (db.SoundVolumes ?? new()).Where(kv => GameDatabase.Number(kv.Key) != null).ToDictionary(kv => GameDatabase.Number(kv.Key).Value, kv => kv.Value),
            CreditsSkip = db.Credits?.Skip?.ToList() ?? new(),
            TitleMode = db.Project?.Title ?? "",
            OwnItems = (db.OwnItems ?? new()).Where(o => o.Id > 0).Select(o => new OwnItem { Id = o.Id, Name = o.Name ?? "", Icon = string.IsNullOrEmpty(o.Icon) ? null : Path.Combine(folder, o.Icon), Does = o.Does ?? "", Common = o.Common, Magic = o.Magic }).ToList(),
            TitlePicture = db.Project?.TitlePicture is { Length: > 0 } tp ? Path.Combine(folder, tp) : null,
            Captions = (db.Credits?.Captions ?? new()).Where(kv => int.TryParse(kv.Key, out _)).ToDictionary(kv => int.Parse(kv.Key), kv => new[] { kv.Value.Title ?? "", kv.Value.Name ?? "" }),
            Staff = db.Credits?.Staff?.ToArray(),
            DropChances = Own(db.Drops?.Chances, 7), Secrets = Own(db.Drops?.Secrets, 22), SecretsOutdoor = db.Drops?.Outdoor, DigPrizes = Own(db.Drops?.Dig, 4),
        };
        OverworldPlaces.OwnSecrets = g.More.Secrets;
        People.ItemNames = g.More.ItemNames;
        foreach (var e in g.All) People.Names[e.Id] = e.Name;
        MapCatalog.OwnName = a => g.More.AreaNames.TryGetValue(a, out var an) ? an : null;
        g.OriginalPrizePacks = Enumerable.Range(0, 56).Select(i => (int)Triforge.ZeldaGame.Sprite.GamePrizeItem(i)).ToArray();
        g.PrizePacks = db.PrizePacks is { Length: 56 } pp ? pp.ToArray() : g.OriginalPrizePacks.ToArray();
        g.Start = db.Start ?? new GameDatabase.StartData();
        g.World = db.World ?? new GameDatabase.WorldData();
        g.Shops = db.Shops?.Where(s => s.Wares is { Length: 3 } && s.Prices is { Length: 3 }).ToList() ?? new();
        g.ShopPrices = db.ShopPrices is { Length: 7 } sp ? sp.Select((p, i) => p > 0 ? p : p < 0 ? 0 : OriginalShopPrices[i]).ToArray() : OriginalShopPrices.ToArray();
        g.OriginalMagicCosts = Enumerable.Range(0, 9).Select(x => Triforge.ZeldaGame.Player.GameMagicCost(x, 0)).ToArray();
        g.MagicCosts = db.MagicCosts is { Length: 9 } mc ? mc.Select((p, i) => p > 0 ? p : g.OriginalMagicCosts[i]).ToArray() : g.OriginalMagicCosts.ToArray();
        g.OriginalWeaponDamages = Enumerable.Range(0, 128).Select(i => (int)Triforge.ZeldaGame.Sprite.GameEnemyDamage(i >> 3, i & 7)).ToArray();
        g.WeaponDamages = db.WeaponDamages is { Length: 128 } wd ? wd.Select((d, i) => d >= 0 ? d : g.OriginalWeaponDamages[i]).ToArray() : g.OriginalWeaponDamages.ToArray();
        g.Limits = db.Limits ?? new GameDatabase.LimitsData();
        foreach (var d in Game.World.Dungeons.Where(d => d.OriginalPrize != null))
        {
            var p = d.OriginalPrize.Value;
            g.OriginalPrizes[(int)d.Id] = (p.Kind == PrizeKind.Pendant ? "pendant " : "crystal ") + p.Number;
        }
        g.Prizes = new Dictionary<int, string>(g.OriginalPrizes);
        foreach (var (k, v) in db.DungeonPrizes ?? new()) if (int.TryParse(k, out int d)) g.Prizes[d] = v;
        foreach (var (k, h) in db.Hud ?? new()) g.Hud[k] = (h.Dx, h.Dy, h.Hidden);
        foreach (var (k, m) in db.Music ?? new()) if (int.TryParse(k, out int t)) g.Music[t] = (Path.Combine(folder, m.File), m.Loop);
        foreach (var (k, f) in db.Sounds ?? new()) if (GameDatabase.Number(k) is int v) g.Sounds[v] = Path.Combine(folder, f);
        g.Variants = VariantsFrom(db.Variants, g.All, (_, d) => d != null ? LookModel.From(d, folder) : null);
        g.Placed = db.Placed == null ? new() : new Dictionary<string, int>(db.Placed);
        foreach (var v in g.Variants) People.Names[0x1000 + v.Variant] = v.Name;
        g.NameOwnItems();
        g._saved = g.Json();
        return g;
    });

    private static string SpritePicture(int id) => $"sprite_{id:X2}.png";
    private static string EffectPicture(int id) => $"effect_{id:X2}.png";
    private static string VariantPicture(int n) => $"own_{n}.png";

    private GameDatabase Database()
    {
        var db = new GameDatabase();
        foreach (var s in All.Where(s => s.Changed))
            db.Sprites[GameDatabase.Key(s.Id)] = new GameDatabase.SpriteNumbers
            {
                Health = s.Health != s.OriginalHealth ? s.Health : null,
                Damage = s.Damage != s.OriginalDamage ? s.Damage : null,
                Prize = s.Prize != s.OriginalPrize ? s.Prize : null,
                Look = s.Look?.Data(SpritePicture(s.Id)),
                Name = s.Name != s.OriginalName ? s.Name : null,
                Colors = s.Colors?.ToArray(),
                Speed = s.Speed != 100 ? s.Speed : null,
            };
        foreach (var e in Effects.Where(e => e.Look != null))
            db.Effects[GameDatabase.Key(e.Id)] = new GameDatabase.EffectLook { Look = e.Look.Data(EffectPicture(e.Id)) };
        var link = new GameDatabase.LinkData();
        if (Gloves != null && !Gloves.SequenceEqual(OriginalGloves)) link.Gloves = Gloves.ToArray();
        if (More.Speeds != null && !More.Speeds.SequenceEqual(OriginalSpeeds)) link.Speeds = More.Speeds.Select((v, i) => v == OriginalSpeeds[i] ? -1 : v).ToArray();
        if (More.BeamFrom >= 0) link.BeamFrom = More.BeamFrom;
        link.BeamAnyHealth = More.BeamAnyHealth;
        if (!link.Empty) db.Link = link;
        if (More.AreaNames.Count > 0) db.AreaNames = new SortedDictionary<string, string>(More.AreaNames.ToDictionary(kv => GameDatabase.Key(kv.Key), kv => kv.Value));
        db.Variants = VariantsData();
        var placed = Placed.Where(kv => Variants.Any(v => v.Variant == kv.Value)).ToDictionary(kv => kv.Key, kv => kv.Value);
        if (placed.Count > 0) db.Placed = new SortedDictionary<string, int>(placed);
        var drops = new GameDatabase.DropsData
        {
            Chances = More.DropChances.Any(v => v >= 0) ? More.DropChances.ToArray() : null,
            Secrets = More.Secrets.Any(v => v >= 0) ? More.Secrets.ToArray() : null,
            Outdoor = More.SecretsOutdoor,
            Dig = More.DigPrizes.Any(v => v >= 0) ? More.DigPrizes.ToArray() : null,
        };
        if (!drops.Empty) db.Drops = drops;
        var credits = new GameDatabase.CreditsData
        {
            Skip = More.CreditsSkip.Count > 0 ? More.CreditsSkip.OrderBy(x => x).ToArray() : null,
            Captions = More.Captions.Count > 0 ? new SortedDictionary<string, GameDatabase.CaptionData>(More.Captions.ToDictionary(kv => kv.Key.ToString(), kv => new GameDatabase.CaptionData { Title = kv.Value[0], Name = string.IsNullOrEmpty(kv.Value[1]) ? null : kv.Value[1] })) : null,
            Staff = More.Staff?.ToArray(),
        };
        if (!credits.Empty) db.Credits = credits;
        if (More.ItemNames.Count > 0) db.ItemNames = new SortedDictionary<string, string>(More.ItemNames.ToDictionary(kv => $"0x{kv.Key:X2}", kv => kv.Value));
        if (More.ItemPictures.Count > 0) db.ItemPictures = new SortedDictionary<string, string>(More.ItemPictures.ToDictionary(kv => $"0x{kv.Key:X2}", kv => ItemPictureName(kv.Key)));
        if (More.Gifts.Count > 0) db.Gifts = new SortedDictionary<string, int>(More.Gifts);
        if (More.OwnItems.Count > 0) db.OwnItems = More.OwnItems.OrderBy(o => o.Id).Select(o => new GameDatabase.OwnItemData { Id = o.Id, Name = o.Name, Icon = o.Icon != null ? OwnIconName(o.Id) : null, Does = o.Does, Common = o.Common, Magic = o.Magic }).ToList();
        if (More.TitleMode.Length > 0) db.Project = new GameDatabase.SystemData { Title = More.TitleMode, TitlePicture = More.TitleMode == "picture" && More.TitlePicture != null ? TitlePictureName : null };
        if (More.DungeonNames.Count > 0) db.DungeonNames = new SortedDictionary<string, string>(More.DungeonNames.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value));
        if (PrizePacks != null && !PrizePacks.SequenceEqual(OriginalPrizePacks)) db.PrizePacks = PrizePacks.ToArray();
        if (Start != null && !Start.Empty) db.Start = Start;
        if (World != null && !World.Empty) db.World = World;
        if (Shops.Any(s => !s.Empty)) db.Shops = Shops.Where(s => !s.Empty).ToList();
        if (ShopPrices != null && !ShopPrices.SequenceEqual(OriginalShopPrices)) db.ShopPrices = ShopPrices.Select((p, i) => p == OriginalShopPrices[i] ? 0 : p == 0 ? -1 : p).ToArray();
        if (WeaponDamages != null && !WeaponDamages.SequenceEqual(OriginalWeaponDamages)) db.WeaponDamages = WeaponDamages.Select((d, i) => d == OriginalWeaponDamages[i] ? -1 : d).ToArray();
        if (Limits != null && !Limits.Empty) db.Limits = Limits;
        if (MagicCosts != null && !MagicCosts.SequenceEqual(OriginalMagicCosts)) db.MagicCosts = MagicCosts.Select((p, i) => p == OriginalMagicCosts[i] ? 0 : p).ToArray();
        var prizes = Prizes.Where(p => !OriginalPrizes.TryGetValue(p.Key, out var o) || o != p.Value).ToList();
        if (prizes.Count > 0) db.DungeonPrizes = new SortedDictionary<string, string>(prizes.ToDictionary(p => p.Key.ToString(), p => p.Value));
        var hud = Hud.Where(h => h.Value.Dx != 0 || h.Value.Dy != 0 || h.Value.Hidden).ToList();
        if (hud.Count > 0) db.Hud = new SortedDictionary<string, GameDatabase.HudPartData>(hud.ToDictionary(h => h.Key, h => new GameDatabase.HudPartData { Dx = h.Value.Dx, Dy = h.Value.Dy, Hidden = h.Value.Hidden }));
        if (Music.Count > 0) db.Music = new SortedDictionary<string, GameDatabase.MusicFile>(Music.ToDictionary(p => p.Key.ToString(), p => new GameDatabase.MusicFile { File = MusicName(p.Key, p.Value.File), Loop = p.Value.Loop, Volume = More.MusicVolumes.TryGetValue(p.Key, out int mv) && mv != 100 ? mv : null }));
        if (Sounds.Count > 0) db.Sounds = new SortedDictionary<string, string>(Sounds.ToDictionary(p => $"0x{p.Key:X3}", p => SoundName(p.Key, p.Value)));
        var sv = Sounds.Keys.Where(k => More.SoundVolumes.TryGetValue(k, out int v) && v != 100).ToDictionary(k => $"0x{k:X3}", k => More.SoundVolumes[k]);
        if (sv.Count > 0) db.SoundVolumes = new SortedDictionary<string, int>(sv);
        return db;
    }

    // where a music or sound file is kept, in the database's folder beside the game data
    private static string MusicName(int track, string file) => $"music/{track:X2}{Path.GetExtension(file).ToLowerInvariant()}";
    // a table of the game data's own (-1 the game's), as long as the game's
    private static int[] Own(int[] own, int count) => Enumerable.Range(0, count).Select(i => own != null && i < own.Length ? own[i] : -1).ToArray();

    private static string ItemPictureName(int item) => $"items/{item:X2}.png";
    private const string TitlePictureName = "system/title.png";
    private static string OwnIconName(int id) => $"items/own_{id}.png";
    private static string SoundName(int effect, string file) => $"sounds/{effect:X3}{Path.GetExtension(file).ToLowerInvariant()}";

    // the music and sound files copied beside the game data (those no longer used taken away)
    private void WriteAudio(string folder)
    {
        void Put(string sub, IEnumerable<(string Name, string From)> files)
        {
            string dir = Path.Combine(folder, sub);
            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, from) in files)
            {
                string to = Path.Combine(folder, name);
                keep.Add(Path.GetFileName(to));
                Directory.CreateDirectory(dir);
                if (!string.Equals(Path.GetFullPath(from), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase) && File.Exists(from)) File.Copy(from, to, true);
            }
            if (Directory.Exists(dir))
            {
                foreach (var f in Directory.GetFiles(dir)) if (!keep.Contains(Path.GetFileName(f))) File.Delete(f);
                if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
            }
        }
        Put("music", Music.Select(p => (MusicName(p.Key, p.Value.File), p.Value.File)));
        Put("sounds", Sounds.Select(p => (SoundName(p.Key, p.Value), p.Value)));
        Put("items", More.ItemPictures.Select(p => (ItemPictureName(p.Key), p.Value)).Concat(More.OwnItems.Where(o => o.Icon != null).Select(o => (OwnIconName(o.Id), o.Icon))));
        Put("system", More.TitleMode == "picture" && More.TitlePicture != null ? new[] { (TitlePictureName, More.TitlePicture) } : Array.Empty<(string, string)>());
    }

    private string Json() => Database().ToJson() + string.Join("", All.Select(s => s.Look?.Key())) + string.Join("", Effects.Select(e => e.Look?.Key())) + string.Join("", Variants.Select(v => v.Look?.Key()))
        + string.Join("|", Music.Select(m => m.Value.File)) + string.Join("|", Sounds.Values) + string.Join("|", More.OwnItems.Select(o => o.Icon)) + More.TitlePicture;

    /// <summary>Said saved (the game data saved with them written).</summary>
    public void MarkSaved() => _saved = Json();

    /// <summary>Everything of it as it is (to undo): copies, nothing shared with what goes on changing.</summary>
    public object Snapshot() => new Snap(
        All.Select(s => (s.Health, s.Damage, s.Prize, s.Look?.Clone(), s.Name, s.Colors?.ToArray(), s.Speed)).ToArray(),
        Effects.Select(e => e.Look?.Clone()).ToArray(),
        Gloves?.ToArray(), PrizePacks?.ToArray(), System.Text.Json.JsonSerializer.Serialize(Start), ShopPrices?.ToArray(), MagicCosts?.ToArray(),
        new Dictionary<int, string>(Prizes), new Dictionary<int, (string, double?)>(Music), new Dictionary<int, string>(Sounds),
        new Dictionary<string, (int, int, bool)>(Hud), System.Text.Json.JsonSerializer.Serialize(World), WeaponDamages?.ToArray(), System.Text.Json.JsonSerializer.Serialize(Limits), System.Text.Json.JsonSerializer.Serialize(Shops), System.Text.Json.JsonSerializer.Serialize(More), System.Text.Json.JsonSerializer.Serialize(VariantsData()), Variants.ToDictionary(v => v.Variant, v => v.Look?.Clone()), Json());

    private sealed record Snap((int H, int D, int P, LookModel Look, string Name, int[] Colors, int Speed)[] Sprites, LookModel[] Effects, int[] Gloves, int[] Packs, string Start,
        int[] Prices, int[] Costs, Dictionary<int, string> Prizes, Dictionary<int, (string, double?)> Music, Dictionary<int, string> Sounds,
        Dictionary<string, (int, int, bool)> Hud, string World, int[] Weapons, string Limits, string Shops, string More, string Variants, Dictionary<int, LookModel> VariantLooks, string Json);

    /// <summary>Whether two snapshots hold the same.</summary>
    public static bool Same(object a, object b) => ((Snap)a).Json == ((Snap)b).Json;

    public void Restore(object snap)
    {
        var s = (Snap)snap;
        for (int i = 0; i < All.Count && i < s.Sprites.Length; i++)
        {
            var (h, d, p, look, name, colors, speed) = s.Sprites[i];
            All[i].Speed = speed;
            All[i].Health = h; All[i].Damage = d; All[i].Prize = p; All[i].Look = look?.Clone(); All[i].Name = name; All[i].Colors = colors?.ToArray();
        }
        for (int i = 0; i < Effects.Count && i < s.Effects.Length; i++) Effects[i].Look = s.Effects[i]?.Clone();
        Gloves = s.Gloves?.ToArray(); PrizePacks = s.Packs?.ToArray();
        Start = System.Text.Json.JsonSerializer.Deserialize<GameDatabase.StartData>(s.Start);
        ShopPrices = s.Prices?.ToArray(); MagicCosts = s.Costs?.ToArray(); WeaponDamages = s.Weapons?.ToArray();
        Limits = System.Text.Json.JsonSerializer.Deserialize<GameDatabase.LimitsData>(s.Limits) ?? new();
        Shops = System.Text.Json.JsonSerializer.Deserialize<List<GameDatabase.ShopData>>(s.Shops) ?? new();
        Prizes = new Dictionary<int, string>(s.Prizes); Music = new Dictionary<int, (string, double?)>(s.Music);
        Sounds = new Dictionary<int, string>(s.Sounds); Hud = new Dictionary<string, (int, int, bool)>(s.Hud);
        World = System.Text.Json.JsonSerializer.Deserialize<GameDatabase.WorldData>(s.World) ?? new();
        More = System.Text.Json.JsonSerializer.Deserialize<Extras>(s.More) ?? new();
        People.ItemNames = More.ItemNames;
        NameOwnItems();
        OverworldPlaces.OwnSecrets = More.Secrets;
        Variants = VariantsFrom(System.Text.Json.JsonSerializer.Deserialize<SortedDictionary<string, GameDatabase.VariantData>>(s.Variants), All, (n, _) => s.VariantLooks.TryGetValue(n, out var l) ? l?.Clone() : null);
    }

    /// <summary>The numbers and looks written beside a game data, the looks' pictures in its folder (nothing: no file).</summary>
    public void WriteTo(string assetsFile, bool copy = false)
    {
        Database().Write(assetsFile);
        string folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "", GameDatabase.PicturesFolder);
        WriteAudio(folder);
        var keep = All.Where(s => s.Look != null).Select(s => (Name: SpritePicture(s.Id), s.Look))
            .Concat(Effects.Where(e => e.Look != null).Select(e => (Name: EffectPicture(e.Id), e.Look)))
            .Concat(Variants.Where(v => v.Look != null).Select(v => (Name: VariantPicture(v.Variant), v.Look))).ToList();
        if (keep.Count > 0) Directory.CreateDirectory(folder);
        foreach (var (name, look) in keep)
            Controls.Png.Write(Path.Combine(folder, name), look.Strip(), look.FrameWidth * Math.Max(1, look.Pictures.Count), look.FrameHeight);
        if (Directory.Exists(folder))
        {
            foreach (var f in Directory.GetFiles(folder, "*.png"))
                if (!keep.Any(k => string.Equals(k.Name, Path.GetFileName(f), StringComparison.OrdinalIgnoreCase))) File.Delete(f);
            if (Directory.GetFileSystemEntries(folder).Length == 0) Directory.Delete(folder);
        }
        if (!copy) _saved = Json();   // (a copy for a test: still to save)
    }

    /// <summary>A sprite's frames as the game shows them (run by the game a while), the same picture once.</summary>
    public Task<List<FramePicture>> Frames(int id) => _frames.TryGetValue(id, out var have) ? Task.FromResult(have) : GameEngine.Run(() =>
    {
        var list = new List<FramePicture>();
        var pics = Game.Sprites[(SpriteId)id].Pictures;
        // the pictures the game shows of it (the sprite run by the game a while), else its first as the game draws it
        var shown = pics.Shown().ToList();   // (a copy: the pictures keep their own)
        if (shown.Count == 0 && pics.Exists && pics.Frame(0) is { } first) shown.Add((0, 0, first, 0, 0));
        var at = new int[shown.Count];
        for (int i = 0; i < shown.Count; i++)
        {
            var (g, d, f, _, _) = shown[i];
            at[i] = -1;
            if (f == null || f.Pieces.Length == 0) continue;
            at[i] = list.Count;
            list.Add(new FramePicture
            {
                Graphics = g, Direction = d, Width = f.Width, Height = f.Height, OriginX = f.OriginX, OriginY = f.OriginY, Pixels = f.Image.GetPixels().ToArray(),
                Pieces = f.Pieces, Colours = f.Colours, BlockSheets = f.BlockSheets, BlockHigh = f.BlockHigh,
            });
        }
        _frames[id] = list;
        // its animation as the game plays it: the picture of each frame (an index into the list; -1 none)
        _timelines[id] = pics.Timeline.Select(i => i >= 0 && i < at.Length ? at[i] : -1).ToArray();
        return list;
    });

    private readonly Dictionary<int, int[]> _timelines = new();

    /// <summary>A sprite's animation as the game plays it (after <see cref="Frames"/>): each game frame's picture, -1 none.</summary>
    public int[] Timeline(int id) => _timelines.TryGetValue(id, out var t) ? t : Array.Empty<int>();
}
