using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (several players on one computer): the other Links. The game knows one Link, by his place in memory; each of the others has a
/// memory of his own (<see cref="kOwn"/>), put in the game's place for the time of his turn: he walks, strikes, falls and lifts by the
/// game's own code. Between two frames the game's memory is one of them, <see cref="Here"/>: the one the game follows.
/// With one player nothing here runs.
/// </summary>
public static partial class Partners
{
    public const int Most = 4;
    private const int kWeapons = 10;

    // What belongs to one Link, from - to (not included).
    private static readonly (int From, int To)[] kOwn =
    {
        (0x20, 0x47), (0x48, 0x4E), (0x4F, 0x72), (0x78, 0x7A),   // his place, speed, what he does, the tiles he touches
        (0xA6, 0xAB), (0xEE, 0xFC),                               // his part of the room, his floor, the door he is in, his buttons
        (0x100, 0x10A), (0x114, 0x115),                           // his picture
        (0x202, 0x203), (0x208, 0x20B),                           // his item, his hearts filling
        (0x2C0, 0x2C3), (0x2C5, 0x2CD), (0x2DA, 0x2E4), (0x2E5, 0x2E9), (0x2EA, 0x2F0), (0x2F1, 0x2F2), (0x2F4, 0x2F9), (0x2FA, 0x2FB),
        (0x300, 0x310), (0x314, 0x378), (0x379, 0x37F),
        (0x3E9, 0x3EA), (0x3EF, 0x3F4), (0x3F5, 0x3FC), (0x3FD, 0x3FE),
        (0x474, 0x475), (0x476, 0x477), (0x47A, 0x47B), (0x4B8, 0x4BA),
        (0x600, 0x610),                                           // where his camera may go
        (0x656, 0x659),                                           // his items on X, L and R
        (0xB7B, 0xB80), (0xFB2, 0xFB3), (0xFC2, 0xFC6),           // held still, pushed; where he was
        (0xC180, 0xC1AB),                                         // where he comes back to after a fall
        (0xF36D, 0xF36F), (0xF372, 0xF374),                       // his hearts and his magic
    };

    private static readonly byte[][] s_own = new byte[Most][];
    private static readonly ExtStats.Own[] s_stats = new ExtStats.Own[Most];   // (his real hearts and magic, when a mod lifted the game's limits)
    private static readonly ushort[] s_buttons = new ushort[Most];
    private static readonly byte[] s_owner = new byte[kWeapons];   // whose each weapon and effect is
    private static int s_count = 1, s_home;

    /// <summary>How many Links there are.</summary>
    public static int Count => s_count;
    public static bool On => s_count > 1;
    /// <summary>Whose turn it is: the Link in the game's memory now.</summary>
    public static int Here { get; private set; }

    /// <summary>So many Links: those who come stand where the one the game follows is, with three hearts at least.</summary>
    /// <param name="slot">the computer plays them, and which of its players that is; -1: a person</param>
    public static void Play(int count, int slot = -1) => Play(count, asks: true, slot);

    // asks: may those who come play, or watch? (Not when they only come from another place.)
    private static void Play(int count, bool asks, int slot = -1)
    {
        count = Math.Clamp(count, 1, Most);
        while (s_count > count)
            Leave(s_count - 1);
        if (s_count == count)
            return;
        if (!On)
        {
            Array.Clear(s_owner);
            Array.Clear(s_down);
            s_place = Place();
        }
        byte hearts = link_health_current;
        link_health_current = Math.Max(hearts, Math.Min((byte)kBackWith, link_health_capacity));
        int first = s_count;
        for (; s_count < count; s_count++)
        {
            Copy(s_own[s_count] = new byte[kSize], toGame: false);
            (s_buttons[s_count], s_down[s_count], s_stats[s_count], s_computer[s_count], s_disguise[s_count], s_falls[s_count]) = (0, 0, default, (byte)(slot + 1), 0, default);
            s_zoomTo[s_count] = s_zoomNow[s_count] = s_zoomWas[s_count] = 1;
        }
        link_health_current = hearts;
        Counted();
        for (int i = first; asks && i < s_count; i++)
            ComesIn(i);
    }

    private static void ComesIn(int player)
    {
        int home = Turn(player), given = ExtStats.On ? ExtStats.Health : link_health_current, hearts = GameHost.Player.GetsUp(player, true, given);
        if (hearts > 0 && hearts != given)
            SetHearts(hearts);
        Turn(home);
        if (hearts <= 0)
            Watch(player);
    }

    /// <summary>That Link goes away (not the first one); those after him are one place lower.</summary>
    public static void Leave(int player)
    {
        if (player < 1 || player >= s_count)
            return;
        TakesPlaceOf(player);
        bool followed = Here == player;
        if (followed)
            Turn(Stands(0) ? 0 : NextStanding(player, 1));
        for (int i = player; i < s_count - 1; i++)
            (s_own[i], s_buttons[i], s_down[i], s_stats[i], s_spectators[i], s_computer[i], s_disguise[i], s_falls[i]) =
                (s_own[i + 1], s_buttons[i + 1], s_down[i + 1], s_stats[i + 1], s_spectators[i + 1], s_computer[i + 1], s_disguise[i + 1], s_falls[i + 1]);
        for (int i = player; i < s_count - 1; i++)
            (s_zoomTo[i], s_zoomNow[i], s_zoomWas[i]) = (s_zoomTo[i + 1], s_zoomNow[i + 1], s_zoomWas[i + 1]);
        for (int i = 0; i < s_count; i++)
            if (s_spectators[i].Follows is var f && f >= player)
                s_spectators[i].Follows = f == player ? 0 : f - 1;
        for (int k = 0; k < kWeapons; k++)
            s_owner[k] = (byte)(s_owner[k] == player ? 0 : s_owner[k] > player ? s_owner[k] - 1 : s_owner[k]);
        if (Here > player)
            Here--;
        s_count--;
        (s_own[s_count], s_buttons[s_count], s_down[s_count], s_computer[s_count], s_disguise[s_count], s_falls[s_count]) = (null, 0, 0, 0, 0, default);
        if (followed && EachPlays)
            FollowHere();
        if (!On && Here != 0)   // (the one left is the first one from now on)
            (s_own[0], Here) = (s_own[Here], 0);
        Counted();
    }

    /// <summary>One Link again, at once: no file is played any more.</summary>
    public static void Alone()
    {
        s_shows = false;
        (s_count, Here) = (1, 0);
        Counted();
    }

    private static void Counted()
    {
        _seen = _shown = null;
        if (ZeldaRtl.Env.ppu is { } ppu)
            ppu.ManyViews = On;
    }

    /// <summary>A state was loaded, with as many Links as it had.</summary>
    public static void AfterRestore()
    {
        if (On && Array.Exists(s_own, own => own != null && own.Length != kSize))   // (of a build where a Link kept other things: they come beside the first one)
        {
            int count = s_count;
            Array.Clear(s_own);
            Alone();
            Play(count, asks: false);
        }
        var (seen, shown) = On ? (_seen, _shown) : default;   // (what all of them see is the state's: the next frame keeps awake what is in it)
        Counted();
        (_seen, _shown) = (seen, shown);
    }

    /// <summary>A state's file was loaded: it holds one Link, the others come where he is.</summary>
    public static void AfterFileState() => (s_place, s_shows, s_passes) = (-1, false, false);

    /// <summary>A game file is being played: not the title, the files, the way out nor the end's pictures.</summary>
    public static bool FilePlayed => main_module_index is >= 6 and <= 0x13 or 0x15 or 0x16 or 0x18;

    /// <summary>The game starts again from a place of the file (a dungeon's mirror, the end of a game, a file just chosen): who plays stays, all arrive together.</summary>
    public static bool StartsAgain => main_module_index is 0x05 or 0x1b;

    /// <summary>A Link may come in now: the first one is up and moves.</summary>
    public static bool CanCome => main_module_index is 0x07 or 0x09 or 0x0b && submodule_index == 0 && link_health_current != 0;

    /// <summary>The players' weapons hurt the other Links too.</summary>
    public static bool HurtEachOther;

    /// <summary>A hash of the Links that are not in the game's memory, on from <paramref name="h"/>.</summary>
    internal static void Print(ref MomentPrint h)
    {
        if (!On)
            return;
        for (int i = 0; i < s_count; i++)
            if (i != Here && s_own[i] != null)
            {
                h.Add((uint)s_down[i]);
                h.Add(s_own[i]);
            }
        h.Add((uint)(s_count << 4 | Here));
    }

    /// <summary>What that player holds, in the game's bits (JoypadButtons), for the next frame.</summary>
    /// <param name="slot">the computer plays him, and which of its players he is; -1: a person</param>
    public static void Hold(int player, int buttons, int slot)
    {
        Mark(player, slot);
        Hold(player, buttons);
    }
    public static void Hold(int player, int buttons) => s_buttons[player] = (ushort)(IsComputer(player) ? OfComputer(player, buttons) : buttons);
    public static int Held(int player) => s_buttons[player];

    /// <summary>
    /// The frame's buttons for the Link in the game's memory, from the first player's: his own player's, for the game may follow another one since a
    /// door or a menu. A message, a scene of the story, the end of a game and the question where to start again answer to everybody; the title and the
    /// files to the first one.
    /// </summary>
    public static ushort ButtonsOfHere(ushort first)
    {
        s_buttons[0] = first;
        FollowOneWhoStands();
        GoOnFalling();
        s_followed = Here;
        int module = main_module_index;
        if (module <= 0x05 || module == 0x14)
            return first;
        if (module < 0x12 && !(module == 0x0e && submodule_index == 2))
            return IsSpectator(Here) ? (ushort)0 : s_buttons[Here];
        int all = 0;
        bool play = AnyPersonPlays;
        for (int i = 0; i < s_count; i++)
            if (!IsComputer(i) && (!IsSpectator(i) || module == 0x12 || !play))   // (all who play are the computer's: one who watches answers)
                all |= s_buttons[i];
        return (ushort)all;
    }

    private static bool AnyPersonPlays
    {
        get
        {
            for (int i = 0; i < s_count; i++)
                if (!IsComputer(i) && !IsSpectator(i))
                    return true;
            return false;
        }
    }

    private static readonly int kSize = Size();
    private static int Size()
    {
        int n = 0;
        foreach (var (from, to) in kOwn) n += to - from;
        return n;
    }

    private static void Copy(byte[] own, bool toGame)
    {
        int at = 0;
        foreach (var (from, to) in kOwn)
        {
            if (toGame) Array.Copy(own, at, g_ram, from, to - from);
            else Array.Copy(g_ram, from, own, at, to - from);
            at += to - from;
        }
    }

    /// <summary>That Link in the game's memory, the one there kept aside. Returns who was there.</summary>
    public static int Turn(int player)
    {
        int was = Here;
        if (player == was)
            return was;
        if (ExtStats.On)
            s_stats[was] = ExtStats.TakeOwn();
        Copy(s_own[was] ??= new byte[kSize], toGame: false);
        Copy(s_own[player], toGame: true);
        if (ExtStats.On)
            ExtStats.GiveOwn(s_stats[player]);
        Here = player;
        return was;
    }

    /// <summary>A value of that Link's memory, wherever it is now.</summary>
    public static byte Of(int player, int address)
    {
        if (player == Here)
            return g_ram[address];
        int at = 0;
        foreach (var (from, to) in kOwn)
        {
            if (address >= from && address < to)
                return s_own[player][at + address - from];
            at += to - from;
        }
        return g_ram[address];
    }

    public static ushort X(int player) => (ushort)(Of(player, 0x22) | Of(player, 0x23) << 8);
    public static ushort Y(int player) => (ushort)(Of(player, 0x20) | Of(player, 0x21) << 8);

    /// <summary>That Link's hearts, in eighths, and his magic: the real ones when a mod lifted the game's limits.</summary>
    public static int Health(int player) => !ExtStats.On ? Of(player, 0xF36D) : player == Here ? ExtStats.Health : With(player, () => ExtStats.Health);
    public static int Magic(int player) => !ExtStats.On ? Of(player, 0xF36E) : player == Here ? ExtStats.Magic : With(player, () => ExtStats.Magic);
    private static int With(int player, Func<int> value)
    {
        int home = Turn(player);
        try { return value(); }
        finally { Turn(home); }
    }

    private static bool s_inTurn;

    /// <summary>It is the turn of one the game does not follow.</summary>
    public static bool OthersTurn => s_inTurn;

    /// <summary>The room asks what is under their feet, for all of them.</summary>
    internal static bool SeveralStand => On && !s_inTurn;

    /// <summary>
    /// The others' turns, just after Link's own: <paramref name="turn"/> is what the game does each frame for the one who plays (his menu,
    /// his items, his moves), the camera where his own stands. One of them may open the menu, or take everybody through a door: true, the
    /// game goes on with him, from his camera. True too in one's own turn: there is nothing more to do for him.
    /// </summary>
    public static bool EachOther(Action turn)
    {
        if (s_inTurn)
            return true;
        int home = Here;
        byte module = main_module_index, sub = submodule_index;
        if (sub != 0 || trigger_special_entrance != 0)
        {
            Passes();
            DungBigRoom.EndTurns(dungeon_room_index);
            return false;   // (the first one is on his way already)
        }
        if (s_passes && Of(Here, 0x4B) != 12)   // (not in the middle of a pipe: once he is out)
            Gather();
        else if (Place() == s_place)
            s_made = DungBigRoom.Made;
        else if (!WalksOn())
            Arrive();
        EaseGlide();
        (s_part[home], s_switches[home], s_came[home]) = (DungBigRoom.WholePart(), room_transitioning_flags, false);
        var camera = g_ram[0xE0..0xEC];
        var follows = g_ram[0x618..0x620];
        var half = (BG1HOFS_subpixel, BG1VOFS_subpixel);
        var bar = g_ram[kBar..(kBar + kBarSize)];
        byte barSent = flag_update_hud_in_nmi;
        ushort area = current_area_of_player, scrolls = overworld_screen_trans_dir_bits2;
        int room = dungeon_room_index;
        void Back()
        {
            camera.CopyTo(g_ram, 0xE0);
            follows.CopyTo(g_ram, 0x618);
            (BG1HOFS_subpixel, BG1VOFS_subpixel) = half;
            (current_area_of_player, overworld_screen_trans_dir_bits2) = (area, scrolls);
        }
        if (Strikes)
            Strike();
        for (int i = 0; i < s_count; i++)
        {
            if (i == home)
                continue;
            Turn(i);
            if (IsSpectator(i))
            {
                Watches();
                continue;
            }
            if (!DungBigRoom.BeginTurn())
                continue;
            EaseGlide();
            TakeCamera();
            overworld_screen_trans_dir_bits2 = 0;
            Nmi.NMI_ReadJoypads(s_buttons[i]);
            var weapons = Weapons();
            s_inTurn = true;
            OpenWorld.BeginVisit(link_x_coord, link_y_coord);
            try
            {
                turn();
                if (main_module_index == module && submodule_index == sub)
                    GoOut();
                if (main_module_index != module || submodule_index != sub)
                    OpenWorld.Settle();
            }
            finally
            {
                OpenWorld.EndVisit();
                s_inTurn = false;
            }
            Mine(weapons, i);
            GoesThrough();
            if (main_module_index != module || submodule_index != sub)
            {
                Passes();
                DungBigRoom.EndTurns(room);
                Hud.Hud_Rebuild();
                return true;
            }
            Fill();
            if (Strikes)
                Strike();
            Back();
        }
        Turn(home);
        DungBigRoom.EndTurns(room);
        bar.CopyTo(g_ram, kBar);
        flag_update_hud_in_nmi = barSent;
        if (Together)
            StayTogether();
        return false;
    }

    // What the game does for Link after his moves: a room's edge, a door, the area's border.
    private static void GoOut()
    {
        if (IsDown(Here))
            return;
        if (player_is_indoors != 0)
        {
            if (main_module_index == 7)
                Dungeon.ForPartner();
            if (main_module_index == 7 && submodule_index == 0 && is_standing_in_doorway == 0)
                Dungeon.Dungeon_TryScreenEdgeTransition();
            return;
        }
        if (main_module_index != 9)
            return;
        current_area_of_player = (ushort)((link_y_coord & 0x1e00) >> 5 | (link_x_coord & 0x1e00) >> 8);
        Overworld.Overworld_UseEntrance();
        if (main_module_index == 9 && submodule_index == 0)
            Overworld.OverworldHandleTransitions();
    }

    // His hearts and his magic fill up (Hud_RefillLogic, whose rupees, bombs and arrows belong to all).
    private static void Fill()
    {
        if (ExtStats.On)   // (past the game's limits)
        {
            ExtStats.FillsAside();
            return;
        }
        if (link_magic_filler != 0)
        {
            if (link_magic_power >= 128)
                (link_magic_power, link_magic_filler) = (128, 0);
            else
            {
                link_magic_filler--;
                link_magic_power++;
                if ((frame_counter & 3) == 0 && sound_effect_1 == 0)
                    sound_effect_1 = 45;
            }
        }
        if (link_hearts_filler == 0 || (frame_counter & 7) != 0)
            return;
        if (link_health_current >= link_health_capacity)
        {
            (link_health_current, link_hearts_filler) = (link_health_capacity, 0);
            return;
        }
        link_health_current = (byte)Math.Min(link_health_current + 8, link_health_capacity);
        link_hearts_filler = (byte)Math.Max(link_hearts_filler - 8, 0);
        if (sound_effect_2 == 0)
            sound_effect_2 = 13;
    }

    // ---- A fall, a last heart ----

    private const int kDownFor = 300, kBackWith = 0x18;   // five seconds, three hearts
    private static readonly int[] s_down = new int[Most];

    /// <summary>That Link has no heart left: he lies there, and comes back beside the others; or he is out (<see cref="IsSpectator"/>).</summary>
    public static bool IsDown(int player) => s_down[player] > 0;

    /// <summary>The Link of this turn has no heart left. False: he was the last one standing, and it is the game's own end.</summary>
    public static bool Falls()
    {
        bool stands = false;
        for (int i = 0; i < s_count; i++)
            stands |= i != Here && !IsDown(i);
        if (!stands)
            return false;
        s_down[Here] = kDownFor;
        link_health_current = link_hearts_filler = 0;
        Player.Link_ResetProperties_C();
        Lie();
        return true;
    }

    /// <summary>The end of a game: all of them begin again with the same hearts.</summary>
    internal static void AllWith(byte hearts)
    {
        int home = Here;
        for (int i = 0; i < s_count; i++)
        {
            Turn(i);
            s_down[i] = 0;
            s_falls[i] = default;
            link_health_current = hearts;
        }
        Turn(home);
    }

    private static void Lie()
    {
        link_direction_facing = 2;
        player_unk1 = 1;
        some_animation_timer_steps = 5;
        link_give_damage = link_auxiliary_state = link_incapacitated_timer = draw_water_ripples_or_grass = 0;
        link_x_vel = link_y_vel = link_direction = 0;
        link_disable_sprite_damage = 1;
    }

    /// <summary>The turn of one who lies there: true while he does.</summary>
    public static bool Lies()
    {
        if (!IsDown(Here))
            return false;
        if (IsSpectator(Here))
        {
            Watches();
            return true;
        }
        if (--s_down[Here] > 0)
        {
            if (IsBelow(Here)) StaysBelow();
            else Lie();
            return true;
        }
        int hearts = GameHost.Player.GetsUp(Here, false, IsBelow(Here) ? s_falls[Here].Hearts : kBackWith);
        if (hearts <= 0)
            Watch(Here);
        if (IsSpectator(Here))
            return true;
        s_falls[Here] = default;
        StandsAgain(hearts);
        return false;
    }

    // Where another one stands, with the part of the room and the floor he is on.
    private static readonly (int From, int To)[] kStands = { (0x20, 0x24), (0xA6, 0xAB), (0xEE, 0xEF), (0x476, 0x477), (0x600, 0x610), (0xC180, 0xC1AB) };
    private static void ComeTo(int other)
    {
        foreach (var (from, to) in kStands)
            for (int a = from; a < to; a++)
                g_ram[a] = Of(other, a);
        (link_x_coord_prev, link_y_coord_prev) = (link_x_coord, link_y_coord);
        is_standing_in_doorway = 0;
    }

    /// <summary>He fell where one cannot stay (a hole with nothing below, deep water): back where he came in, by himself. The others play on.</summary>
    public static void ComesBack()
    {
        (link_x_coord, link_y_coord) = (link_x_coord_cached, link_y_coord_cached);
        (link_x_coord_prev, link_y_coord_prev) = (link_x_coord, link_y_coord);
        if (player_is_indoors != 0)
        {
            (room_bounds_y, room_bounds_x) = (new RoomBounds { a0 = room_scroll_vars_y_vofs1_cached, a1 = room_scroll_vars_y_vofs2_cached, b0 = room_bounds_y.b0, b1 = room_bounds_y.b1 },
                                              new RoomBounds { a0 = room_scroll_vars_x_vofs1_cached, a1 = room_scroll_vars_x_vofs2_cached, b0 = room_bounds_x.b0, b1 = room_bounds_x.b1 });
            (quadrant_fullsize_x, quadrant_fullsize_y) = (quadrant_fullsize_x_cached, quadrant_fullsize_y_cached);
            (link_quadrant_x, link_quadrant_y) = (link_quadrant_x_cached, link_quadrant_y_cached);
            Dungeon.Dungeon_AdjustQuadrant();
        }
        link_direction_facing = link_direction_facing_cached;
        link_is_on_lower_level = link_is_on_lower_level_cached;
        link_is_on_lower_level_mirror = link_is_on_lower_level_mirror_cached;
        is_standing_in_doorway = is_standing_in_doorway_cahed;
        link_visibility_status = 0;
        countdown_for_blink = 0x90;
        Player.Link_ResetStateAfterDamagingPit();
        TakeCamera();
        if (link_health_current == 0 && !Falls())
            End();
    }

    // Nobody stands any more: the game's own end, as Link_ControlHandler has it.
    private static void End()
    {
        (mapbak_TM, mapbak_TS) = (TM_copy, TS_copy);
        saved_module_for_menu = main_module_index;
        main_module_index = 18;
        submodule_index = 1;
        countdown_for_blink = 0;
    }

    // ---- Together from one place to the next ----

    private static int s_place;
    private static bool s_passes;   // somebody goes through a door inside a room: the place's number stays, everybody goes with him as well
    private static void Passes() => s_passes |= main_module_index == 7 && submodule_index == 1;
    private static int Place() => player_is_indoors != 0 ? dungeon_room_index : 0x10000 + overworld_screen_index;

    // The followed one walked into another part of a mod's big room: each of them may be in his own.
    private static bool WalksOn()
    {
        if (player_is_indoors == 0 || s_place >= 0x10000 || DungBigRoom.Made != s_made || !DungBigRoom.IsPart(s_place))
            return false;
        s_place = Place();
        return true;
    }
    private static int s_made;   // which of them it was (DungBigRoom.Made)

    private static readonly int[] s_part = { -1, -1, -1, -1 };      // the part of the big room each was whole in
    private static readonly byte[] s_switches = new byte[Most];      // what the door he is in changes (room_transitioning_flags)
    private static readonly byte[] s_outside = new byte[Most];       // how long he has been out of it
    private static readonly bool[] s_came = new bool[Most];          // he is in another part than the one he comes back to after a fall

    // The one whose turn it is walks from a part of a mod's big room into another: what the way into another room does of a Link. His floor, when the
    // door changes it; and where he comes back to after a fall. (The mod does it for the one the game follows: it knows only him.)
    private static void GoesThrough()
    {
        int part = DungBigRoom.WholePart();
        if (!DungBigRoom.Active || main_module_index != 7)
        {
            (s_part[Here], s_switches[Here]) = (-1, 0);
            return;
        }
        if (room_transitioning_flags != 0)
            s_switches[Here] = room_transitioning_flags;
        s_outside[Here] = (byte)(is_standing_in_doorway != 0 || part < 0 ? 0 : Math.Min(s_outside[Here] + 1, 0xff));
        if (part >= 0 && part != s_part[Here])
        {
            bool came = s_part[Here] >= 0;
            s_part[Here] = part;
            if (came && (s_switches[Here] & 1) != 0)
                link_is_on_lower_level_mirror = link_is_on_lower_level ^= 1;
            s_came[Here] |= came;
        }
        if (s_outside[Here] < 6)
            return;
        s_switches[Here] = 0;
        if (!s_came[Here] || link_player_handler_state is not (0 or 17) || link_auxiliary_state != 0 || link_incapacitated_timer != 0)
            return;
        s_came[Here] = false;
        Player.CacheCameraProperties();
    }

    // What stays each one's own when all come into another place: his buttons, his items, his hearts and his magic.
    private static readonly (int From, int To)[] kKept = { (0xF0, 0xFC), (0x202, 0x203), (0x656, 0x659), (0xF36D, 0xF36F), (0xF372, 0xF374) };

    // The place is another one. The followed one walked on in the open world: the others stay where they are, unless they no longer can.
    private static void Arrive()
    {
        if (!OpenWorld.Active || OpenWorld.CrossedTo != overworld_screen_index)
        {
            Gather();
            return;
        }
        s_place = Place();
        for (int i = 0; i < s_count; i++)
            if (i != Here && !IsDown(i) && !OpenWorld.MayStay(X(i), Y(i)))
                Join(i, Here);
    }

    /// <summary>Another player is in the area of that sprite's place.</summary>
    public static bool AnyIn(int sprite)
    {
        int x = Sprite.Sprite_GetX(sprite), y = Sprite.Sprite_GetY(sprite);
        for (int i = 0; i < s_count; i++)
            if (i != Here && !IsDown(i) && Math.Abs(X(i) - x) < 0x100 && Math.Abs(Y(i) - y) < 0x100)
                return true;
        return false;
    }

    /// <summary>The place is another one: the others come in with the one the game followed there, where he stands.</summary>
    private static void Gather()
    {
        (s_place, s_passes, s_made) = (Place(), false, DungBigRoom.Made);
        OpenWorld.CrossedTo = -1;
        int home = Here;
        var first = new byte[kSize];
        Copy(first, toGame: false);
        for (int i = 0; i < s_count; i++)
        {
            if (i == home)
                continue;
            Turn(i);
            var kept = Array.ConvertAll(kKept, k => g_ram[k.From..k.To]);
            Copy(first, toGame: true);
            for (int k = 0; k < kKept.Length; k++)
                kept[k].CopyTo(g_ram, kKept[k].From);
            bool below = IsBelow(i);
            int hearts = IsDown(i) && !IsSpectator(i) ? GameHost.Player.GetsUp(i, false, below ? s_falls[i].Hearts : kBackWith) : kBackWith;
            if (hearts <= 0)
                Watch(i);
            s_falls[i] = default;
            if (IsSpectator(i))
            {
                s_spectators[i].Looks = false;
                Hide();
                continue;
            }
            s_down[i] = 0;
            if (link_health_current == 0 || below)
                SetHearts(hearts);
        }
        if (Health(home) != 0)
            (s_down[home], s_falls[home]) = (0, default);
        Array.Fill(s_part, -1);
        Array.Clear(s_switches);
        Array.Clear(s_came);
        Array.Clear(s_glide);
        Turn(home);
    }

    // ---- What each one sees ----

    /// <summary>The player whose view is drawn; -1: the game's own camera, all there is with one player.</summary>
    public static int Viewing = -1;

    /// <summary>The picture is in parts: the world shows, not a map nor the menu of the one who opened it.</summary>
    public static bool Split => On && !OneScreen && !SharesPicture && ExtZoom.ShowsWorld && !(main_module_index == 0x0e && submodule_index == 1) && (Persons > 1 || SeesElsewhere);

    /// <summary>A mod gives all of them one picture for a while: what the game's own camera shows, as near as with one player.</summary>
    public static bool SharesPicture;

    /// <summary>
    /// Each has a view of his own now: they play. (A door everybody goes through: the game's own, for all; so too in a mod's picture for all, and
    /// while a mod leads the camera of those who are in one picture.)
    /// </summary>
    public static bool Apart => EachPlays && !SharesPicture && !(OneScreen && ExtCamera.Active);

    /// <summary>Each of them does as he likes now, whatever the picture shows.</summary>
    public static bool EachPlays => On && ExtZoom.ShowsWorld && main_module_index switch
    {
        // (what the game does in the room, all of them where they are: a lock, the shutters, a wall that breaks, the water, the pegs, the stairs inside it)
        0x07 => submodule_index is 0 or 3 or 4 or 5 or 8 or 9 or 10 or 11 or 12 or 13 or 16 or 22 or 23 or 24 or 26,
        0x09 or 0x0b => submodule_index == 0,
        _ => main_module_index == 0x0e,
    };

    // Where the game's camera stands for the Link in its memory: he is in the middle, and it stays in his part of the place.
    private static (int X, int Y) Camera()
    {
        bool room = player_is_indoors != 0;
        int x = link_x_coord - (room ? 0x78 : 0x7c), y = link_y_coord - (room ? 0x6c : 0x60);
        if (room && LooksAround(Here))
        {
            var (l, r, t, b) = Room();
            return (Math.Clamp(x, l, r), Math.Clamp(y, t, b));
        }
        if (room)
        {
            int qx = quadrant_fullsize_x >> 1, qy = quadrant_fullsize_y >> 1;
            return (Math.Clamp(x, room_bounds_x[qx], Math.Max(room_bounds_x[qx], room_bounds_x[qx + 2])) + s_glide[Here].X,
                    Math.Clamp(y, room_bounds_y[qy], Math.Max(room_bounds_y[qy], room_bounds_y[qy + 2])) + s_glide[Here].Y);
        }
        var (left, right, top, bottom) = OpenWorld.Active ? OpenWorld.RangeFor(x, y, link_x_coord, link_x_coord, link_y_coord, link_y_coord) : OpenWorld.CameraRange;
        return (Math.Clamp(x, left, Math.Max(left, right)), Math.Clamp(y, top, Math.Max(top, bottom)));
    }

    // Before a way out of a mod's big room, his view goes inside the part he leaves from (DungBigRoom.GlideBeforeExit); back to him, if he walks away.
    private static readonly (int X, int Y)[] s_glide = new (int, int)[Most];
    private static readonly bool[] s_glides = new bool[Most];

    internal static void Glides(int dx, int dy)
    {
        s_glide[Here] = (s_glide[Here].X + dx, s_glide[Here].Y + dy);
        s_glides[Here] = true;
    }

    private static void EaseGlide()
    {
        var (x, y) = s_glide[Here];
        if (!s_glides[Here] && (x | y) != 0)
            s_glide[Here] = (x - Math.Clamp(x, -4, 4), y - Math.Clamp(y, -4, 4));
        s_glides[Here] = false;
    }

    // In the open world, how far it may go follows him.
    private static void TakeRange()
    {
        if (!OpenWorld.Active)
            return;
        var (left, right, top, bottom) = OpenWorld.RangeFor(link_x_coord - 0x7c, link_y_coord - 0x60, link_x_coord, link_x_coord, link_y_coord, link_y_coord);
        WriteWord(0x600, top); WriteWord(0x602, bottom); WriteWord(0x604, left); WriteWord(0x606, right);
    }
    private static void WriteWord(int at, int value) => (g_ram[at], g_ram[at + 1]) = ((byte)value, (byte)(value >> 8));

    // The game's camera there, and the places of Link that move it.
    private static void FollowHere()
    {
        if (!ExtCamera.Active || Apart)   // (a mod leads it: it stays there, if that is what shows)
            TakeCamera();
    }
    private static void TakeCamera()
    {
        TakeRange();
        var (x, y) = Camera();
        int dx = (short)(x - BG2HOFS_copy2), dy = (short)(y - BG2VOFS_copy2), quarters = ZeldaRtl.Bg1ShiftQuarters();
        (BG2HOFS_copy2, BG2VOFS_copy2) = ((ushort)x, (ushort)y);
        (BG1HOFS_copy2, BG1VOFS_copy2) = ((ushort)(BG1HOFS_copy2 + (dx * quarters >> 2)), (ushort)(BG1VOFS_copy2 + (dy * quarters >> 2)));
        if (player_is_indoors != 0)
        {
            camera_x_coord_scroll_low = (ushort)((DungBigRoom.Active ? DungBigRoom.CamX(x) : x & 0x1ff) + 0x7f);
            camera_y_coord_scroll_low = (ushort)((DungBigRoom.Active ? DungBigRoom.CamY(y) : y & 0x1ff) + 0x77);
            (camera_x_coord_scroll_hi, camera_y_coord_scroll_hi) = ((ushort)(camera_x_coord_scroll_low + 2), (ushort)(camera_y_coord_scroll_low + 2));
            return;
        }
        (camera_x_coord_scroll_low, camera_y_coord_scroll_low) = ((ushort)(x + 0x85), (ushort)(y + 0x6d));
        (camera_x_coord_scroll_hi, camera_y_coord_scroll_hi) = ((ushort)(x + 0x83), (ushort)(y + 0x6b));
    }

    // ---- His status bar ----

    private const int kBar = hud_tile_indices_buffer_offset, kBarSize = 2 * Hud.kStatusTilesMost;

    /// <summary>The status bar's tiles for that player: his hearts, his magic, his item.</summary>
    internal static ushort[] Bar(int player)
    {
        int home = Turn(player);
        var kept = g_ram[kBar..(kBar + kBarSize)];
        byte sent = flag_update_hud_in_nmi;
        Hud.Hud_Rebuild();
        var tiles = new ushort[Hud.StatusDisplayTiles];
        for (int i = 0; i < tiles.Length; i++)
            tiles[i] = Get_hud_tile_indices_buffer(i);
        if (GameHost.Menus.LaysOutHud)
            GameHost.Menus.LayoutHud(tiles);
        kept.CopyTo(g_ram, kBar);
        flag_update_hud_in_nmi = sent;
        Turn(home);
        return tiles;
    }

    /// <summary>That player's view: the side space of his own camera, and its shift from the game's.</summary>
    public static void View(int player, out int left, out int right, out int bottom, out int shiftX, out int shiftY)
    {
        if (player == Here || !EachPlays)
        {
            ZeldaRtl.ComputeSideSpace(false, out left, out right, out bottom, out shiftX, out shiftY);
            return;
        }
        int home = Turn(player);
        var (h, v) = (BG2HOFS_copy2, BG2VOFS_copy2);
        var part = WholeRoom(player);
        TakeRange();
        var (x, y) = Camera();
        (BG2HOFS_copy2, BG2VOFS_copy2) = ((ushort)x, (ushort)y);
        try { ZeldaRtl.ComputeSideSpace(false, out left, out right, out bottom, out shiftX, out shiftY); }
        finally
        {
            (BG2HOFS_copy2, BG2VOFS_copy2) = (h, v);
            PartAgain(part);
            Turn(home);
        }
        shiftX += (short)(x - h);
        shiftY += (short)(v - y);
    }

    /// <summary>The same for a picture as large as the player's own, while a larger one is drawn.</summary>
    internal static void ViewAsOwn(int player, out int left, out int right, out int bottom, out int shiftX, out int shiftY)
    {
        int l = 0, r = 0, b = 0, x = 0, y = 0;
        ZeldaRtl.AsOwn(() => { View(player, out l, out r, out b, out x, out y); return 0; });
        (left, right, bottom, shiftX, shiftY) = (l, r, b, x, y);
    }

    private static (int Left, int Right, int Top, int Bottom)? _seen;   // all the views together, in the world: what is around each one is awake
    private static (int Left, int Right, int Top, int Bottom)? _shown;  // those of them that are on a screen
    internal static (int Left, int Right, int Top, int Bottom)? Seen => _shown;
    private static readonly (int Left, int Right, int Top, int Bottom)[] s_sees = new (int, int, int, int)[Most];
    /// <summary>What one of them sees of it, while each has a view (<see cref="Seen"/>).</summary>
    internal static (int Left, int Right, int Top, int Bottom) Sees(int player) => s_sees[player];

    /// <summary>A frame ran: what all of them see of the world, for what is in it to be awake.</summary>
    public static void SeeAround()
    {
        s_followed = Here;
        _seen = _shown = null;
        if (ZeldaRtl.Env.ppu is not { } ppu)
            return;
        if (!Together)
            s_shows = false;
        else
            FollowAll();
        if (!EachPlays)
            return;
        if (ShowsAll)
        {
            ViewAll(out int left, out int right, out int bottom, out int sx, out int sy);
            (left, right, bottom) = (Math.Clamp(left, 0, ppu.extraLeftRight), Math.Clamp(right, 0, ppu.extraLeftRight), Math.Clamp(bottom, 0, ppu.extraBottomMax));
            _seen = _shown = (BG2HOFS_copy2 + sx - left, BG2HOFS_copy2 + sx + 256 + right, BG2VOFS_copy2 - sy, BG2VOFS_copy2 - sy + 224 + bottom);
        }
        else if (SharesPicture)
        {
            ZeldaRtl.ComputeSideSpace(false, out int left, out int right, out int bottom, out int sx, out int sy);
            (left, right, bottom) = (Math.Clamp(left, 0, ppu.extraLeftRight), Math.Clamp(right, 0, ppu.extraLeftRight), Math.Clamp(bottom, 0, ppu.extraBottomMax));
            _seen = (BG2HOFS_copy2 + sx - left, BG2HOFS_copy2 + sx + 256 + right, BG2VOFS_copy2 - sy, BG2VOFS_copy2 - sy + 224 + bottom);
        }
        bool common = ShowsAll && Apart, apart = Apart;
        for (int i = 0; i < s_count; i++)
        {
            if (common && !IsComputer(i))
                continue;   // (the common picture is theirs; one of the computer's may be out of it)
            bool near = ppu.Grown && IsNear(i);   // (the picture is larger for another one only)
            var (sides, under) = near ? (ppu.ownLeftRight, ppu.ownBottomMax) : (ppu.extraLeftRight, ppu.extraBottomMax);
            int left, right, bottom, sx, sy;
            if (near)
                ViewAsOwn(i, out left, out right, out bottom, out sx, out sy);
            else
                View(i, out left, out right, out bottom, out sx, out sy);
            (left, right, bottom) = (Math.Clamp(left, 0, sides), Math.Clamp(right, 0, sides), Math.Clamp(bottom, 0, under));
            var sees = s_sees[i] = (BG2HOFS_copy2 + sx - left, BG2HOFS_copy2 + sx + 256 + right, BG2VOFS_copy2 - sy, BG2VOFS_copy2 - sy + 224 + bottom);
            _seen = With(_seen, sees);
            if (!IsComputer(i) && apart)
                _shown = With(_shown, sees);
        }

        static (int, int, int, int) With((int Left, int Right, int Top, int Bottom)? box, (int Left, int Right, int Top, int Bottom) one) => box is not { } had ? one
            : (Math.Min(had.Left, one.Left), Math.Max(had.Right, one.Right), Math.Min(had.Top, one.Top), Math.Max(had.Bottom, one.Bottom));
    }

    /// <summary>How far they see past the console's screen on each side (<see cref="ViewReach"/>); null: as with one player.</summary>
    public static (int Left, int Right, int Top, int Bottom)? Reach => _seen is not { } s ? null
        : (BG2HOFS_copy2 - s.Left, s.Right - BG2HOFS_copy2 - 256, BG2VOFS_copy2 - s.Top, s.Bottom - BG2VOFS_copy2 - 224);

    // The weapons that are there; those that come in a Link's turn are his.
    private static readonly byte[] s_weapons = new byte[kWeapons];
    internal static byte[] Weapons()
    {
        for (int k = 0; k < s_weapons.Length; k++)
            s_weapons[k] = ancilla_type[k];
        return s_weapons;
    }
    internal static void Mine(byte[] before, int player)
    {
        for (int k = 0; k < before.Length; k++)
            if (ancilla_type[k] != 0 && ancilla_type[k] != before[k])
                s_owner[k] = (byte)player;
    }

    /// <summary>Weapon or effect k is about to run: with the Link whose it is; a dungeon's prize or the flute on the ground, with the nearest one.</summary>
    public static int BeginWeapon(int k)
    {
        Before();
        if (ancilla_type[k] is 0x29 or 0x36)
            return Turn(Nearest(Ancilla.Ancilla_GetX(k), Ancilla.Ancilla_GetY(k), carried: false));
        return k < kWeapons && s_owner[k] < s_count ? Turn(s_owner[k]) : Here;
    }

    // What there was, and what the game was doing, before a sprite or a weapon ran.
    private static readonly byte[] s_before = new byte[kWeapons];
    private static byte s_module, s_sub;
    private static void Before()
    {
        for (int k = 0; k < s_before.Length; k++)
            s_before[k] = ancilla_type[k];
        (s_module, s_sub) = (main_module_index, submodule_index);
    }

    /// <summary>
    /// After <see cref="BeginSprite"/> or <see cref="BeginWeapon"/>: what came meanwhile is his (the thing he holds up); the game goes on with him when it
    /// takes him somewhere (a crystal's scene, the flute's bird), else with the one before. A message stops nobody's view.
    /// </summary>
    public static void End(int home)
    {
        Mine(s_before, Here);
        if (s_through)
        {
            (s_through, s_passes) = (false, true);
            if (Here != home)
            {
                TakeCamera();
                Hud.Hud_Rebuild();
            }
            (s_camera, s_follows) = (null, null);
            return;
        }
        if (s_camera != null)
        {
            s_camera.CopyTo(g_ram, 0xE0);
            s_follows.CopyTo(g_ram, 0x618);
            (s_camera, s_follows) = (null, null);
        }
        if (Here == home || main_module_index == s_module && submodule_index == s_sub || main_module_index == 0x0e && submodule_index == 2)
        {
            Turn(home);
            return;
        }
        TakeCamera();
        Passes();
        Hud.Hud_Rebuild();
    }

    // ---- Each other, when the players chose so ----

    /// <summary>What one does with a weapon reaches the others too.</summary>
    public static bool Strikes => HurtEachOther && s_count > 1;

    private static readonly byte[] kHurt = { 8, 4, 2 };   // a heart, by his mail (as a bomb's)
    private const int kPush = 24;

    // The sword, the hammer or the charge of the Link of this turn, on the others.
    private static void Strike()
    {
        bool sword = link_sword_type is > 0 and < 0x80;
        if (IsDown(Here) || player_oam_y_offset == 0x80 || (link_position_mode & 0x10) != 0 || link_is_running != 0 && !sword)
            return;   // (the net catches no player)
        Sprite.SpriteHitBox at = default;
        Sprite.Player_SetupActionHitBox(ref at);
        if (at.r8_xhi == 0x80 || link_is_running == 0 && (link_item_in_hand & 10) == 0 && !sword)
            return;
        int me = Here, x = link_x_coord, y = link_y_coord;
        byte floor = link_is_on_lower_level;
        for (int i = 0; i < s_count; i++)
            if (i != me)
                Struck(i, at, floor, X(i) - x, Y(i) - y, hurts: true);
        Turn(me);
    }

    // A blow reaches that place: the Link who stands there is pushed that way, and wounded.
    private static bool Struck(int player, Sprite.SpriteHitBox at, byte floor, int wayX, int wayY, bool hurts)
    {
        if (IsDown(player))
            return false;
        Turn(player);
        if ((countdown_for_blink | link_disable_sprite_damage | link_auxiliary_state | link_cape_mode | link_visibility_status) != 0
            || link_is_on_lower_level != floor || flag_block_link_menu == 2 || flag_is_link_immobilized != 0)
            return false;
        int x = link_x_coord + 2, y = link_y_coord + 6;
        (at.r4_spr_xlo, at.r10_spr_xhi, at.r6_spr_xsize) = ((byte)x, (byte)(x >> 8), 12);
        (at.r5_spr_ylo, at.r11_spr_yhi, at.r7_spr_ysize) = ((byte)y, (byte)(y >> 8), 14);
        if (!Sprite.CheckIfHitBoxesOverlap(ref at))
            return false;
        int far = Math.Max(1, Math.Max(Math.Abs(wayX), Math.Abs(wayY)));
        link_actual_vel_x = (byte)(sbyte)(kPush * wayX / far);
        link_actual_vel_y = (byte)(sbyte)(kPush * wayY / far);
        g_ram[0xc7] = link_actual_vel_z = kPush >> 1;
        link_z_coord = 0;
        link_incapacitated_timer = 19;
        link_auxiliary_state = 1;
        if (hurts)
            link_give_damage = kHurt[Math.Min(link_armor, (byte)2)];
        else
            countdown_for_blink = 24;   // (a boomerang on its way back)
        return true;
    }

    /// <summary>Weapon k of the Link of this turn reached another one: his arrow, his rods' shots, his beam; his boomerang and his hookshot only push.</summary>
    public static bool Shot(int k)
    {
        int me = Here;
        Sprite.SpriteHitBox at = default;
        Ancilla.Ancilla_SetupHitBox(k, ref at);
        int way = ancilla_dir[k] & 3;
        bool hit = false;
        for (int i = 0; i < s_count && !hit; i++)
            hit = i != me && Struck(i, at, ancilla_floor[k], way == 2 ? -1 : way == 3 ? 1 : 0, way == 0 ? -1 : way == 1 ? 1 : 0,
                                    hurts: ancilla_type[k] is not (5 or 0x1f));
        Turn(me);
        return hit;
    }

    /// <summary>A bomb of the Link of this turn goes off: what it does to him, to the others too.</summary>
    public static void Blast(int k, Action<int> blast)
    {
        int me = Here;
        for (int i = 0; i < s_count; i++)
            if (i != me && !IsDown(i))
            {
                Turn(i);
                blast(k);
            }
        Turn(me);
    }

    /// <summary>A pot, a stone or an enemy that one of them threw, on its way.</summary>
    public static void Thrown(int k)
    {
        int me = Here, x = Sprite.Sprite_GetX(k), y = Sprite.Sprite_GetY(k) - sprite_z[k] + 8;
        Sprite.SpriteHitBox at = default;
        (at.r0_xlo, at.r8_xhi, at.r2) = ((byte)x, (byte)(x >> 8), 15);
        (at.r1_ylo, at.r9_yhi, at.r3) = ((byte)y, (byte)(y >> 8), 8);
        bool hit = false;
        for (int i = 0; i < s_count && !hit; i++)
            hit = Struck(i, at, sprite_floor[k], (sbyte)sprite_x_vel[k], (sbyte)sprite_y_vel[k], hurts: true);
        Turn(me);
        if (hit)
            Sprite.Sprite_ApplyRicochet(k);
    }

    // ---- In a dark room ----

    /// <summary>The layer of that player's lamp's light: its shift from the game's, for the light to go with his own Link, and where in it he stands.</summary>
    public static (int X, int Y, int AtX, int AtY) Lamp(int player)
    {
        int home = Turn(player);
        var (bg2x, bg2y, bg1x, bg1y) = (BG2HOFS_copy2, BG2VOFS_copy2, BG1HOFS_copy2, BG1VOFS_copy2);
        var (x, y) = Camera();
        (BG2HOFS_copy2, BG2VOFS_copy2) = ((ushort)x, (ushort)y);
        Dungeon.OrientLampLightCone();
        var shift = ((short)(BG1HOFS_copy2 - bg1x) - (short)(x - bg2x), (short)(bg1y - BG1VOFS_copy2) - (short)(bg2y - y),
                     link_x_coord + 8 - x + BG1HOFS_copy2, link_y_coord + 12 - y + BG1VOFS_copy2);
        (BG2HOFS_copy2, BG2VOFS_copy2, BG1HOFS_copy2, BG1VOFS_copy2) = (bg2x, bg2y, bg1x, bg1y);
        Turn(home);
        return shift;
    }

    private static readonly (int X, int Y)[] s_lampAt = new (int, int)[Most];   // where each other lamp's light has its Link
    private static readonly Action<int> s_lampBegins = i => { if (i < 0) DungeonWideView.ConeOfLink(); else (DungeonWideView.ConeX, DungeonWideView.ConeY) = s_lampAt[i]; };

    /// <summary>All of them are in the picture: the others' lamps light it too (<paramref name="shiftX"/>, <paramref name="shiftY"/>: the picture's shift).</summary>
    public static void OthersLamps(Snes.Ppu ppu, int shiftX, int shiftY)
    {
        ppu.moreLightCount = 0;
        if (!LampsOfAll || player_is_indoors == 0 || hdr_dungeon_dark_with_lantern == 0)
            return;
        ppu.lightBegins = s_lampBegins;
        for (int i = 0; i < s_count; i++)
        {
            if (i == Here || IsDown(i))
                continue;
            var (x, y, atX, atY) = Lamp(i);
            s_lampAt[ppu.moreLightCount] = (atX, atY);
            ppu.moreLights[ppu.moreLightCount++] = (x + shiftX, y + shiftY);
        }
    }

    /// <summary>What the sprites say to Link anew each frame (Sprite_Main), for the others too.</summary>
    public static void EachForgets()
    {
        OffPlatforms();
        int home = Here;
        for (int i = 0; i < s_count; i++)
        {
            if (i == home)
                continue;
            Turn(i);
            if (submodule_index == 0)
                drag_player_x = drag_player_y = 0;
            byte_7E0FB2 = flag_is_sprite_to_pick_up;
            flag_is_sprite_to_pick_up = 0;
            byte_7E0379 = 0;
            link_unk_master_sword = 0;
            link_prevent_from_moving = 0;
        }
        Turn(home);
    }

    /// <summary>Another Link's sword on sprite k, when the one in his turn did not strike it.</summary>
    public static byte OthersStrike(int k, Func<int, byte> strike)
    {
        int here = Here;
        byte struck = 0;
        for (int i = 0; i < s_count && struck == 0; i++)
            if (i != here && (Of(i, 0x3C) != 0 || Of(i, 0x372) != 0 || Of(i, 0x301) != 0))
            {
                Turn(i);
                struck = strike(k);
            }
        Turn(here);
        return struck;
    }

    /// <summary>Draws the other Links: each by the game's own code, his pieces given to the layer above with his tiles.</summary>
    public static void DrawOthers(Action body)
    {
        int home = Here;
        bool hidden = OnlyKept = KeepsPictures && LinkParts.HidesAll;
        var (kept, camX, camY) = (new byte[0x2A0], BG2HOFS_copy2, BG2VOFS_copy2);
        Array.Copy(g_ram, 0x800, kept, 0, kept.Length);
        for (int i = 0; i < s_count; i++)
        {
            if (i == home || IsSpectator(i))
                continue;
            Turn(i);
            for (int e = 0; e < 128; e++)
                g_ram[0x801 + e * 4] = 0xf0;
            (BG2HOFS_copy2, BG2VOFS_copy2) = ((ushort)(link_x_coord - kAt), (ushort)(link_y_coord - kAt));
            LinkParts.Shows = hidden;
            body();
            LinkParts.Shows = false;
            (BG2HOFS_copy2, BG2VOFS_copy2) = (camX, camY);
            GameHost.Player.DrawPartner(i, link_x_coord - kAt, link_y_coord - kAt, Tiles());
        }
        Turn(home);
        Array.Copy(kept, 0, g_ram, 0x800, kept.Length);
        DrawSpectators();
    }

    /// <summary>A mod asked what the Links look like (the pictures of those hidden are made too).</summary>
    public static bool KeepsPictures;
    /// <summary>The others' pictures are made now for who asks, and not shown: a mod draws them itself.</summary>
    public static bool OnlyKept { get; private set; }
    /// <summary>The Link the game follows, whoever's turn it is now: the one it draws itself.</summary>
    public static int Followed => On ? Math.Min(s_followed, s_count - 1) : 0;
    private static int s_followed;

    private const int kAt = 112;   // (where he stands on the console's screen, for his drawing)

    // The video memory's first sprite tiles (0x4000, 0x400 words) with this Link's own: what Nmi puts there for the first one.
    private static readonly ushort[] s_tiles = new ushort[0x400];
    private static ushort[] Tiles()
    {
        Array.Copy(ZeldaRtl.Env.vram, 0x4000, s_tiles, 0, s_tiles.Length);
        void Put(int at, byte[] from, int src, int bytes)
        {
            for (int b = 0; b < bytes; b += 2)
                s_tiles[at + b / 2] = (ushort)(from[src + b] | from[src + b + 1] << 8);
        }
        var sheet = Assets.kLinkGraphics;
        int body = link_dma_graphics_index >> 1, up = Misc.kLinkDmaSources1[body] - 0x8000, low = Misc.kLinkDmaSources2[body] - 0x8000;
        Put(0x000, sheet, up, 0x40); Put(0x100, sheet, up + 0x200, 0x40);
        Put(0x020, sheet, low, 0x40); Put(0x120, sheet, low + 0x200, 0x40);
        Put(0x040, sheet, Misc.kLinkDmaSources3[link_dma_var1 >> 1] - 0x8000, 0x20);
        Put(0x140, sheet, Misc.kLinkDmaSources3[link_dma_var2 >> 1] - 0x8000, 0x20);
        int sword = Misc.kLinkDmaSources4[link_dma_var3 >> 1], shield = link_dma_var4 == 0x8b ? 0xe099 : Misc.kLinkDmaSources5[link_dma_var4 >> 1];
        int other = Misc.kLinkDmaSources6[link_dma_var5];
        Put(0x050, g_ram, sword, 0x40); Put(0x150, g_ram, sword + 0x180, 0x40);
        Put(0x070, g_ram, shield, 0x40); Put(0x170, g_ram, shield + 0xc0, 0x40);
        Put(0x090, g_ram, other, 0x40); Put(0x190, g_ram, other + Misc.kLinkDmaSources7[(link_dma_var5 & 0xf8) >> 3], 0x40);
        return s_tiles;
    }

    /// <summary>Sprite k is about to run: with the Link nearest to it; one that is carried, with a Link who carries something.</summary>
    public static int BeginSprite(int k)
    {
        Before();
        int x = Sprite.Sprite_GetX(k), y = Sprite.Sprite_GetY(k);
        switch (sprite_type[k])
        {
            case 0xed:   // a platform on its rail: the one nearest to its middle leads it
                return Turn(Nearest(x - 8, y - 16, carried: false));
            case 0xae or 0xaf or 0xb0 or 0xb1 when sprite_graphics[k] >= 3 && InPipe() is >= 0 and var inside:   // a pipe with somebody in it: nobody else
                if (inside == Here)
                    return Here;
                s_camera = g_ram[0xE0..0xEC];
                s_follows = g_ram[0x618..0x620];
                int home = Turn(inside);
                TakeCamera();   // (his way through it moves the camera: his own, not the one of the Link the game follows)
                return home;
        }
        return Turn(Nearest(x, y, carried: sprite_state[k] == 10));
    }

    private static byte[] s_camera, s_follows;

    // The one in a pipe: out of sight, or on his way in (nothing can hurt him any more).
    private static int InPipe()
    {
        int enters = -1;
        for (int i = 0; i < s_count; i++)
            if (!IsDown(i))
            {
                if (Of(i, 0x4B) == 12)
                    return i;
                if (Of(i, 0x37B) != 0)
                    enters = i;
            }
        return enters;
    }

    private static bool s_through;
    /// <summary>The Link of this turn comes out of a pipe: the others come out with him.</summary>
    internal static void Through() => s_through = true;

    /// <summary>What those on a platform hold, all together: any of them leads it.</summary>
    internal static byte HeldOnBoard()
    {
        byte held = joypad1H_last;
        for (int i = 0; i < s_count; i++)
            if (i != Here && Of(i, 0x2F5) != 0)
                held |= Of(i, 0xF0);
        return held;
    }

    /// <summary>The end of a dungeon: the hearts and the magic of the others are full too.</summary>
    internal static void AllFull() => EachOfTheOthers(() => (link_health_current, link_magic_power, link_hearts_filler, link_magic_filler) = (link_health_capacity, 128, 0, 0));

    // A platform under his feet no more (another one's cane made it go, or it went without him): he may fall again.
    private static void OffPlatforms()
    {
        int home = Here;
        for (int i = 0; i < s_count; i++)
            if (Of(i, 0x2F5) != 0 && Of(i, 0x4B) != 12)
            {
                Turn(i);
                if (!SpriteMain.StandsOnAPlatform())
                    player_on_somaria_platform = 0;
            }
        Turn(home);
    }

    /// <summary>The same thing for each of the others who stand, in their turn.</summary>
    internal static void EachOfTheOthers(Action act)
    {
        int home = Here;
        for (int i = 0; i < s_count; i++)
            if (i != home && !IsDown(i))
            {
                Turn(i);
                act();
            }
        Turn(home);
    }

    private static int Nearest(int x, int y, bool carried)
    {
        int best = Here, least = int.MaxValue;
        for (int i = 0; i < s_count; i++)
        {
            int far = Math.Abs(X(i) - x) + Math.Abs(Y(i) - y) + (IsDown(i) || carried && (Of(i, 0x308) & 0x80) == 0 ? 0x4000 : 0);
            if (far < least)
                (best, least) = (i, far);
        }
        return best;
    }
}
