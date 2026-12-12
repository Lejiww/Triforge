using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): a mod's room of any size and shape. For the game a room is 512 x 512 pixels, its view kept inside
/// its quadrants and left only by the room's edges (or stairs, holes, warps). A mod's room may say otherwise:
/// - its <see cref="Shape.Bounds"/>: the part of the room that is the room (a small room, a long hall...). The view
///   follows Link inside them, centred on them when they are smaller than the view; the game's camera does not run
///   there (<see cref="Camera"/>).
/// - its <see cref="Portal"/>s: ways out anywhere in its walls (a door of any place, any room size). Link walking out
///   through one (inside its rectangle, going its way) sees the screen fade out; the room it leads to loads as from an
///   entrance (module 06, which fades back in), Link standing at the portal's arrival point, facing its way, the view
///   placed for him (<see cref="AfterEntrance"/>).
/// Nothing here runs for the game's rooms nor for a mod's rooms without bounds or portals: every hook returns at once.
/// </summary>
public static class RoomFrame
{
    /// <summary>A way out of a room: its rectangle (room pixels), the way Link goes out (facing values 0 up, 2 down,
    /// 4 left, 6 right), the room it leads to and where Link stands there (room pixels: his top left), facing.</summary>
    public readonly record struct Portal(int X, int Y, int W, int H, int Out, int ToRoom, int ToX, int ToY, int Facing);

    public sealed class Shape
    {
        /// <summary>The room's own rectangle (room pixels), or null: the whole room.</summary>
        public (int X, int Y, int W, int H)? Bounds;
        public Portal[] Portals = Array.Empty<Portal>();
        /// <summary>Doorways of the game's look drawn anywhere: wall side, top left 8-pixel tile.</summary>
        public (int Side, int X, int Y)[] Doorways = Array.Empty<(int, int, int)>();
        /// <summary>The quadrant Link comes into by stairs (0-3), null: where the stairs put him. Set, the room's
        /// camera also follows its own layout's split whatever entrance led in.</summary>
        public int? ArrivalQuadrant;
    }

    /// <summary>
    /// Right after a room is loaded by stairs (fat, straight or spiral): Link moved into the room's arrival quadrant,
    /// at the same place within it, the view and the camera's quadrant bounds moved by as much (as the game's own
    /// quadrant changes do); the stairs' transition then fits the camera to the layout (Dungeon_AdjustForRoomLayout).
    /// </summary>
    public static void StairsArrival()
    {
        if (Rooms.Count == 0 || !Rooms.TryGetValue(dungeon_room_index, out var s) || s.ArrivalQuadrant is not int q) return;
        int dx = ((q & 1) - link_quadrant_x) * 0x100, dy = ((q >> 1) - link_quadrant_y / 2) * 0x100;
        if (dx == 0 && dy == 0) return;
        link_x_coord = (ushort)(link_x_coord + dx);
        link_y_coord = (ushort)(link_y_coord + dy);
        link_quadrant_x = (byte)(q & 1);
        link_quadrant_y = (byte)(q >> 1 << 1);
        var rx = room_bounds_x; rx.a0 = (ushort)(rx.a0 + dx); rx.a1 = (ushort)(rx.a1 + dx); room_bounds_x = rx;
        var ry = room_bounds_y; ry.a0 = (ushort)(ry.a0 + dy); ry.a1 = (ushort)(ry.a1 + dy); room_bounds_y = ry;
        BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + dx); BG1HOFS_copy2 = (ushort)(BG1HOFS_copy2 + dx);
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + dy); BG1VOFS_copy2 = (ushort)(BG1VOFS_copy2 + dy);
        camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_low + dx);
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_hi + dx);
        camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_low + dy);
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_hi + dy);
        Dungeon.Dungeon_AdjustQuadrant();   // (the stairs' transition fits the camera to the layout itself)
    }

    /// <summary>At the end of Dungeon_LoadRoom: the room's doorways drawn into its tilemap.</summary>
    public static void AfterLoadRoom()
    {
        Rooms.TryGetValue(dungeon_room_index, out var s);
        // a mod's room keeps the camera's split of its own layout whatever entrance led in (the entrance copied may come
        // from a room of another layout: entrance 9's full-height split in a tower room of four quarters made an inner
        // door's quadrant transition land Link a page too high; DoorWalk, run 1432718272 floor 1); a room with its own
        // bounds keeps them (only as an entrance is read: module 06; the game's own transitions fit the camera themselves)
        if (main_module_index == 6 && !RoomStore.IsGameRoom(dungeon_room_index) && DungBigRoom.Of(dungeon_room_index) == null && (s == null || s.ArrivalQuadrant != null || s.Bounds == null))
        {
            // (fitted again now its header is read: AfterEntrance ran before, on the last room's layout)
            FitQuadrantCamera();
            SnapQuadrant();
        }
        if (s == null) return;
        foreach (var (side, x, y) in s.Doorways) Dungeon.RoomDraw_ModDoorway(side, x, y);
    }

    /// <summary>
    /// After the doors' attributes (Dungeon_LoadDoorAttribute): each doorway drawn anywhere gets the passage a door of the
    /// game has there - its middle walkable - since no door object sets it (its tiles' own behaviors are the frame's:
    /// a doorway on a left or right wall was otherwise a wall Link stopped at).
    /// Up / down: 4 tiles wide, the middle 2 open on its 3 rows; left / right: 3 tiles wide, the middle 2 rows open.
    /// </summary>
    public static void DoorwayAttributes()
    {
        if (Rooms.Count == 0 || !Rooms.TryGetValue(dungeon_room_index, out var s)) return;
        foreach (var (side, x, y) in s.Doorways)
        {
            if (side <= 1)
            {
                for (int r = 0; r < 3; r++)
                    for (int c = 1; c <= 2; c++) Put(x + c, y + r);
            }
            else
            {
                for (int r = 1; r <= 2; r++)
                    for (int c = 0; c < 3; c++) Put(x + c, y + r);
            }
        }
        static void Put(int tx, int ty)
        {
            if (tx is < 0 or > 63 || ty is < 0 or > 63) return;
            Set_dung_bg2_attr_table(ty * 64 + tx, 0);
            Set_dung_bg1_attr_table(ty * 64 + tx, 0);   // (a room whose second layer collides: free there too)
        }
    }

    /// <summary>The mods' rooms that have bounds or portals (Api.ModRooms.Set keeps it).</summary>
    public static readonly Dictionary<int, Shape> Rooms = new();

    /// <summary>An entrance into a room, made by the mods' layer (Modding: Game.Entrances.AddLike), kept per room.</summary>
    public static Func<int, int> EntranceInto;

    /// <summary>The view's top rows the HUD covers (its hearts, items and counters).</summary>
    private const int HudHeight = 40;

    private static int s_fading = -1;      // frames of the fade out, -1: none
    private static Portal s_going;
    private static bool s_arriving, s_fadingIn, s_testArrival;

    private static Shape Current => main_module_index is 7 or 6 && Rooms.Count > 0 && Rooms.TryGetValue(dungeon_room_index, out var s) ? s : null;

    /// <summary>
    /// At the top of the dungeon's module (07): a portal walked through fades the screen out (the room stands still),
    /// then the next room loads. True while it runs (the module does nothing else this frame).
    /// </summary>
    public static bool Run()
    {
        if (s_fadingIn)
        {
            // come in by a portal: the screen fades back in (not the iris of a way in from outside, module 07's 0F)
            if (submodule_index != 15) { s_fadingIn = false; return false; }
            INIDISP_copy = (byte)(INIDISP_copy & 0xf0 | Math.Min(15, (INIDISP_copy & 0xf) + 2));
            Sprite.Sprite_Main();
            Player.Link_HandleMovingAnimation_FullLongEntry();
            PlayerOam.LinkOam_Main();
            if ((INIDISP_copy & 0xf) < 15) return true;
            s_fadingIn = false;
            submodule_index = 0;
            subsubmodule_index = 0;
            if (queued_music_control != 0xff) music_control = queued_music_control;
            return true;
        }
        if (s_fading < 0)
        {
            if (Rooms.Count == 0 || submodule_index != 0 || link_player_handler_state != 0 || DungBigRoom.Active) return false;
            var s = Current;
            if (s == null || s.Portals.Length == 0) return false;
            NudgeIntoDoorways(s);
            int rx = (link_x_coord & 0x1ff) + 8, ry = (link_y_coord & 0x1ff) + 12;   // Link's body
            foreach (var p in s.Portals)
            {
                if (rx < p.X || rx >= p.X + p.W || ry < p.Y || ry >= p.Y + p.H) continue;
                bool going = p.Out switch
                {
                    0 => (sbyte)link_y_vel < 0, 2 => (sbyte)link_y_vel > 0,
                    4 => (sbyte)link_x_vel < 0, _ => (sbyte)link_x_vel > 0,
                };
                if (!going || EntranceInto == null) continue;
                s_going = p;
                s_fading = 0;
                break;
            }
            if (s_fading < 0) return false;
        }
        // the screen fades out, two steps a frame (as the game's own fades), Link and the room still
        s_fading++;
        int b = INIDISP_copy & 0xf;
        if (b > 0)
        {
            INIDISP_copy = (byte)(INIDISP_copy & 0xf0 | Math.Max(0, b - 2));
            return true;
        }
        // dark: the room it leads to, loaded as from an entrance (module 06 fades in)
        s_fading = -1;
        s_arriving = true;
        int e = EntranceInto(s_going.ToRoom);
        which_entrance = (byte)e;
        RoomStore.EntranceHi = e >> 8;
        link_auxiliary_state = 0;
        link_incapacitated_timer = 0;
        main_module_index = 6;
        submodule_index = 0;
        subsubmodule_index = 0;
        return true;
    }

    /// <summary>Tests: Link taken into a room at a place (room pixels) as a portal takes him (the screen fades, the room
    /// loads, his quadrant and camera fitted); from the dungeon's module only.</summary>
    public static void TestArrive(int room, int x, int y, int facing)
    {
        s_going = new Portal(0, 0, 0, 0, 0, room, x, y, facing);
        s_fading = 0;
        s_testArrival = true;
    }

    /// <summary>
    /// Link pushing into a doorway drawn anywhere a little off its opening slides toward it, a pixel a frame, as the game's
    /// own doors guide him (their frames' corners do it): within 10 pixels of its middle, at its mouth, walking at it.
    /// </summary>
    private static void NudgeIntoDoorways(Shape s)
    {
        int lx = link_x_coord & 0x1ff, ly = link_y_coord & 0x1ff;
        foreach (var (side, tx, ty) in s.Doorways)
        {
            if (side >= 2)
            {
                // left / right: the opening is rows ty+1..ty+2; Link's top left y fits it at ty*8 + 4
                int want = ty * 8 + 4, mouth = side == 2 ? tx * 8 + 24 : tx * 8 - 16;
                bool pushing = side == 2 ? (sbyte)link_x_vel < 0 : (sbyte)link_x_vel > 0;
                if (!pushing || Math.Abs(lx - mouth) > 12 || Math.Abs(ly - want) > 10 || ly == want) continue;
                link_y_coord = (ushort)(link_y_coord + Math.Sign(want - ly));
            }
            else
            {
                // up / down: the opening is columns tx+1..tx+2; Link's top left x fits it at tx*8 + 8
                int want = tx * 8 + 8, mouth = side == 0 ? ty * 8 + 24 : ty * 8 - 24;
                bool pushing = side == 0 ? (sbyte)link_y_vel < 0 : (sbyte)link_y_vel > 0;
                if (!pushing || Math.Abs(ly - mouth) > 12 || Math.Abs(lx - want) > 10 || lx == want) continue;
                link_x_coord = (ushort)(link_x_coord + Math.Sign(want - lx));
            }
        }
    }

    /// <summary>Module 06, right after the entrance is read: Link at the portal's arrival point, the view for him.</summary>
    public static void AfterEntrance()
    {
        if (!s_arriving) return;
        s_arriving = false;
        s_fadingIn = true;
        var p = s_going;
        int bx = link_x_coord & ~0x1ff, by = link_y_coord & ~0x1ff;   // the room's top left (the entrance put Link in it)
        link_x_coord = (ushort)(bx + p.ToX);
        link_y_coord = (ushort)(by + p.ToY);
        link_direction_facing = (byte)p.Facing;
        link_x_vel = link_y_vel = 0;   // (not walking on by the last room's step: a portal at his arrival is not taken at once)
        // his last safe place is here (the page he is on: a page of the last room's left there reads as a change of
        // page every frame - the game's doorway and camera code then hold him still; DoorWalk, run 7 floor 62)
        link_y_coord_safe_return_lo = (byte)link_y_coord; link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
        link_x_coord_safe_return_lo = (byte)link_x_coord; link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
        byte_7E0316 = byte_7E0317 = 0;   // (the last room's layer-2 walls round him: a moving floor's room held him still)
        link_quadrant_x = (byte)((p.ToX >> 8) & 1);
        link_quadrant_y = (byte)(((p.ToY >> 8) & 1) << 1);   // (the game counts it 0 or 2)
        is_standing_in_doorway = 0;
        // a room with the game's quadrant camera (an arrival quadrant): its camera bounds for Link's quadrant, the view
        // on him inside his layout block
        // (a test's arrival in a room with neither: the game's quadrant camera, as its own doors bring him in)
        bool test = s_testArrival; s_testArrival = false;
        bool has = Rooms.TryGetValue(dungeon_room_index, out var qs);
        if (has && qs.ArrivalQuadrant != null || test && (!has || qs.Bounds == null))
        {
            FitQuadrantCamera();
            SnapQuadrant();
            return;
        }
        // the view of a room come into by a portal is this one's from now on (the entrance's quadrant bounds are not
        // where Link stands): a room without bounds gets the whole room as its bounds
        if (!Rooms.TryGetValue(dungeon_room_index, out var s))
            Rooms[dungeon_room_index] = s = new Shape { Bounds = (0, 0, 512, 512) };
        s.Bounds ??= (0, 0, 512, 512);
        Snap(s);
    }

    // the view on Link inside his quadrant's layout block (FitQuadrantCamera's split)
    private static void SnapQuadrant()
    {
        int qx0 = (link_x_coord & 0x1ff) >> 8, qy0 = (link_y_coord & 0x1ff) >> 8;
        int bw = quadrant_fullsize_x == 2 ? 512 : 256, bh = quadrant_fullsize_y == 2 ? 512 : 256;
        Snap(new Shape { Bounds = (bw == 512 ? 0 : qx0 * 256, bh == 512 ? 0 : qy0 * 256, bw, bh) }, true);
    }

    /// <summary>
    /// A room with the game's quadrant camera come in by an entrance or a portal: its layout's split for Link's
    /// quadrant, and the camera's bounds written as the game's entrances write them (entrances 9, 10: a = the
    /// quadrant's page, b = the room's first page to the next), not the copied entrance's (a room of another layout).
    /// </summary>
    private static void FitQuadrantCamera()
    {
        link_quadrant_x = (byte)((link_x_coord >> 8) & 1);
        link_quadrant_y = (byte)(((link_y_coord >> 8) & 1) << 1);
        Dungeon.Dungeon_AdjustForRoomLayout();
        int bx = link_x_coord & ~0x1ff, by = link_y_coord & ~0x1ff;
        int ax = bx + link_quadrant_x * 0x100, ay = by + link_quadrant_y / 2 * 0x100;
        var rx = room_bounds_x; rx.a0 = (ushort)ax; rx.a1 = (ushort)ax; rx.b0 = (ushort)bx; rx.b1 = (ushort)(bx + 0x100); room_bounds_x = rx;
        // (y: the game keeps 16 px more below, a1 = a0 + 0x10, b1 = b0 + 0x110: room 0x104 as file 1 starts)
        var ry = room_bounds_y; ry.a0 = (ushort)ay; ry.a1 = (ushort)(ay + 0x10); ry.b0 = (ushort)by; ry.b1 = (ushort)(by + 0x110); room_bounds_y = ry;
    }

    /// <summary>
    /// The camera of a room with bounds (at the top of Dungeon_HandleCamera): the view on Link, kept inside the
    /// bounds, centred on them where they are narrower or lower than the view. True when it did it.
    /// </summary>
    public static bool Camera()
    {
        if (Rooms.Count == 0 || DungBigRoom.Active) return false;
        var s = Current;
        if (s?.Bounds == null) return false;
        Snap(s);
        return true;
    }

    // the view placed for Link in the room's bounds (or the whole room), the game's camera values moved along
    private static void Snap(Shape s, bool quadrant = false)
    {
        var (x0, y0, w, h) = s?.Bounds ?? (0, 0, 512, 512);
        int bx = link_x_coord & ~0x1ff, by = link_y_coord & ~0x1ff;
        int z = (allow_scroll_z != 0 && link_z_coord != 0xffff) ? (short)link_z_coord : 0;
        int lx = (link_x_coord & 0x1ff) + 8, ly = ((link_y_coord - z) & 0x1ff) + 12;
        int tx = w <= 256 ? x0 + w / 2 - 128 : Math.Clamp(lx - 128, x0, x0 + w - 256);
        // the HUD hides the view's top: a room's top wall may come down under it, a small room centred below it
        // (the game's quadrant camera never shows above its block: the view within it, as the game's doors leave it)
        // (the quadrant camera's own range: its bounds' a1 / b1 = 16 px past a0 / b0 + 0x100, FitQuadrantCamera; a view
        // put past it is never stopped again - the C stops it at the bound exactly - and follows Link into the next
        // quadrant, whose transition then lands him a page off: DoorWalk, run 1432718272 floor 1)
        int ty = quadrant ? Math.Clamp(ly - 112, y0, Math.Max(y0, y0 + h - 240))
               : h + HudHeight <= 224 ? y0 + h / 2 - (HudHeight + (224 - HudHeight) / 2)
               : Math.Clamp(ly - 112, y0 - HudHeight, Math.Max(y0 - HudHeight, y0 + h - 224));
        int dx = bx + tx - BG2HOFS_copy2, dy = by + ty - BG2VOFS_copy2;
        if (dx == 0 && dy == 0) return;
        BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + dx);
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + dy);
        camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_low + dx);
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low + 2);
        camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_low + dy);
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low + 2);
        if (dung_hdr_bg2_properties is 0 or 2 or 3 or 4 or >= 6)
        {
            BG1HOFS_copy2 = BG2HOFS_copy2;
            BG1VOFS_copy2 = BG2VOFS_copy2;
        }
        else
        {
            BG1HOFS_copy2 = (ushort)(BG1HOFS_copy2 + dx / 2);   // (the far layer moves half as much, as the game's)
            BG1VOFS_copy2 = (ushort)(BG1VOFS_copy2 + dy / 2);
        }
        if (main_module_index == 6)
        {
            BG1HOFS_copy = BG1HOFS_copy2; BG2HOFS_copy = BG2HOFS_copy2;
            BG1VOFS_copy = BG1VOFS_copy2; BG2VOFS_copy = BG2VOFS_copy2;
        }
    }
}
