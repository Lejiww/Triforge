using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// CodeDifference.ParallelWorldsRules: the small rules of Parallel Worlds' code that are not a table (VersionTables), each
/// with the address in its ROM. The game's own functions ask them where that code calls its own routine in the place of,
/// or before, the USA's. Its status display and item menu: Hud.ParallelWorlds.cs.
/// </summary>
internal static class ParallelWorlds
{
    /// <summary>What the fortune teller says: one of four, picked by the frame (07:FE15).</summary>
    public static ushort FortuneMessage => (ushort)((frame_counter & 3) == 0 ? 0xff : 0x100 + (frame_counter & 3));

    /// <summary>The dungeon's big chest is opened by what is the compass in the normal game, not by its big key (01:EC1A).</summary>
    public static bool HasChestKey => DungeonStore.IsMod(cur_palace_index_x2) ? DungeonStore.Has(cur_palace_index_x2, DungeonStore.Compass)
        : (link_compass & kUpperBitmasks[cur_palace_index_x2 >> 1]) != 0;

    /// <summary>The game's data is that hack's.</summary>
    public static bool On => GameCode.Has(CodeDifference.ParallelWorldsRules);

    /// <summary>It is Parallel Remodel, the easier one: the same rules but those asked with this, and without <see cref="Of123"/>'s.</summary>
    public static bool Remodel => GameCode.Has(CodeDifference.ParallelRemodelRules);

    /// <summary>A rule only 1.23 has. Parallel Remodel was made from version 1.1: at that place its ROM has the USA's code.</summary>
    public static bool Of123 => On && !Remodel;

    // ---------------------------------------------------------------- messages

    // 0E:FB64, FB72: with that crystal, the next message in the place of this one
    private static readonly (ushort Message, byte Crystal)[] kNextMessages =
        { (0xb4, 0x02), (0xb8, 0x10), (0xba, 0x01), (0xbe, 0x20), (0xc0, 0x04), (0xc2, 0x01), (0xc4, 0x08) };

    /// <summary>0E:C435, from RenderText_ParseMessage: the status display kept off the video memory while the message is
    /// there, and the message a crystal changes.</summary>
    public static void MessageStarts()
    {
        g_ram[Hud.kPwStatusHeld] = 1;
        for (int i = kNextMessages.Length - 1; i >= 0; i--)
            if (dialogue_message_index == kNextMessages[i].Message && (link_has_crystals & kNextMessages[i].Crystal) != 0)
                dialogue_message_index++;
        if (dialogue_message_index == 0x170)   // 0E:F3E0
            g_ram[0x4f2] = 0x40;
    }

    /// <summary>0E:C42C, from RenderText_FinalizeWindow.</summary>
    public static void MessageEnds() => g_ram[Hud.kPwStatusHeld] = 0;

    // ---------------------------------------------------------------- the time played

    // its save keeps it: hours, minutes, seconds, frames
    private const int kPlayed = 0x270, kPlayedRam = 0xF270;

    /// <summary>24:8310: the time played, a frame more (up to 99 hours).</summary>
    private static void CountTimePlayed()
    {
        for (int unit = 3; unit > 0; unit--)
        {
            if (++g_ram[kPlayedRam + unit] != 60)
                return;
            g_ram[kPlayedRam + unit] = 0;
        }
        g_ram[kPlayedRam] = (byte)Math.Min(g_ram[kPlayedRam] + 1, 99);
    }

    /// <summary>0C:E9F0, from FileSelect_HandleInput: each file's time, after the names' stripes.</summary>
    public static void DrawFileTimes()
    {
        ushort[] places = { 0x1461, 0x9461, 0x1462 };   // (video memory 6114, 6194, 6214: big endian)
        int at = 0x10FE;
        void Put(int v) { g_ram[at] = (byte)v; g_ram[at + 1] = (byte)(v >> 8); at += 2; }
        void Two(int n) { Put(0x2510 + n / 10 % 10); Put(0x2510 + n % 10); }
        for (int k = 0; k < 3; k++)
        {
            var file = ZeldaRtl.Env.sram.AsSpan(k * 0x500, 0x500);
            Put(places[k]);
            Put(0x0F00);
            if ((file[0x3e5] | file[0x3e6] << 8) != 0x55aa)
            {
                for (int i = 0; i < 8; i++)
                    Put(0x18A9);
                continue;
            }
            Put(0x257C);
            Put(0x257D);
            Put(0x257E);
            Two(file[kPlayed]);
            Put(0x257F);
            Two(file[kPlayed + 1]);
        }
        Put(0xFFFF);
    }

    // ---------------------------------------------------------------- its clock

    /// <summary>24:8008, each frame after the sprites (06:8361): the time played, and the clock while Link plays: an hour
    /// is three minutes.</summary>
    public static void EachFrame()
    {
        bool runs = main_module_index switch
        {
            7 => true,
            9 or 11 => submodule_index < 0x0d || submodule_index >= 0x8d,   // (CMP #$0D, BMI)
            14 => submodule_index == 2,
            _ => false,
        };
        if (!runs)
            return;
        CountTimePlayed();
        if (++g_ram[0xE003] != 3)
            return;
        g_ram[0xE003] = 0;
        if ((sbyte)(++g_ram[0xE002] - 60) < 0)
            return;
        g_ram[0xE002] = 0;
        if ((sbyte)(++g_ram[Hud.kPwMinutes] - 60) < 0)
            return;
        g_ram[Hud.kPwMinutes] = 0;
        g_ram[Hud.kPwHours]++;
        if (g_ram[Hud.kPwHours] >= 24)
            g_ram[Hud.kPwHours] = 0;
    }

    /// <summary>27:8BF1 (07:FF20), as a file is loaded: midnight, or noon once Zelda was brought home.</summary>
    public static void StartClock()
    {
        if (hud_cur_item is 0x14 or 0x0f)
            return;
        g_ram[Hud.kPwHours] = (byte)(sram_progress_indicator >= 2 ? Remodel ? 10 : 12 : 0);
        g_ram[Hud.kPwMinutes] = g_ram[0xE002] = 0;
    }

    /// <summary>05:EDE7 (24:83D0): it is half past four as Zelda speaks.</summary>
    public static void ZeldaTellsTheHour()
    {
        if (!Of123)
            return;
        g_ram[Hud.kPwHours] = 4;
        g_ram[Hud.kPwMinutes] = 30;
    }

    // ---------------------------------------------------------------- areas

    // the two mazes: their area, the way out of it that is always free, the areas walked towards in turn
    private static readonly byte[] kMazeOfGraves = { 0x3f, 0x2f, 0x38, 0x3f }, kMazeOfWoods = { 0x10, 0x19, 0x17, 0x10 },
        kRemodelsMazeOfGraves = { 0x38, 0x3f, 0x2f, 0x3f };

    /// <summary>07:F999 and 07:FC80, from HandleOverworldTransitions: the area entered from the cell walked into; in a
    /// maze its own area again, Link and the camera put a screen back, until the right way was walked.</summary>
    public static byte Maze(int from, int cell)
    {
        ref byte steps1 = ref g_ram[0x1cf4];
        ref byte steps2 = ref g_ram[0x1cf5];
        if (from == 0x37 && cell != 0x36)
            return Walk(ref steps1, Remodel ? kRemodelsMazeOfGraves : kMazeOfGraves, from, cell);
        steps1 = 0;
        if (from == 0x18 && cell != 0x20)
            return Walk(ref steps2, kMazeOfWoods, from, cell);
        steps2 = 0;
        return (byte)Overworld.GameAreaHead(cell);
    }

    /// <summary>An area walked through in a set order: seen and entered only by the game's own transition.</summary>
    public static bool IsMaze(int area) => (area & 0x7f) is 0x18 or 0x37;

    private static byte Walk(ref byte steps, byte[] way, int area, int cell)
    {
        bool right = cell == way[Math.Min((int)steps, 3)];
        if (right && steps >= 3)
        {
            sound_effect_2 = 0x1b;
            steps = 0;
            return (byte)Overworld.GameAreaHead(cell);
        }
        steps = (byte)(right ? steps + 1 : 0);
        int step = cell - area;   // (one cell sideways also from a row's end, or eight: a row up or down)
        int dx = step is 1 or -1 ? -step * 0x200 : 0, dy = step is 8 or -8 ? -step / 8 * 0x200 : 0;
        link_x_coord = (ushort)(link_x_coord + dx);
        BG1HOFS_copy2 = (ushort)(BG1HOFS_copy2 + dx);
        BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + dx);
        left_right_scroll_target = (ushort)(left_right_scroll_target + dx);
        left_right_scroll_target_end = (ushort)(left_right_scroll_target_end + dx);
        link_y_coord = (ushort)(link_y_coord + dy);
        BG1VOFS_copy2 = (ushort)(BG1VOFS_copy2 + dy);
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + dy);
        up_down_scroll_target = (ushort)(up_down_scroll_target + dy);
        up_down_scroll_target_end = (ushort)(up_down_scroll_target_end + dy);
        g_ram[0x700] = (byte)((area + dx / 0x200 + dy / 0x200 * 8) * 2);
        return (byte)area;
    }

    /// <summary>The areas left and entered through a mosaic (02:C4C0).</summary>
    public static bool FadesAt(byte area) => area is 0x11 or 0x0f ||
        (area & 0x3f) is 0x18 or 0x37 or 0x35 or 0x30 or 0x21 or 0x25 or 0x00 or 0x07 or 0x04;

    /// <summary>02:AFA3: an area's overlay.</summary>
    public static ushort Overlay(int area)
    {
        if (main_module_index == 0x1a && submodule_index == 0x20)   // 07:FAD0
            return 0x96;
        switch (area)
        {
            case 3: case 5: case 7: return 0x95;
            case 0x43: case 0x45: case 0x47: case 0x35: case 0x37: case 0x3f: return 0x9d;
            case 0x70: return (ushort)((Get_save_ow_event_info(0x70) & 0x20) != 0 ? 0x96 : 0x9f);
        }
        return (ushort)(GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2) || (area & 0x40) != 0 ? 0x9f : 0x96);
    }

    /// <summary>07:FC00: it rains before the morning, and in the other world but on its mountain.</summary>
    public static bool Rains()
    {
        if (GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2))
            return true;
        byte area = (byte)overworld_screen_index;
        return (area & 0x40) != 0 && area is not (0x43 or 0x45 or 0x47) &&
            !(area == 0x70 && (Get_save_ow_event_info(0x70) & 0x20) != 0);
    }

    /// <summary>02:83F0: the song (and the animated tiles) as Link comes out of a door.</summary>
    public static (byte Song, byte Tiles) SongAtLoad(byte area)
    {
        byte song = (byte)(Ram.Get_overworld_music(area) & 0xf);
        if (area is 3 or 5 or 7)
            return (Remodel ? (byte)2 : song, 0x58);
        if (area is 0x43 or 0x45 or 0x47)
            return ((byte)(savegame_is_darkworld == 0 || Remodel ? 9 : GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) ? 13 : 4), 0x58);
        return ((byte)(queued_music_control == 0xf2 ? 0xf3 : song), 0x5a);
    }

    /// <summary>02:C463 (21:C0C0, 07:FC24): the list's second half, another once the golden sword is Link's.</summary>
    public static void OtherSongs()
    {
        byte[] sets = VersionTables.Bytes("kPw_OwMusicSets2", new byte[0xc0]);
        int from = GearStory.Sword == 4 ? 0x60 : 0;
        if (GearStory.Sword == 4)   // (whatever the story's step)
            for (int i = 0; i < 64; i++)
                Set_overworld_music(i, Assets.GetAssetU8(Assets.kOwMusicSets_idx, 0x80 + i));
        for (int i = 0; i < 0x60; i++)
            Set_overworld_music(0x40 + i, sets[from + i]);
        Set_overworld_music(0x80, sets[from + 0x5f]);
        if ((overworld_screen_index & 0x40) != 0)
            Set_overworld_music(0x9f, 0x92);
    }

    // ---------------------------------------------------------------- people and items

    /// <summary>The item that is the pedestal's sword, with its music and light (09:876C, 87C9, 8885).</summary>
    public static int MasterSword => On ? 3 : 1;

    /// <summary>06:C8C6: what the fairy of the ponds makes of the thing thrown in.</summary>
    public static void FairyAnswers(int k)
    {
        bool dark = savegame_is_darkworld != 0;
        (byte gives, byte speech, ushort message) = sprite_graphics[k] switch
        {
            0x29 when !dark => ((byte)0x0f, (byte)1, (ushort)0x14f),
            0x0d when dark => ((byte)0x11, (byte)2, (ushort)0x14f),
            0x01 => ((byte)0x02, (byte)3, (ushort)0x14f),
            0x10 => ((byte)0x10, (byte)4, (ushort)0x14f),
            0x2b or 0x2c or 0x2d => ((byte)0x16, (byte)5, (ushort)0x8c),
            _ => (sprite_graphics[k], sprite_head_dir[k], (ushort)0x14d),
        };
        if (message == 0x14f && gives == 0x10)
            link_magic_consumption = 2;
        sprite_graphics[k] = gives;
        sprite_head_dir[k] = speech;
        Sprite.Sprite_ShowMessageUnconditional(message);
    }

    /// <summary>1D:C832 (07:FA50): the stone heads shoot at times of their own, not all together.</summary>
    public static bool MedusaShoots(int k)
    {
        if (sprite_delay_main[k] == 1)
            return true;
        if (sprite_delay_main[k] == 0)
            sprite_delay_main[k] = (byte)((sprite_subtype2[k] + frame_counter + sprite_y_lo[k] + sprite_x_lo[k]) & 0xfc);
        return false;
    }

    // ---------------------------------------------------------------- dungeons

    /// <summary>07:FEE2: the rooms with the tower's top's song.</summary>
    public static bool TowerTop() => dungeon_room_index is 0xa7 or 0xb4 or 0x87;

    /// <summary>01:C71B (07:F97A): the dungeon 0A's prize is a message, and pendants fall in the Light World only.
    /// False: the prize falls as the game's.</summary>
    public static bool PrizeByMessage()
    {
        if (savegame_is_darkworld != 0 || (cur_palace_index_x2 & 0xff) != 0x14)
            return false;
        savegame_has_master_sword_flags |= 0x20;
        dialogue_message_index = 0x9d;
        Misc.Main_ShowTextMessage();
        g_ram[0xF278] = 2;
        g_ram[0xF3C6] &= 0xfb;
        return true;
    }

    // ---------------------------------------------------------------- Link

    /// <summary>07:FF59: a dash goes on, and turns with the pad, as long as A is held; it stops at a slope into water.</summary>
    public static bool DashStops()
    {
        if ((joypad1L_last & 0x80) == 0)
            return true;
        byte pad = (byte)(joypad1H_last & 0xf);
        byte straight = (byte)(link_direction_facing switch { 0 => 8, 2 => 4, 4 => 2, _ => 1 });
        if (pad == 0 || pad == straight)
            return false;
        byte tile = player_is_indoors != 0 ? g_ram[0x114] : (byte)TileDetect.Overworld_GetTileAttributeAtLocation((ushort)(link_x_coord >> 3), link_y_coord);
        if (tile is 0x0e or 0x0f)
            return true;
        if (joypad1H_last is 0x0a or 0x05 or 0x09 or 0x06)
            pad &= 0xc;
        else
            pad = joypad1H_last;
        if (pad != link_direction_last)
        {
            link_direction_last = pad;
            link_direction = pad;
            link_some_direction_bits = pad;
            Player.Link_HandleMovingAnimation_FullLongEntry();
        }
        return false;
    }

    /// <summary>07:A420: the flute's place.</summary>
    public static bool AtWeatherVane() => overworld_screen_index == 0x3c && link_x_coord is >= 0x856 and < 0x8a9 && link_y_coord is >= 0xe2e and < 0xe81;

    /// <summary>07:FAB0: indoors the book is read; outdoors, and behind these doors, it only buzzes.</summary>
    public static bool BookOnlyBuzzes() => (byte)which_entrance is 0x03 or 0x37 or 0x38;

    /// <summary>07:FEC0: the mirror works at one place of the map only (by Link's coordinates, inside as outside).</summary>
    public static bool MirrorWorks() => link_y_coord is >= 0xb0 and < 0xf0 && link_x_coord is >= 0x8b0 and < 0x8f0;

    /// <summary>07:FDB0: the mirror does not take Link out of these.</summary>
    public static bool MirrorRefusedIndoors() => (cur_palace_index_x2 & 0xff) == 0xff || (byte)which_entrance is 0x41 or 0x5f or 0x61 or 0x4e or 0x68;

    /// <summary>07:FAE0: before the story's third step a sword hurts the armos knights as class 6. Null: the data's own.</summary>
    public static int? DamageColumn(byte type) => Of123 && type == 0x53 && damage_type_determiner < 3 && sram_progress_indicator < 3 ? 6 : null;

    /// <summary>05:FA14, 07:FA7F: the guards (types 41-45) are faster: on every fourth frame the whole pixels of their first way (across, or
    /// up and down when they do not go across) are those of twice the speed; in Parallel Remodel (07:FA80) on every second frame.</summary>
    public static void GuardMoves(int k)
    {
        Sprite.Sprite_MoveXY(k);
        if (!On || (Remodel ? (frame_counter & 1) == 0 : (frame_counter & 3) != 0) || sprite_type[k] is < 0x41 or > 0x45)
            return;
        static int More(byte v) => (sbyte)(v >> 3 | (v >= 0x80 ? 0xf0 : 0)) - ((sbyte)v >> 4);
        if (sprite_x_vel[k] != 0)
            Sprite.Sprite_SetX(k, Sprite.Sprite_GetX(k) + More(sprite_x_vel[k]));
        else if (sprite_y_vel[k] != 0)
            Sprite.Sprite_SetY(k, Sprite.Sprite_GetY(k) + More(sprite_y_vel[k]));
    }

    /// <summary>06:DC3F, 07:FF00: the picture of the sprites in two slots of the special area 80. Null: their own.</summary>
    public static byte? PictureInArea80(int k) => On && (byte)overworld_screen_index == 0x80 ? k switch { 10 => 0x8e, 14 => 0x8c, _ => null } : null;

    /// <summary>08:C69F, 07:FE22: the tile an item held up is drawn with (the pendants' places in the sheet).</summary>
    public static byte ReceiptTile(int item) => (byte)(!On ? 0x24 : item switch { 0x37 => 0x4c, 0x39 => 0x42, _ => 0x24 });

    /// <summary>1B:BC94, 07:FC35: the gate of the castle's kind opens as other doors once the story is at its third step, and only south-east.</summary>
    public static bool GateIsADoor() => (sram_progress_indicator & 0xf) >= 3 && link_y_coord >= 0x230 && link_x_coord >= 0x810;

    /// <summary>1B:BD63, D1D8: the way to the last quest: with the second quest's mark entrance 33 leads to 6A.</summary>
    public static byte EntranceTaken(byte entrance)
    {
        if (!On || entrance != 0x33 || g_ram[0xF358] == 0)
            return entrance;
        g_ram[0xF3C9] |= 0x20;
        g_ram[0xF278] = 2;
        g_ram[0xF3C6] &= 0xfb;
        return 0x6a;
    }

    /// <summary>0D:B249: Parallel Remodel's Ganon has less health than the game's; a value a mod gave him stays.</summary>
    public static byte Health(int type, byte health) => Remodel && type == 0xd6 && health == 0xff ? (byte)0x90 : health;

    /// <summary>1D:9527: what Ganon does after a warp, by the health he has left (state, frames).</summary>
    public static (byte State, byte Delay) GanonAfterWarp(byte health) => health switch
    {
        >= 0xe1 => (11, 40),
        >= 0xc1 => (14, 40),
        >= 0xa1 => (17, 104),
        >= 0x61 => (11, 40),
        _ => (17, 104),
    };

    /// <summary>0C:EC00: a new file with the name its credits tell of starts the second quest (7E:F358).</summary>
    public static void NewFile(byte[] sram, int slot)
    {
        ushort[] name = { 0x23, 0x48, 0x4d, 0x23, 0xa9, 0xa9 };
        for (int i = 0; i < name.Length; i++)
            if (System.BitConverter.ToUInt16(sram, slot + 0x3d9 + i * 2) != name[i])
                return;
        sram[slot + 0x358] = 8;
    }

    /// <summary>28:B8B0: the staff roll's last words depend on the seven tablets (7E:F27E, two for each, counted by the
    /// statistics) and on the second quest; the lines that are not for this player are empty ones (line 725).</summary>
    public static int CreditsLine(int line)
    {
        if (!On || line < 0x5aa / 2 || line >= 0x608 / 2)
            return line;
        bool shown = line < 0x5ea / 2 ? TabletsCounted == 14
            : line < 0x5f8 / 2 ? (byte)TabletsCounted < 14 && g_ram[0xF358] == 0
            : g_ram[0xF358] != 0;
        return shown ? line : 0x5aa / 2;
    }

    private static ushort TabletsCounted
    {
        get => System.BitConverter.ToUInt16(g_ram, 0xF27E);
        set => System.BitConverter.GetBytes(value).CopyTo(g_ram, 0xF27E);
    }

    private static readonly ushort[] kTablets = { 0x200, 0x400, 0x80, 0x10, 0x40, 0x100, 8 };   // (0E:BE14)

    /// <summary>28:B820: the statistics of the staff roll, each on its two lines (big letters): games played, heart containers,
    /// medallions, magic, the Master Sword, the time played, the tablets. What it adds to the upload; its new end.</summary>
    public static int CreditsStatistic(int which, int dst, int digits)
    {
        void Three(int a, int b, int c)
        {
            Set_vram_upload_data(dst + 2, (ushort)a);
            Set_vram_upload_data(dst + 3, (ushort)b);
            Set_vram_upload_data(dst + 4, (ushort)c);
        }
        int Yes(bool yes)
        {
            if (yes) Three(digits + 0xff42, digits + 0xff48, digits + 0xff66);
            else Three(0x3cc6, digits + 0xff27, digits + 0xff28);
            return dst + 5;
        }
        int value;
        switch (which)
        {
            case 0: value = System.BitConverter.ToUInt16(g_ram, 0xF405); break;
            case 1: value = g_ram[0xF36C] >> 3; break;
            case 2: value = (byte)(g_ram[0xF347] + g_ram[0xF348] + g_ram[0xF349]); break;
            case 3: value = System.BitConverter.ToUInt16(g_ram, 0xF37B); break;
            case 4: return Yes((g_ram[0xF359] & 4) != 0);
            case 5:   // 28:B700: hours and minutes
                Set_vram_upload_data(dst + 1, 0x900);
                int hours = g_ram[kPlayedRam], minutes = g_ram[kPlayedRam + 1];
                Three(digits + hours / 10 % 10, digits + hours % 10, 0x3cd6);
                Set_vram_upload_data(dst + 5, (ushort)(digits + minutes / 10 % 10));
                Set_vram_upload_data(dst + 6, (ushort)(digits + minutes % 10));
                return dst + 7;
            case < 13:
                bool has = (System.BitConverter.ToUInt16(g_ram, 0xF368) & kTablets[which - 6]) != 0;
                if (has) TabletsCounted++;
                return Yes(has);
            default: value = TabletsCounted >> 1; break;
        }
        if (value >= 1000) value = 999;
        Three(digits + value / 100, digits + value / 10 % 10, digits + value % 10);
        return dst + 5;
    }

    /// <summary>07:F8D2: the silver arrows (class 9, column 2) are strong once every crystal is there.</summary>
    public static byte SilverArrowDamage() => (byte)(g_ram[0xF358] != 0 ? link_has_crystals != 0 ? 7 : 1 : link_has_crystals == 0x7f ? 7 : 1);
}
