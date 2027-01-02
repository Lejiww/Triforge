using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Modding;

/// <summary>
/// The mods' own controls (<see cref="ModControl"/>) at each frame of the game: read from the player's devices, or given by
/// the replay played, a bit each (<see cref="Engine.Play.Replay.Controls"/>). Their bits follow the mods' ids then the
/// controls', so that they are the same whatever order the mods load in; past the 64th they work, but no replay keeps them.
/// </summary>
internal static class ModControls
{
    private const int Kept = 64;

    private static readonly List<ModControl> s_all = new();
    private static ModControl[] s_order = Array.Empty<ModControl>();
    private static bool[] s_waits = Array.Empty<bool>(), s_held = Array.Empty<bool>();   // held when a screen closed: not for the game until let go
    private static bool s_screenWasOpen;

    public static IReadOnlyList<ModControl> All => s_all;

    public static void Add(ModControl c)
    {
        s_all.Add(c);
        s_order = s_all.OrderBy(x => x.Mod.Id, StringComparer.Ordinal).ThenBy(x => x.Id, StringComparer.Ordinal).ToArray();
        (s_waits, s_held) = (new bool[s_order.Length], new bool[s_order.Length]);
        ExtraControls.Add(c.Binding);
    }

    /// <summary>A screen is open over the game: what is held as it closes is not for the game.</summary>
    public static void ScreenOpen() => s_screenWasOpen = true;

    /// <summary>What the player holds, before a frame of the game.</summary>
    public static ulong HeldByPlayer()
    {
        if (s_order.Length == 0)
            return 0;
        var kb = UiScreens.TakesKeyboard || Api.ModScreens.Instance.TakesKeyboard ? default : PlayerKeys.State;
        ulong bits = 0;
        for (int i = 0; i < s_order.Length; i++)
        {
            bool held = s_order[i].Binding.Held(kb);
            s_waits[i] = held && (s_waits[i] || s_screenWasOpen);
            s_held[i] = held && !s_waits[i];
            if (s_held[i] && i < Kept)
                bits |= 1ul << i;
        }
        s_screenWasOpen = false;
        return bits;
    }

    /// <summary>A frame of the game begins: each control as it is for it, and its events.</summary>
    public static void BeforeFrame()
    {
        ulong bits = Engine.Play.Replay.Controls;
        for (int i = 0; i < s_order.Length; i++)
            s_order[i].Frame(i < Kept ? (bits >> i & 1) != 0 : s_held[i]);
    }
}
