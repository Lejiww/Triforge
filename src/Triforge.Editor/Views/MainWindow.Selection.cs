using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Views;

/// <summary>
/// The arrow's choice, as the drawing programs have it: a click chooses the thing under the mouse (Shift or Ctrl adds
/// it or takes it away), a drag on the ground draws a rectangle that chooses what is inside it (the events, a room's
/// pieces, an area's tiles); the things chosen are moved together by the mouse (their pictures follow it) or the
/// arrows (Shift: four tiles), copied (Ctrl+C), cut (Ctrl+X), pasted where the mouse is (Ctrl+V; on another map too:
/// an area's sprites become a room's and back), duplicated (Ctrl+D), deleted (Del). Each of these is one step to undo.
/// </summary>
public sealed partial class MainWindow
{
    private readonly List<MapEvent> _selEvents = new();
    private readonly List<RoomItem> _selItems = new();
    private PixelRect? _selTiles;              // an area's tiles chosen (cells)
    private PixelRect? _band;                  // the rectangle being drawn (the map's cells)
    private PixelPoint _bandStart, _moveFrom;
    private bool _bandAdd;
    private Clip _clip;

    /// <summary>What was copied: an area's tiles, events, a room's pieces (each from the choice's top left, in the map's cells).</summary>
    private sealed class Clip
    {
        public string From;
        public bool FromRoom;
        public TileLook RoomArt;
        public int[,] Tiles;
        public int Look, Tileset;    // the area they have their pictures from, the tileset their own tiles are of
        public PixelPoint TilesAt;   // where the tiles start from the top left (16-pixel cells)
        public readonly List<(object Source, EventKind Kind, int Dx, int Dy)> Events = new();   // 16-pixel cells
        public readonly List<(RoomObject O, RmChest Chest, RmSecret Pot, int Layer, int Dx, int Dy)> Objects = new();   // 8-pixel cells
        public readonly List<(bool Torch, ushort Place, int Dx, int Dy)> Places = new();
        public readonly List<(int Layer, RoomDoor Door)> Doors = new();
        public PixelPoint Size;      // the choice's size (the map's cells)
    }

    private bool HasSelection => _selEvents.Count > 0 || _selItems.Count > 0 || _selTiles != null;

    private bool InSelection(PixelPoint? c)
    {
        if (c is not { } p) return false;
        if (_selTiles is { } t && !InRoomObjects && t.Contains(p)) return true;
        var ec = EventCell(p);
        if (_selEvents.Any(e => e.X == ec.X && e.Y == ec.Y)) return true;
        return InRoomObjects && _selItems.Any(i => i.Contains(p.X * 8 + 4, p.Y * 8 + 4));
    }

    private string SelectionName()
    {
        int n = _selEvents.Count + _selItems.Count;
        var parts = new List<string>();
        if (n == 1) parts.Add(_selEvents.FirstOrDefault()?.Title ?? _selItems[0].Name);
        else if (n > 1) parts.Add($"{n} things");
        if (_selTiles is { } t) parts.Add($"{t.Width} × {t.Height} tiles");
        return parts.Count == 0 ? "nothing" : string.Join(" + ", parts);
    }

    private void ClearSelection()
    {
        _selEvents.Clear();
        _selItems.Clear();
        _selTiles = null;
        if (_kitStretch != null) { _kitStretch = null; _kitStretchTo = null; _map.Floating = null; _map.Band = null; }   // (Esc while a construction is pulled: as it was)
        SyncChosen();
    }

    /// <summary>Only this thing chosen.</summary>
    private void ChooseOnly(MapEvent ev = null, RoomItem item = null)
    {
        _selEvents.Clear();
        _selItems.Clear();
        _selTiles = null;
        if (ev != null) _selEvents.Add(ev);
        if (item != null) _selItems.Add(item);
        SyncChosen();
    }

    // the thing under a cell chosen (added, or taken away with add), its events first
    private bool ChooseUnder(PixelPoint c, bool add)
    {
        var ec = EventCell(c);
        bool room = InRoomObjects;
        // (the layer chosen decides: the event layer its events, a room's layers of tiles their pieces)
        var here = EventsOn ? _events.Where(e => e.X == ec.X && e.Y == ec.Y && (!room || e.Source is not RmChest and not RmSecret)).ToList() : new List<MapEvent>();
        var ev = here.FirstOrDefault(e => e.Source != null) ?? here.FirstOrDefault();
        var item = ev == null && room && !EventsOn ? ItemAt(c) : null;
        if (ev == null && item == null) return false;
        if (!add) { ChooseOnly(ev, item); return true; }
        if (ev != null) { if (_selEvents.Contains(ev)) _selEvents.Remove(ev); else _selEvents.Add(ev); }
        if (item != null) { if (_selItems.Contains(item)) _selItems.Remove(item); else _selItems.Add(item); }
        SyncChosen();
        return true;
    }

    /// <summary>The Edit tab's thing (the first chosen) and the marks, after the choice changed.</summary>
    private void SyncChosen()
    {
        _inspectCell = _roomHit = null;
        _chosenEvent = _selEvents.FirstOrDefault();
        UpdateEventBrowserSelection();
        _evCell = _chosenEvent != null ? new PixelPoint(_chosenEvent.X, _chosenEvent.Y) : null;
        _chosenItem = _selItems.FirstOrDefault();
        _map.Chosen = _selTiles;
        ShowMarkers();
        ShowRoomBoxes();
        if (_tab == SideTab.Edit) BuildEditPanel();
        UpdateHint();
        UpdateCursor();
    }

    /// <summary>The choice found again in the events and pieces read again (after a change, they are new objects).</summary>
    private void ResolveSelection()
    {
        var evs = _selEvents.Select(s => _events.FirstOrDefault(e => e.Kind == s.Kind && Equals(e.Source, s.Source) && (s.Source != null || e.X == s.X && e.Y == s.Y))).Where(e => e != null).ToList();
        _selEvents.Clear();
        _selEvents.AddRange(evs);
        var its = _selItems.Select(s => _items.FirstOrDefault(i => i.Kind == s.Kind && i.Layer == s.Layer && i.Index == s.Index)).Where(i => i != null).ToList();
        _selItems.Clear();
        _selItems.AddRange(its);
        if (_chosenEvent != null && !_selEvents.Contains(_chosenEvent))
            _chosenEvent = _events.FirstOrDefault(e => e.Kind == _chosenEvent.Kind && Equals(e.Source, _chosenEvent.Source));
        // a thing chosen another way (put, its card clicked): it alone is the choice
        if (_chosenEvent != null && !_selEvents.Contains(_chosenEvent))
        {
            _selEvents.Clear(); _selItems.Clear(); _selTiles = null;
            _map.Chosen = null;
            _selEvents.Add(_chosenEvent);
        }
    }

    public void SelectAll()
    {
        if (_open == null) return;
        SetTool(PaintTool.Select);
        _selEvents.Clear();
        if (EventsOn) _selEvents.AddRange(_events.Where(e => e.Source != null && (!InRoomObjects || e.Source is not RmChest and not RmSecret)));
        _selItems.Clear();
        if (InRoomObjects && !EventsOn) _selItems.AddRange(_items.Where(Choosable));
        _selTiles = CanMoveTiles && !EventsOn ? new PixelRect(0, 0, _map.Columns, _map.Rows) : null;
        SyncChosen();
    }

    // ---------------------------------------------------------------- the arrow on the map

    private void SelectPressed(PixelPoint c)
    {
        var keys = _map.Modifiers;
        bool add = (keys & (KeyModifiers.Shift | KeyModifiers.Control)) != 0;
        // a handle of the piece chosen: it stretches
        if (!add && HandleAt(c) is { } handle) { StretchPressed(handle); return; }
        if(!add && SelectKit(c)){_routed='k';return;}
        bool onThing = ThingUnder(c);
        if (add)
        {
            // Shift or Ctrl: a click adds the thing or takes it away, a drag draws a rectangle anywhere (a room is all pieces)
            _routed = 'b';
            _bandAdd = true;
            _bandStart = c;
            _band = new PixelRect(c, new PixelSize(1, 1));
            _map.Band = _band;
            return;
        }
        if (onThing && !InSelection(c)) ChooseUnder(c, false);
        if (onThing || InSelection(c))
        {
            ShowTab(onThing ? SideTab.Edit : _tab);
            // a room's door alone: moved along its walls (the room's own way)
            if (_selItems.Count == 1 && _selEvents.Count == 0 && _selItems[0].Kind == RoomItemKind.Door)
            {
                _routed = 'r';
                _roomDragFrom = c;
                _roomDragging = true;
                return;
            }
            _routed = 'm';
            _moveFrom = c;
            LiftSelection();
            return;
        }
        // the ground: a rectangle to choose what is inside
        ClearSelection();
        _bandAdd = false;
        _routed = 'b';
        _bandStart = c;
        _band = new PixelRect(c, new PixelSize(1, 1));
        _map.Band = _band;
    }

    private bool ThingUnder(PixelPoint c)
    {
        var ec = EventCell(c);
        bool room = InRoomObjects;
        if (EventsOn) return _events.Any(e => e.X == ec.X && e.Y == ec.Y && (!room || e.Source is not RmChest and not RmSecret));
        return room && ItemAt(c) != null;
    }

    private void SelectDragged(PixelPoint c)
    {
        if (_routed == 'h') { StretchDragged(c); return; }
        if (_routed == 'b')
        {
            _band = Span(_bandStart, c);
            _map.Band = _band;
            UpdateHint();
            return;
        }
        if (_routed == 'm')
        {
            // the things chosen follow the mouse, their pictures with them
            int cell = InRoomObjects ? 8 : 16;
            var d = new Vector((c.X - _moveFrom.X) * cell, (c.Y - _moveFrom.Y) * cell);
            _map.LiftOffset = d;
            if (_selItems.Count > 0)
                _map.Boxes = _items.Where(Visible).Select(i => _selItems.Contains(i) ? new PixelGrid.Box(i.X + (int)d.X, i.Y + (int)d.Y, i.W, i.H, kChosenColor, true) : new PixelGrid.Box(i.X, i.Y, i.W, i.H, ItemColor(i))).ToList();
        }
    }

    private async void SelectReleased(PixelPoint c)
    {
        if (_routed == 'h') { StretchReleased(); return; }
        if (_routed == 'b')
        {
            var r = _band ?? new PixelRect(c, new PixelSize(1, 1));
            _band = null;
            _map.Band = null;
            if (_bandAdd && r.Width == 1 && r.Height == 1) { ChooseUnder(c, true); return; }
            ChooseInside(r);
            if (!HasSelection && r.Width == 1 && r.Height == 1 && !_bandAdd) InspectCell(c);
            return;
        }
        if (_routed == 'm')
        {
            var from = _moveFrom;
            if (InRoomObjects && from != c && _map.Floating != null)
            {
                // a room's pieces: their picture stays where they go till the game has drawn the room again
                var at = _map.FloatingRect.Translate(_map.LiftOffset);
                DropLift();
                _map.Floating = _floatKept;
                _map.FloatingRect = at;
                await MoveSelection(c.X - from.X, c.Y - from.Y);
                _map.Floating = null;
                return;
            }
            DropLift();
            if (from != c) await MoveSelection(c.X - from.X, c.Y - from.Y);
        }
    }

    // what is inside a rectangle of the map's cells chosen (added to the choice)
    private void ChooseInside(PixelRect r)
    {
        bool room = InRoomObjects;
        int cell = room ? 8 : 16;
        var px = new Rect(r.X * cell, r.Y * cell, r.Width * cell, r.Height * cell);
        foreach (var e in EventsOn ? _events : new List<MapEvent>())
        {
            if (e.Source == null || room && e.Source is RmChest or RmSecret || _selEvents.Contains(e)) continue;
            if (px.Contains(new Point(e.Px >= 0 ? e.Px : e.X * 16 + 8, e.Py >= 0 ? e.Py : e.Y * 16 + 8))) _selEvents.Add(e);
        }
        if (room && !EventsOn)
            foreach (var i in _items.Where(Choosable))
                if (!_selItems.Contains(i) && px.Contains(new Point(i.X + i.W / 2.0, i.Y + i.H / 2.0))) _selItems.Add(i);
        if (!room && !EventsOn && CanMoveTiles && (r.Width > 1 || r.Height > 1)) _selTiles = r;
        SyncChosen();

    }

    // the choice lifted: its marks and its tiles follow the mouse
    private void LiftSelection()
    {
        ShowMarkers();
        if (_selTiles is { } t && !InRoomObjects)
        {
            var src = _openPicture.Picture;
            var pic = new Picture(t.Width * 16, t.Height * 16);
            for (int y = 0; y < pic.Height; y++)
                Array.Copy(src.Bgra, ((t.Y * 16 + y) * src.Width + t.X * 16) * 4, pic.Bgra, y * pic.Width * 4, pic.Width * 4);
            _map.Floating = Bitmaps.From(pic);
            _map.FloatingRect = new Rect(t.X * 16, t.Y * 16, pic.Width, pic.Height);
        }
        else if (InRoomObjects) FloatChosenPieces();
        _floatKept = _map.Floating;
        _lifting = true;
        ShowMarkers();
    }

    private bool _lifting;
    private Avalonia.Media.IImage _floatKept;

    private void DropLift()
    {
        _lifting = false;
        _map.Floating = null;
        _map.LiftOffset = default;
        ShowMarkers();
        ShowRoomBoxes();
    }

    // ---------------------------------------------------------------- moving, deleting, copying, pasting

    // the parts of the open map one change of the choice touches (to undo it)
    private string[] ChoiceParts()
    {
        var parts = EventParts(_open).ToList();
        if (OpenPaints) parts.Add(UpperPainting?AuthoredUpperPart:$"tiles:{OpenKey}");
        if (InRoomObjects) { parts.Add($"ro:{_open.Id}"); parts.Add($"rm:{_open.Id}"); }
        return parts.Distinct().ToArray();
    }

    /// <summary>The choice moved by whole cells of the map (a room's: 8 pixels; its events go by 16).</summary>
    public async Task MoveSelection(int dx, int dy, string label = null)
    {
        if (!HasSelection || _open == null || dx == 0 && dy == 0) return;
        if(_selTiles is {} kitRegion && KitIntersect(kitRegion)){_state.Text="A stretchable piece is in there: drag its handles, or turn it into plain tiles first.";return;}
        await _gate.WaitAsync();
        try
        {
            bool room = InRoomObjects;
            var step = Begin(label ?? "Move " + SelectionName(), ChoiceParts());
            // the tiles: lifted, their place given the ground, put down further
            if (_selTiles is { } t && CanMoveTiles)
            {
                bool upper = UpperPainting;
                var tiles = Painted;
                int w = tiles.GetLength(1), h = tiles.GetLength(0);
                var moved = new PixelRect(Math.Clamp(t.X + dx, 0, w - t.Width), Math.Clamp(t.Y + dy, 0, h - t.Height), t.Width, t.Height);
                var lifted = new int[t.Height, t.Width];
                for (int y = 0; y < t.Height; y++) for (int x = 0; x < t.Width; x++) lifted[y, x] = tiles[t.Y + y, t.X + x];
                int g = upper ? -1 : GroundOf(OpenKey);   // (the upper layer: nothing left there)
                var changes = new List<(int, int, int)>();
                for (int y = 0; y < t.Height; y++) for (int x = 0; x < t.Width; x++) changes.Add((t.X + x, t.Y + y, g));
                for (int y = 0; y < t.Height; y++) for (int x = 0; x < t.Width; x++) changes.Add((moved.X + x, moved.Y + y, lifted[y, x]));
                Apply(changes);
                if (!upper && !TilesIntoGame(step)) return;
                _selTiles = moved;
            }
            // the events, by 16-pixel cells (a room's: half the room's cells)
            int ex = room ? dx / 2 : dx, ey = room ? dy / 2 : dy;
            if (room && (ex == 0 && ey == 0) && _selEvents.Count > 0) { ex = Math.Sign(dx); ey = Math.Sign(dy); }
            var evs = _selEvents.ToList();
            _selEvents.Clear();
            foreach (var ev in evs)
                if (MoveNow(ev, new PixelPoint(ev.X + ex, ev.Y + ey)) is { } now) _selEvents.Add(new MapEvent(ev.Kind, 0, 0, ev.Title, ev.Detail) { Source = now });
            // a room's pieces
            if (room && _selItems.Count > 0)
            {
                var items = _selItems.ToList();
                await RoomChangeNow(wk => { foreach (var it in items) MoveItem(wk, it, dx, dy); return true; });
            }
            End(step);
            await RefreshEvents(true);
            if (room) { await RefreshItems(); }
            SyncChosen();
        }
        finally { _gate.Release(); }
    }

    // an area's tiles as they are now given to its map (a full table: the step taken back)
    private bool TilesIntoGame(Step step)
    {
        try { StoreTiles(OpenKey, _work[OpenKey]); return true; }
        catch (TableFullException e)
        {
            _ = Revert(step);
            _state.Text = e.Message;
            if (!SelfTesting) _ = Dialogs.Ask(this, "The game's table is full", e.Message, "OK");
            return false;
        }
    }

    private static void MoveItem(Work w, RoomItem it, int dx, int dy)
    {
        switch (it.Kind)
        {
            case RoomItemKind.Object:
                var e = w.Layers[it.Layer][it.Index];
                e.O = RoomObjectBytes.At(e.O, Clamp(e.O.X + dx, RoomObjectBytes.MaxX(RoomObjectBytes.Family(e.O))), Clamp(e.O.Y + dy, 63));
                break;
            case RoomItemKind.Block: w.Shape.Blocks[it.Index] = MovedPlace(w.Shape.Blocks[it.Index], dx, dy); break;
            case RoomItemKind.Torch: w.Shape.Torches[it.Index] = MovedPlace(w.Shape.Torches[it.Index], dx, dy); break;
            case RoomItemKind.Door:
                var d = w.Shape.Doors[it.Layer][it.Index];
                int step = (int)d.Side < 2 ? dx : dy;
                int pos = Math.Clamp(d.Position + step, 0, 11);
                w.Shape.Doors[it.Layer][it.Index] = new RoomDoor((byte)(d.Lo & 0x0f | (pos & 15) << 4), d.Type);
                break;
        }
    }

    /// <summary>The things chosen deleted (an area's tiles: the ground put back), one step.</summary>
    public async void DeleteSelection(string label = null)
    {
        if (!HasSelection || _open == null) return;
        if(KitSelected()!=null){RemoveKit(false);return;}
        if(_selTiles is {} kitRegion && KitIntersect(kitRegion)){_state.Text="A stretchable piece is in there: click it to delete it, or turn it into plain tiles first.";return;}
        await _gate.WaitAsync();
        try
        {
            var step = Begin((label ?? "Delete ") + SelectionName(), ChoiceParts());
            if (_selTiles is { } t && CanMoveTiles)
            {
                EraseTiles(Enumerable.Range(0, t.Width * t.Height).Select(i => new PixelPoint(t.X + i % t.Width, t.Y + i / t.Width)));
                if (!UpperPainting && !TilesIntoGame(step)) return;
            }
            foreach (var ev in _selEvents.ToList()) DeleteNow(ev);
            if (InRoomObjects && _selItems.Count > 0)
            {
                var items = _selItems.ToList();
                await RoomChangeNow(w => DeleteItems(w, items));
            }
            End(step);
            _selEvents.Clear(); _selItems.Clear(); _selTiles = null; _chosenItem = null; _chosenEvent = null;
            await RefreshEvents(true);
            SyncChosen();
        }
        finally { _gate.Release(); }
    }

    /// <summary>The things chosen copied (kept till another copy, for any map).</summary>
    public bool CopySelection()
    {
        if (!HasSelection || _open == null) { _state.Text = "Nothing chosen to copy."; return false; }
        bool room = InRoomObjects;
        int cell = room ? 8 : 16;
        // the choice's top left (the map's cells)
        var xs = new List<int>(); var ys = new List<int>();
        if (_selTiles is { } t) { xs.Add(t.X); ys.Add(t.Y); }
        foreach (var e in _selEvents) { xs.Add(room ? e.X * 2 : e.X); ys.Add(room ? e.Y * 2 : e.Y); }
        foreach (var i in _selItems) { xs.Add(i.X / 8); ys.Add(i.Y / 8); }
        int ox = xs.Min(), oy = ys.Min();
        var clip = new Clip { From = _open.Name, FromRoom = room, Look = LookArea & 0x7f, Tileset = _open.Kind == MapKind.Field ? _project.Map(_open.Id)?.Tileset ?? 0 : 0 };
        if (_selTiles is { } tt && CanMoveTiles)
        {
            var tiles = Painted;
            clip.Tiles = new int[tt.Height, tt.Width];
            for (int y = 0; y < tt.Height; y++) for (int x = 0; x < tt.Width; x++) clip.Tiles[y, x] = tiles[tt.Y + y, tt.X + x];
            clip.TilesAt = new PixelPoint(tt.X - ox, tt.Y - oy);
        }
        foreach (var e in _selEvents.Where(e => e.Source != null))
        {
            object src = e.Source is ScriptRef sr && Script(sr.Id) is { } s ? CloneScript(s) : e.Source;
            clip.Events.Add((src, e.Kind, room ? e.X - (ox + 1) / 2 : e.X - ox, room ? e.Y - (oy + 1) / 2 : e.Y - oy));
        }
        if (room)
        {
            clip.RoomArt = LocalRoomArt;
            var w = ReadWork(_open.Id);
            foreach (var i in _selItems)
                switch (i.Kind)
                {
                    case RoomItemKind.Object:
                        var en = w.Layers[i.Layer][i.Index];
                        clip.Objects.Add((en.O, en.Chest, en.Pot, i.Layer, en.O.X - ox, en.O.Y - oy));
                        break;
                    case RoomItemKind.Block:
                    case RoomItemKind.Torch:
                        var list = i.Kind == RoomItemKind.Torch ? w.Shape.Torches : w.Shape.Blocks;
                        int tile = (list[i.Index] & 0x3fff) / 2;
                        clip.Places.Add((i.Kind == RoomItemKind.Torch, list[i.Index], tile % 64 - ox, tile / 64 - oy));
                        break;
                    case RoomItemKind.Door:
                        clip.Doors.Add((i.Layer, w.Shape.Doors[i.Layer][i.Index]));
                        break;
                }
        }
        int maxX = xs.Max(), maxY = ys.Max();
        clip.Size = new PixelPoint(maxX - ox + 1, maxY - oy + 1);
        _clip = clip;
        _state.Text = $"Copied: {SelectionName()} (Ctrl+V pastes it where the mouse is, on any map).";
        return true;
    }

    private static ScriptEvent CloneScript(ScriptEvent s)
    {
        var b = new EventBook();
        b.Events.Add(s);
        return EventBook.FromJson(b.ToJson()).Events[0];
    }

    public async void CutSelection()
    {
        if (!CopySelection()) return;
        DeleteSelection("Cut ");
        await Task.CompletedTask;
    }

    /// <summary>The things chosen copied and pasted one tile further (one step).</summary>
    public async Task DuplicateSelection()
    {
        if (!CopySelection()) return;
        bool room = InRoomObjects;
        var xs = new List<int>(); var ys = new List<int>();
        if (_selTiles is { } t) { xs.Add(t.X); ys.Add(t.Y); }
        foreach (var e in _selEvents) { xs.Add(room ? e.X * 2 : e.X); ys.Add(room ? e.Y * 2 : e.Y); }
        foreach (var i in _selItems) { xs.Add(i.X / 8); ys.Add(i.Y / 8); }
        int step = room ? 2 : 1;
        // (in this very window: nothing to compare; what goes over the map's edge is left out, what cannot be doubled is said)
        try { await PasteClip(_clip, new PixelPoint(xs.Min() + step, ys.Min() + step), "Duplicate "); }
        catch (Exception e) { _state.Text = "Could not duplicate the selection: " + e.Message; }
    }

    /// <summary>What was copied put with its top left on a cell of the map open (the map's cells); the things put chosen.</summary>
    public Task Paste(PixelPoint at, string label = "Paste ") => PasteClip(_clip, at, label, _clip == null ? null : EncodeSelection(_clip, UpperPainting));

    private async Task PasteClip(Clip clip, PixelPoint at, string label, SelectionPacket packet = null, bool ours = false)
    {
        if (clip == null || _open == null) { _state.Text = "Nothing copied yet."; return; }
        await _gate.WaitAsync();
        Step step = null;
        try
        {
            if (packet != null) ValidateClipboardTarget(packet, clip, at, ours);
            bool room = InRoomObjects, area = _open.Kind == MapKind.Area;
            var parts = ChoiceParts().Select(p => UpperPainting && p == $"tiles:{OpenKey}" ? AuthoredUpperPart : p);
            // (tiles of a tileset this map has not yet: it gets it)
            var target = _open.Kind == MapKind.Field && clip.Tiles != null && CanMoveTiles ? _project.Map(_open.Id) : null;
            var sources = packet?.Sources.Select(s => s.Tile).ToHashSet() ?? new();
            var needed = target == null ? new() : TilesetsMissing(target, clip.Tiles.Cast<int>().Where(t => !sources.Contains(t)), clip.Tileset).Where(IsPicked).ToList();
            if (packet?.Sources.Any(s => s.Recipe != null) == true || needed.Count > 0) parts = parts.Append("world");
            step = Begin(label + (clip.From == _open.Name ? "" : "from " + clip.From), parts);
            foreach (var set in needed) _project.AddTileset(target, set.Id);
            if (needed.Count > 0 && OwnOf(target.Id) is { } drawn)
            {
                for (int i = 0; i < drawn.Pictures.Count; i++) if (drawn.Pictures[i] != null) _openPicture.TilePictures.TryAdd(BookMap.OwnBase + i, drawn.Pictures[i]);
                OverworldTiles.OwnTypes = _project.TypesOf(target);
            }
            var skipped = new List<string>();
            _selEvents.Clear(); _selItems.Clear(); _selTiles = null; _chosenItem = null; _chosenEvent = null;
            // the tiles: an area's only
            if (clip.Tiles != null)
            {
                if (CanMoveTiles)
                {
                    var put = packet != null ? await TakePortableTiles(packet, clip) : await Taken(clip.Tiles, clip.Look, clip.Tileset);
                    var tiles = Painted;
                    int w = tiles.GetLength(1), h = tiles.GetLength(0);
                    int x0 = at.X + clip.TilesAt.X, y0 = at.Y + clip.TilesAt.Y;
                    var changes = new List<(int, int, int)>();
                    for (int y = 0; y < clip.Tiles.GetLength(0); y++)
                        for (int x = 0; x < clip.Tiles.GetLength(1); x++)
                            if (x0 + x >= 0 && y0 + y >= 0 && x0 + x < w && y0 + y < h && (put[y, x] >= 0 || UpperPainting)) changes.Add((x0 + x, y0 + y, put[y, x]));
                    if (UpperPainting) { ApplyAuthoredUpper(changes); ShowUpperView(); }
                    else Apply(changes);
                    if (!UpperPainting)
                    {
                        if (packet != null) { TestClipboardBeforeStore?.Invoke(); StoreTiles(OpenKey, _work[OpenKey]); }
                        else if (!TilesIntoGame(step)) return;
                    }
                    int cx = Math.Clamp(x0, 0, w - 1), cy = Math.Clamp(y0, 0, h - 1);
                    _selTiles = new PixelRect(cx, cy, Math.Min(clip.Tiles.GetLength(1), w - cx), Math.Min(clip.Tiles.GetLength(0), h - cy));
                }
                else skipped.Add("the tiles (a room has none)");
            }
            // the events (16-pixel cells)
            var ec = room ? new PixelPoint(at.X / 2, at.Y / 2) : at;
            var made = new List<object>();
            foreach (var (src, kind, dx, dy) in clip.Events)
            {
                int x = ec.X + dx, y = ec.Y + dy;
                object m = src switch
                {
                    OverworldSprite s when area && _open.Id < 0x90 => Add(() => { var n = new OverworldSprite(x, y, s.Type) { Variant = s.Variant }; SetSpritesOf(l => l.Add(n)); return n; }),
                    RmSprite s when area && _open.Id < 0x90 => Add(() => { var n = new OverworldSprite(x, y, s.Type) { Variant = s.Variant }; SetSpritesOf(l => l.Add(n)); return n; }),
                    OverworldSprite s when room => Add(() => { var n = new RmSprite((byte)(y & 31), (byte)(x & 31), (byte)s.Type) { Variant = s.Variant }; SetRoomSpritesOf(l => l.Add(n)); return n; }),
                    RmSprite s when room => Add(() => { var n = s.At(x, y); SetRoomSpritesOf(l => l.Add(n)); return n; }),
                    OverworldSecret s when area && _open.Id < 0x80 => Add(() => { var n = new OverworldSecret(x, y, s.What, s.TopBit); SetSecretsOf(l => l.Add(n)); return n; }),
                    OverworldSecret s when _open.Kind == MapKind.Field && (int)s.What < 0x80 => Add(() => Hide(x, y, (int)s.What)),
                    OverworldDoor d when area => Add(() => { var n = new OverworldDoor(_open.Id, x - 1, y - 1, d.Entrance); SetDoorsOf(kind == EventKind.Hole, l => l.Add(n)); return n; }),
                    ScriptEvent s => Add(() =>
                    {
                        var n = CloneScript(s);
                        n.Id = _book.NewEventId();
                        n.Map = OpenMapKey; n.X = x; n.Y = y;
                        _book.Events.Add(n);
                        return new ScriptRef(n.Id);
                    }),
                    _ => null,
                };
                if (m != null) made.Add(m);
                else skipped.Add(kEventLook[kind].Name.ToLowerInvariant());
            }
            // a room's pieces (8-pixel cells), with their chests' contents and pots' secrets
            var newItems = new List<(RoomItemKind, int Layer, int Index)>();
            if (room && (clip.Objects.Count > 0 || clip.Places.Count > 0 || clip.Doors.Count > 0))
                await RoomChangeNow(w =>
                {
                    foreach (var (o, chest, pot, layer, dx, dy) in clip.Objects)
                    {
                        var no = RoomObjectBytes.At(o, Clamp(at.X + dx, RoomObjectBytes.MaxX(RoomObjectBytes.Family(o))), Clamp(at.Y + dy, 63));
                        if (no.Look == null && clip.RoomArt != LocalRoomArt && RoomLook.CanCarryArt(RoomObjectBytes.Family(o), RoomObjectBytes.Id(o)))
                            no = no with { Look = clip.RoomArt };
                        w.Layers[layer].Add(new Ent { O = no, Chest = chest, Pot = pot });
                        newItems.Add((RoomItemKind.Object, layer, w.Layers[layer].Count - 1));
                    }
                    foreach (var (torch, place, dx, dy) in clip.Places)
                    {
                        var list = torch ? w.Shape.Torches : w.Shape.Blocks;
                        list.Add((ushort)(place & 0xc000 | (Math.Clamp(at.Y + dy, 0, 62) * 64 + Math.Clamp(at.X + dx, 0, 62)) * 2));
                        newItems.Add((torch ? RoomItemKind.Torch : RoomItemKind.Block, 0, list.Count - 1));
                    }
                    foreach (var (layer, door) in clip.Doors)
                    {
                        w.Shape.Doors[layer].Add(door);
                        newItems.Add((RoomItemKind.Door, layer, w.Shape.Doors[layer].Count - 1));
                    }
                    return true;
                }, failOnReject: packet != null);
            else if (!room && (clip.Objects.Count > 0 || clip.Places.Count > 0 || clip.Doors.Count > 0)) skipped.Add("a room's pieces (an area has none)");
            await RefreshEvents(true);
            if (room) await RefreshItems();
            _selEvents.AddRange(_events.Where(e => made.Any(m => Equals(m, e.Source))));
            // (one frame each: a piece may show more than one)
            _selItems.AddRange(newItems.Select(n => _items.FirstOrDefault(i => n.Item1 == i.Kind && n.Layer == i.Layer && n.Index == i.Index)).Where(i => i != null).Distinct());
            SyncChosen();
            _state.Text = (HasSelection ? $"Pasted: {SelectionName()}" : "Nothing could be pasted here")
                + (skipped.Count > 0 ? $" (not here: {string.Join(", ", skipped.Distinct())})" : "") + "."
                + (packet?.Doors.Count > 0 ? " Doors keep their original wall positions." : "")
                + (needed.Count > 0 ? $" This map has the tileset {string.Join(", ", needed.Select(s => s.Name))} now." : "");
            End(step);
            step = null;
            if (needed.Count > 0) PaletteTilesets();
        }
        catch when (packet != null && step != null)
        {
            await Revert(step);
            ClearSelection();
            await RefreshEvents(true);
            if (InRoomObjects) await RefreshItems();
            throw;
        }
        finally { _gate.Release(); }

        object Add(Func<object> f) => f();
    }

    // ---- the self test's hands
    internal int SelectedEvents => _selEvents.Count;
    internal int SelectedItems => _selItems.Count;
    internal PixelRect? SelectedTiles => _selTiles;
    internal bool HasClip => _clip != null;
    internal string SelectionText => SelectionName();
    internal bool HasSelectionNow => HasSelection;
    internal bool IsChosenItem(RoomItem i) => _selItems.Contains(i);
}
