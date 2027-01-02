using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// "Find a tool" in the title bar (Ctrl+K): every menu line, tab, tool, option, thing to place, page of the database, topic of the
/// guide and map by its name, by what it does, by the name it had before and by the words of other editors. Enter does it.
/// </summary>
public sealed partial class MainWindow
{
    internal sealed record Finding(string Name, string Where, string Detail, Func<Task> Run, int Rank = 0, string Keys = null)
    {
        internal string Words { get; init; } = "";
        internal string[] NameWords, MoreWords, DetailWords;
    }

    /// <summary>Other words for a tool: what it was called before, what other programs call it, what people ask for.</summary>
    internal static readonly Dictionary<string, string> OtherWords = new()
    {
        ["Tiles"] = "stamp tileset tab palette chipset stamps tile paint",
        ["Terrain"] = "paint autotile brushes nature landscape",
        ["Buildings"] = "build construction house castle",
        ["Events"] = "place events sprites objects entities actors npc enemy",
        ["Generate"] = "generator generators random procedural automatic",
        ["Add a tileset"] = "import png chipset tilesheet second third several more own custom picture graphics",
        ["Walls and water of a tileset"] = "passage passability passable collision solid blocked walkable walk through type property attribute",
        ["Tiles of the whole game"] = "other area map library borrow all",
        ["Recent tiles"] = "last used history favorites",
        ["Make a stamp"] = "brush template prefab pattern multi several tiles block object",
        ["Stretchable piece"] = "construction kit nine patch slice fence carpet resize",
        ["Put copies side by side"] = "space copies spacing repeat",
        ["Link walks behind it"] = "depth priority foreground overlap star behind roof treetop over above",
        ["Random tiles"] = "variation scatter mix",
        ["Auto edges (3 × 3)"] = "autotile corners border grow",
        ["Scratchpad"] = "scratch canvas board sketch test",
        ["Keep for events"] = "event object change map area",
        ["Layers"] = "layer parallax overlay extra numbered visible hide show lock",
        ["Allowed: Vanilla"] = "native only original style authoring",
        ["Allowed: Vanilla+"] = "native plus composite style authoring",
        ["Allowed: All tiles"] = "expanded everything custom style authoring",
        ["Replace all equal tiles"] = "swap change every same exchange substitute",
        ["Pick a tile from the map"] = "eyedropper pipette sample copy take dropper",
        ["Mirror the chosen tiles left and right"] = "flip horizontal turn rotate reverse stamp",
        ["Mirror the chosen tiles top and bottom"] = "flip vertical turn rotate reverse stamp",
        ["Fill"] = "bucket flood paint pour",
        ["Rectangle"] = "box square area",
        ["Ellipse"] = "circle oval round",
        ["Pencil"] = "draw brush pen paint stamp",
        ["Eraser"] = "erase delete remove clear rubber",
        ["Select"] = "marquee cursor arrow move inspect choose region",
        ["Auto-edge brush"] = "autotile terrain brush wang corners",
        ["Blend brush"] = "surface soft transition",
        ["Ground layer"] = "lower layer bottom background",
        ["Upper layer (above Link)"] = "top over foreground overhead star",
        ["Grid"] = "lines raster",
        ["Zoom in"] = "bigger magnify scale",
        ["The whole map"] = "fit zoom all",
        ["Where Link can walk (tile types)"] = "passage passability collision solid walls blocked types",
        ["Where each door leads"] = "links warps teleports exits connections",
        ["New map"] = "create add area screen room field",
        ["Duplicate this map"] = "copy clone same map",
        ["Map properties"] = "resize size width height dimensions music weather dark light settings name background",
        ["Move everything on the map"] = "shift offset scroll",
        ["Go to a map"] = "open browse find map list",
        ["Put maps side by side"] = "arrange connect join neighbors world scrolling edge border",
        ["Draw dungeon"] = "sketch rooms floors",
        ["Test play"] = "run playtest start debug try launch game",
        ["Play from here"] = "test here start position spawn",
        ["Link's start"] = "start position spawn player begin",
        ["Check my game for problems"] = "errors validate bugs warnings broken issues test",
        ["Share my game"] = "export publish release build mod zip send upload package",
        ["Export this map"] = "share save file",
        ["Import a map or events"] = "load add open file",
        ["Copy events to another map"] = "paste move duplicate clipboard",
        ["Find on the maps"] = "search where used locate",
        ["Save as new game data"] = "export assets",
        ["Go back to an earlier save"] = "backup restore recover version lost",
        ["Switches"] = "flags booleans on off",
        ["Variables"] = "numbers counters values",
        ["Common events"] = "functions scripts shared global",
        ["Database"] = "sprites enemies items settings data",
        ["Resources"] = "assets files import music sounds",
        ["Game texts"] = "dialog dialogue messages strings language translate",
        ["Keys"] = "shortcuts hotkeys keyboard controls",
        ["Guided tour"] = "tutorial help introduction",
        ["Hands-on walkthroughs"] = "tutorial lessons learn",
        ["Editor guide"] = "help manual documentation learn",
        ["Inspector"] = "properties settings details side panel",
        ["Reset workspace layout"] = "panels windows default lost missing broken dock",
        ["Save this layout as"] = "workspace dock panels arrangement windows",
        ["Hide panels"] = "map focus full screen map alone bigger",
        ["Let every panel slide away"] = "auto-hide autohide unpin dock",
        ["Pin every panel"] = "dock fix keep open",
        ["Swap left and right"] = "dock side panels mirror",
        ["Interface size"] = "text bigger font scale dpi",
        ["Look"] = "theme skin colors dark light",
        ["World Overview"] = "overworld world map all maps",
        ["Dungeon Overview"] = "floors rooms plan levels",
        ["Story"] = "campaign quest chapters progress goals",
        ["Enemies"] = "enemy enemys monsters mobs foes sprites baddies",
        ["People"] = "npc villagers characters persons",
        ["Traps"] = "hazards spikes",
        ["Secrets"] = "hidden pots bushes under rocks rupees hearts",
        ["Everything"] = "browse sprites all objects",
        ["Person"] = "npc who talks talk speaks dialogue villager character",
        ["Message or sign"] = "text read board signpost",
        ["Treasure chest"] = "item reward loot",
        ["Door or travel"] = "warp teleport transfer exit entrance portal stairs cave another map link travel",
        ["Enemy encounter"] = "battle fight boss monster",
        ["Blank event"] = "new event empty script trigger",
        ["Path"] = "dirt road way trail",
        ["Lake"] = "water river pond sea",
        ["Cliff"] = "mountain ledge rock wall",
        ["Hills / ramps"] = "mountain height slope stairs",
        ["Bridges"] = "bridge tunnel crossing",
        ["Grove"] = "trees forest wood",
        ["Meadow"] = "grass flowers plants",
        ["Generate: Village"] = "town houses city",
        ["Generate: World"] = "continent overworld many maps",
        ["Generate: Dungeon"] = "rooms floors keys",
        ["Generate: Whole map"] = "terrain field landscape",
        ["Generate: Part of the map"] = "wilderness area region",
        ["Generate: Enemies and people"] = "encounters populate",
        ["Generate: Clean up edges"] = "polish",
        ["Database: Tilesets"] = "passage collision own chipset",
        ["Database: Enemies"] = "health damage ai behavior",
        ["Attack planner"] = "attacks ai fight pattern bullets projectiles shots phases stages boss behavior timeline combat how it fights here",
        ["Ready attacks and plans"] = "gallery presets templates examples attack library shared plan",
        ["Try an enemy in the game"] = "test fight boss arena trial attack",
        ["Database: Music"] = "songs tracks",
        ["Database: Sounds"] = "effects sfx",
        ["Database: Colours"] = "palette colors",
    };

    // what somebody new wants first; shown before anything is typed
    private static readonly string[] kFirstFindings = { "New map", "Add a tileset", "Enemies", "Person", "Door or travel", "Walls and water of a tileset", "Test play", "Check my game for problems", "Share my game", "Editor guide" };

    private readonly Button _findButton = new() { Name = "FindTool", Classes = { "flat" }, Padding = new Thickness(9, 2), MinHeight = 24, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0) };
    private readonly Popup _findPopup = new() { Placement = PlacementMode.BottomEdgeAlignedLeft, IsLightDismissEnabled = true, VerticalOffset = 3 };
    private readonly TextBox _findText = new() { Name = "FindToolText", PlaceholderText = "What do you want to do?" };
    private readonly StackPanel _findRows = new() { Name = "FindToolResults", Spacing = 1 };
    private readonly List<Finding> _findings = new(), _findShown = new();
    private int _findAt;

    private Control FindToolBox()
    {
        _findButton.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 7,
            Children =
            {
                Ui.Icon(Ui.Search, 13, Ui.Muted),
                new TextBlock { Text = "Find a tool…", FontSize = 12, Foreground = Ui.Muted, MinWidth = 84, VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = "Ctrl+K", FontSize = 11, Foreground = Ui.Muted, Opacity = .8, VerticalAlignment = VerticalAlignment.Center },
            },
        };
        _findButton.Background = Ui.Island;
        ToolTip.SetTip(_findButton, "Type what you want to do and press Enter. It also knows old names and the words of other editors (Ctrl+K)");
        AutomationProperties.SetName(_findButton, "Find a tool (Ctrl+K)");
        AutomationProperties.SetName(_findText, "Find a tool");
        _findButton.Click += (_, _) => OpenFindTool();
        _findPopup.PlacementTarget = _findButton;
        _findPopup.Child = new Border
        {
            Background = Ui.Island, BorderBrush = Ui.Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Width = 500,
            Child = new StackPanel { Spacing = 6, Children = { _findText, _findRows } },
        };
        _findText.TextChanged += (_, _) => ShowFindings();
        _findText.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape || e.Key == Key.K && e.KeyModifiers.AsCtrl() == KeyModifiers.Control) { _findPopup.IsOpen = false; e.Handled = true; }
            else if (e.Key is Key.Down or Key.Up && _findShown.Count > 0) { _findAt = (_findAt + (e.Key == Key.Down ? 1 : _findShown.Count - 1)) % _findShown.Count; MarkFinding(); e.Handled = true; }
            else if (e.Key == Key.Enter) { if (_findAt < _findShown.Count) Found(_findShown[_findAt]); else OpenGuideAt(_findText.Text); e.Handled = true; }
        }, RoutingStrategies.Tunnel);
        return new Panel { Children = { _findButton, _findPopup } };
    }

    internal void OpenFindTool()
    {
        if (_open == null || TourShown || _painting || _picking) return;
        if (_findPopup.IsOpen) { _findPopup.IsOpen = false; return; }
        Avalonia.Controls.Documents.TextElement.SetFontFamily(_findPopup.Child, FontFamily);   // (a popup does not take the window's)
        FillFindings();
        _findText.Text = "";
        ShowFindings();
        _findPopup.IsOpen = true;
        Dispatcher.UIThread.Post(() => _findText.Focus(), DispatcherPriority.Loaded);
    }

    private void ShowFindings()
    {
        string query = (_findText.Text ?? "").Trim();
        _findShown.Clear();
        _findShown.AddRange(query.Length == 0 ? kFirstFindings.Select(n => _findings.FirstOrDefault(f => f.Name == n)).Where(f => f != null) : Find(_findings, query).Take(10).Select(x => x.Found));
        _findRows.Children.Clear();
        if (_findShown.Count == 0)
        {
            var guide = new Button { Name = "FindInGuide", Content = "Look for it in the guide", Classes = { "flat" }, Padding = new Thickness(8, 4) };
            guide.Click += (_, _) => OpenGuideAt(query);
            _findRows.Children.Add(new TextBlock { Text = "Nothing found. Try one short word, such as wall, door or music.", Foreground = Ui.Muted, Margin = new Thickness(6, 4), TextWrapping = TextWrapping.Wrap });
            _findRows.Children.Add(guide);
        }
        foreach (var f in _findShown)
        {
            var found = f;
            var name = new TextBlock { Text = f.Name, FontSize = 13, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            string also = query.Length > 0 ? CalledAlso(f, query) : null;
            var where = new TextBlock { Text = (also != null ? $"also “{also}”  ·  " : "") + f.Where + (f.Keys != null ? "  ·  " + f.Keys : ""), FontSize = 11.5, FontWeight = FontWeight.Normal, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            var text = new StackPanel { Children = { new DockPanel { Children = { Docked(where, Dock.Right), name } } } };
            if (!string.IsNullOrEmpty(f.Detail)) text.Children.Add(new TextBlock { Text = f.Detail, FontSize = 11.5, FontWeight = FontWeight.Normal, Foreground = Ui.Muted, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap });
            var row = new Button { Content = text, Classes = { "flat" }, Padding = new Thickness(8, 4), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Focusable = false };
            AutomationProperties.SetName(row, f.Name);
            row.Click += (_, _) => Found(found);
            _findRows.Children.Add(row);
        }
        _findAt = 0;
        MarkFinding();
    }

    private void MarkFinding()
    {
        for (int i = 0; i < _findShown.Count; i++) ((Button)_findRows.Children[i]).Background = i == _findAt ? Ui.Line : Brushes.Transparent;
    }

    internal Task FindAction = Task.CompletedTask;
    private void Found(Finding f)
    {
        _findPopup.IsOpen = false;
        FindAction = Run();
        async Task Run()
        {
            try { await f.Run(); }
            catch (Exception e) { _state.Text = e.Message; }
        }
    }

    private void OpenGuideAt(string words)
    {
        _findPopup.IsOpen = false;
        OpenGuide(home: string.IsNullOrWhiteSpace(words));
        _guideFind?.Invoke(words?.Trim() ?? "");
    }

    // ---------------------------------------------------------------- the search

    // (words that say nothing of what is meant, and verbs that fit everything)
    private static readonly HashSet<string> s_noWords = new("a an the how do does did i to my me of in on at for with can could is are be it its this that one some and or what where when which into from as by please".Split(' '));
    private static readonly HashSet<string> s_weakWords = new("make add create put place use change edit set want need get new open go show tool tools map maps link game".Split(' '));

    private static string[] WordsOf(string s)
    {
        var l = new List<string>();
        var b = new System.Text.StringBuilder();
        foreach (char c in (s ?? "").ToLowerInvariant() + " ")
            if (char.IsLetterOrDigit(c) || c == '+') b.Append(c);
            else if (c is '\'' or '’') { }
            else if (b.Length > 0) { l.Add(b.ToString()); b.Clear(); }
        return l.ToArray();
    }

    /// <summary>What fits the words typed, the best first.</summary>
    internal static IEnumerable<(Finding Found, double Score)> Find(IEnumerable<Finding> all, string query)
    {
        var words = WordsOf(query).Where(w => !s_noWords.Contains(w)).Distinct().ToArray();
        if (words.Length == 0) words = WordsOf(query);
        bool anyStrong = words.Any(w => !s_weakWords.Contains(w));
        var exact = Look(false);
        // (a word nobody knows: perhaps a letter is wrong)
        return exact.Count > 0 && exact[0].Hits >= words.Count(w => !anyStrong || !s_weakWords.Contains(w)) ? exact.Select(x => (x.Found, x.Score)) : Look(true).Select(x => (x.Found, x.Score));

        List<(Finding Found, int Hits, double Score)> Look(bool typos)
        {
            var l = new List<(Finding Found, int Hits, double Score)>();
            foreach (var f in all)
            {
                int hits = 0;
                double score = f.Rank - f.Name.Length * .03;
                foreach (string w in words)
                {
                    double s = Fits(f, w, typos, out _);
                    bool weak = anyStrong && s_weakWords.Contains(w);
                    if (s > 0 && !weak) hits++;
                    score += weak ? s * .35 : s;
                }
                if (hits > 0) l.Add((f, hits, score));
            }
            return l.OrderByDescending(x => x.Hits).ThenByDescending(x => x.Score).ToList();
        }
    }

    private static double Fits(Finding f, string word, bool typos, out string other)
    {
        other = null;
        double best = 0;
        string bare = word.Length > 3 && word.EndsWith('s') ? word[..^1] : word;
        bool Typo(string a, string b) => typos && a.Length >= 4 && Math.Abs(a.Length - b.Length) <= 1 && Distance(a, b) <= (a.Length >= 8 ? 2 : 1);
        foreach (string n in f.NameWords)
        {
            double s = n == word ? 12 : n == bare || n == bare + "s" ? 11.5 : n.StartsWith(bare) && bare.Length > 1 ? 9 : bare.Length >= 4 && n.Contains(bare) ? 5 : Typo(word, n) ? 6 : 0;
            if (s > best) best = s;
        }
        foreach (string n in f.MoreWords)
        {
            double s = n == word ? 10 : n == bare || n == bare + "s" ? 9.5 : n.StartsWith(bare) && bare.Length > 2 ? 6 : Typo(word, n) ? 5 : 0;
            if (s > best) { best = s; other = n; }
        }
        foreach (string n in f.DetailWords)
        {
            double s = n == word || n == bare || n == bare + "s" ? 3 : bare.Length >= 4 && n.StartsWith(bare) ? 2 : 0;
            if (s > best) { best = s; other = null; }
        }
        return best;
    }

    // how many letters apart two words are (two letters changed over count as one)
    private static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
            {
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
        return d[a.Length, b.Length];
    }

    // the word by which it was found when its name does not say so ("stamp": Tiles)
    private static string CalledAlso(Finding f, string query)
    {
        foreach (string w in WordsOf(query))
            if (!s_noWords.Contains(w) && !s_weakWords.Contains(w) && Fits(f, w, true, out string other) >= 5 && other != null) return other;
        return null;
    }

    // ---------------------------------------------------------------- everything there is to find

    internal IReadOnlyList<Finding> Findings { get { FillFindings(); return _findings; } }

    private void FillFindings()
    {
        _findings.Clear();
        void Add(string name, string where, string detail, Func<Task> run, int rank = 0, string keys = null)
        {
            string words = OtherWords.GetValueOrDefault(name, "");
            _findings.Add(new Finding(name, where, detail, run, rank, keys) { Words = words, NameWords = WordsOf(name), MoreWords = WordsOf(words), DetailWords = WordsOf(detail) });
        }
        static string Tip(Control c) => ToolTip.GetTip(c) as string;
        Task Do(Action a) { a(); return Task.CompletedTask; }

        // ---- the tabs and what is in them
        foreach (var (button, name, mode) in new[] { (StampMode, "Tiles", 0), (PaintMode, "Terrain", 1), (BuildMode, "Buildings", 3), (EventMode, "Events", 4), (GenerateMode, "Generate", 2) })
            Add(name == "Terrain" ? TerrainTabName : name, "Tab above the map", Tip(button), () => ToMode(mode), 4);
        Add("Add a tileset", "Tiles", "Your own picture (PNG), another tileset of this project, or the tiles of any area of the game", async () => { if (await InTiles()) await AddTilesetWindow(); }, 3);
        Add("Walls and water of a tileset", "Tiles", "What each tile of your own tileset is: ground, wall, water, hole", () => InTiles("Walls and water", "Choose the tab of your own tileset first: the button is above its tiles. The game's own tiles have their types already."), 2);
        Add("Recent tiles", "Tiles", "The tiles you used last", async () => { if (await InTiles()) { PaletteTab = "recent"; BuildPalette(); } }, 1);
        foreach (var (name, detail) in new[]
        {
            ("Tiles of the whole game", "Look for a tile in every area"), ("Make a stamp", "Several tiles you put down as one, such as a tree or a house front"),
            ("Stretchable piece", "A fence, a wall or a carpet of any size from a few tiles"), ("Put copies side by side", "A stamp is repeated edge to edge while you drag"),
            ("Link walks behind it", "He goes behind what you draw, such as a tree top or a roof"), ("Random tiles", "Each place gets one of the chosen tiles by chance"),
            ("Auto edges (3 × 3)", "Pencil and rectangle set the edges and corners of a 3 × 3 block"), ("Scratchpad", "A free place to try tiles out and put a stamp together"),
            ("Keep for events", "An event can put the chosen tiles on the map later: an opened gate, a bridge"), ("Layers", "Add a layer, hide it, lock it, choose whether Link is above or below it"),
        })
            Add(name, name == "Layers" ? "Above the map" : "Above the map, in Tiles", detail, () => InTiles(name), 1);
        foreach (var (button, name) in new[] { (_vanillaStyle, "Vanilla"), (_nativePlusStyle, "Vanilla+"), (_expandedStyle, "All tiles") })
            Add("Allowed: " + name, "Above the map", Tip(button), () => Do(() => Press(button)));
        Add("Replace all equal tiles", "Fill, with Shift", "Choose the new tile, then Shift+click one of the old ones on the map", async () => { if (!await InTiles()) return; SetTool(PaintTool.Fill); _state.Text = "Choose the new tile, then hold Shift and click one of the old ones on the map."; }, 2, "G");
        foreach (var (key, name, detail) in new[]
        {
            ("Dirt path", "Path", "Draw a path; its edges are set for you"), ("Lake", "Lake", "Draw water with its shore"), ("Cliff", "Cliff", "Draw a cliff with its edges and corners"), ("Grove", "Grove", "Draw a group of trees"),
            ("Meadow", "Meadow", "Draw grass and flowers"), ("Hills & ramps", "Hills / ramps", "Draw high ground and the ways up"), ("Bridges & tunnels", "Bridges", "A bridge or a tunnel from one side to the other"), ("Waterfalls", "Waterfall", "Water that falls down a cliff"), ("Blend biomes", "Regions", "The ground of a land, such as swamp or desert, with soft edges"),
        })
            Add(name, "Terrain", detail, async () =>
            {
                if (!await ToTab(1)) return;
                if (Shapes?.CanPick(key) == true) Shapes.PickBrush(key); else _state.Text = $"{name} cannot be drawn on this map.";
            }, 1);
        foreach (var (key, name, detail) in new[]
        {
            ("Terrain", "Whole map", "Hills, water, paths and plants for all of this map"), ("Wilderness", "Part of the map", "The same inside a shape you draw"), ("Encounters", "Enemies and people", "Put groups of enemies and some people on the map"),
            ("Polish field", "Clean up edges", "Draw the edges of shores, paths and cliffs again"), ("Village", "Village", "Houses with or without rooms inside"), ("World", "World", "Many outside maps that join each other"),
            ("Dungeon", "Dungeon", "Floors, rooms, keys and locks"), ("Cave", "Cave", "Draw its passages and its entrance"),
        })
            Add("Generate: " + name, "Generate", detail, async () =>
            {
                if (!await ToTab(2)) return;
                if (GeneratorButtons.TryGetValue(key, out var b) && b.IsEnabled) Press(b); else _state.Text = "This needs an outside map of your own with its ground layer chosen.";
            });
        foreach (string category in PlacementCategoriesForMap())
        {
            string name = category switch { "All sprites" => "Everything", "Events & rewards" => "Events & items", "Room objects" => "Objects", _ => category };
            Add(name, "Events: put on the map", category == "Secrets" ? "What a pot, a bush or a rock hides" : category == "All sprites" ? "Every sprite, with pictures and a search" : category == "Events & rewards" ? "Chests, doors, signs, switches" : "Choose one from the pictures, then click the map",
                async () => { if (await ToTab(4)) OpenPlacementPalette(category); }, 2);
        }
        for (int i = 0; i <= QuickEvents.Length; i++)
        {
            int preset = i;
            var (title, detail, _) = EventPreset(i == 0 ? "blank" : QuickEvents[i - 1].Kind);
            Add(title, "Events: put on the map", detail, async () => { if (await ToTab(4)) BeginEventPlacement(preset); }, 2);
        }
        Add("Play from here", "Right-click on the map", "Right-click the place on the map, then Play from here", () => Do(() => _state.Text = "Right-click the place on the map, then choose Play from here."), 1);
        Add("Link's start", "Right-click on the map", "Right-click a place on one of your own maps, then Set Link's start here", () => Do(() => _state.Text = "Right-click a place on one of your own maps, then choose Set Link's start here."), 1);
        Add("Copy events to another map", "Ctrl+C, then Ctrl+V", "Select them in Events, copy, open the other map and paste", async () => { if (await ToTab(4)) { InspectMode(); _state.Text = "Drag over the events, press Ctrl+C, open the other map and press Ctrl+V."; } }, 1);
        if (_open.Kind == MapKind.Field) Add("Duplicate this map", "Right-click a map in the list", "A second map with the same tiles", () => Do(() => { ShowEditor(); CopyField(_open.Id); }), 1);

        // ---- the pages
        foreach (var (button, name) in new[] { (OverviewTab, "World Overview"), (DungeonTab, "Dungeon Overview"), (_storyTab, "Story") })
            Add(name, "Page", Tip(button), () => Do(() => Press(button)), 2);

        // ---- the menus
        if (_tourTargets["menu"] is Menu menu)
            foreach (var top in menu.Items.OfType<MenuItem>())
            {
                if (top.Header is "_Layout") FillLayoutMenu(top.Items);
                string title = Plain(top.Header);
                void Walk(MenuItem into, string under)
                {
                    foreach (var item in into.Items.OfType<MenuItem>())
                    {
                        string name = Plain(item.Header);
                        if (item.Items.Count > 0) { Walk(item, name.Split("  ")[0]); continue; }
                        if (!item.IsEnabled || !item.IsVisible) continue;
                        string full = under == null ? name : $"{under}: {name}";
                        if (_findings.Any(f => f.Name == full && f.Where != "Page")) continue;   // (the same line in two menus)
                        var line = item;
                        bool draws = title == "Draw" && !name.Contains("layer") && name != "Events";
                        Add(full, under == null ? $"Menu {title}" : $"Menu {title} › {under}", Tip(item), async () =>
                        {
                            if (title != "Help" && title != "Layout") ShowEditor();
                            if (draws && !await InTiles()) return;
                            line.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                        }, 1, item.InputGesture?.ToString().Replace("OemPlus", "+").Replace("OemMinus", "-"));
                    }
                }
                Walk(top, null);
                if (title == "View") { Add("Interface size", "Menu View", "Texts and buttons bigger or smaller", () => Do(() => OpenLine(top, "Interface size"))); Add("Look", "Menu View", "The editor's colors and background", () => Do(() => OpenLine(top, "Look"))); }
            }

        // ---- the database, the guide, the maps
        foreach (var (name, help) in DatabaseWindow.CategoryNames)
            Add("Database: " + name, "Database", help, () => EditDatabase(name, 0), -2);
        foreach (var (name, detail) in new[]
        {
            ("Attack planner", "When an enemy strikes, shoots, jumps and rests, as a timeline. Choose the enemy, then Give it attacks…"),
            ("Ready attacks and plans", "The gallery of the attack planner: single attacks, whole plans, and your own"),
            ("Try an enemy in the game", "Starts the game with it alone in front of Link. Choose the enemy, then Try it in the game"),
        })
            Add(name, "Database › Enemies › Attacks", detail, () => EditDatabase("Attacks", 0), 1);
        foreach (var lesson in GuideLessons)
        {
            var l = lesson;
            Add(l.Title, "Guide › " + SectionName(l.Section), l.Intro, () => Do(() => OpenGuideAt(l.Title)), -6);
        }
        void Each(IEnumerable<MapNode> nodes)
        {
            foreach (var n in nodes)
            {
                var node = n;
                if (n.Kind is MapKind.Field or MapKind.Area or MapKind.Room) Add(n.Name, n.Parent is { Name.Length: > 0 } p ? "Map in " + p.Name : "Map", null, async () => { ShowEditor(); Select(node); await Open(node); }, -4);
                Each(n.Children);
            }
        }
        Each(Maps);

        static string Plain(object header) => (header as string ?? "").Replace("__", "\u0001").Replace("_", "").Replace("\u0001", "_").TrimEnd('.', '…').Trim();
        static void OpenLine(MenuItem top, string sub)
        {
            top.Open();
            top.Items.OfType<MenuItem>().FirstOrDefault(i => i.Header as string == sub)?.Open();
        }
    }

    // a button pressed as if by the mouse (a switch turns first)
    private static void Press(Button b)
    {
        if (!b.IsEnabled) return;
        if (b is ToggleButton t) t.IsChecked = t is CheckBox ? t.IsChecked != true : true;
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private async Task ToMode(int mode) => await ToTab(mode);

    /// <summary>To a tab above the map, from any page. False: it cannot be opened here, or the author stays with a draft.</summary>
    private async Task<bool> ToTab(int mode)
    {
        ShowEditor();
        var tab = mode switch { 0 => StampMode, 1 => PaintMode, 2 => GenerateMode, 3 => BuildMode, _ => EventMode };
        if (!tab.IsEnabled) { _state.Text = $"{AutomationProperties.GetName(tab)} cannot be used on this map."; return false; }
        if (tab.IsChecked == true && (mode != 2 || GeneratorsOpen)) return true;
        SwitchWorkspace(mode);
        await WorkspaceSwitch;
        return tab.IsChecked == true;
    }

    // to the tab Tiles; with a name: the button or the switch of that name above the map pressed there
    private async Task<bool> InTiles(string press = null, string why = null)
    {
        if (!await ToTab(0)) return false;
        if (press == null) return true;
        var found = Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(this).OfType<Button>().Concat(_stampToolRow.Children.OfType<Button>()).Where(b => b != _findButton)
            .FirstOrDefault(b => (b.Content as string ?? (b.Content as Panel)?.Children.OfType<TextBlock>().FirstOrDefault()?.Text ?? "").StartsWith(press, StringComparison.Ordinal));
        if (found is { IsEnabled: true }) { Press(found); return true; }
        _state.Text = why ?? $"{press} cannot be used on this map or layer.";
        return false;
    }

    internal TextBox FindToolText => _findText;
    internal Button FindToolButton => _findButton;
    internal IReadOnlyList<Finding> FindingsShown => _findShown;
    internal bool FindToolOpen => _findPopup.IsOpen;
}
