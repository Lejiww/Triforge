using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

/// <summary>
/// The look's colours in code (Classic's "Evening", the same as Theme.axaml's; EditorLook.cs changes them for the other styles) and the editor's icons: line drawings on a 24 x 24
/// grid, drawn in the colour of the button they are in (honey's dark text when it is on).
/// </summary>
internal static class Ui
{
    public static readonly IBrush Page = Brush("#140c12");
    public static readonly IBrush Bg = Brush("#1d1219");
    public static readonly IBrush Head = Brush("#24161f");
    public static readonly IBrush Island = Brush("#2c1c27");
    public static readonly IBrush Island2 = Brush("#3a2734");
    public static readonly IBrush Sel = Brush("#4a3242");
    public static readonly IBrush Line = Brush("#4a3442");
    public static readonly IBrush MapBack = Brush("#0f0a0d");
    public static readonly IBrush Gold = Brush("#f2c17d");
    public static readonly IBrush GoldInk = Brush("#2a1820");
    public static readonly IBrush Cream = Brush("#f7ece2");
    public static readonly IBrush Muted = Brush("#b9a7b0");
    public static readonly IBrush Ok = Brush("#7fd18b");
    public static readonly IBrush Bad = Brush("#e7766f");
    /// <summary>The dark back of a list or a picture; a soft cream, for small notes.</summary>
    public static readonly IBrush Deep = Brush("#150d12"), Soft = Brush("#d9c9d0");
    /// <summary>The chosen line's back, its text in <see cref="GoldInk"/>. (Gold is for lines and words, which are never dark on it.)</summary>
    public static readonly LinearGradientBrush Chosen = new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.Parse("#f2c17d"), 0), new GradientStop(Color.Parse("#f2c17d"), 1) },
    };
    /// <summary>Dark in every look: on a bright colour (a badge, a mark on the map).</summary>
    public static readonly IBrush Ink = Brush("#2a1820");

    public static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));

    // ---- the icons (paths on 24 x 24; Stroked: drawn as lines, else filled)
    public static readonly (string Data, bool Stroked) Place = ("M4 20l4-1 11-11-3-3L5 16z M14 7l3 3", true);
    public static readonly (string Data, bool Stroked) Edit = ("M14.5 5.5a4 4 0 0 0 4.9 5L21 12l-9 9-3-3 9-9-1.6-1.5a4 4 0 0 1-5-4.9l2.6 2.6 2.1-.6.6-2.1z", true);
    public static readonly (string Data, bool Stroked) Map = ("M3 6l6-2 6 2 6-2v14l-6 2-6-2-6 2z M9 4v14 M15 6v14", true);
    public static readonly (string Data, bool Stroked) Database = ("M4 5a8 3 0 1 0 16 0a8 3 0 1 0 -16 0 M4 5v14c0 1.7 3.6 3 8 3s8-1.3 8-3V5 M4 12c0 1.7 3.6 3 8 3s8-1.3 8-3", true);
    public static readonly (string Data, bool Stroked) Play = ("M7 4l13 8-13 8z", false);
    public static readonly (string Data, bool Stroked) Undo = ("M9 14L4 9l5-5 M4 9h10a6 6 0 0 1 0 12h-3", true);
    public static readonly (string Data, bool Stroked) Redo = ("M15 14l5-5-5-5 M20 9H10a6 6 0 0 0 0 12h3", true);
    public static readonly (string Data, bool Stroked) Save = ("M5 4h11l3 3v13H5z M8 4v5h8V4 M8 13h8v7H8z", true);
    public static readonly (string Data, bool Stroked) LayerLower = ("M3 15l9 5 9-5 M3 10l9 5 9-5-9-5z", true);
    public static readonly (string Data, bool Stroked) LayerUpper = ("M3 14l9 5 9-5 M3 9l9 5 9-5-9-5z M12 4v-2", true);
    public static readonly (string Data, bool Stroked) LayerEvents = ("M4 4h16v16H4z M4 12h16 M12 4v16 M15 7h2v2h-2z", true);
    public static readonly (string Data, bool Stroked) Marquee = ("M4 4h3 M10 4h4 M17 4h3v3 M20 10v4 M20 17v3h-3 M14 20h-4 M7 20H4v-3 M4 14v-4 M4 7V4", true);
    public static readonly (string Data, bool Stroked) Picture = ("M3 5h18v14H3z M8 10a1.5 1.5 0 1 0 0.01 0 M21 16l-5-5-9 8", true);
    public static readonly (string Data, bool Stroked) Select = ("M5 3l13 8-6 1 4 8-3 1-4-8-4 4z", false);
    public static readonly (string Data, bool Stroked) Pencil = ("M4 20l4-1 11-11-3-3L5 16z", true);
    public static readonly (string Data, bool Stroked) Rectangle = ("M4 6h16v12H4z", true);
    public static readonly (string Data, bool Stroked) Ellipse = ("M3 12a9 6.5 0 1 0 18 0a9 6.5 0 1 0 -18 0", true);
    public static readonly (string Data, bool Stroked) Eraser = ("M8 20h12 M4.5 15.5l9-9a2 2 0 0 1 2.8 0l3.2 3.2a2 2 0 0 1 0 2.8L13 19H8.5z M9 11l5 5", true);
    public static readonly (string Data, bool Stroked) Fit = ("M4 9V4h5 M20 9V4h-5 M4 15v5h5 M20 15v5h-5", true);
    public static readonly (string Data, bool Stroked) Fill = ("M10.5 4l8 8-7.3 7.3a1.6 1.6 0 0 1-2.2 0L3.7 14a1.6 1.6 0 0 1 0-2.2z M3.6 13h14 M20.5 15.5c1 1.6 1.6 2.5 1.6 3.3a1.6 1.6 0 0 1-3.2 0c0-.8.6-1.7 1.6-3.3z", true);
    public static readonly (string Data, bool Stroked) Blend = ("M3 4h18v16H3z M9 4c8 5-2 11 6 16 M6 7h1 M5 12h1 M7 17h1 M17 7h1 M18 12h1 M17 17h1", true);
    public static readonly (string Data, bool Stroked) Terrain = ("M3 3h18v18H3z M9 3v6h6V3 M3 15h6v6 M21 9h-6v6h6", true);
    public static readonly (string Data, bool Stroked) Grid = ("M3 3h18v18H3z M9 3v18 M15 3v18 M3 9h18 M3 15h18", true);
    public static readonly (string Data, bool Stroked) Eye = ("M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z M9 12a3 3 0 1 0 6 0a3 3 0 1 0 -6 0", true);
    public static readonly (string Data, bool Stroked) Lock = ("M6 11h12v10H6z M8.5 11V8a3.5 3.5 0 0 1 7 0v3", true);
    public static readonly (string Data, bool Stroked) Collision = ("M3 3h18v18H3z M3 15l6-6 M3 21l12-12 M9 21l12-12 M15 21l6-6", true);
    public static readonly (string Data, bool Stroked) Bird = ("M3 12c3-1 5-4 9-4s6 3 9 4c-3 0-5 1-6 3l-3-2-3 2c-1-2-3-3-6-3z", false);
    public static readonly (string Data, bool Stroked) Grave = ("M7 21V9a5 5 0 0 1 10 0v12z M10 12h4 M12 10v5", true);
    public static readonly (string Data, bool Stroked) Mirror = ("M12 3a6 8 0 1 0 0.01 0z M12 19v2 M9 21h6 M10 7l3 3", true);
    public static readonly (string Data, bool Stroked) Flag = ("M5 21V4 M5 4h12l-2.5 4 2.5 4H5", true);
    public static readonly (string Data, bool Stroked) Levels = ("M7 4v13 M3 13l4 4 4-4 M17 20V7 M13 11l4-4 4 4", true);
    public static readonly (string Data, bool Stroked) Layers = ("M12 3l9 5-9 5-9-5z M3 12l9 5 9-5 M3 16l9 5 9-5", true);
    public static readonly (string Data, bool Stroked) More = ("M5 12h.01 M12 12h.01 M19 12h.01", true);
    public static readonly (string Data, bool Stroked) Down = ("M6 9l6 6 6-6", true);
    public static readonly (string Data, bool Stroked) Search = ("M4 11a7 7 0 1 0 14 0a7 7 0 1 0 -14 0 M16 16l5 5", true);
    // the things of the map (the palette's pictures and, later, the marks on the map), drawn dark on their colour
    public static readonly (string Data, bool Stroked) Door = ("M6 21V4h12v17 M14.5 13h.01", true);
    public static readonly (string Data, bool Stroked) WayOut = ("M12 3v12 M6 10l6 6 6-6 M5 21h14", true);
    public static readonly (string Data, bool Stroked) Hole = ("M4 13a8 5 0 1 0 16 0a8 5 0 1 0 -16 0z", false);
    public static readonly (string Data, bool Stroked) Talk = ("M4 5h16v11H10l-5 4v-4H4z", false);
    public static readonly (string Data, bool Stroked) Chest = ("M3 9h18v11H3z M3 9l2-4h14l2 4 M11 12h2v3h-2z", true);
    public static readonly (string Data, bool Stroked) Pot = ("M8 4h8 M9 4v3c-3 1-5 4-5 7 0 4 3 6 8 6s8-2 8-6c0-3-2-6-5-7V4", true);
    public static readonly (string Data, bool Stroked) Block = ("M4 4h16v16H4z M4 4l4 4h8l4-4 M8 8v8h8V8 M4 20l4-4 M20 20l-4-4", true);
    public static readonly (string Data, bool Stroked) Torch = ("M12 3c3 3 4 5 4 7a4 4 0 0 1-8 0c0-2 1-4 4-7z M9 15h6l-1 6h-4z", false);
    public static readonly (string Data, bool Stroked) Star = ("M12 2l3 7h7l-6 4 2 8-6-5-6 5 2-8-6-4h7z", false);
    public static readonly (string Data, bool Stroked) Secret = ("M9 9a3 3 0 1 1 4 2.8c-1 .5-1 1.2-1 2.2 M12 18h.01", true);
    public static readonly (string Data, bool Stroked) Warp = ("M4 12a8 8 0 1 0 16 0a8 8 0 1 0 -16 0 M9 12a3 3 0 1 0 6 0a3 3 0 1 0 -6 0", true);
    public static readonly (string Data, bool Stroked) Stairs = ("M3 20h5v-5h5v-5h5V5h3", true);
    public static readonly (string Data, bool Stroked) Switch = ("M3 12a4 4 0 0 1 4-4h10a4 4 0 0 1 0 8H7a4 4 0 0 1-4-4z M14 12a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0 -5 0", true);
    public static readonly (string Data, bool Stroked) Plus = ("M12 5v14 M5 12h14", true);

    // the families' colours (the mockup's): doors, ways out, secrets, sprites, events, holes, starts
    public static readonly Color KindEntrance = Color.Parse("#f2a93b"), KindExit = Color.Parse("#6fc2b8"), KindSecret = Color.Parse("#8fd17f"),
        KindSprite = Color.Parse("#e8786a"), KindEvent = Color.Parse("#b48cf0"), KindHole = Color.Parse("#9a7fe0"), KindStart = Color.Parse("#e8e0d0"),
        KindThing = Color.Parse("#d0a03a"), KindDecor = Color.Parse("#5fae5a"), KindBuilding = Color.Parse("#c98a5a"), KindGround = Color.Parse("#6f9fd8");

    /// <summary>A thing's badge: its icon drawn dark on its colour, rounded.</summary>
    public static Control Badge((string Data, bool Stroked) icon, Color color, double size = 34) => new Border
    {
        Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.27), Background = new SolidColorBrush(color),
        Child = new Viewbox { Width = size * 0.6, Height = size * 0.6, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = Icon(icon, 24, Ink) },
    };
    public static readonly (string Data, bool Stroked) Triforce = ("M12 1l5.5 10h-11z M6.5 12l5.5 10H1z M17.5 12l5.5 10H12z", false);

    /// <summary>An icon, <paramref name="size"/> pixels, in the colour of the button (or text) it is in.</summary>
    public static Control Icon((string Data, bool Stroked) icon, double size = 18, IBrush brush = null)
    {
        var path = new Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse(icon.Data),
            StrokeThickness = icon.Stroked ? (icon == More ? 3.4 : 2.1) : 0,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
            Width = 24, Height = 24,
        };
        var property = icon.Stroked ? Shape.StrokeProperty : Shape.FillProperty;
        if (brush != null) path.SetValue(property, brush);
        else path.Bind(property, new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ContentPresenter) }, FallbackValue = Cream });
        var canvas = new Canvas { Width = 24, Height = 24, Children = { path } };
        return new Viewbox { Width = size, Height = size, Child = canvas, VerticalAlignment = VerticalAlignment.Center };
    }

    /// <summary>A button with an icon and maybe a word beside it, its help under the mouse.</summary>
    public static Button IconButton((string Data, bool Stroked) icon, string text, string tip, Action click, params string[] classes)
    {
        var b = new Button { Content = WithText(icon, text), Padding = text == null ? new Thickness(8) : new Thickness(12, 8, 14, 8), MinWidth = 36, MinHeight = 36,
            HorizontalContentAlignment = HorizontalAlignment.Center };
        foreach (var c in classes) b.Classes.Add(c);
        if (tip != null) ToolTip.SetTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>An icon with a word beside it (or the icon alone).</summary>
    public static Control WithText((string Data, bool Stroked) icon, string text, double size = 18)
    {
        if (text == null) return Icon(icon, size);
        return new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, Children = { Icon(icon, size), new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center } } };
    }
}
