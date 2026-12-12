using System;
using System.Diagnostics;
using Triforge.Engine.Achievements;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The time played on each game file, in HD under its name on the game's file select (module 0x01). A game file begun
/// before its time was counted shows the time since, with a "+".
/// </summary>
internal static class FileSelectTimes
{
    private static readonly string[] s_text = new string[4];
    private static readonly Stopwatch s_read = new();
    private static bool s_installed;

    /// <summary>At start: drawn over the game's picture.</summary>
    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        UiScreens.AddHud(Draw);
    }

    private static void Draw(UiPainter p)
    {
        if (Ram.main_module_index != 0x01 || p.GameView.Width <= 0)
        {
            s_read.Reset();
            return;
        }
        if (!s_read.IsRunning || s_read.ElapsedMilliseconds > 1000)
        {
            // the files read again each second (one copied or erased meanwhile)
            for (int f = 1; f <= 3; f++)
            {
                var (frames, fromStart) = AchievementBook.PlayTimeOf(f);
                s_text[f] = frames > 0 ? AchievementBook.FormatTime(frames) + (fromStart ? "" : "+") : null;
            }
            s_read.Restart();
        }
        for (int f = 1; f <= 3; f++)
        {
            if (s_text[f] == null)
                continue;
            // under the name: the game draws file f's row at y 72 + 32 (f - 1), its name from x 75
            var at = p.GamePoint(76, 86 + 32 * (f - 1));
            p.Text(s_text[f], at.X, at.Y, UiTheme.Dim, UiTextSize.Small);
        }
    }
}
