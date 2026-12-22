using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Editor.Controls;

namespace Triforge.Editor.Views;

/// <summary>
/// What the Pixel Studio draws on: pictures (each its size, 0xAABBGGRR as shown now), their pixels as colour numbers of
/// the game's palettes (<see cref="Indexed"/>: a sprite's pictures, a sheet, Link) or as free colours (an own look),
/// kept and put back whole (Undo, Cancel), given to the game after each stroke.
/// </summary>
internal abstract class StudioDoc
{
    public abstract string Name { get; }
    public virtual string Note => "";
    public abstract int Count { get; }
    public abstract int Width(int i);
    public abstract int Height(int i);
    public abstract uint[] Picture(int i);
    public abstract bool Indexed { get; }
    /// <summary>The colours to choose (indexed: colour n of the palette at that pixel, 0 transparent; free: the colours used).</summary>
    public abstract uint[] Swatches(int i, PixelPoint? at);
    /// <summary>A pixel's value: its colour number, or its colour; -1 where it cannot be drawn.</summary>
    public abstract long Read(int i, int x, int y);
    public abstract void Write(int i, int x, int y, long v);
    /// <summary>The fill keeps to the pixels alike that touch, of the same part (a sprite's piece).</summary>
    public virtual bool SamePart(int i, int x0, int y0, int x, int y) => true;
    public abstract object Save();
    public abstract void Load(object s);
    public virtual Task Commit() => Task.CompletedTask;
    public virtual int Time(int i) => 8;
    public virtual string Label(int i) => i.ToString();
    public virtual bool CanAdd => false;
    public virtual void Add(int after, bool copy) { }
    public virtual void Remove(int i) { }
    public virtual Func<int, Task<string>> Import => null;
    public virtual Func<int, Task<string>> Export => null;
    /// <summary>Why a pixel cannot be drawn (Link's sword in his picture...).</summary>
    public virtual string Why(int i, int x, int y) => "That pixel is not part of what is drawn here.";
}

/// <summary>
/// The Pixel Studio (the database's one drawing place, Aseprite's way but simple): the picture big in the middle; the
/// tools at the left (pencil, eraser, fill, pick; draw mirrored; undo, redo); at the right the pictures playing, the
/// colours (the game's colours of the part under the mouse; free ones for an own look, with a colour typed), what to
/// show (the picture before faint, the grid, mirrored drawing); the pictures at the bottom (a click: that one; an own
/// look's: new, copy, delete). Done keeps the changes (already given to the game), Cancel puts everything back as it
/// was when it opened. A picture brought in, or saved as a picture, when the thing drawn allows it.
/// </summary>
internal sealed class PixelStudio : Border
{
    private enum Tool { Pencil, Eraser, Fill, Pick }

    private readonly StudioDoc _doc;
    private readonly StudioCanvas _canvas = new();
    private readonly PixelCanvas _play = new() { ShowGrid = false, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly WrapPanel _swatches = new();
    private readonly StackPanel _strip = new() { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly TextBlock _status = new() { Foreground = Ui.Muted, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _playNote = new() { Foreground = Ui.Muted, FontSize = 12.5 };
    private readonly Dictionary<Tool, ToggleButton> _tools = new();
    private readonly CheckBox _onion = new() { Content = "the picture before, faint (onion skin)", IsChecked = true };
    private readonly CheckBox _grid = new() { Content = "grid", IsChecked = true };
    private readonly CheckBox _mirror = new() { Content = "draw mirrored (left = right)" };
    private readonly TextBox _hex = new() { Width = 110, Watermark = "#RRGGBB", FontSize = 13 };
    private readonly DispatcherTimer _timer = new();
    private readonly Stack<object> _undo = new(), _redo = new();
    private readonly object _first;
    private int _pic, _playPic, _playLeft;
    private long _colour = 1;
    private Tool _tool = Tool.Pencil;
    private bool _stroke;
    private PixelPoint? _at;
    private PixelPoint _from;

    /// <summary>Done (true) or Cancel (false): the studio closed.</summary>
    public event Action<bool> Closed;

    public PixelStudio(StudioDoc doc, int picture = 0)
    {
        _doc = doc;
        _first = doc.Save();
        _pic = Math.Clamp(picture, 0, Math.Max(0, doc.Count - 1));
        if (!doc.Indexed) _colour = 0xFF101010u;
        Background = Ui.Bg;

        // the top
        var import = doc.Import != null ? Button("Import a picture (PNG)...", async () => { var r = await doc.Import(_pic); if (r != null) { _status.Text = r; await Changed(); } }) : null;
        var export = doc.Export != null ? Button("Save as picture...", async () => { var r = await doc.Export(_pic); if (r != null) _status.Text = r; }) : null;
        var cancel = Button("Cancel", () => { _ = Finish(false); return Task.CompletedTask; });
        var done = Button("Done", () => { _ = Finish(true); return Task.CompletedTask; });
        done.Classes.Add("gold");
        var acts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        if (import != null) acts.Children.Add(import);
        if (export != null) acts.Children.Add(export);
        acts.Children.Add(cancel);
        acts.Children.Add(done);
        var top = new DockPanel { Margin = new Thickness(16, 10, 14, 10) };
        top.Children.Add(Dock(acts, Avalonia.Controls.Dock.Right));
        top.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center,
            Children = { new TextBlock { Text = "Pixel Studio · " + doc.Name, Classes = { "title" }, FontSize = 17 }, new TextBlock { Text = doc.Note, Foreground = Ui.Muted, FontSize = 13, VerticalAlignment = VerticalAlignment.Center } },
        });

        // the tools
        var tools = new StackPanel { Spacing = 6, Margin = new Thickness(8, 8, 8, 8) };
        foreach (var (t, icon, tip) in new[] { (Tool.Pencil, Ui.Pencil, "Pencil (B): draw with the colour chosen; right button: take a colour"), (Tool.Eraser, Ui.Hole, "Eraser (E): transparent"), (Tool.Fill, Ui.Fill, "Fill (G): the pixels alike that touch"), (Tool.Pick, Ui.Select, "Pick (I): take the colour of a pixel") })
        {
            var b = new ToggleButton { Content = Ui.Icon(icon, 18), Width = 42, Height = 42, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, Classes = { "flat" } };
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) => SetTool(t);
            _tools[t] = b;
            tools.Children.Add(b);
        }
        var undo = new Button { Content = Ui.Icon(Ui.Undo, 18), Width = 42, Height = 42, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, Classes = { "flat" }, Margin = new Thickness(0, 10, 0, 0) };
        ToolTip.SetTip(undo, "Undo (Ctrl+Z)");
        undo.Click += (_, _) => _ = Step(true);
        var redo = new Button { Content = Ui.Icon(Ui.Redo, 18), Width = 42, Height = 42, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, Classes = { "flat" } };
        ToolTip.SetTip(redo, "Redo (Ctrl+Y)");
        redo.Click += (_, _) => _ = Step(false);
        tools.Children.Add(undo);
        tools.Children.Add(redo);

        // the right: playing, colours, what to show
        var playBox = new Border { Height = 210, CornerRadius = new CornerRadius(14), Background = Ui.Head, Child = _play };
        _grid.IsCheckedChanged += (_, _) => { _canvas.ShowGrid = _grid.IsChecked == true; _canvas.InvalidateVisual(); };
        _onion.IsCheckedChanged += (_, _) => Draw();
        _hex.KeyDown += (_, e) => { if (e.Key == Key.Enter) TypedHex(); };
        _hex.LostFocus += (_, _) => TypedHex();
        var right = new StackPanel { Spacing = 10, Width = 240, Margin = new Thickness(10, 12, 14, 12) };
        right.Children.Add(playBox);
        right.Children.Add(_playNote);
        right.Children.Add(new TextBlock { Text = "Its colours", Classes = { "title" }, FontSize = 14 });
        right.Children.Add(_swatches);
        if (!doc.Indexed) right.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new TextBlock { Text = "A colour", VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Muted }, _hex } });
        right.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = Ui.Muted,
            Text = doc.Indexed ? "The game's colours for what is under the mouse (its palette): a pixel takes a colour number. Change a colour itself: Database › Colours (Advanced)." : "An own look takes any colour: click one, or type it.",
        });
        right.Children.Add(new TextBlock { Text = "Show", Classes = { "title" }, FontSize = 14, Margin = new Thickness(0, 6, 0, 0) });
        right.Children.Add(_onion);
        right.Children.Add(_grid);
        right.Children.Add(_mirror);

        // the bottom: the pictures
        var bottom = new DockPanel { Margin = new Thickness(12, 8, 14, 10) };
        bottom.Children.Add(Dock(new TextBlock { Text = doc.CanAdd ? "A click: that picture · right click: copy, delete" : "A click: that picture", Foreground = Ui.Muted, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) }, Avalonia.Controls.Dock.Right));
        bottom.Children.Add(new ScrollViewer { Content = _strip, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled });

        _canvas.PixelPressed += Press;
        _canvas.PixelDragged += p => { if (_stroke && _tool is Tool.Pencil or Tool.Eraser) Plot(p); };
        _canvas.PixelReleased += () => { if (_stroke) { _stroke = false; _ = Changed(); } };
        _canvas.PixelHovered += p =>
        {
            _status.Text = p is { } c ? $"x {c.X}  y {c.Y}" : "";
            if (_doc.Indexed && p != null && _at != p) { _at = p; Swatches(); }
        };
        var middle = new DockPanel { Background = Ui.MapBack };
        middle.Children.Add(Dock(new Border { Padding = new Thickness(10, 4), Child = _status }, Avalonia.Controls.Dock.Bottom));
        middle.Children.Add(_canvas);

        var body = new DockPanel();
        body.Children.Add(Dock(new Border { Background = Ui.Head, Child = tools }, Avalonia.Controls.Dock.Left));
        body.Children.Add(Dock(new Border { Background = Ui.Head, Child = new ScrollViewer { Content = right } }, Avalonia.Controls.Dock.Right));
        body.Children.Add(middle);
        var root = new DockPanel();
        root.Children.Add(Dock(new Border { Background = Ui.Head, Child = top }, Avalonia.Controls.Dock.Top));
        root.Children.Add(Dock(new Border { Background = Ui.Head, Height = 92, Child = bottom }, Avalonia.Controls.Dock.Bottom));
        root.Children.Add(body);
        Child = root;
        Focusable = true;
        KeyDown += OnKey;

        _timer.Interval = TimeSpan.FromMilliseconds(1000.0 / 60);
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        SetTool(Tool.Pencil);
        Strip();
        Draw();
        Swatches();
        AttachedToVisualTree += (_, _) => Focus();
        DetachedFromVisualTree += (_, _) => _timer.Stop();
    }

    private static Control Dock(Control c, Dock d) { DockPanel.SetDock(c, d); return c; }

    private static Button Button(string text, Func<Task> a)
    {
        var b = new Button { Content = text };
        b.Click += async (_, _) => await a();
        return b;
    }

    private void SetTool(Tool t)
    {
        _tool = t;
        foreach (var (k, b) in _tools) b.IsChecked = k == t;
    }

    private void OnKey(object s, KeyEventArgs e)
    {
        if (e.Source is TextBox) return;
        bool ctrl = e.KeyModifiers.AsCtrl() == KeyModifiers.Control;
        if (ctrl && e.Key == Key.Z) { _ = Step(true); e.Handled = true; }
        else if (ctrl && e.Key == Key.Y) { _ = Step(false); e.Handled = true; }
        else if (e.KeyModifiers.AsCtrl() == KeyModifiers.None)
        {
            if (e.Key == Key.B) SetTool(Tool.Pencil);
            else if (e.Key == Key.E) SetTool(Tool.Eraser);
            else if (e.Key == Key.G) SetTool(Tool.Fill);
            else if (e.Key == Key.I) SetTool(Tool.Pick);
            else if (e.Key == Key.Escape) _ = Finish(false);
            else if (e.Key == Key.Left) Choose(_pic - 1);
            else if (e.Key == Key.Right) Choose(_pic + 1);
            else return;
            e.Handled = true;
        }
    }

    // ---- drawing

    private void Press(PixelPoint p, bool right)
    {
        long v = _doc.Read(_pic, p.X, p.Y);
        if (v < 0) { _status.Text = _doc.Why(_pic, p.X, p.Y); return; }
        _at = p;
        if (right || _tool == Tool.Pick) { if (_doc.Indexed || (v >> 24) != 0) _colour = v; Swatches(); return; }
        Remember();
        if (_tool == Tool.Fill) { FillAt(p); if (Mirror(p) is { } m) FillAt(m); _ = Changed(); return; }
        _stroke = true;
        Plot(p);
    }

    private long Paint => _tool == Tool.Eraser ? 0 : _colour;

    private PixelPoint? Mirror(PixelPoint p) => _mirror.IsChecked == true ? new PixelPoint(_doc.Width(_pic) - 1 - p.X, p.Y) : null;

    private void Plot(PixelPoint p)
    {
        if (_doc.Read(_pic, p.X, p.Y) >= 0) _doc.Write(_pic, p.X, p.Y, Paint);
        if (Mirror(p) is { } m && _doc.Read(_pic, m.X, m.Y) >= 0) _doc.Write(_pic, m.X, m.Y, Paint);
        Draw();
    }

    private void FillAt(PixelPoint start)
    {
        long from = _doc.Read(_pic, start.X, start.Y), to = Paint;
        if (from < 0 || from == to) return;
        int w = _doc.Width(_pic), h = _doc.Height(_pic);
        var seen = new HashSet<(int, int)>();
        var todo = new Stack<(int, int)>();
        todo.Push((start.X, start.Y));
        while (todo.Count > 0)
        {
            var (x, y) = todo.Pop();
            if (x < 0 || y < 0 || x >= w || y >= h || !seen.Add((x, y))) continue;
            if (_doc.Read(_pic, x, y) != from || !_doc.SamePart(_pic, start.X, start.Y, x, y)) continue;
            _doc.Write(_pic, x, y, to);
            todo.Push((x + 1, y)); todo.Push((x - 1, y)); todo.Push((x, y + 1)); todo.Push((x, y - 1));
        }
        Draw();
    }

    private void Remember()
    {
        _undo.Push(_doc.Save());
        _redo.Clear();
    }

    private async Task Step(bool back)
    {
        var from = back ? _undo : _redo;
        if (from.Count == 0) return;
        (back ? _redo : _undo).Push(_doc.Save());
        _doc.Load(from.Pop());
        _pic = Math.Clamp(_pic, 0, Math.Max(0, _doc.Count - 1));
        await Changed();
    }

    // after a stroke: given to the game, everything shown again
    private async Task Changed()
    {
        await _doc.Commit();
        Strip();
        Draw();
        Swatches();
    }

    private async Task Finish(bool keep)
    {
        if (!keep)
        {
            _doc.Load(_first);
            await _doc.Commit();
        }
        _timer.Stop();
        Closed?.Invoke(keep);
    }

    // ---- what is shown

    private void Draw()
    {
        if (_doc.Count == 0) { _canvas.Show(new uint[1], 1, 1); return; }
        uint[] onion = _onion.IsChecked == true && _pic > 0 && _doc.Width(_pic - 1) == _doc.Width(_pic) && _doc.Height(_pic - 1) == _doc.Height(_pic) ? _doc.Picture(_pic - 1) : null;
        _canvas.Show(_doc.Picture(_pic), _doc.Width(_pic), _doc.Height(_pic), onion);
    }

    private void Choose(int i)
    {
        if (i < 0 || i >= _doc.Count || i == _pic) return;
        _pic = i;
        Strip();
        Draw();
        Swatches();
    }

    private void Swatches()
    {
        _swatches.Children.Clear();
        var cols = _doc.Swatches(_pic, _at);
        for (int i = 0; i < cols.Length; i++)
        {
            long v = _doc.Indexed ? i : cols[i];
            bool on = v == _colour;
            uint c = cols[i];
            var b = new Border
            {
                Width = 50, Height = 50, Margin = new Thickness(0, 0, 6, 6), CornerRadius = new CornerRadius(10), Cursor = new Cursor(StandardCursorType.Hand),
                BorderThickness = new Thickness(on ? 3 : 1), BorderBrush = on ? Ui.Cream : Ui.Line,
                Background = (_doc.Indexed && i == 0) || c >> 24 == 0 ? new SolidColorBrush(Color.Parse("#2f2430")) : new SolidColorBrush(Color.FromRgb((byte)c, (byte)(c >> 8), (byte)(c >> 16))),
                Child = (_doc.Indexed && i == 0) || c >> 24 == 0 ? new TextBlock { Text = "none", FontSize = 11, Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } : null,
            };
            ToolTip.SetTip(b, _doc.Indexed ? (i == 0 ? "Colour 0: transparent" : $"Colour {i}") : $"#{(byte)c:X2}{(byte)(c >> 8):X2}{(byte)(c >> 16):X2}");
            b.PointerPressed += (_, _) => { _colour = v; if (_tool is Tool.Eraser or Tool.Pick) SetTool(Tool.Pencil); Swatches(); };
            _swatches.Children.Add(b);
        }
        if (!_doc.Indexed) _hex.Text = $"#{(byte)_colour:X2}{(byte)(_colour >> 8):X2}{(byte)(_colour >> 16):X2}";
    }

    private void TypedHex()
    {
        string t = (_hex.Text ?? "").Trim().TrimStart('#');
        if (t.Length != 6 || !int.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out int v)) return;
        _colour = 0xFF000000u | (uint)(v & 0xFF) << 16 | (uint)(v & 0xFF00) | (uint)(v >> 16 & 0xFF);
        Swatches();
    }

    private void Strip()
    {
        _strip.Children.Clear();
        for (int i = 0; i < _doc.Count; i++)
        {
            int k = i;
            var c = new PixelCanvas { ShowGrid = false, IsHitTestVisible = false, Zoom = Math.Max(1, 48 / Math.Max(1, Math.Max(_doc.Width(i), _doc.Height(i)))) };
            c.ShowColours(_doc.Picture(i), _doc.Width(i), _doc.Height(i));
            var box = new Border
            {
                Width = 62, Height = 70, CornerRadius = new CornerRadius(10), Background = Ui.Island, Cursor = new Cursor(StandardCursorType.Hand),
                BorderThickness = new Thickness(2), BorderBrush = i == _pic ? Ui.Gold : Brushes.Transparent,
                Child = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Children = { new Border { Height = 48, Child = c }, new TextBlock { Text = _doc.Label(i), FontSize = 10.5, Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 58 } } },
            };
            ToolTip.SetTip(box, _doc.Label(i));
            box.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(box).Properties.IsRightButtonPressed) { Choose(k); return; }
                if (!_doc.CanAdd) return;
                var m = new ContextMenu();
                var copy = new MenuItem { Header = "Copy it (a new picture after it)" };
                copy.Click += (_, _) => { Remember(); _doc.Add(k, true); _pic = k + 1; _ = Changed(); };
                var del = new MenuItem { Header = "Delete it", IsEnabled = _doc.Count > 1 };
                del.Click += (_, _) => { Remember(); _doc.Remove(k); _pic = Math.Min(_pic, _doc.Count - 1); _ = Changed(); };
                m.Items.Add(copy);
                m.Items.Add(del);
                m.Open(box);
            };
            _strip.Children.Add(box);
        }
        if (_doc.CanAdd)
        {
            var add = new Button { Content = "+\nnew", Width = 62, Height = 70, FontSize = 12, HorizontalContentAlignment = HorizontalAlignment.Center, Classes = { "flat" } };
            ToolTip.SetTip(add, "A new empty picture after the one chosen");
            add.Click += (_, _) => { Remember(); _doc.Add(_pic, false); _pic++; _ = Changed(); };
            _strip.Children.Add(add);
        }
    }

    private void Tick()
    {
        if (_doc.Count == 0) return;
        if (--_playLeft > 0) return;
        _playPic = (_playPic + 1) % _doc.Count;
        _playLeft = Math.Max(1, _doc.Time(_playPic));
        int w = _doc.Width(_playPic), h = _doc.Height(_playPic);
        _play.Zoom = Math.Max(1, Math.Min(8, 180 / Math.Max(1, Math.Max(w, h))));
        _play.ShowColours(_doc.Picture(_playPic), w, h);
        _playNote.Text = $"Playing · {_doc.Time(_playPic)}/60 s a picture";
    }

    // ---- the self test's hands
    internal StudioCanvas Canvas => _canvas;
    internal void TestColour(long v) => _colour = v;
    internal void TestTool(int t) => SetTool((Tool)t);
    internal void TestMirror(bool on) => _mirror.IsChecked = on;
    internal void TestChoose(int i) => Choose(i);
    internal Task TestUndo() => Step(true);
    internal Task TestFinish(bool keep) => Finish(keep);
}
