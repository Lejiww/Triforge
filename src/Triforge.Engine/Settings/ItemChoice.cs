using System;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Settings;

/// <summary>
/// What the player set up in the item menu with "Items on L and R" - the items on X, L and R, the items' order -, kept with
/// the game file's options: the game itself has them in its RAM only, empty again each time a game file is started.
/// </summary>
internal static class ItemChoice
{
    private static bool s_given;   // the game file being played has them back

    /// <summary>After each game frame: given back as the game file starts, then kept as the player changes them.</summary>
    public static void AfterFrame()
    {
        var o = SettingsStore.CurrentFile != 0 ? SettingsStore.Current : null;
        if (o is not { ItemsOnLR: true })
        {
            s_given = false;
            return;
        }
        if (Ram.main_module_index is not (0x07 or 0x09 or 0x0b))   // Link in the game; a menu open: once it is closed
            return;
        if (!s_given)
        {
            s_given = true;
            // (none there: a state loaded may hold its own)
            if (Hud.ItemsOnButtons.All(i => i == 0) && o.ItemsOnXLR is { } items)
                Hud.ItemsOnButtons = items;
            if (Hud.ItemOrder == null && o.ItemOrder is { } order)
                Hud.ItemOrder = order;
        }
        int[] onButtons = Hud.ItemsOnButtons, inOrder = Hud.ItemOrder;
        if (onButtons.SequenceEqual(o.ItemsOnXLR ?? new int[onButtons.Length]) && (inOrder ?? Array.Empty<int>()).SequenceEqual(o.ItemOrder ?? Array.Empty<int>()))
            return;
        o.ItemsOnXLR = onButtons;
        o.ItemOrder = inOrder;
        SettingsStore.SaveFileOptions();
    }

    /// <summary>A state was loaded: what it holds, or what is kept when it holds none.</summary>
    public static void StateLoaded() => s_given = false;
}
