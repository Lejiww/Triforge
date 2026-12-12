using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// One of the game's palettes as it stores them (kPalette_MainSpr, kPalette_DungBgMain, kHudPalData...): its colors,
/// as RGBA (0xAABBGGRR), each to read and change. The game loads them when a place comes in: a change shows from the
/// next place, room or area loaded (the colors on the screen now: <see cref="ScreenColors"/>).
/// </summary>
public sealed class GamePalette : IGraphic, IReadOnlyList<uint>
{
    private uint[] _original;

    internal GamePalette(string name) => Name = name;

    /// <summary>The game's name of it (zelda3's).</summary>
    public string Name { get; }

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
    public uint[] Original => _original ??= Read(GameData.Instance.Assets.Get(Name), restoreFirst: IsChanged);

    /// <summary>Several colors at once, from color <paramref name="first"/>.</summary>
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

    public void Reset()
    {
        GameData.Instance.Assets.Restore(Name);
        IsChanged = false;
    }

    public IEnumerator<uint> GetEnumerator() => ((IEnumerable<uint>)All).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString() => $"{Name} ({Count} colors)";

    private void Set(IEnumerable<(int i, uint c)> colors)
    {
        _original ??= Read(GameData.Instance.Assets.Get(Name), restoreFirst: IsChanged);
        var b = GameData.Instance.Assets.Get(Name);
        foreach (var (i, c) in colors)
        {
            if (i < 0 || i * 2 + 1 >= b.Length)
                throw new ArgumentOutOfRangeException(nameof(colors), $"{Name} holds {b.Length / 2} colors");
            int w = Colors.ToSnes(c);
            b[i * 2] = (byte)w;
            b[i * 2 + 1] = (byte)(w >> 8);
        }
        GameData.Instance.Assets.Replace(Name, b);
        IsChanged = true;
    }

    private byte[] Raw() => GameData.Instance.Assets.Get(Name);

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
            var now = GameData.Instance.Assets.Get(Name);
            GameData.Instance.Assets.Restore(Name);
            b = GameData.Instance.Assets.Get(Name);
            GameData.Instance.Assets.Replace(Name, now);
        }
        var r = new uint[b.Length / 2];
        for (int i = 0; i < r.Length; i++)
            r[i] = Colors.FromSnes(Word(b, i));
        return r;
    }
}

/// <summary>The game's palettes by name: every block of its data that holds colors.</summary>
public sealed class PaletteRegistry : IReadOnlyList<GamePalette>
{
    private readonly List<GamePalette> _all;
    private readonly Dictionary<string, GamePalette> _byName = new(StringComparer.OrdinalIgnoreCase);

    internal PaletteRegistry()
    {
        _all = GameData.Instance.Assets.Names
            .Where(n => n.StartsWith("kPalette_", StringComparison.Ordinal) || n is "kHudPalData" or "kOverworldMapPaletteData")
            .OrderBy(n => n, StringComparer.Ordinal).Select(n => new GamePalette(n)).ToList();
        foreach (var p in _all)
            _byName[p.Name] = p;
    }

    /// <summary>A palette by name (throws when there is none: <see cref="Find"/>).</summary>
    public GamePalette this[string name] => _byName.TryGetValue(name, out var p) ? p : throw new KeyNotFoundException($"no palette \"{name}\"");
    /// <summary>A palette by its place in the list.</summary>
    public GamePalette this[int index] => _all[index];
    /// <summary>How many palettes the game has.</summary>
    public int Count => _all.Count;
    /// <summary>A palette by name, or null.</summary>
    public GamePalette Find(string name) => _byName.TryGetValue(name, out var p) ? p : null;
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
