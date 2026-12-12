using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A door several mods use (one leads it elsewhere, Game.World.Entrances.RedirectDoor; others take Link away through it,
/// Game.Events.World.EntranceEntering's WarpTo): Link goes in through it, and once its iris has closed, the screen black, an
/// HD menu asks where to go: each mod's place (its label, else the mod's name). Backing out takes the first one.
/// A door one mod alone uses works as it always did.
/// </summary>
internal static class DoorChoices
{
    private sealed record Choice(string Label, ModWorld World, int Exit, Facing? Facing, bool ThroughDoor);

    private static List<Choice> s_pending;

    /// <summary>Several mods use the door Link is at: true, and when he goes in, the choice waits for the iris.</summary>
    public static bool Shared(EntranceArgs a, (Mod Mod, string Label)? redirect, bool entering)
    {
        var mods = a.Warps.Select(w => w.Mod).ToList();
        if (redirect is { } r)
            mods.Add(r.Mod);
        if (mods.Distinct().Count() < 2)
            return false;
        if (!entering)
            return true;   // (a door pushed: it opens)
        var choices = new List<Choice>();
        if (redirect is { } rd)
            choices.Add(new Choice(rd.Label ?? rd.Mod?.Name ?? "Inside", null, -1, null, true));
        foreach (var w in a.Warps)
            choices.Add(new Choice(w.Label ?? w.Mod?.Name ?? "Elsewhere", w.World, w.Exit, w.Facing, false));
        s_pending = choices;
        ModHost.Doors.IrisClosed ??= IrisClosed;
        return true;
    }

    // the door's iris closed: the menu over the black screen (the game paused under it)
    private static void IrisClosed()
    {
        var choices = s_pending;
        s_pending = null;
        if (choices == null || saved_module_for_menu != 6)
            return;
        Choice taken = null;
        var menu = new ModMenu("Where to?", "Several places share this door");
        foreach (var c in choices)
            menu.Button(c.Label, () =>
            {
                taken = c;
                Presentation.Ui.UiScreens.Top?.Close();
            });
        menu.OnClose = () => Go(taken ?? choices[0]);
        Presentation.Ui.UiScreens.Open(new ModMenuScreen(menu, null));
    }

    private static void Go(Choice c)
    {
        if (!c.ThroughDoor)
            ModWorldRegistry.Instance.WarpNow(c.World, c.Exit, c.Facing);   // (else the door's room loads, module 6)
    }
}
