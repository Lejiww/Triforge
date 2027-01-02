using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (several players in one file): one of them steps into a hole with a room below. The game takes everybody along; a mod may say that he alone is gone for
/// a while (<see cref="IPlayerHost.FallsBelow"/>): out of sight where he fell, nothing touches him, then he stands beside the others.
/// </summary>
public static partial class Partners
{
    private struct Fall
    {
        public bool IsBelow;   // he is gone, and comes back
        public int Hearts;     // with so many, in eighths
    }
    private static readonly Fall[] s_falls = new Fall[Most];
    private static int s_fallsOn = -1;   // that one falls on after all, at the next frame, and everybody with him

    /// <summary>That Link fell in a hole by himself: he is gone for a while.</summary>
    public static bool IsBelow(int player) => s_falls[player].IsBelow;

    /// <summary>
    /// The Link of this turn is about to fall into the room below, the picture of his fall is over. True: he alone is gone, the others play on. False: as the
    /// game has it, everybody goes with him (nobody else stands, or no mod says otherwise).
    /// </summary>
    internal static bool FallsAlone()
    {
        if (!On || main_module_index != 7 || submodule_index != 0 || !AnyStands(but: Here) || Dungeon.Dungeon_IsPitThatHurtsPlayer())
            return false;
        int room = Get_dung_hdr_travel_destinations(0) | (RoomStore.CurTravelHi[0] >= 0 ? RoomStore.CurTravelHi[0] : dungeon_room_index >> 8) << 8, hearts = Health(Here);
        int frames = GameHost.Player.FallsBelow(Here, room, ref hearts);
        if (frames <= 0)
            return false;
        Player.Link_CancelDash();
        Player.Link_ResetProperties_C();
        Player.Link_ResetStateAfterDamagingPit();
        s_down[Here] = Math.Min(frames, kNever - 1);
        s_falls[Here] = new Fall { IsBelow = true, Hearts = Math.Max(hearts, 1) };
        StaysBelow();
        return true;
    }

    // A frame of one who is gone. His hearts stay what they were: they are still shown.
    private static void StaysBelow()
    {
        int hearts = link_health_current, fills = link_hearts_filler;
        Hide();
        (link_health_current, link_hearts_filler) = ((byte)hearts, (byte)fills);
    }

    /// <summary>One who is gone by himself goes on into the room below after all, and takes everybody along. False: he is not, or the game does something else now.</summary>
    public static bool FallOn(int player)
    {
        if (player < 0 || player >= s_count || !IsBelow(player) || main_module_index != 7 || submodule_index != 0)
            return false;
        s_fallsOn = player;
        return true;
    }

    // A frame begins: the one who falls on leads the way, from the hole he fell in.
    private static void GoOnFalling()
    {
        if (s_fallsOn is var player && player < 0)
            return;
        s_fallsOn = -1;
        if (!On || player >= s_count || !IsBelow(player) || main_module_index != 7 || submodule_index != 0)
            return;
        Turn(player);
        int hearts = GameHost.Player.GetsUp(player, false, s_falls[player].Hearts);
        (s_down[player], s_falls[player]) = (0, default);
        SetHearts(Math.Max(hearts, 1));
        TakeCamera();
        Player.FallsThrough();
        Hud.Hud_Rebuild();
    }
}
