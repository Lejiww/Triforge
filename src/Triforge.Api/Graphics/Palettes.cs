using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// One of the game's palettes as it stores them (<see cref="PaletteId"/>: the sprites' main colors, the rooms', the HUD's...): its colors,
/// as RGBA (0xAABBGGRR), each to read and change. The game loads them when a place comes in: a change shows from the
/// next place, room or area loaded (the colors on the screen now: <see cref="ScreenColors"/>).
/// </summary>
public sealed class GamePalette : IGraphic, IReadOnlyList<uint>
{
    private uint[] _original;

    internal GamePalette(string asset, PaletteId id) { Asset = asset; Id = id; }

    /// <summary>Which palette it is.</summary>
    public PaletteId Id { get; }

    /// <summary>Its name (<see cref="Id"/>'s).</summary>
    public string Name => Id.ToString();

    /// <summary>The block of the game's data that holds it.</summary>
    internal string Asset { get; }

    /// <summary>A mod changed a color and the palette was not reset since.</summary>
    public bool IsChanged { get; private set; }

    /// <summary>How many colors it holds.</summary>
    public int Count => Raw().Length / 2;

    /// <summary>A color as RGBA; set: the nearest the game can show (5 bits a channel).</summary>
    public uint this[int i]
    {
        get => Colors.FromSnes(Word(Raw(), i));
        set => Set(new[] { (i, value) });
    }

    /// <summary>All its colors.</summary>
    public uint[] All => Enumerable.Range(0, Count).Select(i => this[i]).ToArray();

    /// <summary>The game's own colors.</summary>
    public uint[] Original => _original ??= Read(GameData.Instance.Assets.Get(Asset), restoreFirst: IsChanged);

    /// <summary>
    /// The 8 colors of a sprite palette row as <see cref="GraphicsSheet.Picture"/> takes them: [0] transparent, then the
    /// 7 colors from color <paramref name="first"/> (the game stores the sprites' rows as 7).
    /// </summary>
    public uint[] SpriteRow(int first)
    {
        var c = new uint[8];
        for (int i = 0; i < 7; i++)
            c[i + 1] = this[first + i];
        return c;
    }

    /// <summary>Changes colors from color <paramref name="first"/> on (RGBA, 0xAABBGGRR).</summary>
    public void Set(int first, params uint[] colors) => Set(colors.Select((c, n) => (first + n, c)));

    /// <summary>The game's own colors back; like any change, shown from the next place loaded.</summary>
    public void Reset()
    {
        GameData.Instance.Assets.Restore(Asset);
        IsChanged = false;
        GraphicsRegistry.Instance.ForgetColors();
    }

    /// <summary>Walks its colors (RGBA, 0xAABBGGRR), first to last.</summary>
    public IEnumerator<uint> GetEnumerator() => ((IEnumerable<uint>)All).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Its name and how many colors it holds, for logs.</summary>
    public override string ToString() => $"{Name} ({Count} colors)";

    private void Set(IEnumerable<(int i, uint c)> colors)
    {
        _original ??= Read(GameData.Instance.Assets.Get(Asset), restoreFirst: IsChanged);
        var b = GameData.Instance.Assets.Get(Asset);
        foreach (var (i, c) in colors)
        {
            if (i < 0 || i * 2 + 1 >= b.Length)
                throw new ArgumentOutOfRangeException(nameof(colors), $"{Name} holds {b.Length / 2} colors");
            int w = Colors.ToSnes(c);
            b[i * 2] = (byte)w;
            b[i * 2 + 1] = (byte)(w >> 8);
        }
        GameData.Instance.Assets.Replace(Asset, b);
        IsChanged = true;
        GraphicsRegistry.Instance.ForgetColors();
    }

    private byte[] Raw() => GameData.Instance.Assets.Get(Asset);

    private static int Word(byte[] b, int i)
    {
        if (i < 0 || i * 2 + 1 >= b.Length)
            throw new ArgumentOutOfRangeException(nameof(i));
        return b[i * 2] | b[i * 2 + 1] << 8;
    }

    private uint[] Read(byte[] b, bool restoreFirst)
    {
        if (restoreFirst)
        {
            var now = GameData.Instance.Assets.Get(Asset);
            GameData.Instance.Assets.Restore(Asset);
            b = GameData.Instance.Assets.Get(Asset);
            GameData.Instance.Assets.Replace(Asset, now);
        }
        var r = new uint[b.Length / 2];
        for (int i = 0; i < r.Length; i++)
            r[i] = Colors.FromSnes(Word(b, i));
        return r;
    }
}

/// <summary>The game's palettes: every block of its data that holds colors.</summary>
public sealed class PaletteRegistry : IReadOnlyList<GamePalette>
{
    private readonly List<GamePalette> _all;
    private readonly Dictionary<string, GamePalette> _byName = new(StringComparer.OrdinalIgnoreCase);

    // the palettes in PaletteId's order, each with the block of the game's data that holds it
    private static readonly string[] kAssets =
    {
        "kHudPalData", "kOverworldMapPaletteData", "kPalette_ArmorAndGloves", "kPalette_DungBgMain", "kPalette_MainSpr",
        "kPalette_MiscSprite_Indoors", "kPalette_OverworldBgAux12", "kPalette_OverworldBgAux3", "kPalette_OverworldBgMain",
        "kPalette_PalaceMapBg", "kPalette_PalaceMapSpr", "kPalette_Shield", "kPalette_SpriteAux1", "kPalette_SpriteAux3", "kPalette_Sword",
    };

    internal PaletteRegistry()
    {
        _all = kAssets.Select((n, i) => new GamePalette(n, (PaletteId)i)).ToList();
        foreach (var p in _all)
        {
            _byName[p.Asset] = p;
            _byName[p.Name] = p;
        }
    }

    /// <summary>A palette of the game's.</summary>
    public GamePalette this[PaletteId id] => _all[(int)id];
    /// <summary>A palette by its name (<see cref="PaletteId"/>'s, as data files write it) or by its block of the game's data.</summary>
    internal GamePalette this[string name] => _byName.TryGetValue(name, out var p) ? p : throw new KeyNotFoundException($"no palette \"{name}\"");
    /// <summary>A palette by its place in the list.</summary>
    GamePalette IReadOnlyList<GamePalette>.this[int index] => _all[index];
    /// <summary>How many palettes the game has.</summary>
    public int Count => _all.Count;
    /// <summary>A palette by its name as a data file writes it (<see cref="PaletteId"/>'s), or null.</summary>
    public GamePalette Find(string name) => _byName.TryGetValue(name, out var p) ? p : null;

    /// <summary>
    /// The ground's color behind the areas (the light world's, the dark world's, the special areas'), which the game has
    /// in its code and not in a palette: asked with the game's when an area is shown. Null: the game's.
    /// </summary>
    public Func<uint, uint> GroundColor
    {
        get => Triforge.Modding.ModHost.World.OwnGroundColor;
        set => Triforge.Modding.ModHost.World.OwnGroundColor = value;
    }
    /// <summary>Walks the game's palettes in <see cref="PaletteId"/>'s order.</summary>
    public IEnumerator<GamePalette> GetEnumerator() => _all.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// The 256 colors on the screen now (the game's palette buffer: 0-127 the scenery's, 128-255 the sprites'), to read
/// and change at once; the game writes them again when a place comes in, a flash or a fade plays.
/// </summary>
public sealed class ScreenColors : IReadOnlyList<uint>
{
    internal ScreenColors() { }

    /// <summary>256.</summary>
    public int Count => 256;

    /// <summary>A color on the screen now (RGBA, 0xAABBGGRR).</summary>
    public uint this[int i]
    {
        get => Colors.FromSnes(BitConverter.ToUInt16(g_ram, main_palette_buffer_offset + Check(i) * 2));
        set
        {
            int w = Colors.ToSnes(value);
            g_ram[main_palette_buffer_offset + Check(i) * 2] = (byte)w;
            g_ram[main_palette_buffer_offset + i * 2 + 1] = (byte)(w >> 8);
            flag_update_cgram_in_nmi = 1;
        }
    }

    private static int Check(int i) => (uint)i < 256 ? i : throw new ArgumentOutOfRangeException(nameof(i));

    /// <summary>Walks the 256 colors on the screen now (RGBA, 0xAABBGGRR).</summary>
    public IEnumerator<uint> GetEnumerator()
    {
        for (int i = 0; i < 256; i++)
            yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The game's colors (15 bits: 0bbbbbgggggrrrrr) and RGBA (0xAABBGGRR).</summary>
public static class Colors
{
    /// <summary>A game color (15 bits, 0bbbbbgggggrrrrr) as opaque RGBA (0xAABBGGRR).</summary>
    public static uint FromSnes(int c) => GraphicsRegistry.Instance.FromSnes(c);

    /// <summary>The nearest game color (5 bits a channel).</summary>
    public static int ToSnes(uint rgba) =>
        (int)((rgba & 0xff) >> 3 | (rgba >> 8 & 0xff) >> 3 << 5 | (rgba >> 16 & 0xff) >> 3 << 10);

    /// <summary>An opaque color from its red, green, blue (0-255).</summary>
    public static uint Rgb(int r, int g, int b) => 0xff000000u | (uint)(b & 0xff) << 16 | (uint)(g & 0xff) << 8 | (uint)(r & 0xff);
}
