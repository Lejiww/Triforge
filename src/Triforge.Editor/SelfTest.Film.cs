using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// The dev update's demo filmed (<c>--film &lt;folder&gt; --assets &lt;data&gt; [--name &lt;name&gt;]</c>, on the game data itself:
/// saved in place): the editor driven by a hand - the mouse moved, pressed and released on the real controls, the keys
/// typed - through the editor's own windows, nothing set behind them. Each state is a picture of every window open (the
/// dialogs over their owner, a list's drop-down under its box) and <c>film.json</c> the timeline: the pictures, where the
/// mouse goes and clicks, how long each holds; tools/../devupdate/film_render.py makes the video, the cursor drawn.
/// Test here is not started (its arguments logged): the game is filmed apart, hidden.
/// </summary>
internal static partial class SelfTest
{
    public static int Film(string folder, string assets, string name, bool tour = false, string gd = null)
    {
        Directory.CreateDirectory(folder);
        MainWindow.SelfTesting = true;
        MainWindow.Filming = gd != null;
        foreach (var f in Directory.GetFiles(folder, "s*.png")) File.Delete(f);
        string logPath = Path.Combine(folder, "film.txt");
        File.WriteAllText(logPath, "");
        void Log(string s) { File.AppendAllText(logPath, s + "\n"); }
        Hand h = null;
        try
        {
            AppBuilder.Configure<App>().UseSkia().WithInterFont()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithoutStarting();
            var w = new MainWindow(new GameDataChoice(name ?? "My Adventure", "", assets)) { Width = 1440, Height = 810 };
            w.Show();
            w.SetRenderScaling(Scale);
            Pump(w.Ready);
            h = new Hand(w, folder, Log);
            h.Settle(4000);
            w.TestStart = psi => Log("test here: " + string.Join(" ", psi.ArgumentList));
            if (gd != null) FilmGd(w, h, gd, folder, Log); else if (tour) FilmTour(w, h, Log); else FilmScript(w, h, Log);
            h.Write();
            Log("OK");
            return 0;
        }
        catch (Exception e)
        {
            Log("ERROR " + e);
            h?.Write();
            return 1;
        }
    }

    private const double Scale = 4.0 / 3.0;   // 1440 x 810 shown as 1920 x 1080

    /// <summary>The demo itself, step by step (each mark names the moment, for the voice).</summary>
    private static void FilmScript(MainWindow w, Hand h, Action<string> Log)
    {
        h.Mark("editor");
        h.Shot(); h.Hold(2.5);
        // the Place tab, its Story events, the event with commands put beside the house
        h.Click(h.Find<Control>(w, c => c is Button b && Txt(b).StartsWith("Place")), "place tab", 1.2);
        var family = h.Find<Control>(w, c => c is TextBlock t && t.Text == "Story events");
        h.Move(family); h.Hold(0.6);
        var tile = h.Find<Control>(w, c => ToolTip.GetTip(c) is string s && s.StartsWith("Event with commands"), false)
                   ?? h.Find<Control>(w, c => c is TextBlock t && (t.Text ?? "").StartsWith("Event with commands"), false);
        if (tile == null) { h.Click(family, "story events open", 0.8); tile = h.Find<Control>(w, c => ToolTip.GetTip(c) is string s && s.StartsWith("Event with commands")); }
        h.Click(tile, "event brush", 1.0);
        h.MapCell(w, 11, 19, "placed", 1.5);
        var ev = h.Dialog<EventWindow>();
        Log("event window: " + ev.Title);
        // its name
        h.Click(h.Find<TextBox>(ev, _ => true), "name box", 0.3);
        h.SelectAll(); h.Type("Moldorm"); h.Hold(0.5);
        // its look: Moldorm, its own figure (not the boss's AI), started by touch
        h.Pick(h.Find<ComboBox>(ev, c => (c.SelectedItem as string ?? "").StartsWith("(none")), "Moldorm", "graphic");
        h.Click(h.Find<CheckBox>(ev, c => (c.Content as string ?? "").StartsWith("Plays the game's own")), "own figure", 0.8);
        h.Pick(h.Find<ComboBox>(ev, c => (c.SelectedItem as string ?? "") == "Action button"), "Player touch", "trigger");
        // the commands: a question
        Insert(h, ev, 0, "Show choices", "Want a present, Link?\nYes, please!\nNo, thanks.", "choices");
        // Yes: a text, the Hookshot, the switch on
        Insert(h, ev, 2, "Show text", "Here, take my Hookshot![2]Be careful with it!", "yes text");
        InsertItem(h, ev, 3);
        InsertSwitch(h, ev, 4);
        // No: another text
        Insert(h, ev, 6, "Show text", "Suit yourself.[2]I'll be right here...", "no text");
        h.Hold(2.0);
        // page 2: only once the switch is on
        h.Click(h.Find<Button>(ev, b => Txt(b) == "New page"), "new page", 1.2);
        h.Click(h.Find<CheckBox>(ev, c => (c.Content as string) == "Switch"), "condition switch", 0.8);
        h.Click(h.Find<Button>(ev, b => Txt(b).StartsWith("0001:") && b.IsEnabled), "switch pick", 1.0);
        var pick = h.Dialog<NamePickWindow>();
        h.Hold(1.0);
        h.Click(h.Find<Button>(pick, b => Txt(b) == "OK"), "switch chosen", 1.0);
        h.Pick(h.Find<ComboBox>(ev, c => (c.SelectedItem as string ?? "").StartsWith("(none")), "Moldorm", "graphic 2");
        h.Click(h.Find<CheckBox>(ev, c => (c.Content as string ?? "").StartsWith("Plays the game's own")), "own figure 2", 0.6);
        h.Pick(h.Find<ComboBox>(ev, c => (c.SelectedItem as string ?? "") == "Action button"), "Player touch", "trigger 2");
        Insert(h, ev, 0, "Show text", "So, how's the Hookshot?[2]Told you it was cool!", "page 2 text");
        h.Hold(1.5);
        // page 1 again, to see both
        h.Click(h.Find<ToggleButton>(ev, t => Txt(t).Trim() == "1"), "page 1", 2.0);
        h.Click(h.Find<Button>(ev, b => Txt(b) == "OK"), "event ok", 1.5);
        h.Hold(1.5);
        // Save: the game data has it; it is played from the launcher (filmed apart)
        h.Click(h.Find<Button>(w, b => Txt(b) == "Save" || ToolTip.GetTip(b) is string s && s.StartsWith("Save")), "save", 2.0);
        Log("book: " + w.BookModel.ToJson());
    }

    private static string Txt(ContentControl c) => c.Content switch
    {
        string s => s,
        TextBlock t => t.Text ?? "",
        Panel p => string.Join(" ", p.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)),
        _ => (c.Content as Control)?.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text ?? "",
    };

    // a command inserted above line `at` of the page shown: chosen in the commands' window, its text typed, OK
    private static void Insert(Hand h, EventWindow ev, int at, string command, string text, string mark)
    {
        Line(h, ev, at);
        h.Click(h.Find<Button>(ev, b => Txt(b) == "Insert..."), mark + ": insert", 1.0);
        var pick = h.Dialog<EventWindow>();
        h.Click(h.Find<Button>(pick, b => Txt(b) == command), mark + ": " + command, 1.0);
        var cw = h.Dialog<EventWindow>();
        h.Click(h.Find<TextBox>(cw, _ => true), mark + ": box", 0.3);
        h.SelectAll();   // (a new command's example text replaced)
        foreach (var (part, i) in text.Split('\n').Select((p, i) => (p, i)))
        {
            if (i > 0) h.Enter();
            h.Type(part);
        }
        h.Hold(0.8);
        h.Click(h.Find<Button>(cw, b => Txt(b) == "OK"), mark + ": ok", 1.2);
    }

    private static void InsertItem(Hand h, EventWindow ev, int at)
    {
        Line(h, ev, at);
        h.Click(h.Find<Button>(ev, b => Txt(b) == "Insert..."), "item: insert", 1.0);
        var pick = h.Dialog<EventWindow>();
        h.Click(h.Find<Button>(pick, b => Txt(b) == "Give an item"), "item: give", 1.0);
        var cw = h.Dialog<EventWindow>();
        h.Pick(h.Find<ComboBox>(cw, _ => true), "Hookshot", "item: hookshot");
        h.Click(h.Find<Button>(cw, b => Txt(b) == "OK"), "item: ok", 1.2);
    }

    private static void InsertSwitch(Hand h, EventWindow ev, int at)
    {
        Line(h, ev, at);
        h.Click(h.Find<Button>(ev, b => Txt(b) == "Insert..."), "switch: insert", 1.0);
        var pick = h.Dialog<EventWindow>();
        h.Click(h.Find<Button>(pick, b => Txt(b) == "Control switches"), "switch: control", 1.0);
        var cw = h.Dialog<EventWindow>();
        h.Click(h.Find<Button>(cw, b => Txt(b).StartsWith("0001:")), "switch: pick", 1.0);
        var names = h.Dialog<NamePickWindow>();
        h.Click(h.Find<TextBox>(names, _ => true), "switch: name box", 0.3);
        h.SelectAll(); h.Type("Moldorm's present");
        h.Hold(0.6);
        h.Click(h.Find<Button>(names, b => Txt(b) == "OK"), "switch: named", 1.0);
        h.Hold(0.6);
        h.Click(h.Find<Button>(cw, b => Txt(b) == "OK"), "switch: ok", 1.2);
    }

    private static void Line(Hand h, EventWindow ev, int at)
    {
        var list = h.Find<ListBox>(ev, l => l.FontFamily.Name.Contains("Consolas"));
        var item = list.GetVisualDescendants().OfType<ListBoxItem>().ElementAt(at);
        h.Click(item, "line " + at, 0.5);
    }

    /// <summary>The hand: the mouse and the keys on the real windows, and the film's timeline.</summary>
    private sealed class Hand
    {
        private readonly MainWindow _w;
        private readonly string _folder;
        private readonly Action<string> _log;
        private readonly List<Dictionary<string, object>> _tl = new();
        private readonly Dictionary<TopLevel, Point> _popups = new();
        private int _n;
        private Point _cur = new(1100, 700);

        public Hand(MainWindow w, string folder, Action<string> log) { _w = w; _folder = folder; _log = log; }

        public void Settle(int ms)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                Thread.Sleep(10);
            }
        }

        private IEnumerable<Window> Open(Window w)
        {
            foreach (var o in w.OwnedWindows.Where(o => o.IsVisible))
            {
                yield return o;
                foreach (var x in Open(o)) yield return x;
            }
        }

        public T Dialog<T>() where T : Window
        {
            for (int i = 0; i < 300; i++)
            {
                if (Open(_w).OfType<T>().LastOrDefault() is { } d && (Open(d).Count() == 0))
                {
                    d.SetRenderScaling(Scale);
                    Settle(250);
                    return d;
                }
                Settle(20);
            }
            throw new Exception("no " + typeof(T).Name + " opened");
        }

        // where a window is on the film: the main one at 0,0, a dialog centred over its owner, a drop-down under its box
        private Point Offset(TopLevel t)
        {
            if (t == _w) return default;
            if (_popups.TryGetValue(t, out var p)) return p;
            if (t is Window win && win.Owner is Window o)
            {
                var po = Offset(o);
                return new Point(po.X + Math.Round((o.ClientSize.Width - win.ClientSize.Width) / 2), po.Y + Math.Max(0, Math.Round((o.ClientSize.Height - win.ClientSize.Height) / 2)));
            }
            return default;
        }

        private (TopLevel, Point local, Point film) Where(Control c, double fx = 0.5, double fy = 0.5)
        {
            var tl = TopLevel.GetTopLevel(c) ?? throw new Exception("not shown: " + c);
            if (c.FindAncestorOfType<ScrollViewer>() is { } sv && c.TranslatePoint(default, sv) is { } at
                && (at.Y < 0 || at.Y + c.Bounds.Height > sv.Viewport.Height))
                ScrollSmooth(sv, sv.Offset.Y + at.Y + c.Bounds.Height / 2 - sv.Viewport.Height / 2);
            var local = c.TranslatePoint(new Point(c.Bounds.Width * fx, c.Bounds.Height * fy), tl) ?? throw new Exception("no place: " + c);
            var o = Offset(tl);
            return (tl, local, new Point(o.X + local.X, o.Y + local.Y));
        }

        public T Find<T>(Visual root, Func<T, bool> ok, bool must = true) where T : Control
        {
            for (int i = 0; i < 100; i++)
            {
                var hit = root.GetVisualDescendants().OfType<T>().Where(c => c.IsEffectivelyVisible).FirstOrDefault(ok);
                if (hit != null) return hit;
                Settle(20);
            }
            if (must) throw new Exception("not found: " + typeof(T).Name);
            return null;
        }

        /// <summary>
        /// A list scrolled as by the mouse wheel: the cursor over it, then the view going there in small steps (eased), a
        /// picture each, never a jump.
        /// </summary>
        public void ScrollSmooth(ScrollViewer sv, double to)
        {
            to = Math.Clamp(to, 0, Math.Max(0, sv.Extent.Height - sv.Viewport.Height));
            double from = sv.Offset.Y;
            if (Math.Abs(to - from) < 2) return;
            var tl = TopLevel.GetTopLevel(sv);
            if (tl != null && sv.TranslatePoint(new Point(sv.Bounds.Width / 2, sv.Bounds.Height / 2), tl) is { } mid)
            {
                var o = Offset(tl);
                MoveTo(new Point(o.X + mid.X, o.Y + mid.Y));
                tl.MouseMove(mid);
            }
            int steps = (int)Math.Clamp(Math.Abs(to - from) / 40, 8, 24);
            for (int i = 1; i <= steps; i++)
            {
                double u = (double)i / steps; u = u * u * (3 - 2 * u);
                sv.Offset = new Vector(sv.Offset.X, from + (to - from) * u);
                Settle(25);
                Shot(1.0 / 30);
            }
        }

        private readonly HashSet<TopLevel> _scaled = new();

        public void Shot(double hold = 0)
        {
            Settle(120);
            RegisterMenus();
            // a window just opened: drawn at the film's scale before its first picture (never small, then big)
            foreach (var t in new TopLevel[] { _w }.Concat(Open(_w)).Concat(_popups.Keys).Where(t => !_scaled.Contains(t)).ToList())
            {
                t.SetRenderScaling(Scale);
                _scaled.Add(t);
                Settle(300);
            }
            var layers = new List<Dictionary<string, object>>();
            void Add(TopLevel t)
            {
                if (t.CaptureRenderedFrame() is not { } b) return;
                string f = $"s{_n:D5}_{layers.Count}.png";
                SavePng(b, Path.Combine(_folder, f));
                var o = Offset(t);
                layers.Add(new() { ["f"] = f, ["x"] = o.X * Scale, ["y"] = o.Y * Scale });
            }
            Add(_w);
            foreach (var d in Open(_w)) Add(d);
            foreach (var p in _popups.Keys.ToList())
                if (p.IsVisible) Add(p); else _popups.Remove(p);
            _n++;
            _tl.Add(new() { ["k"] = "shot", ["layers"] = layers, ["hold"] = hold });
        }

        public void Hold(double s) => _tl.Add(new() { ["k"] = "hold", ["dur"] = s });
        public void Mark(string name) => _tl.Add(new() { ["k"] = "mark", ["name"] = name });

        private void MoveTo(Point film, bool drag = false)
        {
            double d = Math.Sqrt(Math.Pow(film.X - _cur.X, 2) + Math.Pow(film.Y - _cur.Y, 2));
            double dur = Math.Clamp(0.25 + d / 1400, 0.3, 0.95);
            _tl.Add(new() { ["k"] = "move", ["x"] = film.X * Scale, ["y"] = film.Y * Scale, ["dur"] = dur, ["drag"] = drag });
            _cur = film;
        }

        public void Move(Control c)
        {
            var (tl, local, film) = Where(c);
            MoveTo(film);
            tl.MouseMove(local);
            Shot();
        }

        public void Click(Control c, string mark, double after, double fx = 0.5, double fy = 0.5)
        {
            var (tl, local, film) = Where(c, fx, fy);
            MoveTo(film);
            tl.MouseMove(local);
            Shot();
            Mark(mark);
            _tl.Add(new() { ["k"] = "click", ["x"] = film.X * Scale, ["y"] = film.Y * Scale });
            tl.MouseDown(local, MouseButton.Left);
            tl.MouseUp(local, MouseButton.Left);
            Settle(200);
            Shot(after);
            _log($"{mark}: {c.GetType().Name} at {film}");
        }

        /// <summary>A map cell clicked (the tool chosen does its work there).</summary>
        public void MapCell(MainWindow w, int x, int y, string mark, double after)
        {
            var g = w.MapGrid;
            double z = g.Scale * 16;
            var p = g.TranslatePoint(new Point(x * z + z / 2, y * z + z / 2), w) ?? default;
            var (_, local, film) = (w, p, p);
            MoveTo(film);
            w.MouseMove(local);
            Shot();
            Mark(mark);
            _tl.Add(new() { ["k"] = "click", ["x"] = film.X * Scale, ["y"] = film.Y * Scale });
            w.MouseDown(local, MouseButton.Left);
            w.MouseUp(local, MouseButton.Left);
            Settle(300);
            _log($"{mark}: map cell {x},{y} at {film}");
        }

        public void MapHover(MainWindow w, int x, int y)
        {
            var g = w.MapGrid;
            double z = g.Scale * 16;
            var p = g.TranslatePoint(new Point(x * z + z / 2, y * z + z / 2), w) ?? default;
            MoveTo(p);
            w.MouseMove(p);
            Shot(0.6);
        }

        private TopLevel Focused => Open(_w).Cast<TopLevel>().LastOrDefault() ?? _w;

        public void Type(string s)
        {
            var tl = Focused;
            for (int i = 0; i < s.Length; i++)
            {
                tl.KeyTextInput(s[i].ToString());
                if (i % 2 == 1 || i == s.Length - 1) { Settle(15); Shot(0.07); }
            }
        }

        public void Enter()
        {
            var tl = Focused;
            tl.KeyPress(Avalonia.Input.Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            tl.KeyRelease(Avalonia.Input.Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            Settle(30);
            Shot(0.12);
        }

        /// <summary>A key pressed on a window (its keycap shown on the film).</summary>
        public void KeyTap(TopLevel tl, Avalonia.Input.Key key, PhysicalKey pk, string label, string mark)
        {
            Mark(mark);
            _tl.Add(new() { ["k"] = "key", ["label"] = label });
            tl.KeyPress(key, RawInputModifiers.None, pk, null);
            tl.KeyRelease(key, RawInputModifiers.None, pk, null);
            Settle(300);
            Shot(0.2);
        }

        public void SelectAll()
        {
            var tl = Focused;
            tl.KeyPress(Avalonia.Input.Key.A, RawInputModifiers.Control, PhysicalKey.A, "a");
            tl.KeyRelease(Avalonia.Input.Key.A, RawInputModifiers.Control, PhysicalKey.A, "a");
            Settle(30);
        }

        /// <summary>A list's value chosen: the box clicked, its drop-down open, scrolled to the value, the value clicked.</summary>
        public void Pick(ComboBox box, string value, string mark)
        {
            var (tl, local, film) = Where(box);
            MoveTo(film);
            tl.MouseMove(local);
            Shot();
            Mark(mark);
            _tl.Add(new() { ["k"] = "click", ["x"] = film.X * Scale, ["y"] = film.Y * Scale });
            tl.MouseDown(local, MouseButton.Left);
            tl.MouseUp(local, MouseButton.Left);
            Settle(300);
            var popup = box.GetVisualDescendants().OfType<Popup>().FirstOrDefault() ?? throw new Exception("no drop-down");
            var root = TopLevel.GetTopLevel(popup.Child) ?? throw new Exception("drop-down not shown");
            if (root != tl && root is not Window)   // (a drop-down of its own, not drawn in its window)
            {
                root.SetRenderScaling(Scale);
                var under = box.TranslatePoint(new Point(0, box.Bounds.Height + 2), tl) ?? default;
                var o = Offset(tl);
                _popups[root] = new Point(o.X + under.X, o.Y + under.Y);
            }
            Settle(200);
            Shot(0.6);
            var items = (box.ItemsSource as IEnumerable<string>).ToList();
            int i = items.FindIndex(s => s == value);
            if (i < 0) i = items.FindIndex(s => s.StartsWith(value));
            if (i < 0) throw new Exception($"{value} not in the list");
            ComboBoxItem Shown() => popup.Child.GetVisualDescendants().OfType<ComboBoxItem>().FirstOrDefault(x => (x.Content as string) == items[i] && x.IsEffectivelyVisible
                && x.TranslatePoint(default, popup.Child) is { } p && p.Y >= 0 && p.Y + x.Bounds.Height <= popup.Child.Bounds.Height);
            if (Shown() == null)
            {
                // scrolled there as by the wheel, smoothly (the items all the same height)
                var sv = popup.Child.GetVisualDescendants().OfType<ScrollViewer>().First();
                double ih = popup.Child.GetVisualDescendants().OfType<ComboBoxItem>().First().Bounds.Height;
                ScrollSmooth(sv, i * ih + ih / 2 - sv.Viewport.Height / 2);
                Settle(150);
                if (Shown() == null) { box.ScrollIntoView(i); Settle(150); Shot(0.1); }
            }
            Settle(150);
            var item = Shown()
                ?? throw new Exception($"{value} (#{i}) not shown; shown: " + string.Join(", ", popup.Child.GetVisualDescendants().OfType<ComboBoxItem>().Select(x => x.Content)));
            Click(item, mark + ": " + value, 0.8);
            Settle(200);
            Shot(0.4);
        }

        // ---------------------------------------------------------------- the GD Editor video's hands

        private Point _menuAt;

        /// <summary>The menus open (the map's right-button menu, a menu bar's, their submenus): drawn where they open.</summary>
        private void RegisterMenus()
        {
            if (!MainWindow.Filming) return;
            if (_w.FilmMenu is { IsOpen: true } cm && TopLevel.GetTopLevel(cm) is TopLevel r && r != _w && !_popups.ContainsKey(r))
            {
                r.SetRenderScaling(Scale);
                _popups[r] = _menuAt;
            }
            for (int pass = 0; pass < 3; pass++)
                foreach (var root in new Visual[] { _w }.Concat(_popups.Keys).ToList())
                    foreach (var m in root.GetVisualDescendants().OfType<MenuItem>().Where(m => m.IsSubMenuOpen && m.IsEffectivelyVisible).ToList())
                    {
                        var pop = m.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
                        if (pop?.Child == null || TopLevel.GetTopLevel(pop.Child) is not TopLevel pr || pr == _w || _popups.ContainsKey(pr)) continue;
                        pr.SetRenderScaling(Scale);
                        var (_, _, film) = Where(m, 0, 0);
                        bool top = m.Parent is Menu;
                        _popups[pr] = top ? new Point(film.X, film.Y + m.Bounds.Height) : new Point(film.X + m.Bounds.Width, film.Y - 4);
                    }
        }

        /// <summary>A control's point made visible (its list scrolled smoothly first), in the film and in its window.</summary>
        private (TopLevel, Point local, Point film) At(Control c, Point inC)
        {
            var tl = TopLevel.GetTopLevel(c) ?? throw new Exception("not shown: " + c);
            if (c.FindAncestorOfType<ScrollViewer>() is { } sv && c.TranslatePoint(inC, sv) is { } at && (at.Y < 20 || at.Y > sv.Viewport.Height - 20))
                ScrollSmooth(sv, sv.Offset.Y + at.Y - sv.Viewport.Height * 0.4);
            var local = c.TranslatePoint(inC, tl) ?? throw new Exception("no place: " + c);
            var o = Offset(tl);
            return (tl, local, new Point(o.X + local.X, o.Y + local.Y));
        }

        public void MoveAt(Control c, Point inC, double after = 0.4)
        {
            var (tl, local, film) = At(c, inC);
            MoveTo(film);
            tl.MouseMove(local);
            Shot(after);
        }

        /// <summary>A press, moves through the points, a release (painting, choosing a rectangle): a picture at each step.</summary>
        public void Drag(Control c, IList<Point> pts, string mark, double after, MouseButton b = MouseButton.Left)
        {
            var (tl, local, film) = At(c, pts[0]);
            MoveTo(film);
            tl.MouseMove(local);
            Shot();
            Mark(mark);
            _tl.Add(new() { ["k"] = "down" });
            var mods = b == MouseButton.Left ? RawInputModifiers.LeftMouseButton : RawInputModifiers.RightMouseButton;
            tl.MouseDown(local, b);
            Settle(60);
            Shot(0.05);
            foreach (var p in pts.Skip(1))
            {
                var l = c.TranslatePoint(p, tl) ?? local;
                var o = Offset(tl);
                MoveTo(new Point(o.X + l.X, o.Y + l.Y), drag: true);
                tl.MouseMove(l, mods);
                local = l;
                Settle(40);
                Shot();
            }
            tl.MouseUp(local, b);
            _tl.Add(new() { ["k"] = "up" });
            Settle(250);
            Shot(after);
            _log($"{mark}: drag of {pts.Count} points");
        }

        private static Point Cell(Controls.PixelGrid g, int x, int y) => g.PointOf(new PixelPoint(x, y));

        /// <summary>Cells of a grid dragged (the map: painting; the chipset: a rectangle of tiles).</summary>
        public void DragCells(Controls.PixelGrid g, IEnumerable<(int X, int Y)> cells, string mark, double after, MouseButton b = MouseButton.Left)
            => Drag(g, cells.Select(c => Cell(g, c.X, c.Y)).ToList(), mark, after, b);

        public void ClickCell(Controls.PixelGrid g, int x, int y, string mark, double after, MouseButton b = MouseButton.Left)
        {
            var (tl, local, film) = At(g, Cell(g, x, y));
            MoveTo(film);
            tl.MouseMove(local);
            Shot();
            Mark(mark);
            _menuAt = film;
            _tl.Add(new() { ["k"] = "click", ["x"] = film.X * Scale, ["y"] = film.Y * Scale });
            tl.MouseDown(local, b);
            tl.MouseUp(local, b);
            Settle(300);
            Shot(after);
            _log($"{mark}: cell {x},{y} at {film}");
        }

        /// <summary>A double click on a cell (two quick clicks; the grid's own double click when the platform has none).</summary>
        public void DoubleCell(Controls.PixelGrid g, int x, int y, string mark, Func<bool> opened, Action open = null)
        {
            if (open != null)
            {
                // (two things on the tile: the one wanted opened as the double click on it would)
                var (_, _, f) = At(g, Cell(g, x, y));
                MoveTo(f); Shot(); Mark(mark);
                _tl.Add(new() { ["k"] = "click", ["x"] = f.X * Scale, ["y"] = f.Y * Scale });
                _tl.Add(new() { ["k"] = "hold", ["dur"] = 0.12 });
                _tl.Add(new() { ["k"] = "click", ["x"] = f.X * Scale, ["y"] = f.Y * Scale });
                open(); Settle(500);
                return;
            }
            var (tl, local, film) = At(g, Cell(g, x, y));
            MoveTo(film);
            tl.MouseMove(local);
            Shot();
            Mark(mark);
            _tl.Add(new() { ["k"] = "click", ["x"] = film.X * Scale, ["y"] = film.Y * Scale });
            tl.MouseDown(local, MouseButton.Left); tl.MouseUp(local, MouseButton.Left);
            _tl.Add(new() { ["k"] = "hold", ["dur"] = 0.12 });
            _tl.Add(new() { ["k"] = "click", ["x"] = film.X * Scale, ["y"] = film.Y * Scale });
            tl.MouseDown(local, MouseButton.Left); tl.MouseUp(local, MouseButton.Left);
            Settle(400);
            if (!opened()) { _log(mark + ": the grid's double click"); g.TestDoubleClick(new PixelPoint(x, y)); Settle(300); }
        }

        public void Combo(Avalonia.Input.Key key, RawInputModifiers mods, PhysicalKey pk, string text, string mark)
        {
            var tl = Focused;
            Mark(mark);
            tl.KeyPress(key, mods, pk, text);
            tl.KeyRelease(key, mods, pk, text);
            Settle(300);
            Shot(0.2);
        }

        public void Write()
        {
            File.WriteAllText(Path.Combine(_folder, "film.json"), JsonSerializer.Serialize(new { scale = Scale, width = 1920, height = 1080, start = new[] { 1100 * Scale, 700 * Scale }, timeline = _tl }, new JsonSerializerOptions { WriteIndented = true }));
        }
    }
}
