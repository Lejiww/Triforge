using Triforge.Api;

/// <summary>The room Link is in as a number, for this project's own rooms, which it counts: -1 outdoors.</summary>
internal static class RoomNumbers
{
    public static int Now => Game.World.Room is RoomId room ? (int)room : -1;

    /// <summary>An exit by its place in the list of all of them (the game's first), for tests that count them.</summary>
    public static Exit ExitAt(int index) => System.Linq.Enumerable.ElementAt(Game.World.Exits.All, index);
}
