using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Host.Panel;

/// <summary>
/// The maps of the panel beside the game: the game's own drawing of the world (a pixel for 16 of the world's), and the rooms of
/// the dungeon Link is in, known as its map (X) knows them.
/// </summary>
internal static class PanelMaps
{
    /// <summary>The world's side on its picture, in pixels.</summary>
    public const int WorldSide = 256;

    private const int kTiles = WorldSide / 8, kFrom = 16;   // (the world's tiles: the middle of the map's 64 x 64)

    private static readonly Ppu.ExtImage[] s_worlds = new Ppu.ExtImage[2];
    private static byte[] s_madeOf;

    /// <summary>The Light or the Dark World as the game's map draws it; null without the game's data.</summary>
    public static Ppu.ExtImage World(bool dark)
    {
        if (!ReferenceEquals(s_madeOf, Assets.g_asset_ptrs[Assets.kOverworldMapGfx_idx]))   // (other game data)
            (s_madeOf, s_worlds[0], s_worlds[1]) = (Assets.g_asset_ptrs[Assets.kOverworldMapGfx_idx], null, null);
        return s_worlds[dark ? 1 : 0] ??= Draw(dark);
    }

    private static Ppu.ExtImage Draw(bool dark)
    {
        byte[] graphics = Assets.GetOverworldMapGfx(), tiles = dark ? Assets.GetDarkOverworldTilemap() : Assets.GetLightOverworldTilemap();
        if (graphics == null || tiles == null)
            return null;
        // the light one: 64 x 64 tiles in four squares of 32 x 32; the dark one: the world's 32 x 32 alone
        int TileAt(int x, int y)
        {
            if (dark)
                return tiles[y * 32 + x];
            (x, y) = (x + kFrom, y + kFrom);
            return tiles[(y >> 5) * 0x800 + (x >> 5) * 0x400 + (y & 31) * 32 + (x & 31)];
        }
        var px = new ushort[WorldSide * WorldSide];
        for (int y = 0; y < WorldSide; y++)
            for (int x = 0; x < WorldSide; x++)
            {
                int color = graphics[TileAt(x >> 3, y >> 3) * 64 + (y & 7) * 8 + (x & 7)] & 0x7f;
                px[y * WorldSide + x] = (ushort)(Assets.GetAssetU16(Assets.kOverworldMapPaletteData_idx, (dark ? 0x80 : 0) + color) | 0x8000);
            }
        return new Ppu.ExtImage(WorldSide, WorldSide, px);
    }

    /// <summary>The world Link is in, and where he is on its picture (null: in none of its places): the door he went in by when he is indoors.</summary>
    public static (bool Dark, (float X, float Y)? At) Link()
    {
        if (ModWorldRegistry.Instance.Current is { } world)
            return world.GameMapAt is (int mx, int my, bool dark) ? (dark, (mx / 16f, my / 16f)) : ((savegame_is_darkworld & 0x40) != 0, null);
        var (x, y) = player_is_indoors != 0 ? (link_x_coord_exit, link_y_coord_exit)
            : overworld_screen_index >= 0x80 ? (link_x_coord_spexit, link_y_coord_spexit) : (link_x_coord, link_y_coord);
        (bool, (float, float)?) none = ((savegame_is_darkworld & 0x40) != 0, null);
        return x == 0 && y == 0 || x >= 4096 || y >= 4096 ? none : (none.Item1, ((x + 8) / 16f, (y + 8) / 16f));
    }

    /// <summary>A room on a floor's plan: its column and row there, whether Link was in it.</summary>
    public readonly record struct PlanRoom(int X, int Y, bool Visited, bool Boss);

    /// <summary>A dungeon's floor: its rooms, and where Link is on it (in rooms, from its left and its top).</summary>
    public sealed record Plan(int Floor, IReadOnlyList<PlanRoom> Rooms, (float X, float Y)? Link);

    /// <summary>The floor Link is on in a dungeon; null when he is in none.</summary>
    public static Plan DungeonFloor()
    {
        int floor = (sbyte)dung_cur_floor;
        float inX = (link_x_coord & 0x1ff) / 512f, inY = (link_y_coord & 0x1ff) / 512f;
        if (DungeonRegistry.Instance.CurrentMod is { } mod)
        {
            // (as its own map lays them out: by their numbers, 16 by 16 a bank)
            static (int X, int Y) Place(int room) => ((room >> 8) * 16 + (room & 15), room >> 4 & 15);
            var on = mod.MapRooms().Where(r => r.floor == floor).Select(r => r.room).Append(dungeon_room_index).Distinct().ToList();
            int left = on.Min(r => Place(r).X), top = on.Min(r => Place(r).Y);
            var (hx, hy) = Place(dungeon_room_index);
            return new Plan(floor, on.Select(r => new PlanRoom(Place(r).X - left, Place(r).Y - top, mod.WasVisited(r) || r == dungeon_room_index,
                mod.HasCompass && r == mod.BossRoomNumber)).ToList(), (hx - left + inX, hy - top + inY));
        }
        if (!Messaging.InMappedDungeon)
            return null;
        int here = Messaging.DungeonMapRoom();
        var boss = Messaging.DungeonBoss();
        var rooms = new List<PlanRoom>();
        (float, float)? link = null;
        var ids = Messaging.DungeonFloorRooms(floor);
        for (int i = 0; i < ids.Length; i++)
        {
            if (ids[i] == Messaging.NoRoom)
                continue;
            bool isHere = ids[i] == here, visited = isHere || (Get_save_dung_info(ids[i]) & 0xf) != 0;
            if (isHere)
                link = (i % 5 + inX, i / 5 + inY);
            bool isBoss = boss is var (room, on) && on == floor && room == ids[i];
            if (visited || isBoss || Messaging.HasDungeonMap)
                rooms.Add(new PlanRoom(i % 5, i / 5, visited, isBoss));
        }
        return new Plan(floor, rooms, link);
    }
}
