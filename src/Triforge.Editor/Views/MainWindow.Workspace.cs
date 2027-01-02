using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private DockPanel _workspaceRoot;
    private readonly Dictionary<ToggleButton, IBrush> _modeColors = new();

    private void ModeTab(ToggleButton button, string color, string path)
    {
        var label = button.Content.ToString();
        var tint = new SolidColorBrush(Color.Parse(color));
        _modeColors.Add(button, tint);
        var badge = new Border { Background = tint, CornerRadius = new CornerRadius(5), Padding = new Thickness(3),
            Child = Ui.Icon((path,true), 16, Ui.Ink) };
        button.Padding = new Thickness(7,5);
        button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6,
            Children = { badge, new TextBlock { Text = label, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center } } };
        AutomationProperties.SetName(button, label);
        _modesRow.Children.Add(button);
    }

    private Control WorkspaceCommands()
    {
        var nav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Margin = new Thickness(6,4,8,4),
            VerticalAlignment = VerticalAlignment.Center };
        _layouts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Children = { LibraryLayout, CanvasLayout } };
        foreach (var b in new Button[] { LibraryLayout, CanvasLayout, _inspectorToggle }) b.Padding = new Thickness(7,5);
        nav.Children.Add(_layouts);
        nav.Children.Add(_inspectorToggle);
        Button Action(string label, string tip, Action command)
        {
            var b = new Button { Content = label, Padding = new Thickness(7,4), MinHeight = 32, MinWidth = 28, Classes = { "flat" } };
            b.Click += (_,_) => command();
            ToolTip.SetTip(b, tip);
            AutomationProperties.SetName(b, tip);
            nav.Children.Add(b);
            return b;
        }
        Action("−", "Zoom out (−)", () => StepZoom(-1));
        foreach (var b in _zoomButtons.Values) nav.Children.Add(b);
        Action("+", "Zoom in (+)", () => StepZoom(1));
        Action("Fit", "Fit map (F)", FitMap);
        nav.Children.Add(_gridButton);
        _zoomText.Text = ZoomText(MapZoom);
        var current = new TextBlock { MinWidth = 44, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        current.Bind(TextBlock.TextProperty, _zoomText.GetObservable(TextBlock.TextProperty));
        nav.Children.Insert(3, current);
        var toolbar = new DockPanel { Background = Ui.Island, Children = { Docked(new MetalRule(),Dock.Bottom), Docked(nav,Dock.Right), _paintBar } };
        toolbar.SizeChanged += (_,e) =>
        {
            bool compact = e.NewSize.Width < 1480;
            current.IsVisible = compact;
            foreach (var b in _zoomButtons.Values) b.IsVisible = !compact;
        };
        return toolbar;
    }

    private bool WorkspaceKey(KeyEventArgs e)
    {
        if (e.KeyModifiers.AsCtrl() == KeyModifiers.Control)
        {
            if (e.Key is >= Key.D1 and <= Key.D8) SetZoom(e.Key - Key.D0);
            else if (e.Key == Key.D0) FitMap();
            else if (e.Key == Key.G) SetGrid(!_gridChosen);
            else return false;
        }
        else if (e.KeyModifiers != KeyModifiers.None) return false;
        else if (e.Key == Key.F) FitMap();
        else if (e.Key is Key.OemPlus or Key.Add) StepZoom(1);
        else if (e.Key is Key.OemMinus or Key.Subtract) StepZoom(-1);
        else if (e.Key == Key.F1) ShowKeys();
        else return false;
        return true;
    }
}
