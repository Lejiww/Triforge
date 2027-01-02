using System;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

/// <summary>
/// The GD Editor's "Test here" (launch setting <c>--TF_TESTHERE=a:AA:X:Y:S</c> or <c>r:RRR:X:Y:S[:d]</c>, d: the room seen from the dark world: an area or a room
/// in hexadecimal, a 16-pixel tile of it, the moment of the story 0 beginning / 1 middle / 2 end). The editor starts
/// the game with the game data it is changing on a profile of its own (the player's saves untouched): no title, no file
/// to see - a new game file is made in the first place (the moment of the story's progress, a sword and a shield,
/// three hearts, or what <c>--TF_TESTKIT</c> asks: <see cref="Kit"/>) before the file select reads it, A pressed now
/// and then from the boot until it plays (the title, the file select, where to start), then Link is taken where the
/// editor asked: onto the area's tile (through an exit, as the game leaves a room), into the room onto its tile
/// (RoomArrival: an entrance like the game's nearest one, the view on him), or into a special area the game's own way,
/// Link where it brings him (the Master Sword's glade, Zora's Domain - swimming: the flippers given -: from the screen
/// beside, by the game's special switch; the Triforce's room: by the game's ending). testhere.log in the profile says each step: "testhere: ready" once Link is there,
/// "testhere: failed: why" when he cannot be (the editor reads it). Without the setting nothing of this runs.
/// <c>--TF_TESTHERE=start</c>: the game from its very start instead (a new file at the story's beginning, as the name
/// screen makes it: Link wakes up in his bed). Till Link is there the program shows a loading screen over the game
/// (<see cref="Covering"/>, the map's name <c>--TF_TESTNAME</c>) and runs the game's frames at once: the title, the
/// file select and the way there are never seen.
/// <c>--TF_TESTENEMY=type:variant:health</c>: this enemy alone before Link once he is there (<see cref="EnemyTrial"/>).
/// <c>--TF_TESTSPRITES=N</c>: every N frames once Link is there, the sprites' slots in testhere.log (type, state, behaviour,
/// picture, place).
/// </summary>
internal static class EditorTest
{
    private static bool s_room;
    private static bool s_dark;   // (":d" after the step: a room of the dark world, entered from it - its pots are skulls)
    private static int s_map, s_x, s_y, s_step, s_wait;
    private static long s_frame;
    private static int s_entered = -1;   // a room Link went into, written once he walks in it (its floor then set)
    private static bool s_wasIndoors;   // (Link coming out of a room: where he stands, logged)
    private static int s_area = -1;   // the area Link is in (another one, by a whirlpool, the bird, an edge: logged)
    private static int s_state;   // 0 waiting for the boot, 1 the file loading, 2 playing: taken there, 3 done, 4 a special area's way
    private static int s_way, s_wayStep, s_wayWait;   // a special area: the way tried, its step, the frames waited
    private static bool s_ready, s_failed, s_on, s_fromStart;
    private static long s_readyFrame = -10;
    private static string s_kit;

    /// <summary>The test started and Link not there yet: the program covers the game with a loading screen.</summary>
    public static bool Covering => s_on && !s_ready && !s_failed;

    /// <summary>Link is where the test asked (testhere: ready).</summary>
    public static bool IsReady => s_ready;

    /// <summary>Link could not be taken there (testhere: failed).</summary>
    public static bool HasFailed => s_failed;

    /// <summary>A test of the editor's is going on (started with the setting).</summary>
    public static bool Started => s_on;

    /// <summary>What the loading screen says is being got ready (the map's name the editor gives, else its number).</summary>
    public static string Target => s_fromStart ? "A new game, from the start" : Triforge.LaunchArgs.Get("TF_TESTNAME") is { Length: > 0 } n ? n : s_room ? $"Room {s_map:X}" : $"Area {s_map:X2}";

    // the game's ways into its special areas (Overworld_CheckSpecialSwitchArea): from that screen, through that exit, that way
    private static readonly (int Screen, int Exit, int Direction)[] kSpecialWays = { (0x00, 0x180, 8), (0x2d, 0x181, 2), (0x0f, 0x182, 8) };

    /// <summary>Started when the setting is given (the hooks then run); false otherwise.</summary>
    public static bool Start()
    {
        string at = Triforge.LaunchArgs.Get("TF_TESTHERE");
        if (string.IsNullOrEmpty(at)) return false;
        var p = at.Split(':');
        s_fromStart = p[0] == "start";
        if (p.Length < 4 && !s_fromStart) return false;
        s_on = true;
        if (s_fromStart) p = new[] { "a", "0", "0", "0", "0" };
        s_room = p[0] == "r";
        s_field = p[0] == "m";   // (a map of the game data's own: its id)
        s_map = Convert.ToInt32(p[1], 16);
        s_x = int.Parse(p[2]);
        s_y = int.Parse(p[3]);
        s_step = p.Length > 4 ? Math.Clamp(int.Parse(p[4]), 0, 2) : 1;
        s_dark = p.Skip(5).Contains("d");
        s_kit = Triforge.LaunchArgs.Get("TF_TESTKIT");
        Game.Events.Frame.Ended.Subscribe(f => { s_frame = f.Frame; Frame(); });
        int boot = 0;
        Game.Events.Input.Read.Subscribe(e =>
        {
            // (from the start: only till the file is loaded - the game's own start, Zelda's call, is the player's)
            if (s_state < 2 && !Game.World.IsPlaying && !(s_fromStart && main_module_index >= 5) && ++boot % 24 < 3) e.Held |= Buttons.A;
        });
        Game.Events.World.RoomEntered.Subscribe(e =>
        {
            // every room Link goes into (the first: the one asked; then the way he plays the place)
            if (s_state == 3) s_entered = e.Room.Number;
        });
        return true;
    }

    private static bool s_field;
    private static int s_spriteLog = -2;   // --TF_TESTSPRITES=N: every N frames once Link is there, the sprites' slots logged

    private static void Frame()
    {
        EnemyTrial.Frame();
        if (s_ready && s_frame % 12 == 0) PuzzleMonitor.Publish(GameFolders.Profile);
        if (s_spriteLog == -2) s_spriteLog = int.TryParse(Triforge.LaunchArgs.Get("TF_TESTSPRITES"), out int every) && every > 0 ? every : -1;
        if (s_spriteLog > 0 && s_ready && s_frame % s_spriteLog == 0)
            Log($"testhere: camera at frame {s_frame}: Link {Game.Link.X},{Game.Link.Y} bg2 {BitConverter.ToUInt16(g_ram, 0xE2)},{BitConverter.ToUInt16(g_ram, 0xE8)} bounds y {BitConverter.ToUInt16(g_ram, 0x600)}-{BitConverter.ToUInt16(g_ram, 0x602)} x {BitConverter.ToUInt16(g_ram, 0x604)}-{BitConverter.ToUInt16(g_ram, 0x606)} scroll {BitConverter.ToUInt16(g_ram, 0x618)},{BitConverter.ToUInt16(g_ram, 0x61A)},{BitConverter.ToUInt16(g_ram, 0x61C)},{BitConverter.ToUInt16(g_ram, 0x61E)} targets {BitConverter.ToUInt16(g_ram, 0x610)},{BitConverter.ToUInt16(g_ram, 0x612)},{BitConverter.ToUInt16(g_ram, 0x614)},{BitConverter.ToUInt16(g_ram, 0x616)}");
        if (s_spriteLog > 0 && s_ready && s_frame % s_spriteLog == 0)
            Log($"testhere: sprites at frame {s_frame}: " + string.Join(" ", Enumerable.Range(0, ActorTable.SlotCount).Where(k => sprite_state[k] != 0)
                .Select(k => $"{k}:{sprite_type[k]:X2}/s{sprite_state[k]:X}a{sprite_ai_state[k]}g{sprite_graphics[k]}e{sprite_E[k]}z{sprite_z[k]}f{sprite_floor[k]}@{(sprite_x_lo[k] | sprite_x_hi[k] << 8):X},{(sprite_y_lo[k] | sprite_y_hi[k] << 8):X}")));
        if (s_spriteLog > 0 && s_ready && s_frame % s_spriteLog == 0)   // (the OAM: each shown entry, b = drawn with a bank of its own graphics)
            Log($"testhere: oam at frame {s_frame}: " + string.Join(" ", Enumerable.Range(0, 128).Where(e => g_ram[0x801 + e * 4] < 0xE0)
                .Select(e => $"{e}:{g_ram[0x800 + e * 4]:X2},{g_ram[0x801 + e * 4]:X2}t{g_ram[0x802 + e * 4]:X2}f{g_ram[0x803 + e * 4]:X2}h{g_ram[0xA20 + e]:X}{(Triforge.ZeldaGame.Sprite.OamBank[e] != null ? "b" : "")}")));
        if (s_spriteLog > 0 && s_ready && s_frame % s_spriteLog == 0 && ZeldaRtl.Env.ppu is { } pp)   // (the OAM the PPU draws: its last upload)
            Log($"testhere: ppu oam at frame {s_frame}: " + string.Join(" ", Enumerable.Range(0, 128).Where(e => (pp.oam[e * 2] >> 8) < 0xE0)
                .Select(e => $"{e}:{pp.oam[e * 2] & 0xff:X2},{pp.oam[e * 2] >> 8:X2}t{pp.oam[e * 2 + 1] & 0x1ff:X3}f{pp.oam[e * 2 + 1] >> 9:X2}h{(pp.oam[0x100 + (e >> 3)] >> ((e & 7) * 2)) & 3}{(pp.oamBank[e] != null ? "b" + BankTileWords(pp.oamBank[e], pp.oam[e * 2 + 1] & 0x1ff) : "")}")));
        if (s_spriteLog > 0 && s_ready && s_frame == s_readyFrame + 30)   // (the sprites' own graphics: what each brings)
            Log("testhere: own banks: " + string.Join("; ", Enumerable.Range(0, ActorTable.SlotCount).Where(k => sprite_state[k] != 0)
                .Select(k => (SpriteId)sprite_type[k]).Distinct().Select(OwnGraphics.Describe)));
        if (s_spriteLog > 0 && s_ready && s_frame % s_spriteLog == 0)   // (the story's bytes of the game file: a scene played by the game or by an event, compared)
            Log($"testhere: story at frame {s_frame}: {string.Join(" ", Enumerable.Range(0xF3C5, 8).Select(a => g_ram[a].ToString("X2")))} map {savegame_map_icons_indicator:X2} pendants {link_which_pendants:X2} crystals {link_has_crystals:X2} ow02 {g_ram[0xF282]:X2} ow1B {g_ram[0xF29B]:X2} rupees {link_rupees_goal} bottle {Get_link_bottle_info(0)} sword {link_sword_type}");
        if (s_entered >= 0 && submodule_index == 0 && Game.World.IsPlaying)
        {
            Log($"testhere: into room {s_entered:X} at frame {s_frame}, Link at {Game.Link.X & 0x1ff},{Game.Link.Y & 0x1ff}, floor {(sbyte)dung_cur_floor}, keys {link_num_keys}");
            if (s_room && s_entered == s_map) Ready($"in room {s_map:X}, Link on tile {(Game.Link.X & 0x1ff) / 16},{((Game.Link.Y & 0x1ff) + 8) / 16}");
            s_entered = -1;
        }
        // (or a message already open: a sprite there speaks at once, Agahnim, Ganon)
        if (s_state == 3 && s_field && main_module_index == 9 && submodule_index == 0 && WorldBook.MapOf(Game.World.ModWorlds.Current) == s_map)
            Ready($"on map {s_map}, Link on tile {(Game.Link.X & 0xfff) / 16},{((Game.Link.Y & 0xfff) + 8) / 16}");
        if (s_state == 3 && !s_room && !s_field && s_map < 0x80 && (main_module_index == 9 && submodule_index == 0 || main_module_index == 0x0E) && player_is_indoors == 0 && overworld_area_index == s_map)
            Ready($"in area {s_map:X}, Link on tile {(Game.Link.X - (s_map & 7) * 512) / 16},{(Game.Link.Y - ((s_map & 0x3f) >> 3) * 512) / 16}");
        if (s_state == 3 && submodule_index == 0 && main_module_index == 9 && s_wasIndoors && player_is_indoors == 0)
        {
            Log($"testhere: out in area {overworld_screen_index:X} at frame {s_frame}, Link at {Game.Link.X},{Game.Link.Y}");
            s_wasIndoors = false;
        }
        if (player_is_indoors != 0 && main_module_index == 7) s_wasIndoors = true;
        if (s_state == 3 && submodule_index == 0 && main_module_index == 9 && player_is_indoors == 0 && overworld_screen_index != s_area)
        {
            if (s_area >= 0) Log($"testhere: in area {overworld_screen_index:X} at frame {s_frame}, Link at {Game.Link.X},{Game.Link.Y}");
            s_area = overworld_screen_index;
        }
        switch (s_state)
        {
            case 0:
                // before the file select reads the files: the new one in the first place
                NewFile();
                s_state = 1;
                break;
            case 1:
                if (s_fromStart && main_module_index == 7)
                {
                    s_state = 3;
                    Ready($"at the game's start (room {dungeon_room_index:X})");
                    break;
                }
                if (s_fromStart && main_module_index == 9 && submodule_index == 0 && Game.World.ModWorlds.Current is { } own)
                {
                    // a project's own start: outdoors on its starting map
                    s_state = 3;
                    Ready($"at the game's start (map {WorldBook.MapOf(own)}, Link on tile {(Game.Link.X & 0xfff) / 16},{((Game.Link.Y & 0xfff) + 8) / 16})");
                    break;
                }
                if (!s_fromStart && Game.World.IsPlaying && submodule_index == 0)
                {
                    s_state = 2; s_wait = 0;
                    Log($"testhere: playing: module {main_module_index:X}, room {dungeon_room_index:X}, progress {sram_progress_indicator}, flags {sram_progress_flags:X}, start {which_starting_point}");
                }
                break;
            case 2:
                if (!Game.World.IsPlaying || submodule_index != 0 || ++s_wait < 20) break;
                Log($"testhere: going to {(s_room ? "room" : s_field ? "map" : "area")} {s_map:X} tile {s_x},{s_y}");
                if (s_field)
                {
                    s_state = 3;
                    if (WorldBook.WorldOf(s_map) is { } to) Game.World.ModWorlds.Warp(to, 0, s_x, s_y);
                    else Fail($"the game data has no map {s_map}");
                }
                else if (s_room)
                {
                    s_state = 3;
                    if (s_dark) Game.World.IsDarkWorld = true;
                    RoomArrival.Enter(s_map, Math.Max(0, s_x), Math.Max(0, s_y));
                }
                else if (s_map >= 0x80)
                {
                    s_state = 4;
                    (s_way, s_wayStep, s_wayWait) = (s_map == 0x88 ? -1 : 0, 0, 0);
                }
                else
                {
                    s_state = 3;
                    Game.World.ModWorlds.Warp(null, s_map, s_x, s_y);
                }
                break;
            case 4:
                SpecialWay();
                break;
        }
    }

    // a special area, the game's own way: Link on the screen its way starts from, then the game's special switch (the
    // Triforce's room: the game's ending module, from the overworld); each way tried until the area is the one asked
    private static void SpecialWay()
    {
        s_wayWait++;
        switch (s_wayStep)
        {
            case 0:   // to the screen the way starts from
                int from = s_way < 0 ? 0x2c : kSpecialWays[s_way].Screen;
                Game.World.ModWorlds.Warp(null, from, 16, 16);
                (s_wayStep, s_wayWait) = (1, 0);
                break;
            case 1:   // there, still: the switch
                int screen = s_way < 0 ? 0x2c : kSpecialWays[s_way].Screen;
                if (s_wayWait > 1200) { Fail($"the screen {screen:X} the way into area {s_map:X} starts from was not reached"); return; }
                if (!(main_module_index == 9 && submodule_index == 0 && overworld_area_index == screen) || s_wayWait < 30) return;
                if (s_way < 0)
                {
                    main_module_index = 0x19;
                    submodule_index = 0;
                    subsubmodule_index = 0;
                }
                else
                {
                    var (_, exit, dir) = kSpecialWays[s_way];
                    dungeon_room_index = (ushort)exit;
                    g_ram[0x410] = g_ram[0x416] = link_direction = (byte)dir;
                    ushort way = (ushort)Overworld.DirToEnum(dir);
                    BitConverter.GetBytes(way).CopyTo(g_ram, 0x418);
                    BitConverter.GetBytes(way).CopyTo(g_ram, 0x69C);
                    submodule_index = 23;
                    main_module_index = 11;
                }
                (s_wayStep, s_wayWait) = (2, 0);
                break;
            case 2:   // arrived: the area asked, or the next way
                if (s_way < 0)
                {
                    if (main_module_index == 0x19 && subsubmodule_index >= 6 && overworld_area_index == 0x88) { s_state = 3; Ready("in the Triforce's room (the game's ending plays)"); }
                    else if (s_wayWait > 1500) Fail("the Triforce's room was not reached (the game's ending did not start)");
                    return;
                }
                if (s_wayWait < 20 || !(main_module_index == 0x0b && submodule_index == 0))
                {
                    if (s_wayWait > 1500) Fail($"the special area {s_map:X} was not reached (module {main_module_index:X}/{submodule_index:X})");
                    return;
                }
                if (overworld_area_index == s_map)
                {
                    s_state = 3;
                    Ready($"in the special area {s_map:X}, Link where the game's way brings him ({Game.Link.X},{Game.Link.Y})");
                }
                else if (++s_way < kSpecialWays.Length) (s_wayStep, s_wayWait) = (0, 0);
                else Fail($"no way of the game leads into area {s_map:X}");
                break;
        }
    }

    // a bank's words of an OAM tile (the sprite set's tables at VRAM 0x4000 and 0x5000): 0 = a blank tile
    private static int BankTileWords(Triforge.Snes.Ppu.AreaBank b, int tile)
    {
        int adr = 0x4000 + tile * 16, n = 0;
        for (int i = 0; i < 16; i++)
        {
            int a = adr + i;
            ushort w = a >= Triforge.Snes.Ppu.AreaBank.ObjFirst ? b.ObjChars[a - Triforge.Snes.Ppu.AreaBank.ObjFirst]
                : b.LowChars != null && a >= Triforge.Snes.Ppu.AreaBank.LowFirst ? b.LowChars[a - Triforge.Snes.Ppu.AreaBank.LowFirst] : (ushort)1;
            if (w != 0) n++;
        }
        return n;
    }

    private static void Ready(string where)
    {
        if (s_ready || s_failed) return;
        if (Triforge.LaunchArgs.Get("TF_TESTITEM") is { Length: > 0 } item)
        {
            if (!int.TryParse(item, out int id) || !ProjectItems.EquipForTest(id)) { Fail($"inventory item {item} is missing from the test copy"); return; }
            Log($"testhere: equipped project item {id} for practice");
        }
        if (Triforge.LaunchArgs.Get("TF_TESTENEMY") is { Length: > 0 } enemy)
        {
            if (EnemyTrial.Begin(enemy) is { } why) { Fail(why); return; }
            Log($"testhere: enemy {enemy} put before Link");
        }
        s_ready = true; s_readyFrame = s_frame;
        Log($"testhere: ready: {where} at frame {s_frame}");
    }

    private static void Fail(string why)
    {
        if (s_ready || s_failed) return;
        s_failed = true;
        s_state = 3;
        Log($"testhere: failed: {why}");
    }

    // a new file in the first place, as the name screen makes one, at the moment of the story asked, then loaded
    private static void NewFile()
    {
        byte[] s = ZeldaRtl.Env.sram;
        Array.Clear(s, 0, 0x500);
        for (int i = 0; i < 6; i++) BitConverter.GetBytes((ushort)0xa9).CopyTo(s, LoadGfx.kSrmOffs_Name + i * 2);
        BitConverter.GetBytes((ushort)0x55aa).CopyTo(s, 0x3e5);
        BitConverter.GetBytes((ushort)0xf000).CopyTo(s, 0x20c);
        BitConverter.GetBytes((ushort)0xf000).CopyTo(s, 0x20e);
        BitConverter.GetBytes((ushort)0xffff).CopyTo(s, LoadGfx.kSrmOffs_DiedCounter);
        s[0x36c] = s[0x36d] = 0x18;   // three hearts
        s[0x379] = 0xf8;              // what Link can do (the game's new file's)
        if (!s_fromStart)
        {
            s[0x359] = 1;                 // the fighter's sword
            s[0x35a] = 1;                 // the fighter's shield
            s[0x3c5] = (byte)(s_step + 1);   // the story's progress: 1 the sword got, 2 Zelda saved, 3 Agahnim beaten
            s[0x3c6] = 0x10;              // the intro seen (the house lit, no telepathy)
        }
        ModHost.Story.NewFile?.Invoke(s, 0);   // the game data's own start (its database: hearts, items...)
        if (!s_fromStart) Kit(s, s_kit);   // what the editor asked to test with (from the start: the game's own new file)
        if (!s_room && s_map == 0x81 && s[0x356] == 0)
        {
            Kit(s, "flippers=1");     // (Zora's Domain: the game's way into it is swimming)
            Log("testhere: the flippers given (the way into Zora's Domain is swimming)");
        }
        SelectFile.Intro_FixCksum(s, 0);
        ModHooks.FileMadeNew(1);   // (its data with it: a room's doors, chests... of an earlier test forgotten)
        Log(s_fromStart ? "testhere: a new file at the game's start" : $"testhere: a new file at the story's step {s_step}{(string.IsNullOrEmpty(s_kit) ? "" : ", with " + s_kit)}");
    }

    /// <summary>The sprites of the place gone: Link alone, nothing to hurt him nor to push him away.</summary>
    internal static void LinkAlone()
    {
        for (int k = 0; k < ActorTable.SlotCount; k++) sprite_state[k] = 0;
    }

    /// <summary>
    /// The options' preview of the sprite limit (the program's SceneMaker): a row of soldiers across the picture in the
    /// game's own sixteen places - more side by side than the console draws on a line.
    /// </summary>
    internal static void Crowd()
    {
        const int count = 16, step = 18, under = 32;
        int left = BG2HOFS_copy2 + 128 - count * step / 2;   // (the middle of the picture)
        for (int k = 0; k < count; k++)
            ActorQuery.SpawnGameSprite((int)SpriteId.GreenSwordSoldier, left + k * step, Game.Link.Y + under);
    }

    /// <summary>
    /// The options' preview of the soft shadows: four enemies of the sand around Link, some of those the game draws no
    /// shadow for.
    /// </summary>
    internal static void EnemiesOfTheSand()
    {
        foreach (var (x, y) in stackalloc[] { (-30, -26), (26, -30), (-40, 12), (36, 8) })
            ActorQuery.SpawnGameSprite((int)SpriteId.Leever, Game.Link.X + x, Game.Link.Y + y);
    }

    /// <summary>Those still under the sand come out of it at once.</summary>
    internal static void OutOfTheSand()
    {
        const int attacking = 2;   // (Sprite_71_Leever: out of the sand, after Link)
        for (int k = 0; k < ActorTable.SlotCount; k++)
            if (sprite_state[k] == 9 && sprite_type[k] == (int)SpriteId.Leever && sprite_ai_state[k] < attacking)
                (sprite_ai_state[k], sprite_delay_main[k]) = (attacking, 200);
    }

    /// <summary>
    /// What Link starts the test with, written into the new file (its first 0x500 bytes, the game's save layout): the
    /// editor's <c>--TF_TESTKIT</c>, "name=value" separated by ";" - hearts (1-20), magic (0-128), rupees, bombs, arrows;
    /// sword, shield, mail, gloves, boots, flippers, pearl (levels); keys (each dungeon's small keys), bigkeys=1 (every
    /// dungeon's big key, map and compass); items=Bow:2,Hookshot:1... (the Y items' levels, ItemId names).
    /// </summary>
    internal static void Kit(byte[] s, string kit)
    {
        if (string.IsNullOrEmpty(kit)) return;
        foreach (var part in kit.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv.Length < 2) continue;
            string k = kv[0].Trim().ToLowerInvariant(), v = kv[1].Trim();
            int.TryParse(v, out int n);
            switch (k)
            {
                case "hearts": s[0x36c] = s[0x36d] = (byte)(Math.Clamp(n, 1, 20) * 8); break;
                case "magic": s[0x36e] = (byte)Math.Clamp(n, 0, 128); break;
                case "rupees": BitConverter.GetBytes((ushort)Math.Clamp(n, 0, 999)).CopyTo(s, 0x360); BitConverter.GetBytes((ushort)Math.Clamp(n, 0, 999)).CopyTo(s, 0x362); break;
                case "bombs": s[0x343] = (byte)Math.Clamp(n, 0, 50); break;
                case "arrows": s[0x377] = (byte)Math.Clamp(n, 0, 70); break;
                case "sword": s[0x359] = (byte)Math.Clamp(n, 0, 4); break;
                case "mastersword": if (n > 0) { s[0x359] = Math.Max(s[0x359], (byte)2); s[0x300] |= 0x40; } break;   // (pulled out of its pedestal: the Lost Woods clear)
                case "shield": s[0x35a] = (byte)Math.Clamp(n, 0, 3); break;
                case "mail": s[0x35b] = (byte)Math.Clamp(n, 0, 2); break;
                case "gloves": s[0x354] = (byte)Math.Clamp(n, 0, 2); break;
                case "boots": s[0x355] = (byte)(n > 0 ? 1 : 0); s[0x379] = (byte)(n > 0 ? s[0x379] | 4 : s[0x379] & ~4); break;
                case "flippers": s[0x356] = (byte)(n > 0 ? 1 : 0); s[0x379] = (byte)(n > 0 ? s[0x379] | 2 : s[0x379] & ~2); break;
                case "pearl": s[0x357] = (byte)(n > 0 ? 1 : 0); break;
                case "keys":
                    for (int d = 0; d < 16; d++) s[0x37c + d] = (byte)Math.Clamp(n, 0, 9);   // (the game takes a dungeon's own as Link comes in)
                    break;
                case "bigkeys":
                    if (n > 0) for (int i = 0x364; i <= 0x369; i++) s[i] = 0xff;   // compass, big key, map of every dungeon
                    break;
                case "items":
                    foreach (var it in v.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var nl = it.Split(':');
                        if (!Enum.TryParse<ItemId>(nl[0].Trim(), true, out var id) || id is ItemId.None or ItemId.Bombs) continue;
                        int level = nl.Length > 1 && int.TryParse(nl[1], out int l) ? Math.Clamp(l, 0, 4) : 1;
                        s[0x340 + (int)id - 1] = (byte)level;
                        if (id == ItemId.Bottle && level > 0 && s[0x35c] == 0) s[0x35c] = (byte)BottleContent.Empty;   // (a bottle: one, empty)
                    }
                    break;
            }
        }
    }

    private static void Log(string s)
    {
        try { System.IO.File.AppendAllText(System.IO.Path.Combine(GameFolders.Profile, "testhere.log"), s + Environment.NewLine); } catch { }
    }
}
