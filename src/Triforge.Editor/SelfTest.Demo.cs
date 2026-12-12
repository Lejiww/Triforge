using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// The devlog's demo (<c>--demo</c>, on a copy of the game data): in front of Link's House, a Moldorm made an event with
/// commands through the editor's own windows (pictures of each): touched, it offers the Pegasus Boots; "Yes" gives them
/// and turns its self switch A on, "No" answers something else; its second page (self switch A) has another word. Saved
/// beside the copy, to be played.
/// </summary>
internal static partial class SelfTest
{
    private static void Demo(MainWindow w, string folder, Action<string> Log)
    {
        void Settle() { for (int i = 0; i < 20; i++) Pump(Task.Delay(20)); }
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); w.SetEventMode(true); Settle();
        var book = w.BookModel;
        var queue = new Queue<(string Op, Action<EventWindow> Set)>(new (string, Action<EventWindow>)[]
        {
            ("choices", cw => { cw.GetVisualDescendants().OfType<TextBox>().First(t => t.Name != "CommandSearch").Text = "Want my Pegasus Boots?\nYes please!\nNo thanks"; }),
            ("text", cw => { cw.GetVisualDescendants().OfType<TextBox>().First(t => t.Name != "CommandSearch").Text = "Here you go![2]Hold A to dash.[3]Don't crash into trees!"; }),
            ("item", cw =>
            {
                var box = cw.GetVisualDescendants().OfType<ComboBox>().First();
                for (int i = 0; i < box.ItemCount; i++)
                    if ((box.Items[i]?.ToString() ?? "").Contains("Pegasus")) { box.SelectedIndex = i; break; }
            }),
            ("selfswitch", cw => { }),
            ("text", cw => { cw.GetVisualDescendants().OfType<TextBox>().First(t => t.Name != "CommandSearch").Text = "Suit yourself.[2]I'll be right here..."; }),
        });
        int n = 0;
        w.TestPickCommand = () => queue.Peek().Op;
        w.TestCommandWindow = cw => { cw.Show(); Dispatcher.UIThread.RunJobs(); var q = queue.Dequeue(); q.Set(cw); Dispatcher.UIThread.RunJobs(); Snap(cw, Path.Combine(folder, $"demo_cmd{n++}_{q.Op}.png")); cw.TestOk(); };
        w.TestEventWindow = win =>
        {
            try
            {
                win.Show();
                win.ShowTab(1); Dispatcher.UIThread.RunJobs();
                void Insert(int at)
                {
                    win.UpdateLayout();
                    win.GetVisualDescendants().OfType<ListBox>().First().SelectedIndex = at;
                    Press(win, "Insert...");
                    for (int i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
                }
                Insert(0);   // choices: 0 choices, 1 when 1, 2 when 2, 3 end
                Insert(2);   // text, in the first answer
                Insert(3);   // item
                Insert(4);   // self switch
                Insert(6);   // text, in the second answer
                var page = book.Events.Last().Pages[0].Commands;
                foreach (var c in page)
                {
                    if (c.Op == "item") c.N = new[] { (int)ReceiptId.PegasusBoots };
                    if (c.Op == "selfswitch") c.N = new[] { 0, 1 };
                }
                win.GetVisualDescendants().OfType<TextBox>().First().Text = "Moldorm";
                Dispatcher.UIThread.RunJobs();
                Press(win, "Apply");
                for (int i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
                Snap(win, Path.Combine(folder, "demo_page1.png"));
                win.ShowTab(0); Dispatcher.UIThread.RunJobs();
                Press(win, "New page");
                Dispatcher.UIThread.RunJobs();
                Snap(win, Path.Combine(folder, "demo_page2.png"));
                win.TestOk();
            }
            catch (Exception e) { Log("demo: the event window: " + e); win.Close(); }
        };
        int x = 11, y = 19;
        Pump(w.TestNewEvent(() => w.TestNewScript(x, y)));
        Settle();
        w.TestEventWindow = null; w.TestPickCommand = null; w.TestCommandWindow = null;
        var ev = book.Events.Last();
        foreach (var p in ev.Pages)
        {
            p.Sprite = (int)SpriteId.Moldorm;
            p.GameBehavior = false;
            p.Trigger = EventTrigger.Touch;
        }
        if (ev.Pages.Count > 1)
        {
            ev.Pages[1].SelfSwitch = "A";
            ev.Pages[1].Commands.Add(new EventCommand { Op = "text", T = "Nice boots, [Name]![2]Now go and save Zelda!" });
        }
        Log("demo: page 1: " + string.Join(" | ", ev.Pages[0].Commands.Select(c => EventCommands.Describe(c, book))));
        Pump(w.Open(area)); w.SetEventMode(true); Settle();
        for (int i = 0; i < 40 && !w.MapGrid.Markers.Any(m => m.Picture != null); i++) Pump(Task.Delay(30));
        Snap(w, Path.Combine(folder, "demo_map.png"));
        bool saved = w.Save();
        Log($"demo: saved {saved} in {w.DataPath}");
    }
}
