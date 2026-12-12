using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The decor objects a person keeps (the plan's phase 4): "My objects" at the top of an area's palette - those made
/// with the open area's graphics -, each one named; kept from tiles chosen on the map ("Keep as my object...") or from
/// an object the editor found (right click); renamed, put first or deleted by a right click; one step to undo each;
/// kept beside the game data (zelda3_objects.json).
/// </summary>
public sealed partial class MainWindow
{
    private DecorBook _decor = new();

    private void LoadDecor()
    {
        try { _decor = DecorBook.Beside(_data.DataPath); }
        catch (Exception e) { _decor = new DecorBook(); _state.Text = "Your objects could not be read: " + e.Message; }
    }

    /// <summary>The palette's "My objects": those made with the open area's graphics.</summary>
    private List<Control> MyObjects(string find)
    {
        var l = new List<Control>();
        if (_openPicture == null) return l;
        for (int i = 0; i < _decor.Objects.Count; i++)
        {
            var it = _decor.Objects[i];
            if (it.Look != _openPicture.Look || !Matches(it.Name, find) && !Matches("My objects", find)) continue;
            l.Add(MyObjectButton(i, it));
        }
        return l;
    }

    private Button MyObjectButton(int index, DecorBook.Item it)
    {
        var stamp = it.Stamp;
        var b = ObjectButton(new MapObject(stamp, "My objects", 0), it.Name);
        var menu = new ContextMenu();
        void Item(string text, Action a) { var m = new MenuItem { Header = text }; m.Click += (_, _) => a(); menu.Items.Add(m); }
        Item("Rename...", async () =>
        {
            string name = await Dialogs.AskText(this, "Rename the object", "Its name in the palette:", it.Name, "Rename");
            if (!string.IsNullOrWhiteSpace(name)) RenameMyObject(index, name.Trim());
        });
        Item("Put it first", () => MoveMyObjectFirst(index));
        Item("Delete it", () => DeleteMyObject(index));
        b.ContextMenu = menu;
        return b;
    }

    // ---------------------------------------------------------------- kept, renamed, moved, deleted (one step each)

    private void DecorStep(string label, Action change)
    {
        var step = Begin(label, new[] { "decor" });
        change();
        End(step);
        Changed();
        BuildPalette();
    }

    /// <summary>Tiles kept as an object of the open area's graphics.</summary>
    private void KeepObject(string name, int[,] stamp)
    {
        if (_openPicture == null || _open?.Kind != MapKind.Area) return;
        // its empty rows and columns at the edges taken away
        int h = stamp.GetLength(0), w = stamp.GetLength(1);
        int x0 = 0, y0 = 0, x1 = w - 1, y1 = h - 1;
        bool Empty(int x, int y) => stamp[y, x] < 0;
        while (y0 <= y1 && Enumerable.Range(0, w).All(x => Empty(x, y0))) y0++;
        while (y1 >= y0 && Enumerable.Range(0, w).All(x => Empty(x, y1))) y1--;
        while (x0 <= x1 && Enumerable.Range(y0, y1 - y0 + 1).All(y => Empty(x0, y))) x0++;
        while (x1 >= x0 && Enumerable.Range(y0, y1 - y0 + 1).All(y => Empty(x1, y))) x1--;
        if (y0 > y1) return;
        var s = new int[y1 - y0 + 1, x1 - x0 + 1];
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) s[y - y0, x - x0] = stamp[y, x];
        int look = _openPicture.Look;
        DecorStep("Keep an object", () => _decor.Objects.Insert(0, new DecorBook.Item { Name = name, Look = look, Tiles = DecorBook.Item.Rows(s) }));
        _state.Text = $"\"{name}\" kept: first in the palette's My objects. Undo: Ctrl+Z.";
    }

    private void RenameMyObject(int i, string name) { if (i < _decor.Objects.Count) DecorStep("Rename an object", () => _decor.Objects[i].Name = name); }

    private void MoveMyObjectFirst(int i)
    {
        if (i <= 0 || i >= _decor.Objects.Count) return;
        DecorStep("Put an object first", () => { var it = _decor.Objects[i]; _decor.Objects.RemoveAt(i); _decor.Objects.Insert(0, it); });
    }

    private void DeleteMyObject(int i) { if (i < _decor.Objects.Count) DecorStep("Delete an object", () => _decor.Objects.RemoveAt(i)); }

    /// <summary>The tiles chosen on the map kept as an object (a name asked).</summary>
    private async Task KeepSelection()
    {
        if (_selTiles is not { } r || _open?.Kind != MapKind.Area) return;
        var t = Painted;
        var s = new int[r.Height, r.Width];
        for (int y = 0; y < r.Height; y++)
            for (int x = 0; x < r.Width; x++)
                s[y, x] = r.Y + y < t.GetLength(0) && r.X + x < t.GetLength(1) ? t[r.Y + y, r.X + x] : -1;
        string name = await Dialogs.AskText(this, "Keep as my object", "Its name in the palette (My objects):", $"My object {_decor.Objects.Count + 1}", "Keep");
        if (!string.IsNullOrWhiteSpace(name)) KeepObject(name.Trim(), s);
    }

    /// <summary>An object the editor found kept among a person's (a name asked).</summary>
    private async Task KeepFound(MapObject o)
    {
        string name = await Dialogs.AskText(this, "Keep in My objects", "Its name in the palette (My objects):", ObjectName(o), "Keep");
        if (!string.IsNullOrWhiteSpace(name)) KeepObject(name.Trim(), o.Stamp);
    }

    // ---- the self test's hands
    internal DecorBook DecorModel => _decor;
    internal void TestKeepObject(string name, int[,] stamp) => KeepObject(name, stamp);
    internal void TestKeepSelection(PixelRect r, string name)
    {
        var t = Painted;
        var s = new int[r.Height, r.Width];
        for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++) s[y, x] = t[r.Y + y, r.X + x];
        KeepObject(name, s);
    }
    internal void TestRenameMyObject(int i, string name) => RenameMyObject(i, name);
    internal void TestMoveMyObjectFirst(int i) => MoveMyObjectFirst(i);
    internal void TestDeleteMyObject(int i) => DeleteMyObject(i);
    internal List<string> MyObjectNames => _paletteHost.Children.OfType<Control>().SelectMany(c => c.GetVisualDescendantsOf<Button>()).Where(b => b.Classes.Contains("obj") && b.ContextMenu?.Items.Count == 3).Select(b => ToolTip.GetTip(b) as string).ToList();
    internal void TestChooseMyObject(int i) => _paletteHost.GetVisualDescendantsOf<Button>().Where(b => b.Classes.Contains("obj") && b.ContextMenu?.Items.Count == 3).ElementAt(i).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
    internal int[,] BrushStamp => _brush;
}
