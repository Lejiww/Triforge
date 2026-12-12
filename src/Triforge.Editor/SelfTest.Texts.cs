using Avalonia.Threading;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// The texts' test (<c>--texts</c>, on a copy of the game data): every message written again (encoded from its
/// text), one changed through the texts window (a search, the text typed, a wrong command refused), saved;
/// <c>--dumptexts</c> writes every message as the editor reads them (texts.txt) - run on the saved file, compared with
/// the first run's texts_before.txt: the same texts but the one changed.
/// </summary>
internal static partial class SelfTest
{
    private static void Texts(MainWindow w, string folder, Action<string> Log)
    {
        var t = w.TextsModel;
        File.WriteAllLines(Path.Combine(folder, "texts_before.txt"), Enumerable.Range(0, t.Count).Select(i => $"{i:X3} {t.Get(i)}"));
        Log($"texts: {t.Count} messages read; message 0x20: {t.Short(0x20)}");
        var win = new TextsWindow(t, 0x20, w.UsedBy);
        win.Show();
        Dispatcher.UIThread.RunJobs();
        win.TestSearch("Hyrule");
        Dispatcher.UIThread.RunJobs();
        Log($"texts: search \"Hyrule\": {win.TestShownCount} messages");
        win.TestSearch("");
        win.Show(0x20);
        win.TestEdit("Hello [Name]![2]A [Color 02]test[Color 07] of the[3]editor's texts.");
        for (int i = 0; i < 20; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(20)); }
        Snap(win, Path.Combine(folder, "texts_window.png"));
        win.TestEdit("A [Nope] command");
        Dispatcher.UIThread.RunJobs();
        Log($"texts: a wrong command: \"{win.TestError}\"");
        win.TestEdit("Hello [Name]![2]A [Color 02]test[Color 07] of the[3]editor's texts.");
        Dispatcher.UIThread.RunJobs();
        win.TestOk();
        Log($"texts: changed: {t.Changed}; 0x20 now: {t.Get(0x20)}");
        t.TestRewriteAll();
        bool saved = w.Save();
        Log($"texts: every message written again and saved: {saved}; open the saved file with --dumptexts to compare");
    }

    private static void DumpTexts(MainWindow w, string folder, Action<string> Log)
    {
        var t = w.TextsModel;
        File.WriteAllLines(Path.Combine(folder, "texts.txt"), Enumerable.Range(0, t.Count).Select(i => $"{i:X3} {t.Get(i)}"));
        Log($"texts: {t.Count} messages written to texts.txt");
    }
}
