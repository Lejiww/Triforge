using Triforge.Api;

/// <summary>The room Link is in as a number, for this project's own rooms, which it counts: -1 outdoors.</summary>
internal static class RoomNumbers
{
    public static int Now => Game.World.Room is RoomId room ? (int)room : -1;
}
