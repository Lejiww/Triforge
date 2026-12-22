using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The floor plan (Tab, or the ▦ button): the open room's dungeon floor seen whole - its rooms at their places on the
/// game's grid, drawn by the game, the doors between rooms that touch, the stairs and holes to other floors (a click
/// shows that floor), the floors' buttons; a click on a room opens it.
/// </summary>
public sealed partial class MainWindow
{
    private readonly FloorPlan _plan = new();
    private Panel _planLayer;
    private readonly StackPanel _floorBar = new() { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly TextBlock _planHover = new() { FontSize = 12.5, Foreground = Brushes.White };
    private Button _planButton;
    private int _planDungeon = -1, _planFloor;

    private bool PlanOn => _planLayer?.IsVisible == true;

    /// <summary>The plan's layer over the map (hidden at first).</summary>
    private void AddPlanLayer(Panel mapArea)
    {
        _plan.RoomClicked += id => { ClosePlan(); if (Find(Maps, MapKind.Room, id) is { } n) Select(n); };
        _plan.FloorClicked += f => ShowFloor(_planDungeon, f);
        _plan.EmptyClicked += (x, y) => AskNewRoom(x, y);
        _plan.HoverText += t => { _planHover.Text = t ?? ""; if (_planHover.Parent is Control pc) pc.IsVisible = t != null; };
        _planLayer = new Panel { IsVisible = false, Background = new SolidColorBrush(Color.Parse("#171018")) };
        _planLayer.Children.Add(_plan);
        _planLayer.Children.Add(OverMap(new Border { Classes = { "chip" }, Padding = new Thickness(8, 6), Child = _floorBar }, HorizontalAlignment.Center, VerticalAlignment.Top));
        _planLayer.Children.Add(OverMap(new Border { Classes = { "chip" }, Child = _planHover, IsHitTestVisible = false, IsVisible = false }, HorizontalAlignment.Left, VerticalAlignment.Bottom));
        _planLayer.Children.Add(_newRoomPanel);
        mapArea.Children.Add(_planLayer);
        // Tab before the window's own focus keys
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.Tab || e.KeyModifiers.AsCtrl() != KeyModifiers.None || Typing(e.Source)) return;
            if (!PlanOn && _open?.Kind != MapKind.Room) return;
            TogglePlan();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
    }

    /// <summary>The top bar's button.</summary>
    private Button PlanButton()
    {
        _planButton = Ui.IconButton(Ui.Grid, "Floor plan", "The dungeon's floor: its rooms at their places, their doors, stairs and holes (Tab)", TogglePlan, "flat");
        return _planButton;
    }

    private void TogglePlan()
    {
        if (PlanOn) { ClosePlan(); return; }
        if (_open?.Kind != MapKind.Room) { _state.Text = "The floor plan: open a room first."; return; }
        if (!MapCatalog.FloorOf.TryGetValue(_open.Id, out var at))
        {
            _state.Text = "This room is on no dungeon's floor (a house, a cave): it has no floor plan.";
            return;
        }
        _planLayer.IsVisible = true;
        ShowFloor(at.Dungeon, at.Floor);
    }

    private void ClosePlan()
    {
        if (_planLayer != null) _planLayer.IsVisible = false;
        _newRoomPanel.IsVisible = false;
    }

    private static string FloorName(int floor) => floor < 0 ? $"B{-floor}" : $"{floor + 1}F";

    /// <summary>A floor of a dungeon on the plan: its rooms, their doors and ways, the floors' buttons.</summary>
    private void ShowFloor(int dungeon, int floor)
    {
        _planDungeon = dungeon;
        _planFloor = floor;
        var ids = MapCatalog.FloorOf.Where(p => p.Value == (dungeon, floor)).Select(p => p.Key).OrderBy(r => r).ToList();
        var onPlan = ids.ToHashSet();
        var rooms = new List<FloorPlan.Room>();
        foreach (int id in ids)
        {
            var node = Find(Maps, MapKind.Room, id);
            var r = new FloorPlan.Room { Id = id, X = id & 15, Y = GridY(id), Name = node?.Name ?? MapCatalog.Title(id) };
            // its stairs and holes to the dungeon's other floors
            foreach (var (way, to) in WaysOut(id))
                if (MapCatalog.FloorOf.TryGetValue(to, out var t) && t.Dungeon == dungeon && t.Floor != floor && !r.Ways.Any(w => w.ToFloor == t.Floor))
                    r.Ways.Add(((t.Floor > floor ? "▲ " : "▼ ") + FloorName(t.Floor), t.Floor > floor, t.Floor));
            // its doors to the rooms of the plan beside it
            if (_ro.Has(id))
                foreach (var d in _ro.Get(id).Doors.SelectMany(l => l))
                {
                    int side = (int)d.Side & 3, pos = Math.Min(d.Position, 11);
                    if (IsExitType(d.Type) || !onPlan.Contains(LeadsTo(id, side, pos).Room)) continue;
                    var (x, y, w, h) = RoomLook.DoorFrame(side, pos);
                    int along = side < 2 ? x + w / 2 : y + h / 2;
                    if (!r.Doors.Contains((side, along))) r.Doors.Add((side, along));
                }
            if (_drawn.TryGetValue((MapKind.Room, id), out var mp) && mp?.Picture != null) r.Picture = Bitmaps.From(mp.Picture);
            rooms.Add(r);
        }
        _plan.Show(rooms, EmptyPlaces(dungeon, floor, rooms), _open?.Kind == MapKind.Room ? _open.Id : -1);
        FloorBar(dungeon, floor);
        _ = DrawPlanRooms(rooms.Where(r => r.Picture == null).Select(r => r.Id).ToList(), dungeon, floor);
    }

    // the rooms not drawn yet, drawn by the game one by one
    private async Task DrawPlanRooms(List<int> ids, int dungeon, int floor)
    {
        foreach (int id in ids)
        {
            if (!PlanOn || _planDungeon != dungeon || _planFloor != floor) return;
            MapPicture mp;
            try { mp = await GameEngine.Room(id, _props.Header(id), _ro.Has(id) ? _ro.Get(id) : null); }
            catch { continue; }
            if (mp?.Picture == null) continue;
            _drawn[(MapKind.Room, id)] = mp;
            _plan.SetPicture(id, Bitmaps.From(mp.Picture));
        }
    }

    // the dungeon's name, its floors (the top one first), the way back to the room
    private void FloorBar(int dungeon, int floor)
    {
        _floorBar.Children.Clear();
        var place = PlaceOfKey(dungeon);
        if (place == null)
            _floorBar.Children.Add(new TextBlock { Text = MapCatalog.DungeonName(dungeon), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 6, 0) });
        else
            _floorBar.Children.Add(PlaceNameButton(place));
        var floors = MapCatalog.FloorOf.Values.Where(v => v.Dungeon == dungeon).Select(v => v.Floor);
        if (place != null) floors = floors.Concat(place.Floors.Select(f => f.Floor));
        foreach (int f in floors.Distinct().OrderByDescending(f => f))
        {
            var b = new ToggleButton { Content = FloorName(f), IsChecked = f == floor, MinWidth = 44, HorizontalContentAlignment = HorizontalAlignment.Center };
            ToolTip.SetTip(b, $"{MapCatalog.DungeonName(dungeon)} {FloorName(f)}");
            int ff = f;
            b.Click += (_, _) => ShowFloor(dungeon, ff);
            _floorBar.Children.Add(b);
        }
        if (place != null)
        {
            AddFloorButtons(place);
            var del = new Button { Content = "Delete…", Margin = new Thickness(6, 0, 0, 0) };
            ToolTip.SetTip(del, $"Delete {place.Name}, all its floors and rooms (one step to undo)");
            del.Click += async (_, _) =>
            {
                if (await Dialogs.Ask(this, $"Delete {place.Name}?", "All its floors and rooms are taken away (Ctrl+Z brings them back).", "Delete", "Cancel") == 0) DeletePlace(place.Id);
            };
            _floorBar.Children.Add(del);
        }
        var close = new Button { Content = "Back to the room (Tab)", Margin = new Thickness(8, 0, 0, 0) };
        close.Click += (_, _) => ClosePlan();
        _floorBar.Children.Add(close);
    }

    // ---- the self test's hands
    internal FloorPlan PlanControl => _plan;
    internal bool PlanShown => PlanOn;
    internal void TestTogglePlan() => TogglePlan();
    internal int PlanFloor => _planFloor;
}
