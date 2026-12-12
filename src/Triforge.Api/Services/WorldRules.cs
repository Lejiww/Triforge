using System;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>Rules of the two worlds a mod may turn around. Off by default.</summary>
public sealed partial class WorldRules
{
    /// <summary>The one WorldRules (<c>Game</c> gives it).</summary>
    internal static readonly WorldRules Instance = new();

    private WorldRules() { }

    /// <summary>
    /// The inverted world as z3randomizer plays it: Link's home is the dark world (the light one makes him a bunny
    /// without the Moon Pearl), the mirror takes him from the light world to the dark one and leaves its portal there,
    /// the flute's duck flies in the dark world (set free at the village's weathervane), no barrier at the castle, no
    /// hole on the pyramid (Agahnim 2's opens in the castle's court), no rocks the game puts by hand in the light
    /// world, Turtle Rock's pegs solved, the tower's seal broken at the castle's door. The mod gives the world its
    /// tables and tiles itself.
    /// </summary>
    public bool Inverted
    {
        get => ModHost.World.Inverted;
        set => ModHost.World.Inverted = value;
    }

    /// <summary>Whether a world (dark: true) makes Link a bunny without the Moon Pearl.</summary>
    public bool IsBunnyWorld(bool dark) => GameHost.IsBunnyWorld(dark);

    /// <summary>The castle's big doors of the tower (map16 0x169), asked each time Link walks into them: true keeps
    /// them shut, false opens them, null the game's (open until Agahnim is beaten). Null: the game's.</summary>
    public Func<bool?> AgahnimDoorLocked
    {
        get => ModHost.World.AgahnimDoorLocked;
        set => ModHost.World.AgahnimDoorLocked = value;
    }

    /// <summary>Places (world pixels) where Link arriving by the mirror bonks back to where he came from, besides the
    /// game's walls. Null: none.</summary>
    public Func<int, int, bool> MirrorBonk
    {
        get => ModHost.World.MirrorBonk;
        set => ModHost.World.MirrorBonk = value;
    }

    /// <summary>
    /// A 16-pixel tile of the world (x, y counted in tiles from the world's top left) where the mirror puts Link back
    /// where he came from, besides the game's walls and <see cref="MirrorBonk"/>.
    /// </summary>
    public void BlockMirror(int tileX, int tileY) => (ModHost.World.MirrorBlocks ??= new()).Add((tileX, tileY));

    /// <summary>A tile blocked by <see cref="BlockMirror"/> open to the mirror again.</summary>
    public void UnblockMirror(int tileX, int tileY) => ModHost.World.MirrorBlocks?.Remove((tileX, tileY));

    /// <summary>The tiles blocked by <see cref="BlockMirror"/>.</summary>
    public System.Collections.Generic.IReadOnlyCollection<(int TileX, int TileY)> MirrorBlocks =>
        (System.Collections.Generic.IReadOnlyCollection<(int, int)>)ModHost.World.MirrorBlocks ?? System.Array.Empty<(int, int)>();

    /// <summary>Every tile blocked by <see cref="BlockMirror"/> open again.</summary>
    public void ClearMirrorBlocks() => ModHost.World.MirrorBlocks = null;

    /// <summary>Starts the tower's seal breaking (the crystals' cutscene), if the crystals allow and it is not open yet.</summary>
    public void BreakTowerSeal() => Triforge.ZeldaGame.Ancilla.AncillaAdd_GTCutscene();

    /// <summary>The tower's seal is broken (event 0x43's overlay).</summary>
    public bool TowerSealBroken => (Ram.Get_save_ow_event_info(0x43) & 0x20) != 0;
}
