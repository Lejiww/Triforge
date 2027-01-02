using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Triforge.Editor.Views.Docking;

/// <summary>
/// A panel with its title bar: its name (or the tabs of the panels it shares its place with), what the panel itself has there,
/// and the buttons for its menu, its pin and its cross. Each panel keeps its frame for good; the <see cref="DockHost"/> only
/// puts it elsewhere, so nothing in it is lost when it moves.
/// </summary>
internal sealed class DockFrame : DockPanel
{
    private static readonly (string, bool) kGrip = ("M5 7H19M5 12H19M5 17H19", true), kMenu = Ui.More, kClose = ("M6 6L18 18M18 6L6 18", true),
        kPinned = ("M9 3H15L14 10L18 14H6L10 10ZM12 14V21", true), kLoose = ("M3 9V15L10 14L14 18V6L10 10ZM14 12H21", true), kWindow = ("M4 8H16V20H4ZM8 8V4H20V16H16", true);

    public string Id { get; }
    private readonly Border _bar = new() { Background = Ui.Island2, MinHeight = DockPlan.Title, Cursor = new Cursor(StandardCursorType.SizeAll) };
    private readonly TextBlock _title = new() { FontWeight = FontWeight.SemiBold, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Stretch };
    private readonly Border _body = new() { ClipToBounds = true }, _extra = new() { Margin = new Thickness(6, 0, 2, 0) };
    private readonly Button _menu, _pin, _close;
    /// <summary>"Own window", for the panels that always had it in sight.</summary>
    public Button WindowButton { get; }

    public Border Bar => _bar;
    /// <summary>The panel itself.</summary>
    public Control Body { get => _body.Child; set { if (_body.Child != value) _body.Child = value; } }
    /// <summary>What the panel has in its title bar (a search, a button).</summary>
    public Control Extra { get => _extra.Child; set { if (_extra.Child != value) _extra.Child = value; } }

    /// <summary>What the close button is called for who reads the window without seeing it; null: "Close" and the panel's name.</summary>
    public string CloseName { get; set; }
    public event Action<string> TabChosen, PinClicked, CloseClicked;
    public event Action<string, Control> MenuAsked;

    public DockFrame(string id)
    {
        Id = id;
        Background = Ui.Island;
        ClipToBounds = true;
        Button Small(string name, (string, bool) icon, string tip, Action click)
        {
            var b = new Button
            {
                Name = name + id, Content = Ui.Icon(icon, 13), Classes = { "wc" }, Focusable = false, CornerRadius = new CornerRadius(5), Padding = new Thickness(0),
                Width = 22, Height = 22, MinHeight = 0, MinWidth = 0, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Foreground = Ui.Muted, Cursor = new Cursor(StandardCursorType.Arrow),
            };
            Say(b, tip);
            b.Click += (_, _) => click();
            return b;
        }
        _menu = Small("DockMenu_", kMenu, "Where this panel goes", () => MenuAsked?.Invoke(Id, _menu));
        WindowButton = Small("DockWindow_", kWindow, "Own window", () => { });
        WindowButton.IsVisible = false;
        _pin = Small("DockPin_", kPinned, "", () => PinClicked?.Invoke(Id));
        _close = Small("DockClose_", kClose, "", () => CloseClicked?.Invoke(Id));
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 0, 4, 0), Children = { _menu, WindowButton, _pin, _close } };
        var grip = Ui.Icon(kGrip, 14, Ui.Muted);
        grip.Margin = new Thickness(9, 0, 7, 0);
        SetDock(buttons, Dock.Right);
        SetDock(grip, Dock.Left);
        SetDock(_title, Dock.Left);
        SetDock(_tabs, Dock.Left);
        _bar.Child = new DockPanel { Children = { buttons, grip, _title, _tabs, _extra } };
        _bar.ContextRequested += (_, e) => { MenuAsked?.Invoke(PanelAt(e.Source) ?? Id, _bar); e.Handled = true; };
        ToolTip.SetShowDelay(_bar, 900);
        ToolTip.SetTip(_bar, "Drag to put this panel elsewhere: another side, above or below a panel, or as a tab beside it. Right-click for the same by menu.");
        SetDock(_bar, Dock.Top);
        Children.Add(_bar);
        Children.Add(_body);
    }

    private static void Say(Control c, string tip) { ToolTip.SetTip(c, tip); AutomationProperties.SetName(c, tip); }

    /// <summary>The bar as it is now: its tabs, its pin.</summary>
    public void Show(IReadOnlyList<string> tabs, bool pinned, Func<string, string> name, string title, IBrush accent)
    {
        bool several = tabs.Count > 1;
        _title.IsVisible = !several;
        _tabs.IsVisible = several;
        if (_title.Text != title)
        {
            _title.Text = title;
            (_bar.Child as DockPanel)?.InvalidateMeasure();   // (else a title changed while the panel was out of sight keeps the old one's width)
        }
        _title.Foreground = accent ?? Ui.Cream;
        _pin.Content = Ui.Icon(pinned ? kPinned : kLoose, 13);
        Say(_pin, pinned ? "Let this place slide away to the edge" : "Pin: this place stays");
        ToolTip.SetTip(_close, $"Close {name(Id)} (the Layout menu opens it again)");
        AutomationProperties.SetName(_close, CloseName ?? "Close " + name(Id));
        string wanted = string.Join("|", tabs.Select(t => t + ":" + name(t)));
        if (!several) { _tabs.Children.Clear(); _tabs.Tag = null; return; }
        if (_tabs.Tag as string == wanted) return;
        _tabs.Tag = wanted;
        _tabs.Children.Clear();
        foreach (string t in tabs)
        {
            string id = t;
            bool on = t == Id;
            var tab = new Button
            {
                Name = "DockTab_" + t, Tag = t, Classes = { "wc" }, Focusable = false, MinHeight = 0, MinWidth = 0, Padding = new Thickness(8, 0), CornerRadius = new CornerRadius(0),
                VerticalAlignment = VerticalAlignment.Stretch, FontSize = 12.5, FontWeight = on ? FontWeight.Bold : FontWeight.Normal, Background = on ? Ui.Island : Brushes.Transparent,
                Foreground = on ? accent ?? Ui.Cream : Ui.Muted, BorderThickness = new Thickness(0, 2, 0, 0), BorderBrush = on ? accent ?? Ui.Gold : Brushes.Transparent, Content = name(t),
            };
            AutomationProperties.SetName(tab, name(t));
            tab.Click += (_, _) => TabChosen?.Invoke(id);
            _tabs.Children.Add(tab);
        }
    }

    /// <summary>The panel a press in the title bar takes hold of; null: the press is for a button or a field there.</summary>
    public string PanelAt(object source)
    {
        for (var v = source as Visual; v != null && v != _bar; v = v.GetVisualParent())
        {
            if (v is Button { Tag: string tab } && v.GetVisualParent() == _tabs) return tab;
            if (v is Button or TextBox or ComboBox or ScrollBar) return null;
        }
        return Id;
    }
}
