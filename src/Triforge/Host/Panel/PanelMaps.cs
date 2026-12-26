using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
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

    /// <summary>
    /// A dungeon's floor. Of the game's dungeons, its picture as their map draws it (<paramref name="Tiles"/>, which it is made of)
    /// and the part of it any floor of the dungeon uses, in rooms; of the mods', its rooms alone.
    /// </summary>
    /// <param name="Floors">All the dungeon's floors, the lowest first.</param>
    /// <param name="Link">Where Link is on it (in rooms, from its left and its top); null: on another one.</param>
    public sealed record Plan(int Floor, int[] Floors, IReadOnlyList<PlanRoom> Rooms, (float X, float Y)? Link, ushort[] Tiles, Rectangle Part)
    {
        /// <summary>The next floor up (1) or down (-1); null: there is none.</summary>
        public int? Next(int way) => Array.IndexOf(Floors, Floor) + way is var i && i >= 0 && i < Floors.Length ? Floors[i] : null;
    }

    /// <summary>The dungeon Link is in, and its floor he is on; null when he is in none.</summary>
    public static (object Dungeon, int Floor)? InDungeon =>
        DungeonRegistry.Instance.CurrentMod is { } mod ? (mod, (sbyte)dung_cur_floor)
        : Messaging.InMappedDungeon ? ((int)cur_palace_index_x2, (sbyte)dung_cur_floor) : null;

    /// <summary>A floor of the dungeon Link is in (<see cref="InDungeon"/>).</summary>
    public static Plan DungeonFloor(int floor)
    {
        int on = (sbyte)dung_cur_floor;
        float inX = (link_x_coord & 0x1ff) / 512f, inY = (link_y_coord & 0x1ff) / 512f;
        if (DungeonRegistry.Instance.CurrentMod is { } mod)
        {
            // (as its own map lays them out: by their numbers, 16 by 16 a bank)
            static (int X, int Y) Place(int room) => ((room >> 8) * 16 + (room & 15), room >> 4 & 15);
            var floors = mod.MapRooms().Select(r => r.floor).Append(on).Distinct().Order().ToArray();
            var ids = mod.MapRooms().Where(r => r.floor == floor).Select(r => r.room);
            var there = (floor == on ? ids.Append(dungeon_room_index) : ids).Distinct().ToList();
            if (there.Count == 0)
                return new Plan(floor, floors, Array.Empty<PlanRoom>(), null, null, new Rectangle(0, 0, 5, 5));
            int left = there.Min(r => Place(r).X), top = there.Min(r => Place(r).Y);
            var part = new Rectangle(0, 0, Math.Max(5, there.Max(r => Place(r).X) - left + 1), Math.Max(5, there.Max(r => Place(r).Y) - top + 1));
            var (hx, hy) = Place(dungeon_room_index);
            return new Plan(floor, floors, there.Select(r => new PlanRoom(Place(r).X - left, Place(r).Y - top, mod.WasVisited(r) || floor == on && r == dungeon_room_index,
                mod.HasCompass && r == mod.BossRoomNumber)).ToList(), floor == on ? (hx - left + inX, hy - top + inY) : null, null, part);
        }
        var (low, high) = Messaging.DungeonFloors();
        var all = Enumerable.Range(low, high - low + 1).Append(on).Distinct().Order().ToArray();
        // the same part for every floor: they stay above one another as they change
        int x0 = 5, y0 = 5, x1 = 0, y1 = 0;
        foreach (int f in all)
        {
            var used = Messaging.DungeonFloorRooms(f);
            for (int i = 0; i < used.Length; i++)
                if (used[i] != Messaging.NoRoom)
                    (x0, y0, x1, y1) = (Math.Min(x0, i % 5), Math.Min(y0, i / 5), Math.Max(x1, i % 5 + 1), Math.Max(y1, i / 5 + 1));
        }
        var rooms = Messaging.DungeonFloorRooms(floor);
        int here = Array.IndexOf(rooms, Messaging.DungeonMapRoom());
        var boss = Messaging.DungeonBoss() is var (room, its) && its == floor && Array.IndexOf(rooms, room) is >= 0 and var at
            ? new[] { new PlanRoom(at % 5, at / 5, false, true) } : Array.Empty<PlanRoom>();
        return new Plan(floor, all, boss, floor == on && here >= 0 ? (here % 5 + inX, here / 5 + inY) : null, Messaging.DungeonFloorTiles(floor),
            x1 == 0 ? new Rectangle(0, 0, 5, 5) : new Rectangle(x0, y0, x1 - x0, y1 - y0));
    }
}
