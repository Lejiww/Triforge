using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's sprites: every sprite type of the game (enemies, bosses, people and animals, things...), its pictures
/// as the game draws them - painted in the Pixel Studio (FramesDoc), each pixel going into the sheet tile the game takes
/// it from, so the sheet follows (and every sprite that shows those tiles), a picture brought in or saved -, its numbers
/// (health, touch damage, prize pack: kept in the game data's database file, as the game keeps them in its code).
/// </summary>
public sealed partial class DatabaseWindow
{
    private GameSprites _sprites;
    private readonly NumericUpDown _health = new() { Minimum = 0, Maximum = 255, FormatString = "0", FontSize = 13, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox _damage = new() { FontSize = 13, HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = Enumerable.Range(0, 10).Select(g => $"Group {g}").ToList() };
    private SpriteEntry _spr;
    private List<FramePicture> _frames = new();
    private FramePicture _frame;
    private bool _sprFilling;
    private readonly Dictionary<int, byte[]> _frameWork = new();          // the sheets being changed by a stroke
    private readonly Dictionary<SpriteEntry, (int, int, int)> _numbersBefore = new();

    /// <summary>The self test's hands: a picture file in place of the file pickers.</summary>
    internal string TestFrameImportPath, TestFrameExportPath;

    /// <summary>The sprites by kind, as the Own looks list shows them.</summary>
    private static readonly (string Name, ActorKind[] Kinds)[] kSpriteGroups =
    {
        ("Enemies", new[] { ActorKind.Enemy }), ("Bosses", new[] { ActorKind.Boss }), ("People & animals", new[] { ActorKind.Npc }),
        ("Things to pick up", new[] { ActorKind.Pickup }), ("Things of the world", new[] { ActorKind.Prop }), ("Traps", new[] { ActorKind.Hazard }),
        ("Shots", new[] { ActorKind.Projectile }), ("Effects and others", new[] { ActorKind.Effect, ActorKind.Weapon, ActorKind.Spell, ActorKind.Player }),
    };

    // the numbers' boxes (the Stats page's)
    private void SpriteNumbers()
    {
        _health.ValueChanged += (_, _) => { if (!_sprFilling && _spr != null) { NumbersBefore(); _spr.Health = (int)(_health.Value ?? 0); SprMark(); } };
        _damage.SelectionChanged += (_, _) => { if (!_sprFilling && _spr != null && _damage.SelectedIndex >= 0) { NumbersBefore(); _spr.Damage = _damage.SelectedIndex; SprMark(); } };
    }

    private static Control RowOf(string label, Control c)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("110,*"), ColumnSpacing = 8 };
        g.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(c, 1);
        g.Children.Add(c);
        return g;
    }

    // a sprite changed: its dot on its card and in the Own looks list
    private void SprMark()
    {
        int i = _anRows.IndexOf(_spr);
        if (i >= 0 && _anList.Items[i] is ListBoxItem li) li.Content = AnLine(_spr);
        MarkCards();
    }

    private void NumbersBefore() { if (!_numbersBefore.ContainsKey(_spr)) _numbersBefore[_spr] = (_spr.Health, _spr.Damage, _spr.Prize); }

    private void ShowNumbers()
    {
        _sprFilling = true;
        _health.Value = _spr.Health;
        _damage.SelectedIndex = Math.Clamp(_spr.Damage, 0, 9);
        _sprFilling = false;
    }

    /// <summary>A sprite opened: its frames as the game draws them, the first chosen.</summary>
    public async Task OpenSprite(SpriteEntry s)
    {
        _spr = s;
        ShowNumbers();
        if (StoryPair)
        {
            var pair = await GameEngine.Run(() => (StoryFrames(true), StoryFrames(false)));
            if (_spr != s) return;
            (_house, _sanctuary) = pair;
            foreach (var frame in _house.Concat(_sanctuary))
                frame.Draw(SheetNow).CopyTo(frame.Pixels, 0);
            if (_house.Count == 0 || _sanctuary.Count == 0) _uncle = _house.Count > 0;
            _frames = _uncle ? _house : _sanctuary;
        }
        else
        {
            var frames = await _sprites.Frames(s.Id);
            if (_spr != s) return;
            _frames = frames;
        }
        _frame = _frames.FirstOrDefault();
    }

    private byte[] SheetNow(int sheet) => _frameWork.TryGetValue(sheet, out var w) ? w : sheet >= 0 && sheet < _sheets.Sprites.Count ? _sheets.Sprites[sheet].Indexes : null;

    private byte[] Work(int sheet)
    {
        if (!_frameWork.TryGetValue(sheet, out var w)) _frameWork[sheet] = w = _sheets.Sprites[sheet].Indexes.ToArray();
        return w;
    }

    // the sheets of the frame as they are before their first change (for Cancel)
    private void FrameRemember()
    {
        foreach (int sh in _frame.BlockSheets.Where(x => x >= 0).Distinct())
        {
            var pic = _sheets.Sprites[sh];
            if (!_before.ContainsKey(pic)) _before[pic] = (pic.Raw.ToArray(), pic.Changed);
        }
    }

    /// <summary>
    /// The sheets changed by the stroke given to the game (their bytes made again by the game). Pixels drawn while the
    /// game makes them stay in the work (the next stroke's end gives them): only a sheet given as it is now is let go.
    /// </summary>
    private async Task FrameEndStroke()
    {
        foreach (var (sh, w) in _frameWork.ToList())
        {
            var pic = _sheets.Sprites[sh];
            var sent = w.ToArray();
            if (!sent.AsSpan().SequenceEqual(pic.Indexes)) await _sheets.Set(pic, sent);
            if (_frameWork.TryGetValue(sh, out var now) && now.AsSpan().SequenceEqual(sent)) _frameWork.Remove(sh);
            MarkRow(pic);
        }
        if (_frameWork.Count == 0) Checkpoint();
    }

    /// <summary>A PNG of the frame's size: each pixel into the sheet, to the nearest colour of the piece under it.</summary>
    public async Task<string> ImportFrame()
    {
        if (_frame == null) return null;
        string path = TestFrameImportPath;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "A picture for " + _frame.Label, AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            if (files.Count == 0) return null;
            path = files[0].TryGetLocalPath();
        }
        if (path == null) return null;
        uint[] px; int w, h;
        try { (px, w, h) = ReadPng(path); }
        catch (Exception e) { return "Not read: " + e.Message; }
        if (w != _frame.Width || h != _frame.Height) return $"The picture is {w} x {h}: it must be the frame's size, {_frame.Width} x {_frame.Height}.";
        FrameRemember();
        // only the pixels whose colour changes: a colour the picture already shows keeps its number in the sheet (a
        // palette may hold the same colour twice, and the same tile shows in other colours in other pictures)
        var now = _frame.Draw(SheetNow);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                uint want = px[y * w + x], shown = now[y * w + x];
                bool clear = (want >> 24) < 0x80;
                if (clear ? (shown >> 24) == 0 : (shown >> 24) != 0 && (shown | 0xFF000000u) == (want | 0xFF000000u)) continue;
                if (_frame.Source(x, y) is { } s && s.Sheet >= 0)
                    Work(s.Sheet)[s.SheetY * 128 + s.SheetX] = Nearest(want, _frame.PieceColours(s.Piece));
            }
        await FrameEndStroke();
        return $"Brought in: {Path.GetFileName(path)}.";
    }

    /// <summary>The frame as a PNG, as the game draws it now.</summary>
    public async Task<string> ExportFrame()
    {
        if (_frame == null) return null;
        string path = TestFrameExportPath;
        if (path == null)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Save " + _frame.Label, SuggestedFileName = $"{_spr.Name.Replace(' ', '_')}_{_frame.Graphics}_{_frame.Direction}.png", DefaultExtension = "png", FileTypeChoices = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            path = file?.TryGetLocalPath();
        }
        if (path == null) return null;
        var px = _frame.Draw(SheetNow);
        var bmp = new WriteableBitmap(new PixelSize(_frame.Width, _frame.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using (var fb = bmp.Lock())
        {
            var line = new byte[fb.RowBytes];
            for (int y = 0; y < _frame.Height; y++)
            {
                Array.Clear(line);
                for (int x = 0; x < _frame.Width; x++)
                {
                    uint c = px[y * _frame.Width + x];
                    if ((c >> 24) == 0) continue;
                    line[x * 4] = (byte)(c >> 16); line[x * 4 + 1] = (byte)(c >> 8); line[x * 4 + 2] = (byte)c; line[x * 4 + 3] = 0xFF;
                }
                System.Runtime.InteropServices.Marshal.Copy(line, 0, fb.Address + y * fb.RowBytes, fb.RowBytes);
            }
        }
        bmp.Save(path);
        return "Saved as " + Path.GetFileName(path) + ".";
    }

    // Cancel: the numbers changed in the window as they were
    private void PutNumbersBack()
    {
        foreach (var (s, (h, d, p)) in _numbersBefore) { s.Health = h; s.Damage = d; s.Prize = p; }
    }

    // the self test's hands
    internal FramePicture Frame => _frame;
    internal List<FramePicture> FramesShown => _frames;
    internal SpriteEntry SpriteShown => _spr;
    internal GameSprites SpritesModel => _sprites;
    internal Task TestSprite(int id) => OpenSprite(_sprites.All.First(s => s.Id == id));
    internal void TestFrame(int i) => _frame = _frames[i];
    internal void TestNumbers(int health, int damage) { _health.Value = health; _damage.SelectedIndex = damage; }
    internal uint[] FrameDrawn() => _frame.Draw(SheetNow);
    internal uint[] TestFrameDrawn(FramePicture f) => f.Draw(SheetNow);
    internal Task TestFrameUndo() => Undo();
    internal Task TestFrameRedo() => Redo();
}
