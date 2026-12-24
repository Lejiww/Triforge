using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// What the mods put in Link's bottles (Bottle.Hold). In play the bottle holds <see cref="BottleContent.Held"/>, which the
/// game takes for a full bottle; the game's own save keeps it empty, so a file played without the mod is as the game
/// makes it. What each holds is in the engine's part of the game file.
/// </summary>
internal sealed class BottleHolds
{
    internal static readonly BottleHolds Instance = new();

    private BottleHolds() { }

    private const byte kEmpty = (byte)BottleContent.Empty, kHeld = (byte)BottleContent.Held;
    private const int kBottles = 0xF35C;

    private sealed class Hold { public string Mod { get; set; } public string What { get; set; } public string Name { get; set; } }

    private Hold[] s_held = new Hold[4];

    internal bool Put(int i, ModContext mod, string what, string name)
    {
        if ((uint)i >= 4 || g_ram[kBottles + i] != kEmpty) return false;
        s_held[i] = new Hold { Mod = mod.Mod.Id, What = what, Name = name };
        g_ram[kBottles + i] = kHeld;
        return true;
    }

    // (the mod may have emptied the bottle since: its content changed)
    private Hold At(int i) => (uint)i < 4 && g_ram[kBottles + i] == kHeld ? s_held[i] : null;

    internal string Of(int i, ModContext mod) => At(i) is { } h && h.Mod == mod.Mod.Id ? h.What : null;

    internal string NameOf(int i) => At(i)?.Name ?? "";

    internal bool Use(int i)
    {
        if (At(i) is not { } h) return false;
        var a = new BottleUsingArgs(ItemRegistry.Instance.Bottles[i], h.Mod, h.What);
        EventHub.Instance.Player.BottleUsing.Raise(a);
        return a.Used;
    }

    /// <summary>A game file starts, or a state was put back (its bottles in memory already): what they hold.</summary>
    internal void FromFileData()
    {
        s_held = ModLoader.CoreFileData.Get<Hold[]>("Bottles", null) is { Length: 4 } kept ? kept : new Hold[4];
        for (int i = 0; i < 4; i++)
        {
            byte now = g_ram[kBottles + i];
            bool known = s_held[i] is { } h && ModLoader.Contexts.Any(c => c.Mod.Id == h.Mod);
            if (!known || now != kEmpty && now != kHeld) s_held[i] = null;
            if (s_held[i] != null) g_ram[kBottles + i] = kHeld;
            else if (now == kHeld) g_ram[kBottles + i] = kEmpty;
        }
    }

    internal void ToFileData()
    {
        if (!Enumerable.Range(0, 4).Any(i => At(i) != null)) { ModLoader.CoreFileData.Remove("Bottles"); return; }
        ModLoader.CoreFileData.Set("Bottles", Enumerable.Range(0, 4).Select(At).ToArray());
    }

    // the game writes the file played: these bottles empty in it, back right after
    private bool[] s_out;

    internal void Writing(bool before)
    {
        if (before)
        {
            s_out = Enumerable.Range(0, 4).Select(i => At(i) != null).ToArray();
            for (int i = 0; i < 4; i++) if (s_out[i]) g_ram[kBottles + i] = kEmpty;
        }
        else if (s_out != null)
        {
            for (int i = 0; i < 4; i++) if (s_out[i]) g_ram[kBottles + i] = kHeld;
            s_out = null;
        }
    }
}
