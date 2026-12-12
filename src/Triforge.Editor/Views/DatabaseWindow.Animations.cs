using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Animations tab: a sprite (or an effect: Link's items' shots, explosions...) given a look of its own in
/// free colours: its pictures (drawn with a very simple pixel editor, or brought in from PNG files), its animations (its
/// pictures in turn, each its time), and which animation each of the game's pictures is shown as (the sprite walking
/// down: five pictures instead of the game's two). Made first from the game's own pictures, so that nothing changes
/// until a picture or an animation does. Kept in the game data's database (zelda3_database.json and its pictures).
/// </summary>
public sealed partial class DatabaseWindow
{
    private readonly ListBox _anList = new() { FontSize = 13.5, Background = new SolidColorBrush(Color.Parse("#150d12")) };
    private readonly List<object> _anRows = new();
    private readonly StackPanel _anCenter = new() { Spacing = 10 };
    private readonly StackPanel _anRight = new() { Spacing = 10 };
    private readonly PixelCanvas _anEdit = new() { Zoom = 14 };
    private readonly PixelCanvas _anPreview = new() { Zoom = 4, ShowGrid = false };
    private readonly DispatcherTimer _anTimer = new() { Interval = TimeSpan.FromMilliseconds(1000.0 / 60) };
    private readonly Dictionary<object, LookModel> _looksBefore = new();
    private object _anOwner;
    private List<FramePicture> _anGame = new();
    private int _anPicture, _anAnim, _anStep, _anTick;
    private uint _anColour = 0xFF000000u;
    private enum Brush { Pencil, Eraser, Fill, Pick }
    private Brush _anTool = Brush.Pencil;
    private bool _anStroke;

    /// <summary>The self test's hands: picture files in place of the file pickers.</summary>
    internal string TestLookImportPath, TestLookExportPath;

    private Control AnimationsPage()
    {
        // the sprites by kind (as the Sprites tab), then the effects
        foreach (var (name, kinds) in kSpriteGroups)
        {
            var these = _sprites.All.Where(s => kinds.Contains(s.Kind)).ToList();
            if (these.Count == 0) continue;
            _anList.Items.Add(Group($"{name} ({these.Count})"));
            _anRows.Add(null);
            foreach (var s in these) { _anList.Items.Add(new ListBoxItem { Content = AnLine(s), Padding = new Thickness(10, 4) }); _anRows.Add(s); }
        }
        _anList.Items.Add(Group($"Effects ({_sprites.Effects.Count})"));
        _anRows.Add(null);
        foreach (var e in _sprites.Effects) { _anList.Items.Add(new ListBoxItem { Content = AnLine(e), Padding = new Thickness(10, 4) }); _anRows.Add(e); }
        _anList.SelectionChanged += (_, _) => { if (_anList.SelectedIndex >= 0 && _anRows[_anList.SelectedIndex] is { } o) _ = OpenLook(o); };
        var left = Island("Sprites and effects", new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = _anList }, fill: true);
        left.Width = 260;

        _anEdit.PixelPressed += (p, right) => AnPress(p, right);
        _anEdit.PixelDragged += p => { if (_anStroke && _anTool is Brush.Pencil or Brush.Eraser) AnPlot(p.X, p.Y); };
        _anEdit.PixelReleased += () => { _anStroke = false; AnDraw(); };
        _anTimer.Tick += (_, _) => AnTick();

        _anCenterHost = new ScrollViewer { Content = _anCenter };
        _anRightHost = new ScrollViewer { Content = _anRight };
        var center = Island(null, _anCenterHost, fill: true);
        var right = Island(null, _anRightHost, fill: true);
        right.Width = 330;
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12, Margin = new Thickness(22, 0, 22, 0) };
        Grid.SetColumn(center, 1);
        Grid.SetColumn(right, 2);
        body.Children.Add(left);
        body.Children.Add(center);
        body.Children.Add(right);
        int octo = _anRows.FindIndex(o => o is SpriteEntry { Id: 0x08 });
        _anList.SelectedIndex = octo >= 0 ? octo : 1;
        return body;
    }

    private static string AnLine(object o) => o switch
    {
        SpriteEntry s => (s.Look != null ? "● " : "") + $"{s.Name}  (0x{s.Id:X2})",
        EffectEntry e => (e.Look != null ? "● " : "") + $"{e.Name}  (0x{e.Id:X2})",
        _ => "",
    };

    private LookModel Look { get => _anOwner switch { SpriteEntry s => s.Look, EffectEntry e => e.Look, _ => null }; set { if (_anOwner is SpriteEntry s) s.Look = value; else if (_anOwner is EffectEntry e) e.Look = value; } }

    private string OwnerName => _anOwner switch { SpriteEntry s => s.Name, EffectEntry e => e.Name, _ => "" };

    /// <summary>A sprite or an effect opened: its look (or how to make one), its animations, the game's pictures.</summary>
    public async Task OpenLook(object owner)
    {
        _anOwner = owner;
        _anGame = owner is SpriteEntry s ? await _sprites.Frames(s.Id) : new List<FramePicture>();
        if (_anOwner != owner) return;
        _anPicture = 0; _anAnim = 0; _anStep = 0;
        AnBuild();
    }

    private void LookBefore() { if (_anOwner != null && !_looksBefore.ContainsKey(_anOwner)) _looksBefore[_anOwner] = Look?.Clone(); }

    private void AnRemember() => LookBefore();

    private void AnMark()
    {
        int i = _anRows.IndexOf(_anOwner);
        if (i >= 0 && _anList.Items[i] is ListBoxItem li) li.Content = AnLine(_anOwner);
        // (a change of the look: a step of Undo once it is done; the studio's strokes: one step at its Done)
        Avalonia.Threading.Dispatcher.UIThread.Post(Checkpoint, Avalonia.Threading.DispatcherPriority.Background);
    }

    /// <summary>A look of its own made from the game's pictures (each its own animation, shown for it): nothing changes yet.</summary>
    public void MakeLook()
    {
        AnRemember();
        var m = new LookModel();
        if (_anGame.Count > 0)
        {
            int l = _anGame.Max(f => f.OriginX), t = _anGame.Max(f => f.OriginY);
            int r = _anGame.Max(f => f.Width - f.OriginX), b = _anGame.Max(f => f.Height - f.OriginY);
            m.FrameWidth = Math.Max(1, l + r); m.FrameHeight = Math.Max(1, t + b); m.OriginX = l; m.OriginY = t;
            foreach (var f in _anGame)
            {
                var pic = new uint[m.FrameWidth * m.FrameHeight];
                var px = f.Draw(SheetNow);
                for (int y = 0; y < f.Height; y++)
                    for (int x = 0; x < f.Width; x++)
                        pic[(t - f.OriginY + y) * m.FrameWidth + l - f.OriginX + x] = px[y * f.Width + x];
                m.Pictures.Add(pic);
                string name = f.Label;
                for (int n = 2; m.Animations.Any(x => x.Name == name); n++) name = f.Label + $" ({n})";   // each name its own
                m.Animations.Add(new AnimationModel { Name = name, Frames = { m.Pictures.Count - 1 }, Times = { 8 } });
                m.Shows[$"{f.Graphics}:{f.Direction}"] = name;
            }
        }
        else
        {
            m.Pictures.Add(new uint[16 * 16]);
            m.Animations.Add(new AnimationModel { Name = "Its animation", Frames = { 0 }, Times = { 8 } });
            m.Otherwise = "Its animation";
        }
        Look = m;
        _anPicture = 0; _anAnim = 0;
        AnMark();
        AnBuild();
    }

    // ---------------------------------------------------------------- the tab's parts, made again on a change

    private void AnBuild()
    {
        if (_anEdit.Parent is Border be) be.Child = null;   // (the editor and the preview go into new boxes)
        if (_anPreview.Parent is Border bp) bp.Child = null;
        _anCenter.Children.Clear();
        _anRight.Children.Clear();
        var look = Look;
        _anCenter.Children.Add(new TextBlock { Text = OwnerName + (look == null ? " · the game's look" : " · its own look"), Classes = { "title" }, FontSize = 15 });
        if (look == null)
        {
            _anTimer.Stop();
            _anCenter.Children.Add(new TextBlock
            {
                Classes = { "muted" }, FontSize = 13, TextWrapping = TextWrapping.Wrap,
                Text = _anOwner is SpriteEntry
                    ? $"Drawn as the game draws it ({_anGame.Count} pictures). Its own look starts as a copy of the game's pictures, each one an animation shown for it: then draw, add pictures, make animations of as many pictures as you like, in any colours."
                    : "Drawn as the game draws it. Its own look: pictures in any colours, an animation shown in place of the game's.",
            });
            _anCenter.Children.Add(Act("Make its own look", MakeLook, "Pictures and animations of its own, kept in this game data"));
            if (_anGame.Count > 0)
            {
                var g = new WrapPanel();
                foreach (var f in _anGame) g.Children.Add(Thumb(f.Draw(SheetNow), f.Width, f.Height, f.Label, false, null));
                _anCenter.Children.Add(g);
            }
            return;
        }
        _anPicture = Math.Clamp(_anPicture, 0, Math.Max(0, look.Pictures.Count - 1));
        _anAnim = Math.Clamp(_anAnim, 0, Math.Max(0, look.Animations.Count - 1));

        // size and place
        var size = new WrapPanel();
        size.Children.Add(Label("Picture size"));
        size.Children.Add(Num(look.FrameWidth, 1, 128, v => Resize(v, look.FrameHeight)));
        size.Children.Add(Label("x"));
        size.Children.Add(Num(look.FrameHeight, 1, 128, v => Resize(look.FrameWidth, v)));
        size.Children.Add(Label("   Sprite's place in it"));
        size.Children.Add(Num(look.OriginX, -64, 128, v => { AnRemember(); look.OriginX = v; AnMark(); }));
        size.Children.Add(Num(look.OriginY, -64, 128, v => { AnRemember(); look.OriginY = v; AnMark(); }));
        _anCenter.Children.Add(size);

        // the pictures
        _anCenter.Children.Add(new TextBlock { Text = $"Its pictures ({look.Pictures.Count})", Classes = { "title" }, FontSize = 14 });
        var strip = new WrapPanel();
        for (int i = 0; i < look.Pictures.Count; i++)
        {
            int k = i;
            strip.Children.Add(Thumb(look.Pictures[i], look.FrameWidth, look.FrameHeight, $"{i}", i == _anPicture, () => { _anPicture = k; AnBuild(); }));
        }
        _anCenter.Children.Add(strip);
        var pics = new WrapPanel();
        pics.Children.Add(Act("New", () => { AnRemember(); look.Pictures.Add(new uint[look.FrameWidth * look.FrameHeight]); _anPicture = look.Pictures.Count - 1; AnMark(); AnBuild(); }, "An empty picture"));
        pics.Children.Add(Act("Copy", () => { if (look.Pictures.Count == 0) return; AnRemember(); look.Pictures.Add(look.Pictures[_anPicture].ToArray()); _anPicture = look.Pictures.Count - 1; AnMark(); AnBuild(); }, "A copy of the picture chosen, at the end"));
        pics.Children.Add(Act("Delete", () => DeletePicture(), "The picture chosen (taken out of the animations too)"));
        pics.Children.Add(Act("Import pictures...", () => _ = ImportLookPictures(), "A PNG of pictures of this size side by side (or one): added at the end"));
        pics.Children.Add(Act("Save as picture...", () => _ = ExportLook(), "Every picture side by side, as a PNG"));
        _anCenter.Children.Add(pics);

        // drawn in the Pixel Studio
        _anCenter.Children.Add(StudioButton("Paint it in the Pixel Studio", () => OpenStudio(new LookDoc(this), _anPicture)));
        _anCenter.Children.Add(Act("Back to the game's look", async () =>
        {
            if (!await Confirm("Back to the game's look", $"{OwnerName}'s own look - its {look.Pictures.Count} pictures and {look.Animations.Count} animations - taken away: the game draws it as before. (Undo brings it back.)", "Take it away")) return;
            AnRemember(); Look = null; AnMark(); AnBuild(); Checkpoint();
        }, "Its own look taken away: the game draws it as before"));
        AnDraw();

        // the animations
        _anRight.Children.Add(new TextBlock { Text = "Animations", Classes = { "title" }, FontSize = 14.5 });
        var list = new ListBox { FontSize = 13, MaxHeight = 170, Background = new SolidColorBrush(Color.Parse("#150d12")) };
        foreach (var a in look.Animations) list.Items.Add(new ListBoxItem { Content = $"{a.Name}  ({a.Frames.Count})", Padding = new Thickness(8, 3) });
        list.SelectedIndex = look.Animations.Count == 0 ? -1 : _anAnim;
        list.SelectionChanged += (_, _) => { if (list.SelectedIndex >= 0 && list.SelectedIndex != _anAnim) { _anAnim = list.SelectedIndex; _anStep = 0; AnBuild(); } };
        _anRight.Children.Add(list);
        _anRight.Children.Add(EventWindow.Buttons(
            Act("New", () => { AnRemember(); string n = "Animation " + (look.Animations.Count + 1); look.Animations.Add(new AnimationModel { Name = n, Frames = { _anPicture }, Times = { 8 } }); _anAnim = look.Animations.Count - 1; AnMark(); AnBuild(); }, "A new animation (the picture chosen first)"),
            Act("Delete", () => DeleteAnimation(), "The animation chosen (the game's pictures shown as it: the game's again)")));
        if (look.Animations.Count > 0)
        {
            var a = look.Animations[_anAnim];
            var name = new TextBox { Text = a.Name, FontSize = 13 };
            name.LostFocus += (_, _) => RenameAnimation(a, name.Text ?? "");
            _anRight.Children.Add(RowOf("Name", name));
            var steps = new ListBox { FontSize = 13, MaxHeight = 160, Background = new SolidColorBrush(Color.Parse("#150d12")) };
            for (int i = 0; i < a.Frames.Count; i++) steps.Items.Add(new ListBoxItem { Content = $"{i + 1}.  picture {a.Frames[i]}  ·  {a.Times[i]}/60 s", Padding = new Thickness(8, 3) });
            steps.SelectedIndex = Math.Min(_anStep, a.Frames.Count - 1);
            steps.SelectionChanged += (_, _) => { if (steps.SelectedIndex >= 0 && steps.SelectedIndex != _anStep) { _anStep = steps.SelectedIndex; AnBuild(); } };
            _anRight.Children.Add(steps);
            _anRight.Children.Add(EventWindow.Buttons(
                Act("Add the picture chosen", () => { AnRemember(); a.Frames.Add(_anPicture); a.Times.Add(a.Times.Count > 0 ? a.Times[^1] : 8); _anStep = a.Frames.Count - 1; AnMark(); AnBuild(); }, "Picture " + _anPicture + " at the end"),
                Act("Remove", () => { if (a.Frames.Count <= 1) return; AnRemember(); a.Frames.RemoveAt(_anStep); a.Times.RemoveAt(_anStep); _anStep = Math.Max(0, _anStep - 1); AnMark(); AnBuild(); }, "The step chosen")));
            if (a.Frames.Count > 0)
                _anRight.Children.Add(RowOf("Its time (60ths)", Num(a.Times[Math.Min(_anStep, a.Times.Count - 1)], 1, 255, v => { AnRemember(); a.Times[Math.Min(_anStep, a.Times.Count - 1)] = v; AnMark(); })));
            _anRight.Children.Add(new Border { Background = new SolidColorBrush(Color.Parse("#150d12")), CornerRadius = new CornerRadius(0), Padding = new Thickness(10), HorizontalAlignment = HorizontalAlignment.Left, Child = _anPreview });
            _anTick = 0;
            _anTimer.Start();
        }

        // which animation each of the game's pictures is shown as
        var options = new List<(int, string)> { (-1, "The game's own picture") };
        options.AddRange(look.Animations.Select((x, i) => (i, x.Name)));
        int Index(string n) => look.Animations.FindIndex(x => x.Name == n);
        _anRight.Children.Add(new TextBlock { Text = _anOwner is SpriteEntry ? "Shown when the game shows" : "Shown", Classes = { "title" }, FontSize = 14.5, Margin = new Thickness(0, 8, 0, 0) });
        foreach (var f in _anGame)
        {
            string key = $"{f.Graphics}:{f.Direction}";
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 8 };
            var thumb = new PixelCanvas { Zoom = Math.Max(1, 32 / Math.Max(f.Width, f.Height)), ShowGrid = false, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center };
            thumb.ShowColours(f.Draw(SheetNow), f.Width, f.Height);
            ToolTip.SetTip(thumb, f.Label);
            row.Children.Add(thumb);
            var box = ChoiceBox(options, look.Shows.TryGetValue(key, out var n) ? Index(n) : -1, v => { AnRemember(); if (v < 0) look.Shows.Remove(key); else look.Shows[key] = look.Animations[v].Name; AnMark(); });
            Grid.SetColumn(box, 1);
            row.Children.Add(box);
            _anRight.Children.Add(row);
        }
        _anRight.Children.Add(RowOf(_anOwner is SpriteEntry ? "Any other picture" : "Always", ChoiceBox(options, Index(look.Otherwise), v => { AnRemember(); look.Otherwise = v < 0 ? "" : look.Animations[v].Name; AnMark(); })));
    }

    private ComboBox ChoiceBox(List<(int Value, string Name)> options, int now, Action<int> set)
    {
        var box = new ComboBox { ItemsSource = options.Select(o => o.Name).ToList(), SelectedIndex = Math.Max(0, options.FindIndex(o => o.Value == now)), FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Stretch };
        box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) set(options[box.SelectedIndex].Value); };
        return box;
    }

    private static TextBlock Label(string t) => new() { Text = t, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 6) };

    private static NumericUpDown Num(int now, int min, int max, Action<int> set)
    {
        var n = new NumericUpDown { Minimum = min, Maximum = max, Value = now, FormatString = "0", Width = 112, FontSize = 13, Margin = new Thickness(0, 0, 6, 6) };
        n.ValueChanged += (_, e) => { if (e.NewValue is decimal v && (int)v != now) { now = (int)v; set(now); } };
        return n;
    }

    private Control Thumb(uint[] px, int w, int h, string label, bool chosen, Action click)
    {
        var c = new PixelCanvas { Zoom = Math.Max(2, 64 / Math.Max(w, h)), ShowGrid = false, IsHitTestVisible = false };
        c.ShowColours(px, w, h);
        var box = new Border
        {
            Padding = new Thickness(6), Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(0), Background = new SolidColorBrush(Color.Parse("#150d12")),
            BorderThickness = new Thickness(2), BorderBrush = new SolidColorBrush(chosen ? Color.Parse("#f2c17d") : Avalonia.Media.Colors.Transparent),
            Child = new StackPanel { Spacing = 2, Children = { c, new TextBlock { Text = label, FontSize = 10.5, Classes = { "muted" }, HorizontalAlignment = HorizontalAlignment.Center } } },
        };
        if (click != null) box.PointerPressed += (_, _) => click();
        return box;
    }

    private static string Hex(uint c) => $"#{c & 0xFF:X2}{(c >> 8) & 0xFF:X2}{(c >> 16) & 0xFF:X2}";

    private static uint? ParseHex(string t)
    {
        t = (t ?? "").Trim().TrimStart('#');
        if (t.Length != 6 || !int.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out int v)) return null;
        return 0xFF000000u | (uint)(v & 0xFF) << 16 | (uint)(v & 0xFF00) | (uint)(v >> 16 & 0xFF);
    }

    // ---------------------------------------------------------------- drawing

    private void AnDraw()
    {
        var look = Look;
        if (look == null || look.Pictures.Count == 0) { _anEdit.ShowColours(new uint[1], 1, 1); return; }
        _anEdit.Zoom = Math.Max(4, 320 / Math.Max(look.FrameWidth, look.FrameHeight));
        _anEdit.Frame = new PixelRect(look.OriginX, look.OriginY, 1, 1);
        _anEdit.ShowColours(look.Pictures[_anPicture], look.FrameWidth, look.FrameHeight);
    }

    private void AnPress(PixelPoint p, bool right)
    {
        var look = Look;
        if (look == null || look.Pictures.Count == 0) return;
        var pic = look.Pictures[_anPicture];
        if (right || _anTool == Brush.Pick) { uint c = pic[p.Y * look.FrameWidth + p.X]; if ((c >> 24) >= 0x80) { _anColour = c | 0xFF000000u; AnBuild(); } return; }
        AnRemember();
        if (_anTool == Brush.Fill) { AnFill(p.X, p.Y); AnMark(); AnBuild(); return; }
        _anStroke = true;
        AnPlot(p.X, p.Y);
        AnMark();
    }

    private void AnPlot(int x, int y)
    {
        var look = Look;
        if (look == null || x < 0 || y < 0 || x >= look.FrameWidth || y >= look.FrameHeight) return;
        look.Pictures[_anPicture][y * look.FrameWidth + x] = _anTool == Brush.Eraser ? 0u : _anColour;
        AnDraw();
    }

    private void AnFill(int x, int y)
    {
        var look = Look;
        var pic = look.Pictures[_anPicture];
        int w = look.FrameWidth, h = look.FrameHeight;
        uint from = pic[y * w + x], to = _anColour;
        if (from == to) return;
        var todo = new Stack<(int, int)>();
        todo.Push((x, y));
        while (todo.Count > 0)
        {
            var (cx, cy) = todo.Pop();
            if (cx < 0 || cy < 0 || cx >= w || cy >= h || pic[cy * w + cx] != from) continue;
            pic[cy * w + cx] = to;
            todo.Push((cx + 1, cy)); todo.Push((cx - 1, cy)); todo.Push((cx, cy + 1)); todo.Push((cx, cy - 1));
        }
    }


    // every picture brought to a new size (cut or widened at the right and bottom)
    private void Resize(int w, int h)
    {
        var look = Look;
        if (look == null || (w == look.FrameWidth && h == look.FrameHeight)) return;
        AnRemember();
        for (int i = 0; i < look.Pictures.Count; i++)
        {
            var src = look.Pictures[i];
            var dst = new uint[w * h];
            for (int y = 0; y < Math.Min(h, look.FrameHeight); y++)
                for (int x = 0; x < Math.Min(w, look.FrameWidth); x++)
                    dst[y * w + x] = src[y * look.FrameWidth + x];
            look.Pictures[i] = dst;
        }
        look.FrameWidth = w; look.FrameHeight = h;
        AnMark();
        AnBuild();
    }

    private void DeletePicture()
    {
        var look = Look;
        if (look == null || look.Pictures.Count <= 1) return;
        AnRemember();
        int gone = _anPicture;
        look.Pictures.RemoveAt(gone);
        foreach (var a in look.Animations)
            for (int i = a.Frames.Count - 1; i >= 0; i--)
            {
                if (a.Frames[i] == gone) { a.Frames.RemoveAt(i); a.Times.RemoveAt(i); }
                else if (a.Frames[i] > gone) a.Frames[i]--;
            }
        foreach (var a in look.Animations.Where(a => a.Frames.Count == 0)) { a.Frames.Add(0); a.Times.Add(8); }
        _anPicture = Math.Max(0, gone - 1);
        AnMark();
        AnBuild();
    }

    private void DeleteAnimation()
    {
        var look = Look;
        if (look == null || look.Animations.Count == 0) return;
        AnRemember();
        string name = look.Animations[_anAnim].Name;
        look.Animations.RemoveAt(_anAnim);
        foreach (var k in look.Shows.Where(kv => kv.Value == name).Select(kv => kv.Key).ToList()) look.Shows.Remove(k);
        if (look.Otherwise == name) look.Otherwise = "";
        _anAnim = Math.Max(0, _anAnim - 1);
        AnMark();
        AnBuild();
    }

    private void RenameAnimation(AnimationModel a, string name)
    {
        var look = Look;
        name = name.Trim();
        if (look == null || name.Length == 0 || name == a.Name || look.Animations.Any(x => x != a && x.Name == name)) return;
        AnRemember();
        foreach (var k in look.Shows.Where(kv => kv.Value == a.Name).Select(kv => kv.Key).ToList()) look.Shows[k] = name;
        if (look.Otherwise == a.Name) look.Otherwise = name;
        a.Name = name;
        AnMark();
        AnBuild();
    }

    private void AnTick()
    {
        var look = Look;
        if (look == null || look.Animations.Count == 0 || _tab != "Animations") return;
        var a = look.Animations[Math.Min(_anAnim, look.Animations.Count - 1)];
        if (a.Frames.Count == 0) return;
        int total = a.Times.Sum(t => Math.Max(1, t)), t = _anTick++ % Math.Max(1, total), n = 0;
        while (n < a.Times.Count - 1 && t >= Math.Max(1, a.Times[n])) { t -= Math.Max(1, a.Times[n]); n++; }
        int pic = a.Frames[n];
        if (pic >= 0 && pic < look.Pictures.Count) _anPreview.ShowColours(look.Pictures[pic], look.FrameWidth, look.FrameHeight);
    }

    // ---------------------------------------------------------------- pictures

    /// <summary>A PNG of pictures of the look's size side by side (or one): added at the end.</summary>
    public async Task<string> ImportLookPictures()
    {
        var look = Look;
        if (look == null) return null;
        string path = TestLookImportPath;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Pictures for " + OwnerName, AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            if (files.Count == 0) return null;
            path = files[0].TryGetLocalPath();
        }
        if (path == null) return null;
        uint[] px; int w, h;
        try { (px, w, h) = Png.Read(path); }
        catch (Exception e) { return e.Message; }
        if (h != look.FrameHeight || w % look.FrameWidth != 0) return $"The picture is {w} x {h}: it must be {look.FrameHeight} high and a whole number of pictures of {look.FrameWidth} wide.";
        AnRemember();
        for (int i = 0; i < w / look.FrameWidth; i++)
        {
            var pic = new uint[look.FrameWidth * look.FrameHeight];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < look.FrameWidth; x++)
                {
                    uint c = px[y * w + i * look.FrameWidth + x];
                    pic[y * look.FrameWidth + x] = (c >> 24) < 0x80 ? 0u : c | 0xFF000000u;
                }
            look.Pictures.Add(pic);
        }
        _anPicture = look.Pictures.Count - 1;
        AnMark();
        AnBuild();
        return $"Brought in: {w / look.FrameWidth} pictures.";
    }

    /// <summary>Every picture of the look side by side, as a PNG.</summary>
    public async Task<string> ExportLook()
    {
        var look = Look;
        if (look == null) return null;
        string path = TestLookExportPath;
        if (path == null)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Save the pictures of " + OwnerName, SuggestedFileName = OwnerName.Replace(' ', '_') + ".png", DefaultExtension = "png", FileTypeChoices = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            path = file?.TryGetLocalPath();
        }
        if (path == null) return null;
        Png.Write(path, look.Strip(), look.FrameWidth * Math.Max(1, look.Pictures.Count), look.FrameHeight);
        return "Saved as " + Path.GetFileName(path) + ".";
    }

    // Cancel: the looks changed in the window as they were
    private void PutLooksBack()
    {
        foreach (var (o, l) in _looksBefore) { if (o is SpriteEntry s) s.Look = l; else if (o is EffectEntry e) e.Look = l; }
        _anTimer.Stop();
    }

    // the self test's hands
    internal Task TestLookOf(object owner) => OpenLook(owner);
    internal LookModel LookShown => Look;
    internal GameSprites SpritesData => _sprites;
    internal List<FramePicture> LookGame => _anGame;
    internal PixelCanvas LookCanvas => _anEdit;
    internal void TestLookColour(uint c) => _anColour = c;
    internal void TestLookTool(int t) { _anTool = (Brush)t; }
    internal void TestLookPicture(int i) { _anPicture = i; AnBuild(); }
    internal void TestAddStep() { var a = Look.Animations[_anAnim]; AnRemember(); a.Frames.Add(_anPicture); a.Times.Add(6); AnMark(); AnBuild(); }
    internal void TestAnimation(int i) { _anAnim = i; AnBuild(); }
    internal Task TestLookUndo() => Undo();
}
