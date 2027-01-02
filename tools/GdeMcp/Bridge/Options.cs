using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace GdeMcp.Bridge;

/// <summary>
/// A window of the editor's as a list of named options: each box, slider, choice and check by the words a person reads beside it, so
/// that what a later version adds is here too. A control with no words is called as the editor's code calls it ("Bank style").
/// </summary>
internal sealed class Options(Control root, object owner, bool hidden = false)
{
    private static readonly HashSet<string> kView = new(StringComparer.OrdinalIgnoreCase)
    {
        "Lock", "Locked", "Grid", "Original", "Ledges", "Maps box", "Role", "Local style", "Live terrain", "Live terrain preview", "Show night",
        "Brushes", "This room", "Overworld entrance", "My world presets", "Restore saved seed", "Preset name",
    };

    // a name that says what true does
    private static readonly Dictionary<string, string> kPlain = new() { ["With rooms inside"] = "Interiors" };

    // what the editor called an option before 1.16: still taken
    private static readonly Dictionary<string, string> kWas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Stroke width"] = "Width", ["Detail density"] = "Details", ["Custom terrain blends"] = "Soft edges", ["Paint immediately"] = "Apply at once", ["Whole field"] = "Whole map",
    };

    private sealed record Row(string Name, Control C);

    private readonly Dictionary<Control, string> _fields = owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        .Where(f => typeof(Control).IsAssignableFrom(f.FieldType)).Select(f => (f.Name, C: f.GetValue(owner) as Control)).Where(x => x.C != null)
        .GroupBy(x => x.C).ToDictionary(g => g.Key, g => Spaced(g.First().Name));

    private static string Spaced(string s) => Regex.Replace(s.Trim('_'), "(?<=[a-z])(?=[A-Z])", " ") is { Length: > 0 } t ? char.ToUpperInvariant(t[0]) + t[1..].ToLowerInvariant() : s;
    private static string Said(object o) => o switch { string s => s, TextBlock t => t.Text, _ => null };
    private static string Item(object o) => o switch { null => "", string s => s, ContentControl { Content: string t } => t, TextBlock t => t.Text, _ => o.ToString() };

    private List<Row> Rows()
    {
        var l = new List<Row>();
        string before = null;
        bool heading = false;
        void Add(Control c, string name)
        {
            string label = heading && _fields.ContainsKey(c) ? null : before;   // (a page's title is no label)
            before = null;
            name = (name ?? label ?? _fields.GetValueOrDefault(c) ?? "").Split("  ·")[0].Trim().TrimEnd(':');
            name = kPlain.GetValueOrDefault(name = Regex.Replace(name, @"\s+\d+%$", ""), name);
            if (name == "" || kView.Contains(name) || name.StartsWith("Lock ") || name.StartsWith("Hold ")) return;
            int n = l.Count(r => r.Name == name || r.Name.StartsWith(name + " (")) + 1;
            l.Add(new(n == 1 ? name : $"{name} ({n})", c));
        }
        void Go(ILogical x, bool seen)
        {
            if (x is Control c)
            {
                seen &= c.IsVisible;
                if (!seen && !hidden || hidden && !c.IsVisible && c is not (Panel or Decorator or ContentControl)) return;
                switch (c)
                {
                    case TextBlock t: before = t.Text is { Length: > 0 and < 36 } s && !s.Contains('.') && !char.IsDigit(s[0]) ? s : before; heading = t.Classes.Contains("title"); return;
                    case CheckBox or RadioButton: Add(c, Said(((ContentControl)c).Content)); return;
                    case TextBox b: Add(c, b.PlaceholderText is { Length: > 0 } p ? p : null); return;
                    case Slider or NumericUpDown or ComboBox: Add(c, AutomationProperties.GetName(c)); return;
                    case Button: before = null; return;
                }
            }
            foreach (var k in x.LogicalChildren) Go(k, seen);
        }
        Go(root, true);
        return l;
    }

    /// <summary>Every option with what it is now and what it takes.</summary>
    public string Tell(IReadOnlyDictionary<string, string> also = null) => string.Join("\n", Rows().Select(r => $"- {r.Name}: " + r.C switch
    {
        ToggleButton b => b.IsChecked == true ? "true (or false)" : "false (or true)",
        Slider s => $"{s.Value:0.##} ({s.Minimum:0.##} to {s.Maximum:0.##})",
        NumericUpDown n => $"{n.Value} ({n.Minimum} to {n.Maximum})",
        ComboBox b => $"{Item(b.SelectedItem)} (of: {string.Join(" | ", b.Items.Select(Item))})",
        TextBox t => $"\"{t.Text}\" (words)",
        _ => "",
    } + (r.C.IsEffectivelyEnabled ? "" : " (greyed now)")).Concat(also?.Select(x => $"- {x.Key}: {x.Value}") ?? []));

    /// <summary>The options given, set: choices first (they bring others with them), then checks, then the rest. What the editor corrected is told.</summary>
    public void Set(JsonObject given)
    {
        int Order(string name) => One(name).C switch { ComboBox c => Beside(c) != null ? -1 : 0, ToggleButton => 1, Button => 3, _ => 2 };
        foreach (string name in given.Select(p => p.Key).OrderBy(Order).ToList())
        {
            var r = One(name);
            Put(r, given[name]);
            if (r.C is ComboBox c && Beside(c) is { } apply) Press(apply);
        }
    }

    // a choice that only counts once the button under it is pressed ("Apply landscape")
    private static Button Beside(ComboBox c) => (c.Parent as Panel)?.Children is { } l && l.IndexOf(c) is var i && i + 1 < l.Count && l[i + 1] is Button { Content: string s } b && s.StartsWith("Apply ") ? b : null;

    private Row One(string name)
    {
        var l = Rows();
        if (kWas.TryGetValue(name, out string now) && !l.Any(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) name = now;
        var hit = l.Where(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (hit.Count == 0) hit = l.Where(r => r.Name.Contains(name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (hit.Count == 0 && root.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b is not ToggleButton && name.Equals(Said(b.Content), StringComparison.OrdinalIgnoreCase)) is { } press) return new(name, press);
        return hit.Count == 1 ? hit[0] : throw new ToolException($"options: {(hit.Count == 0 ? "there is no" : "more than one is called")} \"{name}\". There are: {string.Join(", ", l.Select(r => r.Name))}");
    }

    private static void Put(Row r, JsonNode to)
    {
        string t = to?.GetValueKind() == JsonValueKind.String ? (string)to : to?.ToJsonString() ?? "";
        if (!r.C.IsEffectivelyEnabled) throw new ToolException($"options: \"{r.Name}\" is greyed: another option has to be set for it, or this world has nothing for it.");
        double Number(double least, double most) => double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && d >= least && d <= most ? d : throw new ToolException($"options: \"{r.Name}\" is a number from {least:0.##} to {most:0.##}, not {t}");
        switch (r.C)
        {
            case ToggleButton b: b.IsChecked = t is "true" or "false" ? t == "true" : throw new ToolException($"options: \"{r.Name}\" is true or false"); break;
            case Button b: Press(b); break;
            case Slider s: s.Value = Number(s.Minimum, s.Maximum); break;
            case NumericUpDown n: n.Value = (decimal)Number((double)n.Minimum, (double)n.Maximum); break;
            case TextBox b: b.Text = t; break;
            case ComboBox b:
                var l = b.Items.Select(Item).ToList();
                int at = to?.GetValueKind() == JsonValueKind.Number ? (int)to : l.FindIndex(x => x.Equals(t, StringComparison.OrdinalIgnoreCase));
                if (at < 0) at = l.FindIndex(x => x.Contains(t, StringComparison.OrdinalIgnoreCase));
                if (at < 0 && kWas.TryGetValue(t, out string now)) at = l.FindIndex(x => x.StartsWith(now, StringComparison.OrdinalIgnoreCase));
                b.SelectedIndex = at >= 0 && at < l.Count ? at : throw new ToolException($"options: \"{r.Name}\" has no \"{t}\", it is one of: {string.Join(" | ", l)}");
                break;
        }
    }

    public static void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    /// <summary>The words at a window's foot: why its button is greyed.</summary>
    public static string LastWords(Control root, int most = 3) => string.Join(" / ", root.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.FindLogicalAncestorOfType<Button>() == null && t.Text is { Length: > 12 }).Select(t => t.Text.Replace("\n", ", ")).TakeLast(most));
}
