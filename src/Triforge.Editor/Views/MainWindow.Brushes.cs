using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private static string TerrainFolder => Path.Combine(PlayerFiles,"LauncherData");
    internal bool TerrainTools { get; private set; } = true;
    internal void ToggleTerrainTools()
    {
        if (_painting || _picking || _dragGroup != null || Shapes != null) return;
        try { if (!SelfTesting) TerrainPreference.Set(TerrainFolder,!TerrainTools); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _state.Text = "Could not save terrain preference. " + ex.Message;
            return;
        }
        HideGenerators();
        TerrainTools = !TerrainTools;
        ArrangeWorkspace();
        ActiveGroup = null;
        if (!TerrainTools && _brush.Cast<int>().Any(t => t < 0))
            SetBrush(new[,] { { Math.Max(0, _brush.Cast<int>().FirstOrDefault(t => t >= 0)) } });
        BuildPalette();
        UpdateGhost();
        UpdateHint();
        _state.Text = TerrainTools ? "Terrain, Buildings and Generate are on. T opens Terrain. J makes a stamp." : "Terrain, Buildings and Generate are off. Your maps and stamps stay.";
    }
    // The room stamps, and the trees and plants of Paint, cover one another from their base.
    internal bool SortStamps = true;
    // The pencil's own stamps stand on the map like scenery (Link walks behind their top): a choice, off at first.
    internal bool PencilDepth;
    private string DepthKey => $"{OpenKey}/{(ExtraLayerPainting?_activeExtraLayer:UpperPainting?1:0)}/{Painted.GetLength(1)}/{Painted.GetLength(0)}";
    private Dictionary<int,DecorBook.Mark> _marksBefore, _marksNow;
    private string _legacyTerrainId;

    private CheckBox SortBox(bool room)
    {
        var box = new CheckBox { Content = room ? "Lower pieces cover higher ones" : "Link walks behind it", FontSize = 12, IsChecked = room ? SortStamps : PencilDepth };
        ToolTip.SetTip(box, room ? "On the same layer, a piece further down covers one further up. Off: what you draw last is on top. Where Link can walk stays the same."
            : "For trees and signs made of several tiles: Link walks behind their top. Off: the tiles lie flat on the ground.");
        box.Click += (_,_) => { if (room) SortStamps = box.IsChecked == true; else PencilDepth = box.IsChecked == true; };
        return box;
    }

    private void StartDepth()
    {
        _marksNow = _marksBefore = null;
        if (_after) return;
        _marksBefore = _decor.Depth.GetValueOrDefault(DepthKey) ?? new();
        _marksNow = new(_marksBefore);
        _legacyTerrainId = null;
    }

    private bool KeepDepth(int x, int y, int tile, int foot, string stamp)
    {
        if (ExtraLayerPainting||_marksNow == null) return true;
        int key = (y << 16) | x;
        if (!TerrainTools || !PencilDepth || _brush.Length == 1 || StampRandomActive) { _marksNow.Remove(key); return true; }
        if (_marksNow.TryGetValue(key, out var old) && old.Tile == Painted[y,x] && old.Foot > foot) return false;
        _marksNow[key] = new(tile,foot,Stamp:stamp);
        return true;
    }

    private bool DepthChanged()
    {
        if (_marksNow == null) return false;
        var t = Painted;
        foreach (var (key, mark) in _marksNow)
        {
            int y = key >> 16, x = key & 65535;
            if ((uint)y >= t.GetLength(0) || (uint)x >= t.GetLength(1) || t[y,x] != mark.Tile ||
                (_tool != PaintTool.Pencil && t[y,x] != _strokeBefore[y,x])) _marksNow.Remove(key);
        }
        return _marksBefore.Count != _marksNow.Count || _marksNow.Any(p => _marksBefore.GetValueOrDefault(p.Key) != p.Value);
    }

    private void FinishDepth(Step step)
    {
        if (!DepthChanged()) return;
        string key = DepthKey;
        step.Before["depth:" + key] = _marksBefore;
        step.After["depth:" + key] = _marksNow;
        PutDepth(key,_marksNow);
    }
    private void PutDepth(string key, Dictionary<int,DecorBook.Mark> marks)
    {
        if (marks.Count == 0) _decor.Depth.Remove(key);
        else _decor.Depth[key] = new(marks);
    }

    internal bool SpaceCopies;   // (a choice: a drag paints at every tile, as it always did)
    private CheckBox _edgeToggle;
    internal bool GrowEdges;
    private bool EdgeReady => _brush.GetLength(0) == 3 && _brush.GetLength(1) == 3 && _brush.Cast<int>().All(t => t >= 0);
    private bool EdgeMode => TerrainTools && GrowEdges && EdgeReady && !StampRandomActive;
    private HashSet<PixelPoint> _terrain;

    internal bool StampRandomize;
    private int[,] _randomBrush, _randomStroke;
    private int[] _randomTiles=Array.Empty<int>();
    private int _randomSeed;
    private int[] StampRandomPool
    {
        get
        {
            if(_randomBrush!=_brush){_randomBrush=_brush;_randomTiles=_brush.Cast<int>().Where(t=>t>=0&&ScratchNative(t)).Distinct().ToArray();}
            return _randomTiles;
        }
    }
    internal bool StampRandomActive=>StampRandomize&&TerrainTools&&OpenPaints&&!EventsOn&&!InRoomObjects&&(_tool is PaintTool.Pencil or PaintTool.Rectangle or PaintTool.Ellipse or PaintTool.Fill)&&StampRandomPool.Length>1;
    private int? StampRandomTile(int x,int y)
    {
        if(!StampRandomActive)return null;
        if(!ReferenceEquals(_randomStroke,_strokeBefore)){_randomStroke=_strokeBefore;_randomSeed=Random.Shared.Next();}
        // Stable across a drag/rectangle preview; rendering or resizing the selection never rerolls
        // previously previewed cells. New strokes get a fresh seed, undo records the resulting tiles.
        uint n=unchecked((uint)(_randomSeed+x*374761393+y*668265263));n=(n^(n>>13))*1274126177u;n^=n>>16;
        return StampRandomPool[(int)(n%(uint)StampRandomPool.Length)];
    }
    private void StampRandomCursor()
    {
        if(!StampRandomActive||_placing!=null)return;
        _map.HoverSize=new PixelSize(1,1);_map.Ghost=null; // a specific tile would falsely promise a random outcome
    }
    private void SyncEdgeToggle()
    {
        if (_edgeToggle == null) return;
        _edgeToggle.IsEnabled = EdgeReady;
        _edgeToggle.IsChecked = GrowEdges && EdgeReady;
    }

    // A 3x3 sample supplies four corners, four borders and the centre. Only
    // cells tagged with this same terrain join the stroke. Untagged neighbors stay intact.
    private void GrowLegacyTerrain(PixelPoint at)
    {
        var dirty = new HashSet<PixelPoint>();
        var t = Painted;
        for (int y = at.Y; y < at.Y + 3 && y < t.GetLength(0); y++)
            for (int x = at.X; x < at.X + 3 && x < t.GetLength(1); x++)
            {
                var p = new PixelPoint(x,y);
                if (x < 0 || y < 0 || !_terrain.Add(p)) continue;
                dirty.Add(p);
                dirty.Add(new(x-1,y)); dirty.Add(new(x+1,y));
                dirty.Add(new(x,y-1)); dirty.Add(new(x,y+1));
            }
        var changes = new List<(int,int,int)>();
        foreach (var p in dirty)
        {
            if (!_terrain.Contains(p)) continue;
            int x = p.X, y = p.Y;
            int col = !_terrain.Contains(new(x-1,y)) ? 0 : !_terrain.Contains(new(x+1,y)) ? 2 : 1;
            int row = !_terrain.Contains(new(x,y-1)) ? 0 : !_terrain.Contains(new(x,y+1)) ? 2 : 1;
            changes.Add((x,y,_brush[row,col]));
            if (_marksNow != null) _marksNow[(y<<16)|x] = new(_brush[row,col],-1,_legacyTerrainId);
        }
        Apply(changes);
    }

    private int ShapeTile(PixelRect r, int x, int y)
    {
        if (_tool != PaintTool.Rectangle || !EdgeMode) return BrushAt(x,y);
        int col = x == r.X ? 0 : x == r.Right-1 ? 2 : 1;
        int row = y == r.Y ? 0 : y == r.Bottom-1 ? 2 : 1;
        return _brush[row,col];
    }

    private bool Spaced => TerrainTools && SpaceCopies && _brush.Length > 1 && !StampRandomActive;
    private bool _spacedStroke;
    private PixelPoint _repeatOrigin, _repeatLast;

    private Control BrushControls()
    {
        var build = new Button { Content = "Make a stamp…    J", HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center };
        ToolTip.SetTip(build, "A stamp is several tiles you put down as one, such as a tree or a house front. Right-drag over the map to pick some, then change them here.");
        build.Click += (_, _) => _ = BuildBrush();
        var spaced = new CheckBox { Content = "Put copies side by side", IsChecked = SpaceCopies, FontSize = 12 };
        ToolTip.SetTip(spaced, "While you drag, a stamp of several tiles is repeated edge to edge. Off: it is put down at every tile.");
        spaced.IsCheckedChanged += (_, _) => { SpaceCopies = spaced.IsChecked == true; UpdateHint(); };
        _edgeToggle = new CheckBox { Content = "Auto edges (3 × 3)", FontSize = 12 };
        ToolTip.SetTip(_edgeToggle, "Choose a 3 × 3 block with corners, edges and a middle. Pencil and rectangle then draw any size of it, with the right edges.");
        SyncEdgeToggle();
        _edgeToggle.Click += (_, _) => { GrowEdges = _edgeToggle.IsChecked == true; UpdateHint(); };
        var kit=new Button{Content="Stretchable piece",HorizontalAlignment=HorizontalAlignment.Stretch};
        ToolTip.SetTip(kit,"A fence, a wall or a carpet of any size from a few tiles: pick 3 × 1, 1 × 3 or 3 × 3 tiles from the map, choose Select (S), drag over the place, then click here.");
        kit.Click+=(_,_)=>{if(_selTiles!=null && KitSample(_brush))PlaceKitFromSelection();else{InspectMode();_state.Text="Pick 3 × 1, 1 × 3 or 3 × 3 game tiles with a right-drag, drag over the place with Select, then choose Stretchable piece again.";}};
        var random = new CheckBox { Name = "StampRandom", Content = "Random tiles", IsChecked = StampRandomize, FontSize = 12 };
        ToolTip.SetTip(random, "Choose several tiles: each place gets one of them by chance (pencil, rectangle, ellipse, fill). Good for grass and flowers.");
        random.Click += (_,_) => { StampRandomize = random.IsChecked == true; SetBrush(_brush); UpdateHint(); };
        return new StackPanel { Margin = new Thickness(4, 2, 4, 0), Children = { build, kit, spaced, SortBox(false), _edgeToggle, random } };
    }

    // Work in brush-size grid coordinates. Interpolate there so a fast diagonal never
    // smears the stamp. Rounding around the origin is symmetric for negative drags.
    private PixelPoint RepeatIndex(PixelPoint p)
    {
        static int Index(int delta, int size) => Math.Sign(delta) * ((Math.Abs(delta) + size / 2) / size);
        return new(Index(p.X - _repeatOrigin.X, _brush.GetLength(1)), Index(p.Y - _repeatOrigin.Y, _brush.GetLength(0)));
    }

    private void PencilStart(PixelPoint c, bool shift)
    {
        var from = shift && _lastStamp is { } last && last.Map == OpenKey ? last.Cell : c;
        _repeatOrigin = from;
        _repeatLast = default;
        _terrain = EdgeMode ? new() : null;
        if (_terrain != null && _marksNow != null)
        {
            _legacyTerrainId = string.Join(",",_brush.Cast<int>());
            foreach (var (k, mark) in _marksNow)
            {
                int x = k & 65535, y = k >> 16;
                if (mark.Terrain == _legacyTerrainId && (uint)y < Painted.GetLength(0) && (uint)x < Painted.GetLength(1) && Painted[y,x] == mark.Tile)
                    _terrain.Add(new(x,y));
            }
        }
        _spacedStroke = _terrain == null && Spaced;
        if (_terrain != null) GrowLegacyTerrain(from); else Stamp(from);
        _lastStamp = (OpenKey, from);
        _dragLast = from;
        if (from != c) PencilTo(c);
        _dragLast = c;
    }

    private void PencilTo(PixelPoint c)
    {
        var end = _spacedStroke ? RepeatIndex(c) : c;
        var start = _spacedStroke ? _repeatLast : _dragLast;
        if (start == end) return;
        foreach (var i in LineCells(start, end).Skip(1))
        {
            var p = _spacedStroke ? new PixelPoint(_repeatOrigin.X + i.X * _brush.GetLength(1),
                _repeatOrigin.Y + i.Y * _brush.GetLength(0)) : i;
            if (_terrain != null) GrowLegacyTerrain(p); else Stamp(p);
            _lastStamp = (OpenKey, p);
        }
        _repeatLast = end;
    }

    internal BrushWindow BrushDialog;
    internal async Task BuildBrush()
    {
        if (!CanPaint || EventsOn || _painting || _picking || BrushDialog != null) return;
        var source = _brush;
        if (_selTiles is { } selection && _tool == PaintTool.Select)
            source = BrushWindow.Crop(Painted, selection);
        var w = new BrushWindow(_openPicture, Painted, source);
        BrushDialog = w;
        try { await w.ShowDialog(this); }
        finally { BrushDialog = null; }
        if (w.Result == null) return;
        if (w.SaveName != null)
        {
            var item = new DecorBook.Item { Name = w.SaveName, Look = _openPicture.Look, Tiles = DecorBook.Item.Rows(w.Result) };
            DecorStep("Keep brush", () => _decor.Objects.Insert(0, item));
        }
        ClearSelection();
        ClearChoice();
        _placing = null;
        SetBrush(w.Result);
        SetTool(PaintTool.Pencil);
        _state.Text = w.SaveName == null ? "Brush ready. Drag to paint." : $"Added “{w.SaveName}” to My objects. Save the project to keep it.";
    }

    internal sealed class BrushWindow : Window
    {
        private readonly MapPicture _look;
        private readonly Stack<int[,]> _undo = new(), _redo = new();
        private int[,] _canvas, _ink;
        private bool _erase;
        private PixelPoint _last;
        internal readonly PixelGrid Board = GridView(3), Source = GridView(2);
        private readonly TextBlock _info = new() { Foreground = Ui.Muted, FontSize = 13 };
        private readonly TextBlock _size = new() { FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
        private readonly Button _undoButton, _redoButton;
        internal readonly Button Use;
        internal readonly TextBox NameBox = new() { PlaceholderText = "Name to keep in My objects (optional)", MaxLength = 64 };
        internal int[,] Result;
        internal string SaveName;

        private static PixelGrid GridView(int zoom) => new() { Zoom = zoom, ShowGrid = true, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        private static Button Btn(string text, Action click)
        {
            var button = new Button { Content = text, HorizontalContentAlignment = HorizontalAlignment.Center };
            button.Click += (_, _) => click();
            return button;
        }
        private static Border Frame(Control body) => new() { Background = Ui.MapBack, Padding = new Thickness(8), CornerRadius = new CornerRadius(8),
            Child = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = body } };
        private static int[,] Blank(int width, int height)
        {
            var a = new int[height, width];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) a[y, x] = -1;
            return a;
        }
        internal static int[,] Crop(int[,] cells, PixelRect r)
        {
            var a = Blank(r.Width, r.Height);
            for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++)
                if ((uint)(y + r.Y) < cells.GetLength(0) && (uint)(x + r.X) < cells.GetLength(1)) a[y, x] = cells[y + r.Y, x + r.X];
            return a;
        }
        private static int[,] Trim(int[,] a)
        {
            int l = a.GetLength(1), t = a.GetLength(0), r = -1, b = -1;
            for (int y = 0; y < a.GetLength(0); y++) for (int x = 0; x < a.GetLength(1); x++)
                if (a[y,x] >= 0) { l = Math.Min(l,x); t = Math.Min(t,y); r = Math.Max(r,x); b = Math.Max(b,y); }
            return r < 0 ? null : Crop(a, new PixelRect(l,t,r-l+1,b-t+1));
        }
        private Picture PictureOf(int[,] a) => Bitmaps.Sheet(a.Cast<int>().Select(v =>
            v >= 0 && _look.TilePictures.TryGetValue(v, out var p) ? p : EmptyChip()).ToList(), a.GetLength(1));

        public BrushWindow(MapPicture look, int[,] map, int[,] initial)
        {
            _look = look;
            Title = "GD Editor  ·  Brush builder";
            Width = 1000; Height = 720; MinWidth = 850; MinHeight = 540;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            var sources = new List<(string Name, Func<int[,]> Cells)> { ("Current map", () => map), ("Current brush", () => initial) };
            static int[,] Sheet(int[] ids, int columns)
            {
                var a = Blank(columns, Math.Max(1,(ids.Length + columns - 1) / columns));
                for (int i = 0; i < ids.Length; i++) a[i / columns, i % columns] = ids[i];
                return a;
            }
            foreach (var part in Chipset.Objects(look.Objects, Palette.ObjectKinds))
                sources.Add(("Objects  ·  " + part.Name, () => Sheet(part.Cells, PaletteColumns)));
            foreach (var sec in look.Sections.Where(s => s.Tiles.Count > 0))
                sources.Add(("Tiles  ·  " + sec.Name, () => Sheet(sec.Tiles.ToArray(), 12)));
            var picker = new ComboBox { ItemsSource = sources.Select(s => s.Name).ToList(), HorizontalAlignment = HorizontalAlignment.Stretch, MaxDropDownHeight = 360 };
            int[,] cells = null;
            picker.SelectionChanged += (_, _) =>
            {
                if (picker.SelectedIndex < 0) return;
                cells = sources[picker.SelectedIndex].Cells();
                Source.Chosen = null;
                var previous = Source.Bitmap;
                Source.Bitmap = Bitmaps.From(PictureOf(cells));
                previous?.Dispose();
                Source.Zoom = picker.SelectedIndex == 0 ? 1 : 2;
            };
            picker.SelectedIndex = 0;
            PixelPoint anchor = default;
            Source.CellPressed += (p, _) => { anchor = p; Source.Chosen = Span(p, p); };
            Source.CellDragged += p => Source.Chosen = Span(anchor, p);
            Source.CellReleased += p =>
            {
                var r = Span(anchor, p);
                Source.Chosen = r;
                var sample = Crop(cells, r);
                if (sample.Cast<int>().Any(v => v >= 0)) { _ink = sample; RefreshBoard(); }
            };
            _canvas = initial.Length == 1 ? Blank(5, 5) : (int[,])initial.Clone();
            _ink = (int[,])initial.Clone();
            if (initial.Length == 1 && initial[0,0] > 0) _canvas[0,0] = initial[0,0];
            Board.CellPressed += (p, right) => { Remember(); _erase = right; _last = p; Draw(p); RefreshBoard(); };
            Board.CellDragged += p =>
            {
                if (p == _last) return;
                foreach (var q in LineCells(_last,p).Skip(1)) Draw(q);
                _last = p;
                RefreshBoard();
            };
            _undoButton = Btn("Undo", () => History(_undo, _redo));
            _redoButton = Btn("Redo", () => History(_redo, _undo));
            var trim = new CheckBox { Content = "Trim empty borders", IsChecked = true };
            Use = Btn("Use brush", () =>
            {
                if (Trim(_canvas) == null) return;
                Result = trim.IsChecked == true ? Trim(_canvas) : _canvas;
                SaveName = string.IsNullOrWhiteSpace(NameBox.Text) ? null : NameBox.Text.Trim();
                Close();
            });
            Use.IsDefault = true;
            Use.Classes.Add("accent");
            Use.Content = new TextBlock { Text="Use brush", Foreground=Ui.GoldInk, FontWeight=FontWeight.Bold };
            var cancel = Btn("Cancel", Close);
            cancel.IsCancel = true;
            static StackPanel Row(params Control[] children)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                foreach (var c in children) row.Children.Add(c);
                return row;
            }
            static StackPanel Top(params Control[] items)
            {
                var panel = new StackPanel { Spacing = 8, Margin = new Thickness(0,0,0,10) };
                foreach (var c in items) panel.Children.Add(c);
                return panel;
            }
            var src = new DockPanel { Children = {
                Docked(Top(Head("1   Pick tiles"), new DockPanel { Children = {
                    Docked(Row(Btn("−", () => Source.Zoom--), Btn("+", () => Source.Zoom++)), Dock.Right), picker } },
                    Muted("Click a tile or drag across a group.")), Dock.Top), Frame(Source) } };
            var dest = new DockPanel { Margin = new Thickness(18,0,0,0), Children = {
                Docked(Top(Head("2   Assemble your brush"),
                    Row(Btn("− Col", () => ResizeBy(-1,0)), Btn("+ Col", () => ResizeBy(1,0)),
                        Btn("− Row", () => ResizeBy(0,-1)), Btn("+ Row", () => ResizeBy(0,1)), _size),
                    Muted("Draw on the grid. Right-drag to erase. Empty cells let the map show through.")), Dock.Top),
                Docked(new StackPanel { Spacing = 8, Margin = new Thickness(0,10,0,0), Children = {
                    Row(_undoButton, _redoButton, Btn("3 × 3", () => { Remember(); _canvas = Crop(_canvas, new PixelRect(0,0,3,3)); RefreshBoard(); }), Btn("Clear", () => { Remember(); _canvas = Blank(_canvas.GetLength(1), _canvas.GetLength(0)); RefreshBoard(); }),
                        Btn("−", () => Board.Zoom--), Btn("+", () => Board.Zoom++)), trim, NameBox } }, Dock.Bottom),
                Frame(Board) } };
            var columns = new Grid { ColumnDefinitions = new ColumnDefinitions("*,1.15*") };
            Grid.SetColumn(dest, 1);
            columns.Children.Add(src); columns.Children.Add(dest);
            Content = new DockPanel { Margin = new Thickness(20,10,20,18), Children = {
                Docked(new DockPanel { Margin = new Thickness(0,16,0,0), Children = {
                    Docked(Row(cancel, Use), Dock.Right), _info } }, Dock.Bottom), columns } };
            Closed += (_,_) => { Source.Bitmap?.Dispose(); Board.Bitmap?.Dispose(); };
            KeyDown += (_,e) =>
            {
                if (NameBox.IsFocused || e.KeyModifiers != KeyModifiers.Control) return;
                if (e.Key == Key.Z) History(_undo,_redo);
                else if (e.Key == Key.Y) History(_redo,_undo);
                else return;
                e.Handled = true;
            };
            RefreshBoard();
        }

        private void Remember() { _undo.Push((int[,])_canvas.Clone()); _redo.Clear(); }
        private void History(Stack<int[,]> from, Stack<int[,]> to)
        {
            if (from.Count == 0) return;
            to.Push(_canvas); _canvas = from.Pop(); RefreshBoard();
        }
        private void ResizeBy(int dx, int dy)
        {
            int w = _canvas.GetLength(1) + dx, h = _canvas.GetLength(0) + dy;
            if (w < 1 || h < 1 || (dx > 0 && w > 64) || (dy > 0 && h > 64)) return;
            Remember(); _canvas = Crop(_canvas, new PixelRect(0,0,w,h)); RefreshBoard();
        }
        private void Draw(PixelPoint p)
        {
            if (_erase) { _canvas[p.Y,p.X] = -1; return; }
            for (int y = 0; y < _ink.GetLength(0) && y+p.Y < _canvas.GetLength(0); y++)
                for (int x = 0; x < _ink.GetLength(1) && x+p.X < _canvas.GetLength(1); x++)
                    if (_ink[y,x] >= 0) _canvas[p.Y+y,p.X+x] = _ink[y,x];
        }
        private void RefreshBoard()
        {
            var pic = PictureOf(_canvas);
            if (Board.Columns != _canvas.GetLength(1) || Board.Rows != _canvas.GetLength(0))
            {
                var previous = Board.Bitmap;
                Board.Bitmap = Bitmaps.From(pic);
                previous?.Dispose();
            }
            else { Bitmaps.Update(Board.Bitmap,pic,new PixelRect(0,0,pic.Width,pic.Height)); Board.InvalidateVisual(); }
            Board.HoverSize = new PixelSize(_ink.GetLength(1),_ink.GetLength(0));
            _size.Text = $"  {_canvas.GetLength(1)} × {_canvas.GetLength(0)}";
            var bounds = Trim(_canvas);
            _info.Text = $"Picked {_ink.GetLength(1)} × {_ink.GetLength(0)}    ·    " +
                (bounds == null ? "Add tiles to start" : $"Painted area {bounds.GetLength(1)} × {bounds.GetLength(0)}");
            _info.VerticalAlignment = VerticalAlignment.Center;
            Use.IsEnabled = bounds != null;
            _undoButton.IsEnabled = _undo.Count > 0; _redoButton.IsEnabled = _redo.Count > 0;
        }
    }
}
