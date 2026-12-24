using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

// The world map's marks a mod gives (IWorldRules.MapMarks), drawn as the game draws its own.
public static partial class Messaging
{
    private static readonly byte[] kCrystalNumbers = { 0x7f, 0x79, 0x6c, 0x6d, 0x6e, 0x6f, 0x7c };   // (kOverworldMapData's, 1 to 7)
    private static int s_hostNumber;   // the number that blinks with the mark being drawn, 0: the game's

    private const int kFirstHostMark = 14;   // the sprite of the first one, the others before it (0 is Link's, 15 the gate's)

    private static bool WorldMap_HostMarks()
    {
        if (GameHost.World.MapMarks(is_in_dark_world != 0) is not { } marks)
            return false;
        for (int i = 0; i < marks.Count && i <= kFirstHostMark - 8; i++)
        {
            if (marks[i][0] < 0)
                continue;
            s_hostNumber = marks[i][3];
            WorldMap_HandleCrystalSpriteCore(0, new[] { (ushort)marks[i][0] }, new[] { (ushort)marks[i][1] }, new[] { (ushort)marks[i][2] }, kFirstHostMark - i);
        }
        s_hostNumber = 0;
        return true;
    }
}
