using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>An event with commands of the map (the game data's events book: its id).</summary>
public sealed record ScriptRef(int Id);

/// <summary>
/// RPG Maker's events with commands, kept in the game data's events book (EventBook, beside its zelda3_assets.dat; the
/// game runs them: Triforge.Api's MapEventRunner): on the event layer as "!" marks (the right button: a new one, its
/// window), each with its pages (the last whose conditions hold at work: switches, a variable, its self switch, an
/// item), its look (a game sprite), what starts it (A, walking onto it, at once, over and over, coming in) and its
/// commands, edited as RPG Maker's list (insert, edit, delete, move; blocks with their parts); the switches' and
/// variables' names; the common events. Written on Save (and with Save as).
/// </summary>
public sealed partial class MainWindow
{
    private EventBook _book = new();
    private string _bookSaved = new EventBook().ToJson();

    private bool BookChanged => _book.ToJson() != _bookSaved;

    private void LoadBook()
    {
        try { _book = EventBook.Beside(_data.DataPath); }
        catch (Exception e) { _book = new EventBook(); _state.Text = "The events with commands could not be read: " + e.Message; }
        _bookSaved = _book.ToJson();
    }

    private string OpenMapKey => _open == null ? null : _open.Kind == MapKind.Field ? EventBook.FieldKey(_open.Id) : EventBook.MapKey(_open.Kind == MapKind.Room, _open.Id);

    /// <summary>The open map's events with commands, as marks of the event layer.</summary>
    private IEnumerable<MapEvent> ScriptEvents() =>
        _book.Events.Where(e => e.Map == OpenMapKey).Select(e => new MapEvent(EventKind.Script, e.X * 16 + 8, e.Y * 16 + 8,
            string.IsNullOrEmpty(e.Name) ? $"Event {e.Id}" : e.Name,
            e.Pages.Count == 0 ? "no page" : $"{e.Pages.Count} page(s); page 1: {e.Pages[0].Trigger}, {e.Pages[0].Commands.Count} command(s)") { Source = new ScriptRef(e.Id) });

    private ScriptEvent Script(int id) => _book.Events.FirstOrDefault(e => e.Id == id);

    private object NewScript(int x, int y)
    {
        var e = new ScriptEvent { Id = _book.NewEventId(), Map = OpenMapKey, X = x, Y = y };
        e.Name = $"Event {e.Id}";
        _book.Events.Add(e);
        return new ScriptRef(e.Id);
    }

    // ---------------------------------------------------------------- the event's window (RPG Maker 2003's event editor)

    private static string s_pageClip;                       // a page copied (Copy page / Paste page)
    private static List<EventCommand> s_commandClip;        // commands copied (Copy / Cut, Paste)
    private int _scriptPage;

    /// <summary>
    /// RPG Maker's event editor in one window: the event's name and place, its pages (New, Copy, Paste, Delete, Clear;
    /// a tab a page), and the page shown: at the left its conditions (ticked: a switch on, another, a variable at least a
    /// number, its self switch, an item), its look (a game sprite, drawn), what starts it; at the right its commands, the
    /// whole height (a double click: insert or edit; the right button: insert, edit, cut, copy, paste, delete; keys).
    /// </summary>
    private EventWindow ScriptWindow(int id)
    {
        var ev = Script(id);
        if (ev == null) return null;
        _scriptPage = 0;
        var w = new EventWindow(EventTitle(ev), $"An event with commands - {ev.Map}", win => ScriptBody(win, ev));
        w.OkCheck = WarnOnce(() => string.Join(" ", ev.Pages.Select((p, i) => Problems(p.Commands, $"Page {i + 1}", p.Trigger)).Where(x => x != null)));
        AskBeforeClosing(w);
        return w;
    }

    // ---------------------------------------------------------------- checks at OK

    /// <summary>
    /// The mistakes in commands that would stop the game or do nothing (null: none): a jump to a label they have not, a
    /// common event deleted, a page starting by itself (Autorun) that nothing in it ends - Link held for ever.
    /// </summary>
    private string Problems(List<EventCommand> cmds, string where, EventTrigger trigger)
    {
        var l = new List<string>();
        var labels = cmds.Where(c => c.Op == "label").Select(c => (c.T ?? "").Trim()).ToHashSet();
        foreach (var j in cmds.Where(c => c.Op == "jump").Select(c => (c.T ?? "").Trim()).Distinct())
            if (!labels.Contains(j)) l.Add($"it jumps to the label \"{j}\", which it has not");
        foreach (var c in cmds.Where(c => c.Op == "common").Select(c => c.Arg(0)).Distinct())
            if (!_book.Common.Any(x => x.Id == c)) l.Add($"it calls the common event {c:D3}, deleted");
        // an Autorun ends when its own conditions change: a switch, a self switch, a variable, its erasing, Link sent elsewhere
        bool Stops(EventCommand c) => c.Op is "switch" or "selfswitch" or "variable" or "erase" or "transfer"
            || c.Op == "common" && _book.Common.Any(x => x.Id == c.Arg(0)) || c.Op == "callevent";   // (what is called may stop it)
        if (trigger == EventTrigger.Autorun && cmds.Count > 0 && !cmds.Any(Stops))
            l.Add("it starts by itself (Autorun) and nothing in it stops it: the game would hold Link for ever (turn a switch, a self switch or a variable, or erase the event)");
        else if (trigger == EventTrigger.Autorun && cmds.Count == 0)
            l.Add("it starts by itself (Autorun) with no command: the game would hold Link for ever");
        return l.Count == 0 ? null : $"{where}: {string.Join("; ", l)}.";
    }

    /// <summary>The window closed without OK after a change (to the events' book): asked first.</summary>
    private void AskBeforeClosing(EventWindow w)
    {
        string was = _book.ToJson();
        w.Changed = () => _book.ToJson() != was;
        w.AskClose = () => AskYesNo(w, "Close", "Some things were changed in this window.", "Keep the changes", "Throw them away", "Go back");
    }

    /// <summary>A check at OK that only warns: shown once, OK again keeps it as it is.</summary>
    private static Func<string> WarnOnce(Func<string> problems)
    {
        string warned = null;
        return () =>
        {
            string p = problems();
            if (string.IsNullOrEmpty(p) || p == warned) return null;
            warned = p;
            return p + " (OK again: keep it as it is)";
        };
    }

    private static string EventTitle(ScriptEvent ev) => string.IsNullOrEmpty(ev.Name) ? $"Event {ev.Id}" : ev.Name;

    private Control ScriptBody(EventWindow w, ScriptEvent ev)
    {
        if (ev.Pages.Count == 0) ev.Pages.Add(new EventPage());
        _scriptPage = Math.Clamp(_scriptPage, 0, ev.Pages.Count - 1);
        var page = ev.Pages[_scriptPage];
        w.SetTitle(EventTitle(ev), $"An event with commands - {ev.Map}");

        // the top: name, place, the pages' buttons
        int n = _open?.Kind == MapKind.Room ? 31 : _open != null && MapCatalog.IsLarge(_open.Id) ? 63 : 31, ny = n;
        if (_open?.Kind == MapKind.Field && _project.Map(_open.Id) is { } fm) { n = fm.Width - 1; ny = fm.Height - 1; }
        var name = w.Text(ev.Name, v => ev.Name = v);
        name.Width = 240;
        var x = w.Number(ev.X, 0, n, v => ev.X = v); x.Width = 110;
        var y = w.Number(ev.Y, 0, ny, v => ev.Y = v); y.Width = 110;
        Control Label(string t) => new TextBlock { Text = t, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        var place = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var c in new[] { Label("Name"), name, Label("   X"), x, Label("  Y"), y }) { c.Margin = new Thickness(0, 0, 6, 0); place.Children.Add(c); }
        var delete = EventWindow.Action("Delete event", async () =>
        {
            if (await AskYesNo(w, "Delete the event", $"{EventTitle(ev)} and its {ev.Pages.Count} page(s) deleted from the map (Ctrl+Z on the map brings it back).", "Delete it", "Keep it") != 0) return;
            _book.Events.Remove(ev); _deleted = true; w.CloseNow();
        }, "The event deleted from the map");
        var top = new DockPanel { Margin = new Thickness(18, 0, 18, 10) };
        DockPanel.SetDock(delete, Dock.Right);
        top.Children.Add(delete);
        top.Children.Add(place);
        var pages = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        void PageButton(string text, string tip, Action a) { var b = EventWindow.Action(text, a, tip); pages.Children.Add(b); }
        PageButton("New page", "A new page after the others (the game takes the last page whose conditions hold)", () => { ev.Pages.Add(new EventPage()); _scriptPage = ev.Pages.Count - 1; w.Rebuild(); });
        PageButton("Copy page", "This page kept to paste", () => s_pageClip = PageJson(page));
        PageButton("Paste page", "The page copied, as a new page", () => { if (s_pageClip != null) { ev.Pages.Add(PageFrom(s_pageClip)); _scriptPage = ev.Pages.Count - 1; w.Rebuild(); } });
        PageButton("Delete page", "This page deleted (an event keeps one)", async () =>
        {
            if (ev.Pages.Count <= 1) return;
            var pg = ev.Pages[_scriptPage];
            if (pg.Commands.Count > 0 && await AskYesNo(w, "Delete the page", $"Page {_scriptPage + 1} and its {pg.Commands.Count} command(s) deleted.", "Delete it", "Keep it") != 0) return;
            ev.Pages.RemoveAt(_scriptPage); _scriptPage = Math.Min(_scriptPage, ev.Pages.Count - 1); w.Rebuild();
        });
        PageButton("Clear page", "This page made empty", async () =>
        {
            if (ev.Pages[_scriptPage].Commands.Count > 0 && await AskYesNo(w, "Clear the page", $"Page {_scriptPage + 1}'s {ev.Pages[_scriptPage].Commands.Count} command(s) and settings taken away.", "Clear it", "Keep it") != 0) return;
            ev.Pages[_scriptPage] = new EventPage(); w.Rebuild();
        });

        // the pages' tabs, then their buttons
        var tabs = new DockPanel { Margin = new Thickness(18, 0, 18, 10) };
        DockPanel.SetDock(pages, Dock.Right);
        tabs.Children.Add(pages);
        var strip = new StackPanel { Orientation = Orientation.Horizontal, Children = { new TextBlock { Text = "Pages", Classes = { "head" }, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) } } };
        tabs.Children.Add(strip);
        for (int i = 0; i < ev.Pages.Count; i++)
        {
            int k = i;
            var t = new Avalonia.Controls.Primitives.ToggleButton { Content = $"  {i + 1}  ", Classes = { "tab" }, IsChecked = i == _scriptPage, Margin = new Thickness(0, 0, 4, 0), MinWidth = 44 };
            ToolTip.SetTip(t, $"Page {i + 1}: {ev.Pages[i].Trigger}, {ev.Pages[i].Commands.Count} command(s)");
            t.Click += (_, _) => { _scriptPage = k; w.Rebuild(); };
            strip.Children.Add(t);
        }

        // the left: conditions, look, start
        var left = new StackPanel { Spacing = 12 };
        left.Children.Add(Box("Conditions", ConditionsOf(w, page)));
        left.Children.Add(Box("Event graphic", GraphicOf(w, page)));
        var start = new StackPanel { Spacing = 6 };
        start.Children.Add(w.Choice(kTriggers, (int)page.Trigger, v => page.Trigger = (EventTrigger)v, true));
        if (page.Trigger == EventTrigger.Scene) start.Children.Add(ScenePick(w, () => page.Scene, v => page.Scene = v, page.Commands));
        start.Children.Add(EventWindow.Note(page.Trigger switch
        {
            EventTrigger.Action => "Link stands facing it (or on it) and presses A.",
            EventTrigger.Touch => "Link touches it (with a look: bumps into it; without: walks onto its tile).",
            EventTrigger.Autorun => "At once, Link held still; over and over while this page is at work: let a command change a switch.",
            EventTrigger.Parallel => "Over and over, the game going on meanwhile.",
            EventTrigger.Scene => "When the game's scene happens, wherever Link is (this page at work then).",
            _ => "Once, each time Link comes into the map.",
        }));
        left.Children.Add(Box("Trigger", start));
        var leftScroll = new ScrollViewer { Content = left, Width = 400, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };

        // the right: the commands
        var right = Box("Event commands", CommandList(w, page.Commands, ev), fill: true);
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,14,*"), Margin = new Thickness(18, 0, 18, 0) };
        body.Children.Add(leftScroll);
        Grid.SetColumn(right, 2);
        body.Children.Add(right);
        var root = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(tabs, Dock.Top);
        root.Children.Add(top);
        root.Children.Add(tabs);
        root.Children.Add(body);
        return root;
    }

    // (the page alone: a new event has a page of its own already)
    private static string PageJson(EventPage p) => new EventBook { Events = { new ScriptEvent { Pages = new() { p } } } }.ToJson();
    private static EventPage PageFrom(string json) => EventBook.FromJson(json).Events[0].Pages[0];

    // a box of the big windows: its name over it
    private static Border Box(string name, Control content, bool fill = false)
    {
        var head = new TextBlock { Text = name, Classes = { "title" }, FontSize = 14.5, Margin = new Thickness(0, 0, 0, 8) };
        Control inner;
        if (fill) { var d = new DockPanel(); DockPanel.SetDock(head, Dock.Top); d.Children.Add(head); d.Children.Add(content); inner = d; }
        else inner = new StackPanel { Children = { head, content } };
        return new Border { Background = new SolidColorBrush(Color.Parse("#2c1c27")), CornerRadius = new CornerRadius(0), Padding = new Thickness(16, 12, 16, 14), Child = inner };
    }

    // RPG Maker's conditions: a tick and its value each (the value offered once ticked)
    private Control ConditionsOf(EventWindow w, EventPage p)
    {
        var g = new StackPanel { Spacing = 8 };
        Control Line(string text, bool on, Action<bool> tick, Control value, Control more = null, string after = null)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("110,*,Auto"), ColumnSpacing = 6 };
            var c = w.Check(text, on, tick, true);
            row.Children.Add(c);
            value.IsEnabled = on;
            Grid.SetColumn(value, 1);
            row.Children.Add(value);
            if (more != null) { more.IsEnabled = on; Grid.SetColumn(more, 2); row.Children.Add(more); }
            if (after == null) return row;
            return new StackPanel { Children = { row, new TextBlock { Text = after, Classes = { "muted" }, FontSize = 12, Margin = new Thickness(116, 2, 0, 0) } } };
        }
        g.Children.Add(Line("Switch", p.Switch1 > 0, on => p.Switch1 = on ? 1 : 0, NamePick(w, false, Math.Max(1, p.Switch1), v => p.Switch1 = v), after: "is ON"));
        g.Children.Add(Line("Switch", p.Switch2 > 0, on => p.Switch2 = on ? 1 : 0, NamePick(w, false, Math.Max(1, p.Switch2), v => p.Switch2 = v), after: "is ON"));
        var at = w.Number(p.VariableAtLeast, -99999, 99999, v => p.VariableAtLeast = v); at.Width = 110;
        g.Children.Add(Line("Variable", p.Variable > 0, on => p.Variable = on ? 1 : 0, NamePick(w, true, Math.Max(1, p.Variable), v => p.Variable = v), at, "is at least the number"));
        g.Children.Add(Line("Self switch", p.SelfSwitch.Length == 1, on => p.SelfSwitch = on ? "A" : "",
            w.Choice("ABCD".Select((c, i) => (i, c.ToString())), p.SelfSwitch.Length == 1 ? "ABCD".IndexOf(p.SelfSwitch[0]) : 0, v => p.SelfSwitch = "ABCD"[v].ToString()), after: "is ON"));
        g.Children.Add(Line("Item", p.Item >= 0, on => p.Item = on ? (int)Enum.GetValues<ItemId>()[0] : -1,
            w.Choice(GameItemChoices(false), p.Item >= 0 ? p.Item : (int)Enum.GetValues<ItemId>()[0], v => p.Item = v), after: "Link has it"));
        g.Children.Add(EventWindow.Note("The page is at work while every ticked condition holds; the game takes the last such page."));
        return g;
    }

    // RPG Maker's event graphic: the game sprite drawn, its list
    private Control GraphicOf(EventWindow w, EventPage p)
    {
        var img = new Image { Width = 96, Height = 96, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
        var frame = new Border { Width = 112, Height = 112, CornerRadius = new CornerRadius(0), Background = new SolidColorBrush(Color.Parse("#150d12")), Child = img };
        _ = ShowSprite(img, p.Sprite);
        var looks = new[] { (-1, "(none: an invisible event)") }.Concat(SpriteChoices.Select(c => (c.Type, c.Name))).ToList();
        var list = WithFind(w, w.Choice(looks, p.Sprite, v => { p.Sprite = v; _ = ShowSprite(img, v); }), looks, async v => await SpritePicture(v), "sprite");
        var move = w.Choice(new[] { ((int)EventMove.Fixed, "Stays where it is"), ((int)EventMove.Random, "Walks about at random"), ((int)EventMove.TowardLink, "Comes toward Link"), ((int)EventMove.Route, "Follows its route") }, (int)p.Move, v => p.Move = (EventMove)v, true);
        var speed = w.Choice(new[] { (1, "Slow"), (2, "Normal"), (3, "Fast"), (4, "Very fast") }, p.Speed, v => p.Speed = v);
        var priority = w.Choice(new[] { ((int)EventPriority.Below, "Under Link (a rug: never in his way)"), ((int)EventPriority.Same, "Like Link (in his way)"), ((int)EventPriority.Above, "Over Link (a bird)") }, (int)p.Priority, v => p.Priority = (EventPriority)v);
        var through = w.Check("Through (walls and Link do not stop it)", p.Through, v => p.Through = v);
        var stepping = w.Check("Stepping (its steps shown standing)", p.Stepping, v => p.Stepping = v);
        var fixedFacing = w.Check("Fixed facing", p.FixedFacing, v => p.FixedFacing = v);
        ToolTip.SetTip(fixedFacing, "It keeps facing the same way as it moves");
        var routeSummary = new TextBlock { Text = EventRoute.Short(p.Route ?? new(), 4), Classes = { "muted" }, FontSize = 12, TextWrapping = TextWrapping.Wrap };
        var routeButton = EventWindow.Action("Its route...", () => _ = EditPageRoute(w, p, () => routeSummary.Text = EventRoute.Short(p.Route ?? new(), 4)), "The steps it follows over and over");
        var routeRow = new StackPanel { Spacing = 4, IsVisible = p.Move == EventMove.Route, Children = { routeButton, routeSummary } };
        var own = new Control[] { move, speed, priority, through, stepping, fixedFacing, routeButton };
        foreach (var c in own) c.IsEnabled = !p.GameBehavior;
        var ai = w.Check("Plays the game's own behavior (its AI)", p.GameBehavior, v => { p.GameBehavior = v; foreach (var c in own) c.IsEnabled = !v; });
        ToolTip.SetTip(ai, "Ticked: the game's sprite itself, moving, animating and fighting as in the game. Not ticked: the event's own figure, moved as chosen below, in Link's way (or not), never fighting.");
        return new StackPanel { Spacing = 8, Children = { new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { frame,
            new TextBlock { Text = "The event itself in the world while this page is at work, drawn with that sprite's own graphics and colours, anywhere. Its commands start where it is.", Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Width = 230, VerticalAlignment = VerticalAlignment.Center } } }, list,
            ai, EventWindow.Row("Movement", move), routeRow, EventWindow.Row("Speed", speed), EventWindow.Row("Priority", priority), through, stepping, fixedFacing } };
    }

    private readonly Dictionary<int, Avalonia.Media.Imaging.WriteableBitmap> _spritePictures = new();

    /// <summary>A game sprite's picture as the game draws it (its first frame), made once; null when the game has none.</summary>
    internal async Task<Avalonia.Media.Imaging.WriteableBitmap> SpritePicture(int sprite)
    {
        if (sprite < 0) return null;
        if (_spritePictures.TryGetValue(sprite, out var known)) return known;
        var px = await GameEngine.Run(() =>
        {
            try
            {
                var f = Game.Sprites[(SpriteId)sprite].Pictures.Frame(0);
                return f == null ? null : (f.Width, f.Height, f.Image.GetPixels());
            }
            catch { return ((int, int, uint[])?)null; }
        });
        Avalonia.Media.Imaging.WriteableBitmap bmp = null;
        if (px is var (wd, ht, rgba) && wd > 0)
        {
            var pic = new Picture(wd, ht);
            for (int i = 0; i < rgba.Length; i++)
            {
                uint c = rgba[i];
                int s = i * 4;
                pic.Bgra[s] = (byte)(c >> 16); pic.Bgra[s + 1] = (byte)(c >> 8); pic.Bgra[s + 2] = (byte)c; pic.Bgra[s + 3] = (byte)(c >> 24);
            }
            bmp = Bitmaps.From(pic);
        }
        _spritePictures[sprite] = bmp;
        return bmp;
    }

    private async Task ShowSprite(Image img, int sprite) => img.Source = await SpritePicture(sprite);

    /// <summary>An event with commands drawn on the map as its first page's sprite (RPG Maker's way); the pictures not made
    /// yet are made, then the marks shown again.</summary>
    private IImage EventPicture(MapEvent ev)
    {
        int sprite = ev.Source switch
        {
            ScriptRef r when Script(r.Id) is { Pages.Count: > 0 } e => e.Pages[0].Sprite,
            OverworldSprite s => s.Type,
            RmSprite s when !s.IsOverlord => s.Type,
            _ => -1,
        };
        if (sprite < 0) return null;
        if (_spritePictures.TryGetValue(sprite, out var bmp)) return bmp;
        _ = PictureThenMarks(sprite);
        return null;
    }

    private async Task PictureThenMarks(int sprite)
    {
        if (_picturesAsked.Contains(sprite)) return;
        _picturesAsked.Add(sprite);
        await SpritePicture(sprite);
        ShowMarkers();
    }

    private readonly HashSet<int> _picturesAsked = new();

    private static readonly (int, string)[] kTriggers =
    {
        ((int)EventTrigger.Action, "Action button"),
        ((int)EventTrigger.Touch, "Player touch"),
        ((int)EventTrigger.Autorun, "Autorun"),
        ((int)EventTrigger.Parallel, "Parallel process"),
        ((int)EventTrigger.Enter, "When Link comes into the map"),
        ((int)EventTrigger.Scene, "When a scene of the game's story happens"),
    };

    private static readonly (int, string)[] kScenes = GameScenes.All.Select((s, i) => (i, s.Name)).ToArray();

    // the scene picker of a page (or a common event) started by a scene, and "Back to the game's" (its commands as the conversion made them)
    private Control ScenePick(EventWindow w, Func<string> get, Action<string> set, List<EventCommand> commands)
    {
        var box = new StackPanel { Spacing = 6 };
        int now = Math.Max(0, Array.FindIndex(GameScenes.All, s => s.Event.ToString() == get()));
        if (get() == null) set(GameScenes.All[now].Event.ToString());
        box.Children.Add(w.Choice(kScenes, now, v => set(GameScenes.All[v].Event.ToString()), true));
        var scene = GameScenes.Of(get());
        if (scene != null)
        {
            box.Children.Add(EventWindow.Note(scene.Words + ". The game's characters play the scene as in the game; these commands write the story then, instead of the game (all at once if nothing in them waits)."));
            box.Children.Add(EventWindow.Action("Back to the game's", () => { commands.Clear(); commands.AddRange(scene.Commands()); w.Rebuild(); },
                "Its commands as the game writes this scene (what the conversion made)"));
        }
        return box;
    }

    // ---------------------------------------------------------------- lists of names

    private List<(int, string)> SwitchChoices(bool none) =>
        (none ? new List<(int, string)> { (0, "(no condition)") } : new()).Concat(Enumerable.Range(1, Math.Max(20, _book.Switches.Count + 10))
            .Select(n => (n, $"{n:D4}: {_book.SwitchName(n)}"))).Concat(GameState.Switches.Select((g, i) => (GameState.First + i, $"{GameState.First + i}: {g.Name} (the game's)"))).ToList();

    /// <summary>The game's story as switches or variables (GameState: the game file's own), for the selector.</summary>
    private static IReadOnlyList<(string Name, string Words, bool ReadOnly)> GameStory(bool variable) =>
        (variable ? GameState.Variables : GameState.Switches).Select(g => (g.Name, g.Words, g.ReadOnly)).ToList();

    /// <summary>The switch / variable selector open now (the self test's).</summary>
    private NamePickWindow _namePick;
    internal NamePickWindow NamePickShown => _namePick?.IsVisible == true ? _namePick : null;

    /// <summary>
    /// A switch (or a variable) as RPG Maker shows it: a button with its number and name, opening the selector (its
    /// groups, its list, the name typed in place, Max); the names changed there kept unless it is cancelled.
    /// </summary>
    private Button NamePick(Window owner, bool variable, int now, Action<int> set)
    {
        string Label(int n) { string name = variable ? _book.VariableName(n) : _book.SwitchName(n); return $"{n:D4}: {name}"; }
        if (now < 1) { now = 1; set(1); }   // (what it shows is what is kept: never "0001" shown and 0 written)
        var b = new Button { Content = Label(Math.Max(1, now)), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
        b.Classes.Add("pick");
        ToolTip.SetTip(b, variable ? "Choose the variable, or name it" : "Choose the switch, or name it");
        b.Click += async (_, _) =>
        {
            var names = variable ? _book.Variables : _book.Switches;
            var before = names.ToList();
            var w = new NamePickWindow(variable ? "Variable" : "Switch", names, Math.Max(1, now), n => UsesOf(variable, n), game: GameStory(variable), gameFirst: GameState.First);
            _namePick = w;
            await w.ShowDialog(TopLevel.GetTopLevel(b) as Window ?? owner);
            if (w.Chosen == 0) { names.Clear(); names.AddRange(before); return; }
            now = w.Chosen;
            set(now);
            b.Content = Label(now);
            ShowTitle(); UpdateButtons();
        };
        return b;
    }

    private List<(int, string)> VariableChoices(bool none) =>
        (none ? new List<(int, string)> { (0, "(no condition)") } : new()).Concat(Enumerable.Range(1, Math.Max(20, _book.Variables.Count + 10))
            .Select(n => (n, $"{n:D4}: {_book.VariableName(n)}"))).Concat(GameState.Variables.Select((g, i) => (GameState.First + i, $"{GameState.First + i}: {g.Name} (the game's)"))).ToList();

    private static List<(int, string)> GameItemChoices(bool none) =>
        (none ? new List<(int, string)> { (-1, "(no condition)") } : new()).Concat(Enum.GetValues<ItemId>().Distinct().Select(i => ((int)i, Events.Words(i.ToString())))).ToList();

    private List<(int, string)> Choices(ParamKind k) => k switch
    {
        ParamKind.Switch => SwitchChoices(false),
        ParamKind.Variable => VariableChoices(false),
        ParamKind.SwitchValue => EventCommands.SwitchValues.Select((s, i) => (i, s)).ToList(),
        ParamKind.YesNo => new List<(int, string)> { (0, "No"), (1, "Yes") },
        ParamKind.Button => EventCommands.ButtonNames.Select((t, i) => (i, t)).ToList(),
        ParamKind.Balloon => EventBalloon.Names.Select((t, i) => (i, t)).ToList(),
        ParamKind.Weather => new List<(int, string)> { (0, "None"), (1, "Rain"), (2, "Snow") },
        ParamKind.Equipment => Enum.GetValues<Equipment>().Select(e => ((int)e, EventCommands.Spaced(e.ToString()))).ToList(),
        ParamKind.Follower => Enum.GetValues<Follower>().Distinct().Select(f => ((int)f, f == Follower.None ? "Nobody" : EventCommands.Spaced(f.ToString()))).ToList(),
        ParamKind.OwnItem => EventCommands.OwnItemNames.OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)).ToList(),
        ParamKind.SelfSwitch => "ABCD".Select((c, i) => (i, c.ToString())).ToList(),
        ParamKind.Receipt => ItemChoices.Select(x => (x.Item, x.Name)).ToList(),
        ParamKind.Item => GameItemChoices(false),
        ParamKind.Sprite => SpriteChoices.Select(c => (c.Type, c.Name)).ToList(),
        ParamKind.Sound => Enum.GetValues<SoundEffect>().Distinct().Select(s => ((int)s, Events.Words(s.ToString()))).ToList(),
        ParamKind.Music => new List<(int, string)> { (-1, "(the music fades out)") }.Concat(Enum.GetValues<MusicTrack>().Distinct().Select(m => ((int)m, Events.Words(m.ToString())))).ToList(),
        ParamKind.Area => AreaChoices,
        ParamKind.Entrance => EntranceChoicesNow,
        ParamKind.Room => RoomsNow,
        ParamKind.Field => FieldChoices,
        ParamKind.Message => MessageChoices,
        ParamKind.Common => _book.Common.Select(c => (c.Id, $"{c.Id:D3}: {c.Name}")).ToList(),
        ParamKind.Event => new List<(int, string)> { (0, "This event") }.Concat(_book.Events.OrderBy(e => e.Map != OpenMapKey).ThenBy(e => e.Id)
            .Select(e => (e.Id, $"{e.Id:D3}: {EventTitle(e)}" + (e.Map == OpenMapKey ? "" : $" ({e.Map})")))).ToList(),
        _ => null,
    };

    private const int kMyRoom = 100;   // ("Transfer Link": a room made, in the window's list only)

    // a number of a kind in words (the commands' lines)
    private string Word(int packed)
    {
        var k = (ParamKind)(packed >> 16);
        int v = (short)(packed & 0xffff);
        if (k == ParamKind.Receipt || k == ParamKind.Sprite || k == ParamKind.Sound || k == ParamKind.Music || k == ParamKind.Item || k == ParamKind.Common || k == ParamKind.Area || k == ParamKind.Entrance) { }
        var l = Choices(k);
        var hit = l?.FirstOrDefault(x => x.Item1 == v);
        return hit is { Item2: { } name } ? name : v.ToString();
    }

    // ---------------------------------------------------------------- RPG Maker's list of commands

    /// <summary>
    /// The commands of a page (or a common event), RPG Maker's way: a line each, indented in its block, the last line
    /// "◆" to add at the end; a double click inserts (on the last line) or edits; the right button: Insert..., Edit...,
    /// Cut, Copy, Paste, Delete; keys: Enter edits, Insert inserts, Delete, Ctrl+C / X / V; the buttons under it the same,
    /// with up and down.
    /// </summary>
    private Control CommandList(EventWindow w, List<EventCommand> cmds, ScriptEvent ev)
    {
        var list = new ListBox { FontSize = 13.5, FontFamily = new FontFamily("Consolas, Menlo, monospace"), Background = new SolidColorBrush(Color.Parse("#150d12")), SelectionMode = SelectionMode.Multiple };
        void Fill(int select)
        {
            list.Items.Clear();
            for (int i = 0; i < cmds.Count; i++)
            {
                var c = cmds[i];
                string line = new string(' ', EventCommands.Indent(cmds, i) * 3) + "◆ " + EventCommands.Describe(c, _book, Word);
                if (c.Op == "when")
                {
                    int open = i; int depth = 0;
                    for (int j = i - 1; j >= 0; j--) { if (cmds[j].Op == "end") depth++; else if (EventCommands.Kind(cmds[j].Op)?.OpensBlock == true) { if (depth == 0) { open = j; break; } depth--; } }
                    var ans = (cmds[open].T ?? "").Replace("\r", "").Split('\n').Skip(1).ToList();
                    if (c.Arg(0) < ans.Count) line += ": " + ans[c.Arg(0)];
                }
                var color = c.Op switch
                {
                    "comment" => "#9be37f",
                    "else" or "when" or "end" => "#d9c9d0",
                    "if" or "loop" or "break" or "label" or "jump" or "exit" or "common" or "wait" => "#8fb4ff",
                    "text" or "message" or "gamewords" or "choices" => "#f7ece2",
                    _ => "#f2c17d",
                };
                list.Items.Add(new ListBoxItem { Content = line, Foreground = new SolidColorBrush(Color.Parse(color)), Padding = new Thickness(8, 3), MinHeight = 0 });
            }
            list.Items.Add(new ListBoxItem { Content = new string(' ', 0) + "◆", Foreground = new SolidColorBrush(Color.Parse("#d9c9d0")), Padding = new Thickness(8, 3), MinHeight = 0 });
            list.SelectedIndex = Math.Clamp(select, 0, cmds.Count);
        }
        Fill(cmds.Count);
        int Sel() => Math.Clamp(list.SelectedIndex < 0 ? cmds.Count : list.SelectedIndex, 0, cmds.Count);
        bool Part(int at) => at >= cmds.Count || cmds[at].Op is "else" or "when" or "end";

        // the lines chosen as whole commands: from the first chosen to past the last, each block whole (null: a part of a
        // block - else, when, end - or the last line among them)
        (int At, int Len)? Range()
        {
            var idx = list.Selection.SelectedIndexes.Where(i => i >= 0 && i < cmds.Count).ToList();
            if (idx.Count == 0) return null;
            int first = idx.Min(), last = idx.Max(), i = first;
            while (i <= last) { if (Part(i)) return null; i += EventCommands.BlockLength(cmds, i); }
            return (first, i - first);
        }
        void SelectRange(int at, int len)
        {
            list.Selection.Clear();
            for (int i = at; i < at + Math.Max(1, len) && i <= cmds.Count; i++) list.Selection.Select(i);
            list.ScrollIntoView(Math.Min(at, cmds.Count));
        }

        // Ctrl+Z / Ctrl+Y in the window: the commands as they were before each change
        var undo = new Stack<List<EventCommand>>();
        var redo = new Stack<List<EventCommand>>();
        List<EventCommand> Now() => cmds.Select(c => c.Copy()).ToList();
        void Changing() { undo.Push(Now()); redo.Clear(); }
        void Back(Stack<List<EventCommand>> from, Stack<List<EventCommand>> to)
        {
            if (from.Count == 0) return;
            to.Push(Now());
            int at = Sel();
            cmds.Clear();
            cmds.AddRange(from.Pop());
            Fill(Math.Min(at, cmds.Count));
        }

        async void Insert()
        {
            int at = Range()?.At ?? Sel();
            var made = await PickCommand(w, ev);
            if (made == null) return;
            Changing();
            cmds.InsertRange(at, made);
            Fill(at + made.Count);
        }
        async void Edit()
        {
            int at = Sel();
            if (Part(at)) { if (at >= cmds.Count) Insert(); return; }
            var copy = cmds[at].Copy();
            // a scene's words and gifts: the game data's own, changed where they are kept (the database)
            if (copy.Op == "gamewords") { await EditDatabase("Texts", copy.Arg(0)); Fill(at); return; }
            if (copy.Op == "gamegift") { await EditDatabase("Person", copy.Arg(0)); Fill(at); return; }
            if (EventCommands.Kind(copy.Op) is { } k && k.Params.Length == 0 && k.TextLabel == null) return;   // (nothing to set)
            if (await EditCommand(w, copy, ev))
            {
                // fewer answers: the commands of the answers gone are lost - asked first
                if (copy.Op == "choices" && AnswersLost(cmds, at, copy) is int lost and > 0
                    && await AskYesNo(w, "Fewer answers", $"The answers taken away have {lost} command(s) in them. They will be deleted with them.", "Delete them", "Keep the answers") != 0)
                    return;
                Changing();
                if (copy.Op == "choices") FitAnswers(cmds, at, copy);   // the answers' count changed: their parts follow
                cmds[at] = copy;
                Fill(at);
            }
        }
        List<EventCommand> Take(bool cut)
        {
            if (Range() is not var (at, len)) return null;
            var got = cmds.GetRange(at, len).Select(c => c.Copy()).ToList();
            if (cut) { Changing(); cmds.RemoveRange(at, len); Fill(at); }
            return got;
        }
        void Copy() { if (Take(false) is { } l) s_commandClip = l; }
        void Cut() { if (Take(true) is { } l) s_commandClip = l; }
        void Paste()
        {
            if (s_commandClip == null) return;
            int at = Range()?.At ?? Sel();
            Changing();
            cmds.InsertRange(at, s_commandClip.Select(c => c.Copy()));
            SelectAfter(at, s_commandClip.Count);
        }
        void Duplicate()
        {
            if (Range() is not var (at, len)) return;
            Changing();
            cmds.InsertRange(at + len, cmds.GetRange(at, len).Select(c => c.Copy()).ToList());
            SelectAfter(at + len, len);
        }
        void SelectAfter(int at, int len) { Fill(at); SelectRange(at, len); }
        void Delete() { Take(true); }

        // the commands chosen put before line `to` (as the list is now), a block's parts kept in place; false: nowhere to go
        bool MoveTo(int to)
        {
            if (Range() is not var (at, len) || to >= at && to <= at + len) return false;
            var block = cmds.GetRange(at, len);
            Changing();
            cmds.RemoveRange(at, len);
            if (to > at) to -= len;
            // not between "Show choices" and its first answer: before the question then
            if (to > 0 && to < cmds.Count && cmds[to].Op == "when" && cmds[to - 1].Op == "choices") to--;
            cmds.InsertRange(to, block);
            SelectAfter(to, len);
            return true;
        }
        // up or down a line, into a block and out of it (over its first line, past its end)
        void Move(int d)
        {
            if (Range() is not var (at, len)) return;
            if (d < 0) { if (at > 0) MoveTo(at - 1); return; }
            int next = at + len;
            if (next >= cmds.Count) return;
            // past the line after them; past a "Show choices" its first answer too
            int to = next + 1 + (cmds[next].Op == "choices" ? 1 : 0);
            MoveTo(Math.Min(to, cmds.Count));
        }

        // dragging the commands chosen to another line (the mouse moved a little first)
        int dragFrom = -1;
        Point dragAt = default;
        int RowAt(Point p) => Avalonia.Input.InputExtensions.InputHitTest(list, p) is Visual v && Avalonia.VisualTree.VisualExtensions.FindAncestorOfType<ListBoxItem>(v, true) is { } it ? list.IndexFromContainer(it) : -1;
        list.AddHandler(Avalonia.Input.InputElement.PointerPressedEvent, (_, e) => { if (e.GetCurrentPoint(list).Properties.IsLeftButtonPressed) { dragFrom = RowAt(e.GetPosition(list)); dragAt = e.GetPosition(list); } }, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
        list.AddHandler(Avalonia.Input.InputElement.PointerReleasedEvent, (_, e) =>
        {
            var p = e.GetPosition(list);
            int from = dragFrom;
            dragFrom = -1;
            if (from < 0 || Math.Abs(p.Y - dragAt.Y) < 8) return;
            int to = RowAt(p);
            if (to < 0) return;
            if (!list.Selection.SelectedIndexes.Contains(from)) { list.Selection.Clear(); list.Selection.Select(from); }
            if (MoveTo(to)) e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
        TestCommandDrag = (from, to) => { list.Selection.Clear(); list.Selection.Select(from); return MoveTo(to); };
        TestCommandListBox = list;

        list.DoubleTapped += (_, _) => { if (Sel() >= cmds.Count) Insert(); else Edit(); };
        // (before the list's own keys: Alt+Up / Down would move its selection)
        list.AddHandler(Avalonia.Input.InputElement.KeyDownEvent, (_, e) =>
        {
            bool ctrl = e.KeyModifiers.AsCtrl() == Avalonia.Input.KeyModifiers.Control, alt = e.KeyModifiers.AsCtrl() == Avalonia.Input.KeyModifiers.Alt;
            switch (e.Key)
            {
                case Avalonia.Input.Key.Enter: case Avalonia.Input.Key.Space when !ctrl: Edit(); break;
                case Avalonia.Input.Key.Insert: Insert(); break;
                case Avalonia.Input.Key.Delete: Delete(); break;
                case Avalonia.Input.Key.C when ctrl: Copy(); break;
                case Avalonia.Input.Key.X when ctrl: Cut(); break;
                case Avalonia.Input.Key.V when ctrl: Paste(); break;
                case Avalonia.Input.Key.D when ctrl: Duplicate(); break;
                case Avalonia.Input.Key.Z when ctrl: Back(undo, redo); break;
                case Avalonia.Input.Key.Y when ctrl: Back(redo, undo); break;
                case Avalonia.Input.Key.Up when alt: Move(-1); break;
                case Avalonia.Input.Key.Down when alt: Move(1); break;
                default: return;
            }
            e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        MenuItem Item(string text, Action a, string key = null) { var m = new MenuItem { Header = text, InputGesture = key == null ? null : SystemKeys.Gesture(key) }; m.Click += (_, _) => a(); return m; }
        list.ContextMenu = new ContextMenu
        {
            Items =
            {
                Item("Insert...", Insert, "Insert"), Item("Edit...", Edit, "Enter"), new Separator(),
                Item("Cut", Cut, "Ctrl+X"), Item("Copy", Copy, "Ctrl+C"), Item("Paste", Paste, "Ctrl+V"), Item("Duplicate", Duplicate, "Ctrl+D"), new Separator(),
                Item("Delete", Delete, "Delete"), new Separator(), Item("Up", () => Move(-1), "Alt+Up"), Item("Down", () => Move(1), "Alt+Down"), new Separator(),
                Item("Undo", () => Back(undo, redo), "Ctrl+Z"), Item("Redo", () => Back(redo, undo), "Ctrl+Y"),
            },
        };
        var buttons = EventWindow.Buttons(
            EventWindow.Action("Insert...", Insert, "A command above the line chosen (the last line: at the end) - a double click on it does the same"),
            EventWindow.Action("Edit...", Edit, "The line chosen's settings (a double click, Enter)"),
            EventWindow.Action("Cut", Cut), EventWindow.Action("Copy", Copy), EventWindow.Action("Paste", Paste, "The commands copied, above the line chosen"),
            EventWindow.Action("Duplicate", Duplicate, "The lines chosen again under them (Ctrl+D)"),
            EventWindow.Action("Delete", Delete, "The lines chosen (a block: with everything in it)"),
            EventWindow.Action("↑", () => Move(-1), "Up a line, into a block or out of it (Alt+Up; or drag the lines)"), EventWindow.Action("↓", () => Move(1), "Down a line (Alt+Down)"),
            EventWindow.Action("Undo", () => Back(undo, redo), "The last change in this list undone (Ctrl+Z; Ctrl+Y again)"));
        buttons.Margin = new Thickness(0, 8, 0, 0);
        var d = new DockPanel();
        DockPanel.SetDock(buttons, Dock.Bottom);
        d.Children.Add(buttons);
        d.Children.Add(new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = list, MinHeight = 200 });
        return d;
    }

    /// <summary>The self test's hands on the last list of commands made: its list, a drag of a line onto another.</summary>
    internal ListBox TestCommandListBox;
    internal Func<int, int, bool> TestCommandDrag;

    // the commands FitAnswers would delete (the answers taken away hold them)
    private static int AnswersLost(List<EventCommand> cmds, int at, EventCommand choices)
    {
        var (answers, end, whens) = Whens(cmds, at, choices);
        return whens.Count > answers ? end - whens[answers] - (whens.Count - answers) : 0;
    }

    private static (int Answers, int End, List<int> Whens) Whens(List<EventCommand> cmds, int at, EventCommand choices)
    {
        int answers = Math.Clamp((choices.T ?? "").Replace("\r", "").Split('\n').Skip(1).Count(s => s.Trim().Length > 0), 2, 3);
        int end = at + EventCommands.BlockLength(cmds, at) - 1;
        var whens = new List<int>();
        int depth = 0;
        for (int j = at + 1; j < end; j++)
        {
            if (EventCommands.Kind(cmds[j].Op)?.OpensBlock == true) depth++;
            else if (cmds[j].Op == "end") depth--;
            else if (depth == 0 && cmds[j].Op == "when") whens.Add(j);
        }
        return (answers, end, whens);
    }

    /// <summary>A question (the test answers it: <see cref="TestAnswer"/>); the button chosen, -1 closed.</summary>
    private Task<int> AskYesNo(Window owner, string title, string text, params string[] buttons) =>
        TestAnswer != null ? Task.FromResult(TestAnswer(title)) : Dialogs.Ask(owner, title, text, buttons);

    internal Func<string, int> TestAnswer;

    // the "when" parts of a choices block made to match its answers (2 or 3)
    private static void FitAnswers(List<EventCommand> cmds, int at, EventCommand choices)
    {
        var (answers, end, whens) = Whens(cmds, at, choices);
        if (whens.Count < answers) cmds.Insert(end, new EventCommand { Op = "when", N = new[] { 2 } });
        else if (whens.Count > answers)
        {
            int from = whens[answers];
            cmds.RemoveRange(from, end - from);
        }
    }

    // ---------------------------------------------------------------- a command's window

    private static readonly List<string> s_recentCommands = new();   // the commands put in last, the latest first

    /// <summary>
    /// A command to put in, in one window: at the left every command (the ones put in last first, then by group; a
    /// search by words), at the right the settings of the one chosen; OK (or a double click on it) puts it in.
    /// </summary>
    private async Task<List<EventCommand>> PickCommand(Window owner, ScriptEvent ev)
    {
        CommandKind k = null;
        List<EventCommand> made = null;
        List<int> n = null;
        var tb = new System.Runtime.CompilerServices.StrongBox<string>("");
        var win = new EventWindow("Event commands", "Choose a command at the left (each says what it does), then its settings", w =>
        {
            if (k == null) { w.Page("Its settings").Children.Add(EventWindow.Note("Choose a command at the left: its settings come here.")); w.OkCheck = () => "Choose a command first."; return; }
            if (k.Params.Length == 0 && k.TextLabel == null) { w.Page(k.Name).Children.Add(EventWindow.Note(k.Help + ". Nothing to set.")); w.OkCheck = null; return; }
            CommandSettings(w, made[0], k, ev, true, n, tb);
        }, 1) { Width = 1240, Height = 760 };

        var search = new TextBox { Name = "CommandSearch", Watermark = "Search a command", FontSize = 13 };
        var list = new ListBox { FontSize = 13.5 };
        bool filling = false;
        void Choose(string op)
        {
            k = EventCommands.Kind(op);
            made = EventCommands.Make(op);
            n = CommandNumbers(made[0], k);
            tb.Value = made[0].T ?? "";
            win.SetTitle(k.Name, k.Help);
            win.Rebuild();
        }
        void Fill()
        {
            filling = true;
            list.Items.Clear();
            string words = (search.Text ?? "").Trim();
            bool Hit(CommandKind c) => words.Length == 0 || c.Name.Contains(words, StringComparison.OrdinalIgnoreCase) || c.Help.Contains(words, StringComparison.OrdinalIgnoreCase) || c.Group.Contains(words, StringComparison.OrdinalIgnoreCase);
            void Head(string t) => list.Items.Add(new ListBoxItem { Content = t.ToUpperInvariant(), IsEnabled = false, FontSize = 11.5, Padding = new Thickness(6, 8, 6, 2), MinHeight = 0, Foreground = new SolidColorBrush(Color.Parse("#c9a96e")) });
            void Add(CommandKind c)
            {
                var it = new ListBoxItem { Content = c.Name, Tag = c.Op, Padding = new Thickness(14, 3, 6, 3), MinHeight = 0 };
                ToolTip.SetTip(it, c.Help);
                list.Items.Add(it);
                if (k?.Op == c.Op && list.SelectedItem == null) list.SelectedItem = it;
            }
            var recent = s_recentCommands.Select(EventCommands.Kind).Where(c => c != null && Hit(c)).ToList();
            if (recent.Count > 0) { Head("Put in last"); recent.ForEach(Add); }
            foreach (var group in EventCommands.Groups)
            {
                var inGroup = EventCommands.All.Where(c => c.Group == group && !c.SceneOnly && Hit(c)).ToList();
                if (inGroup.Count == 0) continue;
                Head(group);
                inGroup.ForEach(Add);
            }
            filling = false;
        }
        search.TextChanged += (_, _) => Fill();
        list.SelectionChanged += (_, _) => { if (!filling && list.SelectedItem is ListBoxItem { Tag: string op } && op != k?.Op) Choose(op); };
        list.DoubleTapped += (_, _) => { if (k != null && (k.Params.Length == 0 && k.TextLabel == null)) win.Accept(); };
        search.KeyDown += (_, e) =>
        {
            // Down into the list; Enter: the first command found
            if (e.Key == Avalonia.Input.Key.Down) { list.Focus(); e.Handled = true; }
            else if (e.Key == Avalonia.Input.Key.Enter && list.Items.OfType<ListBoxItem>().FirstOrDefault(i => i.Tag is string) is { Tag: string op }) { Choose(op); Fill(); e.Handled = true; }
        };
        Fill();
        var side = new DockPanel();
        DockPanel.SetDock(search, Dock.Top);
        search.Margin = new Thickness(0, 0, 0, 8);
        side.Children.Add(search);
        side.Children.Add(new Border { Classes = { "well" }, Child = list });
        win.Side = side;
        win.Opened += (_, _) => search.Focus();

        if (TestPickCommand != null)
        {
            string op = TestPickCommand();
            if (op == null) return null;
            Choose(op);
            if (k.Params.Length > 0 || k.TextLabel != null) { TestCommandWindow?.Invoke(win); if (!win.Ok) return null; }
        }
        else
        {
            await win.ShowDialog(owner);
            if (!win.Ok || k == null) return null;
        }
        KeepSettings(made[0], k, n, tb.Value);
        if (k.Op == "choices") FitAnswers(made, 0, made[0]);
        s_recentCommands.Remove(k.Op);
        s_recentCommands.Insert(0, k.Op);
        if (s_recentCommands.Count > 6) s_recentCommands.RemoveAt(6);
        return made;
    }

    /// <summary>The self test's hands: the command chosen, the command's window given to it.</summary>
    internal Func<string> TestPickCommand;
    internal Action<EventWindow> TestCommandWindow;

    /// <summary>A command's window: its numbers and text; OK keeps them in <paramref name="c"/>.</summary>
    private async Task<bool> EditCommand(Window owner, EventCommand c, ScriptEvent ev, bool fresh = false)
    {
        var k = EventCommands.Kind(c.Op);
        if (k == null) return false;
        var n = CommandNumbers(c, k);
        var tb = new System.Runtime.CompilerServices.StrongBox<string>(c.T ?? "");
        var win = new EventWindow(k.Name, k.Help, w => CommandSettings(w, c, k, ev, fresh, n, tb));
        if (TestCommandWindow != null) TestCommandWindow(win);
        else await win.ShowDialog(owner);
        if (!win.Ok) return false;
        KeepSettings(c, k, n, tb.Value);
        return true;
    }

    private static List<int> CommandNumbers(EventCommand c, CommandKind k)
    {
        var n = c.N.ToList();
        while (n.Count < Math.Max(k.Params.Length, 6)) n.Add(0);
        return n;
    }

    private static void KeepSettings(EventCommand c, CommandKind k, List<int> n, string text)
    {
        c.N = n.Take(Math.Max(k.Params.Length, c.Op is "if" ? 5 : c.Op is "variable" ? 6 : k.Params.Length)).ToArray();
        c.T = text;
    }

    /// <summary>A command's settings in a window (its numbers in <paramref name="n"/>, its text in <paramref name="tb"/>), the window's check at OK.</summary>
    private void CommandSettings(EventWindow w, EventCommand c, CommandKind k, ScriptEvent ev, bool fresh, List<int> n, System.Runtime.CompilerServices.StrongBox<string> tb)
    {
        var p = w.Page(k.Name);
        Control Field(int i, CommandParam prm)
        {
            if (prm.Kind is ParamKind.Switch or ParamKind.Variable) return NamePick(w, prm.Kind == ParamKind.Variable, n[i], v => n[i] = v);
            var list = Choices(prm.Kind);
            // a value the list has not (a deleted common event, a number from elsewhere): shown and kept as it is
            if (list is { Count: > 0 } && !list.Any(x => x.Item1 == n[i]))
            {
                if (EventCommands.Kind(c.Op) is { } kk && kk.Params.Length > i && fresh) n[i] = list[0].Item1;   // (a new command: the first)
                else list.Insert(0, (n[i], prm.Kind == ParamKind.Common ? $"{n[i]:D3}: (deleted)" : $"{n[i]} (not in the list)"));
            }
            if (list == null) return w.Number(n[i], prm.Min, prm.Max, v => n[i] = v);
            var box = w.Choice(list, n[i], v => n[i] = v);
            return prm.Kind switch
            {
                ParamKind.Sprite => WithFind(w, box, list, async v => await SpritePicture(v), "sprite"),
                ParamKind.Receipt => WithFind(w, box, list, async v => await ReceiptPicture(v), "item"),
                ParamKind.Sound => WithListen(box, list, false),
                ParamKind.Music => WithListen(box, list, true),
                _ => box,
            };
        }
        switch (c.Op)
        {
            case "if":
                p.Children.Add(EventWindow.Row("Condition", w.Choice(EventCommands.IfKinds.Select((s, i) => (i, s)), n[0], v => { n[0] = v; n[1] = v is 0 or 2 ? (v == 0 ? 1 : 0) : v == 12 ? -1 : v is 15 or 16 ? 1 : v == 20 && ev != null ? -1 : v == 20 ? RouteTargets(ev).FirstOrDefault(x => x.Item1 > 0).Item1 : 0; n[4] = 0; n[2] = v == 12 ? 0 : 1; n[3] = 0; }, true)));
                switch (n[0])
                {
                    case 0:
                        p.Children.Add(EventWindow.Row("Switch", NamePick(w, false, n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("Is", w.Choice(new[] { (1, "On"), (0, "Off") }, n[2], v => n[2] = v)));
                        break;
                    case 1:
                        p.Children.Add(EventWindow.Row("Variable", NamePick(w, true, n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("Compared", w.Choice(EventCommands.Compare.Select((s, i) => (i, s)), n[2], v => n[2] = v)));
                        p.Children.Add(EventWindow.Row("With", w.Choice(new[] { (0, "A number"), (1, "Another variable") }, n[4], v => { n[4] = v; n[3] = 0; }, true)));
                        p.Children.Add(n[4] != 0 ? EventWindow.Row("The variable", NamePick(w, true, n[3], v => n[3] = v)) : EventWindow.Row("The number", w.Number(n[3], -99999, 99999, v => n[3] = v)));
                        break;
                    case 2:
                        p.Children.Add(EventWindow.Row("Self switch", w.Choice(Choices(ParamKind.SelfSwitch), n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("Is", w.Choice(new[] { (1, "On"), (0, "Off") }, n[2], v => n[2] = v)));
                        break;
                    case 3: p.Children.Add(EventWindow.Row("Item", w.Choice(GameItemChoices(false), n[1], v => n[1] = v))); break;
                    case 4: p.Children.Add(EventWindow.Row("Rupees at least", w.Number(n[1], 0, 999, v => n[1] = v))); break;
                    case 5: p.Children.Add(EventWindow.Row("Eighths of a heart at least", w.Number(n[1], 0, 160, v => n[1] = v))); break;
                    case 6: p.Children.Add(EventWindow.Row("Answer", w.Choice(new[] { (0, "First"), (1, "Second"), (2, "Third") }, n[1], v => n[1] = v))); break;
                    case 7: p.Children.Add(EventWindow.Row("Faces", w.Choice(EventCommands.Facings.Select((s, i) => (i, s)), n[1], v => n[1] = v))); break;
                    case 8:
                        if (MapIndexOf(tb.Value) < 0) tb.Value = KeyOf(AllMapKeys()[MapIndex(tb.Value)].Item2);   // (shown is kept)
                        p.Children.Add(EventWindow.Row("Map", w.Choice(AllMapKeys(), MapIndex(tb.Value), v => tb.Value = KeyOf(AllMapKeys()[v].Item2))));
                        break;
                    case 9:
                        p.Children.Add(RoomRow(w, ev, tb.Value, v => tb.Value = v));
                        p.Children.Add(EventWindow.Row("Chest", w.Choice(ChestChoices, n[1], v => n[1] = v)));
                        break;
                    case 10: p.Children.Add(RoomRow(w, ev, tb.Value, v => tb.Value = v)); break;
                    case 11: p.Children.Add(EventWindow.Row("Step", w.Choice(EventCommands.StorySteps.Select((t, i) => (i, t)), n[1], v => n[1] = v))); break;
                    case 12:
                        p.Children.Add(EventWindow.Row("Dungeon", w.Choice(EventDungeonChoices, n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("What", w.Choice(EventCommands.DungeonItems.Select((t, i) => (i, t)), n[2], v => n[2] = v)));
                        break;
                    case 13: PrizeRows(w, p, n, 1); break;
                    case 16: p.Children.Add(EventWindow.Row("Button", w.Choice(Choices(ParamKind.Button).Skip(1), Math.Max(1, n[1]), v => n[1] = v), "Held by the player now")); break;
                    case 17:
                        p.Children.Add(EventWindow.Row("The timer", w.Choice(new[] { (0, "At most"), (1, "At least") }, n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("Seconds", w.Number(n[2], 0, 5999, v => n[2] = v), "Not true while the timer does not run"));
                        break;
                    case 18:
                        p.Children.Add(EventWindow.Row("Equipment", w.Choice(EventCommands.Equipment.Select((t, i) => (i, t)), n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("Level at least", w.Number(n[2], 0, 4, v => n[2] = v), "Sword 1-4 (fighter's, master, tempered, golden); shield 1-3; mail 1 green, 2 blue, 3 red"));
                        break;
                    case 19:
                        p.Children.Add(EventWindow.Row("Of", w.Choice(EventCommands.Counts.Select((t, i) => (i, t)), n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("At least", w.Number(n[2], 0, 999, v => n[2] = v), "Magic: 0-128"));
                        break;
                    case 20:
                        p.Children.Add(EventWindow.Row("Event", w.Choice(RouteTargets(ev).Where(x => x.Item1 != 0), n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("Faces", w.Choice(EventCommands.Ways.Select((t, i) => (i, t)), n[2], v => n[2] = v)));
                        break;
                    case 15: p.Children.Add(EventWindow.Row("At least", w.Number(Math.Max(1, n[1]), 1, 16, v => n[1] = v), "The game's and the events' enemies there now, alive")); break;
                    case 14:
                        p.Children.Add(EventWindow.Row("Of", w.Choice(new[] { (0, "Pendants"), (1, "Crystals") }, n[1], v => n[1] = v)));
                        p.Children.Add(EventWindow.Row("At least", w.Number(n[2], 0, 7, v => n[2] = v)));
                        break;
                }
                if (n[0] is 9 or 10 && string.IsNullOrEmpty(tb.Value)) tb.Value = DefaultRoom(ev);   // (shown is kept)
                break;
            case "musicfile":
                p.Children.Add(EventWindow.Row("The music", w.Choice(new[] { (0, "Play a file of the game data"), (1, "The game's music back") }, n[0], v => n[0] = v, true)));
                if (n[0] == 0)
                {
                    p.Children.Add(FileRow(w, "music", ".ogg|.mp3|.wav", "File", "(none)", "A music (.ogg, .mp3, .wav)", "Looping (an .ogg's loop point kept), instead of the game's music until The game's music back", tb.Value, v => tb.Value = v));
                    p.Children.Add(EventWindow.Note("The game's own music comes back with \"The game's music back\", or when the game file is left."));
                }
                break;
            case "soundfile":
                p.Children.Add(FileRow(w, "sounds", ".ogg|.mp3|.wav", "File", "(none)", "A sound (.ogg, .mp3, .wav)", "Played once, over the game's sounds", tb.Value, v => tb.Value = v));
                p.Children.Add(EventWindow.Row("Volume %", w.Number(n[0], 0, 100, v => n[0] = v)));
                p.Children.Add(EventWindow.Row("Side", w.Number(n[1], -100, 100, v => n[1] = v), "-100 left, 0 the middle, 100 right"));
                break;
            case "musicvolume":
                p.Children.Add(EventWindow.Row("Volume", w.Choice(new[] { (0, "Full"), (1, "Half (as in the game's houses)") }, n[0], v => n[0] = v)));
                break;
            case "picture":
                p.Children.Add(FileRow(w, "pictures", ".png", "Picture", "(none)", "A picture (PNG)", "A PNG of the game data, its transparent pixels left out", tb.Value, v => tb.Value = v));
                p.Children.Add(PicturePreview(tb.Value));
                p.Children.Add(EventWindow.Row("Number", w.Number(Math.Max(1, n[0]), 1, 50, v => n[0] = v), "A higher number is drawn over a lower; showing a number again replaces its picture"));
                p.Children.Add(EventWindow.Row("Its place is", w.Choice(new[] { (1, "Its middle"), (0, "Its top left corner") }, n[3], v => n[3] = v)));
                p.Children.Add(EventWindow.Row("X", w.Number(n[1], -512, 768, v => n[1] = v), "Screen pixels from the left (the middle: 128)"));
                p.Children.Add(EventWindow.Row("Y", w.Number(n[2], -512, 768, v => n[2] = v), "Screen pixels from the top (the middle: 112)"));
                p.Children.Add(EventWindow.Row("Opacity %", w.Number(n[4], 0, 100, v => n[4] = v)));
                p.Children.Add(EventWindow.Row("Zoom %", w.Number(n[5], 10, 400, v => n[5] = v)));
                break;
            case "balloon":
                p.Children.Add(EventWindow.Row("Over", w.Choice(RouteTargets(ev), n[0], v => n[0] = v)));
                p.Children.Add(EventWindow.Row("Icon", w.Choice(Choices(ParamKind.Balloon), n[1], v => n[1] = v)));
                p.Children.Add(EventWindow.Row("Wait until done", w.Choice(Choices(ParamKind.YesNo), n[2], v => n[2] = v), "About a second"));
                break;
            case "look":
                p.Children.Add(EventWindow.Row("Whose", w.Choice(RouteTargets(ev), n[0], v => n[0] = v, true)));
                if (n[0] == 0) p.Children.Add(LinkLookRow(w, tb.Value, v => tb.Value = v));
                else
                {
                    if (fresh && n[1] == 0) n[1] = (int)SpriteId.Elder;
                    p.Children.Add(EventWindow.Row("Sprite", w.Choice(Choices(ParamKind.Sprite), n[1], v => n[1] = v)));
                    p.Children.Add(EventWindow.Note("Its figure drawn as this sprite of the game until its page changes or Link comes into the map again (a figure of the event's own, not the game's sprite)."));
                }
                break;
            case "timer":
                p.Children.Add(EventWindow.Row("The timer", w.Choice(new[] { (0, "Start"), (1, "Stop") }, n[0], v => n[0] = v, true)));
                if (n[0] == 0) p.Children.Add(EventWindow.Row("Seconds", w.Number(n[1], 0, 5999, v => n[1] = v), "60: a minute"));
                p.Children.Add(EventWindow.Note("Counted down while Link plays (not in menus or texts), shown at the top of the screen; a conditional branch tests it (The timer)."));
                break;
            case "doors":
                p.Children.Add(EventWindow.Row("The doors", w.Choice(new[] { (0, "Open"), (1, "Close") }, n[0], v => n[0] = v)));
                p.Children.Add(EventWindow.Note("The room's shutter doors (the ones that close behind Link and open once its enemies are beaten), with the game's animation and sound. Only in a room."));
                break;
            case "tile":
            {
                string map = ev?.Map ?? OpenMapKey;
                int max = map != null && map.StartsWith("area") && int.TryParse(map[5..], System.Globalization.NumberStyles.HexNumber, null, out int ar) && MapCatalog.IsLarge(ar) ? 63 : 31;
                Control Pick(int ix, int iy, string what) => EventWindow.Action("Choose on the map...", async () =>
                {
                    var pic = await MapPictureOf(map);
                    if (pic == null) return;
                    var pw = new PlacePickWindow($"{what} - {map}", pic, 16, new PixelPoint(n[ix], n[iy]));
                    await pw.ShowDialog(w);
                    if (pw.Chosen is { } c2) { n[ix] = Math.Clamp(c2.X, 0, max); n[iy] = Math.Clamp(c2.Y, 0, max); w.Rebuild(); }
                }, "Click the tile on the map's picture");
                p.Children.Add(EventWindow.Head("The tile changed"));
                p.Children.Add(EventWindow.Row("X", w.Number(n[0], 0, max, v => n[0] = v), null, Pick(0, 1, "The tile changed")));
                p.Children.Add(EventWindow.Row("Y", w.Number(n[1], 0, max, v => n[1] = v)));
                p.Children.Add(EventWindow.Head("Made like the tile at"));
                p.Children.Add(EventWindow.Row("X", w.Number(n[2], 0, max, v => n[2] = v), null, Pick(2, 3, "Made like this tile")));
                p.Children.Add(EventWindow.Row("Y", w.Number(n[3], 0, max, v => n[3] = v)));
                p.Children.Add(EventWindow.Note("In this event's map, while Link is there: its look and what Link meets there (a wall, water, a hole...) taken from the other tile; kept in the game file. In a room: its lower layer."));
                break;
            }
            case "sprite":
            {
                // its place: the event's (-1), or a tile chosen on the map's picture
                string map = ev?.Map ?? OpenMapKey;
                int max = map != null && map.StartsWith("area") && int.TryParse(map[5..], System.Globalization.NumberStyles.HexNumber, null, out int sa) && MapCatalog.IsLarge(sa) ? 63 : 31;
                var at = EventWindow.Action("Choose on the map...", async () =>
                {
                    var pic = await MapPictureOf(map);
                    if (pic == null) return;
                    var pw = new PlacePickWindow($"Where it appears - {map}", pic, 16, new PixelPoint(Math.Max(0, n[1]), Math.Max(0, n[2])));
                    if (TestPlacePick != null) TestPlacePick(pw); else await pw.ShowDialog(w);
                    if (pw.Chosen is { } c2) { n[1] = Math.Clamp(c2.X, 0, max); n[2] = Math.Clamp(c2.Y, 0, max); w.Rebuild(); }
                }, "Click the tile on the map's picture");
                p.Children.Add(EventWindow.Row(k.Params[0].Label, Field(0, k.Params[0])));
                p.Children.Add(EventWindow.Row(k.Params[1].Label, Field(1, k.Params[1]), null, at));
                p.Children.Add(EventWindow.Row(k.Params[2].Label, Field(2, k.Params[2])));
                p.Children.Add(EventWindow.Row(k.Params[3].Label, Field(3, k.Params[3])));
                break;
            }
            case "chest":
                if (string.IsNullOrEmpty(tb.Value)) tb.Value = DefaultRoom(ev);
                p.Children.Add(RoomRow(w, ev, tb.Value, v => tb.Value = v));
                p.Children.Add(EventWindow.Row("Chest", w.Choice(ChestChoices, n[0], v => n[0] = v)));
                p.Children.Add(EventWindow.Row("It is", w.Choice(new[] { (1, "Opened (empty)"), (0, "Closed (full again)") }, n[1], v => n[1] = v)));
                break;
            case "boss":
                if (string.IsNullOrEmpty(tb.Value)) tb.Value = DefaultRoom(ev);
                p.Children.Add(RoomRow(w, ev, tb.Value, v => tb.Value = v));
                p.Children.Add(EventWindow.Row("The boss", w.Choice(new[] { (1, "Beaten (it does not come back)"), (0, "Not beaten") }, n[0], v => n[0] = v)));
                break;
            case "story":
                p.Children.Add(EventWindow.Row("Step", w.Choice(EventCommands.StorySteps.Select((t, i) => (i, t)), n[0], v => n[0] = v)));
                p.Children.Add(EventWindow.Note("What the game decides from it: the soldiers, the rain, the people's words, the map's marks..."));
                break;
            case "dungeonitem":
                p.Children.Add(EventWindow.Row("Dungeon", w.Choice(EventDungeonChoices, n[0], v => n[0] = v)));
                p.Children.Add(EventWindow.Row("What", w.Choice(EventCommands.DungeonItems.Select((t, i) => (i, t)), n[1], v => n[1] = v)));
                p.Children.Add(EventWindow.Row("", w.Choice(new[] { (1, "Give it"), (0, "Take it away") }, n[2], v => n[2] = v)));
                break;
            case "prize":
                PrizeRows(w, p, n, 0);
                p.Children.Add(EventWindow.Row("", w.Choice(new[] { (1, "Give it"), (0, "Take it away") }, n[2], v => n[2] = v)));
                break;
            case "variable":
                p.Children.Add(EventWindow.Row("First variable", Field(0, k.Params[0])));
                p.Children.Add(EventWindow.Row("Last variable", Field(1, k.Params[1])));
                p.Children.Add(EventWindow.Row("Operation", w.Choice(EventCommands.VarOps.Select((s, i) => (i, s)), n[2], v => n[2] = v)));
                p.Children.Add(EventWindow.Row("Operand", w.Choice(EventCommands.Operands.Select((s, i) => (i, s)), n[3], v => n[3] = v, true)));
                if (n[3] == 0) p.Children.Add(EventWindow.Row("Number", w.Number(n[4], -99999, 99999, v => n[4] = v)));
                if (n[3] == 1) p.Children.Add(EventWindow.Row("Variable", NamePick(w, true, n[4], v => n[4] = v)));
                if (n[3] == 2) { p.Children.Add(EventWindow.Row("From", w.Number(n[4], -99999, 99999, v => n[4] = v))); p.Children.Add(EventWindow.Row("To", w.Number(n[5], -99999, 99999, v => n[5] = v))); }
                break;
            case "transfer":
            {
                var tos = new List<(int, string)> { (0, "An area's tile"), (2, "A room's tile"), (1, "A room, through an entrance") };
                if (_project.Maps.Count > 0) tos.Insert(0, (3, "A tile of one of my maps"));
                var ownRooms = OwnRoomChoices;
                if (ownRooms.Count > 0) tos.Insert(_project.Maps.Count > 0 ? 1 : 0, (kMyRoom, "A tile in one of my dungeons, houses or caves"));
                int to = n[0] == 2 && _places.Room(n[1]) != null ? kMyRoom : n[0];   // (kept as "a room's tile")
                p.Children.Add(EventWindow.Row("To", w.Choice(tos, to, v =>
                {
                    n[1] = v == kMyRoom ? ownRooms[0].Item1 : v == 0 ? 0x2c : v == 2 ? 0x104 : v == 3 ? _project.Maps[0].Id : 0;
                    n[0] = v == kMyRoom ? 2 : v;
                    n[2] = n[3] = n[0] == 2 ? 8 : 16;
                }, true)));
                if (n[0] is 0 or 2 or 3)
                {
                    bool room = n[0] == 2, field = n[0] == 3;
                    int max = room ? 31 : 63, maxY = max;
                    if (field && _project.Map(n[1]) is { } fm) { max = fm.Width - 1; maxY = fm.Height - 1; }
                    p.Children.Add(field ? EventWindow.Row("Map", w.Choice(FieldChoices, n[1], v => n[1] = v, true))
                        : room ? EventWindow.Row("Room", w.Choice(to == kMyRoom ? ownRooms : RoomChoices, n[1], v => n[1] = v, true)) : EventWindow.Row("Area", w.Choice(AreaChoices, n[1], v => n[1] = v, true)));
                    var pick = EventWindow.Action("Choose on the map...", async () =>
                    {
                        var pic = await MapPictureOf(field ? EventBook.FieldKey(n[1]) : EventBook.MapKey(room, n[1]));
                        if (pic == null) return;
                        var pw = new PlacePickWindow("Where Link arrives", pic, 16, new PixelPoint(n[2], n[3]));
                        await pw.ShowDialog(w);
                        if (pw.Chosen is { } c2) { n[2] = Math.Clamp(c2.X, 0, max); n[3] = Math.Clamp(c2.Y, 0, maxY); w.Rebuild(); }
                    }, "Click the tile on the map's picture");
                    p.Children.Add(EventWindow.Row("Tile x", w.Number(Math.Min(n[2], max), 0, max, v => n[2] = v), "16 pixels from the map's left", pick));
                    p.Children.Add(EventWindow.Row("Tile y", w.Number(Math.Min(n[3], maxY), 0, maxY, v => n[3] = v), "Link's feet"));
                    if (room && to != kMyRoom) p.Children.Add(EventWindow.Note("Link comes in as through the game's door into that room nearest the tile (its dungeon, its music), standing on the tile."));
                }
                else p.Children.Add(EventWindow.Row("Entrance", w.Choice(EntranceChoicesNow, n[1], v => n[1] = v), "Link comes into its room as through that door (its arrival: the entrance's window)"));
                p.Children.Add(EventWindow.Row("Facing", w.Choice(new[] { (0, "As he is"), (1, "Up"), (2, "Down"), (3, "Left"), (4, "Right") }, n[4], v => n[4] = v)));
                p.Children.Add(EventWindow.Row("The screen", w.Choice(new[] { (0, "As the game goes (its iris into a room)"), (1, "Fades to black and back") }, n[5], v => n[5] = v)));
                break;
            }
            case "route":
            {
                var targets = RouteTargets(ev);
                if (!targets.Any(t => t.Item1 == n[0])) n[0] = targets[0].Item1;   // (shown is kept: a new command in a common event moves Link)
                p.Children.Add(EventWindow.Row("Who", w.Choice(targets, n[0], v => n[0] = v, true), "This event, Link, or another event of the map (its own figure: not one playing the game's behavior)"));
                p.Children.Add(w.Check("Over and over (until another route is given)", n[1] != 0, v => n[1] = v ? 1 : 0, true));
                p.Children.Add(w.Check("Skip a step a wall or Link blocks", n[2] != 0, v => n[2] = v ? 1 : 0));
                var waitBox = w.Check("Wait until the route is done", n[3] != 0 && n[1] == 0, v => n[3] = v ? 1 : 0);
                waitBox.IsEnabled = n[1] == 0;
                p.Children.Add(waitBox);
                var steps = EventRoute.Lines(tb.Value);
                var route = w.Page("Steps");
                route.Children.Add(RouteSteps(w, steps, n[0] == 0, () => tb.Value = string.Join("\n", steps)));
                break;
            }
            default:
                for (int i = 0; i < k.Params.Length; i++) p.Children.Add(EventWindow.Row(k.Params[i].Label, Field(i, k.Params[i])));
                break;
        }
        if (k.TextLabel != null && c.Op != "route")
        {
            p.Children.Add(EventWindow.Head(k.TextLabel));
            if (c.Op == "text")
            {
                // the text, the buttons that put a command in, its pages in the game's box as it is written
                var preview = new StackPanel { Spacing = 8 };
                var box = w.Text(tb.Value, v => { tb.Value = v; _ = TextBoxPreview.Show(preview, v); }, k.TextLines);
                box.FontFamily = new FontFamily("Consolas, Menlo, monospace");
                p.Children.Add(box);
                p.Children.Add(EventWindow.Head("Put in"));
                p.Children.Add(TextBoxPreview.Buttons(cmd => TextBoxPreview.Insert(box, cmd), true));
                p.Children.Add(EventWindow.Head("In the game's text box"));
                p.Children.Add(preview);
                p.Children.Add(EventWindow.Note("Without [2], [3] or [Scroll] the text is laid out in lines by itself; each three lines the box waits for a button, then its lines move up, as in the game. [Var 12]: variable 12's number when it shows."));
                _ = TextBoxPreview.Show(preview, tb.Value);
                TestTextPreview = preview;
            }
            else p.Children.Add(w.Text(tb.Value, v => tb.Value = v, k.TextLines));
            if (c.Op == "choices") p.Children.Add(EventWindow.Note("The first line asks; the next two or three are the answers (each with its commands: When ...). [Var 12] in a line: variable 12's number when it shows."));
        }
        w.OkCheck = () => c.Op == "text" && _texts?.Check(System.Text.RegularExpressions.Regex.Replace(tb.Value ?? "", @"\[Var \d+\]", "0")) is { } why ? why : null;
    }

    private List<(int, string)> AllMapKeys()
    {
        var l = new List<(int, string)>();
        foreach (int a in Enumerable.Range(0, 0x80).Concat(MapCatalog.SpecialAreas)) l.Add((l.Count, $"{MapCatalog.AreaName(a)}  ({EventBook.MapKey(false, a)})"));
        for (int r = 0; r < MapCatalog.RoomCount; r++) l.Add((l.Count, $"{MapCatalog.Title(r)}  ({EventBook.MapKey(true, r)})"));
        foreach (var m in _project.Maps) l.Add((l.Count, $"{m.Name}  ({EventBook.FieldKey(m.Id)})"));
        return l;
    }

    private int MapIndexOf(string key) => string.IsNullOrEmpty(key) ? -1 : AllMapKeys().FindIndex(x => x.Item2.EndsWith($"({key})"));
    private int MapIndex(string key) => Math.Max(0, MapIndexOf(key));
    private static string KeyOf(string line) => line.Split("  (")[^1].TrimEnd(')');

    // ---------------------------------------------------------------- switches, variables, common events

    /// <summary>The switches' or variables' list, RPG Maker's way: their numbers by twenties, each named, and where each is used.</summary>
    public async Task EditNames(bool variables = false)
    {
        var before = Begin(variables ? "Change the variables' names" : "Change the switches' names", new[] { "book" }, MapNode.None);
        var names = variables ? _book.Variables : _book.Switches;
        var w = new NamePickWindow(variables ? "Variable" : "Switch", names, 1, n => UsesOf(variables, n), manage: true);
        if (TestNameWindow != null) TestNameWindow(w); else await w.ShowDialog(this);
        if (w.Chosen != 0) End(before); else await Revert(before);
    }

    /// <summary>The self test's hand on the switches' or variables' list.</summary>
    internal Action<NamePickWindow> TestNameWindow;

    /// <summary>
    /// The common events, RPG Maker's database's way: their list at the left (New, Delete), the one chosen at the right
    /// (its name, how it runs - called by a command, or on its own while a switch is on - and its commands).
    /// </summary>
    public async Task EditCommonEvents(Window owner = null)
    {
        var before = Begin("Change the common events", new[] { "book" }, MapNode.None);
        int chosen = _book.Common.Count > 0 ? 0 : -1;
        var w = new EventWindow("Common events", "Commands any event can call, or that run on their own while a switch is on", win =>
        {
            var list = new ListBox { FontSize = 13.5, Background = new SolidColorBrush(Color.Parse("#150d12")) };
            foreach (var c in _book.Common) list.Items.Add(new ListBoxItem { Content = $"{c.Id:D3}: {c.Name}", Padding = new Thickness(8, 4) });
            list.SelectedIndex = chosen;
            list.SelectionChanged += (_, _) => { if (list.SelectedIndex >= 0 && list.SelectedIndex != chosen) { chosen = list.SelectedIndex; win.Rebuild(); } };
            var buttons = EventWindow.Buttons(
                EventWindow.Action("New", () =>
                {
                    _book.Common.Add(new CommonEvent { Id = _book.NewCommonId(), Name = "Common event" });
                    chosen = _book.Common.Count - 1;
                    win.Rebuild();
                }, "A new common event"),
                EventWindow.Action("Delete", () => { if (chosen >= 0) { _book.Common.RemoveAt(chosen); chosen = Math.Min(chosen, _book.Common.Count - 1); win.Rebuild(); } }, "The common event chosen"));
            var leftDock = new DockPanel { Width = 300 };
            DockPanel.SetDock(buttons, Dock.Bottom);
            buttons.Margin = new Thickness(0, 8, 0, 0);
            leftDock.Children.Add(buttons);
            leftDock.Children.Add(new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = list });
            var left = Box("Common events", leftDock, fill: true);
            Control right;
            if (chosen < 0) right = Box("Common event", EventWindow.Note("No common event yet: New makes one."));
            else
            {
                var c = _book.Common[chosen];
                var head = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 10) };
                head.Children.Add(EventWindow.Row("Name", win.Text(c.Name, v => { c.Name = v; if (list.Items[chosen] is ListBoxItem li) li.Content = $"{c.Id:D3}: {v}"; })));
                head.Children.Add(EventWindow.Row("Runs", win.Choice(new[] { ((int)EventTrigger.Call, "Only when a command calls it"), ((int)EventTrigger.Autorun, "Autorun while the switch is on (Link held)"),
                    ((int)EventTrigger.Parallel, "Parallel process while the switch is on"), ((int)EventTrigger.Scene, "When a scene of the game's story happens") }, (int)c.Trigger, v => c.Trigger = (EventTrigger)v, true)));
                if (c.Trigger == EventTrigger.Scene)
                    head.Children.Add(EventWindow.Row("Scene", ScenePick(win, () => c.Scene, v => c.Scene = v, c.Commands)));
                else if (c.Trigger != EventTrigger.Call)
                    head.Children.Add(EventWindow.Row("Switch", NamePick(win, false, c.Switch, v => c.Switch = v)));
                var d = new DockPanel();
                DockPanel.SetDock(head, Dock.Top);
                d.Children.Add(head);
                d.Children.Add(CommandList(win, c.Commands, null));
                right = Box($"Common event {c.Id:D3}", d, fill: true);
            }
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,14,*"), Margin = new Thickness(18, 0, 18, 0) };
            g.Children.Add(left);
            Grid.SetColumn(right, 2);
            g.Children.Add(right);
            return g;
        });
        AskBeforeClosing(w);
        w.OkCheck = WarnOnce(() => string.Join(" ", _book.Common.Select(c => Problems(c.Commands, $"{c.Id:D3}: {c.Name}", c.Trigger)).Where(x => x != null)));
        if (TestPropertiesWindow != null) TestPropertiesWindow(w); else await w.ShowDialog(owner ?? this);
        if (w.Ok) End(before); else await Revert(before);
        if (_open != null) await LoadEvents(_open);
    }

    internal EventBook BookModel => _book;
    internal object TestNewScript(int x, int y) => NewScript(x, y);
    /// <summary>The self test's eyes: the last text window's preview of the game's box.</summary>
    internal StackPanel TestTextPreview;
    internal object TestNewQuick(string kind, int x, int y) => NewQuick(kind, x, y);

    // ---------------------------------------------------------------- quick events (RPG Maker's: made in one click, ready to change)

    internal static readonly (string Kind, string Name)[] QuickEvents =
    {
        ("person", "a person who talks"), ("sign", "a sign to read"), ("chest", "a chest (an item, once)"), ("door", "a door to elsewhere"),
    };

    /// <summary>
    /// A quick event: a person (a villager walking about, A: its text), a sign (unseen, A facing it: its text), a chest
    /// (A: the chest's sound and an item held up, once - its second page, after self switch A, only says it is empty),
    /// a door (Link walking onto it: the door's sound and a transfer, to change to the place it leads to).
    /// </summary>
    private object NewQuick(string kind, int x, int y)
    {
        var e = new ScriptEvent { Id = _book.NewEventId(), Map = OpenMapKey, X = x, Y = y };
        MakeQuick(e, kind, _open.Kind == MapKind.Room, _open.Id);
        _book.Events.Add(e);
        return new ScriptRef(e.Id);
    }

    /// <summary>A quick event's name and pages (<paramref name="room"/>: its map is a room, <paramref name="mapId"/> its id).</summary>
    internal static void MakeQuick(ScriptEvent e, string kind, bool room, int mapId)
    {
        int x = e.X, y = e.Y;
        EventCommand Cmd(string op, string text, params int[] n) => new() { Op = op, N = n, T = text ?? "" };
        switch (kind)
        {
            case "person":
                e.Name = "Person";
                e.Pages[0] = new EventPage { Sprite = (int)SpriteId.KakarikoAdult, GameBehavior = false, Move = EventMove.Random, Speed = 1, Trigger = EventTrigger.Action,
                    Commands = { Cmd("text", "Hello! What a fine day\nfor an adventure.") } };
                break;
            case "sign":
                e.Name = "Sign";
                e.Pages[0] = new EventPage { Trigger = EventTrigger.Action, Commands = { Cmd("text", "The sign says...") } };
                break;
            case "chest":
                e.Name = "Chest";
                e.Pages[0] = new EventPage { Sprite = (int)SpriteId.PurpleChest, GameBehavior = false, Stepping = false, Trigger = EventTrigger.Action,
                    Commands = { Cmd("sound", null, (int)SoundEffect.ChestOpen), Cmd("item", null, 0x35), Cmd("selfswitch", null, 0, 1) } };
                e.Pages.Add(new EventPage { SelfSwitch = "A", Sprite = (int)SpriteId.PurpleChest, GameBehavior = false, Stepping = false, Trigger = EventTrigger.Action,
                    Commands = { Cmd("text", "It is empty.") } });
                break;
            default:
                e.Name = "Door";
                e.Pages[0] = new EventPage { Trigger = EventTrigger.Touch,
                    Commands = { Cmd("sound", null, (int)SoundEffect.DoorOpen), Cmd("transfer", null, room ? 2 : 0, mapId, x, Math.Min(y + 2, room ? 31 : 63), 2, 1) } };
                break;
        }
    }
}

