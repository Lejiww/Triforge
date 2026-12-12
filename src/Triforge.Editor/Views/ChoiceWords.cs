namespace Triforge.Editor.Views;

/// <summary>
/// The words of a choice in plain language (phase 10): a value the game numbers (a room's colours, an area's graphics...)
/// is said by the places that use it ("Like Kakariko, Link's House"), its number only where two would read alike.
/// </summary>
internal static class ChoiceWords
{
    /// <summary>"Like A, B" (the places that use it), else "Unused".</summary>
    public static string Like(IEnumerable<string> places)
    {
        var l = places.Where(p => !string.IsNullOrEmpty(p)).Distinct().ToList();
        return l.Count == 0 ? "Unused" : "Like " + string.Join(", ", l);
    }

    /// <summary>The choices whose words read alike told apart (" · 2", " · 3"...).</summary>
    public static List<(int, string)> Apart(IEnumerable<(int Value, string Name)> choices)
    {
        var l = choices.ToList();
        var seen = new Dictionary<string, int>();
        var twice = l.GroupBy(c => c.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        for (int i = 0; i < l.Count; i++)
            if (twice.Contains(l[i].Name))
            {
                int k = seen[l[i].Name] = seen.GetValueOrDefault(l[i].Name) + 1;
                l[i] = (l[i].Value, $"{l[i].Name} · {k}");
            }
        return l.Select(c => (c.Value, c.Name)).ToList();
    }
}
