using System;
using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The mods each game file was saved with: written with the file each time the game saves it (the engine's file
/// data, "Mods": id, name, version of every running mod), and checked against the running mods on the file select.
/// A file saved with a mod that is missing now, or another version of one, shows a warning sign before it; choosing
/// it opens a window telling what differs and what it means, to play it anyway or go back.
/// </summary>
internal static class SaveMods
{
    /// <summary>A mod as a game file was saved with it.</summary>
    internal sealed record Used(string Id, string Name, string Version);

    /// <summary>What differs between the mods a game file was saved with and the running ones.</summary>
    internal sealed record Report(List<Used> Missing, List<(Used Saved, string Now)> Changed, List<Used> Added)
    {
        /// <summary>Something the player should know before playing it (a mod missing or of another version).</summary>
        public bool Warns => Missing.Count != 0 || Changed.Count != 0;
    }

    private static List<Used> Running() => ModLoader.Contexts
        .Select(c => new Used(c.Mod.Id, c.Mod.Name, c.Mod.Version?.ToString() ?? "?")).ToList();

    /// <summary>The game saves the file played: the running mods are written with it.</summary>
    internal static void Record() => ModLoader.CoreFileData.Set("Mods", Running());

    /// <summary>File 1-3 against the running mods; null when it was never saved with this record (or holds no save).</summary>
    internal static Report Check(int file)
    {
        if (!GameFile.Instance.HasSave(file))
            return null;
        var saved = ModLoader.CoreFileData.GetOf<List<Used>>(file, "Mods");
        if (saved == null)
            return null;
        var now = Running();
        var missing = saved.Where(s => !now.Any(n => string.Equals(n.Id, s.Id, StringComparison.OrdinalIgnoreCase))).ToList();
        var changed = saved.Select(s => (s, n: now.FirstOrDefault(n => string.Equals(n.Id, s.Id, StringComparison.OrdinalIgnoreCase))))
            .Where(p => p.n != null && p.n.Version != p.s.Version).Select(p => (p.s, p.n.Version)).ToList();
        var added = now.Where(n => !saved.Any(s => string.Equals(n.Id, s.Id, StringComparison.OrdinalIgnoreCase))).ToList();
        return new Report(missing, changed, added);
    }

    // ---- The file select (module 1, its main step)

    private static readonly Report[] s_reports = new Report[4];
    private static int s_forceFile, s_lastFrameChecked = -1;
    private static ModImage s_sign;

    /// <summary>FileSelect_Main is about to act on the buttons (a: its pressed buttons) with the cursor on file 1-3
    /// holding a save: the buttons to act on (0 holds the choice back while the window asks).</summary>
    internal static byte Choosing(int file, byte a)
    {
        if (s_forceFile == file)
        {
            s_forceFile = 0;
            return 0x80;   // "play anyway": the file is chosen as if pressed now
        }
        if (a == 0 || (a & 0x2c) != 0)
            return a;      // nothing pressed, or moving the cursor
        var r = Check(file);
        if (r == null || !r.Warns)
            return a;
        Presentation.Ui.UiScreens.Open(new SaveModsScreen(file, r, () => s_forceFile = file));
        return 0;
    }

    /// <summary>Each frame on the file select: the warning sign before each file saved with other mods.</summary>
    internal static void DrawSigns()
    {
        if (main_module_index != 1 || submodule_index != 5)
        {
            s_lastFrameChecked = -1;
            return;
        }
        if (s_lastFrameChecked < 0 || frame_counter % 60 == 0)   // read the files' records now and then, not each frame
        {
            for (int f = 1; f <= 3; f++)
                s_reports[f] = Check(f);
            s_lastFrameChecked = frame_counter;
        }
        s_sign ??= MakeSign();
        int[] rowY = { 0x43, 0x63, 0x83 };   // kSelectFile_Draw_Y: each file's Link
        for (int f = 1; f <= 3; f++)
            if (s_reports[f]?.Warns == true)
                GraphicsRegistry.Instance.DrawScreen(s_sign, 0, 0x34 - 11, rowY[f - 1] - 5, 3);   // a badge at the left of the file's Link, before it
    }

    /// <summary>A warning sign, 12 x 11: a yellow triangle, dark outline, a dark "!".</summary>
    internal static ModImage MakeSign()
    {
        const int W = 12, H = 11;
        const uint Yellow = 0xff28d0f8, Dark = 0xff101018;   // 0xAABBGGRR
        var px = new uint[W * H];
        for (int y = 0; y < H; y++)
        {
            // the triangle's half width at this row (apex at the top middle)
            double half = 0.6 + y * 0.55;
            for (int x = 0; x < W; x++)
            {
                double d = Math.Abs(x + 0.5 - W / 2.0);
                if (d <= half + 0.5 && y < H)
                    px[y * W + x] = d > half - 0.6 || y == H - 1 ? Dark : Yellow;
            }
        }
        for (int y = 3; y <= 6; y++) { px[y * W + 5] = Dark; px[y * W + 6] = Dark; }   // the "!"
        px[8 * W + 5] = Dark; px[8 * W + 6] = Dark;
        return new ModImage(W, H, px);
    }
}
