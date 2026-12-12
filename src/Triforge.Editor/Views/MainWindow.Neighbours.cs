using Triforge.Api;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// Going from a room to the one beside it: the game's rooms sit on a grid 16 rooms wide (a door at a room's outer wall
/// leads to the room beyond it); a pill on each edge of the map names the room there when it is part of the same floor
/// or a door of this room leads to it - a click (or Ctrl+arrow) opens it. And a room cleared, or put back as the game
/// has it (the game data the open one was made from, else as it was opened).
/// </summary>
public sealed partial class MainWindow
{
    private static readonly string[] kEdgeArrows = { "↑", "↓", "←", "→" };
    private readonly Button[] _edges = new Button[4];   // top, bottom, left, right (the doors' sides)

    /// <summary>The four pills over the map's edges.</summary>
    private bool _showEdgePills;

    /// <summary>The names of the maps beside, on the map's edges (View; a click goes there, as Ctrl+arrows).</summary>
    public void SetEdgePills(bool on) { _showEdgePills = on; ShowEdges(); RefreshMenuChecks(); }

    private void AddEdgePills(Panel mapArea)
    {
        for (int side = 0; side < 4; side++)
        {
            var b = new Button { Classes = { "edge" }, IsVisible = false, Padding = new Thickness(12, 5), CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(Color.Parse("#ebf2c27b")), Foreground = new SolidColorBrush(Color.Parse("#2a1a10")), FontWeight = FontWeight.SemiBold, FontSize = 13 };
            int s = side;
            b.Click += (_, _) => GoNeighbour(s);
            _edges[side] = b;
            var h = side switch { 2 => HorizontalAlignment.Left, 3 => HorizontalAlignment.Right, _ => HorizontalAlignment.Center };
            var v = side switch { 0 => VerticalAlignment.Top, 1 => VerticalAlignment.Bottom, _ => VerticalAlignment.Center };
            var c = OverMap(b, h, v);
            // (clear of the hint at the top right, the zoom at the bottom right, the layers at the top left)
            c.Margin = side switch { 0 => new Thickness(0, 48, 0, 0), 1 => new Thickness(0, 0, 0, 64), 2 => new Thickness(14, 0, 0, 0), _ => new Thickness(0, 0, 22, 0) };
            mapArea.Children.Add(c);
        }
    }

    /// <summary>The room beside the one open on a side, when it is part of the same floor or one of its doors leads there.</summary>
    private MapNode Neighbour(int side)
    {
        if (_open?.Kind == MapKind.Area) return AreaBeside(side);   // (an area: the one the game scrolls to on that side)
        if (_open?.Kind != MapKind.Room || !_ro.Has(_open.Id)) return null;
        int id = _open.Id, to = GridStep(id, side);
        if (to < 0 || !_ro.Has(to) || Find(Maps, MapKind.Room, to) is not { } node) return null;
        bool sameFloor = MapCatalog.FloorOf.TryGetValue(id, out var a) && MapCatalog.FloorOf.TryGetValue(to, out var b) && a == b;
        return sameFloor || HasOuterDoor(side) ? node : null;
    }

    /// <summary>
    /// The room id beside a room on the game's grid (16 rooms wide; a room made in the editor stays in its floor's 16 x 16
    /// grid); -1: past the edge.
    /// </summary>
    private static int GridStep(int id, int side)
    {
        int col = id & 15, row = id >> 4 & 15;
        if (id >= MapCatalog.RoomCount)
            return side switch { 0 => row > 0 ? id - 16 : -1, 1 => row < 15 ? id + 16 : -1, 2 => col > 0 ? id - 1 : -1, _ => col < 15 ? id + 1 : -1 };
        int to = side switch { 0 => id - 16, 1 => id + 16, 2 => col > 0 ? id - 1 : -1, _ => col < 15 ? id + 1 : -1 };
        return to >= 0 && to < MapCatalog.RoomCount ? to : -1;
    }

    // a door of the room open on that side's outer wall (it leads to the room beyond)
    private bool HasOuterDoor(int side)
    {
        var shape = _ro.Get(_open.Id);
        return shape.Doors.SelectMany(l => l).Any(d => ((int)d.Side & 3) == side && !IsExitType(d.Type) && LeadsTo(side, Math.Min(d.Position, 11)).Room >= 0);
    }

    /// <summary>The pills shown for the room open, for an area when the areas beside are not shown.</summary>
    private void ShowEdges()
    {
        for (int side = 0; side < 4; side++)
        {
            var n = !_showEdgePills || _open?.Kind == MapKind.Area && _showBeside ? null : Neighbour(side);   // (the areas beside shown: their strips say it)
            _edges[side].IsVisible = n != null;
            if (n == null) continue;
            _edges[side].Content = $"{kEdgeArrows[side]} {n.Name}";
            ToolTip.SetTip(_edges[side], $"{MapCatalog.Title(n.Id)} (Ctrl+{kEdgeArrows[side]})");
        }
    }

    private void GoNeighbour(int side)
    {
        if (Neighbour(side) is { } n && _open != null) { _travelBack.Push((_open, _mapScroll.Offset)); Select(n); }
    }

    // ---------------------------------------------------------------- a room cleared, a room as the game has it

    /// <summary>The room card of the Map tab: clear it, put it back.</summary>
    private void RoomCard()
    {
        if (!InRoomObjects) return;
        _mapHost.Children.Add(Section("The room", "its pieces, sprites, chests, pots"));
        var row = new WrapPanel();
        var clear = new Button { Content = "Clear the room", Margin = new Thickness(0, 0, 6, 6) };
        ToolTip.SetTip(clear, "Its pieces, sprites, chests, pots, blocks and torches taken away; its doors kept (one step to undo)");
        clear.Click += (_, _) => ClearRoom();
        var back = new Button { Content = "Back to the original", Margin = new Thickness(0, 0, 6, 6) };
        ToolTip.SetTip(back, "The room as the game has it: its pieces, doors, sprites, chests, pots and properties (one step to undo)");
        back.Click += (_, _) => _ = RoomBackToOriginal();
        row.Children.Add(clear);
        row.Children.Add(back);
        _mapHost.Children.Add(row);
    }

    /// <summary>The room emptied: only its doors (and the frame of its shape) left; one step to undo.</summary>
    private void ClearRoom()
    {
        if (!InRoomObjects) return;
        int room = _open.Id;
        RoomChange(w =>
        {
            foreach (var l in w.Layers) l.Clear();
            w.ExtraChests.Clear();
            w.Loose.Clear();
            w.Shape.Blocks.Clear();
            w.Shape.Torches.Clear();
            _rm.SetSprites(room, Array.Empty<RmSprite>());
            _chosenItem = null;
            _selItems.Clear();
            return true;
        }, $"{_open.Name}: cleared");
    }

    /// <summary>
    /// The game data the open one was made from, as the launcher made it from its ROM (rom.json's base, back to one never
    /// edited); null: none (the open one's own file then).
    /// </summary>
    private string OriginalDataPath()
    {
        try
        {
            string folder = DataFolder, roms = Path.GetDirectoryName(folder);
            for (int i = 0; i < 16 && folder != null; i++)
            {
                string json = Path.Combine(folder, "rom.json");
                if (!File.Exists(json) || JsonNode.Parse(File.ReadAllText(json)) is not JsonObject o) return null;
                string Get(string k) => o.FirstOrDefault(p => string.Equals(p.Key, k, StringComparison.OrdinalIgnoreCase)).Value?.ToString();
                string data = Path.Combine(folder, Path.GetFileName(_data.DataPath));
                if (!string.Equals(Get("edited"), "true", StringComparison.OrdinalIgnoreCase) && File.Exists(data))
                    return string.Equals(Path.GetFullPath(data), Path.GetFullPath(_data.DataPath), StringComparison.OrdinalIgnoreCase) ? null : data;
                string b = Get("base");
                if (string.IsNullOrEmpty(b) || roms == null) return null;
                folder = Path.Combine(roms, b);
            }
        }
        catch { }
        return null;
    }

    /// <summary>The room put back as the game has it (its pieces, doors, sprites, chests, pots, properties); one step to undo.</summary>
    private async Task RoomBackToOriginal()
    {
        if (!InRoomObjects) return;
        int room = _open.Id;
        string path = OriginalDataPath();
        // the game data it came from, else the open one as it is on the disk
        var f = new GameDataFile(path ?? _data.DataPath);
        var ro = new RoomObjects(f);
        var rm = new RoomEvents(f);
        var props = new MapProperties(f);
        var step = Begin($"{_open.Name}: back to the original", new[] { $"ro:{room}", $"rm:{room}", "props" }, session: false);
        if (!_ro.Set(room, ro.Get(room)))
        {
            _state.Text = "The game's table of blocks or torches is full: delete one (any room's) to free a place.";
            return;
        }
        _rm.SetSprites(room, rm.Sprites(room));
        _rm.SetSecrets(room, rm.Secrets(room));
        _rm.SetChests(room, rm.ChestsOf(room));
        _props.SetHeader(room, props.Header(room));
        _chosenItem = null;
        _selItems.Clear();
        End(step);
        _state.Text = path != null ? "Back as the game has it." : "Back as the game data was on the disk (the one it was made from is not here).";
        await RoomChanged();
    }

    // ---- the self test's hands
    internal string EdgeText(int side) => _edges[side].IsVisible ? _edges[side].Content as string : null;
    internal void TestNeighbour(int side) => GoNeighbour(side);
    internal void TestClearRoom() => ClearRoom();
    internal Task TestBackToOriginal() => RoomBackToOriginal();
    internal string TestOriginalPath => OriginalDataPath();
}
