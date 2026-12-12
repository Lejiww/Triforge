using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Graphics sets tab: the game's 144 sprite graphics sets (the four sprite sheets an area or a room loads:
/// the sprites it can show), each slot's sheet chosen (and seen), which areas and rooms load the set; and a sprite placed
/// anywhere: what it needs (each slot's sheet its pictures take), the sets that have all of it, and the set given it.
/// An area's or a room's set itself is chosen in the map's Properties (Look: the sprites' graphics).
/// </summary>
public sealed partial class DatabaseWindow
{
    private SpriteSetsModel _sets;
    private readonly ListBox _setList = new() { FontSize = 13.5, Background = new SolidColorBrush(Color.Parse("#150d12")) };
    private readonly StackPanel _setCenter = new() { Spacing = 10 };
    private readonly StackPanel _setRight = new() { Spacing = 10 };
    private readonly List<int> _setRows = new();
    private readonly Dictionary<int, int[]> _setsBefore = new();
    private int _set = -1;
    private SpriteEntry _setSprite;
    private List<(int Slot, int Sheet)> _needs = new();

    private Control SetsPage(SpriteSetsModel sets)
    {
        _sets = sets;
        void Group(string name, int from, int to)
        {
            _setList.Items.Add(DatabaseWindow.Group($"{name} ({to - from})"));
            _setRows.Add(-1);
            for (int i = from; i < to; i++) { _setList.Items.Add(new ListBoxItem { Content = SetLine(i), Padding = new Thickness(10, 4) }); _setRows.Add(i); }
        }
        Group("Overworld", 0, 64);
        Group("Rooms", 64, SpriteSetsModel.Count);
        _setList.SelectionChanged += (_, _) => { if (_setList.SelectedIndex >= 0 && _setRows[_setList.SelectedIndex] is int s and >= 0) { _set = s; SetBuild(); } };
        var left = Island("Graphics sets", new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = _setList }, fill: true);
        left.Width = 260;
        var center = Island(null, new ScrollViewer { Content = _setCenter }, fill: true);
        var right = Island(null, new ScrollViewer { Content = _setRight }, fill: true);
        right.Width = 340;
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12, Margin = new Thickness(22, 0, 22, 0) };
        Grid.SetColumn(center, 1);
        Grid.SetColumn(right, 2);
        body.Children.Add(left);
        body.Children.Add(center);
        body.Children.Add(right);
        _setList.SelectedIndex = _setRows.IndexOf(0x0B) is int k and >= 0 ? k : 1;
        return body;
    }

    private string SetLine(int i) =>
        (_sets.Sets[i].SequenceEqual(_setsBefore.TryGetValue(i, out var b) ? b : _sets.Sets[i]) ? "" : "● ") + $"Set 0x{i:X2}" + (_sets.UsedBy[i].Count switch { 0 => "  (unused)", 1 => "  (1 place)", int n => $"  ({n} places)" });

    private void SetBuild()
    {
        _setCenter.Children.Clear();
        _setRight.Children.Clear();
        if (_set < 0) return;
        var s = _sets.Sets[_set];
        _setCenter.Children.Add(new TextBlock { Text = $"Graphics set 0x{_set:X2}" + (_set < 64 ? " · the overworld's" : " · the rooms'"), Classes = { "title" }, FontSize = 15 });
        _setCenter.Children.Add(new TextBlock { Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Text = "Its four sprite sheets: the sprites a place loading it can show. \"Keeps the one before\": the slot keeps the sheet the last place loaded." });
        var options = new List<(int, string)> { (0, "Keeps the one before") };
        options.AddRange(_sheets.Sprites.Where(x => x.Index > 0 && x.Bits == 3).Select(x => (x.Index, x.Name)));
        for (int k = 0; k < 4; k++)
        {
            int slot = k;
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("70,240,*"), ColumnSpacing = 10 };
            row.Children.Add(new TextBlock { Text = $"Slot {k + 1}", VerticalAlignment = VerticalAlignment.Center });
            var box = ChoiceBox(options, s[k], v => _ = SetSlot(slot, v));
            Grid.SetColumn(box, 1);
            row.Children.Add(box);
            if (s[k] > 0 && s[k] < _sheets.Sprites.Count)
            {
                var pic = new PixelCanvas { Zoom = 2, ShowGrid = false, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left };
                pic.Show(_sheets.Sprites[s[k]].Indexes, 128, _sheets.Sprites[s[k]].Height, Greys(8));
                Grid.SetColumn(pic, 2);
                row.Children.Add(pic);
            }
            _setCenter.Children.Add(row);
        }
        _setCenter.Children.Add(Act("As in the original game", () => _ = SetToOriginal(), "Its four sheets as the game data this one was made from has them (Undo takes it back)"));
        _setCenter.Children.Add(new TextBlock { Text = "Loaded by", Classes = { "title" }, FontSize = 14, Margin = new Thickness(0, 8, 0, 0) });
        _setCenter.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, FontSize = 13,
            Text = _sets.UsedBy[_set].Count == 0 ? "No place of the game loads it: free for an area or a room of yours (its Properties choose its set)." : string.Join(", ", _sets.UsedBy[_set]) + ".",
        });

        // a sprite in this set
        _setRight.Children.Add(new TextBlock { Text = "A sprite here", Classes = { "title" }, FontSize = 14.5 });
        _setRight.Children.Add(new TextBlock { Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Text = "A sprite shows right only where its sheets are loaded. Choose one: what it needs, and whether this set has it." });
        var sprites = _sprites.All.Where(x => x.Kind is Api.ActorKind.Enemy or Api.ActorKind.Boss or Api.ActorKind.Npc or Api.ActorKind.Prop or Api.ActorKind.Hazard or Api.ActorKind.Pickup).ToList();
        var pick = ChoiceBox(sprites.Select((x, i) => (i, $"{x.Name} (0x{x.Id:X2})")).ToList(), _setSprite == null ? -1 : sprites.IndexOf(_setSprite), v => _ = SetSprite(sprites[v]));
        _setRight.Children.Add(pick);
        if (_setSprite != null)
        {
            if (_needs.Count == 0)
                _setRight.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13, Text = "It takes nothing from the four slots: it shows anywhere." });
            else
            {
                bool all = true;
                foreach (var (slot, sheet) in _needs)
                {
                    bool has = s[slot] == sheet;
                    all &= has;
                    _setRight.Children.Add(new TextBlock { FontSize = 13, Text = $"{(has ? "✓" : "✗")}  slot {slot + 1}: sprite sheet 0x{sheet:X2}" + (has ? "" : $" (here: {(s[slot] == 0 ? "the one before" : $"0x{s[slot]:X2}")})") });
                }
                var good = Enumerable.Range(0, SpriteSetsModel.Count).Where(i => _needs.All(n => _sets.Sets[i][n.Slot] == n.Sheet)).ToList();
                _setRight.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 6, 0, 0), Text = good.Count == 0 ? "No set has all it needs." : "Sets with all it needs: " + string.Join(", ", good.Select(i => $"0x{i:X2}")) + "." });
                if (!all)
                {
                    _setRight.Children.Add(Act("Give this set what it needs", () => _ = GiveNeeds(), "Its slots set to the sheets the sprite takes"));
                    _setRight.Children.Add(new TextBlock { Classes = { "muted" }, FontSize = 12, TextWrapping = TextWrapping.Wrap, Text = "The other sprites of the places loading this set may need the slots changed: an unused set (a place's Properties choose it) leaves them as they are." });
                }
            }
        }
    }

    private static uint[] Greys(int n) => Enumerable.Range(0, n).Select(i => i == 0 ? 0u : 0xFF000000u | (uint)(255 * i / (n - 1)) * 0x010101u).ToArray();

    private async Task SetSlot(int slot, int sheet)
    {
        if (_sets.Sets[_set][slot] == sheet) return;
        if (!_setsBefore.ContainsKey(_set)) _setsBefore[_set] = _sets.Sets[_set].ToArray();
        var s = _sets.Sets[_set].ToArray();
        s[slot] = sheet;
        await _sets.Set(_set, s);
        SetMark();
        SetBuild();
    }

    /// <summary>The set chosen as in the original game (the game data this one was made from: its table, else the game's).</summary>
    internal async Task SetToOriginal()
    {
        if (_set < 0 || OriginalData == null) return;
        int[] s;
        try { s = Engine.OriginalData.SpriteSet(OriginalData, _set); }
        catch (Exception) { return; }
        if (s.SequenceEqual(_sets.Sets[_set])) return;
        if (!_setsBefore.ContainsKey(_set)) _setsBefore[_set] = _sets.Sets[_set].ToArray();
        await _sets.Set(_set, s);
        SetMark();
        SetBuild();
        Checkpoint();
    }

    private void SetMark()
    {
        int i = _setRows.IndexOf(_set);
        if (i >= 0 && _setList.Items[i] is ListBoxItem li) li.Content = SetLine(_set);
    }

    /// <summary>A sprite chosen: the slots its pictures take (blocks 4-7 of its pictures: the set's four sheets).</summary>
    public async Task SetSprite(SpriteEntry s)
    {
        _setSprite = s;
        var frames = await _sprites.Frames(s.Id);
        _needs = frames.SelectMany(f => f.Pieces.Select(p => (p.Char & 0x1ff) >> 6).Where(b => b >= 4 && b < 8 && f.BlockSheets.Length > b).Select(b => (b - 4, f.BlockSheets[b])))
            .Distinct().OrderBy(n => n.Item1).ToList();
        SetBuild();
    }

    /// <summary>This set given the sheets the sprite chosen needs.</summary>
    public async Task GiveNeeds()
    {
        if (_set < 0) return;
        if (!_setsBefore.ContainsKey(_set)) _setsBefore[_set] = _sets.Sets[_set].ToArray();
        var s = _sets.Sets[_set].ToArray();
        foreach (var (slot, sheet) in _needs) s[slot] = sheet;
        await _sets.Set(_set, s);
        SetMark();
        SetBuild();
    }

    // Cancel: the sets as they were
    private async Task PutSetsBack()
    {
        foreach (var (i, s) in _setsBefore) await _sets.Set(i, s);
    }

    // the self test's hands
    internal SpriteSetsModel SetsData => _sets;
    internal List<(int Slot, int Sheet)> Needs => _needs;
    internal void TestSet(int i) { _set = i; SetBuild(); }
    internal Task TestSetSlot(int slot, int sheet) => SetSlot(slot, sheet);
}
