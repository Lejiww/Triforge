using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// Safe zones: places where no fight should start - mods' monsters do not spawn there, a mod's town, a shop, a
/// sanctuary... The game itself has no such flag; the engine keeps this list for every mod to read and add to.
/// Safe by default: the game's village Kakariko (area 0x18) - a mod may remove it. The Dark World's Village of
/// Outcasts is not safe. A whole area (a big one by its top left index, as <see cref="WorldRegistry.Area"/> gives it), a whole room,
/// or a rectangle of world pixels of an area. Spawning code asks <see cref="IsSafeAt"/> (or <see cref="WorldRegistry.IsSafe"/>
/// for where Link is).
/// </summary>
public sealed partial class SafeZoneRegistry
{
    /// <summary>The one SafeZoneRegistry (<c>Game</c> gives it).</summary>
    internal static readonly SafeZoneRegistry Instance = new();

    private SafeZoneRegistry() { }

    private readonly HashSet<int> s_areas = new() { 0x18 };
    private readonly HashSet<int> s_rooms = new();
    private readonly List<(int Area, int X, int Y, int W, int H)> s_rects = new();

    /// <summary>A whole overworld area is safe (a big area: its top left index).</summary>
    public void AddArea(AreaId area) => s_areas.Add((int)area);
    /// <summary>The area no longer safe as a whole.</summary>
    public void RemoveArea(AreaId area) => s_areas.Remove((int)area);
    /// <summary>The whole area is safe.</summary>
    public bool IsAreaSafe(AreaId area) => s_areas.Contains((int)area);

    /// <summary>A whole room (a building, a cave, a mod's room) is safe.</summary>
    public void AddRoom(RoomId room) => AddRoom((int)room);
    internal void AddRoom(int room) => s_rooms.Add(room);
    /// <summary>The room no longer safe.</summary>
    public void RemoveRoom(RoomId room) => RemoveRoom((int)room);
    internal void RemoveRoom(int room) => s_rooms.Remove(room);
    /// <summary>The room is safe.</summary>
    public bool IsRoomSafe(RoomId room) => IsRoomSafe((int)room);
    internal bool IsRoomSafe(int room) => s_rooms.Contains(room);

    /// <summary>A part of an area is safe: a rectangle of world pixels (x, y its top left), e.g. a camp in a field.</summary>
    public void AddRect(AreaId area, int x, int y, int width, int height) => s_rects.Add(((int)area, x, y, width, height));
    /// <summary>The area's safe rectangles taken away.</summary>
    public void RemoveRects(AreaId area) => s_rects.RemoveAll(r => r.Area == (int)area);

    /// <summary>The areas, rooms and rectangles safe now (to show them, or to list them in a mod's menu).</summary>
    public IReadOnlyCollection<AreaId> Areas => s_areas.Select(a => (AreaId)a).ToList();
    /// <summary>The safe rooms.</summary>
    public IReadOnlyCollection<RoomId> Rooms => s_rooms.Select(r => (RoomId)r).ToList();
    /// <summary>The safe rectangles: each with its area, its top left (X, Y) in world pixels and its size (W x H pixels).</summary>
    public IReadOnlyList<(AreaId Area, int X, int Y, int W, int H)> Rects => s_rects.Select(r => ((AreaId)r.Area, r.X, r.Y, r.W, r.H)).ToList();

    /// <summary>
    /// World position (x, y) where Link is now (his area or room) is in a safe zone: the room or the area is, or a
    /// rectangle of that area holds the point.
    /// </summary>
    public bool IsSafeAt(int x, int y)
    {
        if (WorldRegistry.Instance.IsIndoors)
            return s_rooms.Contains(WorldRegistry.Instance.RoomNumber);
        int area = WorldRegistry.Instance.Area is { } a0 ? (int)a0 : -1;
        if (s_areas.Contains(area))
            return true;
        foreach (var r in s_rects)
            if (r.Area == area && x >= r.X && x < r.X + r.W && y >= r.Y && y < r.Y + r.H)
                return true;
        return false;
    }
}
