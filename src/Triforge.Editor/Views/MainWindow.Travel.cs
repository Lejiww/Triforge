using Avalonia;
using Avalonia.Input;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// Going where a place leads, as Link would: Ctrl+click (or the menu's Go there) on an entrance, a hole, a whirlpool,
/// a way out, a door to the next room, where Link comes in from outside or a door that leads outside opens the map it
/// leads to, the place Link arrives at in view and marked; the areas beside (their strips) and the rooms beside (the
/// edge pills) by a click. Alt+Left (or the Back button's menu line) goes back to the map before, where it was.
/// </summary>
public sealed partial class MainWindow
{
    private readonly Stack<(MapNode Map, Vector Offset)> _travelBack = new();

    /// <summary>Where a place on the map leads (the map, null when nowhere).</summary>
    internal MapNode LeadsTo(MapEvent ev)
    {
        if (ev == null) return null;
        if (ev.Leads) return Find(Maps, ev.ToKind, ev.To);
        // a room's way in from outside, a door that leads outside: the area whose entrance leads into this room
        if (_open?.Kind == MapKind.Room && (ev.Kind == EventKind.Start || ev.Kind == EventKind.Door && ev.Detail == "Leads outside"))
            return OutsideOf(_open.Id, ev.Source is EntranceRef er ? er.Entrance : -1);
        return null;
    }

    // the area whose entrance (that one, else any) leads into the room
    private MapNode OutsideOf(int room, int entrance)
    {
        if (_ow == null) return null;
        int RoomOf(int e) => _tables != null && e < _tables.Entrances.Count ? _tables.Entrances.Get(EventTables.E + "rooms", e) : -1;
        var d = _ow.Entrances.FirstOrDefault(x => x.Entrance == entrance)
             ?? _ow.Entrances.FirstOrDefault(x => RoomOf(x.Entrance) == room)
             ?? _ow.Holes.FirstOrDefault(x => RoomOf(x.Entrance) == room);
        return d == null ? null : Find(Maps, MapKind.Area, d.Area);
    }

    /// <summary>The place under the mouse's way followed (Ctrl+click, Go there): true when it leads somewhere.</summary>
    internal bool TravelAt(PixelPoint c)
    {
        var ec = EventCell(c);
        var ev = _events.FirstOrDefault(e => e.X == ec.X && e.Y == ec.Y && LeadsTo(e) != null);
        if (ev == null) return false;
        Travel(ev);
        return true;
    }

    private void Travel(MapEvent ev)
    {
        if (LeadsTo(ev) is not { } node || _open == null) return;
        _travelBack.Push((_open, _mapScroll.Offset));
        _cameFrom = ev with { To = _open.Id, ToKind = _open.Kind };
        Select(node);
        _state.Text = $"{node.Name} (Alt+Left: back to {_travelBack.Peek().Map.Name})";
    }

    /// <summary>Back to the map before the last place followed, where it was.</summary>
    internal async Task TravelBack()
    {
        if (_travelBack.Count == 0) { _state.Text = "No map to go back to."; return; }
        var (map, offset) = _travelBack.Pop();
        await Open(map);
        Avalonia.Threading.Dispatcher.UIThread.Post(() => _mapScroll.Offset = offset, Avalonia.Threading.DispatcherPriority.Background);
        _state.Text = $"Back to {map.Name}.";
    }

    // where the place under the mouse leads (the hint says it)
    private MapNode LeadsUnder(PixelPoint? c)
    {
        if (c is not { } p || _open == null) return null;
        var ec = EventCell(p);
        return _events.Where(e => e.X == ec.X && e.Y == ec.Y).Select(LeadsTo).FirstOrDefault(n => n != null);
    }

    internal int TravelBackCount => _travelBack.Count;
}
