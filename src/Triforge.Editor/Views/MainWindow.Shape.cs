using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// A room's shape without numbers (the Map tab): its four quarters and which of them scroll together, chosen among 8
/// pictures (the game draws each layout's frame of walls), the parts shown on the map; and the templates - a ready part
/// (empty, a corridor, a pit, columns) in the room's own style, chosen then put by a click in a part of the room.
/// </summary>
public sealed partial class MainWindow
{
    private RoomTemplates.Template? _templateBrush;
    private static readonly Color[] kPartColors = { Color.Parse("#f2c27b"), Color.Parse("#7fa8f2"), Color.Parse("#6fcf7f"), Color.Parse("#e07a6f") };

    private int OpenLayout => RoomTemplates.LayoutOf(_ro.Get(_open.Id).LayoutByte);

    /// <summary>The Map tab of a room: its shape in pictures, the templates.</summary>
    private void ShapeCards()
    {
        if (!InRoomObjects) return;
        int now = OpenLayout;
        _mapHost.Children.Add(Section("Its shape", "which quarters scroll together"));
        _mapHost.Children.Add(new TextBlock
        {
            Text = "A room is four quarters of the screen's size. The game draws the walls of the shape chosen; the camera stays in a part.",
            Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 0, 0, 6),
        });
        var shapes = new WrapPanel();
        foreach (int l in RoomTemplates.LayoutOrder)
        {
            bool on = l == now;
            var b = new Button
            {
                Width = 96, Height = 92, Padding = new Thickness(4), Margin = new Thickness(0, 0, 6, 6),
                Background = new SolidColorBrush(Color.Parse(on ? "#4a3340" : "#2a1d25")),
                BorderBrush = new SolidColorBrush(on ? kChosenColor : Color.Parse("#00000000")), BorderThickness = new Thickness(2),
                Content = new StackPanel
                {
                    Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center,
                    Children =
                    {
                        LayoutPicture(l, 46),
                        new TextBlock { Text = RoomTemplates.LayoutNames[l], FontSize = 11, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 86 },
                    },
                },
            };
            ToolTip.SetTip(b, RoomTemplates.LayoutNames[l] + (on ? " (now)" : ""));
            int lay = l;
            b.Click += (_, _) => SetLayout(lay);
            shapes.Children.Add(b);
        }
        _mapHost.Children.Add(shapes);

        _mapHost.Children.Add(Section("Templates", "a ready part, in this room's style"));
        _mapHost.Children.Add(new TextBlock
        {
            Text = "Choose one, then click a part of the room: its pieces are replaced (chests and pots kept). One step to undo.",
            Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 0, 0, 6),
        });
        var tpls = new WrapPanel();
        foreach (var (t, sign, name, words) in RoomTemplates.Templates)
        {
            bool on = _templateBrush == t && _tool == PaintTool.Pencil;
            var b = new Button
            {
                Width = 96, Height = 78, Padding = new Thickness(4), Margin = new Thickness(0, 0, 6, 6),
                Background = new SolidColorBrush(Color.Parse(on ? "#4a3340" : "#2a1d25")),
                BorderBrush = new SolidColorBrush(on ? kChosenColor : Color.Parse("#00000000")), BorderThickness = new Thickness(2),
                Content = new StackPanel
                {
                    Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = sign, FontSize = 24, HorizontalAlignment = HorizontalAlignment.Center },
                        new TextBlock { Text = name, FontSize = 11, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 86 },
                    },
                },
            };
            ToolTip.SetTip(b, $"{name}: {words}");
            var tt = t;
            b.Click += (_, _) => ChooseTemplate(tt);
            tpls.Children.Add(b);
        }
        _mapHost.Children.Add(tpls);
    }

    /// <summary>A layout's picture: its four quarters, each part in its colour.</summary>
    private static Control LayoutPicture(int layout, double size)
    {
        var c = new Canvas { Width = size, Height = size };
        double q = size / 2;
        var parts = RoomTemplates.Parts[layout];
        for (int i = 0; i < parts.Length; i++)
        {
            var (x, y, w, h) = parts[i];
            var r = new Border { Width = w * q - 2, Height = h * q - 2, Background = new SolidColorBrush(kPartColors[i], 0.85), CornerRadius = new CornerRadius(3) };
            Canvas.SetLeft(r, x * q + 1);
            Canvas.SetTop(r, y * q + 1);
            c.Children.Add(r);
        }
        return c;
    }

    /// <summary>The room's parts over the map (the Map tab open, or a template chosen).</summary>
    private void ShowGuides()
    {
        if (!InRoomObjects || _open == null || !(_tab == SideTab.Map || _templateBrush != null)) { _map.Guides = null; return; }
        var parts = RoomTemplates.Parts[OpenLayout];
        _map.Guides = parts.Select((p, i) => { var (x, y, w, h) = RoomTemplates.Tiles(p); return new PixelGrid.Guide(x * 8, y * 8, w * 8, h * 8, kPartColors[i]); }).ToList();
    }

    private void SetLayout(int layout)
    {
        if (!InRoomObjects || layout == OpenLayout) return;
        RoomChange(w =>
        {
            w.Shape.LayoutByte = (byte)(layout << 2 | w.Shape.LayoutByte & 3);
            return true;
        }, $"{_open.Name}: shape {RoomTemplates.LayoutNames[layout].ToLowerInvariant()}");
    }

    /// <summary>A template chosen: the parts lit under the mouse, a click puts it.</summary>
    private void ChooseTemplate(RoomTemplates.Template t)
    {
        _templateBrush = t;
        _doorBrush = false;
        _brushPiece = null;
        _placing = null;
        SetTool(PaintTool.Pencil);
        _templateBrush = t;   // (SetTool keeps it: the pencil)
        ShowGuides();
        _state.Text = $"{TemplateName(t)}: click a part of the room to put it there (Esc: no).";
        if (_tab == SideTab.Map) BuildMapPanel();
    }

    private static string TemplateName(RoomTemplates.Template t) => RoomTemplates.Templates.First(x => x.T == t).Name;

    /// <summary>The template under the mouse: the part it would go into lit.</summary>
    private void ShowTemplatePart(PixelPoint c)
    {
        int lay = OpenLayout, i = RoomTemplates.PartAt(lay, c.X, c.Y);
        var (x, y, w, h) = RoomTemplates.Tiles(RoomTemplates.Parts[lay][i]);
        _map.Boxes = new[] { new PixelGrid.Box(x * 8 + 2, y * 8 + 2, w * 8 - 4, h * 8 - 4, kChosenColor, true) };
        _map.Handles = null;
        _state.Text = $"{TemplateName(_templateBrush.Value)} → {RoomTemplates.PartName(RoomTemplates.Parts[lay][i])} · click to put it";
    }

    /// <summary>The template put into the part clicked: the part's pieces replaced (chests and pots kept), one step to undo.</summary>
    private void PutTemplate(PixelPoint c)
    {
        var t = _templateBrush.Value;
        int lay = OpenLayout;
        var part = RoomTemplates.Parts[lay][RoomTemplates.PartAt(lay, c.X, c.Y)];
        var tiles = RoomTemplates.Tiles(part);
        _templateBrush = null;
        SetTool(PaintTool.Select);
        RoomChange(w =>
        {
            for (int l = 0; l < 3; l++) w.Layers[l].RemoveAll(e => RoomTemplates.In(e.O, tiles) && !RoomTemplates.Kept(e.O));
            w.Layers[0].InsertRange(0, RoomTemplates.Build(t, tiles).Select(o => new Ent { O = o }));
            _chosenItem = null;
            _selItems.Clear();
            return true;
        }, $"{_open.Name}: {TemplateName(t).ToLowerInvariant()} in {RoomTemplates.PartName(part)}");
    }

    // ---- the self test's hands
    internal int TestLayout => InRoomObjects ? OpenLayout : -1;
    internal void TestChooseTemplate(RoomTemplates.Template t) => ChooseTemplate(t);
    internal bool TemplateBrushOn => _templateBrush != null;
    internal int GuidesShown => _map.Guides?.Count ?? 0;
}
