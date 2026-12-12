using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's one drawing place, the Pixel Studio, over the whole window, for each thing drawn: a sprite's pictures
/// as the game draws them (their pixels go into the sheets' tiles the game takes them from), an own look (free colours,
/// pictures added, copied, deleted: the animations follow), a sheet of the game (its colour numbers in the colours
/// shown), Link (a pose's pictures, or his whole sheet). Done keeps, Cancel puts back what the studio changed; the
/// window's own Cancel puts back everything changed since it opened, as before.
/// </summary>
public sealed partial class DatabaseWindow
{
    private readonly ContentControl _studioLayer = new() { IsVisible = false };
    private PixelStudio _studio;

    private void OpenStudio(StudioDoc doc, int picture = 0)
    {
        if (doc.Count == 0) return;
        _studio = new PixelStudio(doc, picture);
        _studio.Closed += _ =>
        {
            _studioLayer.Content = null;
            _studioLayer.IsVisible = false;
            _studio = null;
            // what shows the pictures, again
            if (_tab == "Sprites")
            {
                // the sprites showing the sheets painted: their card pictures made again
                if (_spr != null) PictureChanged(_spr.Id);
                if (_anOwner != null) AnBuild();
                ShowCategory(_cat);
            }
            else if (_tab == "Animations") AnBuild();
            else if (_tab == "Link") LkBuild();
            else if (_tab == "Graphics") { if (_sheet != null) { _work = _sheet.Indexes.ToArray(); } Draw(); }
            // what the studio changed: one step of the window's Undo
            Avalonia.Threading.Dispatcher.UIThread.Post(Checkpoint, Avalonia.Threading.DispatcherPriority.Background);
        };
        _studioLayer.Content = _studio;
        _studioLayer.IsVisible = true;
    }

    internal PixelStudio StudioShown => _studio;

    private Button StudioButton(string text, Action open)
    {
        var b = new Button { Content = Ui.WithText(Ui.Pencil, text, 15), Classes = { "gold" }, Margin = new Thickness(0, 0, 6, 6) };
        ToolTip.SetTip(b, "Draw it big: tools, its colours, its pictures playing, the picture before faint, mirrored drawing");
        b.Click += (_, _) => open();
        return b;
    }

    // ---------------------------------------------------------------- a sprite's pictures, into the sheets

    private sealed class FramesDoc : StudioDoc
    {
        private readonly DatabaseWindow _w;
        private readonly List<FramePicture> _f;
        private readonly int[] _sheets;
        public FramesDoc(DatabaseWindow w)
        {
            _w = w;
            _f = w._frames.ToList();
            _sheets = _f.SelectMany(f => f.BlockSheets).Where(x => x >= 0).Distinct().ToArray();
            foreach (int sh in _sheets)
            {
                var pic = w._sheets.Sprites[sh];
                if (!w._before.ContainsKey(pic)) w._before[pic] = (pic.Raw.ToArray(), pic.Changed);
            }
        }
        public override string Name => _w._spr?.Name ?? "";
        public override string Note => "its pictures as the game draws them · changes go into the game's sheets for you";
        public override int Count => _f.Count;
        public override int Width(int i) => _f[i].Width;
        public override int Height(int i) => _f[i].Height;
        public override uint[] Picture(int i) => _f[i].Draw(_w.SheetNow);
        public override bool Indexed => true;
        public override string Label(int i) => _f[i].Label;
        public override uint[] Swatches(int i, PixelPoint? at)
        {
            int piece = at is { } p && _f[i].Source(p.X, p.Y) is { } s ? s.Piece : 0;
            return _f[i].PieceColours(Math.Min(piece, Math.Max(0, _f[i].Pieces.Length - 1)));
        }
        public override long Read(int i, int x, int y) => _f[i].Source(x, y) is { Sheet: >= 0 } s ? _w.SheetNow(s.Sheet)[s.SheetY * 128 + s.SheetX] : -1;
        public override void Write(int i, int x, int y, long v)
        {
            if (_f[i].Source(x, y) is { Sheet: >= 0 } s) _w.Work(s.Sheet)[s.SheetY * 128 + s.SheetX] = (byte)v;
        }
        public override bool SamePart(int i, int x0, int y0, int x, int y) => _f[i].Source(x0, y0)?.Piece == _f[i].Source(x, y)?.Piece;
        public override string Why(int i, int x, int y) => _f[i].Source(x, y) is { Sheet: < 0 } ? "Drawn from Link's own tiles: Link (Characters) changes them." : "Nothing of it there.";
        public override object Save() => _sheets.ToDictionary(sh => sh, sh => _w.SheetNow(sh).ToArray());
        public override void Load(object s) { foreach (var (sh, idx) in (Dictionary<int, byte[]>)s) _w._frameWork[sh] = idx.ToArray(); }
        public override Task Commit() => _w.FrameEndStroke();
        public override Func<int, Task<string>> Import => async i => { _w._frame = _f[i]; return await _w.ImportFrame(); };
        public override Func<int, Task<string>> Export => async i => { _w._frame = _f[i]; return await _w.ExportFrame(); };
    }

    // ---------------------------------------------------------------- an own look, in free colours

    private sealed class LookDoc : StudioDoc
    {
        private readonly DatabaseWindow _w;
        public LookDoc(DatabaseWindow w) { _w = w; w.LookBefore(); }
        private LookModel L => _w.Look;
        public override string Name => _w.OwnerName + " · its own look";
        public override string Note => "pictures of its own, in any colour · the animations show them";
        public override int Count => L?.Pictures.Count ?? 0;
        public override int Width(int i) => L.FrameWidth;
        public override int Height(int i) => L.FrameHeight;
        public override uint[] Picture(int i) => L.Pictures[i];
        public override bool Indexed => false;
        public override uint[] Swatches(int i, PixelPoint? at) => L.Pictures.SelectMany(p => p).Where(c => (c >> 24) >= 0x80).Select(c => c | 0xFF000000u).Distinct().Take(40).ToArray();
        public override long Read(int i, int x, int y) => x < 0 || y < 0 || x >= L.FrameWidth || y >= L.FrameHeight ? -1 : L.Pictures[i][y * L.FrameWidth + x];
        public override void Write(int i, int x, int y, long v) => L.Pictures[i][y * L.FrameWidth + x] = (uint)v;
        public override object Save() => L?.Clone();
        public override void Load(object s) => _w.Look = ((LookModel)s)?.Clone();
        public override Task Commit() { _w.AnMark(); return Task.CompletedTask; }
        public override bool CanAdd => true;
        public override void Add(int after, bool copy)
        {
            var l = L;
            int at = after + 1;
            l.Pictures.Insert(at, copy ? l.Pictures[after].ToArray() : new uint[l.FrameWidth * l.FrameHeight]);
            foreach (var a in l.Animations) for (int k = 0; k < a.Frames.Count; k++) if (a.Frames[k] >= at) a.Frames[k]++;
        }
        public override void Remove(int i)
        {
            var l = L;
            if (l.Pictures.Count <= 1) return;
            l.Pictures.RemoveAt(i);
            foreach (var a in l.Animations)
                for (int k = a.Frames.Count - 1; k >= 0; k--)
                {
                    if (a.Frames[k] == i && a.Frames.Count > 1) { a.Frames.RemoveAt(k); a.Times.RemoveAt(k); }
                    else if (a.Frames[k] >= i) a.Frames[k] = Math.Max(0, a.Frames[k] - 1);
                }
        }
        public override Func<int, Task<string>> Import => async _ => await _w.ImportLookPictures();
        public override Func<int, Task<string>> Export => async _ => await _w.ExportLook();
    }

    // ---------------------------------------------------------------- a sheet of the game, in the colours shown

    private sealed class SheetDoc : StudioDoc
    {
        private readonly DatabaseWindow _w;
        private readonly SheetPicture _s;
        private byte[] _px;
        public SheetDoc(DatabaseWindow w)
        {
            _w = w;
            _s = w._sheet;
            _px = _s.Indexes.ToArray();
            if (!w._before.ContainsKey(_s)) w._before[_s] = (_s.Raw.ToArray(), _s.Changed);
        }
        public override string Name => _s.Name;
        public override string Note => "the game's sheet: 8 x 8 tiles, in the colours chosen on its page";
        public override int Count => 1;
        public override int Width(int i) => 128;
        public override int Height(int i) => _px.Length / 128;
        public override bool Indexed => true;
        public override uint[] Swatches(int i, PixelPoint? at) => _w.Colours();
        public override uint[] Picture(int i)
        {
            var c = _w.Colours();
            var p = new uint[_px.Length];
            for (int k = 0; k < p.Length; k++) p[k] = _px[k] == 0 ? 0 : c[Math.Min(_px[k], c.Length - 1)] | 0xFF000000u;
            return p;
        }
        public override long Read(int i, int x, int y) => x < 0 || y < 0 || x >= 128 || y * 128 + x >= _px.Length ? -1 : _px[y * 128 + x];
        public override void Write(int i, int x, int y, long v) => _px[y * 128 + x] = (byte)v;
        public override object Save() => _px.ToArray();
        public override void Load(object s) => _px = ((byte[])s).ToArray();
        public override async Task Commit()
        {
            if (!_px.AsSpan().SequenceEqual(_s.Indexes)) await _w._sheets.Set(_s, _px.ToArray());
            int row = _w._rows.IndexOf(_s);
            if (row >= 0 && _s.Changed && _w._list.Items[row] is ListBoxItem li) li.Content = "● " + _s.Name;
        }
        public override Func<int, Task<string>> Import => async _ => { var r = await _w.Import(); _px = _s.Indexes.ToArray(); return r; };
        public override Func<int, Task<string>> Export => async _ => await _w.Export();
    }

    // ---------------------------------------------------------------- Link: a pose's pictures, or his whole sheet

    private sealed class LinkDoc : StudioDoc
    {
        private readonly DatabaseWindow _w;
        private readonly LinkPose _pose;
        public LinkDoc(DatabaseWindow w) { _w = w; _pose = w._lkPose; w._lkBefore ??= w._link.Indexes.ToArray(); }
        public override string Name => "Link · " + (_pose?.Name ?? "his whole sheet");
        public override string Note => "his own tiles, in the colours of the mail shown";
        public override int Count => _pose?.Frames.Count ?? 1;
        public override int Width(int i) => _pose == null ? LinkModel.Width : _pose.Frames[i].Width;
        public override int Height(int i) => _pose == null ? LinkModel.Height : _pose.Frames[i].Height;
        public override bool Indexed => true;
        public override uint[] Swatches(int i, PixelPoint? at) => _w.LkColours();
        public override uint[] Picture(int i)
        {
            var c = _w.LkColours();
            if (_pose != null) return _pose.Frames[i].Draw(_w._link.Indexes, _ => c);
            var px = _w._link.Indexes;
            var p = new uint[px.Length];
            for (int k = 0; k < p.Length; k++) p[k] = px[k] == 0 ? 0 : c[px[k] & 15] | 0xFF000000u;
            return p;
        }
        private (int X, int Y)? At(int i, int x, int y)
        {
            if (_pose == null) return x >= 0 && y >= 0 && x < LinkModel.Width && y < LinkModel.Height ? (x, y) : null;
            return _pose.Frames[i].Source(x, y) is { SheetX: >= 0 } s ? (s.SheetX, s.SheetY) : null;
        }
        public override long Read(int i, int x, int y) => At(i, x, y) is { } a ? _w._link.Indexes[a.Y * LinkModel.Width + a.X] : -1;
        public override void Write(int i, int x, int y, long v) { if (At(i, x, y) is { } a) _w._link.Indexes[a.Y * LinkModel.Width + a.X] = (byte)v; }
        public override bool SamePart(int i, int x0, int y0, int x, int y) => _pose == null || _pose.Frames[i].Source(x0, y0)?.Piece == _pose.Frames[i].Source(x, y)?.Piece;
        public override string Why(int i, int x, int y) => "That part is his sword, his shield or an item: not his sheet.";
        public override object Save() => _w._link.Indexes.ToArray();
        public override void Load(object s) => _w._link.Indexes = ((byte[])s).ToArray();
        public override Func<int, Task<string>> Import => async i => { if (_pose != null) _w._lkFrame = _pose.Frames[i]; return await _w.LkImport(); };
        public override Func<int, Task<string>> Export => async i => { if (_pose != null) _w._lkFrame = _pose.Frames[i]; return await _w.LkExport(); };
    }

    // ---- the self test's hands
    internal void TestStudioFrames(int picture) => OpenStudio(new FramesDoc(this), picture);
    internal void TestStudioLook() => OpenStudio(new LookDoc(this));
    internal void TestStudioSheet() => OpenStudio(new SheetDoc(this));
    internal void TestStudioLink() => OpenStudio(new LinkDoc(this));
    internal GameSheets SheetsData => _sheets;
}
