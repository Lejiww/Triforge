using Triforge.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;
using Triforge.Modding;
using BookKind = Triforge.Modding.PlaceKind;

namespace Triforge.Editor.Views;

/// <summary>
/// RPG Maker's map tree, at the left of the window: the project's own folder (its name) with its folders and maps,
/// and for the real game the game's maps in their folders. A click opens a map, the arrow opens a folder; the right
/// click: New map, New folder, Rename, Copy, Delete (the project's own), Open and Copy into my maps (the game's);
/// the project's maps and folders are dragged into another folder. "+ New map" below. The window of a new map is
/// also the window of a map's properties (RPG Maker's "Map properties"): its name, folder, size in tiles, the game
/// area its tiles come from, its music, its weather.
/// </summary>
public sealed partial class MainWindow
{
    private readonly StackPanel _treeRows = new();
    private readonly HashSet<string> _treeOpen = new() { "own:0" };
    private readonly List<(MapNode Node, Border Row)> _rowsShown = new();
    private MapNode _treeDragNode, _dropOn;
    private Point _treeDragFrom;
    private bool _treeDragging;

    /// <summary>The game areas a new map's tiles are most often taken from (cards with pictures; any other in the list).</summary>
    private static readonly int[] kLookCards = { 0x2c, 0x18, 0x03, 0x00, 0x30, 0x35, 0x5e, 0x58, 0x43 };

    private static string OpenKeyOf(MapNode n) => n.OwnFolder ? "own:" + n.Id : n.Place != 0 ? $"place:{n.Place}:{(IsPlaceRow(n) ? "" : n.Name)}" : "game:" + n.Path;

    private Control MapsPanel()
    {
        var head = new TextBlock { Text = "MAPS", FontSize = 11.5, FontWeight = FontWeight.Bold, Foreground = Ui.Gold, Margin = new Thickness(14, 12, 0, 6) };
        var scroll = new ScrollViewer { Content = _treeRows, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(6, 0, 6, 6) };
        var newMap = new Button { Content = "+ New map", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        ToolTip.SetTip(newMap, "A new map of your own: its size, its tiles, its music (in the folder chosen)");
        newMap.Click += (_, _) => _ = NewMapWindow(FolderOfChoice());
        var newFolder = Ui.IconButton(Ui.Layers, null, "A new folder of maps", () => NewFolder(FolderOfChoice()));
        var bottom = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6, Margin = new Thickness(8) };
        bottom.Children.Add(newMap);
        Grid.SetColumn(newFolder, 1);
        bottom.Children.Add(newFolder);
        _treeRows.PointerMoved += TreeDragMoved;
        _treeRows.PointerReleased += TreeDragReleased;
        var panel = new DockPanel { Background = Ui.Island };
        panel.Children.Add(Docked(head, Dock.Top));
        panel.Children.Add(Docked(new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 0), Child = bottom }, Dock.Bottom));
        panel.Children.Add(scroll);
        _tourTargets["tree"] = panel;
        return panel;
    }

    /// <summary>The project's folder new things go into: the open map's (one of the project's), else the top.</summary>
    private int FolderOfChoice() => _open?.Kind == MapKind.Field ? _project.Map(_open.Id)?.Folder ?? 0
        : _open is { Place: not 0 } && _places.Place(_open.Place) is { } p ? FolderOf(p) : 0;

    /// <summary>The tree's rows drawn again (the folders open, the map open lit, the changed ones dotted).</summary>
    private void RefreshTree()
    {
        _treeRows.Children.Clear();
        _rowsShown.Clear();
        // the project's own folder first in a project begun empty, last in the real game
        var order = EmptyProject ? Maps.OrderBy(n => n.OwnFolder ? 0 : 1) : Maps.OrderBy(n => n.OwnFolder ? 1 : 0);
        foreach (var n in order) AddRows(n, 0);
    }

    private void AddRows(MapNode n, int depth)
    {
        bool folder = n.Kind == MapKind.Folder;
        if (folder && !n.OwnFolder && !All(n).Any(c => c.Kind != MapKind.Folder)) return;   // (an empty project: the game's folders with nothing made)
        bool open = folder && _treeOpen.Contains(OpenKeyOf(n));
        bool lit = _open != null && n.Kind == _open.Kind && n.Id == _open.Id && !folder;
        var ink = lit ? Ui.GoldInk : Ui.Cream;
        var line = new DockPanel { LastChildFill = true };
        var arrow = new TextBlock { Text = folder ? (open ? "▾" : "▸") : "", Width = 14, Foreground = lit ? Ui.GoldInk : Ui.Muted, VerticalAlignment = VerticalAlignment.Center };
        line.Children.Add(Docked(arrow, Dock.Left));
        var sign = new TextBlock { Text = folder ? "📁" : n.Kind == MapKind.Field ? "🌿" : n.Kind == MapKind.Room ? "▫" : "▪", Width = 20, FontSize = 12, Foreground = folder ? Ui.Gold : ink, VerticalAlignment = VerticalAlignment.Center };
        line.Children.Add(Docked(sign, Dock.Left));
        if (n.Kind == MapKind.Field && _project.Map(n.Id) is { } m)
            line.Children.Add(Docked(new TextBlock { Text = $"{m.Width}×{m.Height}", FontSize = 11, Foreground = lit ? Ui.GoldInk : Ui.Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 2, 0) }, Dock.Right));
        line.Children.Add(new TextBlock { Text = n.Label, Foreground = ink, FontWeight = lit || n.OwnFolder && n.Id == 0 ? FontWeight.SemiBold : FontWeight.Normal, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, FontSize = 13 });
        var row = new Border
        {
            Child = line, Padding = new Thickness(6 + depth * 14, 4, 6, 4), CornerRadius = new CornerRadius(7), Cursor = new Cursor(StandardCursorType.Hand),
            Background = lit ? Ui.Gold : Brushes.Transparent, Margin = new Thickness(0, 1),
        };
        ToolTip.SetTip(row, IsPlaceRow(n) ? $"{n.Name} (right click: rename, delete; drag it into a folder)" : n.Kind == MapKind.Field ? $"{n.Name} (right click: properties, copy, delete; drag it into a folder)" : folder ? n.Name : n.Path);
        row.PointerEntered += (_, _) => { if (!lit && _dropOn != n) row.Background = Ui.Island; };
        row.PointerExited += (_, _) => { if (!lit && _dropOn != n) row.Background = Brushes.Transparent; };
        row.PointerPressed += (_, e) =>
        {
            var pt = e.GetCurrentPoint(row);
            if (pt.Properties.IsRightButtonPressed) { TreeMenu(n, row); e.Handled = true; return; }
            if (!pt.Properties.IsLeftButtonPressed) return;
            if (e.ClickCount == 2 && n.Kind == MapKind.Field) { _ = FieldProperties(n.Id); e.Handled = true; return; }
            TreeClick(n);
            if (n.OwnFolder && n.Id != 0 || n.Kind == MapKind.Field || IsPlaceRow(n)) { _treeDragNode = n; _treeDragFrom = e.GetPosition(_treeRows); _treeDragging = false; }
            e.Handled = true;
        };
        _treeRows.Children.Add(row);
        _rowsShown.Add((n, row));
        if (open) foreach (var c in n.Children) AddRows(c, depth + 1);
    }

    /// <summary>A row clicked: a folder opened or closed, a map opened.</summary>
    private void TreeClick(MapNode n)
    {
        if (n.Kind == MapKind.Folder)
        {
            string k = OpenKeyOf(n);
            if (!_treeOpen.Remove(k)) _treeOpen.Add(k);
            RefreshTree();
            return;
        }
        Select(n);
    }

    /// <summary>The folders of the map open shown opened (the map's row in view).</summary>
    private void ShowInTree(MapNode n)
    {
        for (var p = n?.Parent; p != null; p = p.Parent) _treeOpen.Add(OpenKeyOf(p));
        RefreshTree();
        var row = _rowsShown.FirstOrDefault(r => r.Node == n).Row;
        row?.BringIntoView();
    }

    // ---------------------------------------------------------------- the right click

    private List<Control> _lastTreeItems = new();

    private void TreeMenu(MapNode n, Control at)
    {
        var items = TreeItems(n);
        LastMenu = items.OfType<MenuItem>().Select(i => (string)i.Header).ToList();
        _lastMenuItems = items;
        if (SelfTesting) return;
        var menu = new ContextMenu();
        foreach (var i in items) menu.Items.Add(i);
        menu.Open(at);
    }

    internal List<Control> TreeItems(MapNode n)
    {
        var l = new List<Control>();
        void Item(string header, Action a, bool on = true)
        {
            var i = new MenuItem { Header = header, IsEnabled = on };
            i.Click += (_, _) => a();
            l.Add(i);
        }
        if (n.Kind == MapKind.Field)
        {
            int folder = _project.Map(n.Id)?.Folder ?? 0;
            Item("Open", () => Select(n));
            Item("Map properties…", () => _ = FieldProperties(n.Id));
            Item("Shift map…", () => _ = OpenThen(n, ShiftMapAsk));
            l.Add(new Separator());
            Item("New map…", () => _ = NewMapWindow(folder));
            Item("New folder", () => NewFolder(folder));
            l.Add(new Separator());
            Item("Rename…", () => _ = RenameNode(n));
            Item("Copy", () => CopyField(n.Id));
            Item("Delete", () => _ = DeleteNode(n));
        }
        else if (n.OwnFolder)
        {
            Item("New map…", () => _ = NewMapWindow(n.Id));
            Item("New folder", () => NewFolder(n.Id));
            l.Add(new Separator());
            Item(n.Id == 0 ? "Rename the project…" : "Rename…", () => _ = RenameNode(n));
            if (n.Id != 0) Item("Delete", () => _ = DeleteNode(n));
        }
        else if (IsPlaceRow(n))
        {
            Item("New map…", () => _ = NewMapWindow(FolderOf(_places.Place(n.Place))));
            l.Add(new Separator());
            Item("Rename…", () => _ = RenameNode(n));
            Item("Delete", () => _ = DeleteNode(n));
        }
        else if (n.Kind == MapKind.Folder)
        {
            Item(_treeOpen.Contains(OpenKeyOf(n)) ? "Close" : "Open", () => TreeClick(n));
        }
        else
        {
            Item("Open", () => Select(n));
            Item("Map properties…", () => _ = OpenThen(n, EditProperties));
            Item("Map details…", () => _ = OpenThen(n, () => { OpenInspector(SideTab.Map); return Task.CompletedTask; }));
            if (n.Kind == MapKind.Area) Item("Shift map…", () => _ = OpenThen(n, ShiftMapAsk));
            l.Add(new Separator());
            if (n.Kind == MapKind.Area && n.Id < 0x80) Item("Copy into my maps", () => CopyArea(n.Id));
            Item("New map…", () => _ = NewMapWindow(FolderOfChoice()));
        }
        return l;
    }

    /// <summary>A map opened (if it is not), then something done on it (a menu of the tree's).</summary>
    private async Task OpenThen(MapNode n, Func<Task> then)
    {
        if (_open != n) await Open(n);
        if (_open == n) await then();
    }
    private Task OpenThen(MapNode n, Func<Task<bool>> then) => OpenThen(n, async () => { await then(); });

    // ---------------------------------------------------------------- dragging a map or a folder

    private void TreeDragMoved(object sender, PointerEventArgs e)
    {
        if (_treeDragNode == null) return;
        var p = e.GetPosition(_treeRows);
        if (!_treeDragging && Math.Abs(p.Y - _treeDragFrom.Y) + Math.Abs(p.X - _treeDragFrom.X) < 6) return;
        _treeDragging = true;
        var over = RowAt(p.Y);
        var target = DropFolder(over);
        if (target == _dropOn) return;
        if (_dropOn != null) PaintRow(_dropOn, false);
        _dropOn = target;
        if (_dropOn != null) PaintRow(_dropOn, true);
    }

    private void TreeDragReleased(object sender, PointerReleasedEventArgs e)
    {
        var node = _treeDragNode;
        _treeDragNode = null;
        if (!_treeDragging || node == null) { _dropOn = null; return; }
        _treeDragging = false;
        var to = _dropOn;
        _dropOn = null;
        if (to != null) MoveNode(node, to.Id); else RefreshTree();
    }

    private MapNode RowAt(double y) => _rowsShown.FirstOrDefault(r => r.Row.Bounds.Top <= y && y < r.Row.Bounds.Bottom).Node;

    // the project's folder a row stands for (a map: its own folder); null: none of the project's
    private MapNode DropFolder(MapNode over)
    {
        while (over is { OwnFolder: false }) over = over.Parent;   // (a map, a place, a floor, a room: the folder it is in)
        return over;
    }

    private void PaintRow(MapNode n, bool on)
    {
        var row = _rowsShown.FirstOrDefault(r => r.Node == n).Row;
        if (row != null) row.Background = on ? Ui.Sel : Brushes.Transparent;
    }

    // ---------------------------------------------------------------- the tree's commands

    /// <summary>A map or a folder of the project's moved into another folder (never into itself).</summary>
    internal void MoveNode(MapNode n, int folder)
    {
        if (n.Kind == MapKind.Field)
        {
            if (_project.Map(n.Id) is not { } m || m.Folder == folder) { RefreshTree(); return; }
            var step = Begin($"Move {m.Name}", new[] { "world" }, MapNode.None, session: false);
            m.Folder = folder;
            End(step);
        }
        else if (IsPlaceRow(n))
        {
            if (_places.Place(n.Place) is not { } p || FolderOf(p) == folder) { RefreshTree(); return; }
            var step = Begin($"Move {p.Name}", new[] { "rooms" }, MapNode.None, session: false);
            p.Folder = folder;
            End(step);
        }
        else if (n.OwnFolder && _project.Folder(n.Id) is { } f)
        {
            for (int p = folder; p != 0; p = _project.Folder(p)?.Parent ?? 0)
                if (p == f.Id) { _state.Text = "A folder cannot go into itself."; RefreshTree(); return; }
            if (f.Parent == folder) { RefreshTree(); return; }
            var step = Begin($"Move {f.Name}", new[] { "world" }, MapNode.None, session: false);
            f.Parent = folder;
            End(step);
        }
        _treeOpen.Add("own:" + folder);
        FieldsInTree();
        _state.Text = $"\"{n.Name}\" moved into {(folder == 0 ? OwnRoot?.Name : _project.Folder(folder)?.Name)}.";
    }

    internal int NewFolder(int parent)
    {
        var step = Begin("New folder", new[] { "world" }, MapNode.None, session: false);
        var f = _project.AddFolder(NewName("New folder", _project.Folders.Select(x => x.Name)), parent);
        End(step);
        _treeOpen.Add("own:" + parent);
        _treeOpen.Add("own:" + f.Id);
        FieldsInTree();
        if (!SelfTesting && OwnRoot != null && Find(new[] { OwnRoot }, MapKind.Folder, f.Id) is { } node && node.OwnFolder) _ = RenameNode(node);
        return f.Id;
    }

    private static string NewName(string start, IEnumerable<string> taken)
    {
        var set = taken.ToHashSet();
        if (!set.Contains(start)) return start;
        for (int k = 2; ; k++) if (!set.Contains($"{start} {k}")) return $"{start} {k}";
    }

    internal async Task RenameNode(MapNode n)
    {
        string now = n.OwnFolder && n.Id == 0 ? _project.Name ?? n.Name : n.Name;
        string name = TestRenameAnswer ?? await Dialogs.AskText(this, n.Kind == MapKind.Field ? "Rename the map" : IsPlaceRow(n) ? "Rename the place" : n.Id == 0 ? "Rename the project" : "Rename the folder", "Its name:", now, "Rename");
        if (string.IsNullOrWhiteSpace(name) || name.Trim() == now) return;
        name = name.Trim();
        if (IsPlaceRow(n)) { RenamePlace(n.Place, name); return; }
        var step = Begin($"Rename {now}", new[] { "world" }, MapNode.None, session: false);
        if (n.Kind == MapKind.Field && _project.Map(n.Id) is { } m) m.Name = name;
        else if (n.OwnFolder && n.Id == 0) _project.Name = name;
        else if (_project.Folder(n.Id) is { } f) f.Name = name;
        End(step);
        FieldsInTree();
        if (_open?.Kind == MapKind.Field && _open.Id == n.Id) { _mapName.Text = _where.Text = name; }
    }

    internal string TestRenameAnswer;

    /// <summary>A copy of a project's map (its tiles, its look, its music; not its events), beside it.</summary>
    internal int CopyField(int id)
    {
        if (_project.Map(id) is not { } m) return -1;
        SyncWorldTiles();
        var step = Begin($"Copy {m.Name}", new[] { "world" }, MapNode.None, session: false);
        var c = _project.AddMap(NewName(m.Name + " (copy)", _project.Maps.Select(x => x.Name)), m.Folder, m.Width, m.Height, m.Look, 0);
        c.Tiles = m.Tiles; c.Music = m.Music; c.Weather = m.Weather; c.Tileset = m.Tileset; c.Own = m.Own;
        End(step);
        FieldsInTree();
        if (Find(Maps, MapKind.Field, c.Id) is { } node) { Select(node); ShowInTree(node); }
        _state.Text = $"\"{c.Name}\" made (Ctrl+Z takes it back).";
        return c.Id;
    }

    /// <summary>A game area copied as a map of the project's own (its tiles, its look): to change without touching the game's.</summary>
    internal int CopyArea(int area)
    {
        var tiles = _work.TryGetValue(area, out var t) ? t : _maps.Tiles(area, MapCatalog.IsLarge(area));
        int h = tiles.GetLength(0), w = tiles.GetLength(1);
        var step = Begin($"Copy {MapCatalog.AreaName(area)}", new[] { "world" }, MapNode.None, session: false);
        var m = _project.AddMap(NewName(MapCatalog.AreaName(area), _project.Maps.Select(x => x.Name)), 0, w, h, area, 0);
        m.SetTiles(tiles.Cast<int>().ToArray());
        End(step);
        _treeOpen.Add("own:0");
        FieldsInTree();
        if (Find(Maps, MapKind.Field, m.Id) is { } node) { Select(node); ShowInTree(node); }
        _state.Text = $"\"{m.Name}\" is a map of your own now: the game's area stays as it is.";
        return m.Id;
    }

    /// <summary>A map of the project's deleted (its events too), or a folder and all in it; asked first.</summary>
    internal async Task DeleteNode(MapNode n)
    {
        if (IsPlaceRow(n))
        {
            int rooms = _places.Rooms.Count(r => r.Place == n.Place);
            if (!SelfTesting && await Dialogs.Ask(this, "Delete", $"Delete \"{n.Name}\" and its {rooms} room(s)? (Ctrl+Z brings it back.)", "Delete", "Cancel") != 0) return;
            DeletePlace(n.Place);
            return;
        }
        var maps = n.Kind == MapKind.Field ? new List<int> { n.Id } : All(n).Where(c => c.Kind == MapKind.Field).Select(c => c.Id).ToList();
        var folders = n.Kind == MapKind.Field ? new List<int>() : All(n).Where(c => c.OwnFolder).Select(c => c.Id).Append(n.Id).ToList();
        var keys = maps.Select(EventBook.FieldKey).ToHashSet();
        int events = _book.Events.Count(e => keys.Contains(e.Map));
        var places = n.Kind == MapKind.Field ? new() : All(n).Where(IsPlaceRow).Select(c => _places.Place(c.Place)).Where(p => p != null).ToList();
        string what = n.Kind == MapKind.Field ? $"\"{n.Name}\"" : $"the folder \"{n.Name}\", its {maps.Count} map(s){(places.Count > 0 ? $" and its {places.Count} dungeon(s), house(s) or cave(s)" : "")}";
        if (!SelfTesting && await Dialogs.Ask(this, "Delete", $"Delete {what}{(events > 0 ? $" and the {events} event(s) on it" : "")}? (Ctrl+Z brings it back.)", "Delete", "Cancel") != 0) return;
        var step = Begin($"Delete {n.Name}", places.Count > 0 ? new[] { "world", "book", "rooms" } : new[] { "world", "book" }, MapNode.None, session: false);
        foreach (var p in places) DropPlace(p);
        _project.Maps.RemoveAll(m => maps.Contains(m.Id));
        _project.Folders.RemoveAll(f => folders.Contains(f.Id));
        _book.Events.RemoveAll(e => keys.Contains(e.Map));
        if (_project.Start is { Room: null } s && maps.Contains(s.Map)) _project.Start = null;
        foreach (int id in maps) { _work.Remove(FieldKey(id)); _upper.Remove(FieldKey(id)); _drawn.Remove((MapKind.Field, id)); _thumbs.Remove((MapKind.Field, id)); }
        End(step);
        bool wasOpen = _open?.Kind == MapKind.Field && maps.Contains(_open.Id) || _open is { Place: not 0 } && _places.Place(_open.Place) == null;
        if (places.Count > 0) { ClosePlan(); PlacesInTree(); } else FieldsInTree();
        if (wasOpen && (FirstField() ?? Find(Maps, MapKind.Area, 0x2c)) is { } other) Select(other);
        _state.Text = $"{what} deleted (Ctrl+Z brings it back).";
    }

    // ---------------------------------------------------------------- a new map, a map's properties

    /// <summary>A new map of the project's in a folder (the window), then made and opened.</summary>
    internal Task NewMapWindow(int folder) => MapWindow(null, folder);

    /// <summary>A map's properties (the same window).</summary>
    internal Task FieldProperties(int id) => _project.Map(id) is { } m ? MapWindow(m, m.Folder) : Task.CompletedTask;

    private Window _mapWindow;
    internal Window MapWindowShown => _mapWindow;

    private async Task MapWindow(BookMap edit, int folder)
    {
        bool isNew = edit == null;
        var w = new Window
        {
            Title = isNew ? "New map" : "Map properties", Width = 760, Height = 780, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
            Background = Ui.Bg,
        };
        var name = new TextBox { Text = edit?.Name ?? NewName("New map", _project.Maps.Select(x => x.Name)), MaxLength = 40 };
        // the folders, the project's own at the top
        var folderList = new List<(int Id, string Name)> { (0, OwnRoot?.Name ?? "My maps") };
        void AddFolders(int parent, string indent)
        {
            foreach (var f in _project.Folders.Where(f => f.Parent == parent)) { folderList.Add((f.Id, indent + f.Name)); AddFolders(f.Id, indent + "   "); }
        }
        AddFolders(0, "   ");
        var folderBox = Combo(folderList.Select(f => "📁 " + f.Name), Math.Max(0, folderList.FindIndex(f => f.Id == folder)));
        folderBox.Width = 220;
        var width = new NumericUpDown { Minimum = WorldBook.MinWidth, Maximum = WorldBook.MaxSize, Value = edit?.Width ?? 30, FormatString = "0", Width = 112 };
        var height = new NumericUpDown { Minimum = WorldBook.MinHeight, Maximum = WorldBook.MaxSize, Value = edit?.Height ?? 30, FormatString = "0", Width = 112 };
        var sizes = new WrapPanel();
        foreach (var (label, sw, sh) in new[] { ("One screen 16×15", 16, 15), ("30×30", 30, 30), ("Like the game 32×32", 32, 32), ("Big 64×64", 64, 64), ("Huge 128×128", 128, 128) })
        {
            var b = new Button { Content = label, Classes = { "pill" }, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(12, 5) };
            b.Click += (_, _) => { width.Value = sw; height.Value = sh; };
            sizes.Children.Add(b);
        }
        // the tiles: the game areas most used as cards, any other in the list
        int look = edit?.Look ?? (EmptyProject ? 0x2c : _open?.Kind == MapKind.Area && _open.Id < 0x80 ? _open.Id : 0x2c);
        var lookCards = new WrapPanel();
        var allAreas = Enumerable.Range(0, 0x80).ToList();
        var lookBox = Combo(allAreas.Select(a => MapCatalog.AreaName(a)), look & 0x7f);
        lookBox.Width = 300;
        bool settingLook = false;
        void ShowLook()
        {
            foreach (var c in lookCards.Children.OfType<Button>()) c.BorderBrush = (int)c.Tag == look ? Ui.Gold : Brushes.Transparent;
            settingLook = true; lookBox.SelectedIndex = look & 0x7f; settingLook = false;
        }
        foreach (int a in kLookCards)
        {
            var img = new Image { Width = 96, Height = 72, Stretch = Stretch.UniformToFill };
            RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            Thumb(Find(Maps, MapKind.Area, a) ?? new MapNode { Name = MapCatalog.AreaName(a), Kind = MapKind.Area, Id = a }, img);
            var b = new Button
            {
                Tag = a, Width = 108, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(5), BorderThickness = new Thickness(2),
                Content = new StackPanel { Spacing = 3, Children = { new Border { CornerRadius = new CornerRadius(6), ClipToBounds = true, Child = img }, new TextBlock { Text = MapCatalog.AreaName(a), FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis } } },
            };
            ToolTip.SetTip(b, $"Its tiles, colours and animated water as in {MapCatalog.AreaName(a)}");
            int aa = a;
            b.Click += (_, _) => { look = aa; ShowLook(); };
            lookCards.Children.Add(b);
        }
        lookBox.SelectionChanged += (_, _) => { if (!settingLook && lookBox.SelectedIndex >= 0) { look = allAreas[lookBox.SelectedIndex]; ShowLook(); } };
        ShowLook();
        var music = new List<(int, string)> { (0, "The music of the tiles' area") }
            .Concat(Enum.GetValues<Triforge.Api.MusicTrack>().Distinct().Where(m => (int)m > 0).Select(m => ((int)m, Events.Words(m.ToString())))).ToList();
        var musicBox = Combo(music.Select(m => m.Item2), Math.Max(0, music.FindIndex(m => m.Item1 == (edit?.Music ?? 0))));
        var sets = new List<(int, string)> { (0, "None (the game's tiles only)") }.Concat((_project.Tilesets ?? new()).Select(t => (t.Id, t.Name))).ToList();
        var setBox = Combo(sets.Select(s => s.Item2), Math.Max(0, sets.FindIndex(s => s.Item1 == (edit?.Tileset ?? 0))));
        ToolTip.SetTip(setBox, "Tiles of your own (a PNG: Database › Tilesets), painted from the palette's first section, over the area's");
        int weather = edit?.Weather ?? 0;
        var weathers = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var (v, t) in new[] { (0, "None"), (1, "Rain"), (2, "Snow") })
        {
            var b = new ToggleButton { Content = t, Classes = { "pill" }, IsChecked = v == weather, Padding = new Thickness(14, 5) };
            int vv = v;
            b.Click += (_, _) => { weather = vv; foreach (var c in weathers.Children.OfType<ToggleButton>()) c.IsChecked = c == b; };
            weathers.Children.Add(b);
        }
        // a new map's kind: outside (this window), a house or a dungeon (the new place window)
        var kinds = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 4) };
        BookKind? place = null;
        var made = false;
        foreach (var (k, sign, t, words) in new[] { ((BookKind?)null, "🌿", "Outside", "tiles, any size"), (BookKind.House, "🏠", "House", "rooms of a house or cave"), (BookKind.Dungeon, "🏰", "Dungeon", "rooms and floors") })
        {
            var b = ChoiceCard(sign, t, words);
            b.Width = double.NaN; b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.BorderBrush = k == null ? Ui.Gold : null;
            var kk = k;
            b.Click += (_, _) =>
            {
                if (kk == null) { foreach (var c in kinds.Children.OfType<Button>()) c.BorderBrush = c == b ? Ui.Gold : null; return; }
                place = kk; made = false; w.Close();   // (a house, a dungeon: the window of a new place)
            };
            kinds.Children.Add(b);
        }
        var ok = new Button { Content = isNew ? "Create" : "OK", MinWidth = 110, IsDefault = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, IsCancel = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        ok.Click += (_, _) => { if (!string.IsNullOrWhiteSpace(name.Text)) { made = true; w.Close(); } };
        cancel.Click += (_, _) => w.Close();
        Control Row(string label, Control c) => new DockPanel { Margin = new Thickness(0, 4), Children = { Docked(new TextBlock { Text = label, Width = 110, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center }, Dock.Left), c } };
        var nameRow = new DockPanel { Children = { Docked(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(10, 0, 0, 0), Children = { new TextBlock { Text = "In", Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center }, folderBox } }, Dock.Right), name } };
        var form = new StackPanel
        {
            Spacing = 4,
            Children =
            {
                new TextBlock { Text = isNew ? "New map" : "Map properties", FontSize = 22, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = isNew ? "You can change all of it later (right click the map in the tree: Map properties)." : "Its tiles are kept: a smaller map loses what is past its new edge, a bigger one gets its ground.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) },
                Row("Name", nameRow),
            },
        };
        if (isNew) form.Children.Add(Row("Kind", kinds));
        form.Children.Add(Row("Size", new StackPanel { Spacing = 6, Children = { new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { width, new TextBlock { Text = "×", VerticalAlignment = VerticalAlignment.Center }, height, new TextBlock { Text = "tiles (one tile = 16 pixels)", Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center } } }, sizes } }));
        form.Children.Add(Row("Tiles", new StackPanel { Spacing = 4, Children = { lookCards, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new TextBlock { Text = "or any area:", Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center }, lookBox } } } }));
        form.Children.Add(Row("Own tileset", setBox));
        form.Children.Add(Row("Music", musicBox));
        form.Children.Add(Row("Weather", weathers));
        w.Content = new DockPanel
        {
            Margin = new Thickness(22),
            Children =
            {
                Docked(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0), Children = { cancel, ok } }, Dock.Bottom),
                new ScrollViewer { Content = form },
            },
        };
        w.Opened += (_, _) => { name.Focus(); name.SelectAll(); };
        void Done()
        {
            if (place is { } pk) { _ = NewPlaceWindow(pk, folderList[Math.Max(0, folderBox.SelectedIndex)].Id); return; }
            if (!made) return;
            int fw = (int)(width.Value ?? 30), fh = (int)(height.Value ?? 30), mus = music[Math.Max(0, musicBox.SelectedIndex)].Item1;
            int into = folderList[Math.Max(0, folderBox.SelectedIndex)].Id;
            int set = sets[Math.Max(0, setBox.SelectedIndex)].Item1;
            if (isNew) MakeField(name.Text.Trim(), into, fw, fh, look, mus, weather, set);
            else ChangeField(edit.Id, name.Text.Trim(), into, fw, fh, look, mus, weather, set);
        }
        _mapWindow = w;
        if (SelfTesting) { w.Closed += (_, _) => { Done(); _mapWindow = null; }; w.Show(this); await Task.Delay(1); return; }
        await w.ShowDialog(this);
        _mapWindow = null;
        Done();
    }

    // the most common tile of a game area (a new map's ground)
    private int AreaGround(int area)
    {
        var t = _work.TryGetValue(area & 0x7f, out var wk) ? wk : _maps.Tiles(area & 0x7f, MapCatalog.IsLarge(area & 0x7f));
        return t.Cast<int>().GroupBy(v => v).OrderByDescending(g => g.Count()).First().Key;
    }

    /// <summary>A new map of the project's, all of its tiles' ground, opened.</summary>
    internal int MakeField(string name, int folder, int width, int height, int look, int music = 0, int weather = 0, int tileset = 0)
    {
        var step = Begin($"New map {name}", new[] { "world" }, MapNode.None, session: false);
        var m = _project.AddMap(name, folder, width, height, look, AreaGround(look));
        m.Music = music; m.Weather = weather; m.Tileset = tileset;
        if (_project.Start == null) _project.Start = new BookStart { Map = m.Id, X = m.Width / 2, Y = m.Height / 2 };   // (the first map: Link starts in its middle)
        End(step);
        _treeOpen.Add("own:" + folder);
        FieldsInTree();
        if (Find(Maps, MapKind.Field, m.Id) is { } node) { Select(node); ShowInTree(node); }
        _state.Text = $"\"{name}\" made: {m.Width} × {m.Height} tiles (Ctrl+Z takes it back).";
        return m.Id;
    }

    /// <summary>A map's properties changed: its size (its tiles kept from the top left), look, music, weather, name, folder.</summary>
    internal void ChangeField(int id, string name, int folder, int width, int height, int look, int music, int weather, int tileset = -1)
    {
        if (_project.Map(id) is not { } m) return;
        if (tileset < 0) tileset = m.Tileset;
        width = Math.Clamp(width, WorldBook.MinWidth, WorldBook.MaxSize);
        height = Math.Clamp(height, WorldBook.MinHeight, WorldBook.MaxSize);
        if (m.Name == name && m.Folder == folder && m.Width == width && m.Height == height && m.Look == look && m.Music == music && m.Weather == weather && m.Tileset == tileset) return;
        SyncWorldTiles();
        var step = Begin($"Change the properties of {m.Name}", new[] { "world" }, MapNode.None, session: false);
        if (m.Width != width || m.Height != height)
        {
            var old = BookTiles(id);
            int ground = AreaGround(look), ow = m.Width, oh = m.Height;
            var flat = new int[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) flat[y * width + x] = x < ow && y < oh ? old[y, x] : ground;
            m.Width = width; m.Height = height;
            m.SetTiles(flat);
            _work.Remove(FieldKey(id)); _upper.Remove(FieldKey(id));
            if (_project.Start is { Room: null } s && s.Map == id) { s.X = Math.Min(s.X, width - 1); s.Y = Math.Min(s.Y, height - 1); }
        }
        m.Name = name; m.Folder = folder; m.Look = look; m.Music = music; m.Weather = weather; m.Tileset = tileset;
        End(step);
        _drawn.Remove((MapKind.Field, id));
        _thumbs.Remove((MapKind.Field, id));
        FieldsInTree();
        if (_open?.Kind == MapKind.Field && _open.Id == id) _ = Redraw();
        _state.Text = $"\"{name}\": {width} × {height} tiles.";
    }

    // ---------------------------------------------------------------- the Map tab of a project's map

    private void FieldSettings(MapNode n)
    {
        if (_project.Map(n.Id) is not { } m) return;
        string Music() => m.Music == 0 ? "The tiles' area's" : Events.Words(((Triforge.Api.MusicTrack)m.Music).ToString());
        _mapHost.Children.Add(Section("Map properties", "RPG Maker's"));
        _mapHost.Children.Add(Rows(
            ("Size", Wrap($"{m.Width} × {m.Height} tiles")),
            ("Tiles from", Wrap(MapCatalog.AreaName(m.Look))),
            ("Music", Wrap(Music())),
            ("Weather", Wrap(new[] { "None", "Rain", "Snow" }[Math.Clamp(m.Weather, 0, 2)])),
            ("Own tileset", Wrap(_project.Tilesets?.FirstOrDefault(t => t.Id == m.Tileset)?.Name ?? "None")),
            ("Link starts", Wrap(_project.Start is { Room: null } s && s.Map == m.Id ? $"here, tile {s.X}, {s.Y}" : "on another map (right click a tile: Link starts here)"))));
    }

    // ---- the self test's hands
    internal Control TreeRow(string name) => _rowsShown.FirstOrDefault(r => r.Node.Name == name).Row;
    internal IReadOnlyList<string> TreeRows => _rowsShown.Select(r => r.Node.Name).ToList();
    internal MapNode TreeNode(string name) => _rowsShown.FirstOrDefault(r => r.Node.Name == name).Node;
    internal void TestTreeClick(string name) => TreeClick(TreeNode(name));
    internal void TestTreeMenu(string name) => TreeMenu(TreeNode(name), _treeRows);
    internal string TestStartText => _project.Start is { } s ? $"{(s.Room is int r ? $"r{r:X}" : s.Map)}:{s.X},{s.Y}" : "none";
    internal List<(int, string)> TestTransferRooms() => OwnRoomChoices;
    internal void TestSetStart(PixelPoint c) => SetStart(c);
}
