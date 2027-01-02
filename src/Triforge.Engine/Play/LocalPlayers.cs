using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>
/// Several players on this computer: who plays, as each frame of the game says it (<see cref="Replay.Others"/>, so that a replay has
/// them too), given to the game's other Links (<see cref="Partners"/>).
/// </summary>
public static class LocalPlayers
{
    /// <summary>In a player's word: they play, a Link of their own; the players may hurt each other; they are all in one picture.</summary>
    public const ulong Plays = 1ul << 15, Strikes = 1ul << 16, OneScreen = 1ul << 17;

    /// <summary>In a player's word too, on several devices: they are elsewhere, in a game of their own; the first player is (he has no word).</summary>
    public const ulong Elsewhere = 1ul << 18, FirstElsewhere = 1ul << 19;

    /// <summary>In a player's word, on several devices: they play on the first player's device, and go wherever one of the two goes (one device plays one place).</summary>
    public const ulong WithFirst = 1ul << 20;

    /// <summary>In a player's word: the computer plays them (<see cref="ComputerPlayers"/>), and the two bits after it say which one.</summary>
    public const ulong Computer = 1ul << 21;
    public const int ComputerAt = 22;

    /// <summary>The game is played with other devices of the network, or is another's: it goes back to no moment, and no speed but its own.</summary>
    public static bool OnNetwork { get; set; }

    /// <summary>This device plays in another's game: every frame is given (nothing of it is saved here, nobody answers a screen that it opens).</summary>
    public static bool Follows { get; set; }

    /// <summary>It does, but its player is elsewhere than the first one: this device plays that place, for itself and for whoever is there too.</summary>
    public static bool Apart { get; set; }

    /// <summary>The test tools' players, in place of the controllers'; null: nobody's.</summary>
    public static System.Func<OtherPlayers> Scripted;

    /// <summary>Before a frame of the game. A player whose word says nothing any more has left, those after them are one place lower at the next frame.</summary>
    public static void Give(OtherPlayers others)
    {
        s_others = others;
        if (OnNetwork)
            Worlds.Away = AwayIn(others);
        Worlds.Together = Playing().Where(p => p != 0 && (others[p + 1] & WithFirst) != 0).Aggregate(0, (bits, p) => bits | 1 << p | 1);
        if (Worlds.Several)
            return;   // (each place's Links are given theirs there)
        int[] here = Playing().Where(p => !Worlds.IsAway(p)).ToArray(), before = s_here.Length == Partners.Count ? s_here : null;
        s_here = here;
        int wanted = System.Math.Max(1, here.Length);
        if (wanted == 1 && !Partners.On)
            return;
        if (Partners.StartsAgain)
        {
            Partners.AfterFileState();
            Hold(others, here);   // (any of them says where to start)
            return;
        }
        if (!Partners.FilePlayed)
        {
            Partners.Alone();   // (the title, the game files: each comes in when a file is played)
            return;
        }
        for (int l = Partners.Count - 1; l > 0 && Partners.Count > wanted; l--)
            if (before == null ? l >= wanted : !here.Contains(before[l]))
                Partners.Leave(l);
        while (Partners.Count < wanted && Partners.CanCome)
            Partners.Play(Partners.Count + 1, SlotOf(here[Partners.Count]));
        Hold(others, here);
    }

    private static OtherPlayers s_others;
    private static int[] s_here = System.Array.Empty<int>();   // the players whose Links the game has, in their order

    private static int AwayIn(OtherPlayers others)
    {
        int away = 0;
        for (int p = 2; p <= Partners.Most; p++)
            if (Is(others, p))
                away |= ((others[p] & Elsewhere) != 0 ? 1 << p - 1 : 0) | ((others[p] & FirstElsewhere) != 0 ? 1 : 0);
        return away;
    }

    /// <summary>What each player holds in this frame, given that of the first one who is here.</summary>
    internal static ushort[] HeldBy(int first)
    {
        var held = new ushort[Partners.Most];
        for (int p = 2; p <= Partners.Most; p++)
            if (Is(s_others, p))
                held[p - 1] = (ushort)(s_others[p] & FourthItem.All);
        held[Playing().FirstOrDefault(p => !Worlds.IsAway(p))] = (ushort)first;
        return held;
    }

    private static void Hold(OtherPlayers others, int[] here)
    {
        for (int link = 1; link < here.Length && link < Partners.Count; link++)
            if (others[here[link] + 1] is var word)
            {
                Partners.Hold(link, (int)(word & FourthItem.All), SlotOf(here[link]));
                (Partners.HurtEachOther, Partners.OneScreen) = ((word & Strikes) != 0, (word & OneScreen) != 0);
            }
    }

    /// <summary>Which of the computer's players that one is (0: the first player), by this frame's word; -1: a person.</summary>
    public static int SlotOf(int player) => player > 0 && Is(s_others, player + 1) && s_others[player + 1] is var word && (word & Computer) != 0 ? (int)(word >> ComputerAt & 3) : -1;

    /// <summary>The one the computer plays at that place among all the players; null: a person, or nobody.</summary>
    public static ComputerPlayers.One ComputerOf(int player) => ComputerPlayers.InSlot(SlotOf(player));

    /// <summary>How many people play, wherever they are.</summary>
    public static int Persons => Playing().Count(p => SlotOf(p) < 0);

    private static bool Is(OtherPlayers others, int player) => others != null && (others[player] & Plays) != 0;

    /// <summary>The players there are (0: the first), wherever they are.</summary>
    internal static System.Collections.Generic.IEnumerable<int> Playing()
    {
        yield return 0;
        for (int p = 2; p <= Partners.Most; p++)
            if (Is(s_others, p))
                yield return p - 1;
    }
}
