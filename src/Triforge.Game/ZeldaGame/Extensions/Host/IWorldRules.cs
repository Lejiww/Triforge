using System.Collections.Generic;

namespace Triforge.ZeldaGame;

/// <summary>When the overworld's music is chosen, besides Link's arrival from a room (<see cref="IWorldRules.SongAt"/>).</summary>
public enum SongMoment
{
    /// <summary>The picture breaks up before another area (the woods, the special areas): the music fades out (0xF1).</summary>
    AreaDissolving,
    /// <summary>The mirror's warp ends.</summary>
    MirrorArrival,
    /// <summary>The flute's bird put Link down.</summary>
    FluteArrival,
    /// <summary>Soldiers with bolts see Link in Kakariko (0x0C).</summary>
    SoldiersAlarm,
    /// <summary>Zelda speaks to Link in her cell (0x19).</summary>
    ZeldaRescue,
}

/// <summary>The world: its areas' sprites, tiles and graphics, its dungeons' prizes and locks, the inverted world.</summary>
public interface IWorldRules
{
    /// <summary>The dark rooms of the dungeons are lit as by all their torches.</summary>
    bool DarkRoomsLit { get; }
    /// <summary>The floors that only show by a lit torch show without one.</summary>
    bool InvisibleFloorsShown { get; }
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
    /// <summary>A dark room shows the lamp's cone of light, <paramref name="game"/> telling whether Link has the lamp.</summary>
    bool LampLights(bool game);
    /// <summary>The castle's mantle gives way to Link's push (the game: Zelda with him, and the lamp).</summary>
    bool MantleMoves(bool game);
    /// <summary>Link reads a sign of area <paramref name="area"/>: the message shown, the game's being <paramref name="message"/>.</summary>
    ushort SignMessage(int area, ushort message);
    /// <summary>The music back in the Tower of Hera's room under its boss (the game: 0x11, its entrance's).</summary>
    byte HeraMusic { get; }
    /// <summary>The marks of a world's map now, [x, y, icon, number] each (as Messaging.MapMarks; the number that blinks with a crystal, 0: the game's), up to 7; null: the game's, by the story.</summary>
    IReadOnlyList<int[]> MapMarks(bool darkWorld);
    /// <summary>The menu opens again once a boss's heart is taken, before the prize falls.</summary>
    bool MenuAfterBoss { get; }
    /// <summary>The dig that gives the digging game's prize, always; -1: the game's draw.</summary>
    int DigsForPrize { get; }
    /// <summary>The chest game's prize is in the last chest opened, and in no other.</summary>
    bool ChestGameLastWins { get; }
    /// <summary>The smiths keep no sword: true, they give what they are paid for at once; false, they gave it already; null: the game's.</summary>
    bool? SmithsGive();
    /// <summary>The wishing pond's fairy only takes the bottles.</summary>
    bool PondsTakeBottles { get; }
    /// <summary>What Link's uncle holds: 1 his sword, 2 his shield.</summary>
    int UncleHolds { get; }
    /// <summary>The spiked floor hurts Link: the health he loses (eighths of a heart; the game's given).</summary>
    byte SpikeFloorDamage(byte game);
    /// <summary>A number drawn by a boss (<see cref="FightDraws"/>), 0-255; -1: the game draws it.</summary>
    int Draw(int who);
    /// <summary>The song (music command) for the overworld Link arrives in, the game's choice being <paramref name="game"/> (0xF3: the song playing goes on).</summary>
    int SongFor(int game);
    /// <summary>
    /// The areas' song list is played as the C plays it, also by a version whose code chooses the overworld's music by
    /// its own rules (CodeDifference.OverworldMusicByRules): a mod gave the areas their songs. The game: false.
    /// </summary>
    bool PlaysSongList { get; }
    /// <summary>The overworld's music goes by places, as the first version of the game has it (CodeDifference.OverworldMusicByRules), whichever version is played. The game: false.</summary>
    bool SongsByPlace { get; }
    /// <summary>With the music by places: Kakariko keeps its song once Agahnim is beaten. The game: false.</summary>
    bool VillageSongStays { get; }
    /// <summary>The song (music command) at a moment (the areas' ones: with the music by places), the game's choice being <paramref name="game"/>; 0: the music goes on as it is.</summary>
    int SongAt(SongMoment moment, int game);

    /// <summary>
    /// The open world (docs/dev/open-world.md): how differently the cells of game area <paramref name="seen"/> next to
    /// area <paramref name="from"/> look when drawn with <paramref name="from"/>'s graphics and colors (the screen shows
    /// them so while Link is in <paramref name="from"/>), in thousandths of their pixels; -1 when it cannot be told
    /// (the border is then a fade).
    /// </summary>
    int AreaLookDifference(int from, int seen);

    /// <summary>Link touches whirlpool <paramref name="k"/> (a sprite slot), about to be swallowed: true, it does not
    /// take him (it asks again once he has left it and come back).</summary>
    bool HoldsWhirlpool(int k);
    /// <summary>Where the whirlpool swallowing Link leads: a row of the bird's places (kBirdTravel_*), in either world;
    /// -1: the partner of the area's own.</summary>
    int WhirlpoolRow { get; }
    /// <summary>The passage of <see cref="WhirlpoolRow"/> is over: Link is out, in his place.</summary>
    void OnWhirlpoolOver();

    /// <summary>The game's faults put right (<see cref="GameFaults"/>' bits); the game: none.</summary>
    long Corrected { get; }
    /// <summary>The bird comes for Link after Agahnim, the second time (the game: when the pyramid's hole is not dug).</summary>
    bool BirdComes(bool game);

    /// <summary>
    /// The screen never flashes: no lightning, neither over the areas in the rain or on the Dark World's mountain nor from
    /// a spell or a boss, no blinking colours of a Link shocked or of Agahnim's room, the tower's door without its glow.
    /// </summary>
    bool FlashesOff { get; }
    /// <summary>The ground's colour behind an area (15 bits), the game's given.</summary>
    ushort GroundColor(ushort game);

    /// <summary>How much is seen of a dark room without a torch nor the lamp: 0 (the game: nothing) .. 1.</summary>
    float DarkRoomLight { get; }

    /// <summary>The worlds besides the game's own, null without them.</summary>
    IModWorldHost ModWorld { get; }
}
