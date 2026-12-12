using Triforge.Presentation.Ui;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The map screen of a mod's dungeon, opened with X in it as the game's own dungeons open theirs: its floors, the
/// rooms Link has been in (and with the dungeon's map, all the rooms the mod gave it), where Link is, and with the
/// compass the boss's room and the rooms whose chests are not all open. Rooms are laid out as their ids place them
/// (16 by 16 a bank: neighbours are one apart across, 16 apart down).
/// </summary>
internal sealed class DungeonMapScreen : ModScreen
{
    private readonly ModDungeon _d;
    private readonly int[] _floors;
    private int _floor;

    private static readonly Color Visited = new(200, 192, 160), Known = new(88, 88, 104), Here = new(232, 200, 128),
        Wall = new(40, 40, 48);

    internal DungeonMapScreen(ModDungeon d)
    {
        _d = d;
        _floors = d.MapRooms().Select(r => r.floor).Append(CurrentFloor).Distinct().OrderByDescending(f => f).ToArray();
        _floor = Array.IndexOf(_floors, CurrentFloor);
    }

    private static int CurrentFloor => (sbyte)dung_cur_floor;

    private static string FloorName(int f) => f >= 0 ? EngineTexts.DungeonMapFloor.Format(f + 1) : EngineTexts.DungeonMapBasement.Format(-f);

    private int _time;   // the game is paused under the screen: its own clock for blinking

    public override void Update(ScreenInput input)
    {
        _time = input.Frame;
        if (input.IsPressed(Buttons.X | Buttons.B | Buttons.A | Buttons.Start))
            Close();
        if (input.IsRepeated(Buttons.Up) && _floor > 0)
            _floor--;
        if (input.IsRepeated(Buttons.Down) && _floor < _floors.Length - 1)
            _floor++;
    }

    public override void Draw(Canvas c)
    {
        int w = c.Width, h = c.Height, x0 = (w - 256) / 2;
        c.FillRect(0, 0, w, h, Canvas.Black);
        c.DrawBox(x0 + 8, 8, 30, (h - 16) / 8, Canvas.Gold);
        c.DrawText(x0 + 24, 20, (_d.Name ?? _d.Id).ToUpperInvariant(), Canvas.Gold);

        // Floors, the top one first; the one shown framed, Link's marked.
        for (int i = 0; i < _floors.Length; i++)
        {
            int y = 44 + i * 14;
            if (i == _floor)
                c.FillRect(x0 + 20, y - 3, 28, 13, Canvas.Grey);
            c.DrawText(x0 + 24, y, FloorName(_floors[i]), _floors[i] == CurrentFloor ? Canvas.Gold : Canvas.White);
        }

        int floor = _floors[_floor];
        var rooms = _d.MapRooms().Where(r => r.floor == floor).Select(r => r.room).Distinct().ToList();
        bool here = floor == CurrentFloor && WorldRegistry.Instance.IsIndoors;
        if (here && !rooms.Contains(dungeon_room_index))
            rooms.Add(dungeon_room_index);
        if (rooms.Count != 0)
        {
            // Grid places: banks side by side, 16 x 16 rooms each.
            static int Gx(int r) => (r >> 8) * 16 + (r & 15);
            static int Gy(int r) => (r >> 4) & 15;
            int minX = rooms.Min(Gx), maxX = rooms.Max(Gx), minY = rooms.Min(Gy), maxY = rooms.Max(Gy);
            int areaX = x0 + 64, areaY = 40, areaW = 256 - 64 - 20, areaH = h - 40 - 44;
            int cell = Math.Clamp(Math.Min(areaW / (maxX - minX + 1), areaH / (maxY - minY + 1)), 6, 24);
            int ox = areaX + (areaW - cell * (maxX - minX + 1)) / 2, oy = areaY + (areaH - cell * (maxY - minY + 1)) / 2;
            bool blink = (_time / 16 & 1) == 0;
            foreach (int r in rooms)
            {
                int rx = ox + (Gx(r) - minX) * cell, ry = oy + (Gy(r) - minY) * cell;
                c.FillRect(rx, ry, cell, cell, Wall);
                c.FillRect(rx + 1, ry + 1, cell - 2, cell - 2, _d.WasVisited(r) || r == dungeon_room_index ? Visited : Known);
                if (_d.HasCompass && r == _d.BossRoomNumber && blink)
                    DrawMark(c, rx + cell / 2, ry + cell / 2, Math.Max(2, cell / 4), Canvas.Red);
                else if (_d.HasCompass && ClosedChests(r) > 0)
                    c.FillRect(rx + cell / 2 - 1, ry + cell / 2 - 1, 3, 3, Canvas.Gold);
            }
            if (here && blink)
            {
                // Link in his room (a room is 512 x 512 pixels).
                int r = dungeon_room_index;
                int lx = ox + (Gx(r) - minX) * cell + (link_x_coord & 0x1ff) * cell / 512;
                int ly = oy + (Gy(r) - minY) * cell + (link_y_coord & 0x1ff) * cell / 512;
                c.FillRect(lx - 1, ly - 1, 4, 4, Canvas.Green);
            }
        }

        // What Link holds of the dungeon.
        int by = h - 36;
        c.DrawText(x0 + 24, by, EngineTexts.DungeonMapKeys.Format(_d.Keys), Canvas.White);
        c.DrawText(x0 + 80, by, _d.HasBigKey ? EngineTexts.DungeonMapBigKey : "", Canvas.Gold);
        c.DrawText(x0 + 144, by, _d.HasMap ? EngineTexts.DungeonMapMap : "", Canvas.White);
        c.DrawText(x0 + 176, by, _d.HasCompass ? EngineTexts.DungeonMapCompass : "", Canvas.White);
    }

    private static void DrawMark(Canvas c, int x, int y, int r, Color col)
    {
        for (int i = -r; i <= r; i++)
        {
            c.SetPixel(x + i, y + i, col);
            c.SetPixel(x + i, y - i, col);
            c.SetPixel(x + i + 1, y + i, col);
            c.SetPixel(x + i + 1, y - i, col);
        }
    }

    // Chests of a room not opened yet (the save word's bits 4-9 for the first 6, then the layer's own record).
    private static int ClosedChests(int room)
    {
        int n = RoomRegistry.Instance.Get(room).Chests.Count, closed = 0;
        ushort bits = room == dungeon_room_index ? (ushort)(dung_savegame_state_bits >> 4) : Get_save_dung_info(room);
        for (int i = 0; i < n; i++)
            if (i < 6 ? (bits & (0x10 << i)) == 0 : !RoomStore.ExtChestOpen(room, i))
                closed++;
        return closed;
    }

    /// <summary>X in a mod's dungeon (ModHost.Menus.ModDungeonMap).</summary>
    internal static void Open()
    {
        if (DungeonRegistry.Instance.CurrentMod is { } d && !ModScreens.Instance.IsOpen)
            ModScreens.Instance.Open(d.MapScreen?.Invoke() ?? new DungeonMapScreen(d));
    }
}
