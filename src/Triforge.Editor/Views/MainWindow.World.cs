using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Views;

/// <summary>
/// The overworld's ways the game keeps apart from its doors (the plan's phase 4): where the bird puts Link - the flute's
/// 8 places (the flute map's marks follow them), the pyramid, where each whirlpool leads -, the gravestones Link moves
/// (pushed, dashed into: its area's event, the secret's sound), and where the mirror cannot put Link. Each one a mark on
/// its area: dragged, put (Place › World), set in Edit, deleted; one step to undo. The bird's places and the whirlpools
/// are the game's tables (kBirdTravel_*, kWhirlpoolAreas), the gravestones, the flute map's marks and the mirror's places
/// the game data's database (zelda3_database.json, world), read by the game.
/// </summary>
public sealed partial class MainWindow
{
    private const int kWhirlpoolSprite = 0xBA;

    // the database's world as it is now: the game's own where it has none
    private int[][] Graves => _sprites?.World?.Graves ?? Triforge.ZeldaGame.Ancilla.GameGravestones();
    private int[][] FluteIcons => _sprites?.World?.FluteIcons ?? Enumerable.Range(0, 8).Select(i => { var (x, y) = Messaging.GameFluteIcon(i); return new[] { x, y }; }).ToArray();

    private static (int X, int Y) AreaOrigin(int area) => ((area & 7) * 512, (area >> 3 & 7) * 512);

    private static readonly string[] kGraveKinds =
    {
        "Moves when pushed",
        "Moves when dashed into (it opens its area's event: the King's tomb)",
        "Moves when pushed, with the secret's sound (stairs under it)",
    };

    /// <summary>The marks of the bird's places, the whirlpools' ends and the gravestones on an area.</summary>
    private List<MapEvent> WorldMarks(MapNode n)
    {
        var list = new List<MapEvent>();
        if (n.Kind != MapKind.Area || n.Id >= 0x80) return list;
        int area = n.Id, size = MapCatalog.IsLarge(area) ? 1024 : 512;
        var (ox, oy) = AreaOrigin(area);
        var birds = _tables.Birds;
        var whirl = Enumerable.Range(0, _tables.Whirlpools.Count).Select(j => _tables.Whirlpools.Get("kWhirlpoolAreas", j)).ToList();
        for (int row = 0; row < birds.Count; row++)
        {
            if (birds.Get(EventTables.B + "ScreenIndex", row) != area) continue;
            if (row >= 9 && row - 9 >= whirl.Count) continue;   // (no whirlpool leads there)
            int px = birds.Get(EventTables.B + "LinkXCoord", row) - ox + 8, py = birds.Get(EventTables.B + "LinkYCoord", row) - oy + 20;
            if (px < 0 || py < 0 || px >= size || py >= size) continue;
            string title = row < 8 ? $"Flute spot {row + 1}" : row == 8 ? "The bird drops Link here (the pyramid)" : $"Whirlpool from {MapCatalog.AreaName(whirl[row - 9])} comes out here";
            string what = row < 8 ? $"Where the bird puts Link when the flute's place {row + 1} is chosen; the flute's map shows it there too."
                : row == 8 ? "Where the bird drops Link after the tower (the game's own flight)."
                : $"Link swims into the whirlpool of {MapCatalog.AreaName(whirl[row - 9])} and comes out here.";
            list.Add(new MapEvent(EventKind.Travel, px, py, title, what, MapKind.Area, row >= 9 ? whirl[row - 9] : -1) { Source = new BirdRef(row) });
        }
        // the gravestones (the game reads only their place in the world: the same in both worlds)
        var graves = Graves;
        for (int i = 0; i < graves.Length; i++)
        {
            int gx = graves[i][0] - ox, gy = graves[i][1] - oy;
            if (gx < 0 || gy < 0 || gx >= size || gy >= size) continue;
            list.Add(new MapEvent(EventKind.Grave, gx + 16, gy + 16, "Gravestone", kGraveKinds[Math.Clamp(graves[i][2], 0, 2)]) { Source = new GraveRef(i) });
        }
        return list;
    }

    // ---------------------------------------------------------------- moved, deleted

    /// <summary>A bird's place moved to a cell (Link's feet there); a flute's place: its mark on the flute's map too.</summary>
    private void MoveBird(int row, int area, PixelPoint c)
    {
        bool large = MapCatalog.IsLarge(area);
        _tables.PlaceBird(row, area, c.X, Math.Max(0, c.Y - 1), large);
        if (row < 8)
        {
            var icons = FluteIcons.Select(i => i.ToArray()).ToArray();
            icons[row] = new[] { _tables.Birds.Get(EventTables.B + "LinkXCoord", row), _tables.Birds.Get(EventTables.B + "LinkYCoord", row) };
            SetWorld(w => w.FluteIcons = SameAsGame(icons, Enumerable.Range(0, 8).Select(i => { var (x, y) = Messaging.GameFluteIcon(i); return new[] { x, y }; }).ToArray()) ? null : icons);
        }
    }

    /// <summary>A gravestone moved: its top left on the cell up and left of the one given (its middle there).</summary>
    private GraveRef MoveGrave(GraveRef g, PixelPoint c)
    {
        var (ox, oy) = AreaOrigin(_open.Id);
        var l = Graves.Select(x => x.ToArray()).ToArray();
        if (g.Index >= l.Length) return g;
        l[g.Index][0] = ox + Math.Max(0, c.X - 1) * 16;
        l[g.Index][1] = oy + Math.Max(0, c.Y - 1) * 16;
        SetGraves(l);
        return g;
    }

    private void SetGraves(int[][] l) => SetWorld(w => w.Graves = SameAsGame(l, Triforge.ZeldaGame.Ancilla.GameGravestones()) ? null : l);

    private static bool SameAsGame(int[][] a, int[][] b) => a.Length == b.Length && a.Zip(b).All(p => p.First.SequenceEqual(p.Second));

    private void SetWorld(Action<GameDatabase.WorldData> f)
    {
        if (_sprites == null) return;
        _sprites.World ??= new GameDatabase.WorldData();
        f(_sprites.World);
    }

    private void DeleteGrave(GraveRef g)
    {
        var l = Graves.ToList();
        if (g.Index < l.Count) l.RemoveAt(g.Index);
        SetGraves(l.ToArray());
    }

    // ---------------------------------------------------------------- put

    /// <summary>A gravestone put: the stone's tiles (the game's graveyard's) and its place, one step.</summary>
    private async Task PutGrave(PixelPoint ec)
    {
        int id = _open.Id;
        if (id >= 0x80 || !CanPaint) return;
        _sprites ??= await GameSprites.Load(_data.DataPath);
        var yard = await GameEngine.Run(() => GameEngine.AreaMap(0x14));   // (a stone of the game's graveyard: its 2 x 2 tiles)
        LeaveAfter();
        var step = Begin("Put a gravestone", EventParts(_open).Append($"tiles:{id}"));
        int tx = Math.Max(0, ec.X - 1), ty = Math.Max(0, ec.Y - 1);
        var t = _work[id];
        var changes = new List<(int, int, int)>();
        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++)
                if (tx + x < t.GetLength(1) && ty + y < t.GetLength(0)) changes.Add((tx + x, ty + y, yard[20 + y, 11 + x]));
        Apply(changes);
        try { _maps.SetTiles(id, MapCatalog.IsLarge(id), _work[id]); }
        catch (TableFullException e) { await Revert(step); _state.Text = e.Message; return; }
        var (ox, oy) = AreaOrigin(id);
        SetGraves(Graves.Append(new[] { ox + tx * 16, oy + ty * 16, 0 }).ToArray());
        End(step);
        await RefreshEvents(true);
        _chosenEvent = _events.FirstOrDefault(e => e.Source is GraveRef g && g.Index == Graves.Length - 1);
        _evCell = _chosenEvent is { } ev ? new PixelPoint(ev.X, ev.Y) : null;
        BuildEventPanel();
        _state.Text = "Gravestone put: Link moves it (Edit: how). Undo: Ctrl+Z.";
    }

    /// <summary>A whirlpool put: the sprite, and where it leads (here at first: move its end in Edit or on the map), one step.</summary>
    private async Task PutWhirlpool(PixelPoint ec)
    {
        int id = _open.Id;
        if (id >= 0x80 || _ow == null) return;
        var step = Begin("Put a whirlpool", EventParts(_open));
        SetSpritesOf(l => l.Add(new OverworldSprite(ec.X, ec.Y, kWhirlpoolSprite)));
        int j = WhirlpoolOf(id);
        if (j < 0)
        {
            j = _tables.Whirlpools.Add(0);
            _tables.Whirlpools.Set("kWhirlpoolAreas", j, id);
            while (_tables.Birds.Count < 9 + j + 1) _tables.Birds.Add(9);
            _tables.PlaceBird(9 + j, id, Math.Min(ec.X + 2, (MapCatalog.IsLarge(id) ? 64 : 32) - 1), ec.Y, MapCatalog.IsLarge(id));
        }
        End(step);
        await RefreshEvents(true);
        _state.Text = $"Whirlpool put; it leads to {MapCatalog.AreaName(_tables.Birds.Get(EventTables.B + "ScreenIndex", 9 + j))} (Edit: change it). Undo: Ctrl+Z.";
    }

    // the whirlpool row of an area (-1: none)
    private int WhirlpoolOf(int area)
    {
        for (int j = 0; j < _tables.Whirlpools.Count; j++)
            if (_tables.Whirlpools.Get("kWhirlpoolAreas", j) == area) return j;
        return -1;
    }

    /// <summary>A flute's place moved to a cell of the open area (Place › World).</summary>
    private void PutFlute(int row, PixelPoint ec) => Change(() => MoveBird(row, _open.Id, ec));

    // ---------------------------------------------------------------- Edit

    private void BirdEdit(MapEvent ev, BirdRef b)
    {
        _editHost.Children.Add(Rows(("What", Wrap(ev.Detail))));
        _editHost.Children.Add(Muted("Drag the mark: Link comes out where it is."));
        if (b.Row >= 9) _editHost.Children.Add(WhirlpoolTo(b.Row - 9));
    }

    // a whirlpool's end: the area it leads to (Link put in its middle, then moved on the map)
    private Control WhirlpoolTo(int j)
    {
        var areas = Enumerable.Range(0, 0x80).Where(a => Find(Maps, MapKind.Area, a) != null).ToList();
        int now = _tables.Birds.Get(EventTables.B + "ScreenIndex", 9 + j);
        var box = Combo(areas.Select(a => MapCatalog.AreaName(a) + (a >= 0x40 ? " (Dark World)" : "")), areas.IndexOf(now));
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || areas[box.SelectedIndex] == now) return;
            int to = areas[box.SelectedIndex];
            int n = MapCatalog.IsLarge(to) ? 64 : 32;
            Change(() => _tables.PlaceBird(9 + j, to, n / 2, n / 2, MapCatalog.IsLarge(to)));
            _state.Text = $"The whirlpool leads to {MapCatalog.AreaName(to)} now: Link in its middle (move the mark there).";
        };
        return Rows(("Leads to", box));
    }

    private void GraveEdit(GraveRef g)
    {
        var l = Graves;
        if (g.Index >= l.Length) return;
        var box = Combo(kGraveKinds, Math.Clamp(l[g.Index][2], 0, 2));
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || box.SelectedIndex == Graves[g.Index][2]) return;
            int k = box.SelectedIndex;
            Change(() => { var m = Graves.Select(x => x.ToArray()).ToArray(); m[g.Index][2] = k; SetGraves(m); });
        };
        _editHost.Children.Add(Rows(("How", box)));
        _editHost.Children.Add(Muted("The stone is the map's tiles (2 × 2, as the graveyard's); this says where Link moves one. What opens under it: a door or a hole put there."));
    }

    // a whirlpool sprite's card: where it leads
    private void WhirlpoolSpriteEdit()
    {
        int j = WhirlpoolOf(_open.Id);
        if (j < 0) { _editHost.Children.Add(Muted("This area has no whirlpool row: the game sends Link nowhere (put a whirlpool from Place › World).")); return; }
        _editHost.Children.Add(WhirlpoolTo(j));
    }

    // ---------------------------------------------------------------- the mirror

    private bool _mirrorView;
    private bool[,] _mirrorBonks;   // the Light World's places the mirror cannot put Link (the game's own test)

    private int[][] MirrorBlocks => _sprites?.World?.MirrorBlocks ?? Array.Empty<int[]>();

    /// <summary>
    /// A Dark World area: where the mirror would put Link in the Light World - the places the game sends him back from
    /// (a wall, deep water: its own test, TileCheckForMirrorBonk, on the Light World's map as it is now) marked; a
    /// click marks a place more (or takes it back) where the mirror cannot put him.
    /// </summary>
    private async Task SetMirrorView(bool on)
    {
        if (!on) { _mirrorView = false; _mirrorBonks = null; _map.Boxes = _areaBoxes = null; _map.Overlay = null; ShowLayers(); return; }
        if (_open?.Kind != MapKind.Area || _open.Id is < 0x40 or >= 0x80) return;
        LeaveAfter();
        _typesView = false; _typeCell = null;
        var n = _open;
        _sprites ??= await GameSprites.Load(_data.DataPath);
        int light = n.Id & 0x3f;
        if (!_work.TryGetValue(light, out var tiles)) _work[light] = tiles = _maps.Tiles(light, MapCatalog.IsLarge(light));
        var bonks = await GameEngine.MirrorBonks(light, (int[,])tiles.Clone());
        if (_open != n) return;
        _mirrorBonks = bonks;
        _mirrorView = true;
        MarkMirror();
        ShowLayers();
        int count = bonks.Cast<bool>().Count(b => b);
        _state.Text = $"The mirror: {count} places where the Light World sends Link back (red); a click marks one more (dark red) or takes it back.";
    }

    private void MarkMirror()
    {
        if (!_mirrorView || _mirrorBonks == null) { _map.Boxes = _areaBoxes = null; _map.Overlay = null; return; }
        var (ox, oy) = AreaOrigin(_open.Id);
        var mine = MirrorBlocks.Where(b => b.Length == 2).Select(b => (b[0] - (ox >> 4), b[1] - (oy >> 4))).ToHashSet();
        // the places sent back: the map tinted red there; those marked: framed
        int h = _mirrorBonks.GetLength(0), w = _mirrorBonks.GetLength(1);
        var tint = new Picture(w * 16, h * 16);
        var boxes = new List<PixelGrid.Box>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool marked = mine.Contains((x, y));
                if (marked) boxes.Add(new PixelGrid.Box(x * 16, y * 16, 16, 16, Color.Parse("#ff5a4a"), true));
                if (!marked && !_mirrorBonks[y, x]) continue;
                byte a = (byte)(marked ? 150 : 95);
                for (int py = 0; py < 16; py++)
                    for (int px = 0; px < 16; px++)
                    {
                        int o = ((y * 16 + py) * tint.Width + x * 16 + px) * 4;
                        tint.Bgra[o] = 40; tint.Bgra[o + 1] = 40; tint.Bgra[o + 2] = 220; tint.Bgra[o + 3] = a;
                    }
            }
        _map.Overlay = _areaOverlay = Bitmaps.From(tint);
        _map.Boxes = _areaBoxes = boxes;
    }

    /// <summary>A place where the mirror cannot put Link, marked or taken back (one step).</summary>
    private void ToggleMirrorBlock(PixelPoint c)
    {
        var (ox, oy) = AreaOrigin(_open.Id);
        int wx = (ox >> 4) + c.X, wy = (oy >> 4) + c.Y;
        var step = Begin("The mirror: a place marked", new[] { "db" });
        var l = MirrorBlocks.Where(b => b.Length == 2).Select(b => b.ToArray()).ToList();
        int i = l.FindIndex(b => b[0] == wx && b[1] == wy);
        if (i >= 0) l.RemoveAt(i); else l.Add(new[] { wx, wy });
        SetWorld(w => w.MirrorBlocks = l.Count == 0 ? null : l.ToArray());
        End(step);
        Changed();
        MarkMirror();
    }

    // ---- the self test's hands
    internal Task TestMirrorView(bool on) => SetMirrorView(on);
    internal int MirrorBonkCount => _mirrorBonks?.Cast<bool>().Count(b => b) ?? -1;
    internal int MirrorCells => _mirrorBonks?.Length ?? 0;
    internal void TestMirrorBlock(PixelPoint c) => ToggleMirrorBlock(c);
    internal int[][] TestMirrorBlocks => MirrorBlocks;
    internal int[][] TestGraves => Graves;
    internal int[][] TestFluteIcons => FluteIcons;
    internal Task TestPutGrave(PixelPoint c) => PutGrave(c);
    internal Task TestPutWhirlpool(PixelPoint c) => PutWhirlpool(c);
    internal void TestPutFlute(int row, PixelPoint c) => PutFlute(row, c);
    internal List<MapEvent> EventsShown => _events;
    internal void TestSetGraveKind(int index, int kind) => Change(() => { var m = Graves.Select(x => x.ToArray()).ToArray(); m[index][2] = kind; SetGraves(m); });
    internal void TestWhirlpoolTo(int j, int area) { int n = MapCatalog.IsLarge(area) ? 64 : 32; Change(() => _tables.PlaceBird(9 + j, area, n / 2, n / 2, MapCatalog.IsLarge(area))); }
}
