namespace Triforge.ZeldaGame;

/// <summary>
/// Port (presentation): which of the game's objects wrote each of the 128 OAM entries this frame, so that the pictures
/// drawn between two frames (motion smoothing) move each piece with its own object - a Beamos' eye behind its head
/// is nearer a soldier walking by than its own sprite's middle, Link's head nearer a soldier standing over him. Kept apart from the RAM, filled only while
/// <see cref="Track"/> is on: the game runs the same.
/// </summary>
public static class OamOwners
{
    /// <summary>Set by the presentation while it needs the owners.</summary>
    public static bool Track;

    /// <summary>Set by the mods' layer once a mod asked for an object's picture (Link's, for another player's screen).</summary>
    public static bool ModsTrack;

    private static bool Tracking => Track || ModsTrack;

    /// <summary>For each entry: its object + 1 (the objects numbered as motion smoothing's: 0 Link, 1-16 the sprites'
    /// slots, 17-26 the ancillas', 27 the follower), 0 when not known (the HUD, garnishes, a mod's slot...).</summary>
    public static readonly byte[] Of = new byte[128];

    /// <summary>Counts the frames whose objects were run (the owners of an older frame are not this one's).</summary>
    public static int Stamp;

    private static readonly byte[] s_before = new byte[0x200];

    /// <summary>The follower's number among the objects (the one walking behind Link: Zelda, the old man...).</summary>
    public const int Follower = 27;

    /// <summary>Where the follower was drawn this frame (its x, y as the game drew it), when it was.</summary>
    public static int FollowerX, FollowerY;
    public static bool FollowerDrawn;

    // The follower drawn at that place this frame.
    internal static void FollowerAt(int x, int y)
    {
        if (!Tracking)
            return;
        FollowerX = x;
        FollowerY = y;
        FollowerDrawn = true;
    }

    // The frame's objects about to run: no owner yet.
    internal static void Clear()
    {
        if (!Tracking)
            return;
        System.Array.Clear(Of);
        FollowerDrawn = false;
        Stamp++;
    }

    // An object about to run (its drawing writes the OAM)...
    internal static void Begin()
    {
        if (Tracking)
            System.Array.Copy(Ram.g_ram, 0x800, s_before, 0, 0x200);
    }

    // ...and run: each entry it wrote is its.
    internal static void End(int obj)
    {
        if (!Tracking)
            return;
        for (int e = 0, o = 0; e < 128; e++, o += 4)
            if (Ram.g_ram[0x800 + o] != s_before[o] || Ram.g_ram[0x801 + o] != s_before[o + 1]
                || Ram.g_ram[0x802 + o] != s_before[o + 2] || Ram.g_ram[0x803 + o] != s_before[o + 3])
                Of[e] = (byte)(obj + 1);
    }
}
