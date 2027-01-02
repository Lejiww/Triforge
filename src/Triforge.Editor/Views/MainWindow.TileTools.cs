using Triforge.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// Tools every tile editor has: a tile picked from the map (I, as the right button does while drawing), all equal tiles of a map
/// replaced at once (Shift with the paint bucket, or the tile's menu), and a stamp mirrored (X left and right, Y top and bottom).
/// </summary>
public sealed partial class MainWindow
{
    private static readonly (string Data, bool Stroked) s_pickIcon = ("M4 20v-3l8.5-8.5 3 3L7 20z M11 7l6 6 M14 8l3.2-3.2a2.1 2.1 0 0 1 3 3L17 11", true);
    private static readonly (string Data, bool Stroked) s_mirrorIcon = ("M12 3v3 M12 9v3 M12 15v3 M9 7L3 17h6z M15 7l6 10h-6z", true);
    private static readonly (string Data, bool Stroked) s_mirrorDownIcon = ("M3 12h3 M9 12h3 M15 12h3 M7 9L17 3v6z M7 15l10 6v-6z", true);

    // ---------------------------------------------------------------- all equal tiles

    /// <summary>The cells with the same tile as the one given, on the layer drawn on; only the chosen rectangle's when it is one of them.</summary>
    private List<PixelPoint> Alike(PixelPoint c)
    {
        var t = Painted;
        var l = new List<PixelPoint>();
        if ((uint)c.Y >= t.GetLength(0) || (uint)c.X >= t.GetLength(1)) return l;
        int from = t[c.Y, c.X];
        var r = _selTiles is { } sel && sel.Contains(c) ? sel : new PixelRect(0, 0, t.GetLength(1), t.GetLength(0));
        for (int y = r.Y; y < Math.Min(r.Bottom, t.GetLength(0)); y++)
            for (int x = r.X; x < Math.Min(r.Right, t.GetLength(1)); x++)
                if (t[y, x] == from) l.Add(new(x, y));
        return l;
    }

    private void FillAlike(PixelPoint c) => Apply(Alike(c).Select(p => (p.X, p.Y, BrushAt(p.X, p.Y))).ToList());

    /// <summary>Every tile of the map that is like the one given becomes the chosen one: one step.</summary>
    internal void ReplaceAlike(PixelPoint c)
    {
        if (!CanPaint || EventsOn || InRoomObjects || _painting) return;
        int n = Alike(c).Count;
        BeginStroke(c);
        FillAlike(c);
        _painting = false;
        EndStroke();
        _state.Text = $"{n:n0} equal tile{(n == 1 ? "" : "s")} replaced. Undo: Ctrl+Z.";
    }

    // ---------------------------------------------------------------- the stamp mirrored

    private Control MirrorControls()
    {
        Button One((string, bool) icon, string name, string tip, bool down)
        {
            var b = new Button { Name = name, Content = Ui.Icon(icon, 16), Classes = { "flat" } };
            ToolTip.SetTip(b, tip);
            Avalonia.Automation.AutomationProperties.SetName(b, tip.Split(" (")[0]);
            b.Click += (_, _) => _ = MirrorStamp(down);
            return b;
        }
        return new StackPanel
        {
            Children =
            {
                One(s_mirrorIcon, "MirrorStamp", "Mirror the chosen tiles left and right (X)", false),
                One(s_mirrorDownIcon, "MirrorStampDown", "Mirror the chosen tiles top and bottom (Y)", true),
            },
        };
    }

    /// <summary>The chosen tiles (or the rectangle chosen on the map) mirrored, each tile with its picture: made of the game's squares
    /// turned over where the game has no such tile.</summary>
    internal async Task MirrorStamp(bool down)
    {
        if (_open == null || !CanPaint || EventsOn || InRoomObjects || _painting) return;
        int[,] from = _brush;
        if (_tool == PaintTool.Select && _selTiles is { } r)
        {
            var t = Painted;
            from = new int[r.Height, r.Width];
            for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++) from[y, x] = t[r.Y + y, r.X + x];
        }
        int h = from.GetLength(0), w = from.GetLength(1), lacking = 0;
        var other = new Dictionary<int, int>();
        Step step = null;
        foreach (int tile in from.Cast<int>().Distinct().Where(t => t >= 0))
        {
            if (tile is >= BookMap.OwnBase and < BookMap.KeptBase) { if ((other[tile] = OwnMirrored(tile, down)) < 0) { other[tile] = tile; lacking++; } continue; }
            int game = BookMap.GameTile(tile), flip = down ? 2 : 1;
            var squares = Enumerable.Range(0, 4).Select(q => (ushort)(_tiles.Square(game, q ^ flip) ^ (down ? 0x8000 : 0x4000))).ToArray();
            int id = _tiles.Find(squares);
            if (id < 0 && (!VanillaOnly || NativeComposite))
            {
                step ??= Begin("Mirrored tiles", new[] { "tileset" }, session: false);
                try { id = _tiles.Add(squares); } catch (TableFullException) { }
            }
            if (id < 0) { other[tile] = tile; lacking++; }
            else other[tile] = tile >= BookMap.KeptBase ? BookMap.Keep(BookMap.KeptLook(tile), id) : id;
        }
        if (step != null) { End(step); await Redraw(); }
        var to = new int[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                to[y, x] = from[down ? h - 1 - y : y, down ? x : w - 1 - x] is var t and >= 0 ? other[t] : -1;
        ClearChoice();
        _placing = null;
        SetBrush(to);
        if (_tool is PaintTool.Select or PaintTool.Eraser or PaintTool.Pick) SetTool(PaintTool.Pencil);
        UpdateBrushHint();
        _state.Text = (w * h == 1 ? "The tile is mirrored" : "The stamp is mirrored") + (lacking > 0 ? $"; {lacking} of its tiles {(lacking == 1 ? "has" : "have")} no mirrored picture and stay{(lacking == 1 ? "s" : "")} as {(lacking == 1 ? "it is" : "they are")}." : ". Click the map to put it down.");
    }

    // a tile of one's own mirrored: its tileset has one that looks so, or it looks the same itself (-1: none)
    private int OwnMirrored(int tile, bool down)
    {
        if (PictureOf(tile) is not { } px) return -1;
        var want = new uint[256];
        for (int i = 0; i < 256; i++) want[i] = px[down ? i ^ 0xf0 : i ^ 0x0f];
        if (want.AsSpan().SequenceEqual(px)) return tile;
        foreach (int t in _openPicture.Sections.FirstOrDefault(s => s.Set > 0 && s.Tiles.Contains(tile))?.Tiles ?? new())
            if (t >= 0 && _openPicture.TilePictures.TryGetValue(t, out var has) && want.AsSpan().SequenceEqual(has)) return t;
        return -1;
    }
}
