using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Triforge.DevPanel;

/// <summary>A text with what the search finds marked in gold.</summary>
public sealed class HighlightText : TextBlock
{
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(nameof(Source), typeof(string), typeof(HighlightText),
        new PropertyMetadata("", (d, _) => ((HighlightText)d).Build()));

    public static readonly DependencyProperty QueryProperty = DependencyProperty.Register(nameof(Query), typeof(Regex), typeof(HighlightText),
        new PropertyMetadata(null, (d, _) => ((HighlightText)d).Build()));

    private static readonly Brush Mark = new SolidColorBrush(Color.FromArgb(0x66, 0xF0, 0xC4, 0x5C));
    private static readonly Brush MarkText = new SolidColorBrush(Color.FromRgb(0xFF, 0xF2, 0xD0));

    static HighlightText()
    {
        Mark.Freeze();
        MarkText.Freeze();
    }

    public string Source { get => (string)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }

    /// <summary>The search, or null: the text as it is.</summary>
    public Regex Query { get => (Regex)GetValue(QueryProperty); set => SetValue(QueryProperty, value); }

    private void Build()
    {
        Inlines.Clear();
        string s = Source ?? "";
        var q = Query;
        if (q == null || s.Length == 0)
        {
            Inlines.Add(new Run(s));
            return;
        }
        int at = 0;
        try
        {
            foreach (Match m in q.Matches(s))
            {
                if (m.Length == 0)
                    continue;
                if (m.Index > at)
                    Inlines.Add(new Run(s[at..m.Index]));
                Inlines.Add(new Run(m.Value) { Background = Mark, Foreground = MarkText, FontWeight = FontWeights.SemiBold });
                at = m.Index + m.Length;
            }
        }
        catch (RegexMatchTimeoutException) { }
        if (at < s.Length)
            Inlines.Add(new Run(s[at..]));
    }
}
