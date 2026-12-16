using System;
using System.Collections.Generic;
using System.Linq;
using G = Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// Every graphic of the game and the engine (<see cref="Game.Graphics"/>): the graphics sheets of the sprites and
/// of the scenery, the palettes, the colors on the screen now, Link's look, the text box's font, the buttons'
/// pictures. Each is an <see cref="IGraphic"/> (name, changed, reset); <see cref="All"/> holds them all.
/// The words drawn in pictures (the item menu's names, the HUD's, the title's) are in the sheets: change them there.
/// </summary>
public sealed partial class GraphicsRegistry
{
    private SheetList<SpriteSheetId> _sprites;
    private SheetList<BackgroundSheetId> _backgrounds;
    private PaletteRegistry _palettes;

    /// <summary>The one GraphicsRegistry (<c>Game</c> gives it).</summary>
    internal static readonly GraphicsRegistry Instance = new();

    private GraphicsRegistry() { }

    /// <summary>The game's sprite graphics sets (the sheets loaded for an area or a room).</summary>
    public SpriteSets SpriteSets => SpriteSets.Instance;

    /// <summary>The sprites' colors: the eight sprite palettes, by type, area and room.</summary>
    public SpritePalettes SpritePalettes => SpritePalettes.Instance;

    /// <summary>
    /// The sprites' sheets (enemies, people, items, effects, the HUD's and menus' pieces), by name: the same sheets
    /// in every version of the game. A few hold a version's own pictures (its letters and kana, its title, "The End",
    /// some of the ending's pieces: sheets 0, 8, 41, 43, 45, 50, 97 and 105-107); for a sprite of the game, its
    /// pictures by name (<see cref="SpriteType.Pictures"/>) are made by that version's own code.
    /// </summary>
    public SheetList<SpriteSheetId> SpriteSheets => _sprites ??= new(Sheets(SheetKind.Sprite, G.Assets.kSprGfx));

    /// <summary>The scenery's sheets (the rooms', the world's), by name: the same sheets in every version of the
    /// game; a few hold a version's own pictures (its title's logo and words, the name screen's, a few signs: sheets
    /// 22-30, 57, 63-65, 75-91 and 113-114 here and there).</summary>
    public SheetList<BackgroundSheetId> BackgroundSheets => _backgrounds ??= new(Sheets(SheetKind.Background, G.Assets.kBgGfx));

    /// <summary>The game's palettes by name.</summary>
    public PaletteRegistry Palettes => _palettes ??= new PaletteRegistry();

    /// <summary>The 256 colors on the screen now.</summary>
    public ScreenColors ScreenColors { get; } = new();

    /// <summary>Link's look (his sheet and palettes, .zspr files).</summary>
    public LinkGraphics Link => LinkGraphics.Instance;

    /// <summary>The text box's letters.</summary>
    public FontGraphics Font { get; } = new();

    /// <summary>The controller buttons' pictures (the engine's HD screens, the item menu's pages).</summary>
    public ButtonGraphics Buttons => ButtonGraphics.Instance;

    /// <summary>The sky over the game's picture: clouds, wind, rain or snow, lightning.</summary>
    public Sky Sky => Sky.Instance;

    /// <summary>The picture's shape as it changes the game (wide view, taller screen, wide camera): imposing one.</summary>
    public GameView View => GameView.Instance;

    /// <summary>The color grade over the game's picture: tint, night, fog, seasons.</summary>
    public ScreenGrade Grade => ScreenGrade.Instance;

    /// <summary>Every graphic: the sheets, the palettes, Link, the font, the buttons' pictures.</summary>
    public IEnumerable<IGraphic> All =>
        SpriteSheets.Cast<IGraphic>().Concat(BackgroundSheets).Concat(Palettes).Append(Link).Append(Font).Concat(Buttons.All);

    /// <summary>Every change of every graphic away.</summary>
    public void ResetAll()
    {
        foreach (var g in All)
            if (g.IsChanged)
                g.Reset();
    }

    private static IReadOnlyList<GraphicsSheet> Sheets(SheetKind kind, Func<int, G.MemBlk> asset)
    {
        var l = new List<GraphicsSheet>();
        for (int i = 0; asset(i).ptr != null; i++)
            l.Add(new GraphicsSheet(kind, i));
        return l;
    }
}

/// <summary>Link's look: the game's, a .zspr file's, a mod's sheet and palettes (<see cref="LinkSprite"/>).</summary>
public sealed partial class LinkGraphics : IGraphic
{
    /// <summary>The one LinkGraphics (<c>Game</c> gives it).</summary>
    internal static readonly LinkGraphics Instance = new();

    private LinkGraphics() { }

    /// <summary>Always "Link".</summary>
    public string Name => "Link";

    /// <summary>The look in use; set: Link has it at once.</summary>
    public LinkSprite Current
    {
        get => Applied ?? Original;
        set => Apply(value ?? Original);
    }

    /// <summary>Link takes the look of a .zspr file.</summary>
    public void Load(string zsprPath) => Current = LinkSprite.LoadZspr(zsprPath);

    /// <summary>Link wears a look other than the game's own.</summary>
    public bool IsChanged => Applied != null && Applied != Original;

    /// <summary>Link takes the game's own look back at once.</summary>
    public void Reset() => Restore();

    /// <summary>Its <see cref="Name"/>.</summary>
    public override string ToString() => Name;
}

/// <summary>
/// The text box's letters (the game's font): a text drawn as a picture in them, one letter's picture, a game letter
/// redrawn, a new letter added (another script, a symbol). A letter is 8 x 16 pixels of values 0-3 (0 empty, 1 the
/// letter's color, 2-3 its outline and shade, as the game's), with its width (1-8 pixels of advance).
/// </summary>
public sealed class FontGraphics : IGraphic
{
    private G.ZeldaEnv _env;
    private byte[] _data;
    private int _offset, _size;
    private readonly HashSet<char> _redrawn = new();

    internal FontGraphics() { }

    /// <summary>Always "Font".</summary>
    public string Name => "Font";

    /// <summary>A game letter was redrawn (<see cref="Redraw"/>).</summary>
    public bool IsChanged => _redrawn.Count != 0;

    /// <summary>A line of text in the text box's letters (accented and mods' letters too), as a picture 16 high.</summary>
    public ModImage Picture(string text, uint rgba = 0xfff8f8f8) => TextRegistry.Instance.Picture(text, rgba);

    /// <summary>The game has its own letter for this one (else <see cref="Add"/> gives it one).</summary>
    public bool HasLetter(char c) => TextRegistry.Instance.AlphabetCode(c) >= 0;

    /// <summary>A game letter's pixels (8 x 16, values 0-3), as shown now.</summary>
    public byte[] Letter(char c)
    {
        int code = Code(c);
        return TextRegistry.Instance.GlyphOf(code, G.TypeHelpers.FindIndexInMemblk(G.ZeldaRtl.Env.dialogue_font_blk, 0));
    }

    /// <summary>
    /// Redraws one of the game's letters, everywhere the text box shows it (the game's messages and the mods'):
    /// 8 x 16 pixels of values 0-3; <paramref name="width"/> its advance (0: as it was).
    /// </summary>
    public void Redraw(char c, byte[] pixels8x16, int width = 0)
    {
        if (pixels8x16 == null || pixels8x16.Length != 8 * 16)
            throw new ArgumentException("a letter is 8 x 16 pixels", nameof(pixels8x16));
        int code = Code(c);
        Own();
        var env = G.ZeldaRtl.Env;
        var tiles = G.TypeHelpers.FindIndexInMemblk(env.dialogue_font_blk, 0);
        int glyph = (code & 0x70) * 2 + (code & 0xf);
        for (int y = 0; y < 16; y++)
        {
            int lo = 0, hi = 0;
            for (int x = 0; x < 8; x++)
            {
                int v = pixels8x16[y * 8 + x] & 3;
                lo |= (v & 1) << (7 - x);
                hi |= (v >> 1) << (7 - x);
            }
            int at = tiles.offset + (glyph + (y < 8 ? 0 : 16)) * 16 + (y & 7) * 2;
            tiles.ptr[at] = (byte)lo;
            tiles.ptr[at + 1] = (byte)hi;
        }
        if (width > 0)
        {
            var widths = G.TypeHelpers.FindIndexInMemblk(env.dialogue_font_blk, 1);
            widths.ptr[widths.offset + code] = (byte)Math.Clamp(width, 1, 8);
        }
        _redrawn.Add(c);
    }

    /// <summary>A letter the game has not (another script, a symbol), for the mods' texts: 8 x 16 pixels of values 0-3.</summary>
    public void Add(char c, byte[] pixels8x16, int width) => TextRegistry.Instance.AddLetter(c, pixels8x16, width);

    /// <summary>The game's letters back (the added ones stay).</summary>
    public void Reset()
    {
        if (_env != null && _data != null)
        {
            _env.dialogueFontData = _data;
            _env.dialogueFontDataOffset = _offset;
            _env.dialogueFontDataSize = _size;
        }
        _env = null;
        _data = null;
        _redrawn.Clear();
    }

    private static int Code(char c)
    {
        int code = TextRegistry.Instance.AlphabetCode(c);
        return code >= 0 ? code : throw new ArgumentException($"the game has no letter '{c}' (Add gives it one)", nameof(c));
    }

    // the font's bytes copied once, so the game's data stays as it is (Reset puts it back)
    private void Own()
    {
        var env = G.ZeldaRtl.Env;
        if (_env == env && _data != null)
            return;
        _env = env;
        _data = env.dialogueFontData;
        _offset = env.dialogueFontDataOffset;
        _size = env.dialogueFontDataSize;
        env.dialogueFontData = _data[_offset..(_offset + _size)];
        env.dialogueFontDataOffset = 0;
    }

    /// <summary>Its <see cref="Name"/>.</summary>
    public override string ToString() => Name;
}

/// <summary>The controller buttons' pictures, each to read and replace (<see cref="ButtonPicture"/>).</summary>
public sealed partial class ButtonGraphics
{
    private readonly Dictionary<Buttons, ButtonPicture> _all = new();

    /// <summary>The one ButtonGraphics (<c>Game</c> gives it).</summary>
    internal static readonly ButtonGraphics Instance = new();

    private ButtonGraphics() { }

    /// <summary>A button's picture: A, B, X, Y, L, R, Start, Select, or ways of the cross (Up, Up | Left...).</summary>
    public ButtonPicture this[Buttons b] => _all.TryGetValue(b, out var p) ? p : _all[b] = new ButtonPicture(b);

    /// <summary>The single buttons' pictures.</summary>
    public IEnumerable<ButtonPicture> All => new[]
    {
        Api.Buttons.A, Api.Buttons.B, Api.Buttons.X, Api.Buttons.Y, Api.Buttons.L, Api.Buttons.R,
        Api.Buttons.Start, Api.Buttons.Select, Api.Buttons.Up, Api.Buttons.Down, Api.Buttons.Left, Api.Buttons.Right,
    }.Select(b => this[b]);
}

/// <summary>One button's picture: the engine's, or a mod's in its place everywhere it shows.</summary>
public sealed class ButtonPicture : IGraphic
{
    internal ButtonPicture(Buttons button) => Button = button;

    /// <summary>The button it shows.</summary>
    public Buttons Button { get; }
    /// <summary>"button " and the button's name ("button A").</summary>
    public string Name => $"button {Button}";

    /// <summary>The picture shown; set: a mod's in its place (null: the engine's back).</summary>
    public ModImage Picture
    {
        get => ButtonGraphics.Instance.Of(Button);
        set => ButtonGraphics.Instance.Replace(Button, value);
    }

    /// <summary>The engine's own picture.</summary>
    public ModImage Original => ButtonGraphics.Instance.Original(Button);

    /// <summary>A mod's picture stands in for the engine's.</summary>
    public bool IsChanged => ButtonGraphics.Instance.IsReplaced(Button);

    /// <summary>The engine's own picture back (the same as setting <see cref="Picture"/> to null).</summary>
    public void Reset() => ButtonGraphics.Instance.Replace(Button, null);

    /// <summary>Its <see cref="Name"/>.</summary>
    public override string ToString() => Name;
}
