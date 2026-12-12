using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The rooms as the engine keeps them, for a mod's own checks and logs (<see cref="RoomRegistry.Checks"/>): the door
/// slots, a room's frame, an arrival by a portal.
/// </summary>
public sealed class RoomChecks
{
    /// <summary>The one RoomChecks (<c>Game.World.Rooms</c> gives it).</summary>
    internal static readonly RoomChecks Instance = new();

    private RoomChecks() { }

    /// <summary>The door slots in use (the game's 16 and the ones past them).</summary>
    public int DoorSlotCount => DoorSlots.NextTwin;

    /// <summary>The slot paired with door slot <paramref name="slot"/> (its other side).</summary>
    public int DoorTwin(int slot) => DoorSlots.Twin[slot];

    /// <summary>The door slot of a doorway tile (position in the tile attributes, its attribute).</summary>
    public int DoorSlotAt(int position, int attribute) => DoorSlots.SlotAt(position, attribute);

    /// <summary>Link put in <paramref name="room"/> at (x, y) facing that way, as an arrival by a portal (a test of the room).</summary>
    public void TestArrive(RoomId room, int x, int y, Facing facing) => TestArrive((int)room, x, y, facing);
    internal void TestArrive(int room, int x, int y, Facing facing) => RoomFrame.TestArrive(room, x, y, (int)facing << 1);

    /// <summary>The room's frame as the engine knows it, in one line: its bounds, arrival quadrant and portals; null when it has none.</summary>
    public string FrameReport(RoomId room) => FrameReport((int)room);
    internal string FrameReport(int room)
    {
        if (!RoomFrame.Rooms.TryGetValue(room, out var s))
            return null;
        return $"bounds {s.Bounds} aq {s.ArrivalQuadrant} portals "
             + string.Join("; ", s.Portals.Select(q => $"{q.X},{q.Y} {q.W}x{q.H} out {q.Out} to {q.ToRoom:x4}"));
    }

}

// Game.World.Rooms: the room Link is in (its summary is with the class's main part).
public sealed partial class RoomRegistry
{
    /// <summary>The rooms as the engine keeps them: door slots, frames, test arrivals.</summary>
    public RoomChecks Checks => RoomChecks.Instance;

    /// <summary>The shutters of the room Link is in go up now, the game's own way (as a cleared room's).</summary>
    public void OpenShutters() => Triforge.ZeldaGame.Dungeon.Dung_TagRoutine_TrapdoorsUp();
}
