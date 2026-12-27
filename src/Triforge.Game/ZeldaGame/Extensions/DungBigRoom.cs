using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: a mod's big room, a rectangle of W x H of its rooms (ids on the bank's 16 x 16 grid: +1 across, +16 down)
/// played as one room. A room is 512 x 512 pixels for the game (dung_bg1 / dung_bg2 64 x 64 words, their attribute
/// tables, 6-bit object and 5-bit sprite places, masks 0x1f8 / 0x1ff everywhere), so each part stays an ordinary
/// room in WRAM and only one part (the current room) is there at a time; the engine makes the rest seamless:
/// - <see cref="Activate"/> (first frame of play in a part): every other part is decoded once (Dungeon_LoadRoom and
///   its attribute table on a copy of WRAM) and its live room state kept here (<see cref="kPartRam"/>: tilemaps,
///   attribute tables, the room's object / door / torch / chest / stairs lists and counts, header values, tag
///   state), the camera's bounds become the whole rectangle (quadrants full size, the scroll triggers in the
///   rectangle's frame: <see cref="CamX"/> / <see cref="CamY"/>), and the other parts' sprites are loaded in extra
///   sprite slots run by the game's code, at their world places.
/// - <see cref="Swap"/>: the current room becomes another part: the part left has its live state saved here (as a
///   transition saves the room, Dung_SaveDataForCurrentRoom, and every WRAM value of its life), the part entered
///   gets its own saved state back (never decoded again while Link stays in the big room: pushed blocks, lit
///   torches, opened doors and chests, lifted pots stay as they are), without fade or scroll; sprites stay.
/// - Which part is current (<see cref="FocusPart"/>): the one Link's center is in, but the part of the object he
///   faces when that object is in another part (a chest, pot, block, key door, torch past a seam), so the game's
///   code acts on the part the object belongs to; never while a block is moving or a wall is exploding. A torch lit
///   from afar is done in its own part (<see cref="FocusOnAttr"/>), a wall blown up too (<see cref="FocusOnBlasted"/>),
///   a block pushed across a seam lands in the part past it (<see cref="BlockLandsInOtherPart"/>). Every other part's
///   room tags and torch timers run each frame too (<see cref="RunOtherParts"/>); the lit torches' count (the light of
///   a dark room) is the big room's.
/// - A sprite loaded from a part's list, and what is born from it, runs with its own part's number and flags (a key
///   taken, a heart piece, a boss beaten: <see cref="BeginSprite"/>); a switch held by a statue or by the block of
///   Somaria is the switch of the part it is in (<see cref="BeginShot"/>); a floor tile that a sprite takes away or
///   lays goes into the part it is in (<see cref="PutBlock"/>). A part's overlords run while Link is in it
///   (<see cref="BeginOverlord"/>), its boss waits until he comes (<see cref="Asleep"/>), as in a room of their own.
/// - The picture: the PPU takes the tilemap entries of the other parts from their kept state (<see cref="TileAt"/>);
///   tile lookups past the current part read their attribute tables (<see cref="TryAttr"/>).
/// - Exits on the rectangle's outer edges, stairs and warp tiles are the game's: the view first glides inside the
///   part Link leaves from (<see cref="GlideBeforeExit"/>), then <see cref="Deactivate"/> gives back the part's own
///   bounds, quadrants and scroll triggers, so the game's transition starts from an ordinary room (stairs, warps,
///   falls: when the next room is loaded, <see cref="BeforeLoadRoom"/>).
/// Nothing here runs without a mod's big room: every hook returns at once (no state, no WRAM change).
/// </summary>
public static class DungBigRoom
{
    // Every part of every big room -> (top left, width, height).
    private static readonly Dictionary<int, (int head, int w, int h)> s_defs = new();

    private static bool s_active, s_decoding, s_uploadPending;
    private static int s_head, s_w, s_h, s_x0, s_y0;
    // The room (part) in WRAM now.
    private static int s_cur;
    // Each part's live state: a WRAM image (only kPartRam's ranges are used), and the port's own per-room lists.
    private static byte[][] s_ram = Array.Empty<byte[]>();
    private static int[][] s_travelHi = Array.Empty<int[]>();
    private static List<ushort>[] s_chests = Array.Empty<List<ushort>>();
    private static byte[][] s_doorSlots = Array.Empty<byte[]>();   // DoorSlots (a mod's room's door slots 16+)
    // The room (part) each sprite slot loaded from a part's list belongs to (death flags, leaving).
    private static readonly Dictionary<int, int> s_slotRoom = new();
    // The same for a sprite one of them put in the game (what an enemy drops, a boss's parts): Spawned.
    private static readonly Dictionary<int, int> s_born = new();
    // The same for the overlords (a room's spawner, its falling tiles, its moving floor), -1: none.
    private static readonly int[] s_overlordRoom = { -1, -1, -1, -1, -1, -1, -1, -1 };
    // The parts Link has been in (by index): the boss of another waits for him (Asleep).
    private static bool[] s_visited = Array.Empty<bool>();

    private const int kPartRamSize = 0x14000;

    /// <summary>
    /// The WRAM a room's life lives in (address, length): what Dungeon_LoadRoom / Dungeon_LoadAttributeTable build
    /// and the game changes while Link is in the room (the RAM map's current-room values).
    /// </summary>
    private static readonly (int adr, int len)[] kPartRam =
    {
        (0x2000, 0x4000),    // dung_bg2, dung_bg1
        (0x12000, 0x2000),   // dung_bg2_attr_table, dung_bg1_attr_table
        (0xA4, 1),           // dung_cur_floor
        (0xAD, 3),           // dung_hdr_collision_2, dung_hdr_tag[2]
        (0x400, 4),          // dung_door_opened, dung_savegame_state_bits
        (0x408, 2),          // dung_quadrants_visited
        (0x40E, 2),          // dung_layout_and_starting_quadrant
        (0x414, 2),          // dung_hdr_bg2_properties
        (0x41A, 0xC),        // dung_floor_move_flags, dung_some_subpixel, moving_wall_var2, word_7E0420, dung_floor_x/y_offs
        (0x428, 0xC),        // dung_hdr_collision_2_mirror .. dung_num_star_shaped_switches
        (0x436, 0x14),       // invisible_door_dir_and_index_x2, the stairs counts .. kind_of_in_room_staircase
        (0x44E, 0xC),        // toggle floor / palace counts, blast walls, hdr_dungeon_dark_with_lantern
                             // (dung_num_lit_torches: one count for the whole big room, the light is the room's)
        (0x460, 2),          // dung_cur_door_idx
        (0x466, 0xE),        // related_to_trapdoors_somehow, dung_flag_trapdoors_down, filler tiles, dung_hdr_collision, watergate
        (0x478, 2),          // dung_index_of_torches_start
        (0x47E, 8),          // the wall spiral stairs counts
        (0x490, 2),          // dung_floor_1_filler_tiles
        (0x496, 0xA),        // chests, big key locks, stairs counts
        (0x4A2, 8),          // straight stairs counts
        (0x4AE, 4),          // dung_num_inroom_upsouth_stairs_water, dung_unk5
        (0x4B8, 4),          // big_key_door_message_triggered, dung_overlay_to_load
        (0x4F0, 0x110),      // dung_torch_timers .. index_of_changable_dungeon_objs (the room's misc objects)
        (0x63C, 2),          // dung_hdr_hole_teleporter_plane, dung_hdr_staircase_plane
        (0x641, 2),          // dung_flag_movable_block_was_pushed, dung_flag_statechange_waterpuzzle
        (0x646, 1),          // dung_flag_somaria_block_switch
        (0x680, 0x16),       // water_hdma_var0-5, dung_door_opened_incl_adjacent, dung_cur_door_pos, door animation, dung_which_key_x2
        (0x698, 2),          // big_rock_starting_address
        (0x6A0, 0x60),       // star switches, stairs tables, toggle floor / palace places, dung_chest_locations
        (0x1980, 0x80),      // door_type_and_slot, dung_door_tilemap_address, dung_door_direction, exit doors
        (0xC000, 7),         // dung_hdr_travel_destinations, dung_want_lights_out(_copy)
        // Since 1.0.6 (state version -4), kNewPartRanges of them:
        (0x3F4, 1),          // dung_unk6: the places where the block of Somaria becomes a platform
        (0x44A, 2),          // kind_of_in_room_staircase
        (0x47C, 2),          // word_7E047C: the water face
        (0x4BC, 1),          // byte_7E04BC: the star tiles turned over (their picture: UploadTilemaps, TileAt)
        (0x63E, 3),          // dung_hdr_staircase_plane[1..3]
        (0xB9B, 1),          // byte_7E0B9B: the room's keys, heart pieces and dash items counted so far
        (0xFB3, 1),          // sort_sprites_setting
    };
    private const int kNewPartRanges = 7;

    /// <summary>An extra sprite slot for one of the game's sprites (run by the game's code), -1 when none is free.</summary>
    public static Func<int> AllocExtSlot;
    /// <summary>A part's attribute table was just built in WRAM (room id): the mods' tile behaviors go over it.</summary>
    public static Action<int> AttributesLoaded;

    // ---- Definitions (Game.Rooms.SetBigRoom) ----

    /// <summary>
    /// Makes rooms head .. head + (w - 1) + (h - 1) * 16 one big room (w = h = 1: no big room there); with
    /// <paramref name="openSeams"/> its parts' inner sides are opened by the room data (Game.Rooms) and their outer walls
    /// are made to go on across the seams here (<see cref="AfterLoadRoom"/>).
    /// </summary>
    public static void Define(int head, int w, int h, bool openSeams = false)
    {
        foreach (int r in PartsOf(head, w, h))
            if (s_defs.TryGetValue(r, out var old))
                foreach (int o in PartsOf(old.head, old.w, old.h))
                {
                    s_defs.Remove(o);
                    s_open.Remove(o);
                }
        if (w * h > 1)
            for (int dy = 0; dy < h; dy++)
                for (int dx = 0; dx < w; dx++)
                {
                    int r = head + dx + dy * 16;
                    s_defs[r] = (head, w, h);
                    if (openSeams)
                        s_open[r] = (dx > 0 ? 1 : 0) | (dx < w - 1 ? 2 : 0) | (dy > 0 ? 4 : 0) | (dy < h - 1 ? 8 : 0);
                }
    }

    // Parts whose inner sides the engine opened (sides: 1 left, 2 right, 4 top, 8 bottom).
    private static readonly Dictionary<int, int> s_open = new();

    /// <summary>
    /// End of Dungeon_LoadRoom: in a part whose inner sides were opened (floor over the layout's walls), the outer
    /// walls stop at the seam with the layout's corner gone: the 8 x 8 tiles where an outer wall meets an opened side
    /// are drawn again from a straight piece of the same wall (20 tiles along it, between the doors' places), on both
    /// layers, before the attribute table is made from the tiles.
    /// </summary>
    public static void AfterLoadRoom()
    {
        if (s_open.Count == 0 || !s_open.TryGetValue(dungeon_room_index, out int open))
            return;
        var d = s_defs[dungeon_room_index];
        int dx = ((dungeon_room_index & 15) - (d.head & 15)), dy = ((dungeon_room_index >> 4 & 15) - (d.head >> 4 & 15));
        int outer = (dx == 0 ? 1 : 0) | (dx == d.w - 1 ? 2 : 0) | (dy == 0 ? 4 : 0) | (dy == d.h - 1 ? 8 : 0);
        // Along the top / bottom wall: columns 0-7 from 20-27, 56-63 from 36-43; along the side walls the same in rows.
        for (int wall = 4; wall <= 8; wall += 4)
        {
            if ((outer & wall) == 0)
                continue;
            int r0 = wall == 4 ? 0 : 56;
            if ((open & 1) != 0) CopyTiles(20, r0, 0, r0);
            if ((open & 2) != 0) CopyTiles(36, r0, 56, r0);
        }
        for (int wall = 1; wall <= 2; wall++)
        {
            if ((outer & wall) == 0)
                continue;
            int c0 = wall == 1 ? 0 : 56;
            if ((open & 4) != 0) CopyTiles(c0, 20, c0, 0);
            if ((open & 8) != 0) CopyTiles(c0, 36, c0, 56);
        }
    }

    // 8 x 8 tiles of dung_bg2 and dung_bg1 from (sx, sy) to (tx, ty).
    private static void CopyTiles(int sx, int sy, int tx, int ty)
    {
        for (int layer = 0x2000; layer <= 0x4000; layer += 0x2000)
            for (int r = 0; r < 8; r++)
                Buffer.BlockCopy(g_ram, layer + ((sy + r) * 64 + sx) * 2, g_ram, layer + ((ty + r) * 64 + tx) * 2, 16);
    }

    /// <summary>The big room this room is a part of, null when none.</summary>
    public static (int head, int w, int h)? Of(int room) => s_defs.TryGetValue(room, out var d) ? d : null;

    /// <summary>Both rooms are parts of the same big room.</summary>
    public static bool SameBigRoom(int a, int b) =>
        s_defs.TryGetValue(a, out var da) && s_defs.TryGetValue(b, out var db) && da.head == db.head;

    private static IEnumerable<int> PartsOf(int head, int w, int h)
    {
        for (int dy = 0; dy < h; dy++)
            for (int dx = 0; dx < w; dx++)
                yield return head + dx + dy * 16;
    }

    /// <summary>Link is in a big room (its parts are decoded, the camera spans it).</summary>
    public static bool Active => s_active;
    public static int Head => s_head;
    public static int Width => s_w;
    public static int Height => s_h;
    /// <summary>The rectangle's top left in world pixels.</summary>
    public static int X0 => s_x0;
    public static int Y0 => s_y0;

    private static int PartRoom(int dx, int dy) => s_head + dx + dy * 16;
    private static int PartIndex(int room) => ((room >> 4 & 15) - (s_head >> 4 & 15)) * s_w + (room & 15) - (s_head & 15);
    private static int IndexRoom(int i) => PartRoom(i % s_w, i / s_w);
    private static int PartX(int room) => s_x0 + ((room & 15) - (s_head & 15)) * 0x200;
    private static int PartY(int room) => s_y0 + ((room >> 4 & 15) - (s_head >> 4 & 15)) * 0x200;

    /// <summary>The part index at world pixel (wx, wy), -1 outside the rectangle.</summary>
    private static int PartAt(int wx, int wy)
    {
        int rx = wx - s_x0, ry = wy - s_y0;
        if (rx < 0 || ry < 0 || rx >= s_w * 0x200 || ry >= s_h * 0x200)
            return -1;
        return (ry >> 9) * s_w + (rx >> 9);
    }

    // The part (room id) Link's center is in, the nearest one when he is past the rectangle.
    private static int LinkPart()
    {
        int dx = Math.Clamp((link_x_coord + 8 - s_x0) >> 9, 0, s_w - 1);
        int dy = Math.Clamp((link_y_coord + 12 - s_y0) >> 9, 0, s_h - 1);
        return PartRoom(dx, dy);
    }

    // The attribute of world pixel (wx, wy) in part i (WRAM's for the current part).
    private static byte AttrOf(int i, int wx, int wy, int lowerOffs)
    {
        int a = 0x12000 + lowerOffs + ((wy & 0x1f8) << 3) + ((wx & 0x1f8) >> 3);
        return IndexRoom(i) == s_cur ? g_ram[a] : s_ram[i][a];
    }

    // ---- Frame hooks ----

    /// <summary>
    /// Start of a game frame: Link left the big room some way other than its transitions. Death keeps it (the
    /// picture stays the big room's until the game loads the place Link continues at).
    /// </summary>
    public static void FrameStart()
    {
        if (!s_active)
            return;
        int module = main_module_index;
        if (player_is_indoors == 0 || module != 7 && module != 14 && module != 0x12 || !s_defs.TryGetValue(dungeon_room_index, out var d) || d.head != s_head)
            Deactivate(module == 7 || module == 14);
    }

    /// <summary>
    /// Module07_Dungeon, before its submodule runs: in a part of a big room, its other parts come in when the game
    /// hands Link the controls; then the current room follows Link (and the objects he deals with) across the
    /// parts. Submodules leaving the room (stairs, warps, falls) give the game back an ordinary room once the screen
    /// is dark, when the next room is loaded (<see cref="BeforeLoadRoom"/>), so the view never jumps.
    /// </summary>
    public static void Update()
    {
        if (s_defs.Count == 0)
            return;
        if (submodule_index != 0)
            return;   // leaving by stairs, warps, a fall: once the screen is dark (BeforeLoadRoom); the mirror: FrameStart
        if (!s_active)
        {
            if (!s_defs.TryGetValue(dungeon_room_index, out var d))
                return;
            Activate(d.head, d.w, d.h);
        }
        Visit();
        ReleaseBlockSwitches();
        int room = FocusPart();
        if (room != s_cur)
            Swap(room);
    }

    /// <summary>
    /// Dungeon_LoadRoom: a room is being loaded while Link is in the big room (the room stairs, a warp or a fall
    /// lead to, the place he continues at after dying): an ordinary room again first (the view put inside the part
    /// he leaves from when still in the dungeon module; the game has darkened the screen by then).
    /// </summary>
    public static void BeforeLoadRoom()
    {
        if (s_active && !s_decoding)
            Deactivate(main_module_index == 7);
    }

    // A block is moving (pushed or falling) or a wall exploding: the current part's objects are busy.
    private static bool Locked() =>
        (Get_index_of_changable_dungeon_objs(0) | Get_index_of_changable_dungeon_objs(1)) != 0 || dung_unk_blast_walls_2 != 0;

    // Dungeon_CheckForAndIDLiftableTile's place in front of Link (pots, blocks, chests, key doors, signs...).
    private static readonly sbyte[] kFaceX = { 7, 7, -3, 16 }, kFaceY = { 3, 24, 14, 14 };

    /// <summary>
    /// The part that should be the current room: the part of the object Link faces when it is in another part than
    /// his center, else his center's (a floor switch or star tile under him works from its own part's room tags
    /// whichever part is current: <see cref="RunOtherParts"/>). The current part while its objects are busy.
    /// </summary>
    private static int FocusPart()
    {
        if (Locked())
            return s_cur;
        int center = LinkPart();
        int lvl = link_is_on_lower_level != 0 ? 0x1000 : 0;
        int f = (link_direction_facing >> 1) & 3;
        int wx = link_x_coord + kFaceX[f], wy = link_y_coord + kFaceY[f];
        int i = PartAt(wx, wy);
        if (i >= 0 && IndexRoom(i) != center && IsObject(AttrOf(i, wx, wy, lvl)))
            return IndexRoom(i);
        return center;
    }

    // Tiles whose handling reads or changes the current room's objects (TileDetect_ExecuteInner's behaviors): the
    // plaque, liftables, chests, locks, rupee floor, minigame chest, replaced objects (pots, blocks), torches, key
    // doors.
    private static bool IsObject(byte a) =>
        a == 0x46 || a >= 0x50 && a <= 0x63 || (a & 0xf0) == 0x70 || (a & 0xf0) == 0xc0 || (a & 0xf0) == 0xf0;

    /// <summary>
    /// A thing at world pixel (wx, wy) touched a tile of behavior <paramref name="attr"/> (a torch lit by the fire
    /// rod or the powder): the part holding that tile within 16 pixels becomes the current room, so the game's code
    /// that follows acts on its objects. False when that part cannot be made current now (its object must not be
    /// acted on); true outside a big room.
    /// </summary>
    public static bool FocusOnAttr(int wx, int wy, byte attr, int lowerOffs)
    {
        if (!s_active)
            return true;
        for (int dy = -16; dy <= 16; dy += 8)
            for (int dx = -16; dx <= 16; dx += 8)
            {
                int i = PartAt(wx + dx, wy + dy);
                if (i < 0 || AttrOf(i, wx + dx, wy + dy, lowerOffs) != attr)
                    continue;
                int room = IndexRoom(i);
                if (room == s_cur)
                    return true;
                if (Locked())
                    return false;
                Swap(room);
                return true;
            }
        return true;
    }

    /// <summary>
    /// Module07_Dungeon, after the current part's room tags and torches: every other part's torch timers
    /// (Dungeon_ProcessTorchesAndDoors' first loop) and room tags (Dungeon_HandleRoomTags' routines; not its
    /// staircase check, which is Link's part's) run too, each part made the current room for them (its state in
    /// WRAM, no VRAM change). The tags testing which quarter Link is in run only in the part Link is in. When a part
    /// starts something the game shows (a submodule: doors, brightness...; tiles or packets for VRAM: a torch going
    /// out, a chest appearing) it stays the current room (its tilemap goes into VRAM) so the game's code finishes it
    /// there; the next parts run on the next frame.
    /// </summary>
    public static void RunOtherParts()
    {
        if (!s_active || submodule_index != 0 || main_module_index != 7 || s_ram.Length < 2)
            return;
        int home = s_cur, link = LinkPart();
        byte prevLo = g_ram[0xA2], prevHi = g_ram[0xA3];
        foreach (int r in PartsOf(s_head, s_w, s_h))
        {
            if (r == home)
                continue;
            if (Locked())
                break;
            ushort upload = vram_upload_offset;
            byte packets = nmi_copy_packets_flag, nmi = nmi_subroutine_index, bgload = nmi_load_bg_from_vram;
            Swap(r, false);
            if ((frame_counter & 3) == 0 && flag_custom_spell_anim_active == 0)
                for (int i = 0; i != 16; i++)
                    if (Get_dung_torch_timers(i) != 0)
                    {
                        Set_dung_torch_timers(i, (byte)(Get_dung_torch_timers(i) - 1));
                        if (Get_dung_torch_timers(i) == 0)
                        {
                            byte_7E0333 = (byte)(0xc0 + i);
                            Dungeon.Dungeon_ExtinguishTorch();
                        }
                    }
            Dungeon.BigRoom_RunTags(r == link);
            if (submodule_index != 0 || vram_upload_offset != upload || nmi_copy_packets_flag != packets ||
                nmi_subroutine_index != nmi || nmi_load_bg_from_vram != bgload)
            {
                UploadTilemaps();
                s_uploadPending = true;
                return;   // this part stays the current room
            }
            Swap(home, false);
        }
        g_ram[0xA2] = prevLo;
        g_ram[0xA3] = prevHi;
    }

    // ---- Entering, leaving, swapping ----

    private static void Activate(int head, int w, int h)
    {
        s_active = true;
        s_head = head;
        s_w = w;
        s_h = h;
        int cur = dungeon_room_index;
        // The rectangle's place from the part Link is in (his center's 512 x 512 page: the game draws the room there;
        // a mod's room ids past 0xFF are not always at the same world place, it depends on the way in).
        s_x0 = (link_x_coord + 8 & ~0x1ff) - ((cur & 15) - (head & 15)) * 0x200;
        s_y0 = (link_y_coord + 12 & ~0x1ff) - ((cur >> 4 & 15) - (head >> 4 & 15)) * 0x200;
        int n = w * h;
        s_ram = new byte[n][];
        s_travelHi = new int[n][];
        s_chests = new List<ushort>[n];
        s_doorSlots = new byte[n][];
        for (int i = 0; i < n; i++)
            s_ram[i] = new byte[kPartRamSize];
        s_cur = cur;

        // The other parts, each built by the game's room loader on the side; WRAM (and the port's own per-room
        // lists the loader fills) put back after.
        var ram = (byte[])g_ram.Clone();
        var travel = (int[])RoomStore.CurTravelHi.Clone();
        var chests = new List<ushort>(RoomStore.ExtChestLocations);
        var doorSlots = DoorSlots.Snapshot();
        int lit = dung_num_lit_torches;
        s_decoding = true;
        foreach (int r in PartsOf(head, w, h))
        {
            if (r == cur)
                continue;
            dungeon_room_index = (ushort)r;
            dung_num_lit_torches = 0;
            byte_7E04BC = 0;   // (as when the room is entered: ResetStarTileGraphics, Sprite_DisableAll, Dungeon_LoadSprites)
            byte_7E0B9B = 0;
            sort_sprites_setting = Assets.GetAssetPtr(Assets.kDungeonSprites_idx)[Assets.GetAssetOffset(Assets.kDungeonSprites_idx) + RoomStore.Sprites(r)];
            Dungeon.Dungeon_LoadRoom();
            lit += dung_num_lit_torches;   // the part's torches lit from the start
            Dungeon.Dungeon_LoadAttributeTable();
            AttributesLoaded?.Invoke(r);
            Save(r);
        }
        s_decoding = false;
        Buffer.BlockCopy(ram, 0, g_ram, 0, ram.Length);
        Array.Copy(travel, RoomStore.CurTravelHi, travel.Length);
        RoomStore.ExtChestLocations.Clear();
        RoomStore.ExtChestLocations.AddRange(chests);
        DoorSlots.Restore(doorSlots);
        Save(cur);

        // The light (a dark room): every part's lit torches count, as one room's (Dungeon_LightTorch's levels).
        if (lit != dung_num_lit_torches)
        {
            dung_num_lit_torches = (byte)lit;
            if (dung_want_lights_out != 0)
            {
                if (lit != 0)
                    TS_copy = 0;
                overworld_fixed_color_plusminus = Dungeon.RoomDarkness(Math.Min(lit, 3));
                submodule_index = 10;
                subsubmodule_index = 0;
            }
        }

        // The camera: bounds of the whole rectangle, quadrants full size, the scroll triggers (and the copy a fall
        // into a pit puts back) in the rectangle's frame.
        int ox = PartX(cur) - s_x0, oy = PartY(cur) - s_y0;
        camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_low + ox);
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_hi + ox);
        camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_low + oy);
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_hi + oy);
        camera_x_coord_scroll_low_cached = (ushort)(camera_x_coord_scroll_low_cached + ox);
        camera_y_coord_scroll_low_cached = (ushort)(camera_y_coord_scroll_low_cached + oy);
        quadrant_fullsize_x = quadrant_fullsize_y = 2;
        quadrant_fullsize_x_cached = quadrant_fullsize_y_cached = 2;
        SetBounds(s_x0, s_x0 + (w - 1) * 0x200, s_y0, s_y0 + (h - 1) * 0x200);

        // Sprites: the current part's are in the game's slots (loaded by the game); the others' in extra slots.
        s_slotRoom.Clear();
        s_born.Clear();
        for (int k = 0; k < 16; k++)
            if (sprite_state[k] != 0 && (sprite_N[k] & 0x80) == 0)
                s_slotRoom[k] = cur;
        for (int k = 0; k < s_overlordRoom.Length; k++)
            s_overlordRoom[k] = overlord_type[k] != 0 ? cur : -1;
        s_visited = new bool[n];
        Visit();
        if (AllocExtSlot != null)
            foreach (int r in PartsOf(head, w, h))
                if (r != cur)
                    Sprite.BigRoom_LoadPartSprites(r, PartX(r), PartY(r), AllocExtSlot, s_slotRoom, s_overlordRoom);
    }

    // room_bounds' b values (the full-size ones) from left / top part to right / bottom part.
    private static void SetBounds(int left, int right, int top, int bottom)
    {
        var bx = room_bounds_x;
        bx.b0 = (ushort)left;
        bx.b1 = (ushort)(right + 0x100);
        room_bounds_x = bx;
        var by = room_bounds_y;
        by.b0 = (ushort)top;
        by.b1 = (ushort)(bottom + 0x110);
        room_bounds_y = by;
    }

    // The room in WRAM -> its part's kept state.
    private static void Save(int room)
    {
        int i = PartIndex(room);
        var a = s_ram[i];
        foreach (var (adr, len) in kPartRam)
            Buffer.BlockCopy(g_ram, adr, a, adr, len);
        s_travelHi[i] = (int[])RoomStore.CurTravelHi.Clone();
        s_chests[i] = new List<ushort>(RoomStore.ExtChestLocations);
        s_doorSlots[i] = DoorSlots.Snapshot();
    }

    // A part's kept state -> WRAM.
    private static void Restore(int room)
    {
        int i = PartIndex(room);
        var a = s_ram[i];
        foreach (var (adr, len) in kPartRam)
            Buffer.BlockCopy(a, adr, g_ram, adr, len);
        Array.Copy(s_travelHi[i], RoomStore.CurTravelHi, RoomStore.CurTravelHi.Length);
        RoomStore.ExtChestLocations.Clear();
        RoomStore.ExtChestLocations.AddRange(s_chests[i]);
        DoorSlots.Restore(s_doorSlots[i]);
    }

    /// <summary>
    /// The current room becomes another part: the room left is saved as a transition saves it
    /// (Dung_SaveDataForCurrentRoom) and its whole live state kept, the part entered gets its own back (decoded once
    /// by <see cref="Activate"/>, changed only by the game since) and its tilemap goes into VRAM. Sprites, the camera
    /// and Link are left as they are.
    /// </summary>
    private static void Swap(int room, bool upload = true)
    {
        EndRun();
        int old = s_cur;
        Dungeon.Dung_SaveDataForCurrentRoom();
        Save(old);
        g_ram[0xA2] = (byte)old;   // BYTE(dungeon_room_index_prev)
        dungeon_room_index = (ushort)room;
        dungeon_room_index2 = (ushort)room;
        Restore(room);
        s_cur = room;
        dung_loade_bgoffs_h_copy = (ushort)PartX(room);
        dung_loade_bgoffs_v_copy = (ushort)PartY(room);
        Dungeon.Dungeon_AdjustQuadrant();
        if (!upload)
            return;   // RunOtherParts: back before the frame ends, VRAM keeps the current part's
        UploadTilemaps();
        // The VRAM writes the game queued this frame for the part left land at the NMI: the tilemap again before
        // the picture is drawn.
        s_uploadPending = true;
    }

    // The current part's dung_bg1 / dung_bg2 into the BG1 / BG2 tilemaps (64 x 64: four 32 x 32 screens).
    private static void UploadTilemaps()
    {
        var ppu = ZeldaRtl.Env?.ppu;
        if (ppu == null)
            return;
        for (int layer = 0; layer < 2; layer++)
        {
            var bg = ppu.bgLayer[layer];
            int src = layer == 0 ? 0x4000 : 0x2000;
            for (int r = 0; r < 64; r++)
                for (int c = 0; c < 64; c++)
                {
                    int adr = bg.tilemapAdr + (r & 31) * 32 + (c & 31);
                    if ((c & 32) != 0 && bg.tilemapWider) adr += 0x400;
                    if ((r & 32) != 0 && bg.tilemapHigher) adr += bg.tilemapWider ? 0x800 : 0x400;
                    ppu.vram[adr & 0x7fff] = BitConverter.ToUInt16(g_ram, src + (r * 64 + c) * 2);
                }
        }
        // The star tiles' two pictures as this part has them (NMI_UpdateStarTiles), when the parts do not agree.
        for (int i = 0; i < s_ram.Length; i++)
            if (IndexRoom(i) != s_cur && s_ram[i][0x4BC] != byte_7E04BC)
            {
                for (int n = 0; n < 32; n++)
                    ppu.vram[0x3ed0 + n] = BitConverter.ToUInt16(g_ram, 0xbdc0 + ((n * 2) ^ (byte_7E04BC != 0 ? 32 : 0)));
                break;
            }
    }

    /// <summary>
    /// Dungeon_TryScreenEdgeTransition / HandleDoorTransitions, Link about to leave by the rectangle's outer edge:
    /// the part he is in becomes the current room, and while the view is not inside it (a seam cuts the screen) it
    /// glides there 4 pixels a frame with Link held at the edge (true: the transition waits), so the game's
    /// transition starts from an ordinary room's view with no jump.
    /// </summary>
    public static bool GlideBeforeExit()
    {
        if (!s_active)
            return false;
        int room = LinkPart();
        if (room != s_cur)
        {
            if (Locked())
                goto hold;
            Swap(room);
        }
        int px = PartX(s_cur), py = PartY(s_cur);
        int dx = Math.Clamp((int)BG2HOFS_copy2, px, px + 0x100) - BG2HOFS_copy2;
        int dy = Math.Clamp((int)BG2VOFS_copy2, py, py + 0x110) - BG2VOFS_copy2;
        if (dx == 0 && dy == 0)
            return false;
        dx = Math.Clamp(dx, -4, 4);
        dy = Math.Clamp(dy, -4, 4);
        BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + dx);
        BG1HOFS_copy2 = (ushort)(BG1HOFS_copy2 + dx);
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + dy);
        BG1VOFS_copy2 = (ushort)(BG1VOFS_copy2 + dy);
        // The scroll triggers move with the view (as Dungeon_HandleCamera moves them).
        camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_low + dx);
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_hi + dx);
        camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_low + dy);
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_hi + dy);
    hold:
        // Link waits where he was before this frame's step.
        link_x_coord = (ushort)(link_x_coord - (sbyte)link_x_vel);
        link_y_coord = (ushort)(link_y_coord - (sbyte)link_y_vel);
        return true;
    }

    /// <summary>Link leaves by the rectangle's edge or a doorway on it (the view is inside his part by then).</summary>
    public static void Deactivate() => Deactivate(true);

    /// <summary>
    /// Link leaves the big room: with <paramref name="placeView"/> (still in the dungeon) the part he leaves from
    /// gets back its own bounds, quadrant sizes and scroll triggers (the view put inside it); the other parts'
    /// sprites go. Every part's live state is dropped: the game's rules (its save flags) apply again.
    /// </summary>
    public static void Deactivate(bool placeView)
    {
        if (!s_active)
            return;
        EndRun();
        s_active = false;
        int cur = s_cur;
        if (placeView)
        {
            int view = LinkPart();   // the part Link leaves from (the current room may be an object's next to it)
            int px = PartX(view), py = PartY(view);
            // The view inside the part (a seam may cut it): the triggers move with it.
            int cx = Math.Clamp((int)BG2HOFS_copy2, px, px + 0x100) - BG2HOFS_copy2;
            int cy = Math.Clamp((int)BG2VOFS_copy2, py, py + 0x110) - BG2VOFS_copy2;
            BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + cx);
            BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + cy);
            BG1HOFS_copy2 = (ushort)(BG1HOFS_copy2 + cx);
            BG1VOFS_copy2 = (ushort)(BG1VOFS_copy2 + cy);
            int ox = px - s_x0 - cx, oy = py - s_y0 - cy;
            camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_low - ox);
            camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_hi - ox);
            camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_low - oy);
            camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_hi - oy);
            SetBounds(px, px, py, py);
            Dungeon.Dungeon_AdjustForRoomLayout();
        }
        foreach (var (k, r) in s_slotRoom)
            if (r != cur && sprite_state[k] != 0 && (sprite_N[k] & 0x80) == 0)
                sprite_state[k] = 0;
        foreach (var (k, r) in s_born)
            if (r != cur)
                sprite_state[k] = 0;
        for (int k = 0; k < s_overlordRoom.Length; k++)
            if (s_overlordRoom[k] >= 0 && s_overlordRoom[k] != cur)
                overlord_type[k] = 0;
        s_slotRoom.Clear();
        s_born.Clear();
        Array.Fill(s_overlordRoom, -1);
        s_visited = Array.Empty<bool>();
        s_ram = Array.Empty<byte[]>();
        s_travelHi = Array.Empty<int[]>();
        s_chests = Array.Empty<List<ushort>>();
        s_uploadPending = false;
    }

    // ---- The game's checks in a big room ----

    /// <summary>Dungeon_HandleCamera: Link's x / y in the rectangle's frame (the game: in the room's, & 0x1ff).</summary>
    public static int CamX(int x) => x - s_x0;
    public static int CamY(int y) => y - s_y0;

    /// <summary>
    /// Dungeon_TryScreenEdgeTransition: Link's x / y as the game tests it (its room's, & 0x1ff), the rectangle's
    /// outer edges only: near its first / last 512 pixels the place in that part, elsewhere a middle value.
    /// </summary>
    public static int EdgeX(int x) => Edge(x - s_x0, s_w);
    public static int EdgeY(int y) => Edge(y - s_y0, s_h);

    private static int Edge(int r, int parts) =>
        r < 0x100 ? r : r >= (parts - 1) * 0x200 + 0x100 ? r - (parts - 1) * 0x200 : 0x100;

    /// <summary>
    /// HandleDoorTransitions: a doorway's page step (as the game computes it) leaves the rectangle; inside it Link
    /// just walks on (ApplyLinksMovementToCamera follows him).
    /// </summary>
    public static bool DoorwayLeaves(byte xDelta, byte yDelta)
    {
        if (xDelta != 0)
        {
            int page = (byte)(link_x_coord_safe_return_hi + xDelta) << 8;
            return page < s_x0 || page >= s_x0 + s_w * 0x200;
        }
        if (yDelta != 0)
        {
            int page = (byte)(link_y_coord_safe_return_hi + yDelta) << 8;
            return page < s_y0 || page >= s_y0 + s_h * 0x200;
        }
        return false;
    }

    /// <summary>World pixel (x, y) is inside the rectangle (Sprite_CheckTileProperty's room test).</summary>
    public static bool Inside(int x, int y) => PartAt(x, y) >= 0;

    /// <summary>
    /// The tile behavior at world pixel (wx, wy) when it is in another part than the current one (its kept
    /// table); false in the current part or outside the rectangle (the game reads its table as always).
    /// </summary>
    public static bool TryAttr(int wx, int wy, int lowerOffs, out byte attr)
    {
        attr = 0;
        if (!s_active)
            return false;
        int i = PartAt(wx, wy);
        if (i < 0 || IndexRoom(i) == s_cur)
            return false;
        attr = s_ram[i][0x12000 + lowerOffs + ((wy & 0x1f8) << 3) + ((wx & 0x1f8) >> 3)];
        return true;
    }

    /// <summary>
    /// <see cref="TryAttr"/> for a room-relative place (8-pixel column 0-63, pixel row) the game computed around Link:
    /// the world place nearest to him (Link's tile checks reach a few tiles from him, never 256 pixels).
    /// </summary>
    public static bool TryAttrNearLink(int x8, int y, int lowerOffs, out byte attr)
    {
        attr = 0;
        if (!s_active)
            return false;
        int cx = link_x_coord + 8, cy = link_y_coord + 12;
        int wx = cx + ((((x8 & 63) << 3) - cx + 0x100) & 0x1ff) - 0x100;
        int wy = cy + (((y & 0x1ff) - cy + 0x100) & 0x1ff) - 0x100;
        return TryAttr(wx, wy, lowerOffs, out attr);
    }

    /// <summary>
    /// RoomTag_MaybeCheckShutters / RoomTag_CheckForPressedSwitch: the 2 x 2 tiles they test under Link's feet (from
    /// RoomTag_GetTilemapCoords: x - 1, y + 14, and 8 pixels right / down) read at their world places, as words of
    /// two tiles side by side, in whichever part they are; a match (<paramref name="w1"/>, <paramref name="w2"/>,
    /// <paramref name="w3"/>) must have the same word 8 pixels below, as the game tests it, and be in the current part
    /// (FocusPart makes it so). <paramref name="p"/>: its place in the current part's table (word_7E04B6).
    /// </summary>
    public static bool FloorSwitchUnderLink(int w1, int w2, int w3, out int t, out int p)
    {
        t = p = 0;
        int lvl = link_is_on_lower_level != 0 ? 0x1000 : 0;
        int x0 = link_x_coord - 1, y0 = link_y_coord + 14;
        int[] ox = { 0, 0, 8, 8 }, oy = { 0, 8, 0, 8 };
        for (int n = 0; n < 4; n++)
        {
            int wx = x0 + ox[n], wy = y0 + oy[n];
            t = WordAt(wx, wy, lvl);
            if (t != w1 && t != w2 && t != w3)
                continue;
            int i = PartAt(wx, wy);
            if (t != WordAt(wx, wy + 8, lvl) || i < 0 || IndexRoom(i) != s_cur)
                return false;
            p = lvl | (wy & 0x1f8) << 3 | (wx & 0x1f8) >> 3;
            return true;
        }
        return false;
    }

    // The attribute word (this tile, the next one right) at a world pixel, from its part; 0 outside the rectangle.
    private static int WordAt(int wx, int wy, int lvl)
    {
        int i = PartAt(wx, wy), j = PartAt(wx + 8, wy);
        int lo = i < 0 ? 0 : AttrOf(i, wx, wy, lvl), hi = j < 0 ? 0 : AttrOf(j, wx + 8, wy, lvl);
        return lo | hi << 8;
    }

    private static readonly int[] kBlockStepX = { 0, 0, -16, 16 }, kBlockStepY = { -16, 16, 0, 0 };
    private static readonly int[] kBlockMove = { -0x100, 0x100, -0x4, 0x4 };   // kPushBlockMoveDistances

    /// <summary>
    /// PushBlock_CheckForPit (after its pushed flag): object <paramref name="y"/> of the current part, a block pushed
    /// across a seam, stops in the part past it: it lands there as the game lands a block (falls when that place is
    /// a pit: to that part's room below; on a floor switch as the game's; else the pushed block's 2 x 2 tiles and
    /// behavior 0x27 in that part's tables), and is done in its own part. False: it stays in the current part.
    /// </summary>
    public static bool BlockLandsInOtherPart(int y)
    {
        if (!s_active)
            return false;
        int slot = (Get_index_of_changable_dungeon_objs(1) - 1) == y ? 1 : 0;
        int f = (Get_pushedblock_facing(slot) >> 1) & 3;
        int pos = Get_dung_object_tilemap_pos(y);
        int orig = pos - kBlockMove[f];   // where the block was (the game added the step in the room's 64 x 64)
        int wx = PartX(s_cur) + ((orig & 0x7e) << 2) + kBlockStepX[f];
        int wy = PartY(s_cur) + ((orig & 0x1f80) >> 4) + kBlockStepY[f];
        int i = PartAt(wx, wy);
        if (i < 0 || IndexRoom(i) == s_cur)
            return false;
        int room = IndexRoom(i);
        var a = s_ram[i];
        int newPos = pos & 0xc000 | orig & 0x2000 | (wy & 0x1f8) << 4 | (wx & 0x1f8) >> 2;
        int p = (newPos & 0x3fff) >> 1;
        byte attr = a[0x12000 + p];
        if (attr == 0x20)
        {
            // Into a pit: it falls to that part's room below (its travel destination).
            sound_effect_1 = 0x20;
            byte low = a[0xC000];
            int hi = s_travelHi[i][0];
            ushort below = hi >= 0 ? (ushort)(hi << 8 | low) : (ushort)(room & 0xff00 | low);
            ushort objdata = Get_dung_object_pos_in_objdata(y);
            if ((objdata & RoomStore.ExtSlot) != 0)
                RoomStore.SetBlock(objdata, below, (ushort)newPos);
            else
            {
                int k = objdata >> 2;
                g_ram[0xf940 + k * 4 + 0] = (byte)below;            // movable_block_datas[k].room
                g_ram[0xf940 + k * 4 + 1] = (byte)(below >> 8);
                g_ram[0xf940 + k * 4 + 2] = (byte)newPos;           // movable_block_datas[k].tilemap
                g_ram[0xf940 + k * 4 + 3] = (byte)(newPos >> 8);
            }
            return true;
        }
        Set_index_of_changable_dungeon_objs(slot, 0);
        if (attr == 0x23)
        {
            // related_to_trapdoors_somehow of that part = its dung_flag_trapdoors_down ^ 1
            ushort trap = (ushort)(BitConverter.ToUInt16(a, 0x468) ^ 1);
            a[0x466] = (byte)trap;
            a[0x467] = (byte)(trap >> 8);
            Set_dung_replacement_tile_state(y, 4);
        }
        else
            Set_dung_replacement_tile_state(y, 0xffff);
        // Dungeon_Store2x2(p, 0x922, 0x932, 0x923, 0x933, 0x27) into that part's tables (its picture is drawn
        // from them).
        ushort[] t = { 0x922, 0x932, 0x923, 0x933 };
        int[] o = { 0, 64, 1, 65 };
        for (int n = 0; n < 4; n++)
        {
            int q = (p + o[n]) & 0x1fff;
            a[0x2000 + q * 2] = (byte)t[n];
            a[0x2000 + q * 2 + 1] = (byte)(t[n] >> 8);
            a[0x12000 + q] = 0x27;
        }
        return true;
    }

    /// <summary>Dungeon_FlipCrystalPegAttribute: the pegs of the other parts flip with the current part's.</summary>
    public static void FlipPegsInOtherParts()
    {
        if (!s_active || s_decoding)   // (Activate: each part's own turn when it is decoded)
            return;
        for (int i = 0; i < s_ram.Length; i++)
        {
            if (IndexRoom(i) == s_cur)
                continue;
            var a = s_ram[i];
            for (int j = 0x12000; j < 0x14000; j++)
                if ((a[j] & ~1) == 0x66)
                    a[j] ^= 1;
        }
    }

    /// <summary>Hookshot_ShouldIEvenBotherWithTiles: the hookshot reached the rectangle's edge (the game: its room's).</summary>
    public static bool HookshotAtEdge(int x, int y, bool vertical) =>
        vertical ? (y - s_y0) < 4 || (y - s_y0) >= s_h * 0x200 - 0x18
                 : (x - s_x0) < 4 || (x - s_x0) >= s_w * 0x200 - 0x10;

    /// <summary>The room a sprite slot's death flag goes to (its part), else <paramref name="room"/>.</summary>
    public static int SlotRoom(int k, int room) => s_active && (s_slotRoom.TryGetValue(k, out int r) || s_born.TryGetValue(k, out r)) ? r : room;

    /// <summary>Sprite_CheckIfRoomIsClear / ScreenIsClear: the other parts' enemies in the extra slots count too.</summary>
    public static bool ExtSlotsClear(bool onScreen)
    {
        foreach (var (k, _) in s_slotRoom)
        {
            if (k < ExtSpriteSlots.First || sprite_state[k] == 0 || (sprite_flags4[k] & 0x40) != 0)
                continue;
            if (!onScreen || OnScreen(k))
                return false;
        }
        return true;
    }

    // ---- What runs for another part ----

    // A sprite's own part: its number, the doors opened and state bits of its flags, its keys' and items' count.
    private static readonly (int adr, int len)[] kSpriteOwn = { (0x400, 4), (0xB9B, 1) };
    // The part a thing is in: which layers its tiles collide on, the order its picture is sorted in; for a sprite the
    // switch or lever it works (a statue, a lever), for the block of Somaria its switch and its platforms' places.
    private static readonly (int adr, int len)[] kSpritePlace = { (0x46C, 1), (0xFB3, 1), (0x642, 1) };
    private static readonly (int adr, int len)[] kShotPlace = { (0x46C, 1), (0xFB3, 1) };
    private static readonly (int adr, int len)[] kBlockPlace = { (0x46C, 1), (0xFB3, 1), (0x646, 1), (0x3F4, 1) };
    private static (int adr, int len)[] Places(int kind) => kind == 0 ? kSpritePlace : kind == 1 ? kShotPlace : kBlockPlace;

    // The sprite running (-1: none, or none that has a part of its own) and its part (an overlord's too, -1: none); the parts
    // whose values are in WRAM now in place of the current one's (indexes, -1: none), the current one's being in its own copy
    // meanwhile.
    private static int s_running = -1, s_home = -1, s_ownPart = -1, s_placePart = -1, s_placeKind;
    // The game's two room numbers as they were before the sprite ran.
    private static ushort s_goingTo, s_goingTo2;

    /// <summary>
    /// Sprite <paramref name="k"/> is about to run: one that a part's list or another such sprite put here runs with the
    /// values of its own part, and of the part it is in, in WRAM (nothing changes for it in the current part, nor for a
    /// sprite that a mod put in the room by hand). True: <see cref="EndRun"/> after it.
    /// </summary>
    public static bool BeginSprite(int k)
    {
        if (!s_active)
            return false;
        if (sprite_state[k] == 0)
        {
            s_slotRoom.Remove(k);
            s_born.Remove(k);
            return false;
        }
        int home = HomeOf(k);
        if (s_ram.Length < 2 || home < 0)
            return false;
        EndRun();
        s_running = k;
        s_home = home;
        if (home != s_cur)
        {
            Lend(s_ownPart = PartIndex(home), kSpriteOwn);
            s_goingTo = dungeon_room_index;   // (another room than the current one: Link took stairs or fell in this frame)
            s_goingTo2 = dungeon_room_index2;
            dungeon_room_index = dungeon_room_index2 = (ushort)home;
        }
        LendPlace(PartAt(Sprite.Sprite_GetX(k) + 8, Sprite.Sprite_GetY(k) + 8), 0);
        return true;
    }

    /// <summary>
    /// Shot <paramref name="k"/> (an ancilla) is about to run: past a seam, with the values of the part it is in. True:
    /// <see cref="EndRun"/> after it.
    /// </summary>
    public static bool BeginShot(int k)
    {
        if (!s_active || s_ram.Length < 2)
            return false;
        int at = PartAt(Ancilla.Ancilla_GetX(k), Ancilla.Ancilla_GetY(k));
        if (at < 0 || IndexRoom(at) == s_cur)
            return false;
        bool block = ancilla_type[k] == kSomariaBlock;
        if (block && !HoldsBlock(PartIndex(s_cur)))
            dung_flag_somaria_block_switch = 0;   // (pushed out of the current part)
        EndRun();
        LendPlace(at, block ? 2 : 1);
        return true;
    }

    private static void LendPlace(int part, int kind)
    {
        if (part < 0 || IndexRoom(part) == s_cur)
            return;
        s_placeKind = kind;
        Lend(s_placePart = part, Places(kind));
    }

    // The current part's values into its copy, the other part's into WRAM.
    private static void Lend(int part, (int adr, int len)[] ranges)
    {
        byte[] here = s_ram[PartIndex(s_cur)], there = s_ram[part];
        foreach (var (adr, len) in ranges)
        {
            Buffer.BlockCopy(g_ram, adr, here, adr, len);
            Buffer.BlockCopy(there, adr, g_ram, adr, len);
        }
    }

    // The other way.
    private static void TakeBack(int part, (int adr, int len)[] ranges)
    {
        byte[] here = s_ram[PartIndex(s_cur)], there = s_ram[part];
        foreach (var (adr, len) in ranges)
        {
            Buffer.BlockCopy(g_ram, adr, there, adr, len);
            Buffer.BlockCopy(here, adr, g_ram, adr, len);
        }
    }

    /// <summary>
    /// After <see cref="BeginSprite"/> or <see cref="BeginShot"/> (and before the current room is saved or changes): the
    /// current part's values in WRAM again. A flag the sprite set for its part is saved at once: Link may leave before
    /// that part's next turn (<see cref="RunOtherParts"/>).
    /// </summary>
    public static void EndRun()
    {
        if (s_placePart >= 0)
            TakeBack(s_placePart, Places(s_placeKind));
        if (s_ownPart >= 0)
        {
            byte[] own = s_ram[s_ownPart];
            int before = own[0x402] | own[0x403] << 8;
            TakeBack(s_ownPart, kSpriteOwn);
            int bits = own[0x402] | own[0x403] << 8;
            if (bits != before)
                Set_save_dung_info(s_home, (ushort)(Get_save_dung_info(s_home) | bits >> 4 & 0xff0));
            if (dungeon_room_index == s_home) dungeon_room_index = s_goingTo;   // (else changed meanwhile: kept)
            if (dungeon_room_index2 == s_home) dungeon_room_index2 = s_goingTo2;
        }
        s_running = s_home = s_ownPart = s_placePart = -1;
    }

    /// <summary>
    /// A sprite was just put in slot <paramref name="k"/>: of the part of the sprite or the overlord that is running (what an
    /// enemy drops, a boss's parts, a spawner's enemies), else of none; what the slot held before is forgotten.
    /// </summary>
    public static void Spawned(int k)
    {
        if (!s_active)
            return;
        s_slotRoom.Remove(k);
        if (s_home >= 0)
            s_born[k] = s_home;
        else
            s_born.Remove(k);
    }

    /// <summary>Two slots' sprites exchanged (a boss given the slot its code expects): each keeps its part.</summary>
    internal static void SlotsSwapped(int a, int b)
    {
        if (!s_active)
            return;
        foreach (var of in new[] { s_slotRoom, s_born })
        {
            bool hadA = of.Remove(a, out int roomA), hadB = of.Remove(b, out int roomB);
            if (hadA) of[b] = roomA;
            if (hadB) of[a] = roomB;
        }
        s_running = s_running == a ? b : s_running == b ? a : s_running;
    }

    // The part a sprite belongs to (its room), -1: none, or no big room.
    private static int HomeOf(int k) => !s_active ? -1 : s_slotRoom.TryGetValue(k, out int r) || s_born.TryGetValue(k, out r) ? r : -1;

    /// <summary>
    /// Overlord <paramref name="k"/> is about to run: in a big room only while Link is in its part, as in a room of its own
    /// (a Wallmaster's spawner takes Link wherever he is in the room); what it puts in the game belongs to that part.
    /// <see cref="EndRun"/> after it.
    /// </summary>
    public static bool BeginOverlord(int k)
    {
        if (!s_active || s_overlordRoom[k] < 0)
            return true;
        if (s_overlordRoom[k] != LinkPart())
            return false;
        EndRun();
        s_home = s_overlordRoom[k];
        return true;
    }

    /// <summary>A sprite just put an overlord in the game (Ganon's falling floor): of the same part.</summary>
    public static void OverlordSpawned(int k)
    {
        if (s_active)
            s_overlordRoom[k] = s_home;
    }

    // The bosses and what they are made of: Moldorm, the Armos Knights, Lanmolas, Agahnim, Mothula, Arrghus and its puffs, the
    // Helmasaur King, Kholdstare with its shell and its ice, Vitreous and its eyes, Trinexx's three heads, Blind, Ganon.
    private static readonly bool[] kBossPart = Table(0x09, 0x53, 0x54, 0x7a, 0x88, 0x8c, 0x8d, 0x92, 0xa2, 0xa3, 0xa4, 0xbd, 0xbe, 0xcb, 0xcc, 0xcd, 0xce, 0xd6, 0xd7);

    private static bool[] Table(params byte[] types)
    {
        var t = new bool[256];
        foreach (byte b in types)
            t[b] = true;
        return t;
    }

    // Link is in this part.
    private static void Visit()
    {
        int i = PartIndex(LinkPart());
        if (i < s_visited.Length)
            s_visited[i] = true;
    }

    /// <summary>
    /// The boss of a part Link has not been in yet waits, drawn but still, its timers too: its fight (Agahnim's and Ganon's
    /// words, Blind going to Link's screen) starts as he comes in, as in a room of its own.
    /// </summary>
    public static bool Asleep(int k)
    {
        if (!s_active || !kBossPart[sprite_type[k]] || ExtSpriteSlots.IsMods(k) || s_visited.Length != s_ram.Length)
            return false;
        int home = HomeOf(k);
        return home >= 0 && !s_visited[PartIndex(home)];
    }

    /// <summary>What a mod ends does not wait: its end is played at once.</summary>
    public static void Wake(int k)
    {
        if (Asleep(k))
            s_visited[PartIndex(HomeOf(k))] = true;
    }

    /// <summary>Two sprites are in the same room of the game: always, but in a big room (their part, else the one they are in).</summary>
    public static bool SamePart(int a, int b) => !s_active || RoomOf(a) == RoomOf(b);

    /// <summary>
    /// Sprite <paramref name="k"/> is of the room of boss <paramref name="boss"/>: always, but in a big room (its part; what a mod
    /// put past the game's slots is of none).
    /// </summary>
    public static bool OfBossRoom(int boss, int k) => !s_active || (k < ExtSpriteSlots.First || HomeOf(k) >= 0) && SamePart(boss, k);

    /// <summary>
    /// Sprite_CheckIfScreenIsClear for boss <paramref name="boss"/> (its second half, its heart container): the enemies and the
    /// overlords of its own part, not those seen past the seam.
    /// </summary>
    public static bool ScreenClearFor(int boss)
    {
        for (int k = ExtSpriteSlots.Last; k >= 0; k--)
            if (sprite_state[k] != 0 && (sprite_flags4[k] & 0x40) == 0 && OfBossRoom(boss, k) && OnScreen(k))
                return false;
        int room = RoomOf(boss);
        for (int o = 0; o < s_overlordRoom.Length; o++)
            if (overlord_type[o] is 0x14 or 0x18 && (s_overlordRoom[o] < 0 || s_overlordRoom[o] == room))
                return false;
        return true;
    }

    // Sprite_CheckIfScreenIsClear's test
    private static bool OnScreen(int k) =>
        (ushort)(Sprite.Sprite_GetX(k) - BG2HOFS_copy2) < 256 && (ushort)(Sprite.Sprite_GetY(k) - BG2VOFS_copy2) < 256;

    private static int RoomOf(int k)
    {
        int home = HomeOf(k), at = home >= 0 ? 0 : PartAt(Sprite.Sprite_GetX(k) + 8, Sprite.Sprite_GetY(k) + 8);
        return home >= 0 ? home : at >= 0 ? IndexRoom(at) : -1;
    }

    /// <summary>
    /// The screen (the high byte of x, of y) the game takes from Link's place for a boss (Blind, Ganon's falling floor,
    /// Trinexx's heart container): Link's, kept inside the boss's part; the boss's own while Link is in another part.
    /// </summary>
    public static byte ScreenX(int k) => ScreenOf(k, link_x_coord >> 8, sprite_x_hi[k], true);
    public static byte ScreenY(int k) => ScreenOf(k, link_y_coord >> 8, sprite_y_hi[k], false);

    private static byte ScreenOf(int k, int links, int own, bool across)
    {
        int home = HomeOf(k);
        if (home < 0)
            return (byte)links;
        if (home != LinkPart())
            return (byte)own;
        int first = (across ? PartX(home) : PartY(home)) >> 8;
        return (byte)Math.Clamp(links, first, first + 1);
    }

    private const int kSomariaBlock = 0x2c;

    // The block of Somaria is in this part (its center).
    private static bool HoldsBlock(int part)
    {
        for (int k = 0; k < ExtAncillaSlots.MaxAncillae; k++)
            if (ancilla_type[k] == kSomariaBlock && PartAt(Ancilla.Ancilla_GetX(k), Ancilla.Ancilla_GetY(k)) == part)
                return true;
        return false;
    }

    // The switch of a part Link is not in stays down while the block of Somaria is in that part only: the game clears the
    // current room's when the block goes (broken, made anew, an item received).
    private static void ReleaseBlockSwitches()
    {
        for (int i = 0; i < s_ram.Length; i++)
            if (s_ram[i][0x646] != 0 && IndexRoom(i) != s_cur && !HoldsBlock(i))
                s_ram[i][0x646] = 0;
    }

    /// <summary>
    /// Dungeon_PrepSpriteInducedDma at a world place (a floor tile that a sprite takes off, lays or freezes, a falling
    /// floor): its 2 x 2 tiles go into the part each is in. False: all in the current part (or no big room), the game's
    /// own way.
    /// </summary>
    public static bool PutBlock(int wx, int wy, ushort t00, ushort t01, ushort t10, ushort t11, byte attr)
    {
        if (!s_active)
            return false;
        int cur = PartIndex(s_cur);
        if (PartAt(wx, wy) == cur && PartAt(wx + 8, wy) == cur && PartAt(wx, wy + 8) == cur)
            return false;
        PutTile(wx, wy, t00, attr);
        PutTile(wx, wy + 8, t01, attr);
        PutTile(wx + 8, wy, t10, attr);
        PutTile(wx + 8, wy + 8, t11, attr);
        return true;
    }

    /// <summary>
    /// Dungeon_DeleteRupeeTile at a world place in another part: its floor there, its flag in that part (the floor's rupees
    /// taken). False: the game's own way.
    /// </summary>
    public static bool TakeRupees(int wx, int wy, ushort tile, byte attr)
    {
        if (!s_active)
            return false;
        int i = PartAt(wx, wy);
        if (i < 0 || IndexRoom(i) == s_cur)
            return false;
        for (int n = 0; n < 4; n++)
        {
            int x = wx + (n & 1) * 8, y = wy + (n >> 1) * 8, at = PartAt(x, y);
            if (at >= 0)
                PutTile(x, y, (n & 1) == 0 ? tile : TileOf(at, x, y), attr);
        }
        s_ram[i][0x403] |= 0x10;   // dung_savegame_state_bits |= 0x1000
        return true;
    }

    // The lower tilemap (dung_bg2) and its attributes, of a part.
    private static ushort TileOf(int i, int wx, int wy)
    {
        int p = 0x2000 + (((wy & 0x1f8) << 3) + ((wx & 0x1f8) >> 3)) * 2;
        return BitConverter.ToUInt16(IndexRoom(i) == s_cur ? g_ram : s_ram[i], p);
    }

    private static void PutTile(int wx, int wy, ushort tile, byte attr)
    {
        int i = PartAt(wx, wy);
        if (i < 0)
            return;
        bool here = IndexRoom(i) == s_cur;
        byte[] a = here ? g_ram : s_ram[i];
        int p = ((wy & 0x1f8) << 3) + ((wx & 0x1f8) >> 3);
        a[0x2000 + p * 2] = (byte)tile;
        a[0x2000 + p * 2 + 1] = (byte)(tile >> 8);
        a[0x12000 + p] = attr;
        if (here)
            s_uploadPending = true;
    }

    /// <summary>
    /// Bomb_CheckForDestructibles: the tile at world pixel (wx, wy) is one that a blast opens (a floor that gives way, a
    /// wall or a door): its part becomes the current room, whose tables say the rest; <paramref name="pos"/>: its place there.
    /// </summary>
    public static bool FocusOnBlasted(int wx, int wy, out int pos)
    {
        pos = ((wy & 0x1f8) << 3) + ((wx & 0x1f8) >> 3);
        int i = PartAt(wx, wy);
        if (i < 0)
            return false;
        byte a = AttrOf(i, wx, wy, 0);
        if (a != 0x62 && (a & 0xf0) != 0xf0)
            return false;
        if (IndexRoom(i) != s_cur)
        {
            if (Locked())
                return false;
            Swap(IndexRoom(i));
        }
        return true;
    }

    // ---- The picture ----

    private static readonly Snes.Ppu.RoomTileSource s_source = TileAt;

    /// <summary>Before the PPU draws: the other parts' tilemap entries come from their kept state.</summary>
    public static void BeginDrawing(Snes.Ppu ppu)
    {
        if (!s_active)
        {
            ppu.roomTileSource = null;
            return;
        }
        if (s_uploadPending)
        {
            s_uploadPending = false;
            UploadTilemaps();
        }
        ppu.roomTileSource = s_source;
        ppu.roomWorldX[0] = BG1HOFS_copy2;
        ppu.roomWorldY[0] = BG1VOFS_copy2;
        ppu.roomWorldX[1] = BG2HOFS_copy2;
        ppu.roomWorldY[1] = BG2VOFS_copy2;
    }

    /// <summary>The tilemap entry of BG1 (layer 0) / BG2 (1) at a world pixel of another part, -1: VRAM's.</summary>
    public static int TileAt(int layer, int wx, int wy)
    {
        int i = PartAt(wx, wy);
        if (i < 0 || IndexRoom(i) == s_cur)
            return -1;
        int a = (layer == 0 ? 0x4000 : 0x2000) + (((wy & 0x1ff) >> 3) * 64 + ((wx & 0x1ff) >> 3)) * 2;
        var r = s_ram[i];
        int w = r[a] | r[a + 1] << 8;
        if (r[0x4BC] != g_ram[0x4BC] && (w & 0x3ff) is 0x1ED or 0x1EE)   // a star tile, turned over in one part and not in the other
            w ^= 3;
        return w;
    }

    /// <summary>The parts of the big room Link is in (none when he is not in one).</summary>
    public static IEnumerable<int> ActiveParts => s_active ? PartsOf(s_head, s_w, s_h) : Array.Empty<int>();

    /// <summary>The part in WRAM now (the current room), -1 outside a big room.</summary>
    public static int CurrentPart => s_active ? s_cur : -1;

    /// <summary>A byte of a part's kept live state (WRAM address), for checks; the current part reads WRAM.</summary>
    public static int PartRam(int room, int adr)
    {
        if (!s_active || !s_defs.TryGetValue(room, out var d) || d.head != s_head)
            return -1;
        // (while something runs with another part's values: BeginSprite, BeginShot)
        int i = PartIndex(room);
        bool lent = s_ownPart >= 0 && In(kSpriteOwn, adr) || s_placePart >= 0 && In(Places(s_placeKind), adr);
        if (lent && (In(kSpriteOwn, adr) ? s_ownPart : s_placePart) == i)
            return g_ram[adr];
        return room == s_cur && !lent ? g_ram[adr] : s_ram[i][adr];
    }

    private static bool In((int adr, int len)[] ranges, int adr)
    {
        foreach (var (a, len) in ranges)
            if (adr >= a && adr < a + len)
                return true;
        return false;
    }

    // ---- Save states (Modding/ModStates.cs) ----

    // -4: kPartRam's last ranges, the sprites born from a part's, the overlords' parts and the parts visited; -3: the parts' DoorSlots; -2 before
    private const int kStateVersion = -4;

    public static byte[] SaveState()
    {
        if (!s_active)
            return null;
        EndRun();
        Save(s_cur);   // the current part's state is in the WRAM saved with the state too
        var o = new System.IO.MemoryStream();
        var wr = new System.IO.BinaryWriter(o);
        wr.Write(kStateVersion);
        wr.Write(s_head); wr.Write(s_w); wr.Write(s_h); wr.Write(s_cur); wr.Write(s_x0); wr.Write(s_y0);
        for (int i = 0; i < s_w * s_h; i++)
        {
            foreach (var (adr, len) in kPartRam)
                wr.Write(s_ram[i], adr, len);
            foreach (int v in s_travelHi[i]) wr.Write(v);
            wr.Write(s_chests[i].Count);
            foreach (ushort v in s_chests[i]) wr.Write(v);
            var ds = s_doorSlots[i] ?? Array.Empty<byte>();
            wr.Write(ds.Length); wr.Write(ds);
        }
        wr.Write(s_slotRoom.Count);
        foreach (var (k, r) in s_slotRoom) { wr.Write(k); wr.Write(r); }
        wr.Write(s_born.Count);
        foreach (var (k, r) in s_born) { wr.Write(k); wr.Write(r); }
        foreach (int r in s_overlordRoom) wr.Write(r);
        for (int i = 0; i < s_w * s_h; i++) wr.Write(i >= s_visited.Length || s_visited[i]);
        return o.ToArray();
    }

    public static void LoadState(byte[] a)
    {
        s_active = false;
        s_running = s_home = s_ownPart = s_placePart = -1;
        s_slotRoom.Clear();
        s_born.Clear();
        s_ram = Array.Empty<byte[]>();
        s_travelHi = Array.Empty<int[]>();
        s_chests = Array.Empty<List<ushort>>();
        s_doorSlots = Array.Empty<byte[]>();
        Array.Fill(s_overlordRoom, -1);
        s_visited = Array.Empty<bool>();
        if (a == null || a.Length < 12)
            return;
        var rd = new System.IO.BinaryReader(new System.IO.MemoryStream(a));
        int first = rd.ReadInt32();
        bool old = first >= 0;   // the first layout: the parts' tilemaps and attribute tables only
        bool slots = first <= -3;
        int ranges = first <= -4 ? kPartRam.Length : kPartRam.Length - kNewPartRanges;
        s_head = old ? first : rd.ReadInt32();
        s_w = rd.ReadInt32(); s_h = rd.ReadInt32();
        s_cur = old ? dungeon_room_index : rd.ReadInt32();
        s_x0 = old ? (s_head & 15) * 0x200 : rd.ReadInt32();
        s_y0 = old ? (RoomStore.Grid(s_head) >> 4) * 0x200 : rd.ReadInt32();
        int n = s_w * s_h;
        s_ram = new byte[n][];
        s_travelHi = new int[n][];
        s_chests = new List<ushort>[n];
        s_doorSlots = new byte[n][];
        for (int i = 0; i < n; i++)
        {
            var r = s_ram[i] = new byte[kPartRamSize];
            if (old)
            {
                rd.Read(r, 0x2000, 0x4000);
                rd.Read(r, 0x12000, 0x2000);
                // The rest of a part's state as the game's loader made it: kept from the current part's (only its
                // tilemaps differ for the picture); the current one comes from WRAM below.
                foreach (var (adr, len) in kPartRam)
                    if (adr != 0x2000 && adr != 0x12000)
                        Buffer.BlockCopy(g_ram, adr, r, adr, len);
                s_travelHi[i] = (int[])RoomStore.CurTravelHi.Clone();
                s_chests[i] = new List<ushort>(RoomStore.ExtChestLocations);
                s_doorSlots[i] = DoorSlots.Snapshot();
                continue;
            }
            for (int j = 0; j < kPartRam.Length; j++)
                if (j < ranges)
                    rd.Read(r, kPartRam[j].adr, kPartRam[j].len);
                else   // (one value for the whole big room before)
                    Buffer.BlockCopy(g_ram, kPartRam[j].adr, r, kPartRam[j].adr, kPartRam[j].len);
            s_travelHi[i] = new int[RoomStore.CurTravelHi.Length];
            for (int j = 0; j < s_travelHi[i].Length; j++) s_travelHi[i][j] = rd.ReadInt32();
            s_chests[i] = new List<ushort>();
            for (int c = rd.ReadInt32(); c > 0; c--) s_chests[i].Add(rd.ReadUInt16());
            s_doorSlots[i] = slots ? rd.ReadBytes(rd.ReadInt32()) : DoorSlots.Snapshot();
        }
        for (int c = rd.ReadInt32(); c > 0; c--)
            s_slotRoom[rd.ReadInt32()] = rd.ReadInt32();
        if (first <= -4)
            for (int c = rd.ReadInt32(); c > 0; c--)
                s_born[rd.ReadInt32()] = rd.ReadInt32();
        if (rd.BaseStream.Position < rd.BaseStream.Length)   // (before: every overlord runs, no boss waits)
        {
            for (int i = 0; i < s_overlordRoom.Length; i++) s_overlordRoom[i] = rd.ReadInt32();
            s_visited = new bool[n];
            for (int i = 0; i < n; i++) s_visited[i] = rd.ReadBoolean();
        }
        s_active = true;
        // The current part's state is WRAM's (loaded with the state); its lists the kept ones.
        Restore(s_cur);
        s_uploadPending = true;
    }
}
