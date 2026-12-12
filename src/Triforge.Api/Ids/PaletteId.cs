namespace Triforge.Api;

/// <summary>The game's palettes (<see cref="PaletteRegistry"/>: <c>Game.Graphics.Palettes[PaletteId.MainSprites]</c>).</summary>
public enum PaletteId
{
    /// <summary>The HUD's and the menus' colors.</summary>
    Hud,
    /// <summary>The world map's colors (the light world's, then the dark world's).</summary>
    WorldMap,
    /// <summary>Link's colors: his three mails, then his gloves.</summary>
    ArmorAndGloves,
    /// <summary>The rooms' scenery colors, a block for each room palette.</summary>
    DungeonBackground,
    /// <summary>The sprites' main colors (the light world's rows, then the dark world's).</summary>
    MainSprites,
    /// <summary>The colors of the sprites every place shows (items, effects, pots and bushes thrown).</summary>
    MiscSprites,
    /// <summary>The areas' own scenery colors, first and second part.</summary>
    OverworldBackgroundAux12,
    /// <summary>The areas' own scenery colors, third part (the animated tiles').</summary>
    OverworldBackgroundAux3,
    /// <summary>The overworld's main scenery colors.</summary>
    OverworldBackgroundMain,
    /// <summary>The dungeon map's background colors.</summary>
    DungeonMapBackground,
    /// <summary>The dungeon map's sprite colors.</summary>
    DungeonMapSprites,
    /// <summary>The shields' colors.</summary>
    Shield,
    /// <summary>The colors an area or a room gives its own sprites (rows 5 and 6).</summary>
    SpriteAux1,
    /// <summary>The colors an area or a room gives its own sprites (row 0).</summary>
    SpriteAux3,
    /// <summary>The swords' colors.</summary>
    Sword,
}
