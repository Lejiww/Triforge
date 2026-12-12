using System.Collections.Generic;

namespace Triforge.ZeldaGame;

/// <summary>The world: its areas' sprites, tiles and graphics, its dungeons' prizes and locks, the inverted world.</summary>
public interface IWorldRules
{
    /// <summary>A sprite of the game's own list for overworld area <paramref name="area"/> at (x, y) is not placed.</summary>
    bool HidesGameSprite(int area, int x, int y);
    /// <summary>The sprites placed in a game's overworld area besides its own (x, y, type), null for none.</summary>
    IReadOnlyList<(int X, int Y, byte Type)> ExtraSpritesIn(int area);
    /// <summary>
    /// Overworld_LoadProximaSpriteIfAlive: a sprite placed in the area (type, world x, y) is about to come in as its
    /// place nears the view; false: not now (its place stays unloaded, tried again as it comes near).
    /// </summary>
    bool SpriteLoadsNow(int type, int x, int y);
    /// <summary>
    /// Overworld_DecompressAndDrawAllQuadrants decoded an area's map16 grid (dung_bg2, 64 x 64 words): its tiles may
    /// change before the game draws it and reads its collisions.
    /// </summary>
    void OnOverworldDecoded(int area);
    /// <summary>Outdoors, the behavior (tile attribute) of the 8-pixel tile at world pixel (x, y), the game's being <paramref name="game"/>.</summary>
    byte TileAttrAt(int x, int y, byte game);
    /// <summary>An area's own attributes of the 512 map8 tiles, null: the game's kMap8DataToTileAttr.</summary>
    byte[] TileAttrsOf(int area);
    /// <summary>A background graphics sheet (decompressed 3bpp, 0x600 bytes) in place of the game's sheet n, null: the game's.</summary>
    byte[] BackgroundSheet(int sheet);
    /// <summary>A mod's sprite graphics sheet in place of the game's (as the game has it decompressed), or null.</summary>
    byte[] SpriteSheet(int sheet);

    /// <summary>The medallion opening Misery Mire / Turtle Rock (0 Bombos, 1 Ether, 2 Quake), -1: the game's own.</summary>
    int MireMedallion { get; }
    int TurtleRockMedallion { get; }
    /// <summary>
    /// The game's dungeons' prizes (by dungeon 0-13), null: the game's own (a pendant in the light world, a crystal in
    /// the dark world). PrizeCrystal: a crystal, else a pendant; PrizeBit: its bit in link_has_crystals /
    /// link_which_pendants; PrizeFalling: what falls after the boss (AncillaAdd_FallingPrize: 1-3 the pendants, 6 a crystal).
    /// </summary>
    bool[] PrizeCrystal { get; }
    byte[] PrizeBit { get; }
    byte[] PrizeFalling { get; }

    /// <summary>The inverted world (z3randomizer's InvertedMode): Link's home is the dark world, the light one makes
    /// him a bunny, the mirror and the flute work the other way round...</summary>
    bool Inverted { get; }
    /// <summary>The castle's big doors of the tower (map16 0x169): true keeps them shut (as after Agahnim), false opens
    /// them; null: the game's (open before Agahnim is beaten).</summary>
    bool? AgahnimDoorLocks();
    /// <summary>Link arrived by the mirror at (x, y) where he must bonk back (besides the game's walls).</summary>
    bool MirrorBonksAt(int x, int y);
    /// <summary>The frog / the smith may follow Link through any door (the game: not the caves of several doors).</summary>
    bool SmithEntersAnyDoor { get; }
    /// <summary>The flute's travel keeps the floodgate's water (drained for good).</summary>
    bool FloodgateStays { get; }
    /// <summary>The potion shop's powder is there without leaving the area first.</summary>
    bool PowderAnyTime { get; }
    /// <summary>The song (music command) for the overworld Link arrives in, the game's choice being <paramref name="game"/> (0xF3: the song playing goes on).</summary>
    int SongFor(int game);
    /// <summary>
    /// The areas' song list is played as the C plays it, also by a version whose code chooses the overworld's music by
    /// its own rules (CodeDifference.OverworldMusicByRules): a mod gave the areas their songs. The game: false.
    /// </summary>
    bool PlaysSongList { get; }

    /// <summary>
    /// The open world (docs/dev/open-world.md): how differently the cells of game area <paramref name="seen"/> next to
    /// area <paramref name="from"/> look when drawn with <paramref name="from"/>'s graphics and colors (the screen shows
    /// them so while Link is in <paramref name="from"/>), in thousandths of their pixels; -1 when it cannot be told
    /// (the border is then a fade).
    /// </summary>
    int AreaLookDifference(int from, int seen);

    /// <summary>The worlds besides the game's own, null without them.</summary>
    IModWorldHost ModWorld { get; }
}
