using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// A text's tools, the game texts' window's and the event's "Show text" window's: buttons that put a command in at the
/// caret (instead of typing [2], [Waitkey]...; the events' also a variable's number, [Var 12]), and the text's pages in
/// the game's box with the game's letters, laid out as the game lays it out.
/// </summary>
internal static class TextBoxPreview
{
    private static readonly (string Text, string Tip)[] Commands =
    {
        ("[Name]", "The player's name"), ("[2]", "Line 2 of the box"), ("[3]", "Line 3 of the box"), ("[Scroll]", "A new line: the box scrolls up"),
        ("[Waitkey]", "Waits for a button"), ("[Choose]", "Two answers (lines 2 and 3)"), ("[Choose2]", "Two answers (other look)"), ("[Choose3]", "Three answers"),
        ("[Wait 05]", "Waits a moment (00-15)"), ("[Speed 00]", "The letters' speed (00 the fastest)"), ("[Color 02]", "The letters' colour"),
        ("[Number 00]", "A number the game gives (its digit 00-03)"), ("[Item]", "The item's picture"), ("[Sound 45]", "A sound"),
        ("[Window 02]", "The box without its frame"), ("[Position 01]", "The box at the top"), ("[A]", "The A button"), ("[B]", "The B button"),
        ("[X]", "The X button"), ("[Y]", "The Y button"), ("[Up]", "An arrow up"), ("[Down]", "An arrow down"), ("[Left]", "An arrow left"), ("[Right]", "An arrow right"),
    };

    // the commands an event's text has no use for (answers: the command "Show choices"; the game's own numbers)
    private static readonly HashSet<string> NotForEvents = new() { "[Choose]", "[Choose2]", "[Choose3]", "[Number 00]", "[Item]" };

    /// <summary>The buttons that put a command in (<paramref name="insert"/>); an event's text: a variable's number too.</summary>
    public static Control Buttons(Action<string> insert, bool forEvents)
    {
        var cmds = new WrapPanel();
        foreach (var (text, tip) in Commands)
        {
            if (forEvents && NotForEvents.Contains(text)) continue;
            var b = new Button { Content = text, FontSize = 12, Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(8, 3) };
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) => insert(text);
            cmds.Children.Add(b);
        }
        if (forEvents)
        {
            var n = new NumericUpDown { Minimum = 1, Maximum = 9999, Value = 1, Increment = 1, FormatString = "0", Width = 110, FontSize = 12, Margin = new Thickness(8, 0, 4, 4) };
            var v = new Button { Content = "[Var]", FontSize = 12, Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(8, 3) };
            ToolTip.SetTip(v, "The number a variable holds when the text shows (the variable chosen at its left)");
            v.Click += (_, _) => insert($"[Var {(int)(n.Value ?? 1)}]");
            cmds.Children.Add(n);
            cmds.Children.Add(v);
        }
        return cmds;
    }

    /// <summary>Puts a command in a text box at its caret.</summary>
    public static void Insert(TextBox box, string cmd)
    {
        string t = box.Text ?? "";
        int at = Math.Clamp(box.CaretIndex, 0, t.Length);
        box.Text = t[..at] + cmd + t[at..];
        box.CaretIndex = at + cmd.Length;
        box.Focus();
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Panel, object> s_asked = new();

    /// <summary>
    /// The text's pages in <paramref name="into"/> as the game's box shows them: three lines a page, in the game's
    /// letters (laid out in lines by itself when it holds none; a variable shown as 0; the player's name as Link).
    /// </summary>
    /// <summary>Pixels a line of the game's box holds: its 21 tiles a row (RenderText_Refresh).</summary>
    public const int LinePixels = 21 * 8;

    /// <summary>What the last preview said of lines too wide (the self test reads it), "" none.</summary>
    internal static string LastWide { get; private set; } = "";

    public static async Task Show(Panel into, string text)
    {
        var asked = new object();
        s_asked.AddOrUpdate(into, asked);
        text = Regex.Replace(text ?? "", @"\[Var \d+\]", "0");
        string laid;
        try { laid = await GameEngine.RunFirst(() => TextRegistry.Instance.LaidOut(text)); }
        catch { laid = text; }
        var pages = Pages(laid);
        var pics = await GameEngine.RunFirst(() => pages.Take(8).Select(p => p.Select(l => Game.Texts.Picture(l.Trim())).ToList()).ToList());
        if (!s_asked.TryGetValue(into, out var last) || last != asked) return;   // a newer text asked meanwhile
        into.Children.Clear();
        // the lines wider than the game's box (their end cut off in the game)
        var wide = new List<string>();
        for (int p = 0; p < pics.Count; p++)
            for (int l = 0; l < pics[p].Count; l++)
                if (pics[p][l].Width > LinePixels) wide.Add($"box {p + 1}, line {l + 1}: {pics[p][l].Width} pixels");
        LastWide = wide.Count == 0 ? "" : "Too wide for the game's box (it holds " + LinePixels + " pixels a line, the rest is cut): " + string.Join("; ", wide.Distinct());
        if (wide.Count > 0) into.Children.Add(new TextBlock { Text = LastWide, Foreground = new SolidColorBrush(Color.Parse("#ff8a6a")), TextWrapping = TextWrapping.Wrap, FontSize = 12.5 });
        foreach (var page in pics)
        {
            var box = new StackPanel { Spacing = 0 };
            foreach (var img in page)
            {
                var px = img.GetPixels();
                var pic = new Picture(img.Width, img.Height);
                for (int i = 0; i < px.Length; i++)
                {
                    uint c = px[i];
                    int s = i * 4;
                    pic.Bgra[s] = (byte)(c >> 16); pic.Bgra[s + 1] = (byte)(c >> 8); pic.Bgra[s + 2] = (byte)c; pic.Bgra[s + 3] = (byte)(c >> 24);
                }
                var im = new Image { Source = Bitmaps.From(pic), Width = img.Width * 2, Height = 32, Stretch = Stretch.Fill, HorizontalAlignment = HorizontalAlignment.Left };
                RenderOptions.SetBitmapInterpolationMode(im, BitmapInterpolationMode.None);
                box.Children.Add(im);
            }
            // the game's box: dark blue, a light frame, 3 lines of 16 pixels
            into.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.Parse("#181850")), BorderBrush = new SolidColorBrush(Color.Parse("#e8e8f8")), BorderThickness = new Thickness(3),
                CornerRadius = new CornerRadius(0), Padding = new Thickness(16, 10), Width = 460, MinHeight = 3 * 32 + 26, HorizontalAlignment = HorizontalAlignment.Left, Child = box,
            });
        }
        if (pics.Count == 0) into.Children.Add(EventWindow.Note("(nothing shown)"));
    }

    /// <summary>
    /// What the game's box shows each time it waits for a button, and at the end: its three lines. [2] [3] [Scroll]
    /// start a line; after the third, [Scroll] moves the lines up one (the box shows the last three), as the game does.
    /// </summary>
    internal static List<List<string>> Pages(string text)
    {
        var lines = new List<string>();
        var cur = "";
        var pages = new List<List<string>>();
        bool fresh = false;   // something written since the box was last shown
        void Snap()
        {
            var all = lines.Append(cur).ToList();
            while (all.Count > 0 && all[^1].Length == 0) all.RemoveAt(all.Count - 1);
            if (!fresh || all.Count == 0) return;
            pages.Add(all.Skip(Math.Max(0, all.Count - 3)).ToList());
            fresh = false;
        }
        foreach (Match m in Regex.Matches(text, @"\[[^\]]*\]|[^\[]+"))
        {
            string s = m.Value;
            switch (s)
            {
                case "[1]": lines.Clear(); cur = ""; break;
                case "[2]": case "[3]": case "[Scroll]": lines.Add(cur); cur = ""; break;
                case "[Waitkey]": Snap(); break;
                case "[Name]": cur += "Link"; fresh = true; break;
                default:
                    if (s.StartsWith('[') && Regex.IsMatch(s, @"^\[(A|B|X|Y|Up|Down|Left|Right)\]$")) { cur += s; fresh = true; }
                    else if (!s.StartsWith('[')) { cur += s.Replace("\r", "").Replace("\n", " "); fresh = true; }
                    break;
            }
        }
        Snap();
        return pages;
    }
}
