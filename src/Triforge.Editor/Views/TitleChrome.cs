using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

/// <summary>
/// The windows' own title bar, as the launcher's (docs/dev/ui-style.md): no Windows title bar (a border only, still
/// resizable), the gold bar instead, which moves the window (a double click maximizes it), with its minimize /
/// maximize / close buttons in the bar's dark brown.
/// </summary>
internal static class TitleChrome
{
    private static readonly IBrush Ink = new SolidColorBrush(Color.Parse("#f7ece2"));
    private static readonly IBrush Gold = new SolidColorBrush(Color.Parse("#24161f"));

    /// <summary>No system title bar; <paramref name="bar"/> moves the window.</summary>
    public static void Use(Window w, Control bar)
    {
        w.WindowDecorations = WindowDecorations.BorderOnly;
        bar.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(bar).Properties.IsLeftButtonPressed || OnControl(e.Source)) return;
            if (e.ClickCount == 2 && w.CanResize)
                w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            else
                w.BeginMoveDrag(e);
        };
    }

    // a press on a button, a menu, a text box... of the bar: theirs, not a move
    private static bool OnControl(object source)
    {
        for (var c = source as StyledElement; c != null; c = c.Parent)
            if (c is Button or MenuItem or Menu or TextBox or ComboBox or Avalonia.Controls.Primitives.ToggleButton) return true;
        return false;
    }

    /// <summary>The bar's window buttons (minimize, maximize when it can be resized, close).</summary>
    public static Control Buttons(Window w, bool minimize = true)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Stretch };
        if (minimize)
            row.Children.Add(Glyph("–", "Minimize", () => w.WindowState = WindowState.Minimized));
        if (w.CanResize)
        {
            var max = Glyph("□", "Maximize", () => w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
            w.PropertyChanged += (_, e) =>
            {
                if (e.Property == Window.WindowStateProperty)
                    ((TextBlock)max.Content!).Text = w.WindowState == WindowState.Maximized ? "⧉" : "□";
            };
            row.Children.Add(max);
        }
        var close = Glyph("✕", "Close", w.Close);
        close.Classes.Add("close");
        row.Children.Add(close);
        return row;
    }

    private static Button Glyph(string text, string tip, System.Action act)
    {
        var b = new Button
        {
            Content = new TextBlock { Text = text, FontSize = 15, Foreground = Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            Width = 46, MinHeight = 34, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0), VerticalAlignment = VerticalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center, Focusable = false,
        };
        b.Classes.Add("wc");
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => act();
        return b;
    }

    /// <summary>
    /// A secondary window (a dialog): its content under a gold bar with its title and the window buttons.
    /// Call once its Content and Title are set.
    /// </summary>
    public static void Dialog(Window w)
    {
        var title = new TextBlock
        {
            Text = w.Title, Classes = { "title" }, FontSize = 15, Foreground = Ink, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16, 0, 12, 0),
        };
        w.PropertyChanged += (_, e) => { if (e.Property == Window.TitleProperty) title.Text = w.Title; };
        var bar = new DockPanel { Background = Gold, MinHeight = 38 };
        var buttons = Buttons(w, minimize: false);
        DockPanel.SetDock(buttons, Dock.Right);
        bar.Children.Add(buttons);
        bar.Children.Add(title);
        var old = w.Content as Control;
        w.Content = null;
        var root = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        root.Children.Add(bar);
        if (old != null) root.Children.Add(old);
        w.Content = root;
        Use(w, bar);
    }
}
