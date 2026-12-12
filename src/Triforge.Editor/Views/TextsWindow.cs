using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The game's texts (RPG Maker's "Show Text", for the game's own messages): every message in a list (searched by
/// words or number), the one chosen written as the game's texts are ([commands] for the lines, the waits, the
/// player's name, the answers, the colours...), buttons that put a command in, what uses it (an area's signs, a
/// room's telepathic tile), and its pages in the game's text box with the game's letters. OK keeps the changes
/// (written on Save), Cancel none.
/// </summary>
public sealed class TextsWindow : Window
{
    private readonly GameTexts _texts;
    private readonly Func<int, string> _usedBy;
    private readonly Dictionary<int, string> _before;
    private readonly ListBox _list = new() { FontSize = 13 };
    private readonly TextBox _search = new() { Watermark = "Search words or a number", FontSize = 13 };
    private readonly TextBox _edit = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontSize = 14, MinHeight = 150, FontFamily = new FontFamily("Consolas, Menlo, monospace") };
    private readonly TextBlock _title = new() { Classes = { "title" }, FontSize = 17 };
    private readonly TextBlock _used = new() { Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _error = new() { Foreground = new SolidColorBrush(Color.Parse("#ff8a6a")), TextWrapping = TextWrapping.Wrap, FontSize = 12.5 };
    private readonly StackPanel _preview = new() { Spacing = 8 };
    private readonly Button _remove = new() { Content = "Remove", Classes = { "pill" } };
    private List<int> _shown = new();
    private int _current = -1;
    private bool _filling;

    public bool Ok { get; private set; }

    /// <summary>Its list and editor, to be shown elsewhere (the database's Texts).</summary>
    internal Control Body { get; private set; }

    public TextsWindow(GameTexts texts, int message, Func<int, string> usedBy)
    {
        _texts = texts;
        _usedBy = usedBy;
        _before = texts.Snapshot();
        Title = "Game texts";
        Width = 1080;
        Height = 760;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        _search.TextChanged += (_, _) => Fill();
        _list.SelectionChanged += (_, _) => { if (!_filling && _list.SelectedIndex >= 0) Show(_shown[_list.SelectedIndex]); };
        // a text typed: checked by the game once the typing pauses (the window never waits for it), kept or refused
        _edit.TextChanged += (_, _) =>
        {
            if (_filling || _current < 0) return;
            _ = Typed(_current, _edit.Text ?? "");
            Preview();
        };

        var left = new DockPanel { Width = 330, Margin = new Thickness(18, 0, 8, 0) };
        DockPanel.SetDock(_search, Dock.Top);
        _search.Margin = new Thickness(0, 0, 0, 8);
        left.Children.Add(_search);
        // a new message (after the game's: the signs, the telepathic tiles and the events can show it), the last new one taken away
        var add = new Button { Content = "+ New message", Classes = { "pill" } };
        ToolTip.SetTip(add, "A message of one's own, after the game's (signs, telepathic tiles and events can show it)");
        add.Click += (_, _) => { Flush(); int n = _texts.Add(); _search.Text = ""; Fill(); Show(n); };
        _remove.Click += (_, _) => { if (_current >= 0 && _texts.Removable(_current)) { _texts.RemoveLast(); Fill(); Show(Math.Max(0, _texts.Count - 1)); } };
        ToolTip.SetTip(_remove, "Takes this new message away (the last one made)");
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0), Children = { add, _remove } };
        DockPanel.SetDock(tools, Dock.Bottom);
        left.Children.Add(tools);
        left.Children.Add(new Border { Classes = { "well" }, Child = _list });

        var cmds = TextBoxPreview.Buttons(Insert, false);
        var right = new StackPanel { Spacing = 8, Margin = new Thickness(8, 0, 18, 0) };
        right.Children.Add(_title);
        right.Children.Add(_used);
        right.Children.Add(_edit);
        right.Children.Add(_error);
        right.Children.Add(EventWindow.Head("Put in"));
        right.Children.Add(cmds);
        right.Children.Add(EventWindow.Head("In the game's text box"));
        right.Children.Add(_preview);
        right.Children.Add(EventWindow.Note("Lines: [2], [3], then [Scroll] for each next line; [Waitkey] waits for a button. A text without them is laid out in lines by itself when shown by a mod; the game's own messages hold them."));

        var ok = new Button { Content = "OK", Classes = { "gold" }, MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsDefault = true };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsCancel = true };
        ok.Click += (_, _) => { Flush(); Ok = true; Close(); };
        cancel.Click += (_, _) => Close();
        Closed += (_, _) => { if (!Ok) _texts.Restore(_before); };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(18, 10, 18, 16), Children = { cancel, ok } };
        var head = new TextBlock { Text = "Game texts", Classes = { "title" }, FontSize = 18, Margin = new Thickness(18, 16, 18, 10) };
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Body = body;
        body.Children.Add(left);
        var scroll = new ScrollViewer { Content = right };
        Grid.SetColumn(scroll, 1);
        body.Children.Add(scroll);
        var root = new DockPanel();
        DockPanel.SetDock(head, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(head);
        root.Children.Add(buttons);
        root.Children.Add(body);
        Content = root;
        TitleChrome.Dialog(this);
        Fill();
        Show(Math.Clamp(message, 0, Math.Max(0, texts.Count - 1)));
    }

    private string Line(int i) => (SpriteFrameLabels ? $"{i:X3}  " : "") + (_texts.IsNew(i) ? "(new) " : "") + _texts.Short(i);

    // the database in Advanced: the messages' numbers shown
    private static bool SpriteFrameLabels => Engine.FramePicture.Technical;

    private void Fill()
    {
        _filling = true;
        _shown = _texts.Search(_search.Text?.Trim()).ToList();
        _list.ItemsSource = null;
        _list.Items.Clear();
        foreach (int i in _shown) _list.Items.Add(new ListBoxItem { Content = Line(i) });
        _list.SelectedIndex = _shown.IndexOf(_current);
        _filling = false;
    }

    private int _asked;

    private async Task Typed(int i, string text)
    {
        int asked = ++_asked;
        await Task.Delay(180);
        if (asked != _asked) return;
        var why = await _texts.CheckAsync(text);
        if (asked != _asked) return;
        Kept(i, text, why);
    }

    // the text kept, or said refused: the game keeps the one before, the box shows what was typed in red
    private void Kept(int i, string text, string why)
    {
        why = _texts.Keep(i, text, why);
        _error.Text = why == null ? "" : "Not kept - the game keeps the text before: " + why;
        _edit.BorderBrush = why == null ? null : Avalonia.Media.Brushes.IndianRed;
        int k = _shown.IndexOf(i);
        if (k >= 0 && _list.Items[k] is ListBoxItem li) li.Content = Line(i);
    }

    /// <summary>The text in the box kept now (a step of Undo, OK, another message shown).</summary>
    public void Flush()
    {
        if (_current < 0 || _filling) return;
        _asked++;
        string text = _edit.Text ?? "";
        if (text == _texts.Get(_current) && _error.Text.Length == 0) return;
        Kept(_current, text, _texts.Check(text));
    }

    /// <summary>The message shown again as the texts are now (after Undo).</summary>
    public void Reshow() { if (_current >= 0) { _asked++; Fill(); Show(_current); } }

    /// <summary>A message shown to change.</summary>
    public void Show(int i)
    {
        if (i != _current) Flush();
        _current = i;
        _filling = true;
        _title.Text = (SpriteFrameLabels ? $"Message {i:X3}" : "Message") + (_texts.IsNew(i) ? " · new" : "");
        _remove.IsEnabled = _texts.Removable(i);
        _used.Text = _usedBy?.Invoke(i) is { Length: > 0 } u ? "Used by: " + u : "Said by the game's people or items (its code shows it).";
        _edit.Text = _texts.Get(i);
        _error.Text = "";
        _edit.BorderBrush = null;
        int k = _shown.IndexOf(i);
        if (k >= 0) { _list.SelectedIndex = k; _list.ScrollIntoView(k); }
        _filling = false;
        Preview();
    }

    private void Insert(string cmd) => TextBoxPreview.Insert(_edit, cmd);

    /// <summary>The text's pages as the game's box shows them: three lines a page, in the game's letters.</summary>
    private void Preview() => _ = TextBoxPreview.Show(_preview, _edit.Text);

    // ---- the self test's hands
    internal void TestEdit(string text) { _edit.Text = text; Flush(); }
    internal void TestLive(string text) => _edit.Text = text;
    internal string TestError => _error.Text;
    internal void TestSearch(string words) => _search.Text = words;
    internal int TestShownCount => _shown.Count;
    internal void TestOk() { Ok = true; Close(); }
    internal int TestAdd() { Flush(); int n = _texts.Add(); Fill(); Show(n); return n; }
    internal string TestWide => TextBoxPreview.LastWide;
}
