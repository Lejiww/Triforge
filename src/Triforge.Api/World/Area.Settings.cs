using System;
using System.Collections.Generic;

namespace Triforge.Api;

// An area's settings in the game data: its graphics, colours, signs, music, sprite sets and size.
public sealed partial class Area
{
    private const string LookTable = "kOverworldAuxTileThemeIndexes", ColoursTable = "kOverworldBgPalettes", SignTable = "kOverworld_SignText";

    // the cells of the area (a large area: its four), in its world
    private IEnumerable<int> Cells()
    {
        int id = (int)Id;
        if (id >= 0x80) { yield return id; yield break; }
        int world = id & 0x40, head = OverworldPlaces.AreaHead(GameData.Instance.Assets, id & 0x3f);
        yield return head | world;
        if (IsLarge) { yield return head + 1 | world; yield return head + 8 | world; yield return head + 9 | world; }
    }

    private int Get(string table) => GameData.Instance.Assets.Get(table)[(int)Id];

    private void SetAll(string table, int value)
    {
        var b = GameData.Instance.Assets.Get(table);
        foreach (int c in Cells())
            if (c < b.Length) b[c] = (byte)value;
        GameData.Instance.Assets.Replace(table, b);
    }

    /// <summary>
    /// Its set of graphics (the game's tile themes: the sheets its map's tiles are drawn with; another area's look:
    /// that area's number). From the next time Link comes in.
    /// </summary>
    public int Graphics { get => Get(LookTable); set => SetAll(LookTable, value); }

    /// <summary>Its colours (the game's sets of overworld palettes). From the next time Link comes in.</summary>
    public int Colours { get => Get(ColoursTable); set => SetAll(ColoursTable, value); }

    /// <summary>The message its signs show when Link reads them: one of the game's (<c>Game.Texts[MessageId.SignLostWoods]</c>)
    /// or a mod's (<see cref="TextRegistry.Add(string)"/>). Null: the special areas have no signs of their own.</summary>
    public Message SignMessage
    {
        get => SignMessageNumber is var n && n >= 0 ? TextRegistry.Instance.Find(n) : null;
        set => SignMessageNumber = (value ?? throw new ArgumentNullException(nameof(value))).Number;
    }

    internal int SignMessageNumber
    {
        get => (int)Id >= 0x80 ? -1 : GameData.Instance.Assets.Get(SignTable) is var b ? b[((int)Id & 0x7f) * 2] | b[((int)Id & 0x7f) * 2 + 1] << 8 : -1;
        set
        {
            if ((int)Id >= 0x80) throw new InvalidOperationException("The special areas have no signs of their own.");
            var b = GameData.Instance.Assets.Get(SignTable);
            int i = ((int)Id & 0x7f) * 2;
            b[i] = (byte)value; b[i + 1] = (byte)(value >> 8);
            GameData.Instance.Assets.Replace(SignTable, b);
        }
    }

    /// <summary>The music at a step of the story (0-3, the game's music sets; the Dark World's: one for all).</summary>
    public MusicTrack MusicAt(int step) => StoryWorld.Instance.Music(step, Id);

    /// <summary>Sets the music at a step of the story (0-3; the Dark World's and the special areas': every step).</summary>
    public void SetMusicAt(int step, MusicTrack track) => StoryWorld.Instance.SetMusic(step, Id, track);

    /// <summary>Sets the music at every step of the story.</summary>
    public void SetMusic(MusicTrack track)
    {
        for (int s = 0; s < StoryWorld.Instance.MusicSetCount; s++) StoryWorld.Instance.SetMusic(s, Id, track);
    }

    /// <summary>Its sprites' graphics set and palette at a step of the story (0-2, the game's sprite sets).</summary>
    public (int Graphics, int Palette) SpriteSetAt(int step) => StoryWorld.Instance.SpriteGraphics(step, Id);

    /// <summary>Sets its sprites' graphics set and palette at a step of the story (0-2; the Dark World's: every step).</summary>
    public void SetSpriteSetAt(int step, int graphics, int palette) => StoryWorld.Instance.SetSpriteGraphics(step, Id, graphics, palette);

    /// <summary>
    /// Makes it a large area (the screens at its right, under it and under its right become part of it) or, large, four
    /// small ones; both worlds, its sprites, secrets, doors and holes moved with it, the ways out onto it kept (see
    /// <see cref="OverworldPlaces.Resize"/>). In <see cref="Mod.Load"/>, before the game uses its data.
    /// </summary>
    public void SetLarge(bool large) => OverworldPlaces.Resize(GameData.Instance.Assets, (int)Id & 0x3f, large);

    /// <summary>Why <see cref="SetLarge"/> would refuse, in words; null: it can.</summary>
    public string SetLargeProblem(bool large) => OverworldPlaces.ResizeProblem(GameData.Instance.Assets, (int)Id & 0x3f, large);

    // the area's top left in world pixels (its first cell's)
    private (int X, int Y) Origin()
    {
        int head = OverworldPlaces.AreaHead(GameData.Instance.Assets, (int)Id & 0x3f);
        return ((head & 7) * 512, (head >> 3) * 512);
    }

    /// <summary>
    /// New tiles of any picture in the area (true colours, any size, no palette): a frame of a picture with its top left
    /// at pixel (x, y) from the area's top left (multiples of 8), on a layer of the game, replacing the tiles it covers;
    /// <paramref name="behavior"/>: what Link meets on them (null: the game's). See <see cref="TileRegistry.SetPicture"/>.
    /// </summary>
    public void SetPicture(int x, int y, ModImage image, int frame = 0, TileLayer layer = TileLayer.Ground, TileBehavior? behavior = null)
    {
        var (ox, oy) = Origin();
        TileRegistry.Instance.SetPicture(null, ox + x, oy + y, image, frame, layer, behavior, IsDarkWorld);
    }

    /// <summary>Takes away the pictures over a rectangle of 8-pixel tiles from pixel (x, y) of the area, w x h tiles.</summary>
    public void ClearPicture(int x, int y, int w, int h)
    {
        var (ox, oy) = Origin();
        TileRegistry.Instance.ClearPicture(null, ox + x, oy + y, w, h, IsDarkWorld);
    }

    /// <summary>What Link meets on the 8-pixel tile at pixel (x, y) of the area, whatever it looks like (null: the game's).</summary>
    public void SetBehavior(int x, int y, TileBehavior? behavior)
    {
        var (ox, oy) = Origin();
        TileRegistry.Instance.SetOutdoors(null, ox + x, oy + y, behavior);
    }
}
