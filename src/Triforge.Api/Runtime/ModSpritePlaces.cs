using System.Collections.Generic;
using Triforge.Api;

namespace Triforge.Modding;

// The mods' own sprite types put at a place of an area (the game's overworld or a mod's world): spawned each time
// Link comes into the area (in a mod's world, then kept by the game's proximity loading as its own).
internal static class ModSpritePlaces
{
    private static readonly Dictionary<(ModWorld World, int Head), List<(int X, int Y, ModSpriteType Type)>> s_places = new();
    private static bool s_hooked;

    public static void Add(ModWorld world, int head, int x, int y, ModSpriteType type)
    {
        Hook();
        if (!s_places.TryGetValue((world, head), out var l)) s_places[(world, head)] = l = new();
        l.RemoveAll(p => p.X == x && p.Y == y);
        l.Add((x, y, type));
    }

    public static void Remove(ModWorld world, int head, int x, int y)
    {
        if (s_places.TryGetValue((world, head), out var l)) l.RemoveAll(p => p.X == x && p.Y == y);
    }

    public static IReadOnlyList<(int X, int Y, ModSpriteType Type)> Of(ModWorld world, int head) =>
        s_places.TryGetValue((world, head), out var l) ? l : (IReadOnlyList<(int, int, ModSpriteType)>)System.Array.Empty<(int, int, ModSpriteType)>();

    private static void Hook()
    {
        if (s_hooked) return;
        s_hooked = true;
        EventHub.Instance.World.AreaEntered.Subscribe(e =>
        {
            int cell = (int)e.Area.Id & 0x3f;
            int head = e.World != null ? e.World.Head[cell] : OverworldPlaces.AreaHead(GameData.Instance.Assets, cell);
            if (e.World == null) head |= (int)e.Area.Id & 0x40;
            if (!s_places.TryGetValue((e.World, head), out var l)) return;
            int ox = Triforge.ZeldaGame.Overworld.OffsetBaseX(head & 0xbf), oy = Triforge.ZeldaGame.Overworld.OffsetBaseY(head & 0xbf);
            foreach (var (x, y, type) in l)
                type.Spawn(ox + x * 16, oy + y * 16);
        });
    }
}
