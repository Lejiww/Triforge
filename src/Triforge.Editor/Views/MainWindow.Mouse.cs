using Triforge.Api;
using Triforge.Modding;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The mouse and the keyboard on the map, one rule for every tool, in areas and rooms alike: the left button acts
/// (paints, puts, chooses), the right one opens the menu of what is under it, a double click opens its window, Alt and
/// a click (or a middle click) takes what is under the mouse (the pipette); the wheel zooms where the mouse is, the middle button dragged (or Space
/// and the left one) moves the view, Fit shows the whole map. The pencil's Shift+click draws a straight line from its
/// last place; the ellipse and the eraser join the rectangle and the fill. What will be put shows under the mouse,
/// see-through; the cursor says what a click does; the bottom line says where the mouse is and what is under it, the
/// hint at the top what the tool does there. The shortcuts never act while a field or a list is being used.
/// </summary>
public sealed partial class MainWindow
{
    private static readonly double[] kZooms = { 0.0625, 0.125, 0.25, 0.5, 0.75, 1, 1.5, 2, 3, 4, 6, 8 };
    private bool _space, _alt;
    private (int Map, PixelPoint Cell)? _lastStamp;   // the pencil's last place (Shift+click: a straight line from it)
    private PixelPoint _dragLast;                     // the pencil's and the eraser's last cell while dragging
    private readonly Dictionary<int, int> _ground = new();
    private readonly List<RoomItem> _erasing = new();

    // ---------------------------------------------------------------- the view

    /// <summary>The map's zoom: pixels of the screen per pixel of the game, whatever the interface's size (UiSize).</summary>
    private double MapZoom => _map.Scale * UiSize.Scale;

    /// <summary>The map's zoom (0.25-8), the point of the map control <paramref name="at"/> kept under the mouse (else the view's middle).</summary>
    public void SetScale(double z, Point? at = null)
    {
        z = Math.Clamp(z, FullNeighborView?0.0625:0.25, 8);
        double old = _map.Scale, now = z / UiSize.Scale;
        var vp = _mapScroll.Viewport;
        var keep = at ?? _mapScroll.TranslatePoint(new Point(vp.Width / 2, vp.Height / 2), _map) ?? default;
        var before = _map.TranslatePoint(keep, _mapScroll) ?? default;
        _map.Scale = now;
        _zoomText.Text = ZoomText(z);
        ShowZoomButtons();
        if (OpenPaints) PadForBeside(_showBeside);   // (the strips' room first: it moves the map)
        _mapScroll.UpdateLayout();
        var after = _map.TranslatePoint(new Point(keep.X / old * now, keep.Y / old * now), _mapScroll) ?? default;
        _mapScroll.Offset += new Vector(after.X - before.X, after.Y - before.Y);
        ShowLink();
        ShowBeside();
    }

    private static string ZoomText(double z) => z.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "×";

    /// <summary>The next zoom in or out (the list's steps keep the pixels even), at a point of the map control or the view's middle.</summary>
    public void StepZoom(int dir, Point? at = null)
    {
        double z = MapZoom;
        double min=FullNeighborView?0.0625:0.25;
        double next = dir > 0 ? kZooms.FirstOrDefault(k => k > z + 1e-6, 8) : kZooms.LastOrDefault(k => k < z - 1e-6&&k>=min,min);
        SetScale(next, at);
    }

    /// <summary>The whole map in the window (under 1× for a large area).</summary>
    public void FitMap()
    {
        if (_map.Bitmap == null) return;
        var vp = _mapScroll.Viewport;
        if (vp.Width <= 0 || vp.Height <= 0) return;
        double w = _map.Bitmap.PixelSize.Width, h = _map.Bitmap.PixelSize.Height;
        var (l,t,r,b)=BesideMargins();
        SetScale(Math.Min((vp.Width-48)/(w+l+r),(vp.Height-48)/(h+t+b))*UiSize.Scale);
        _mapScroll.Offset = default;
    }

    // ---------------------------------------------------------------- what is under the mouse

    private PixelPoint? _hoverCell;

    /// <summary>The name of what is under a cell: an event, a room's thing (none: null).</summary>
    private string ThingName(PixelPoint? c)
    {
        if (c is not { } h || _open == null) return null;
        var ec = EventCell(h);
        if (_events.FirstOrDefault(e => e.X == ec.X && e.Y == ec.Y) is { } ev) return ev.Title;
        if (InRoomObjects && ItemAt(h) is { } it) return it.Name;
        return null;
    }

    private void Hovered(PixelPoint? c)
    {
        _hoverCell = c;
        if (Shapes is not {RoomCanvas:true}) HoverItem(c);
        if (c is { } p)
        {
            string name = ThingName(c);
            _cell.Text = $"x {p.X}, y {p.Y}" + (name != null ? "  ·  " + name : "");
        }
        _cell.IsVisible = c != null;
        string tip = _tool == PaintTool.Select && !PaintingOnMap && c!=null && ThingName(c) is {} thing ? thing+"\nClick to select · drag to move · right-click for actions" : null;
        if (!Equals(ToolTip.GetTip(_map),tip)) ToolTip.SetTip(_map,tip);
        UpdateHint();
        UpdateCursor();
    }

    private readonly Dictionary<StandardCursorType, Cursor> _cursors = new();
    private Cursor CursorOf(StandardCursorType t) => _cursors.TryGetValue(t, out var c) ? c : _cursors[t] = new Cursor(t);

    /// <summary>The cursor says what a click does: choose or move, paint, take (Alt), move the view (Space, the middle button).</summary>
    private void UpdateCursor()
    {
        StandardCursorType t;
        if (_map.Panning || _space) t = StandardCursorType.Hand;
        else if (Shapes is { RoomCanvas:true }) t=StandardCursorType.Cross;
        else if (_tool == PaintTool.Select && _hoverCell is { } hc && HandleAt(hc) is { } hd) t = HandleCursor(hd);
        else if (_tool == PaintTool.Select) t = ThingName(_hoverCell) != null || InSelection(_hoverCell) ? StandardCursorType.SizeAll : StandardCursorType.Arrow;
        else if (_alt) t = StandardCursorType.DragCopy;
        else t = StandardCursorType.Cross;
        _map.Cursor = CursorOf(t);
    }

    /// <summary>The hint over the map's top right: what the tool does where the mouse is, or what is chosen.</summary>
    private void UpdateHint()
    {
        UpdateEventPlacementHint();
        if(GeneratorsOpen){_eventInfo.Text="Generate   •   Choose what to make, or press Esc to go back to Tiles";return;}
        if(Shapes is {Inline:true} draft){ _eventInfo.Text=draft.MapHint; return; }
        ShowBrushStatus();
        if (_eventInfo.Parent is not Control chip) return;
        string under = ThingName(_hoverCell);
        string text;
        if (_open == null) text = "";
        else if (EventsOn && _placing == null)
        {
            if (_band != null) text = "Release: choose the events inside";
            else if (under != null) text = $"{under}: double click opens it · drag moves it · right click: menu" + (LeadsUnder(_hoverCell) is { } to ? $" · Ctrl+click: go to {to.Name}" : "");
            else if (HasSelection) text = $"Chosen: {SelectionName()} · Enter opens it · arrows move it · Ctrl+C / X / V · Del";
            else text = "Double-click an empty place: a new event · right-click: everything you can do there";
        }
        else if (_tool == PaintTool.Select)
        {
            if (_band != null) text = "Release: choose what is inside";
            else if (under != null) text = $"{under}: drag to move · double click: its settings";
            else if (KitChosenBounds() is {} kit) text = $"Construction: {kit.Width} x {kit.Height} tiles. Drag gold handles to resize.";
            else if (HasSelection) text = $"Chosen: {SelectionName()} · drag or arrows move it · Ctrl+C / X / V / D · Del";
            else if (EventsOn) text = "Click: what is here · double-click: edit it, or a new event";
            else text = "Click: what is here · drag: select an area · right-click: everything you can do there";
        }
        else
        {
            string what = _placing?.Name ?? (InRoomObjects ? _brushPiece?.Name : null);
            text = _tool switch
            {
                PaintTool.Eraser => InRoomObjects ? "Click or drag: delete the pieces under the mouse" : _layer == EditLayer.Upper ? "Click and drag: the upper layer's tiles taken away" : "Click and drag: put the ground back",
                PaintTool.Rectangle => "Drag: a rectangle of the chosen tiles",
                PaintTool.Ellipse => "Drag: an ellipse of the chosen tiles",
                PaintTool.Fill => "Click: fill all equal tiles that touch this one · Shift+click: all equal tiles of the map",
                PaintTool.Pick => InRoomObjects ? "Click a piece to draw with it" : "Click a tile to draw with it · drag: pick several as a stamp",
                PaintTool.Surface => RegionSurface ? "Drag: paint "+RegionMaterial.Names[SurfacePicker.SelectedIndex]+" with connected surface blends" : SurfaceSampleReady ? "Drag: blend the sampled surface into its ground" : "Choose a surface tile, or right-drag ground and surface",
                PaintTool.Terrain => TerrainSampleReady ? "Drag: draw it with its edges and corners" : "First right-drag over a 3 x 3 block with edges and corners",
                PaintTool.Pencil when _templateBrush != null && InRoomObjects => $"{TemplateName(_templateBrush.Value)}: click a part of the room to put it there",
                PaintTool.Pencil when _doorBrush && InRoomObjects => "Click a wall to place a door · Esc cancels",
                _ when what != null => $"Place {what}: click once{(_repeatPlacement ? " or repeat" : " then Select")} · S / Esc: stop",
                _ when InRoomObjects && ActiveGroup != null => "Drag to repeat " + ActiveGroup.Name + " · T: fill a shape",
                _ when InRoomObjects => "Choose a piece at the left, then click the room",
                _ when EdgeMode => "Drag: draw the 3 × 3 block with its edges · R: a rectangle",
                _ when Spaced => "Drag: the stamp, edge to edge · J: change it · Shift+click: a line",
                _ => "Click and drag: draw · Shift+click: a straight line",
            };
            if (!EventsOn) text += InRoomObjects ? " · right-click: menu · Alt+click: pick a piece" : (_modifierMapMenu ? " · right-click: pick a tile · right-drag: pick several" : " · right-click: menu · right-drag: pick several tiles");
        }
        _eventInfo.Text = text;
        chip.IsVisible = text.Length > 0;
    }

    // ---------------------------------------------------------------- the ghost: the brush under the mouse

    /// <summary>What a click will put, see-through under the mouse: the tiles, the room's piece, the sprite.</summary>
    private void UpdateGhost()
    {
        _map.Ghost = null;
        if(PaintingOnMap)return;
        if (_open == null || _openPicture == null) return;
        if(_tool==PaintTool.Pencil&&_placing is {Kind:PlaceKind.Prefab} prop&&prop.Value>=0&&prop.Value<MapPrefabs.All.Count){_map.Ghost=PrefabArt(MapPrefabs.All[prop.Value].Id);_map.GhostRect=new Rect(0,0,16,16);return;}
        if (InRoomObjects)
        {
            if (ActiveGroup is { } group && _tool == PaintTool.Pencil)
            {
                _map.Ghost = _groupGhost;
                _map.GhostRect = new Rect(0,0,group.Width*8,group.Height*8);
                return;
            }
            if (_tool == PaintTool.Pencil && _placing == null && _brushPiece is { } p)
            {
                var pic = new Picture(p.W * 8, p.H * 8);
                for (int i = 0; i < p.Rgba.Length; i++)
                {
                    uint c = p.Rgba[i];
                    pic.Bgra[i * 4] = (byte)(c >> 16); pic.Bgra[i * 4 + 1] = (byte)(c >> 8); pic.Bgra[i * 4 + 2] = (byte)c; pic.Bgra[i * 4 + 3] = (byte)(c >> 24);
                }
                _map.Ghost = Bitmaps.From(pic);
                _map.GhostRect = new Rect(0, 0, pic.Width, pic.Height);
            }
            else if (_tool == PaintTool.Pencil && _placing is { Kind: PlaceKind.Sprite } sp && _spritePictures.TryGetValue(sp.Value, out var sb) && sb != null)
            {
                _map.Ghost = sb;
                _map.GhostRect = new Rect(8 - sb.PixelSize.Width / 2.0, 16 - sb.PixelSize.Height, sb.PixelSize.Width, sb.PixelSize.Height);
            }
            return;
        }
        if (_tool == PaintTool.Pencil && _placing is { Kind: PlaceKind.Sprite } s && _spritePictures.TryGetValue(s.Value, out var bmp) && bmp != null)
        {
            _map.Ghost = bmp;
            _map.GhostRect = new Rect(8 - bmp.PixelSize.Width / 2.0, 16 - bmp.PixelSize.Height, bmp.PixelSize.Width, bmp.PixelSize.Height);
            return;
        }
        if (_tool==PaintTool.Surface && RegionSurface) return;
        if (!CanPaint || _placing != null || _tool == PaintTool.Select || _tool == PaintTool.Terrain && !TerrainSampleReady || _tool == PaintTool.Surface && !SurfaceSampleReady) return;
        int[,] b = _tool == PaintTool.Eraser ? new[,] { { GroundOf(OpenKey) } } : _tool == PaintTool.Terrain ? TerrainBrushRules.OuterSample(_brush) : _tool == PaintTool.Surface ? new int[,]{{SurfaceMaterial}} : _brush;
        int bh = b.GetLength(0), bw = b.GetLength(1);
        var ghost = new Picture(bw * 16, bh * 16);
        for (int y = 0; y < bh; y++)
            for (int x = 0; x < bw; x++)
                if (b[y, x] >= 0 && _openPicture.TilePictures.TryGetValue(b[y, x], out var px)) GameEngine.Blit(ghost, px, x * 16, y * 16);
        _map.Ghost = Bitmaps.From(ghost);
        _map.GhostRect = new Rect(0, 0, ghost.Width, ghost.Height);
    }

    // the ground of an area: its most common tile (the eraser puts it back)
    private int GroundOf(int area)
    {
        if (_ground.TryGetValue(area, out int g)) return g;
        var t = _work[area];
        return _ground[area] = t.Cast<int>().GroupBy(v => v).OrderByDescending(k => k.Count()).First().Key;
    }

    // ---------------------------------------------------------------- the pencil's line, the shapes, the eraser

    private static IEnumerable<PixelPoint> LineCells(PixelPoint a, PixelPoint b)
    {
        int x0 = a.X, y0 = a.Y, x1 = b.X, y1 = b.Y, dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, e = dx + dy;
        while (true)
        {
            yield return new PixelPoint(x0, y0);
            if (x0 == x1 && y0 == y1) yield break;
            int e2 = 2 * e;
            if (e2 >= dy) { e += dy; x0 += sx; }
            if (e2 <= dx) { e += dx; y0 += sy; }
        }
    }

    // a cell of a rectangle in the ellipse it holds
    private static bool InEllipse(PixelRect r, int x, int y)
    {
        double cx = r.X + (r.Width - 1) / 2.0, cy = r.Y + (r.Height - 1) / 2.0, rx = r.Width / 2.0, ry = r.Height / 2.0;
        double u = (x - cx) / rx, v = (y - cy) / ry;
        return u * u + v * v <= 1.0;
    }

    private void EraseTiles(IEnumerable<PixelPoint> cells)
    {
        var t = Painted;
        if (UpperPainting) { Apply(cells.Where(c => c.X >= 0 && c.Y >= 0 && c.X < t.GetLength(1) && c.Y < t.GetLength(0)).Select(c => (c.X, c.Y, -1))); return; }
        int g = GroundOf(OpenKey);
        var own = _work[OpenKey];   // (after the event: the area's own tile back)
        Apply(cells.Where(c => c.X >= 0 && c.Y >= 0 && c.X < t.GetLength(1) && c.Y < t.GetLength(0)).Select(c => (c.X, c.Y, _after ? own[c.Y, c.X] : g)));
    }

    // the room's eraser: the pieces under the mouse gathered while dragging, deleted together when released
    private void EraseGather(PixelPoint c)
    {
        if (ItemAt(c) is { } it && !_erasing.Contains(it)) _erasing.Add(it);
        _map.Boxes = _items.Where(Visible).Select(i => new PixelGrid.Box(i.X, i.Y, i.W, i.H, _erasing.Contains(i) ? Color.Parse("#e7766f") : ItemColor(i), _erasing.Contains(i))).ToList();
    }

    private void EraseRelease()
    {
        var gone = _erasing.ToList();
        _erasing.Clear();
        if (gone.Count == 0) { ShowRoomBoxes(); return; }
        _chosenItem = null;
        RoomChange(w => DeleteItems(w, gone));
    }

    // room things deleted together (each list from its end, so the indexes stay right)
    private static bool DeleteItems(Work w, IEnumerable<RoomItem> items)
    {
        // each piece once (a piece may show more than one frame), the last of each list first
        foreach (var it in items.DistinctBy(i => (i.Kind, i.Layer, i.Index)).OrderByDescending(i => i.Index))
            switch (it.Kind)
            {
                case RoomItemKind.Object: w.Layers[it.Layer].RemoveAt(it.Index); break;
                case RoomItemKind.Door: w.Shape.Doors[it.Layer].RemoveAt(it.Index); break;
                case RoomItemKind.Block: w.Shape.Blocks.RemoveAt(it.Index); break;
                case RoomItemKind.Torch: w.Shape.Torches.RemoveAt(it.Index); break;
            }
        return true;
    }

    // ---------------------------------------------------------------- the pipette (Alt+click)

    /// <summary>What is under the mouse taken as the brush: a sprite or a secret, a room's piece, the tiles (an area).</summary>
    private void PickAt(PixelPoint c)
    {
        var ec = EventCell(c);
        var ev = EventsOn ? _events.FirstOrDefault(e => e.X == ec.X && e.Y == ec.Y && e.Source is OverworldSprite or RmSprite or OverworldSecret or RmSecret) : null;
        if (ev != null)
        {
            _placing = ev.Source switch
            {
                OverworldSprite s => new PlaceBrush(PlaceKind.Sprite, s.Type, Engine.Events.SpriteName(s.Type)),
                RmSprite s => new PlaceBrush(PlaceKind.Sprite, s.Type, Engine.Events.SpriteName(s.Type)),
                OverworldSecret s => new PlaceBrush(PlaceKind.Secret, (int)s.What, Events.SecretName((int)s.What)),
                RmSecret s => new PlaceBrush(PlaceKind.Secret, s.Data, RoomEvents.PotName(s.Data)),
                _ => null,
            };
            _brushPiece = null;
            _templateBrush = null;
            SetTool(PaintTool.Pencil);
            _state.Text = $"Taken: {_placing?.Name} - click to put it elsewhere";
            return;
        }
        if (InRoomObjects)
        {
            if (ItemAt(c) is { Kind: RoomItemKind.Object } it)
            {
                var o = _ro.Get(_open.Id).Objects[it.Layer][it.Index];
                var piece = _pieces.Where(p => p.Family == RoomObjectBytes.Family(o) && p.Id == RoomObjectBytes.Id(o))
                    .OrderBy(p => p.Sx == RoomObjectBytes.SizeX(o) && p.Sy == RoomObjectBytes.SizeY(o) ? 0 : 1).FirstOrDefault();
                if (piece != null)
                {
                    _brushPiece = piece;
                    _placing = null;
                    _templateBrush = null;
                    SetTool(PaintTool.Pencil);
                    _state.Text = $"Taken: {piece.Name} - click to put it elsewhere";
                    return;
                }
            }
            _state.Text = "Nothing to take here.";
            return;
        }
        // an area's tiles: a click one, a drag a block (MapReleased takes them)
        if (!CanPaint) return;
        _routed = 't';
        _picking = true;
        _strokeStart = c;
        _map.Chosen = new PixelRect(c, new PixelSize(1, 1));
    }

    // ---------------------------------------------------------------- the right button: the menu of what is under it

    private int _contextSequence;
    private void MapContext(PixelPoint c, Point at)
    {
        if (PaintingOnMap || GeneratorsOpen || _eventCreationPending || _openEventWindow != null) return;
        if (_open == null) return;
        _contextSequence++;
        var items = ContextItems(c);
        LastMenu = items.OfType<MenuItem>().Select(i => (string)i.Header).ToList();
        if (SelfTesting && !Filming) { _lastMenuItems = items; return; }   // (the test reads it, never shown)
        _lastMenuItems = items;
        var menu = FilmMenu = new ContextMenu();
        foreach (var i in items) menu.Items.Add(i);
        // Anchor to the unscrolled editor surface. Inheriting the map's scroll transform clips popup text.
        menu.Placement = Avalonia.Controls.PlacementMode.Pointer;
        // Wait until pointer release/capture is finished; otherwise the same release dismisses the popup.
        Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_open != null && FilmMenu == menu) menu.Open((Control)Content); });
    }

    /// <summary>The editor filmed (SelfTest.Film): its menus really opened, to be seen.</summary>
    internal static bool Filming;
    internal ContextMenu FilmMenu { get; private set; }
    internal void TestMapMenu(PixelPoint c) => MapContext(c, _map.PointOf(c));

    /// <summary>The last menu asked for (the test's eyes), and a click on one of its lines.</summary>
    internal List<string> LastMenu { get; private set; } = new();
    private List<Control> _lastMenuItems = new();
    internal void TestMenuClick(string startsWith) => TestClick(_lastMenuItems.OfType<MenuItem>(), startsWith);
    private IEnumerable<MenuItem> QuickItems => _lastMenuItems.OfType<MenuItem>().First(i => (string)i.Header == "Quick event").Items.OfType<MenuItem>();
    internal List<string> LastQuick => QuickItems.Select(i => (string)i.Header).ToList();
    internal void TestQuickClick(string startsWith) => TestClick(QuickItems, startsWith);
    internal void TestSpawnClick(string startsWith) => TestClick(_lastMenuItems.OfType<MenuItem>().First(i=>(string)i.Header=="Place here").Items.OfType<MenuItem>(),startsWith);
    private static void TestClick(IEnumerable<MenuItem> items, string startsWith) =>
        items.First(i => ((string)i.Header).StartsWith(startsWith, StringComparison.Ordinal)).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));

    /// <summary>The menu of a cell: what is there (open it, go where it leads, choose it), the choice's commands, take, paste, new things, the map.</summary>
    internal List<Control> ContextItems(PixelPoint c)
    {
        var l = new List<Control>();
        MenuItem Item(string header, Action a, string keys = null, bool on = true)
        {
            var i = new MenuItem { Header = header, IsEnabled = on };
            if (keys != null) i.InputGesture = SystemKeys.Gesture(keys);
            i.Click += (_, _) => a();
            l.Add(i);
            return i;
        }
        var ec = EventCell(c);
        var here = _events.Where(e => e.X == ec.X && e.Y == ec.Y).ToList();
        var destinations=InteriorContextItems(_open,ec,_events);
        if(destinations.Count>0){l.AddRange(destinations);l.Add(new Separator());}
        void RoomPieces()
        {
            if (!InRoomObjects) return;
            var onDoor = _items.FirstOrDefault(i => i.Kind == RoomItemKind.Door && i.Contains(c.X * 8 + 4, c.Y * 8 + 4)
                && !_layerHidden[i.Layer] && !_layerLocked[i.Layer]);
            if (onDoor != null)
                Item("Edit wall door…", () => InspectWallDoor(onDoor));
            else if (DoorAtSlot(c) is { } existing)
                Item("Inspect nearest door…", () => InspectWallDoor(existing));
            else
                Item("Place wall door here", () => PutDoor(c, (int)RoomDoorType.Normal), null, DoorLayerAvailable());
            if (!EventsOn && ItemAt(c) is { Kind: RoomItemKind.Object } piece)
            {
                Item($"Inspect {piece.Name}…", () => { ChooseOnly(item: piece); OpenInspector(SideTab.Edit, true); });
                Item("Draw with this piece", () => PickAt(c));
            }
        }
        if (here.Count == 0) RoomPieces();   // (an event under the mouse comes first)
        // RPG Maker 2003's menu of the event layer: the event here, a new one, the clipboard, Link's start, a test
        foreach (var ev in here)
        {
            var e = ev;
            Item($"Open: {e.Title}…", () => _ = EditEvent(e), "Enter", CanEditEvents && e.Source != null);
            if(!EventsOn && e.Source != null) Item("Select event: "+e.Title, () => { SetLayer(EditLayer.Events); InspectMode(); ChooseUnder(c,false); });

        }
        if (here.Count > 0) RoomPieces();
        // (one that hides something is an event here already)
        if (PotAt(c) >= 0 && here.All(e => e.Source is not RmSecret))
            Item("What this pot hides…", () => _ = NewEvent(() => HideInRoom(c, -1)), null, CanEditEvents);
        if (here.Count == 0)
        {
            void Create(string kind)
            {
                if (!EventsOn) SetLayer(EditLayer.Events);
                int preset = Array.FindIndex(QuickEvents, q => q.Kind == kind) + 1;
                CampaignAction = PlaceEventPreset(new PlaceBrush(PlaceKind.Script, preset, EventPreset(kind).Title), ec);
            }
            Item("New event…", () => Create("blank"), null, CanEditEvents && !_bookBroken);
            Item("Door to another map here…", () => Create("door"), null, CanEditEvents && !_bookBroken);
        }
        if (CanEditEvents && !_bookBroken)
        {
            var spawn = new MenuItem { Header = "Place here", IsEnabled = here.All(e => e.Source == null) };
            foreach (var name in PlacementCategoriesForMap())
            {
                var category = name;
                var item = new MenuItem { Header = category + "..." };
                item.Click += (_,_) => OpenPlacementPalette(category, c);
                spawn.Items.Add(item);
            }
            l.Add(spawn);
        }
        if (CanPaint && !EventsOn && !InRoomObjects)
        {
            Item("Pick this tile and draw with it", () => { PickAt(c); if (_picking) MapReleased(c); }, "I");
            if ((uint)c.Y < Painted.GetLength(0) && (uint)c.X < Painted.GetLength(1) && Painted[c.Y, c.X] >= 0)
                Item($"Replace {(_selTiles is { } chosenTiles && chosenTiles.Contains(c) ? "the" : "all")} {Alike(c).Count:n0} equal tiles{(_selTiles is { } inside && inside.Contains(c) ? " chosen" : "")} with the chosen one", () => ReplaceAlike(c), null, !(_brush.Length == 1 && _brush[0, 0] == Painted[c.Y, c.X]));
        }
        var quick = new MenuItem { Header = "Quick event", IsEnabled = CanEditEvents };
        foreach (var n in NewItems(ec)) quick.Items.Add(n);
        l.Add(quick);
        if (InRoomObjects && ItemAt(c) is { Kind: RoomItemKind.Block or RoomItemKind.Torch } it && !EventsOn)
            Item($"Settings of {it.Name}…", () => { ChooseOnly(item: it); OpenInspector(SideTab.Edit, true); });
        l.Add(new Separator());
        // the things chosen (or the one under the mouse)
        if (!InSelection(c) && !ChooseUnder(c, add: false)) ClearSelection();
        bool chosen = HasSelection;
        Item("Cut", CutToClipboard, "Ctrl+X", chosen);
        Item("Copy", CopyToClipboard, "Ctrl+C", chosen);
        Item("Paste", () => PasteFromClipboard(c), "Ctrl+V");
        Item("Duplicate", () => _ = DuplicateSelection(), "Ctrl+D", chosen);
        Item("Delete", () => DeleteSelection(), "Delete", chosen);
        Item("Select / stop placing", InspectMode, "S");
        Item("Select all", SelectAll, "Ctrl+A");
        if (OpenPaints && !EventsOn) Item("Select tile rectangle…", () =>
        {
            ClearSelection(); SetTool(PaintTool.Select);
            _state.Text = "Drag a rectangle over the tiles, then Ctrl+C. Ctrl+V pastes in another editor with the source appearance.";
        });
        l.Add(new Separator());
        if (_openPicture != null && _open?.Kind is MapKind.Field or MapKind.Area or MapKind.Room)
            Item($"Play from here ({ec.X}, {ec.Y})", () => _ = TestHere(ec));
        if (CanStartHere) Item("Set Link's start here", () => SetStart(ec));
        else Item("Set Link's start here (on your own maps)", () => { }, null, false);
        Item("Test play", () => _ = TestPlay(), "F9");
        foreach (var ev in here)
            if (LeadsTo(ev) is { } node) { var e = ev; Item($"Go to {node.Name}", () => Travel(e), "Ctrl+Enter"); }
        if (_travelBack.Count > 0) Item($"Back to {_travelBack.Peek().Map.Name}", () => _ = TravelBack(), "Alt+Left");
        l.Add(new Separator());
        Item("Map properties…", () => _ = EditProperties(), "Ctrl+P");
        return l;
    }

    // ---------------------------------------------------------------- the double click: open what is under it

    private void MapDoubleClicked(PixelPoint c)
    {
        if (_eventCreationPending || _openEventWindow != null) return;
        if(PaintingOnMap)return;
        if (_open == null) return;
        var ec = EventCell(c);
        if (EventsOn)
        {
            // RPG Maker's event layer: an event's window, or a new event on an empty cell
            var ev = _events.FirstOrDefault(e => e.X == ec.X && e.Y == ec.Y && e.Source != null);
            if (ev != null) { if (CanEditEvents) _ = EditEvent(ev); return; }
            if (PotAt(c) >= 0) { if (CanEditEvents) _ = NewEvent(() => HideInRoom(c, -1)); return; }   // (a pot: what it hides)
            if (CanEditEvents && _events.All(e => e.X != ec.X || e.Y != ec.Y)) CampaignAction = PlaceEventPreset(new PlaceBrush(PlaceKind.Script, 0, "Blank event"), ec);
            return;
        }
        // a room's piece: its settings (a door's type, a chest's content...)
        if (InRoomObjects && ItemAt(c) is { } it) { ChooseOnly(item: it); OpenInspector(SideTab.Edit, true); }
    }

    // ---------------------------------------------------------------- the keyboard

    // a field, a list or a number being used: its keys are its own
    private static bool Typing(object source)
    {
        for (var v = source as Visual; v != null; v = v.GetVisualParent())
            if (v is TextBox or ComboBox or NumericUpDown or ListBox or Slider or AutoCompleteBox or Calendar) return true;
        return false;
    }

    private void OnKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && _space) { _space = false; _map.PanKey = false; UpdateCursor(); }
        if (e.Key is Key.LeftAlt or Key.RightAlt) { _alt = false; UpdateCursor(); e.Handled = true; }
    }

    // ---- the self test's hands
    internal double MapScale => MapZoom;
    internal Vector MapOffset => _mapScroll.Offset;
    internal string HintText => _eventInfo.Text;
    internal string CellText => _cell.Text;
    internal StandardCursorType CursorShown => _cursors.FirstOrDefault(k => k.Value == _map.Cursor).Key;
    internal bool GhostShown => _map.Ghost != null;
    internal PaintTool Tool => _tool;
    internal PlaceBrush Placing => _placing;
    internal RoomPiece BrushPiece => _brushPiece;
    internal int[,] Brush => _brush;
    internal void TestKey(Key k, KeyModifiers m = KeyModifiers.None, object source = null)
    {
        var e = new KeyEventArgs { Key = k, KeyModifiers = m, RoutedEvent = KeyDownEvent, Source = source ?? _map };
        OnKey(this, e);
    }
    internal TextBox SearchBox => _search;
    internal Point ViewPoint(PixelPoint c) => _map.TranslatePoint(_map.PointOf(c), _mapScroll) ?? default;
    internal void TestBrush(PlaceBrush b) { _placing = b; _brushPiece = null; SetTool(PaintTool.Pencil); }
    internal void TestKeyUp(Key k) => OnKeyUp(this, new KeyEventArgs { Key = k, RoutedEvent = KeyUpEvent, Source = _map });
}
