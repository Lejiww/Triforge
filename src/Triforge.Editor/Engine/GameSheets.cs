using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>One of the game's graphics sheets as the database shows it: its pixels' colour numbers, its size.</summary>
public sealed class SheetPicture
{
    public SheetKind Kind { get; init; }
    public int Index { get; init; }
    /// <summary>Bits a pixel: 3 (8 colours, 0 transparent), or 2 (the HUD's and menus' sheets: 4 colours).</summary>
    public int Bits { get; init; }
    public int Width => 128;
    public int Height { get; init; }
    /// <summary>Colour numbers, 128 x Height, row by row.</summary>
    public byte[] Indexes { get; set; }
    /// <summary>Its bytes as the game decompresses them, the changes in.</summary>
    public byte[] Raw { get; set; }
    /// <summary>Its bytes as the game data saved holds them (what it is written back as, when it is that again).</summary>
    public byte[] SavedRaw { get; set; }
    public bool Changed { get; set; }
    public string Name => (Kind == SheetKind.Sprite ? "Sprite sheet " : "Scenery sheet ") + $"0x{Index:X2}";
}

/// <summary>One of the game's palettes (kPalette_..., kHudPalData...): its colours now (RGBA 0xAABBGGRR), as saved.</summary>
public sealed class PaletteColours
{
    public string Name { get; init; }
    public uint[] Colors { get; set; }
    /// <summary>The colours as the game data holds them (the file open), to write only those changed.</summary>
    public uint[] Saved { get; set; }
    public bool Changed { get; set; }
}

/// <summary>
/// The game's graphics sheets for the database (Graphics tab): the sprites' 108 (kSprGfx) and the scenery's (kBgGfx),
/// read and changed through the game's own engine (Game.Graphics: the decoding is the game's, and the maps the editor
/// draws show a change at once), written into the game data on Save the game's way: a sprite sheet of 3 bits a pixel as
/// its 0x600 bytes (the game copies a sheet of that size as it is), any other sheet in the game's compressed format
/// (its "copy" commands, which LoadGfx.Decompress reads as any other). The palettes, to show them in.
/// </summary>
public sealed class GameSheets
{
    public List<SheetPicture> Sprites { get; } = new();
    public List<SheetPicture> Scenery { get; } = new();
    /// <summary>The game's palettes: their names and colours (RGBA 0xAABBGGRR).</summary>
    public List<PaletteColours> Palettes { get; } = new();
    /// <summary>The sprite graphics sets: each one's four sheets.</summary>
    public List<int[]> SpriteSets { get; } = new();

    public bool Changed => Sprites.Concat(Scenery).Any(s => s.Changed) || Palettes.Any(p => p.Changed);

    public static Task<GameSheets> Load() => GameEngine.Run(() =>
    {
        var g = new GameSheets();
        foreach (var s in Game.Graphics.SpriteSheets) g.Sprites.Add(Read(s));
        foreach (var s in Game.Graphics.BackgroundSheets) g.Scenery.Add(Read(s));
        foreach (var p in Game.Graphics.Palettes) g.Palettes.Add(new PaletteColours { Name = p.Asset, Colors = p.All.ToArray(), Saved = p.All.ToArray() });
        for (int i = 0; i < Game.Graphics.SpriteSets.Count; i++) g.SpriteSets.Add(Game.Graphics.SpriteSets.GetNumbers(i).ToArray());
        return g;
    });

    private static SheetPicture Read(GraphicsSheet s) => new()
    {
        Kind = s.Kind, Index = s.Index, Bits = s.Bits, Height = s.Height, Indexes = s.Indexes.ToArray(), Raw = s.Raw.ToArray(), SavedRaw = s.Raw.ToArray(),
    };

    private static GraphicsSheet Live(SheetPicture p) => p.Kind == SheetKind.Sprite ? Game.Graphics.SpriteSheets.At(p.Index) : Game.Graphics.BackgroundSheets.At(p.Index);

    /// <summary>New pixels for a sheet (colour numbers, 128 x its height): given to the game, its bytes kept.</summary>
    public Task Set(SheetPicture p, byte[] indexes) => GameEngine.Run(() =>
    {
        var live = Live(p);
        live.Replace(indexes);
        p.Indexes = live.Indexes.ToArray();
        p.Raw = live.Raw.ToArray();
        p.Changed = true;
        return true;
    });

    /// <summary>A sheet's bytes given back to the game as they were (Cancel).</summary>
    public Task Restore(SheetPicture p, byte[] raw, bool changed) => GameEngine.Run(() =>
    {
        var live = Live(p);
        live.ReplaceRaw(raw);
        p.Raw = live.Raw.ToArray();
        p.Indexes = live.Indexes.ToArray();
        p.Changed = changed;
        return true;
    });

    /// <summary>Colours of a palette changed (index, RGBA): given to the game, kept as the game keeps them (5 bits a channel).</summary>
    public Task SetColours(PaletteColours p, IEnumerable<(int Index, uint Rgba)> colours) => GameEngine.Run(() =>
    {
        var live = Game.Graphics.Palettes[p.Name];
        foreach (var (i, c) in colours) live[i] = c;
        p.Colors = live.All.ToArray();
        p.Changed = !p.Colors.AsSpan().SequenceEqual(p.Saved);
        return true;
    });

    /// <summary>The sprite graphics sets that load a sprite sheet (0-63 the overworld's, 64 on the rooms').</summary>
    public IEnumerable<int> SetsUsing(int sheet) => Enumerable.Range(0, SpriteSets.Count).Where(i => SpriteSets[i].Contains(sheet));

    /// <summary>The changed sheets written into the game data (only those).</summary>
    public void WriteTo(GameDataFile f)
    {
        Write(f, "kSprGfx", Sprites);
        Write(f, "kBgGfx", Scenery);
        foreach (var p in Palettes)
        {
            // from the bytes saved: a colour back to its saved one keeps its saved bytes
            if (!_base.ContainsKey(p.Name) && !p.Changed) continue;
            if (!_base.TryGetValue(p.Name, out var saved)) _base[p.Name] = saved = f.Get(p.Name);
            var b = saved.ToArray();
            for (int i = 0; i < p.Colors.Length && i * 2 + 1 < b.Length; i++)
            {
                if (p.Colors[i] == p.Saved[i]) continue;   // an unchanged colour keeps its bytes as they are
                int w = Snes(p.Colors[i]);
                b[i * 2] = (byte)w;
                b[i * 2 + 1] = (byte)(w >> 8);
            }
            f.Set(p.Name, b);
        }
    }

    /// <summary>A colour (RGBA) as the Super Nintendo's word: 5 bits of red, green, blue.</summary>
    public static int Snes(uint c) => (int)((c & 0xFF) >> 3) | (int)(((c >> 8) & 0xFF) >> 3) << 5 | (int)(((c >> 16) & 0xFF) >> 3) << 10;

    /// <summary>A Super Nintendo word as RGBA (each 5 bits widened as the game's colours are).</summary>
    public static uint FromSnes(int w)
    {
        uint r = (uint)(w & 31), g = (uint)((w >> 5) & 31), b = (uint)((w >> 10) & 31);
        r = r << 3 | r >> 2; g = g << 3 | g >> 2; b = b << 3 | b >> 2;
        return 0xFF000000u | b << 16 | g << 8 | r;
    }

    // from the bytes saved: a sheet whose bytes are those saved again keeps its saved bytes (the marks stay till Save)
    private void Write(GameDataFile f, string name, List<SheetPicture> sheets)
    {
        if (!_base.ContainsKey(name) && !sheets.Any(s => s.Changed)) return;
        if (!_base.TryGetValue(name, out var saved)) _base[name] = saved = f.Get(name);
        var arr = GameDataFile.Unpack(saved);
        foreach (var s in sheets)
            if (!s.Raw.AsSpan().SequenceEqual(s.SavedRaw)) arr[s.Index] = Stored(s);
        f.Set(name, GameDataFile.Pack(arr));
    }

    private readonly Dictionary<string, byte[]> _base = new();   // each asset as saved, once written

    /// <summary>Saved: what is now is what the game data holds (the marks taken away).</summary>
    public void MarkSaved()
    {
        _base.Clear();
        foreach (var s in Sprites.Concat(Scenery)) { s.SavedRaw = s.Raw.ToArray(); s.Changed = false; }
        foreach (var p in Palettes) { p.Saved = p.Colors.ToArray(); p.Changed = false; }
    }

    /// <summary>A sheet's bytes as the game data keeps them.</summary>
    public static byte[] Stored(SheetPicture s) =>
        s.Kind == SheetKind.Sprite && s.Index < 103 && s.Raw.Length == 0x600 ? s.Raw.ToArray() : CopyCommands(s.Raw);

    /// <summary>
    /// Bytes in the game's compressed format made of "copy" commands only: a header byte of length-1 (up to 32 bytes),
    /// or the long form 0xE0 | (length-1) >> 8, (length-1) &amp; 0xFF (up to 1024), the bytes, then 0xFF.
    /// </summary>
    public static byte[] CopyCommands(byte[] raw)
    {
        var o = new List<byte>(raw.Length + raw.Length / 1024 * 2 + 4);
        for (int i = 0; i < raw.Length;)
        {
            int n = Math.Min(1024, raw.Length - i);
            if (n <= 32) o.Add((byte)(n - 1));
            else { o.Add((byte)(0xE0 | ((n - 1) >> 8))); o.Add((byte)((n - 1) & 0xFF)); }
            for (int k = 0; k < n; k++) o.Add(raw[i + k]);
            i += n;
        }
        o.Add(0xFF);
        return o.ToArray();
    }
}
