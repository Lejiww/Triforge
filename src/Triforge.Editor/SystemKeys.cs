using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Triforge.Editor;

/// <summary>
/// The shortcuts on each system: the editor's code reads and writes Ctrl everywhere, a Mac's player presses and reads ⌘.
/// (Ctrl works there too, but macOS keeps some of its combinations, Ctrl+the arrows among them.)
/// </summary>
internal static class SystemKeys
{
    /// <summary>The keys are a Mac's (the self test sets it, to try them on any system).</summary>
    public static bool Mac { get; set; } = OperatingSystem.IsMacOS();

    /// <summary>The keys held as the editor's code tests them: a Mac's ⌘ is Ctrl.</summary>
    public static KeyModifiers AsCtrl(this KeyModifiers keys) =>
        Mac && (keys & KeyModifiers.Meta) != 0 ? keys & ~KeyModifiers.Meta | KeyModifiers.Control : keys;

    /// <summary>A menu line's shortcut ("Ctrl+S"), as the system draws it.</summary>
    public static KeyGesture Gesture(string keys) => KeyGesture.Parse(Mac ? keys.Replace("Ctrl+", "Cmd+") : keys);

    /// <summary>A text naming shortcuts, with a Mac's signs on a Mac.</summary>
    public static string Words(string text) =>
        !Mac || text == null ? text : text.Replace("Ctrl+Shift+", "⇧⌘").Replace("Ctrl+", "⌘").Replace("Alt+", "⌥");

    /// <summary>On a Mac, every text the editor shows (labels, buttons, tooltips: all are text blocks) goes through <see cref="Words"/>.</summary>
    public static void Install()
    {
        TextBlock.TextProperty.Changed.AddClassHandler<TextBlock>((t, _) =>
        {
            if (Mac && Words(t.Text) is { } words && words != t.Text)
                t.SetCurrentValue(TextBlock.TextProperty, words);
        });
    }
}
