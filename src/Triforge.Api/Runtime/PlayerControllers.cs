using System.Collections.Generic;
using Triforge.Api;
using Triforge.Engine.Play;
using Triforge.Presentation.Input;

namespace Triforge.Modding;

/// <summary>
/// The controllers of players 2 to 4 that mods asked for (<see cref="PlayerController"/>), at each frame of the game: read from
/// the devices, or given by the replay played (<see cref="Replay.Others"/>).
/// </summary>
internal static class PlayerControllers
{
    private const ulong kPresses = 0xfff | OtherPads.LeftClick | OtherPads.RightClick;

    private static readonly List<PlayerController> s_all = new();
    private static readonly ulong[] s_waits = new ulong[OtherPads.Players + 1];   // held when a screen closed: not for the game until let go
    private static bool s_screenWasOpen;
    private static OtherPlayers s_last;
    private static int s_used;                                                 // the players who played as the frame began
    private static readonly ulong[] s_joining = new ulong[OtherPads.Players + 1];   // held as they joined: not for Link until let go

    public static PlayerController Add(PlayerController c)
    {
        s_all.Add(c);
        OtherPads.Wanted = Wanted;
        return c;
    }

    private static (int, int, int) Wanted()
    {
        int asked = 0, used = 0, alone = 0;
        foreach (var c in s_all)
        {
            asked |= 1 << c.Player;
            if (c.IsUsed) used |= 1 << c.Player;
            if (c.TakesTheOnlyOne) alone |= 1 << c.Player;
        }
        return (asked, used, alone);
    }

    /// <summary>A screen is open over the game: what is held as it closes is not for the game.</summary>
    public static void ScreenOpen() => s_screenWasOpen = true;

    /// <summary>What the other players hold, before a frame of the game; null: no mod asked.</summary>
    public static OtherPlayers HeldByPlayers()
    {
        if (s_all.Count == 0)
            return null;
        ulong Of(int player)
        {
            ulong word = OtherPads.Read(player), held = word & kPresses;
            s_waits[player] = s_screenWasOpen ? held : s_waits[player] & held;
            return InMirror(word & ~s_waits[player]);
        }
        var now = new OtherPlayers(Of(2), Of(3), Of(4));
        s_screenWasOpen = false;
        return s_last = now == s_last ? s_last : now;   // (the same one kept while nothing changes: a recording holds every frame's)
    }

    /// <summary>
    /// The same, for the places nobody of the game has: one person plays, the others in it are the computer's (<paramref name="played"/>: their words), and the
    /// second controller is still a mod's.
    /// </summary>
    public static OtherPlayers Beside(OtherPlayers played)
    {
        if (HeldByPlayers() is not { } held)
            return played;
        ulong Of(int player) => played[player] != 0 ? played[player] : held[player];
        var now = new OtherPlayers(Of(2), Of(3), Of(4));
        return s_both = now == s_both ? s_both : now;
    }
    private static OtherPlayers s_both;

    // Left is right where the world is mirrored: the direction pad, and what the two sticks say across.
    private static ulong InMirror(ulong word)
    {
        const int kLeftStick = 16, kRightStick = 32;
        if (!ZeldaGame.MirrorWorld.World)
            return word;
        ulong Turned(int at) => (ulong)(byte)-(sbyte)(byte)(word >> at) << at;
        const ulong kSticks = 0xfful << kLeftStick | 0xfful << kRightStick;
        return word & ~(kSticks | 0xfff) | (uint)ZeldaGame.MirrorWorld.Buttons((int)(word & 0xfff)) | Turned(kLeftStick) | Turned(kRightStick);
    }

    // A player's word, when it is for the mods: not one of several who play on this computer, each with a Link of the game.
    private static ulong OfMods(int player) => Replay.Others?[player] is { } word && (word & LocalPlayers.Plays) == 0 ? word : 0;

    /// <summary>A frame of the game begins: each as it is for it, and its events.</summary>
    public static void BeforeFrame()
    {
        foreach (var c in s_all)
            c.Frame(OfMods(c.Player));
        s_used = Wanted().Item2;
    }

    /// <summary>
    /// The frame's buttons without those of a player who has just joined (<see cref="PlayerController.IsUsed"/>): the Start they
    /// joined with was Link's too as it was read, and would open his menu.
    /// </summary>
    public static int WithoutJoining(int inputs)
    {
        foreach (var c in s_all)
        {
            ulong held = OfMods(c.Player);
            if (c.IsUsed && (s_used >> c.Player & 1) == 0)
                s_joining[c.Player] = held & 0xfff;
            inputs &= ~(int)(s_joining[c.Player] &= held);
        }
        return inputs;
    }
}
