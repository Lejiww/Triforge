using Triforge.ZeldaGame;

namespace Triforge.Engine.Achievements;

/// <summary>
/// Where Link is, in the words a player knows the world by: the dungeon he is in, else the region of the world the
/// area belongs to (the launcher shows it on each game file). In a house or a cave that is no dungeon: null (the
/// place he went in from stays).
/// </summary>
public static class GamePlaces
{
    private static readonly string[] kDungeons =
    {
        "Hyrule Castle", "Hyrule Castle", "Eastern Palace", "Desert Palace", "Agahnim's Tower", "Swamp Palace",
        "Palace of Darkness", "Misery Mire", "Skull Woods", "Ice Palace", "Tower of Hera", "Thieves' Town", "Turtle Rock",
        "Ganon's Tower",
    };

    private static readonly string[] kRegions =
    {
        "Lost Woods", "Death Mountain", "Kakariko Village", "Sanctuary", "Zora's River", "Hyrule Castle", "Eastern Palace",
        "Link's House", "Desert of Mystery", "Great Swamp", "Lake Hylia", "Haunted Grove",
        "Skull Woods", "Dark Death Mountain", "Village of Outcasts", "Dark Chapel", "Pyramid of Power", "Palace of Darkness",
        "Bomb Shop", "Misery Mire", "Swamp Palace", "Ice Palace", "Turtle Rock", "Dark Woods",
    };

    // the region of each area (8 x 8 a world, row by row: the Light World's, then the Dark World's), by kRegions index
    private const string kAreas =
        "00011111" + "00111114" + "02233444" + "22255566" + "22255566" + "22B77766" + "88B99AAA" + "88899AAA" +
        "CCCDDDDM" + "CCDDDDDD" + "CEEFFFFF" + "EENGGGHH" + "EEEGGGHH" + "EENIIIHH" + "JJNKKLLL" + "JJJKKLLL";

    /// <summary>Where Link is now, or null in a house or a cave of no dungeon (and before a game file plays).</summary>
    public static string Current()
    {
        if (Ram.player_is_indoors != 0)
        {
            int d = Ram.cur_palace_index_x2 & 0xff;
            return d != 0xff && d / 2 < kDungeons.Length ? kDungeons[d / 2] : null;
        }
        int a = Ram.overworld_screen_index;
        if (a >= 0x80)
            return a == 0x80 ? "Lost Woods" : a < 0x8b ? "Zora's River" : null;
        int k = Digit(kAreas[a & 0x7f]);
        return k >= 0 && k < kRegions.Length ? kRegions[k] : null;
    }

    private static int Digit(char c) => c <= '9' ? c - '0' : c - 'A' + 10;
}
