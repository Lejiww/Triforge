using System;
using System.Collections.Generic;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Modding;

/// <summary>
/// Link brought into a room onto a tile (the GD Editor's Test here, an event's Transfer): through an entrance placed
/// there, made like the game's own entrance into that room nearest the tile (its dungeon, its music, its floor), or like
/// a house's or a palace's for a room no entrance of the game leads to. The view on him as the game's own entrances set
/// it (the scroll and its thresholds; the camera's bounds for the part of the room he is in, by the room's layout).
/// </summary>
internal static class RoomArrival
{
    private static readonly Dictionary<int, EntranceId> s_made = new();

    /// <summary>The game's entrance into the room that puts Link nearest the tile, -1 when none leads there.</summary>
    public static int NearestEntrance(int room, int tx, int ty)
    {
        var entrances = Game.World.Entrances;
        var px = Game.Data.Assets.Get("kEntranceData_playerX");
        var py = Game.Data.Assets.Get("kEntranceData_playerY");
        int found = -1, best = int.MaxValue;
        for (int i = 0; i < entrances.Count; i++)
        {
            if (s_made.ContainsValue((EntranceId)i) || (int)entrances.RoomOf((EntranceId)i) != room || i * 2 + 1 >= px.Length) continue;
            int dx = (BitConverter.ToUInt16(px, i * 2) & 0x1ff) - tx * 16, dy = (BitConverter.ToUInt16(py, i * 2) & 0x1ff) - ty * 16;
            if (dx * dx + dy * dy < best) { best = dx * dx + dy * dy; found = i; }
        }
        return found;
    }

    /// <summary>The game dungeon a room of its own is in (its dungeon map's floors: kDungMap_FloorLayout), or -1.</summary>
    public static int GameDungeonOf(int room)
    {
        for (int d = 0; d < 14; d++)
        {
            var layout = Triforge.ZeldaGame.Assets.kDungMap_FloorLayout(d);
            for (int i = 0; i < layout.size; i++)
                if (layout.ptr[layout.offset + i] is var r && r != 0xf && r == room) return d;
        }
        return -1;
    }

    /// <summary>
    /// The game's entrance a room is entered like: one into the room, else the door of its game dungeon (Link comes
    /// from it: its set of tiles), else -1.
    /// </summary>
    public static int EntranceLike(int room)
    {
        var entrances = Game.World.Entrances;
        for (int i = 0; i < entrances.Count; i++)
            if ((int)entrances.RoomOf((EntranceId)i) == room && !s_made.ContainsValue((EntranceId)i)) return i;
        return DungeonDoor(room);
    }

    private static int DungeonDoor(int room)
    {
        int d = GameDungeonOf(room);
        if (d < 0) return -1;
        var palace = Game.Data.Assets.Get("kEntranceData_palace");
        for (int i = 0; i < palace.Length && i < Game.World.Entrances.Count; i++)
            if (palace[i] == d * 2) return i;
        return -1;
    }

    /// <summary>An entrance made for a room no entrance of the game leads to: like a house's (a made house or cave) or a palace's.</summary>
    public static EntranceId MakeFor(int room) =>
        !RoomBook.IsMade(room) && DungeonDoor(room) is >= 0 and var door
            ? Game.World.Entrances.AddLike((EntranceId)door, room)   // (a room of a game dungeon: as from its door - its tiles' set)
        : RoomBook.IsMade(room) && RoomBook.DungeonOf(room) == null
            ? Game.World.Entrances.AddLike(EntranceId.LinksHouse, room)
            : Game.World.Entrances.AddLike(EntranceId.DesertPalaceMain, room, RoomBook.DungeonOf(room)?.DungeonId);

    /// <summary>Link taken into a room onto a tile (16 pixels, his feet), now (indoors: at once; outdoors: through the iris).</summary>
    public static void Enter(int room, int tx, int ty)
    {
        bool own = false;
        if (!s_made.TryGetValue(room, out var e))
        {
            int like = NearestEntrance(room, tx, ty);
            own = like < 0;
            e = own ? MakeFor(room) : Game.World.Entrances.AddLike((EntranceId)like, room);
            s_made[room] = e;
        }
        Place((int)e, room, tx, ty, own || RoomBook.IsMade(room));
        Game.World.EnterEntrance(e);
    }

    /// <summary>An entrance's place set: Link on the tile, the view on him. Returns where Link and the view are (room pixels).</summary>
    public static (int Px, int Py, int Sx, int Sy) Place(int e, int room, int tx, int ty, bool floor)
    {
        int px = Math.Clamp(tx * 16, 16, 496 - 16), py = Math.Clamp(ty * 16 - 8, 24, 488 - 16);
        int rx = (room & 15) * 512, ry = (RoomStore.Grid(room) >> 4) * 512;
        int qx = px >= 256 ? 1 : 0, qy = py >= 256 ? 1 : 0;
        // the part of the room Link is in: whole width, whole height?
        int layout = (int)Game.World.Rooms[room].Definition.Layout & 7;
        bool fullX = layout is 4 or 7 || layout == 5 && qy == 1 || layout == 6 && qy == 0;
        bool fullY = layout is 1 or 7 || layout == 2 && qx == 1 || layout == 3 && qx == 0;
        int sx = Math.Clamp(px - 128, fullX ? 0 : qx * 256, fullX ? 256 : qx * 256);
        int sy = Math.Clamp(py - 112, fullY ? 0 : qy * 256, fullY ? 0x110 : qy * 256 + 0x10);
        // (the assets are copies: each one changed, then put back)
        void Put(string t, int i, int v, int n)
        {
            var a = Game.Data.Assets.Get("kEntranceData_" + t);
            a[e * n + i] = (byte)v;
            Game.Data.Assets.Replace("kEntranceData_" + t, a);
        }
        void W16(string t, int v) { Put(t, 0, v & 0xff, 2); Put(t, 1, v >> 8, 2); }
        void B(string t, int i, int v, int n = 1) => Put(t, i, v, n);
        W16("playerX", rx + px); W16("playerY", ry + py);
        W16("scrollX", rx + sx); W16("scrollY", ry + sy);
        W16("cameraX", sx + 0x7f); W16("cameraY", sy + 0x77);
        B("quadrant1", 0, (fullX ? 0x20 : 0) | (fullY ? 2 : 0));
        B("quadrant2", 0, qx << 4 | qy * 2);
        int hx = rx >> 8, hy = ry >> 8;
        int[] rel = { hy + qy, hy, hy + qy, hy + 1, hx + qx, hx, hx + qx, hx + 1 };
        for (int i = 0; i < 8; i++) B("relativeCoords", i, rel[i], 8);
        B("doorwayOrientation", 0, 0);
        if (floor) B("floor", 0, RoomBook.FloorOf(room));   // (a made room keeps its entrance's floor; one like the game's, the game's)
        return (px, py, sx, sy);
    }
}
