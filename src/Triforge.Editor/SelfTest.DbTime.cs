using System.Diagnostics;
using Avalonia.Threading;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--dbtime</c>: how long the database's pages take with the game data given (the cards' pictures of each category,
/// the texts), and whether the window stays free meanwhile (the longest wait of a small job on its thread).
/// </summary>
internal static partial class SelfTest
{
    private static void DbTime(MainWindow w, string folder, Action<string> Log)
    {
        w.TestDatabaseWindow = win =>
        {
            win.Show();
            var sw = Stopwatch.StartNew();
            long worst = 0;
            // the window's thread: a small job every 50 ms, its delay noted
            var probe = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            var last = Stopwatch.StartNew();
            probe.Tick += (_, _) => { worst = Math.Max(worst, last.ElapsedMilliseconds - 50); last.Restart(); };
            probe.Start();
            void Wait(Func<bool> done, int maxMs)
            {
                var t = Stopwatch.StartNew();
                while (!done() && t.ElapsedMilliseconds < maxMs) Pump(Task.Delay(50));
            }
            foreach (var c in new[] { "Enemies", "Bosses", "People", "Traps" })
            {
                sw.Restart(); worst = 0; last.Restart();
                win.ShowCategory(c);
                long show = sw.ElapsedMilliseconds;
                Wait(() => win.PicturesWaiting == 0, 240_000);
                Log($"dbtime: {c}: shown in {show} ms, {win.CardCount} cards, their pictures in {sw.ElapsedMilliseconds} ms ({win.PicturesMissing} without one), the window's longest wait {worst} ms");
                Snap(win, Path.Combine(folder, $"dbtime_{c.ToLowerInvariant()}.png"));
            }
            // a text typed while the cards' pictures are being made (the other categories asked again from nothing)
            win.TestForgetPictures();
            win.ShowCategory("Other sprites");
            sw.Restart(); worst = 0; last.Restart();
            win.ShowCategory("Texts");
            var typing = Stopwatch.StartNew();
            win.TestTypeText("Hello [Name]![2]A test.");
            Log($"dbtime: a text typed while {win.PicturesWaiting} pictures wait: checked in {typing.ElapsedMilliseconds} ms");
            long texts = sw.ElapsedMilliseconds;
            for (int i = 0; i < 40; i++) Pump(Task.Delay(50));
            Log($"dbtime: Texts: shown in {texts} ms, the window's longest wait {worst} ms");
            Snap(win, Path.Combine(folder, "dbtime_texts.png"));
            probe.Stop();
            win.Close();
        };
        Pump(w.EditDatabase());
        w.TestDatabaseWindow = null;
    }
}
