using Avalonia;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// What an area shows once its event happened (the plan's phase 4): the game changes some tiles itself then - the
/// Lumberjacks' tree opened, the floodgate's water drained, the pyramid's hole, a grave pushed, the pegs hammered...
/// (Overworld_LoadEventOverlay, when the area's event flag is set). The view "After its event" shows the area so, its
/// changed tiles marked; the brushes paint on it there (the area's own tiles untouched), the eraser puts back the
/// area's tile. Kept in the game data's database (zelda3_database.json, world.eventOverlays), one step to undo.
/// </summary>
public sealed partial class MainWindow
{
    private bool _after;                              // the open area shown and painted after its event
    private List<PixelGrid.Box> _areaBoxes;           // the cells an area's view marks (after its event, the mirror)

    /// <summary>The cells an area's view marks now (none: null).</summary>
    private List<PixelGrid.Box> AreaBoxes => _after || _mirrorView || _typesView ? _areaBoxes : null;
    private int[,] _afterTiles;                       // its tiles then
    private Dictionary<int, int[][]> _gameOverlays;   // the game's own, by area

    // the event that changes each area, as the game sets its flag (others: none the game sets; still drawn if set)
    private static readonly Dictionary<int, string> kAreaEvents = new()
    {
        [0x02] = "Agahnim beaten (the tree's hole)", [0x07] = "the three pegs hammered", [0x14] = "the grave pushed",
        [0x1b] = "the castle's event", [0x3b] = "the floodgate opened (its water drained)", [0x43] = "Ganon's Tower opened",
        [0x47] = "Quake (Turtle Rock opened)", [0x5b] = "Agahnim beaten again (the pyramid's hole)", [0x62] = "the 22 pegs hammered",
        [0x70] = "Ether (Misery Mire opened)", [0x7b] = "the floodgate opened (its water drained)",
    };

    /// <summary>The tiles painted now: after the event's (that view on), else the area's own.</summary>
    private int[,] Painted => _after && _afterTiles != null ? _afterTiles : UpperPainting ? UpperOf(OpenKey) : _work[OpenKey];

    /// <summary>The arrow takes and moves the area's tiles (not after its event: its brushes only).</summary>
    private bool CanMoveTiles => CanPaint && !_after;

    private static string AreaKey(int area) => $"0x{area:X2}";

    // the open area's tiles after its event: the database's (changed), else the game's
    private int[][] OverlayOf(int area)
    {
        if (_sprites?.World?.EventOverlays is { } own && own.TryGetValue(AreaKey(area), out var l)) return l;
        return _gameOverlays != null && _gameOverlays.TryGetValue(area, out var g) ? g : Array.Empty<int[]>();
    }

    /// <summary>The view after the area's event on or off.</summary>
    private async Task SetAfterView(bool on)
    {
        if (on == _after) return;
        if (!on) { LeaveAfter(); ShowLayers(); return; }
        if (_open?.Kind != MapKind.Area || _open.Id >= 0x80 || !CanPaint) return;
        var n = _open;
        _mirrorView = false; _mirrorBonks = null;
        if (_typesView) { _typesView = false; _typeCell = null; _map.Overlay = _areaOverlay = null; }
        _sprites ??= await GameSprites.Load(_data.DataPath);
        _gameOverlays ??= await GameEngine.GameEventOverlays();
        if (_open != n) return;
        _afterTiles = (int[,])_work[n.Id].Clone();
        _after = true;
        await ShowAfter();
        ShowLayers();
        int count = OverlayOf(n.Id).Length;
        _state.Text = $"After {(kAreaEvents.TryGetValue(n.Id, out var ev) ? ev : "its event")}: {count} tiles change. The brushes paint here only; the eraser puts back the area's tile.";
    }

    // the tiles after the event put on the open map (their pictures from the game first), marked
    private async Task ShowAfter()
    {
        int id = _open.Id;
        var basis = _work[id];
        int h = basis.GetLength(0), w = basis.GetLength(1);
        var want = (int[,])basis.Clone();
        foreach (var p in OverlayOf(id)) if (p[0] < w && p[1] < h) want[p[1], p[0]] = p[2];
        // the pictures of tiles the area does not use
        if (Enumerable.Range(0, h * w).Any(i => !_openPicture.TilePictures.ContainsKey(want[i / w, i % w])))
        {
            var mp = await GameEngine.Area(id, (int[,])want.Clone());
            if (_open?.Id != id || !_after) return;
            foreach (var (t, px) in mp.TilePictures) _openPicture.TilePictures.TryAdd(t, px);
        }
        var changes = new List<(int, int, int)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (_afterTiles[y, x] != want[y, x]) changes.Add((x, y, want[y, x]));
        Apply(changes);
        MarkAfter();
    }

    // the cells the event changes, outlined
    private void MarkAfter()
    {
        if (!_after) { _map.Boxes = _areaBoxes = null; return; }
        var basis = _work[_open.Id];
        var boxes = new List<PixelGrid.Box>();
        for (int y = 0; y < basis.GetLength(0); y++)
            for (int x = 0; x < basis.GetLength(1); x++)
                if (_afterTiles[y, x] != basis[y, x]) boxes.Add(new PixelGrid.Box(x * 16, y * 16, 16, 16, Color.Parse("#f2c27b"), false));   // (in the picture's pixels)
        _map.Boxes = _areaBoxes = boxes;
    }

    /// <summary>Back to the area's own tiles (the view off: another map, a change to the area's own tiles).</summary>
    private void LeaveAfter()
    {
        if (!_after) return;
        if (_open?.Kind == MapKind.Area && _afterTiles != null && _work.TryGetValue(_open.Id, out var basis) && _openPicture != null)
        {
            var changes = new List<(int, int, int)>();
            for (int y = 0; y < basis.GetLength(0); y++)
                for (int x = 0; x < basis.GetLength(1); x++)
                    if (_afterTiles[y, x] != basis[y, x]) changes.Add((x, y, basis[y, x]));
            Apply(changes);   // (into the view's tiles, still painted: the pictures put back)
        }
        _after = false;
        _afterTiles = null;
        _map.Boxes = _areaBoxes = null;
    }

    /// <summary>A stroke after the event kept: the tiles that differ from the area's own, into the database; one step.</summary>
    private void AfterStrokeEnd()
    {
        int id = _open.Id;
        var basis = _work[id];
        var cells = new List<int[]>();
        for (int y = 0; y < basis.GetLength(0); y++)
            for (int x = 0; x < basis.GetLength(1); x++)
                if (_afterTiles[y, x] != basis[y, x]) cells.Add(new[] { x, y, _afterTiles[y, x] });
        // (a game's tile under the area's own same tile stays in the game's list: kept as it is when nothing else changed)
        var now = OverlayOf(id);
        string Key(IEnumerable<int[]> l) => string.Join(";", l.Where(c => c[0] < basis.GetLength(1) && c[1] < basis.GetLength(0) && basis[c[1], c[0]] != c[2]).OrderBy(c => c[1]).ThenBy(c => c[0]).Select(c => $"{c[0]},{c[1]},{c[2]}"));
        if (Key(now) == Key(cells)) { MarkAfter(); return; }
        var step = Begin($"Paint {_open.Name} after its event", new[] { "db" }, session: false);
        var game = _gameOverlays.TryGetValue(id, out var g) ? g : Array.Empty<int[]>();
        var own = _sprites.World.EventOverlays ??= new SortedDictionary<string, int[][]>();
        if (Key(game) == Key(cells)) own.Remove(AreaKey(id));
        else own[AreaKey(id)] = cells.ToArray();
        if (own.Count == 0) _sprites.World.EventOverlays = null;
        End(step);
        Changed();
        MarkAfter();
    }

    /// <summary>The database put back (undo, redo): the view after the event shown again from it.</summary>
    private void RefreshAfter()
    {
        if (_after && _open?.Kind == MapKind.Area) _ = ShowAfter();
    }

    // ---- the self test's hands
    internal Task TestAfterView(bool on) => SetAfterView(on);
    internal bool AfterOn => _after;
    internal int AfterTileAt(int x, int y) => _afterTiles[y, x];
    internal int[][] AfterOverlay(int area) => OverlayOf(area);
    internal int AfterMarked => _map.Boxes?.Count ?? 0;
    internal void TestPaintAt(PixelPoint c, PaintTool tool)
    {
        var t = _tool;
        SetTool(tool);
        BeginStroke(c);
        if (tool == PaintTool.Eraser) EraseTiles(new[] { c }); else Stamp(c);
        _painting = false;
        EndStroke();
        SetTool(t);
    }
}
