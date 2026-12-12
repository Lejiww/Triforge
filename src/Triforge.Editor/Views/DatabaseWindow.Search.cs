using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's search over everything: the characters found shown as cards, and beside them whatever else bears the
/// words - a category, an item, a music, a sound, a dungeon, a place, a message (its words around them), in Advanced a
/// sheet or a palette - each a click away from its page.
/// </summary>
public sealed partial class DatabaseWindow
{
    private sealed record Hit(string Title, string Where, Action Go);

    private readonly List<Hit> _hits = new();

    private static bool Has(string s, string find) => s != null && s.Contains(find, StringComparison.OrdinalIgnoreCase);

    // everything but the characters bearing the words
    private void FindElsewhere(string find)
    {
        _hits.Clear();
        foreach (var c in kCategories)
            if (Has(c.Name, find) && (c.Section != "Advanced" || _advanced)) { var n = c.Name; _hits.Add(new(c.Name, "a page of the database", () => ShowCategory(n))); }
        for (int k = 0; k < kMagicItems.Length; k++)
            if (Has(kMagicItems[k].Name, find)) { int i = k; _hits.Add(new(kMagicItems[k].Name, "Items: its magic", () => { _ownItem = -1; _item = i; ShowItems(); })); }
        for (int c = 0; c < kWeaponClasses.Length; c++)
            if (Has(kWeaponClasses[c], find)) { int i = kMagicItems.Length + c; _hits.Add(new(kWeaponClasses[c], "Items: its damage", () => { _ownItem = -1; _item = i; ShowItems(); })); }
        foreach (int r in Enumerable.Range(0, People.ReceiptMessages.Length).Where(r => Has(People.ItemName(r), find)).Take(12))
            _hits.Add(new(People.ItemName(r), "Items Link gets", () => { _ownItem = -1; _item = kMagicItems.Length + kWeaponClasses.Length + 1; ShowItems(); }));
        for (int k = 0; k < _sprites.More.OwnItems.Count; k++)
            if (Has(_sprites.More.OwnItems[k].Name, find)) { int i = k; _hits.Add(new(_sprites.More.OwnItems[k].Name, "Items: your own", () => { _ownItem = i; ShowItems(); })); }
        foreach (var ts in _tilesets?.Invoke() ?? new())
            if (Has(ts.Name, find)) { var t = ts; _hits.Add(new(ts.Name, "Tilesets", () => { ShowCategory("Tilesets"); _tilesetAt = (_tilesets?.Invoke() ?? new()).IndexOf(t); ShowTilesets(); })); }
        foreach (var (id, name) in Tracks.Where(t => Has(t.Name, find)))
            _hits.Add(new(name, "Music", () => { _track = id; ShowMusic(); }));
        foreach (var (id, name) in Effects.Where(t => Has(t.Name, find)).Take(12))
            _hits.Add(new(name, "Sounds", () => { _effect = id; ShowSounds(); }));
        foreach (var d in kDungeons.Where(d => Has(d.Name, find)))
            _hits.Add(new(d.Name, "Dungeons", () => { _dungeon = d.Id; ShowDungeons(); }));
        var areas = PlaceAreas();
        for (int k = 0; k < areas.Count; k++)
            if (Has(MapCatalog.AreaName(areas[k]), find)) { int i = k; _hits.Add(new(MapCatalog.AreaName(areas[k]), "Places", () => { _place = i; ShowPlaces(); })); }
        if (_texts != null)
        {
            int n = 0;
            for (int m = 0; m < _texts.Count; m++)
            {
                // the words as the player reads them: the game's codes ([Scroll], [2], [Name]...) as spaces, the hero's name as Link
                string t = System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(_texts.Get(m).Replace("[Name]", "Link"), @"\[[^\]]*\]", " "), @"\s+", " ").Trim();
                int at = t.IndexOf(find, StringComparison.OrdinalIgnoreCase);
                if (at < 0) continue;
                if (++n > 30) continue;
                int from = Math.Max(0, at - 24), to = Math.Min(t.Length, at + find.Length + 32);
                string words = (from > 0 ? "…" : "") + t[from..to] + (to < t.Length ? "…" : "");
                int msg = m;
                _hits.Add(new("“" + words + "”", (_advanced ? $"Texts · message 0x{m:X3}" : "Texts") + (People.SayersOf(m).FirstOrDefault() is int who and > 0 && People.Names.TryGetValue(who, out var nm) ? " · " + nm : ""), () => ShowCategory("Texts", msg)));
            }
            if (n > 30) _hits.Add(new($"{n - 30} more messages", "Texts: its own search", () => ShowCategory("Texts")));
        }
        if (_advanced)
        {
            foreach (var s in _sheets.Sprites.Concat(_sheets.Scenery).Where(s => Has(s.Name, find)).Take(12))
                _hits.Add(new(s.Name, "Sheets", () => { ShowCategory("Sheets"); Open(s); }));
            foreach (var p in _sheets.Palettes.Where(p => Has(p.Name, find)).Take(12))
                _hits.Add(new(p.Name, "Colours", () => { ShowCategory("Colours"); if (_palList != null) _palList.SelectedIndex = _sheets.Palettes.IndexOf(p); }));
        }
    }

    // the hits as rows over the cards
    private Control HitsPanel()
    {
        var panel = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 10, 12) };
        if (_hits.Count == 0) return panel;
        panel.Children.Add(new TextBlock { Text = "Elsewhere", Classes = { "title" }, FontSize = 15, Margin = new Thickness(2, 0, 0, 4) });
        foreach (var h in _hits)
        {
            var row = new Border
            {
                CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6), Background = Ui.Island, Cursor = new Cursor(StandardCursorType.Hand),
                Child = new StackPanel
                {
                    Spacing = 1,
                    Children =
                    {
                        new TextBlock { Text = h.Title, FontSize = 13, TextWrapping = TextWrapping.Wrap },
                        new TextBlock { Text = h.Where, FontSize = 11.5, Foreground = Ui.Muted },
                    },
                },
            };
            row.PointerEntered += (_, _) => row.Background = Ui.Sel;
            row.PointerExited += (_, _) => row.Background = Ui.Island;
            row.PointerPressed += (_, e) => { e.Handled = true; Go(h); };
            panel.Children.Add(row);
        }
        if (_cards.Children.Count > 0) panel.Children.Add(new TextBlock { Text = "Characters", Classes = { "title" }, FontSize = 15, Margin = new Thickness(2, 10, 0, 0) });
        return panel;
    }

    private void Go(Hit h)
    {
        h.Go();
        // the rail's category of the page shown lit, as a click on it would
        string cat = _tab switch { "Graphics" => "Sheets", "Palettes" => "Colours", "Menus" => "Menus & title", _ => _tab };
        if (!_railItems.ContainsKey(cat)) return;
        _cat = cat;
        foreach (var (k, b) in _railItems)
        {
            b.Background = k == cat ? Ui.Gold : Brushes.Transparent;
            if (b.Child is StackPanel sp && sp.Children.LastOrDefault() is TextBlock t) { t.Foreground = k == cat ? Ui.GoldInk : Ui.Cream; t.FontWeight = k == cat ? FontWeight.ExtraBold : FontWeight.Normal; }
        }
    }

    // ---- the self test's hands
    internal IReadOnlyList<(string Title, string Where)> TestHits => _hits.Select(h => (h.Title, h.Where)).ToList();
    internal void TestGo(int i) => Go(_hits[i]);
    internal string TabShown => _tab;
}
