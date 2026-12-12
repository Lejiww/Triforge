using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// The dev update's tour of the editor (<c>--film &lt;folder&gt; --assets &lt;data&gt; --tour</c>): the same hand as the demo,
/// on a game data already holding the demo's Moldorm (Link's House, cell 11,19): the map, the three tabs, Place's families,
/// the tools, the Story switch, the Moldorm's event window (its two pages), the database (F9) and the Pixel Studio.
/// Nothing saved.
/// </summary>
internal static partial class SelfTest
{
    private static void FilmTour(MainWindow w, Hand h, Action<string> Log)
    {
        Control Tip(Visual root, string start) => h.Find<Control>(root, c => ToolTip.GetTip(c) is string s && s.StartsWith(start));
        h.Mark("tour");
        h.Shot(); h.Hold(2.0);
        // the map: almost the whole window
        h.MapHover(w, 6, 8); h.Hold(0.8);
        h.MapHover(w, 20, 10); h.Hold(0.8);
        h.MapHover(w, 12, 22); h.Hold(0.6);
        // one column, three tabs
        h.Mark("tabs");
        h.Move(Tip(w, "Put things")); h.Hold(1.0);
        h.Move(Tip(w, "Change what is on the map")); h.Hold(0.9);
        h.Move(Tip(w, "The map itself")); h.Hold(0.9);
        // Place: everything that can be put, in pictures
        h.Click(Tip(w, "Put things"), "place", 1.0);
        var anyFamily = h.Find<TextBlock>(w, t => t.Text == "Story events");
        var sv = anyFamily.FindAncestorOfType<ScrollViewer>();
        h.ScrollSmooth(sv, sv.Extent.Height * 0.35); h.Hold(1.6);
        h.ScrollSmooth(sv, sv.Extent.Height); h.Hold(1.8);
        h.ScrollSmooth(sv, 0); h.Hold(1.2);
        // Edit: what is chosen (the Moldorm, chosen with the arrow)
        h.Mark("edit");
        h.Click(Tip(w, "Choose & move"), "select tool", 0.6);
        h.MapCell(w, 11, 19, "moldorm chosen", 0.6);
        h.Click(Tip(w, "Change what is on the map"), "edit tab", 2.2);
        // Map: the map's properties
        h.Click(Tip(w, "The map itself"), "map tab", 2.4);
        // the tools
        h.Mark("tools");
        h.Move(Tip(w, "Choose & move")); h.Hold(1.6);
        h.Move(Tip(w, "Pencil")); h.Hold(1.4);
        h.Move(Tip(w, "Rectangle")); h.Hold(1.4);
        h.Move(Tip(w, "Fill (F)")); h.Hold(1.6);
        // the Story switch: the overworld at three moments
        h.Mark("story");
        h.Click(Tip(w, "The map in the middle of the story"), "story middle", 2.6);
        h.Click(Tip(w, "The map at the story's end"), "story end", 2.6);
        h.Click(Tip(w, "The map at the story's beginning"), "story start", 2.0);
        // the event's window: its pages, conditions and commands
        h.Mark("event");
        h.Click(Tip(w, "Change what is on the map"), "edit tab 2", 0.8);
        h.MapCell(w, 11, 19, "moldorm again", 0.6);
        h.Shot(0.6);
        var open = h.Find<Control>(w, c => ToolTip.GetTip(c) is string s && s.StartsWith("Every setting, in its window"), false);
        if (open != null) h.Click(open, "event window", 0.4);
        else
        {
            // (the story's moment changed, the choice gone: the window opened as a double click on the Moldorm does)
            Log("event window: by the Moldorm itself");
            h.MapHover(w, 11, 19);
            _ = w.EditEvent(w.OpenEvents.First(e => e.Source is ScriptRef));
        }
        var ev = h.Dialog<EventWindow>();
        h.Shot(3.4);
        h.Click(h.Find<ToggleButton>(ev, t => Txt(t).Trim() == "2"), "page 2", 3.0);
        h.Click(h.Find<ToggleButton>(ev, t => Txt(t).Trim() == "1"), "page 1", 2.4);
        h.Click(h.Find<Button>(ev, b => Txt(b) == "Cancel"), "event closed", 0.8);
        // the database (F9)
        h.Mark("database");
        h.KeyTap(w, Avalonia.Input.Key.F9, PhysicalKey.F9, "F9", "f9");
        var db = h.Dialog<DatabaseWindow>();
        db.Width = w.ClientSize.Width; db.Height = w.ClientSize.Height;   // (the film's frame: the window as big as the editor's)
        h.Settle(400);
        h.Shot(2.4);
        foreach (var c in new[] { "Items", "Shops", "Drops", "Music", "Sounds", "Menus & title", "HUD", "Texts" })
            h.Click(h.Find<TextBlock>(db, t => t.Text == c), "db " + c, 1.7);
        // the Pixel Studio: Link's pictures
        h.Mark("studio");
        h.Click(h.Find<TextBlock>(db, t => t.Text == "Link"), "db Link", 2.0);
        h.Click(h.Find<TextBlock>(db, t => t.Text == "Walking down"), "pixel studio", 5.0);
        Log("tour done");
    }
}
