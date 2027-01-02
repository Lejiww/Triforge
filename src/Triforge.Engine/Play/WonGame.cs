using System;
using Triforge.Diagnostics;
using Triforge.Engine.Achievements;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>
/// A new game file made with what was won in the one being played: the same adventure at the same point, or the story from its
/// beginning with Link's items and hearts. New for the mods in both cases (their own data starts afresh, those that ask something
/// of a new game file ask it); its options and its achievements come along. The file played is only read.
/// </summary>
public static class WonGame
{
    private const int kSize = 0x500, kCopies = 0xf00, kUsed = 0x3e5, kRam = 0xf000;

    // Where the save file keeps what is Link's: his items, equipment and bottles; the rupees; what the pond was given; the pieces
    // of heart, the hearts, the magic; the bombs' and arrows' upgrades; the arrows; his abilities; the magic halved. (Not a
    // dungeon's: its map, its compass, its keys. Nor the story's: the pendants, the crystals.)
    private static readonly (int From, int Count)[] kLinks = { (0x340, 0x24), (0x36a, 5), (0x370, 2), (0x377, 1), (0x379, 1), (0x37b, 1) };

    /// <summary>A game file is being played now, in the player's hands.</summary>
    public static bool CanMake => SettingsStore.CurrentFile is >= 1 and <= 3 && !ZeldaRtl.ForeignGame && Ram.main_module_index is >= 0x07 and <= 0x18 and not 0x12 and not 0x14;

    /// <summary>A game is saved in that game file (1-3).</summary>
    public static bool IsUsed(int file) => BitConverter.ToUInt16(ZeldaRtl.Env.sram, (file - 1) * kSize + kUsed) == 0x55aa;

    /// <summary>Makes it in that game file (1-3, another than the one played), whatever was there.</summary>
    /// <param name="story">The same adventure at the same point; false: the story, the dungeons and the world from their beginning.</param>
    public static void Make(int file, bool story)
    {
        int from = SettingsStore.CurrentFile;
        if (!CanMake || file == from || file is < 1 or > 3)
            throw new InvalidOperationException("no new game file can be made here now");

        // the file as a save would write it now (without what the mods lend Link)
        var won = new byte[kSize];
        GameHost.Events.OnFileWriting(true);
        Array.Copy(Ram.g_ram, kRam, won, 0, kSize);
        GameHost.Events.OnFileWriting(false);

        byte[] sram = ZeldaRtl.Env.sram;
        int at = (file - 1) * kSize;
        GameHost.Events.OnFileErased(file);
        Array.Clear(sram, at, kSize);
        Array.Clear(sram, at + kCopies, kSize);
        if (story)
            Array.Copy(won, 0, sram, at, kSize);
        else
        {
            Array.Copy(won, LoadGfx.kSrmOffs_Name, sram, at + LoadGfx.kSrmOffs_Name, 12);
            SelectFile.BeginFile(sram, at);
            foreach (var (start, count) in kLinks)
                Array.Copy(won, start, sram, at + start, count);
            sram[at + 0x36d] = sram[at + 0x36c];   // (rested)
            if (!ParallelWorlds.On)
                BegunAgain.Mark(sram, at);   // (the story asks what he is given from now on, not what he has)
        }
        SelectFile.Intro_FixCksum(sram, at);
        ZeldaRtl.ZeldaWriteSram();
        NameLanguages.Copy(from - 1, file - 1);

        SettingsStore.CopyFile(from, file);
        AchievementBook.Flush();
        AchievementBook.CopyFile(from, file);
        SettingsStore.ChangeFile(file, o => (o.NotPlayed, o.KeepBetterItems) = (true, o.KeepBetterItems || !story));
        if (story)
            ExploredPlaces.CopyFile(from, file);
        else
            AchievementBook.BeginAgain(file);
        GameHost.Events.OnFileMade(file);
        GameLog.Log($"game file {file} made from game file {from}: {(story ? "the same adventure" : "the story from its beginning")}");
    }
}
