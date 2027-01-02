using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (several players in one file): the Links the computer plays (a mod's, Game.Players.AddComputer). Each is a Link as any other: he walks, fights, falls and
/// is hurt by the game's own code, and holds what his player's word says. But nobody looks at a screen for him: he has no view, the
/// HUD is never his, the common picture neither goes back for him nor stops him, he opens no menu, and nobody waits for what he answers. One person with them
/// has the game's own picture, as if he were alone.
/// </summary>
public static partial class Partners
{
    private static readonly byte[] s_computer = new byte[Most];   // 0: a person's; else which of the computer's players, from 1
    private static readonly byte[] s_disguise = new byte[Most];   // a color worn for a while, from 1; 0: the player's own

    /// <summary>The computer plays that Link.</summary>
    public static bool IsComputer(int player) => s_computer[player] != 0;

    /// <summary>Which Link of this game the computer's player of that slot has; -1: none.</summary>
    public static int LinkOfComputer(int slot)
    {
        for (int i = 1; i < s_count; i++)
            if (s_computer[i] == slot + 1)
                return i;
        return -1;
    }

    /// <summary>That Link is the computer's from now on (its player of that slot), or a person's (-1).</summary>
    internal static void Mark(int player, int slot) => s_computer[player] = (byte)(slot + 1);

    /// <summary>How many of the Links here are people's.</summary>
    public static int Persons
    {
        get
        {
            int n = 0;
            for (int i = 0; i < s_count; i++)
                n += IsComputer(i) ? 0 : 1;
            return n;
        }
    }

    // The first person, when somebody stands for them on the screen: one who stands, else one who is down.
    private static int FirstPerson
    {
        get
        {
            int first = -1;
            for (int i = 0; i < s_count; i++)
                if (!IsComputer(i) && (first < 0 || IsDown(first) && !IsDown(i)))
                    first = i;
            return Math.Max(first, 0);
        }
    }

    private static bool PersonStands
    {
        get
        {
            for (int i = 0; i < s_count; i++)
                if (!IsComputer(i) && !IsDown(i))
                    return true;
            return false;
        }
    }

    // The common picture is for those: the people, or the computer's players once no person stands any more.
    private static bool IsShown(int player) => !IsComputer(player) || !PersonStands;
    private static bool Counts(int player) => !IsDown(player) && IsShown(player);

    // One person among the computer's players who sees another place than the game's camera does: they watch somebody, or look around.
    private static bool SeesElsewhere => Persons == 1 && Apart && FirstPerson is var person && (person != Here || IsSpectator(person));

    /// <summary>Whose hearts, magic and item the HUD shows: the one looked at, the first player in a common picture, and never the computer's while a person plays.</summary>
    internal static int OfHud => Viewing >= 0 ? Watched(Viewing) : Together ? 0 : IsComputer(Here) ? Watched(FirstPerson) : Here;

    /// <summary>The others' lamps light the picture too: all are in it, or the computer's players are around the one person there is.</summary>
    public static bool LampsOfAll => EachPlays && (ShowsAll || SharesPicture || Viewing < 0 && Persons == 1 && !Split);

    // What the computer's player may hold: no menu, no options, and no map (X, where no item of his is on it).
    private static int OfComputer(int player, int buttons)
    {
        const int kMenus = 1 << 2 | 1 << 3;   // (Select, Start)
        if (IsSpectator(player))
            return 0;   // (nobody looks around for him)
        buttons &= ~(kMenus | FourthItem.XIsTheMap);
        return Of(player, 0x656) != 0 ? buttons : buttons & ~kX;
    }

    // ---- A color for a while ----

    /// <summary>The color that Link wears in place of his player's own; -1: none.</summary>
    public static int Disguise(int player) => s_disguise[player] - 1;

    /// <summary>That Link in another color from now on, whoever plays him; -1: his player's own again.</summary>
    public static void Disguise(int player, int color) => s_disguise[player] = (byte)(color + 1);

    /// <summary>The title, or another game: nobody is disguised, and nobody is the computer's.</summary>
    public static void ForgetGuests()
    {
        Array.Clear(s_disguise);
        Array.Clear(s_computer);
        Array.Clear(s_falls);
        s_fallsOn = -1;
        ForgetViewZooms();
    }
}
