using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The game's sprite graphics sets (kSpriteTilesets): 144 sets of 4 subsets (the sprite graphics sheets
/// loaded for an area or a room: a room's header byte 3 + 0x40 picks its set, an area's own byte the first 64), 0 in a
/// subset keeping the sheet loaded before. A mod may change them (the randomizers' enemy shuffle); <see cref="Reset"/>
/// puts the game's back.
/// </summary>
public sealed partial class SpriteSets
{
    /// <summary>The one SpriteSets (<c>Game</c> gives it).</summary>
    internal static readonly SpriteSets Instance = new();

    private SpriteSets() { }

    /// <summary>How many sets there are.</summary>
    public int Count => 144;
    private byte[,] s_game;

    /// <summary>Set <paramref name="set"/>'s four sheets as the game has them (null: the sheet loaded before stays).</summary>
    public SpriteSheetId?[] Original(int set) => Sheets(OriginalNumbers(set));
    internal int[] OriginalNumbers(int set) => Read(s_game ?? LoadGfx.kSpriteTilesets, set);

    /// <summary>Set <paramref name="set"/>'s four sheets now (null: the sheet loaded before stays).</summary>
    public SpriteSheetId?[] Get(int set) => Sheets(GetNumbers(set));
    internal int[] GetNumbers(int set) => Read(LoadGfx.kSpriteTilesets, set);

    private static SpriteSheetId?[] Sheets(int[] n) => System.Array.ConvertAll(n, v => v == 0 ? (SpriteSheetId?)null : (SpriteSheetId)v);

    /// <summary>A set's four sheets (null: the sheet loaded before stays).</summary>
    public void Set(int set, SpriteSheetId? s0, SpriteSheetId? s1, SpriteSheetId? s2, SpriteSheetId? s3) =>
        Set(set, (int)(s0 ?? 0), (int)(s1 ?? 0), (int)(s2 ?? 0), (int)(s3 ?? 0));
    internal void Set(int set, int s0, int s1, int s2, int s3)
    {
        if (set < 0 || set >= Count)
            throw new System.ArgumentOutOfRangeException(nameof(set));
        s_game ??= (byte[,])LoadGfx.kSpriteTilesets.Clone();
        LoadGfx.kSpriteTilesets[set, 0] = (byte)s0;
        LoadGfx.kSpriteTilesets[set, 1] = (byte)s1;
        LoadGfx.kSpriteTilesets[set, 2] = (byte)s2;
        LoadGfx.kSpriteTilesets[set, 3] = (byte)s3;
    }

    /// <summary>Every set as the game has it.</summary>
    public void Reset()
    {
        if (s_game != null)
            System.Array.Copy(s_game, LoadGfx.kSpriteTilesets, s_game.Length);
    }

    private int[] Read(byte[,] t, int set) => new int[] { t[set, 0], t[set, 1], t[set, 2], t[set, 3] };
}
