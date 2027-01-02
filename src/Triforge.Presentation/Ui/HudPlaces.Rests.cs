using System;
using System.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The HUD out of the picture while there is nothing new in it (the options' Show the HUD): it comes back for a few seconds when what
/// it says changes (Link hurt or healed, something taken or used, a floor's name) and when the item menu closes, which pushes it out of
/// the picture while it is open; the line of items shows it. Only the picture: the game lays it out as always.
/// </summary>
internal static partial class HudPlaces
{
    private const double kStays = 4;   // seconds

    private static readonly Stopwatch s_since = new();
    private static ulong s_said;

    /// <summary>It is not to be drawn now.</summary>
    internal static bool Rests => Set.HudShown != HudShown.Always && !HudView.Editing && !(s_since.IsRunning && s_since.Elapsed.TotalSeconds < kStays);

    private static bool InItemMenu => Ram.main_module_index == 0x0e && Ram.submodule_index == 1 || Hud.ItemLineOpen;

    /// <summary>The program, once a frame of the game: whether what the HUD says is still the same.</summary>
    internal static void Watch()
    {
        if (Set.HudShown == HudShown.Always)
            return;
        if (InItemMenu)
            s_since.Restart();
        if (Set.HudShown == HudShown.AfterItemMenu)
            return;
        ulong says = ZeldaRtl.Fnv(Ram.g_ram.AsSpan(Ram.hud_tile_indices_buffer_offset, 2 * Hud.StatusDisplayTiles));
        for (int i = 0; Partners.On && i < Partners.Count; i++)
            says = says * 31 + (Partners.IsComputer(i) ? 0 : (uint)Partners.Health(i));
        if (says != s_said)
            s_since.Restart();
        s_said = says;
    }
}
