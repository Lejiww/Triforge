using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Editor.Views.Docking;

namespace Triforge.Editor.Views;

// The panels round the map (Views/Docking): what each holds, when it has something to show, the layouts kept and their menu.
public sealed partial class MainWindow
{
    private DockHost _docks;
    private DockStore _layoutStore = DockStore.Fresh();
    private DockWorkspace _layoutNow;   // the one in use in this window
    private readonly Border _tilesSlot = new(), _eventsSlot = new(), _toolsSlot = new();
    private Border _toolsBelow;
    private Button _findMap;
    private string _leadPanel;
    private bool _syncingDocks;

    /// <summary>The layouts' file of the self test; null: nothing is read or written there.</summary>
    internal static string TestLayoutsFile;
    private static string LayoutsFile => SelfTesting ? TestLayoutsFile : Path.Combine(TerrainFolder, "gd-layouts.json");
    internal DockHost Docks => _docks;
    internal bool InspectorShown => _inspectDock.IsVisible;
    internal DockWorkspace LayoutInUse => _layoutNow;
    internal DockStore Layouts => _layoutStore;

    private bool ToolsShown => Shapes is { Inline: true } || GeneratorsOpen;
    private bool SmallWindow => _workspaceRoot?.Bounds.Size is { Width: > 0, Height: > 0 } s && (s.Width < 1200 || s.Height < 610);

    private Control BuildDocks(Control map)
    {
        _docks = new DockHost(map) { NameOf = PanelName, TitleOf = PanelTitle, AccentOf = PanelAccent, Busy = () => _paletteDrag || _painting };
        void Panel(string id, Control body, Control extra = null) { _docks.Frame(id).Body = body; _docks.Frame(id).Extra = extra; }
        Panel(DockPanels.Maps, _stampMapTree, _findMap);
        Panel(DockPanels.Tiles, _tilesSlot);
        Panel(DockPanels.Events, _eventsSlot);
        Panel(DockPanels.Tools, _toolsSlot);
        Panel(DockPanels.Inspector, BuildInspector());
        Panel(DockPanels.Scratch, _stampScratchSide);
        _docks.Frame(DockPanels.Tools).Name = "WorkspaceDock";
        _docks.Frame(DockPanels.Inspector).CloseName = "Hide";
        foreach (string id in new[] { DockPanels.Inspector, DockPanels.Scratch })
        {
            var b = _docks.Frame(id).WindowButton;
            b.IsVisible = true;
            AutomationProperties.SetName(b, "Pop out");
            b.Click += (_, _) => OwnWindow(id);
        }
        _docks.Frame(DockPanels.Scratch).WindowButton.Name = "ScratchPopOut";
        _paletteTitle.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) _docks.Refresh(); };
        _docks.Edited += () => { KeepLayout(); SyncDocks(); };
        SizeChanged += (_, _) => SyncDocks();   // (a small window has the tiles at the side)
        _docks.CloseAsked += id => ShowPanel(id, false);
        _docks.MenuAsked += (id, at) =>
        {
            var menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedRight };
            foreach (var i in PanelItems(id, true)) menu.Items.Add(i);
            menu.ShowAt(at);
        };
        _docks.LeftWindow += (id, at) => OwnWindow(id, at);
        _layoutNow = _layoutStore.Current;
        _docks.Show(_layoutNow.Now.Copy(), new DockView(default, false, PanelThere));
        return _docks;
    }

    // the tools have the name of the tab they belong to
    private string PanelName(string id) => id == DockPanels.Tools && ToolsShown ? ModeName(ToolsMode) : DockPanels.NameOf(id);
    private string PanelTitle(string id) => id is DockPanels.Tiles or DockPanels.Events && _paletteTitle.Text is { Length: > 0 } title && (id == DockPanels.Events) == EventsOn ? title : PanelName(id);
    private ToggleButton ToolsMode => GeneratorsOpen || Shapes?.AreaGenerator == true ? GenerateMode : Shapes?.BuildWorkspace == true ? BuildMode : PaintMode;
    private static string ModeName(ToggleButton mode) => AutomationProperties.GetName(mode);
    private string PanelWhen(string id) => id switch
    {
        DockPanels.Tiles or DockPanels.Scratch => $"Shown in {ModeName(StampMode)}",
        DockPanels.Events => $"Shown in {ModeName(EventMode)}",
        DockPanels.Tools => $"Shown in {ModeName(PaintMode)}, {ModeName(BuildMode)} and {ModeName(GenerateMode)}",
        _ => null,
    };

    private IBrush PanelAccent(string id)
    {
        var mode = id switch
        {
            DockPanels.Tiles => StampMode,
            DockPanels.Events => EventMode,
            DockPanels.Tools => ToolsMode,
            _ => null,
        };
        return mode != null && _modeColors.TryGetValue(mode, out var colour) ? colour : null;
    }

    /// <summary>The panel has something to show in what is done now.</summary>
    private bool PanelThere(string id) => !_ownWindows.ContainsKey(id) && id switch
    {
        DockPanels.Maps => !ToolsShown && !EventsHideMaps,
        DockPanels.Tiles => StampWorkshopActive,
        DockPanels.Events => EventsOn && !ToolsShown,
        DockPanels.Tools => ToolsShown && !(_collapsed && _canvasFirst && !_docks.View.ToolsBelow),
        DockPanels.Inspector => _inspectDock.IsVisible,
        DockPanels.Scratch => _stampScratchSide.IsVisible,
        _ => false,
    };

    // "Focus list": the events take the maps' place, where the two share a side
    private bool EventsOverMaps => _docks != null && _docks.SideOf(DockPanels.Events) == _docks.SideOf(DockPanels.Maps) && !_docks.Layout.Together(DockPanels.Events, DockPanels.Maps)
        && !_docks.Layout.IsClosed(DockPanels.Events) && !_ownWindows.ContainsKey(DockPanels.Events);
    private bool EventsHideMaps => EventListSolo && EventsOverMaps;

    /// <summary>The scratch canvas and the inspector are in one place: one of them is open, never both.</summary>
    private bool ScratchHidesInspector => StampScratchDockVisible && _docks.Layout.Together(DockPanels.Inspector, DockPanels.Scratch);

    /// <summary>"Bar below" (Paint and Generate): kept in the layout.</summary>
    private bool _canvasFirst { get => _docks.Layout.BrushBar; set => _docks.Layout.BrushBar = value; }
    internal bool ToolsOnRight => _docks.Layout.SideOf(DockPanels.Tools) == DockSide.Right;

    /// <summary>The panels as the editor is now: after a mode, a map, the window's size or the layout changed.</summary>
    private void SyncDocks()
    {
        if (_docks == null || _syncingDocks) return;
        _syncingDocks = true;
        try
        {
            bool build = Shapes is { Inline: true } s && (s.BuildWorkspace || s.AreaGenerator || s.RoomCanvas);
            _docks.Look(new DockView(default, SmallWindow, PanelThere, ToolsBelow: _canvasFirst && (build || GeneratorsOpen), MapAlone: _mapFocus));
            RefreshStampLayout();
            bool tilesBelow = _stampBottom && StampWorkshopActive;
            var last = EventsOn ? _tilesSlot : _eventsSlot;   // (the palette's frame is the tiles' or the events')
            if (last.Child == _stampPaletteFrame) last.Child = null;
            _tilesSlot.Child = tilesBelow ? _stampDock : EventsOn ? null : _stampPaletteFrame;
            _eventsSlot.Child = EventsOn ? _stampPaletteFrame : null;
            _docks.Frame(DockPanels.Tiles).Extra = tilesBelow ? _stampNav : null;
            bool toolsBelow = _docks.SideOf(DockPanels.Tools) == DockSide.Bottom;
            if (toolsBelow)
            {
                _toolsSlot.Child = null;
                _toolsBelow ??= new Border { Name = "OtherToolsBottomDock" };
                _toolsBelow.Child = _paintHost;
                _toolsSlot.Child = _toolsBelow;
            }
            else
            {
                if (_toolsBelow != null) _toolsBelow.Child = null;
                _toolsSlot.Child = _paintHost;
            }
            if (Shapes is { Inline: true }) Shapes.SetBottomLibrary(toolsBelow);
            string lead = ToolsShown ? DockPanels.Tools : EventsOn ? DockPanels.Events : DockPanels.Tiles;
            if (lead != _leadPanel) { _leadPanel = lead; _docks.Front(lead); }
            _docks.Refresh();
            if (_stampLayout != null) ShowStampPlacement();
            ShowOwnWindows();
        }
        finally { _syncingDocks = false; }
    }

    // ---------------------------------------------------------------- the older settings (gd-workspace.txt)

    internal static DockLayout OldDocks(string[] lines)
    {
        string After(string key) => lines.FirstOrDefault(x => x.StartsWith(key))?[key.Length..];
        bool right = false;
        int width = 0, inspector = 0;
        if (After("@dock ")?.Split(' ') is [var side, var wide, ..] parts)
        {
            right = side == "R";
            if (int.TryParse(wide, out int w)) width = Math.Clamp(w, 312, 640);
            if (int.TryParse(parts.ElementAtOrDefault(2), out int i) && i > 0) inspector = Math.Clamp(i, 320, 600);
        }
        return DockStore.FromOldSettings(right, width, inspector, After("@stamp "), lines.FirstOrDefault() == "B", bool.TryParse(After("@autohide "), out bool away) && away);
    }

    private string[] OldDockLines()
    {
        var l = _docks.Layout;
        bool right = l.SideOf(DockPanels.Maps) == DockSide.Right;
        double wide = l.SizeOf(right ? DockSide.Right : DockSide.Left), inspector = l.SideOf(DockPanels.Inspector) is var s && s != DockSide.Bottom ? l.SizeOf(s) : 0;
        return new[] { l.BrushBar ? "B" : "A", $"@dock {(right ? "R" : "L")} {(wide == 0 ? 312 : (int)Math.Clamp(wide, 312, 640))} {(inspector == 0 ? 0 : (int)Math.Clamp(inspector, 320, 600))}",
            $"@stamp {StampPlaced}", $"@mapmenu {_modifierMapMenu}", $"@autohide {l.GroupOf(DockPanels.Maps)?.Pinned == false}" };
    }

    // ---------------------------------------------------------------- the layouts kept

    internal void LoadLayouts(Func<DockLayout> old)
    {
        _oldLayout = old;
        if (LayoutsFile is { } file)
        {
            _layoutStore = DockStore.Load(file, old, out string said);
            if (said != null) _state.Text = said;
        }
        _layoutNow = _layoutStore.Current;
        _docks.Show(_layoutNow.Now.Copy(), _docks.View);
    }
    private Func<DockLayout> _oldLayout;

    // read, changed, written in one go: another editor open at the same time keeps its layouts
    private string EditLayouts(Func<DockStore, string> change)
    {
        var store = LayoutsFile is { } file ? DockStore.Load(file, _oldLayout, out _) : _layoutStore;
        store.Last = _layoutNow.Name;
        string no = change(store);
        if (no != null) return no;
        try { if (LayoutsFile is { } to) store.Save(to); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _state.Text = "The layout could not be saved: " + e.Message; }
        _layoutStore = store;
        return null;
    }

    private void KeepLayout()
    {
        _layoutNow.Now = _docks.Layout.Copy();
        EditLayouts(s =>
        {
            var l = s.Find(_layoutNow.Name);
            if (l == null) s.Layouts.Add(l = new DockWorkspace { Name = _layoutNow.Name, Kept = _layoutNow.Kept });   // (deleted in another window meanwhile)
            l.Now = _layoutNow.Now;
            _layoutNow = l;
            s.Last = l.Name;
            return null;
        });
        StoreWorkspace();
    }

    internal void UseLayout(string name)
    {
        EditLayouts(s =>
        {
            if (s.Find(name) is not { } l) return "There is no layout of that name any more.";
            s.Last = l.Name;
            _layoutNow = l;
            return null;
        });
        ShowLayout($"Layout: {_layoutNow.Name}.");
    }

    private void ShowLayout(string said)
    {
        _mapFocus = false;
        _docks.Show(_layoutNow.Now.Copy(), _docks.View);
        ArrangeWorkspace();
        _state.Text = said;
    }

    /// <summary>The layout in use kept under a name (an own one of that name is written over). Null when done, else why not.</summary>
    internal string SaveLayoutAs(string name)
    {
        string no = EditLayouts(s =>
        {
            string why = s.SaveAs(name, _docks.Layout);
            if (why == null) _layoutNow = s.Current;
            return why;
        });
        _state.Text = no ?? $"Layout \"{_layoutNow.Name}\" saved.";
        return no;
    }

    internal string RenameLayout(string name)
    {
        string no = EditLayouts(s =>
        {
            string why = s.Rename(_layoutNow.Name, name);
            if (why == null) _layoutNow = s.Current;
            return why;
        });
        _state.Text = no ?? $"The layout is called \"{_layoutNow.Name}\" now.";
        return no;
    }

    internal string DeleteLayout()
    {
        string gone = _layoutNow.Name, no = EditLayouts(s =>
        {
            string why = s.Delete(_layoutNow.Name);
            if (why == null) _layoutNow = s.Current;
            return why;
        });
        if (no == null) ShowLayout($"Layout \"{gone}\" deleted."); else _state.Text = no;
        return no;
    }

    /// <summary>The layout in use as it came with the editor, or as it was saved.</summary>
    internal void RestoreLayout()
    {
        _layoutNow.Now = _layoutNow.Start;
        _docks.Show(_layoutNow.Now.Copy(), _docks.View);
        KeepLayout();
        ShowLayout($"Layout \"{_layoutNow.Name}\" is back to how it was.");
    }

    private void ResetWorkspace()
    {
        UseLayout(_layoutStore.Layouts[0].Name);
        RestoreLayout();
    }

    private async Task SaveLayoutAsk()
    {
        string name = await Dialogs.AskText(this, "Save this layout", "Its name:", _layoutNow.Ready == null ? _layoutNow.Name : "My layout", "Save");
        if (string.IsNullOrWhiteSpace(name)) return;
        if (_layoutStore.Find(name.Trim()) is { Ready: null } there && there.Name != _layoutNow.Name
            && await Dialogs.Ask(this, "Save this layout", $"There is a layout \"{there.Name}\" already. Write over it?", "Write over it", "Cancel") != 0) return;
        if (SaveLayoutAs(name) is { } no) await Dialogs.Ask(this, "Save this layout", no, "OK");
    }

    private async Task RenameLayoutAsk()
    {
        string name = await Dialogs.AskText(this, "Rename this layout", "Its new name:", _layoutNow.Name, "Rename");
        if (!string.IsNullOrWhiteSpace(name) && RenameLayout(name) is { } no) await Dialogs.Ask(this, "Rename this layout", no, "OK");
    }

    private async Task DeleteLayoutAsk()
    {
        if (await Dialogs.Ask(this, "Delete this layout", $"Delete the layout \"{_layoutNow.Name}\"? Your maps are not touched.", "Delete", "Cancel") == 0) DeleteLayout();
    }

    // ---------------------------------------------------------------- the panels one by one

    /// <summary>The panel is open: seen now, or as soon as there is something to show in it.</summary>
    internal bool PanelOpen(string id) => id switch
    {
        DockPanels.Inspector => InspectorVisible,
        DockPanels.Scratch => _stampScratchSide.IsVisible || _scratchWindow != null,
        _ => !_docks.Layout.IsClosed(id),
    };

    internal void ShowPanel(string id, bool show)
    {
        if (!show && _ownWindows.TryGetValue(id, out var win)) win.Close();
        if (id == DockPanels.Inspector)
        {
            if (!show) HideInspector(true);
            else { SetMapFocus(false); if (ScratchHidesInspector) CloseScratchRightDock(); OpenInspector(_tab, true); }
            SyncDocks();
        }
        else if (id == DockPanels.Scratch)
        {
            if (show && !ScratchMapReady) { _state.Text = "The scratchpad works on outside maps, in the tab Tiles."; return; }
            SetMapFocus(false);
            StampScratchToggle().IsChecked = show;
            CreateStampScratch().IsVisible = show;
            RefreshStampScratch();
            ArrangeStampWorkshop();
            if (show) _docks.Front(id, true);
        }
        else
        {
            if (show) { SetMapFocus(false); _docks.Layout.Open(id); _docks.Front(id, true); }
            else { _docks.Layout.Close(id); _state.Text = $"{PanelName(id)} closed. The Layout menu opens it again."; }
            KeepLayout();
            SyncDocks();
        }
    }

    /// <summary>What was on the left is on the right, and back.</summary>
    internal void SwapDockSides() { _docks.Layout.SwapSides(); KeepLayout(); SyncDocks(); }
    private void SetToolSide(bool right) { if (ToolsOnRight != right) SwapDockSides(); }
    internal void ResizeInspector(int width) => ResizeSide(DockPanels.Inspector, width == 0 ? 0 : Math.Clamp(width, 320, 600));
    internal void ResizeTools(int width) => ResizeSide(DockPanels.Tools, width <= 312 ? 0 : width);
    private void ResizeSide(string panel, int width)
    {
        _docks.Layout.SetSize(_docks.SideOf(panel), width == 0 ? 0 : width + DockPlan.Edge);
        KeepLayout();
        SyncDocks();
    }
    private void SlideAll(bool away)
    {
        foreach (var g in DockLayout.Sides.SelectMany(_docks.Layout.Groups)) g.Pinned = !away;
        KeepLayout();
        SyncDocks();
    }

    private static MenuItem LayoutItem(string header, Action click, bool? check = null, bool enabled = true, string keys = null, string tip = null, bool one = false)
    {
        var i = new MenuItem { Header = header, IsEnabled = enabled };
        if (check is { } on) { i.ToggleType = one ? MenuItemToggleType.Radio : MenuItemToggleType.CheckBox; i.IsChecked = on; }
        if (keys != null) i.InputGesture = SystemKeys.Gesture(keys);
        if (tip != null) ToolTip.SetTip(i, tip);
        if (click != null) i.Click += (_, _) => click();
        return i;
    }

    // one panel's commands: what its title bar does with the mouse
    private IEnumerable<Control> PanelItems(string id, bool inBar)
    {
        var layout = _docks.Layout;
        bool open = PanelOpen(id), own = _ownWindows.ContainsKey(id) || id == DockPanels.Inspector && _inspector != null || id == DockPanels.Scratch && _scratchWindow != null;
        var side = _docks.SideOf(id);
        bool tabbed = layout.GroupOf(id)?.Panels.Count(p => p != id && !layout.IsClosed(p)) > 0;
        if (!inBar) yield return LayoutItem("Show", () => ShowPanel(id, !open), open);
        foreach (var (s, text) in new[] { (DockSide.Left, "Move to the left"), (DockSide.Right, "Move to the right"), (DockSide.Bottom, "Move under the map") })
            yield return LayoutItem(text, () => { _docks.MoveTo(id, new DockSpot(s)); }, enabled: !own && (side != s || tabbed));
        var beside = new MenuItem { Header = "A tab beside", IsEnabled = !own };
        foreach (var p in DockPanels.All.Where(p => p.Id != id))
            beside.Items.Add(LayoutItem(p.Name, () => _docks.MoveTo(id, new DockSpot(_docks.SideOf(p.Id), p.Id, DockWhere.Tab)), enabled: !layout.Together(id, p.Id)));
        yield return beside;
        bool down = side != DockSide.Bottom;
        void Step(int by) { if (layout.Step(id, by)) { KeepLayout(); SyncDocks(); } }
        yield return LayoutItem(down ? "One place up" : "One place to the left", () => Step(-1), enabled: !own);
        yield return LayoutItem(down ? "One place down" : "One place to the right", () => Step(1), enabled: !own);
        yield return new Separator();
        yield return LayoutItem("Pinned (off: it slides away to the edge)", () => _docks.Pin(id), layout.GroupOf(id)?.Pinned != false, !own);
        yield return LayoutItem("Own window", () => { if (own) DockAgain(id); else { if (!PanelOpen(id)) ShowPanel(id, true); OwnWindow(id); } }, own, own || _docks.View.There(id) || id is DockPanels.Inspector);
        if (inBar) yield return LayoutItem("Close", () => ShowPanel(id, false));
    }

    // the Layout menu, in the menu bar and behind its button: made anew each time it opens
    private IEnumerable<Control> LayoutItems()
    {
        foreach (var l in _layoutStore.Layouts)
        {
            if (l == _layoutStore.Own.FirstOrDefault()) yield return new Separator();
            string name = l.Name;
            yield return LayoutItem(name.Replace("_", "__"), () => UseLayout(name), l.Name == _layoutNow.Name, tip: DockPanels.Ready.FirstOrDefault(r => r.Id == l.Ready).Tip, one: true);
        }
        yield return new Separator();
        yield return LayoutItem("Save this layout as...", () => _ = SaveLayoutAsk());
        bool mine = _layoutNow.Ready == null;
        yield return LayoutItem("Rename this layout...", () => _ = RenameLayoutAsk(), enabled: mine);
        yield return LayoutItem("Delete this layout...", () => _ = DeleteLayoutAsk(), enabled: mine);
        yield return LayoutItem("Back to how it was", RestoreLayout, enabled: _layoutNow.Changed, tip: mine ? "As you saved it" : "As it came with the editor");
        yield return new Separator();
        foreach (var p in DockPanels.All)
        {
            var i = new MenuItem { Header = p.Name + (PanelOpen(p.Id) ? "" : p.Id is DockPanels.Inspector or DockPanels.Scratch ? "  (not open)" : "  (closed)") };
            if (PanelWhen(p.Id) is { } when) ToolTip.SetTip(i, when);
            foreach (var c in PanelItems(p.Id, false)) i.Items.Add(c);
            yield return i;
        }
        yield return new Separator();
        yield return LayoutItem("Hide panels", () => SetMapFocus(!_mapFocus), _mapFocus, keys: "Tab");
        yield return LayoutItem("Let every panel slide away", () => SlideAll(true));
        yield return LayoutItem("Pin every panel", () => SlideAll(false));
        yield return LayoutItem("Swap left and right", SwapDockSides);
        var size = new MenuItem { Header = "Interface size" };
        foreach (int p in UiSize.Steps.Where(p => p == UiSize.Percent || UiSize.Fits(this, p))) size.Items.Add(LayoutItem($"{p} %", () => SetInterfaceSize(p), UiSize.Percent == p, one: true));
        yield return size;
    }

    private void FillLayoutMenu(ItemCollection items)
    {
        items.Clear();
        foreach (var i in LayoutItems()) items.Add(i);
    }

    // ---------------------------------------------------------------- a panel in a window of its own

    private readonly Dictionary<string, Window> _ownWindows = new();

    internal void OwnWindow(string id, PixelPoint? at = null)
    {
        if (id == DockPanels.Inspector) { FloatInspector(); if (at is { } p && _inspector != null) _inspector.Position = p; return; }
        if (id == DockPanels.Scratch) { ToggleScratchWindow(); if (at is { } p && _scratchWindow != null) _scratchWindow.Position = p; return; }
        if (_ownWindows.ContainsKey(id) || !_docks.View.There(id)) return;
        var frame = _docks.Frame(id);
        var info = DockPanels.Find(id);
        var place = frame.Bounds.Size;
        var win = new Window
        {
            Title = PanelName(id), Background = Ui.Island, ShowInTaskbar = false, MinWidth = info.Least, MinHeight = 220, CanResize = true,
            Width = Math.Clamp(place.Width, info.Width, 900), Height = Math.Clamp(place.Height, 420, 800), WindowStartupLocation = at == null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.Manual,
        };
        _ownWindows[id] = win;
        SyncDocks();   // (its tiles in the form of a side panel, before they move)
        var body = frame.Body;
        frame.Body = null;
        var head = new DockPanel { Margin = new Thickness(10, 6) };
        head.Children.Add(Docked(TitleChrome.Buttons(win, false), Dock.Right));
        var back = new Button { Name = "DockAgain_" + id, Content = "Back to its place", Classes = { "flat" }, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
        back.Click += (_, _) => win.Close();
        head.Children.Add(Docked(new TextBlock { Text = PanelTitle(id), FontWeight = FontWeight.SemiBold, Foreground = PanelAccent(id) ?? Ui.Cream, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) }, Dock.Left));
        head.Children.Add(back);
        var top = new Border { Background = Ui.Head, Child = head };
        TitleChrome.Use(win, top);
        win.Content = new DockPanel { Children = { Docked(top, Dock.Top), body } };
        if (at is { } spot) win.Position = spot;
        win.KeyDown += OnKey;
        win.KeyUp += OnKeyUp;
        win.Closed += (_, _) =>
        {
            ((DockPanel)win.Content).Children.Remove(body);
            frame.Body = body;
            _ownWindows.Remove(id);
            SyncDocks();
        };
        win.Show(this);
    }

    private void DockAgain(string id)
    {
        if (id == DockPanels.Inspector) { _inspector?.Close(); OpenInspector(_tab); }
        else if (id == DockPanels.Scratch) _scratchWindow?.Close();
        else if (_ownWindows.TryGetValue(id, out var win)) win.Close();
        SyncDocks();
    }

    // a window whose panel has nothing to show now waits out of sight
    private void ShowOwnWindows()
    {
        foreach (var (id, win) in _ownWindows.ToArray())
        {
            bool there = id switch { DockPanels.Maps => !ToolsShown, DockPanels.Tiles => StampWorkshopActive, DockPanels.Events => EventsOn && !ToolsShown, _ => ToolsShown };
            win.Title = PanelName(id);
            if (win.Content == null || there == win.IsVisible) continue;
            if (there) win.Show(this); else win.Hide();
        }
    }
}
