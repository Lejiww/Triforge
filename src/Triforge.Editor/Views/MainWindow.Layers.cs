using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// A room's three layers made plain (the plan's 3.A): named by what they are - Floor &amp; walls (the game's layer 1, its
/// main background), Below (layer 2: the other background, the floor under an upper floor seen through it) and On top
/// (layer 3, drawn over the first) - in a panel over the map, I Wanna Maker's way: the layer chosen bright, the others
/// faded in the picture itself; an eye hides a layer's pieces (the room drawn again without them), a lock keeps them
/// from being chosen. Frames show only under the mouse and on what is chosen. Two views: what Link meets (C: walls,
/// holes, water, stairs... in colours, from the tables the game built for the room) and the upper or lower floor of
/// each sprite and of where Link comes in (L: ▲ ▼ on their marks; a sprite's is changed in Edit).
/// </summary>
public sealed partial class MainWindow
{
    private readonly bool[] _layerHidden = new bool[3], _layerLocked = new bool[3];
    private bool _viewCollision, _viewLevels;
    private RoomItem _hoverItem;
    private MapPicture _roomView;   // the room drawn without its hidden layers' pieces (null: none hidden)
    private int _roomViewRequest;
    private readonly StackPanel _layersList = new() { Spacing = 2 };
    private Border _layersPanel, _legend;
    private ToggleButton _collisionButton, _levelsButton;
    private Border _mapPad;

    private const int kLayersWidth = 262;
    private static readonly int[] kLayerOrder = { 2, 0, 1 };   // as they are seen: on top, the main one, below

    /// <summary>A layer's name, by what it is in this room.</summary>
    private string LayerName(int l) => l switch
    {
        0 => "Floor & walls",
        2 => "On top",
        _ => (_roomView ?? _openPicture)?.OtherLayer == RoomOtherLayer.InFront ? "Second layer" : "Below",
    };

    private string LayerTip(int l) => l switch
    {
        0 => "Layer 1 · the main one",
        2 => "Layer 3 · drawn over the main one",
        _ => (_roomView ?? _openPicture)?.OtherLayer switch
        {
            RoomOtherLayer.InFront => "Layer 2 · drawn with the main one",
            RoomOtherLayer.Behind => "Layer 2 · the floor seen through the main one",
            _ => "Layer 2 · not shown in this room",
        },
    };

    /// <summary>A layer's pieces neither hidden nor locked: chosen by the mouse.</summary>
    private bool Choosable(RoomItem i) => Visible(i) && !(i.Kind is RoomItemKind.Object or RoomItemKind.Door && _layerLocked[i.Layer]);

    // ---------------------------------------------------------------- the picture

    /// <summary>The room's picture as the view asks: all its layers, or the one chosen bright and the others faded; what Link meets over it.</summary>
    private void ShowRoomPicture()
    {
        if (_openPicture == null) return;
        var mp = _roomView ?? _openPicture;
        if (!InRoomObjects || mp.Main == null)
        {
            _map.Bitmap = Bitmaps.From(mp.Picture);
            _map.Overlay = _open?.Kind == MapKind.Area ? AreaOverlay : null;
            return;
        }
        _map.Bitmap = Bitmaps.From(_roomLayer < 0 ? mp.Picture : Faded(mp, _roomLayer == 1));
        _map.Overlay = _viewCollision ? Bitmaps.From(CollisionPicture(mp.Attributes, _roomLayer == 1)) : null;
    }

    // the layer chosen bright over the backdrop, the other one faded (its pixels mixed with what is under them)
    private static Picture Faded(MapPicture mp, bool otherChosen)
    {
        var p = new Picture(512, 512);
        uint back = mp.Backdrop;
        for (int i = 0; i < 512 * 512; i++)
        {
            p.Bgra[i * 4] = (byte)(back >> 16); p.Bgra[i * 4 + 1] = (byte)(back >> 8); p.Bgra[i * 4 + 2] = (byte)back; p.Bgra[i * 4 + 3] = 255;
        }
        Mix(p, mp.Other, otherChosen ? 1 : 0.28);
        Mix(p, mp.Main, otherChosen ? 0.3 : 1);
        return p;
    }

    private static void Mix(Picture into, Picture layer, double a)
    {
        var s = layer.Bgra;
        var d = into.Bgra;
        for (int i = 0; i < s.Length; i += 4)
        {
            if (s[i + 3] == 0) continue;
            for (int k = 0; k < 3; k++) d[i + k] = (byte)(s[i + k] * a + d[i + k] * (1 - a));
        }
    }

    /// <summary>What a tile is to Link, as its kind's colour (null: floor, nothing drawn).</summary>
    internal static (Color Color, string Name)? Collision(byte a) => a switch
    {
        0 => null,
        >= 0x01 and <= 0x03 or >= 0x10 and <= 0x13 or 0x26 or 0x27 => (Color.FromArgb(150, 224, 80, 80), "Wall"),
        0x20 => (Color.FromArgb(200, 30, 6, 46), "Hole (falls to the floor below)"),
        0x08 or 0x09 => (Color.FromArgb(150, 60, 120, 255), "Water"),
        0x1c => (Color.FromArgb(55, 120, 200, 255), "Open to the floor below (Link walks there)"),
        0x1d or 0x1e or 0x1f or 0x22 or >= 0x30 and <= 0x37 or >= 0x3d and <= 0x3f => (Color.FromArgb(190, 242, 194, 123), "Stairs"),
        >= 0x18 and <= 0x1b or >= 0x28 and <= 0x2f => (Color.FromArgb(150, 255, 150, 40), "Ledge (Link jumps down)"),
        >= 0x80 and <= 0xaf or >= 0xf0 => (Color.FromArgb(190, 127, 168, 242), "Doorway"),
        >= 0x58 and <= 0x5d or >= 0x70 and <= 0x7f => (Color.FromArgb(150, 208, 160, 58), "Chest, pot, block"),
        _ => (Color.FromArgb(120, 200, 120, 255), "Other (switch, spikes, ice...)"),
    };

    private static readonly string[] kCollisionLegend =
    {
        "Wall", "Hole (falls to the floor below)", "Water", "Stairs", "Ledge (Link jumps down)", "Doorway",
        "Open to the floor below (Link walks there)", "Chest, pot, block", "Other (switch, spikes, ice...)",
    };

    private static Picture CollisionPicture(byte[] attributes, bool other)
    {
        var p = new Picture(512, 512);
        if (attributes == null) return p;
        int at = other ? 0x1000 : 0;
        for (int t = 0; t < 0x1000; t++)
        {
            if (Collision(attributes[at + t]) is not { } k) continue;
            var c = k.Color;
            int x0 = (t & 63) * 8, y0 = (t >> 6) * 8;
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    int i = ((y0 + y) * 512 + x0 + x) * 4;
                    // a thin dark edge on each tile's top and left: the kinds stay apart
                    double edge = x == 0 || y == 0 ? 0.75 : 1;
                    p.Bgra[i] = (byte)(c.B * edge); p.Bgra[i + 1] = (byte)(c.G * edge); p.Bgra[i + 2] = (byte)(c.R * edge); p.Bgra[i + 3] = c.A;
                }
        }
        return p;
    }

    /// <summary>The room drawn again without the pieces of its hidden layers (the view only: nothing changed), or as it is.</summary>
    private async Task RefreshRoomView()
    {
        int request = ++_roomViewRequest;
        var n = _open;
        if (!InRoomObjects || !_layerHidden.Any(h => h)) { _roomView = null; ShowRoomPicture(); ShowLayers(); return; }
        var shape = _ro.Get(n.Id);
        for (int l = 0; l < 3; l++)
            if (_layerHidden[l]) { shape.Objects[l].Clear(); shape.Doors[l].Clear(); }
        if (_layerHidden[0]) { shape.Blocks.RemoveAll(b => (b & 0x4000) == 0); shape.Torches.RemoveAll(t => (t & 0x4000) == 0); }
        if (_layerHidden[2]) { shape.Blocks.RemoveAll(b => (b & 0x4000) != 0); shape.Torches.RemoveAll(t => (t & 0x4000) != 0); }
        var mp = await GameEngine.Room(n.Id, _props.Header(n.Id), shape);
        if (request != _roomViewRequest || _open != n) return;
        _roomView = mp;
        ShowRoomPicture();
        ShowLayers();
    }

    /// <summary>A room opened: all its layers shown and free, the views as they were.</summary>
    private void ResetLayers()
    {
        _roomLayer = -1;
        Array.Clear(_layerHidden);
        Array.Clear(_layerLocked);
        _roomView = null;
        _hoverItem = null;
        _roomViewRequest++;
    }

    // ---------------------------------------------------------------- the panel over the map

    private Control LayersPanel()
    {
        _collisionButton = ViewButton(Ui.Collision, "Collisions", "What Link meets: walls, holes, water, stairs (C)", () => SetCollisionView(!_viewCollision));
        _levelsButton = ViewButton(Ui.Levels, "Upper / lower", "The floor each sprite is on, and where Link comes in: ▲ upper, ▼ lower (L)", () => SetLevelsView(!_viewLevels));
        var views = _views = new UniformGrid { Columns = 2, Margin = new Thickness(0, 6, 0, 0), Children = { _collisionButton, _levelsButton } };
        _legend = new Border { IsVisible = false };
        _layersPanel = new Border
        {
            Width = kLayersWidth, Padding = new Thickness(6), CornerRadius = new CornerRadius(10), Background = Ui.Brush("#ee1d1219"),
            BorderBrush = Ui.Line, BorderThickness = new Thickness(1), IsVisible = false,
            Child = new StackPanel { Children = { _layersList, views, _legend } },
        };
        return _layersPanel;
    }

    private UniformGrid _views;
    private Border _legendHost;

    // the legend of the view shown (what Link meets in a room, the tiles' types of an area): at the map's bottom right
    private Control LegendHost() => _legendHost = new Border { Classes = { "chip" }, IsVisible = false, Padding = new Thickness(10, 8), IsHitTestVisible = false };

    private void ShowLegend()
    {
        if (_legendHost == null) return;
        Control c = InRoomObjects && _viewCollision ? CollisionLegend() : _open?.Kind == MapKind.Area && _typesView ? TypesLegend() : null;
        _legendHost.Child = c;
        _legendHost.IsVisible = c != null;
    }

    private static Control CollisionLegend()
    {
        var legend = new StackPanel { Spacing = 2 };
        legend.Children.Add(new TextBlock { Text = "What Link meets", FontWeight = FontWeight.Bold, FontSize = 12 });
        foreach (var name in kCollisionLegend)
        {
            var c = Enumerable.Range(1, 255).Select(a => Collision((byte)a)).First(k => k?.Name == name)!.Value.Color;
            legend.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 6,
                Children = { new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(Color.FromArgb(255, c.R, c.G, c.B)), VerticalAlignment = VerticalAlignment.Center }, new TextBlock { Text = name, FontSize = 11.5 } },
            });
        }
        return legend;
    }

    /// <summary>The panel over an area: its views (the areas beside; the map, after an event, the tiles' types).</summary>
    private void ShowAreaViews()
    {
        _views.IsVisible = false;
        _legend.IsVisible = false;
        _layersList.Children.Clear();
        _layersList.Children.Add(new TextBlock { Text = "VIEW", FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Ui.Muted, Margin = new Thickness(6, 2, 6, 4) });
        bool game = _open.Kind == MapKind.Area;   // (a project's map: one map, no areas beside, no event of the game's)
        var beside = ViewButton(Ui.Grid, "Areas beside", "The areas around this one, faded along its edges: a click goes there, the pencil paints on them (N)", () => SetBesideView(!_showBeside));
        beside.IsChecked = _showBeside;
        if (game) _layersList.Children.Add(beside);
        if (game && _open.Id < 0x80)
        {
            var after = ViewButton(Ui.Flag, "After its event", "The area once its event happened (a hole opened, water drained, a grave pushed...): its changed tiles marked; the brushes paint them, the eraser puts back the area's tile", () => _ = SetAfterView(!_after));
            after.IsChecked = _after;
            after.Margin = new Thickness(2, 4, 2, 0);
            _layersList.Children.Add(after);
        }
        if (game && _open.Id is >= 0x40 and < 0x80)
        {
            var mirror = ViewButton(Ui.Mirror, "The mirror", "Where the mirror puts Link in the Light World: the places it sends him back from marked; a click marks one more (or takes it back)", () => _ = SetMirrorView(!_mirrorView));
            mirror.IsChecked = _mirrorView;
            mirror.Margin = new Thickness(2, 4, 2, 0);
            _layersList.Children.Add(mirror);
        }
        var types = ViewButton(Ui.Collision, "Tile types", "What Link meets on each square: wall, water, grass, ledge...; a click chooses a tile, its squares' types in Edit (C)", () => SetTypesView(!_typesView));
        types.IsChecked = _typesView;
        types.Margin = new Thickness(2, 4, 2, 0);
        _layersList.Children.Add(types);
        if (_typesView) _layersList.Children.Add(TypesLegend());
        PadForBeside(_showBeside && BesideParts().Count > 0);
    }

    private static ToggleButton ViewButton((string, bool) icon, string text, string tip, Action click)
    {
        var b = new ToggleButton
        {
            Classes = { "flat" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(2, 0), Padding = new Thickness(4, 5),
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Children = { Ui.Icon(icon, 14), new TextBlock { Text = text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center } } },
        };
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>The layers' panel: shown over a room, its rows as they are now.</summary>
    private void ShowLayers()
    {
        if (_layersPanel == null) return;
        ShowLegend();
        bool room = InRoomObjects && _openPicture?.Main != null;
        bool area = OpenPaints && _openPicture != null;
        _layersPanel.IsVisible = room || area;
        if (area) { ShowAreaViews(); return; }
        _views.IsVisible = true;
        if (!room) return;
        _collisionButton.IsChecked = _viewCollision;
        _levelsButton.IsChecked = _viewLevels;
        _legend.IsVisible = _viewCollision;
        _layersList.Children.Clear();
        var mp = _roomView ?? _openPicture;
        _layersList.Children.Add(new DockPanel
        {
            Margin = new Thickness(6, 2, 6, 4),
            Children =
            {
                Docked(new TextBlock { Text = $"{_items.Count(i => i.Kind == RoomItemKind.Object)} pieces", FontSize = 11, Foreground = Ui.Muted }, Dock.Right),
                new TextBlock { Text = "LAYERS", FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Ui.Muted },
            },
        });
        _layersList.Children.Add(LayerRow(-1, "All", "everything as the game shows it", mp.Picture));
        foreach (int l in kLayerOrder)
        {
            int n = _items.Count(i => i.Kind is RoomItemKind.Object or RoomItemKind.Door && i.Layer == l);
            _layersList.Children.Add(LayerRow(l, LayerName(l), $"{LayerTip(l)} · {n}", l == 1 ? mp.Other : mp.Main));
        }
    }

    private Control LayerRow(int l, string name, string tip, Picture swatch)
    {
        bool on = _roomLayer == l;
        var pic = new Image { Source = Bitmaps.From(swatch), Width = 24, Height = 24, Stretch = Stretch.UniformToFill };
        RenderOptions.SetBitmapInterpolationMode(pic, BitmapInterpolationMode.MediumQuality);
        var row = new DockPanel { LastChildFill = true };
        if (l >= 0)
        {
            row.Children.Add(Docked(LayerToggle(Ui.Lock, _layerLocked[l], $"Lock {name}: its pieces cannot be chosen", () => SetLayerLocked(l, !_layerLocked[l])), Dock.Right));
            row.Children.Add(Docked(LayerToggle(Ui.Eye, !_layerHidden[l], $"Show or hide {name}'s pieces", () => SetLayerHidden(l, !_layerHidden[l])), Dock.Right));
        }
        row.Children.Add(Docked(new Border { Child = pic, Width = 24, Height = 24, CornerRadius = new CornerRadius(5), ClipToBounds = true, BorderBrush = Brushes.Black, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }, Dock.Left));
        row.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = name, FontWeight = on ? FontWeight.Bold : FontWeight.Normal, FontSize = 13 },
                new TextBlock { Text = tip, FontSize = 11, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
            },
        });
        var b = new Border
        {
            Child = row, Padding = new Thickness(6, 5), CornerRadius = new CornerRadius(8), Background = on ? Ui.Sel : Brushes.Transparent,
            BorderBrush = on ? Ui.Gold : Brushes.Transparent, BorderThickness = new Thickness(1), Cursor = new Cursor(StandardCursorType.Hand),
        };
        ToolTip.SetTip(b, l < 0 ? "Every layer's pieces shown and chosen; new ones go into Floor & walls" : $"{name} bright, the others faded: only its pieces chosen, new ones put into it");
        b.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(b).Properties.IsLeftButtonPressed || e.Handled) return;
            SetRoomLayer(l);
            e.Handled = true;
        };
        return b;
    }

    private static Control LayerToggle((string, bool) icon, bool on, string tip, Action click)
    {
        var b = new Button { Classes = { "onmap" }, Width = 26, Height = 26, Padding = new Thickness(0), Content = Ui.Icon(icon, 15), Opacity = on ? 1 : 0.35, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(b, tip);
        b.Click += (_, e) => { click(); e.Handled = true; };
        return b;
    }

    // ---------------------------------------------------------------- the changes of the view

    /// <summary>The layer chosen (-1: all): it bright and the others faded, only its pieces chosen, new ones into it.</summary>
    public void SetRoomLayer(int l)
    {
        _roomLayer = l;
        if (_chosenItem != null && !Choosable(_chosenItem)) _chosenItem = null;
        _selItems.RemoveAll(i => !Choosable(i));
        ShowRoomPicture();
        ShowLayers();
        ShowRoomBoxes();
        BuildEditPanel();
        UpdateHint();
    }

    public void SetLayerHidden(int l, bool hidden)
    {
        _layerHidden[l] = hidden;
        if (_chosenItem != null && !Choosable(_chosenItem)) _chosenItem = null;
        _selItems.RemoveAll(i => !Choosable(i));
        _state.Text = $"{LayerName(l)} {(hidden ? "hidden" : "shown")} (the view only: nothing changed).";
        ShowRoomBoxes();
        BuildEditPanel();
        _ = RefreshRoomView();
    }

    public void SetLayerLocked(int l, bool locked)
    {
        _layerLocked[l] = locked;
        if (_chosenItem != null && !Choosable(_chosenItem)) _chosenItem = null;
        _selItems.RemoveAll(i => !Choosable(i));
        _state.Text = $"{LayerName(l)} {(locked ? "locked: its pieces cannot be chosen" : "unlocked")}.";
        ShowLayers();
        ShowRoomBoxes();
        BuildEditPanel();
    }

    public void SetCollisionView(bool on)
    {
        _viewCollision = on;
        ShowRoomPicture();
        ShowLayers();
        _state.Text = on ? $"What Link meets on {(_roomLayer == 1 ? "the floor below" : "the main layer")} (C to hide)." : "";
    }

    public void SetLevelsView(bool on)
    {
        _viewLevels = on;
        ShowLayers();
        ShowMarkers();
        _state.Text = on ? "▲ upper floor, ▼ lower floor: a sprite's is changed in Edit (L to hide)." : "";
    }

    /// <summary>A mark's floor badge (the view upper / lower): a room's sprite's, where Link comes in.</summary>
    private (string, Color) LevelBadge(MapEvent ev)
    {
        if (!_viewLevels || _open?.Kind != MapKind.Room) return (null, default);
        bool? lower = ev.Source switch
        {
            RmSprite s => (s.B0 & 0x80) == 0,
            EntranceRef e => (_tables.Entrances.Get(E + "startingBg", e.Entrance) & 0x10) != 0,
            _ => null,
        };
        return lower switch
        {
            true => ("▼", Color.Parse("#7fa8f2")),
            false => ("▲", Color.Parse("#f2c17d")),
            _ => (null, default),
        };
    }

    /// <summary>The thing under the mouse framed (only it and what is chosen are).</summary>
    private void HoverItem(PixelPoint? c)
    {
        // a template: the part it would go into lit
        if (InRoomObjects && _templateBrush != null && _tool == PaintTool.Pencil && _routed == '\0')
        {
            if (c is { } tc) ShowTemplatePart(tc);
            else ShowRoomBoxes();
            return;
        }
        // the Door brush: the nearest wall's places lit, the door drawn where it would go
        if (InRoomObjects && _doorBrush && _tool == PaintTool.Pencil && _routed == '\0')
        {
            if (c is { } dc) ShowDoorPlaces(dc, (int)Triforge.Api.RoomDoorType.Normal);
            else { _map.Floating = null; ShowRoomBoxes(); }
            return;
        }
        var it = c is { } p && InRoomObjects && _tool is PaintTool.Select or PaintTool.Eraser ? ItemAt(p) : null;
        if (it == _hoverItem) return;
        _hoverItem = it;
        if (!_roomDragging && _routed == '\0') ShowRoomBoxes();
    }

    // ---- the self test's hands
    internal int RoomLayerShown => _roomLayer;
    internal bool LayerHidden(int l) => _layerHidden[l];
    internal bool LayerLocked(int l) => _layerLocked[l];
    internal bool CollisionShown => _map.Overlay != null;
    internal bool LevelsShown => _viewLevels;
    internal MapPicture RoomViewShown => _roomView;
    internal bool LayersPanelShown => _layersPanel?.IsVisible == true;
    internal bool ViewsGridShown => _views?.IsVisible == true;
    internal IReadOnlyList<PixelGrid.Box> BoxesShown => _map.Boxes;
    internal IReadOnlyList<PixelGrid.Marker> MarkersShown => _map.Markers;
    internal string LayerRowName(int l) => LayerName(l);
    internal WriteableBitmap MapBitmap => _map.Bitmap;
}
