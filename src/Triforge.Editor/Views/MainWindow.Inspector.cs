using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views.Docking;
using Triforge.Modding;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly Border _inspectDock = new() { Name = "MapInspector", IsVisible = false, Background = Ui.Island };
    private readonly DockPanel _inspectFrame = new();
    private readonly DockPanel _inspectorBody = new() { Background = Brushes.Transparent };
    private FrameBox _inspectorHolder;
    private readonly ToggleButton _selectionTab = new() { Content = "Selection", Classes = { "pill" } };
    private readonly ToggleButton _detailsTab = new() { Content = "Map details", Classes = { "pill" } };
    private DockPanel _inspectorHead;   // (in its own window only)
    private bool _inspectorDismissed;
    private bool InspectorVisible => _inspectDock.IsVisible || _inspector != null;

    private Control BuildInspector()
    {
        var head = _inspectorHead = new DockPanel { IsVisible = false };
        head.Children.Add(new TextBlock { Text = "Inspector", VerticalAlignment = VerticalAlignment.Center, Classes = { "title" }, FontSize = 16 });
        var name = new TextBlock { Foreground = Ui.Gold, TextTrimming = TextTrimming.CharacterEllipsis };
        name.Bind(TextBlock.TextProperty, _where.GetObservable(TextBlock.TextProperty));
        _selectionTab.Click += (_, _) => ShowTab(SideTab.Edit);
        _detailsTab.Click += (_, _) => ShowTab(SideTab.Map);
        var tabs = new WrapPanel { ItemSpacing = 5, Children = { _selectionTab, _detailsTab } };
        var header = new StackPanel { Margin = new Thickness(10, 6, 10, 8), Spacing = 5, Children = { head, name, tabs } };
        _inspectorBody.Children.Add(Docked(header, Dock.Top));
        _inspectorBody.Children.Add(new Border { Child = _inspectScroll });
        _inspectFrame.Children.Add(_inspectorHolder = new FrameBox(_inspectorBody) { Fill = Ui.Island });
        _inspectDock.Child = _inspectFrame;
        return _inspectDock;
    }

    private void LayoutInspector()
    {
        _inspectorHead.IsVisible = _inspector != null;   // (docked: the panel's title bar says it)
        SyncDocks();
    }

    private void HideInspector(bool dismissed)
    {
        _inspector?.Close();
        _inspectDock.IsVisible = false;
        _inspectorDismissed = dismissed;
        RefreshMenuChecks();
    }

    // only its name at the edge (the layout's pin is off)
    private bool InspectorAway => _inspectDock.IsVisible && _docks.Layout.GroupOf(DockPanels.Inspector)?.Pinned == false;

    private void ToggleInspector()
    {
        if(_mapFocus){SetMapFocus(false);if(ScratchHidesInspector)CloseScratchRightDock();if(!InspectorVisible)OpenInspector(_tab);return;}
        if(ScratchHidesInspector){CloseScratchRightDock();OpenInspector(_tab);return;}
        if (InspectorAway) { if (_docks.SlidOut == DockPanels.Inspector) _docks.SlideBack(); else OpenInspector(_tab, true); return; }
        if (InspectorVisible) HideInspector(true);
        else if (_tab == SideTab.Map) OpenInspector(SideTab.Map, true);
        else { InspectMode(); if (InspectorAway) OpenInspector(_tab, true); }
    }

    private void InspectMode()
    {
        if (_open == null || PaintingOnMap || GeneratorsOpen || Shapes != null) return;
        if (_mirrorView) _ = SetMirrorView(false);
        if (_typesView) SetTypesView(false);
        _placing = null;
        _lastDrawTool = PaintTool.Select;
        SetTool(PaintTool.Select);
        OpenInspector(SideTab.Edit);
        _map.Focus();
    }

    private void ChooseMapLayer(EditLayer layer)
    {
        SetLayer(layer);
        if (layer == EditLayer.Events && _open != null) InspectMode();
    }

    // A single click inspects a point. It never lifts a tile, creates a
    // clipboard selection, or makes Delete eligible to erase the ground.
    private PixelPoint? _inspectCell;
    private void InspectCell(PixelPoint c)
    {
        _inspectCell = c;
        _map.Chosen = new PixelRect(c, new PixelSize(1, 1));
    }

    private void ForgetInspectCell()
    {
        if (_inspectCell == null) return;
        _inspectCell = null;
        _map.Chosen = _selTiles;
    }

    private void RevealChoice(PixelPoint c)
    {
        _roomHit = InRoomObjects ? c : null;
        _inspectScroll.Offset = default;
        if (!_inspectorDismissed && !InspectorVisible) OpenInspector(SideTab.Edit);
        else ShowTab(SideTab.Edit);
        _practiceChanged?.Invoke();
    }

    private static Button ContextAction((string, bool) icon, string caption, string tip, Action run)
    {
        var content = new DockPanel();
        var glyph = Ui.Icon(icon, 16, Ui.Gold);
        glyph.Margin = new Thickness(1, 0, 10, 0);
        content.Children.Add(Docked(glyph, Dock.Left));
        content.Children.Add(Wrap(caption));
        var b = new Button
        {
            Content = content, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(9, 6)
        };
        Avalonia.Automation.AutomationProperties.SetName(b, caption);
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => run();
        return b;
    }

    private void InspectEvent(MapEvent ev)
    {
        if (!_events.Contains(ev)) return;
        var hit = _roomHit;
        if (!EventsOn) SetLayer(EditLayer.Events);
        ChooseOnly(ev);
        if (hit is { } p) RevealChoice(p);
        _inspectScroll.Offset = default;
    }

    private void InspectGround(PixelPoint c, EditLayer layer)
    {
        SetLayer(layer);
        SetTool(PaintTool.Select);
        InspectCell(c);
        RevealChoice(c);
    }

    // Include other layers without making the user guess which layer owns an object.
    // Room art uses an 8 px grid, events a 16 px grid. Keep the actual
    // point of contact for stacked pieces instead of guessing their centre.
    private PixelPoint? _roomHit;

    private void RoomAtPoint(PixelPoint hit)
    {
        int x = hit.X * 8 + 4, y = hit.Y * 8 + 4;
        var pieces = _items.Where(i => i != _chosenItem && i.Contains(x, y) &&
            !_layerHidden[i.Layer] && !_layerLocked[i.Layer]).OrderBy(i => i.W * i.H).ToList();
        if (pieces.Count == 0) return;
        _editHost.Children.Add(Head("Room pieces here"));
        foreach (var item in pieces)
        {
            var icon = item.Kind switch { RoomItemKind.Door => Ui.Door, RoomItemKind.Torch => Ui.Torch, _ => Ui.Block };
            _editHost.Children.Add(ContextAction(icon, $"{item.Name} · Layer {item.Layer + 1}", "Inspect this piece on its own layer", () =>
            {
                if (!_items.Contains(item)) return;
                if (item.Layer < 2) SetRoomLowerLayer(item.Layer);
                SetLayer(item.Layer == 2 ? EditLayer.Upper : EditLayer.Lower);
                SetTool(PaintTool.Select);
                ChooseOnly(item: item);
                RevealChoice(hit);
            }));
        }
    }

    private void AtPoint(PixelPoint c)
    {
        var events = _events.Where(e => e.X == c.X && e.Y == c.Y &&
            (!InRoomObjects || e.Source is not RmChest and not RmSecret)).ToList();
        if (events.Count > 0)
        {
            _editHost.Children.Add(Head("Events here"));
            foreach (var ev in events)
                _editHost.Children.Add(ContextAction(kEventIcon[ev.Kind], ev.Title, "Inspect this on the Events layer", () => InspectEvent(ev)));
        }
    }

    private void PlaceActions(PixelPoint c, bool empty)
    {
        if (empty && CanEditEvents && !_bookBroken)
            _editHost.Children.Add(ContextAction(Ui.Plus, "New event here…", "Switch to Events and configure a new map event", () =>
            {
                if (!EventsOn) SetLayer(EditLayer.Events);
                _ = NewEvent(() => NewScript(c.X, c.Y));
            }));
        if (_open?.Kind is not (MapKind.Area or MapKind.Room or MapKind.Field)) return;
        if (!UpperPainting && WallAt(_open.Kind == MapKind.Room, c.X, c.Y) != null)
        {
            _editHost.Children.Add(Wrap("This is a wall. Choose open ground to start or play here."));
            return;
        }
        if (UpperPainting) return;
        _editHost.Children.Add(ContextAction(Ui.Play, "Play from here", "Temporary test. The start of a new game stays where it is.", () => _ = TestHere(c)));
        if (CanStartHere && !_worldBroken && !_events.Any(e => e.Kind == EventKind.GameStart && e.X == c.X && e.Y == c.Y))
            _editHost.Children.Add(ContextAction(Ui.Star, "Set game start here", "Move the gold star for new games. Undo with Ctrl+Z.", () => SetStart(c)));
    }

    private static string GroundName(DecorBook.Mark m) => m switch
    {
        { Design: { Home: > 0 } } => "Building with interior",
        { Design: not null } => "Building",
        { Piece: not null } => "Building piece",
        { Crossing: { Tunnel: true } } => "Tunnel",
        { Crossing: not null } => "Bridge",
        { Cascade: not null } => "Waterfall",
        { Terrain: "wild:tree" } => "Tree",
        { Terrain: "wild:plant" } => "Vegetation",
        { Ramp: true } => "Ramp",
        { Terrain: "auto:path" } => "Dirt path",
        { Terrain: "auto:cliff" } => "Cliff",
        { Terrain: "auto:hill" } => "Hill",
        { Terrain: "auto:lake" } => "Lake",
        { Terrain: "wild:soil" } => "Biome ground",
        { Stamp: not null } => "Scenery",
        _ => "Ground tile"
    };

    private Control LocationPicture(PixelPoint c, DecorBook.Mark mark)
    {
        var preview = new Panel { Width = 56, Height = 56, Margin = new Thickness(0, 0, 10, 0) };
        int left = c.X, top = c.Y, right = left, bottom = top;
        if (mark?.Stamp != null && (mark.Design != null || mark.Terrain == "wild:tree") &&
            _decor.Depth.TryGetValue(DepthKey, out var marks))
        {
            // Bound the search even on a large world. Buildings and trees are
            // stamped across several tiles, often with the art on a second layer.
            for (int y = Math.Max(c.Y - 16, 0); y <= Math.Min(_map.Rows - 1, c.Y + 16); y++)
            for (int x = Math.Max(c.X - 16, 0); x <= Math.Min(_map.Columns - 1, c.X + 16); x++)
            {
                if (marks.GetValueOrDefault((y << 16) | x)?.Stamp != mark.Stamp) continue;
                left = Math.Min(left, x); right = Math.Max(right, x);
                top = Math.Min(top, y); bottom = Math.Max(bottom, y);
            }
        }
        var rect = new PixelRect(left * 16, top * 16, (right - left + 1) * 16, (bottom - top + 1) * 16);
        void Layer(Bitmap bitmap)
        {
            if (bitmap == null || rect.Right > bitmap.PixelSize.Width || rect.Bottom > bitmap.PixelSize.Height) return;
            var thumb = new Image { Source = new CroppedBitmap(bitmap, rect), Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapInterpolationMode(thumb, BitmapInterpolationMode.None);
            preview.Children.Add(thumb);
        }
        if (!UpperPainting) Layer(_map.Bitmap);
        if (UpperPainting || mark is { Crown: >= 0 } or { Detail: >= 0 }) Layer(_map.Upper as Bitmap);
        return preview;
    }

    private bool CellCard(PixelPoint cell)
    {
        if (_openPicture == null || _open == null || cell.X < 0 || cell.Y < 0 ||
            cell.X >= _map.Columns || cell.Y >= _map.Rows) return false;
        var c = EventCell(cell);
        bool tileLayer = CanPaint && !EventsOn;
        var t = tileLayer ? Painted : null;
        int tile = t == null ? -1 : t[c.Y, c.X];
        DecorBook.Mark mark = null;
        if (tileLayer && !_after && _decor.Depth.TryGetValue(DepthKey, out var marks) &&
            marks.TryGetValue((c.Y << 16) | c.X, out var saved) && saved.Tile == tile) mark = saved;
        string title = EventsOn ? "Event location" : !tileLayer ? "Room location" :
            UpperPainting ? tile < 0 ? "Empty upper layer" : "Upper tile" : GroundName(mark);
        _editHost.Children.Clear();
        _overlay.Children.Clear();
        var header = new DockPanel();
        if (!UpperPainting || tile >= 0) header.Children.Add(Docked(LocationPicture(c, mark), Dock.Left));
        var info = new StackPanel { Spacing = 3, Children = { Head(title), Wrap($"Tile {c.X}, {c.Y}") } };
        if (mark?.Design is { } design)
        {
            var styles = ShapeWindow.StructureStyleNames;
            string finish = design.Finish >= 0 && design.Finish < styles.Count ? " · " + styles[design.Finish] : "";
            info.Children.Add(Wrap((design.Floors == 1 ? "1 floor" : $"{design.Floors} floors") + finish));
        }
        else if (tile >= 0 && !UpperPainting && _tiles != null)
            info.Children.Add(Wrap(string.Join(" / ", _tiles.Types(tile).Select(k => TileTypes.Of(k).Name).Distinct())));
        header.Children.Add(info);
        _editHost.Children.Add(new Border { Classes = { "card" }, Child = header });
        if (mark?.Design is { } house && !UpperPainting)
        {
            if (house.Home > 0 && Find(Maps, MapKind.Room, house.Home) is { } room)
                _editHost.Children.Add(ContextAction(Ui.Door, "Open interior", room.Label, () => Select(room)));
            if (TerrainTools && !_worldBroken)
            {
                _editHost.Children.Add(Head("Edit in Buildings"));
                void BuildPart(int mode, string label) => _editHost.Children.Add(ContextAction(Ui.Edit, label,
                    "Opens Buildings with this tool. Click the building to see the change first.", () =>
                    {
                        ForgetInspectCell();
                        StartPaint("Structures", build: true);
                        if (Shapes is { BuildWorkspace: true } build) build.HouseTool.SelectedIndex = mode;
                    }));
                BuildPart(7, "Change finish");
                BuildPart(5, "Change height");
                if (CanChangeRoof(house.Kind, house.Finish)) BuildPart(12, "Change roof");
                if (house.Home == 0 && !_bookBroken && !_placesBroken) BuildPart(9, "Add interior");
            }
        }
        AtPoint(c);
        if (InRoomObjects) RoomAtPoint(cell);
        if (tileLayer)
        {
            _editHost.Children.Add(Head(UpperPainting ? "Upper layer" : "Ground"));
            if (tile >= 0)
                _editHost.Children.Add(ContextAction(Ui.Pencil, mark?.Crown >= 0 ? "Draw with the ground tile" : "Draw with this tile", "Takes this tile for the pencil.", () =>
                {
                    ClearChoice();
                    _placing = null;
                    SetBrush(new[,] { { tile } });
                    SetTool(PaintTool.Pencil);
                    _state.Text = "Click or drag to draw this tile. Press S to select again.";
                }));
            if (_open.Kind == MapKind.Area && !UpperPainting && !_after)
                _editHost.Children.Add(ContextAction(Ui.Collision, "Inspect collision", "See the four parts of this tile. Press C to exit.", () =>
                {
                    SetTypesView(true);
                    ChooseTypeCell(c);
                }));
            if (TerrainTools && _open.Kind == MapKind.Field && !_worldBroken && !UpperPainting && !_after && mark?.Design == null)
            {
                void Brush(string style) => _editHost.Children.Add(ContextAction(style switch { "Reset ground" or "Erase vegetation" => Ui.Eraser, "Blend terrain" => Ui.Blend, _ => Ui.Terrain }, style, "Opens Terrain with this brush.", () =>
                {
                    ForgetInspectCell();
                    StartPaint(style);
                }));
                if (mark?.Terrain is "wild:tree" or "wild:plant")
                {
                    Brush("Erase vegetation");
                    Brush("Shuffle vegetation");
                }
                else if (mark?.Crossing != null) Brush("Bridges & tunnels");
                else if (mark?.Terrain == "auto:hill") Brush("Hills & ramps");
                else if (title is "Dirt path" or "Cliff" || title == "Lake" && LakeAvailable) Brush(title);
                Brush("Blend terrain");
                Brush("Reset ground");
            }
            if (UpperAllowed)
                _editHost.Children.Add(ContextAction(UpperPainting ? Ui.LayerLower : Ui.LayerUpper, UpperPainting ? "Inspect ground below" : "Inspect upper layer",
                    "Keep this position and switch layers", () => InspectGround(c, UpperPainting ? EditLayer.Lower : EditLayer.Upper)));
        }
        else if (EventsOn && CanPaint)
            _editHost.Children.Add(ContextAction(Ui.LayerLower, "Inspect ground below", "Switch to the ground layer at this place", () => InspectGround(c, EditLayer.Lower)));
        if (!UpperPainting && !_after)
        {
            _editHost.Children.Add(Head("At this position"));
            PlaceActions(c, !_events.Any(e => e.X == c.X && e.Y == c.Y && e.Source != null));
        }
        return true;
    }

    private void OpenStoryEvent(int id)
    {
        _npcStudio = false;
        _storySearch = "";
        _storyScope = 0;
        ShowStory(id);
    }

    private void EventActions(MapEvent ev)
    {
        if (ev.Source is ScriptRef sr && Script(sr.Id) is { } script && CanEditEvents)
        {
            if (NpcRole(script) is { } role)
                _editHost.Children.Add(ContextAction(Ui.Talk, $"NPC Studio · {role}", "Edit dialogue, personality and services", () =>
                {
                    _npcStudio = true;
                    _npcSearch = "";
                    _npcRole = 0;
                    ShowStory(script.Id);
                }));
            var transfer = script.Pages.SelectMany(p => p.Commands).FirstOrDefault(cmd => cmd.Op == "transfer");
            if (transfer != null && transfer.Arg(0) is 0 or 2 or 3 &&
                Find(Maps, transfer.Arg(0) switch { 0 => MapKind.Area, 3 => MapKind.Field, _ => MapKind.Room }, transfer.Arg(1)) is { } target)
                _editHost.Children.Add(ContextAction(Ui.Door, "Open destination · " + target.Label, "Visit the first transfer destination in the editor", () => Select(target)));
        }
        int sprite = ev.Source switch { OverworldSprite s => s.Type, RmSprite s when !s.IsOverlord => s.Type, _ => -1 };
        if (sprite >= 0)
        {
            _editHost.Children.Add(ContextAction(Ui.Database, "Open character in Database", "Shared appearance and stats. Duplicate an enemy to customize it separately.", () => _ = EditDatabase("Person", sprite)));
            _editHost.Children.Add(Wrap("Database edits affect every use of this character."));
        }
        if (InRoomObjects && _roomHit is { } p && EventCell(p) == new PixelPoint(ev.X, ev.Y)) RoomAtPoint(p);
        if (CanPaint && EventsOn && ev.X >= 0 && ev.Y >= 0 && ev.X < _map.Columns && ev.Y < _map.Rows)
            _editHost.Children.Add(ContextAction(Ui.LayerLower, "Inspect ground below", "Switch to the ground layer at this place", () => InspectGround(new PixelPoint(ev.X, ev.Y), EditLayer.Lower)));
    }
}
