using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: a game file whose story began again with what Link had (Engine.Play.WonGame). The original game tells its story's step by
/// what Link owns: the Master Sword ends Zelda's escape, the flippers send King Zora away. In such a file it asks instead what Link
/// was given since (<see cref="GearStory"/>). Kept in the game file, in bytes the original game leaves at 0; any other file is unchanged.
/// </summary>
public static class BegunAgain
{
    // 7E:F4E0: the mark, then a bit for each item received (0x00-0x4F)
    private const int kMark = 0x4e0, kGiven = kMark + 1, kGivenBytes = 10, kRam = 0xf000;

    /// <summary>The game file played is one.</summary>
    public static bool On => g_ram[kRam + kMark] == 1;

    /// <summary>Marks a game file as one, nothing given yet.</summary>
    public static void Mark(byte[] sram, int at)
    {
        System.Array.Clear(sram, at + kGiven, kGivenBytes);
        sram[at + kMark] = 1;
    }

    /// <summary>Link receives an item.</summary>
    internal static void Received(byte item)
    {
        if (On && item < kGivenBytes * 8)
            g_ram[kRam + kGiven + (item >> 3)] |= (byte)(1 << (item & 7));
    }

    /// <summary>The story knows that Link has that item: he was given it since it began. Any other file: always.</summary>
    internal static bool Knows(byte item) => !On || (g_ram[kRam + kGiven + (item >> 3)] & 1 << (item & 7)) != 0;
}
