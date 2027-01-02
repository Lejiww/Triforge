using Avalonia;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The upper layer of an area or a project's map (RPG Maker 2003's: tiles drawn over Link - tree tops, roofs, arches),
/// docs/dev/editor-plan3.md phase 3. Its tiles are in the work under the map's key (<c>_upper</c>, -1: none), the
/// journal's <c>upper:K</c> parts; kept in the book (<see cref="WorldBook"/>: a project map's <c>Upper</c>, a game area's
/// <c>AreaUppers</c>), which the game reads and draws over Link (TileRegistry's top layer). Link passes under its tiles
/// (RPG Maker's star) but those of the book's <c>UpperSolid</c>. Painted with the same tools as the lower layer; the
/// lower one dimmed while it is drawn. A room's upper layer is its layer 3 (its pieces), not this.
/// </summary>
public sealed partial class MainWindow
{
    private readonly Dictionary<int, int[,]> _upper = new();   // each map's upper tiles (work key), -1 none
    private Dictionary<int, uint[]> _upperPx = new();          // the look's tiles see-through, as the game draws them over Link
    private int _upperLook = -1;
    private Picture _upperPic;
    private WriteableBitmap _upperBmp;

    /// <summary>The upper layer of the map open is the one painted.</summary>
    private bool UpperPainting => _layer == EditLayer.Upper && OpenPaints && !_after;

    /// <summary>A map's upper tiles in the work (read from the book the first time).</summary>
    private int[,] UpperOf(int key)
    {
        if (_upper.TryGetValue(key, out var u)) return u;
        var lower = _work.TryGetValue(key, out var w) ? w : LoadTiles(key);
        int h = lower.GetLength(0), wd = lower.GetLength(1);
        string coded = IsFieldKey(key) ? _project.Map(key - FieldBase)?.Upper : _project.AreaUpper(key)?.Tiles;
        var flat = BookUpper.Decode(coded, wd * h);
        u = new int[h, wd];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < wd; x++) u[y, x] = flat[y * wd + x];
        return _upper[key] = u;
    }

    /// <summary>The work's upper layers into the book (before a save or a step of the book).</summary>
    private void SyncUppers()
    {
        foreach (var (key, u) in _upper)
        {
            int h = u.GetLength(0), w = u.GetLength(1);
            var flat = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) flat[y * w + x] = u[y, x];
            string coded = BookUpper.Encode(flat);
            if (IsFieldKey(key))
            {
                if (_project.Map(key - FieldBase) is { } m && m.Width == w && m.Height == h) m.Upper = coded;
                continue;
            }
            var a = _project.AreaUpper(key);
            if (coded == null) { if (a != null) _project.AreaUppers.Remove(a); if (_project.AreaUppers?.Count == 0) _project.AreaUppers = null; continue; }
            if (a == null) (_project.AreaUppers ??= new()).Add(a = new BookUpper { Area = key });
            a.Size = w;
            a.Tiles = coded;
        }
    }

    /// <summary>The upper layers of another size than their map's taken away (the book put back by a step).</summary>
    private void DropStaleUppers()
    {
        foreach (var key in _upper.Keys.ToList())
        {
            var t = _work.TryGetValue(key, out var w) ? w : null;
            var m = IsFieldKey(key) ? _project.Map(key - FieldBase) : null;
            if (IsFieldKey(key) && (m == null || _upper[key].GetLength(0) != m.Height || _upper[key].GetLength(1) != m.Width)
                || t != null && (t.GetLength(0) != _upper[key].GetLength(0) || t.GetLength(1) != _upper[key].GetLength(1)))
                _upper.Remove(key);
        }
    }

    /// <summary>A tile of the upper layer as it is drawn over the lower one (see-through where the game's is).</summary>
    private uint[] UpperPixels(int tile)
    {
        if (tile < 0) return null;
        if (_upperPx.TryGetValue(tile, out var px)) return px;
        return _openPicture != null && _openPicture.TilePictures.TryGetValue(tile, out px) ? px : null;   // (a tileset's own: its own see-through)
    }

    /// <summary>The upper layer of the map open shown over it (and the lower dimmed while it is drawn).</summary>
    private async void ShowUpperView()
    {
        if (!OpenPaints || _openPicture == null || !_work.ContainsKey(OpenKey))
        {
            _extraComposite=null;_extraCompositeBitmap=null;
            _map.Upper = null; _map.Dim = 0; _map.SolidMarks = null; _upperPic = null; _upperBmp = null;
            return;
        }
        int key = OpenKey, look = LookArea;
        var u = UpperOf(key);
        if (_upperLook != look) { _upperPx = new(); _upperLook = look; }
        var missing = _openPicture.TilePictures.Keys.Concat(u.Cast<int>()).Concat(ExtraTilesForView(key)).Where(t => t is >= 0 and (< BookMap.OwnBase or >= BookMap.KeptBase) && !_upperPx.ContainsKey(t)).Distinct().ToList();
        if (missing.Count > 0)
        {
            _roomDrawing++;
            try
            {
                var px = await GameEngine.UpperTiles(look, missing);
                if (_upperLook == look) foreach (var (t, p) in px) _upperPx[t] = p;
            }
            catch (Exception e) { _state.Text = "The upper layer could not be drawn: " + e.Message; }
            finally { _roomDrawing--; }
            if (key != OpenKey || !OpenPaints) return;
            u = UpperOf(key);
        }
        int h = u.GetLength(0), w = u.GetLength(1);
        _upperPic = new Picture(w * 16, h * 16);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (u[y, x] >= 0) GameEngine.BlitClear(_upperPic, FieldPixels(new(x,y),u[y,x]), x * 16, y * 16);
        _upperBmp = Bitmaps.From(_upperPic);
        _bankMotion=LakePixels(null,u);
        _map.Upper = _upperBmp; RebuildExtraView();
        _map.Dim = UpperPainting ? 0.45 : 0;
        ShowSolidMarks();
    }

    private void ShowSolidMarks()
    {
        // every cell holding an upper tile framed while the upper layer is drawn
        if (UpperPainting && (ExtraLayerPainting?ActiveUpper:UpperOf(OpenKey)) is {} uc)
        {
            var cells = new List<PixelPoint>();
            for (int y = 0; y < uc.GetLength(0); y++)
                for (int x = 0; x < uc.GetLength(1); x++)
                    if (uc[y, x] >= 0) cells.Add(new PixelPoint(x, y));
            _map.UpperCells = cells;
        }
        else _map.UpperCells = null;
        if(ExtraLayerPainting)
        {
            var grid=ActiveUpper;
            _map.SolidMarks=ExtraDefinition(_activeExtraLayer).Solid&&_open.Kind==MapKind.Field
                ?Enumerable.Range(0,grid.GetLength(0)).SelectMany(y=>Enumerable.Range(0,grid.GetLength(1)).Where(x=>grid[y,x]>=0).Select(x=>new PixelPoint(x,y))).ToList():null;
            return;
        }
        if (!UpperPainting || !_upper.TryGetValue(OpenKey, out var u) || _project.UpperSolid is not { Count: > 0 } solid) { _map.SolidMarks = null; return; }
        var marks = new List<PixelPoint>();
        for (int y = 0; y < u.GetLength(0); y++)
            for (int x = 0; x < u.GetLength(1); x++)
                if (u[y, x] >= 0 && solid.Contains(u[y, x])) marks.Add(new PixelPoint(x, y));
        _map.SolidMarks = marks;
    }

    /// <summary>Tiles of the upper layer changed (Apply's, while it is painted): its tiles, its picture.</summary>
    private void ApplyUpper(IEnumerable<(int X, int Y, int Tile)> changes)
    {
        var u = UpperOf(OpenKey);
        if (_upperPic == null || _upperPic.Width != u.GetLength(1) * 16) { foreach (var (x, y, t) in changes) u[y, x] = t; ShowUpperView(); return; }
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        foreach (var (x, y, tile) in changes)
        {
            if (u[y, x] == tile) continue;
            u[y, x] = tile;
            GameEngine.BlitClear(_upperPic, FieldPixels(new(x,y),tile), x * 16, y * 16);
            minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
        }
        if (maxX < 0) return;
        Bitmaps.Update(_upperBmp, _upperPic, new PixelRect(minX * 16, minY * 16, (maxX - minX + 1) * 16, (maxY - minY + 1) * 16));
        if(_extraComposite!=null)RefreshExtraCells(Enumerable.Range(minY,maxY-minY+1).SelectMany(y=>Enumerable.Range(minX,maxX-minX+1).Select(x=>new PixelPoint(x,y))));
        _map.InvalidateVisual();
        ShowSolidMarks();
    }

    /// <summary>The upper layer put back as a step kept it.</summary>
    private void PutUpper(int key, int[,] tiles)
    {
        var u = (int[,])tiles.Clone();
        if (OpenPaints && OpenKey == key && _upper.TryGetValue(key, out var now) && now.GetLength(0) == u.GetLength(0) && now.GetLength(1) == u.GetLength(1) && _upperPic != null)
        {
            var changes = new List<(int, int, int)>();
            for (int y = 0; y < u.GetLength(0); y++)
                for (int x = 0; x < u.GetLength(1); x++)
                    if (now[y, x] != u[y, x]) changes.Add((x, y, u[y, x]));
            // (drawn on the upper picture whatever layer is being painted)
            var keep = _layer; _layer = EditLayer.Upper;
            try { ApplyUpper(changes); } finally { _layer = keep; }
            return;
        }
        _upper[key] = u;
        if (OpenPaints && OpenKey == key) ShowUpperView();
    }

    // ---------------------------------------------------------------- passage (RPG Maker's star)

    /// <summary>The brush's tiles stop Link in an upper layer, or (all of them already do) he passes under them again.</summary>
    public void ToggleUpperSolid()
    {
        if(ExtraLayerPainting){_state.Text="Whether this layer stops Link is set in Layers… (only on your own maps).";return;}
        var tiles = _brush.Cast<int>().Where(t => t >= 0).Distinct().ToList();
        if (tiles.Count == 0) { _state.Text = "Choose tiles first (the chipset, or the right button on the map)."; return; }
        var step = Begin("Passage of the upper tiles", new[] { "world" }, session: false);
        var solid = _project.UpperSolid ??= new();
        bool all = tiles.All(solid.Contains);
        if (all) solid.RemoveAll(tiles.Contains); else solid.AddRange(tiles.Where(t => !solid.Contains(t)));
        if (solid.Count == 0) _project.UpperSolid = null;
        step.After["world"] = WorldJson();
        Push(step);
        _state.Text = all ? $"Link passes under these {tiles.Count} tile(s) (★) in an upper layer." : $"These {tiles.Count} tile(s) stop Link in an upper layer.";
        ShowSolidMarks();
        ShowBrushStatus();
    }

    /// <summary>The brush's passage in an upper layer, for the status bar.</summary>
    private string UpperPassage()
    {
        if(ExtraLayerPainting)return ExtraDefinition(_activeExtraLayer).Solid&&_open.Kind==MapKind.Field?"Layer blocks ground movement":"Layer is visual only";
        var tiles = _brush.Cast<int>().Where(t => t >= 0).Distinct().ToList();
        if (tiles.Count == 0) return "";
        int solid = tiles.Count(t => _project.UpperSolid?.Contains(t) == true);
        return solid == 0 ? "★ Link passes under" : solid == tiles.Count ? "■ stops Link" : "partly stops Link";
    }

    // ---- the self test's hands
    /// <summary>The self test's: the map open as the editor draws it, its lower layer and its upper one (PNG files).</summary>
    internal void TestMapPng(string lower, string upper)
    {
        _map.Bitmap?.Save(lower);
        if (_upperPic != null) Bitmaps.From(_upperPic).Save(upper);
        else if (File.Exists(upper)) File.Delete(upper);
    }
    internal void TestSetBrush(int[,] b) { ClearChoice(); _placing = null; SetBrush(b); }
    internal string TestPassage => UpperPassage();
    internal List<int> SectionIds(int i) => _sections[i].Ids;
    internal PixelRect ObjectRect(int i) => _objectSpots[i].Rect;
    internal string ObjectTitle(int i) => _objectSpots[i].Object?.ToString() ?? "";

    internal int[,] OpenUpper => OpenPaints && _open != null ? UpperOf(OpenKey) : null;
    internal bool UpperShown => _map.Upper != null;
    internal double LowerDim => _map.Dim;
    internal int SolidMarkCount => _map.SolidMarks?.Count ?? 0;
    internal string TestWorldJson() => WorldJson();
}
