using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.ZeldaRtl;

namespace Triforge.ZeldaGame;

/// <summary>
/// Faithful port of zelda3-reference/src/player.c - Link's player module.
/// All RAM variables accessed through Ram.*, assets through Assets, VRAM through ZeldaRtl.Env.vram.
/// </summary>
public static partial class Player
{
    internal static bool g_ApplyLinksMovementToCamera_called;

    // Player state constants
    public const byte kPlayerState_Ground = 0;
    public const byte kPlayerState_FallingIntoHole = 1;
    public const byte kPlayerState_RecoilWall = 2;
    public const byte kPlayerState_SpinAttacking = 3;
    public const byte kPlayerState_Swimming = 4;
    public const byte kPlayerState_TurtleRock = 5;
    public const byte kPlayerState_RecoilOther = 6;
    public const byte kPlayerState_Electrocution = 7;
    public const byte kPlayerState_Ether = 8;
    public const byte kPlayerState_Bombos = 9;
    public const byte kPlayerState_Quake = 10;
    public const byte kPlayerState_FallOfLeftRightLedge = 12;
    public const byte kPlayerState_JumpOffLedgeDiag = 14;
    public const byte kPlayerState_StartDash = 17;
    public const byte kPlayerState_StopDash = 18;
    public const byte kPlayerState_Hookshot = 19;
    public const byte kPlayerState_Mirror = 20;
    public const byte kPlayerState_HoldUpItem = 21;
    public const byte kPlayerState_AsleepInBed = 22;
    public const byte kPlayerState_PermaBunny = 23;
    public const byte kPlayerState_ReceivingEther = 25;
    public const byte kPlayerState_ReceivingBombos = 26;
    public const byte kPlayerState_OpeningDesertPalace = 27;
    public const byte kPlayerState_TempBunny = 28;
    public const byte kPlayerState_PullForRupees = 29;
    public const byte kPlayerState_SpinAttackMotion = 30;

    public const byte kJoypadH_AnyDir = 0x0F;
    public const byte kJoypadH_B = 0x80;
    public const byte kJoypadH_Y = 0x40;
    public const byte kJoypadH_Down = 0x04;
    public const byte kJoypadL_A = 0x80;

    // Lookup tables
    private static readonly byte[] kSpinAttackDelays = { 1, 0, 0, 0, 0, 3, 0, 0, 1, 0, 3, 3, 3, 3, 4, 4, 1, 5 };
    private static readonly byte[] kLinkSpinGraphicsByDir = {
        10,11,10,6,7,8,9,2,3,4,5,10, 0,1,0,2,3,4,5,6,7,8,9,0,
        12,13,12,4,5,6,7,8,9,2,3,12, 14,15,14,8,9,2,3,4,5,6,7,14
    };
    private static readonly byte[] kLinkSpinDelays_C = { 1, 5, 1, 1, 1, 1, 1, 1, 1, 1, 1, 5 };
    private static byte[] kLinkSpinDelays => VersionTables.Bytes("kLinkSpinDelays", kLinkSpinDelays_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kCapeDepletionTimers = { 4, 8, 8 };
    /// <summary>The editor's database: the game's magic cost of an item (0 rods, 1 medallions, 2 powder, 4 Somaria, 6 lamp, 8 Byrna; consumption 0 full, 1 half, 2 quarter).</summary>
    internal static int GameMagicCost(int x, int consumption) => kLinkItem_MagicCosts[x * 3 + consumption];
    private static readonly byte[] kLinkItem_MagicCosts = { 16,8,4, 32,16,8, 8,4,2, 8,4,2, 8,4,2, 16,8,4, 4,2,2, 8,4,2, 16,8,4 };
    public static readonly byte[] kSwimmingTab1 = { 2, 0, 1, 0 };
    public static readonly byte[] kSwimmingTab2 = { 32, 8 };

    private static readonly Action[] kPlayerHandlers = {
        LinkState_Default, LinkState_Pits, LinkState_Recoil, LinkState_SpinAttack,
        PlayerHandler_04_Swimming, LinkState_OnIce, LinkState_Recoil, LinkState_Zapped,
        LinkState_UsingEther, LinkState_UsingBombos, LinkState_UsingQuake,
        LinkHop_HoppingSouthOW, LinkState_HoppingHorizontallyOW,
        LinkState_HoppingDiagonallyUpOW, LinkState_HoppingDiagonallyDownOW,
        LinkState_0F, LinkState_0F, LinkState_Dashing, LinkState_ExitingDash,
        LinkState_Hookshotting, LinkState_CrossingWorlds,
        PlayerHandler_15_HoldItem, LinkState_Sleeping, PlayerHandler_17_Bunny,
        LinkState_HoldingBigRock, LinkState_ReceivingEther, LinkState_ReceivingBombos,
        LinkState_ReadingDesertTablet, LinkState_TemporaryBunny, LinkState_TreePull,
        LinkState_SpinAttack,
    };

    private static bool sign8(int v) => (v & 0x80) != 0;

    // ========== MAIN ENTRY POINTS ==========

    public static void Dungeon_HandleLayerChange()
    {
        link_is_on_lower_level_mirror = 1;
        if (kind_of_in_room_staircase == 0)
            Ram.g_ram[0xA0] = (byte)(Ram.g_ram[0xA0] + 16);
        if (kind_of_in_room_staircase != 2)
            link_is_on_lower_level = 1;
        about_to_jump_off_ledge = 0;
        Dungeon.SetAndSaveVisitedQuadrantFlags();
    }

    public static void CacheCameraProperties()
    {  // 81ff28
        BG2HOFS_copy2_cached = BG2HOFS_copy2;
        BG2VOFS_copy2_cached = BG2VOFS_copy2;
        link_y_coord_cached = link_y_coord;
        link_x_coord_cached = link_x_coord;
        room_scroll_vars_y_vofs1_cached = room_bounds_y.a0;
        room_scroll_vars_y_vofs2_cached = room_bounds_y.a1;
        room_scroll_vars_x_vofs1_cached = room_bounds_x.a0;
        room_scroll_vars_x_vofs2_cached = room_bounds_x.a1;
        up_down_scroll_target_cached = up_down_scroll_target;
        up_down_scroll_target_end_cached = up_down_scroll_target_end;
        left_right_scroll_target_cached = left_right_scroll_target;
        left_right_scroll_target_end_cached = left_right_scroll_target_end;
        camera_y_coord_scroll_low_cached = camera_y_coord_scroll_low;
        camera_x_coord_scroll_low_cached = camera_x_coord_scroll_low;
        quadrant_fullsize_x_cached = quadrant_fullsize_x;
        quadrant_fullsize_y_cached = quadrant_fullsize_y;
        link_quadrant_x_cached = link_quadrant_x;
        link_quadrant_y_cached = link_quadrant_y;
        link_direction_facing_cached = link_direction_facing;
        link_is_on_lower_level_cached = link_is_on_lower_level;
        link_is_on_lower_level_mirror_cached = link_is_on_lower_level_mirror;
        is_standing_in_doorway_cahed = is_standing_in_doorway;
        dung_cur_floor_cached = dung_cur_floor;
    }

    public static void CheckAbilityToSwim()
    {
        if (link_is_bunny_mirror == 0 && link_item_flippers != 0) return;
        if (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0)) link_is_bunny_mirror = 0;
        link_visibility_status = 0xc;
        if (Partners.On) { Partners.ComesBack(); return; }   // port: several players: he comes back by himself, the others play on
        submodule_index = (byte)(player_is_indoors != 0 ? 20 : 42);
    }

    public static void Link_Main()
    {
        if (Partners.On && Partners.Lies()) return;   // port: several players: he has no heart left
        link_x_coord_prev = link_x_coord;
        link_y_coord_prev = link_y_coord;
        flag_unk1 = 0;
        if (flag_is_link_immobilized == 0)
            Link_ControlHandler();
        HandleSomariaAndGraves();
    }

    public static void Link_ControlHandler()
    {
        if (link_give_damage != 0)
        {
            if (link_cape_mode != 0) { link_give_damage = 0; link_auxiliary_state = 0; link_incapacitated_timer = 0; }
            else if (link_disable_sprite_damage == 0)
            {
                byte dmg = link_give_damage;
                link_give_damage = 0;
                if (GameHost.Player.DamageToLink(dmg) is byte changed && (dmg = changed) == 0)
                    goto after_damage;   // port: a mod took the damage away
                if (ancilla_type[0] == 5 && player_handler_timer == 0 && link_delay_timer_spin_attack != 0)
                { ancilla_type[0] = 0; flag_for_boomerang_in_place = 0; }
                if (countdown_for_blink == 0) countdown_for_blink = 58;
                Misc.Ancilla_Sfx2_Near(38);
                number_of_times_hurt_by_sprites++;
                byte new_dmg = ExtStats.On ? ExtStats.Damage(dmg) : (byte)(link_health_current - dmg);   // port: Link's counters past the game's limits (mods)
                if (Partners.On && (new_dmg == 0 || new_dmg >= 0xa8) && Partners.Falls())
                    return;   // port: several players: he lies there, the others play on
                if (new_dmg == 0 || new_dmg >= 0xa8)
                {
                    mapbak_TM = TM_copy; mapbak_TS = TS_copy;
                    saved_module_for_menu = main_module_index;
                    main_module_index = 18; submodule_index = 1;
                    countdown_for_blink = 0; link_hearts_filler = 0; new_dmg = 0;
                }
                link_health_current = new_dmg;
            }
        }
    after_damage:
        if (GameHost.Player.RunMove())
            return;   // port: a mod's move carries him this frame
        LinkMoving.Untouched(false);   // (left by a move this session does not have: a state saved with a mod)
        if (link_player_handler_state != 0) Player_CheckHandleCapeStuff();
        kPlayerHandlers[link_player_handler_state]();
    }

    public static void LinkState_Default()
    {
        CacheCameraPropertiesIfOutdoors();
        if (Link_HandleBunnyTransformation()) { if (link_player_handler_state == 23) PlayerHandler_17_Bunny(); return; }
        fallhole_var2 = 0;
        if (link_auxiliary_state != 0) HandleLink_From1D(); else PlayerHandler_00_Ground_3();
    }

    public static void HandleLink_From1D()
    {
        link_item_in_hand = 0; link_position_mode = 0; link_debug_value_1 = 0; link_debug_value_2 = 0;
        link_var30d = 0; link_var30e = 0; some_animation_timer_steps = 0; bitfield_for_a_button = 0;
        button_mask_b_y &= 0xBF; link_state_bits = 0; link_picking_throw_state = 0;
        link_grabbing_wall = 0; bitmask_of_dragstate = 0; Link_ResetSwimmingState();
        link_cant_change_direction &= 0xFE; link_z_coord &= 0xFF;
        if (link_electrocute_on_touch != 0)
        {
            if (link_cape_mode != 0) Link_ForceUnequipCape_quietly();
            Link_ResetSwordAndItemUsage(); link_disable_sprite_damage = 1;
            player_handler_timer = 0; link_delay_timer_spin_attack = 2;
            link_animation_steps = 0; link_direction &= 0xF0;
            Misc.Ancilla_Sfx3_Near(43);
            link_player_handler_state = kPlayerState_Electrocution; LinkState_Zapped();
        }
        else { link_moving_against_diag_tile = 0; link_player_handler_state = kPlayerState_RecoilWall; LinkState_Recoil(); }
    }

    public static void PlayerHandler_00_Ground_3()
    {
        g_ApplyLinksMovementToCamera_called = false;
        link_z_coord = 0xffff; link_actual_vel_z = 0xff; link_recoilmode_timer = 0;
        if (!Link_HandleToss())
        {
            Link_HandleAPress();
            if ((link_state_bits | link_grabbing_wall) == 0 && link_unk_master_sword == 0 &&
                (GameCode.Has(CodeDifference.ItemDash) || link_player_handler_state != kPlayerState_StartDash))
            {
                Link_HandleYItem();
                if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 && (
                    main_module_index == 14 && submodule_index != 2 ||
                    link_player_handler_state == kPlayerState_Bombos ||
                    link_player_handler_state == kPlayerState_Ether ||
                    link_player_handler_state == kPlayerState_Quake))
                    goto getout_clear_vel;
                if (GameHost.StoryAnswer(GameHost.kStoryEquipment, GearStory.CanFight) || ParallelWorlds.Of123) { Link_HandleSwordCooldown();   // (07:81CD)
                    if (link_player_handler_state == 3) goto getout_clear_vel; }
            }
        }
        Link_HandleCape_passive_LiftCheck();
        if (link_incapacitated_timer != 0)
        {
            link_moving_against_diag_tile = 0;
            link_var30d = 0; link_var30e = 0; some_animation_timer_steps = 0; bitfield_for_a_button = 0;
            link_picking_throw_state = 0; link_state_bits = 0; link_grabbing_wall = 0;
            if ((button_mask_b_y & 0x80) == 0) link_cant_change_direction &= 0xFE;
            Link_HandleRecoilAndTimer(false); return;
        }
        // C reference lines 280-319: Read joypad input and set link_direction
        if (link_unk_master_sword != 0)
        {
            link_direction = 0;
        }
        else if (link_is_transforming == 0 && (link_grabbing_wall & ~2) == 0 && (link_state_bits & 0x7f) == 0 &&
                 ((link_state_bits & 0x80) == 0 || (link_picking_throw_state & 1) == 0) && link_item_in_hand == 0 && link_position_mode == 0 &&
                 (button_b_frames >= 9 || (button_mask_b_y & 0x20) != 0 || (button_mask_b_y & 0x80) == 0))
        {
            if (link_flag_moving != 0)
            {
                swimcoll_var9[0] = swimcoll_var9[1] = 0x180;
                Link_HandleSwimMovements();
                return;
            }
            ResetAllAcceleration();
            byte dir = (byte)(force_move_any_direction & 0xf);
            if (dir == 0)
            {
                if ((link_grabbing_wall & 2) != 0)
                    goto endif_3;
                dir = (byte)(joypad1H_last & kJoypadH_AnyDir);
                if (dir == 0)
                {
                    link_x_vel = 0; link_y_vel = 0;
                    link_direction = 0; link_direction_last = 0;
                    link_animation_steps = 0;
                    bitmask_of_dragstate &= 0xF0;
                    link_timer_push_get_tired = 32; link_timer_jump_ledge = 19;
                    goto endif_3;
                }
            }
            link_direction = dir;
            if (dir != link_direction_last)
            {
                link_direction_last = dir;
                link_subpixel_x = 0; link_subpixel_y = 0;
                link_moving_against_diag_tile = 0; bitmask_of_dragstate = 0;
                link_timer_push_get_tired = 32; link_timer_jump_ledge = 19;
            }
        }
    endif_3:
        Link_HandleDiagonalCollision(); Link_HandleVelocity(); Link_HandleCardinalCollision();
        Link_HandleMovingAnimation_FullLongEntry();
        if (link_unk_master_sword == 0)
            goto skip_clear_vel;
        getout_clear_vel:
        link_y_vel = link_x_vel = 0;
        skip_clear_vel:
        fallhole_var1 = 0;
        if (g_ApplyLinksMovementToCamera_called && (enhanced_features0 & (uint)Features0.MiscBugFixes) != 0) return;
        HandleIndoorCameraAndDoors();
    }

    public static bool Link_HandleBunnyTransformation()
    {
        if (link_timer_tempbunny == 0) return false;
        if (link_need_for_poof_for_transform == 0)
        {
            if (link_player_handler_state == kPlayerState_PermaBunny || link_player_handler_state == kPlayerState_TempBunny)
            { link_timer_tempbunny = 0; return false; }
            if ((link_picking_throw_state & 2) != 0) link_state_bits = 0;
            byte bak = (byte)(link_state_bits & 0x80);
            Link_ResetProperties_A(); link_state_bits = bak;
            for (int i = 4; i >= 0; i--) { if (ancilla_type[i] == 0x30 || ancilla_type[i] == 0x31) ancilla_type[i] = 0; }
            Link_CancelDash();
            Ancilla.AncillaAdd_CapePoof(0x23, 4);
            Misc.Ancilla_Sfx2_Near(0x14);
            link_bunny_transform_timer = 20; link_disable_sprite_damage = 1;
            link_need_for_poof_for_transform = 1; link_visibility_status = 12;
        }
        if (sign8(--link_bunny_transform_timer))
        {
            link_player_handler_state = kPlayerState_TempBunny;
            link_is_bunny_mirror = 1; link_is_bunny = 1;
            LoadGfx.LoadGearPalettes_bunny();
            link_visibility_status = 0; link_disable_sprite_damage = 0; link_need_for_poof_for_transform = 0;
        }
        return true;
    }

    public static void LinkState_TemporaryBunny()
    {
        if (link_timer_tempbunny == 0)
        {
            Ancilla.AncillaAdd_CapePoof(0x23, 4);
            Misc.Ancilla_Sfx2_Near(0x15);
            link_bunny_transform_timer = 32;
            link_player_handler_state = 0;
            Link_ResetProperties_C();
            link_need_for_poof_for_transform = 0;
            link_is_bunny = 0;
            link_is_bunny_mirror = 0;
            LoadGfx.LoadActualGearPalettes();
            link_need_for_poof_for_transform = 0;
            LinkState_Default();
        }
        else { link_timer_tempbunny--; PlayerHandler_17_Bunny(); }
    }

    public static void PlayerHandler_17_Bunny()
    {
        CacheCameraPropertiesIfOutdoors(); fallhole_var2 = 0;
        if (GameFaults.Corrected(GameFaults.BunnyCannotRead) && Link_CheckNewAPress())   // port: the signs, and nothing else
        {
            byte action = Link_HandleLiftables();
            bitfield_for_a_button &= 0x7f;
            if (action == 4)
                Link_PerformRead();
        }
        if (link_is_in_deep_water == 0) { if (link_auxiliary_state == 0) { Link_TempBunny_Func2(); return; } if (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0)) link_is_bunny_mirror = 0; }
        LinkState_Bunny_recache();
    }

    public static void LinkState_Bunny_recache()
    {
        link_need_for_poof_for_transform = 0; link_timer_tempbunny = 0;
        if (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0)) { link_is_bunny = 0; link_auxiliary_state = 0; }
        link_animation_steps = 0; link_is_transforming = 0; link_cant_change_direction = 0;
        Link_ResetSwimmingState();
        link_player_handler_state = kPlayerState_RecoilWall;
        if (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0)) { link_player_handler_state = kPlayerState_Ground; LoadGfx.LoadActualGearPalettes(); }
    }

    public static void Link_TempBunny_Func2()
    {
        if (link_incapacitated_timer != 0) { Link_HandleRecoilAndTimer(false); return; }
        link_z_coord = 0xffff; link_actual_vel_z = 0xff; link_recoilmode_timer = 0;
        if (link_flag_moving != 0) { swimcoll_var9[0] = swimcoll_var9[1] = 0x180; Link_HandleSwimMovements(); return; }
        ResetAllAcceleration(); Link_HandleYItem();
        byte dir;
        if ((dir = (byte)(force_move_any_direction & 0xf)) == 0 && (dir = (byte)(joypad1H_last & kJoypadH_AnyDir)) == 0)
        {
            link_x_vel = link_y_vel = 0;
            link_direction = link_direction_last = 0;
            link_animation_steps = 0;
            bitmask_of_dragstate &= unchecked((byte)~9);
            link_timer_push_get_tired = 32;
            link_timer_jump_ledge = 19;
        }
        else
        {
            link_direction = dir;
            if (dir != link_direction_last)
            {
                link_direction_last = dir;
                link_subpixel_x = 0;
                link_subpixel_y = 0;
                link_moving_against_diag_tile = 0;
                bitmask_of_dragstate = 0;
                link_timer_push_get_tired = 32;
                link_timer_jump_ledge = 19;
            }
        }
        Link_HandleDiagonalCollision(); Link_HandleVelocity(); Link_HandleCardinalCollision();
        Link_HandleMovingAnimation_FullLongEntry(); fallhole_var1 = 0; HandleIndoorCameraAndDoors();
    }

    public static void LinkState_HoldingBigRock()
    {
        if (link_auxiliary_state != 0)
        {
            link_item_in_hand = 0; link_position_mode = 0; link_debug_value_1 = 0; link_debug_value_2 = 0;
            link_var30d = 0; link_var30e = 0; some_animation_timer_steps = 0; bitfield_for_a_button = 0;
            link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0; bitmask_of_dragstate = 0;
            link_cant_change_direction &= 0xFE; link_z_coord &= 0xFF00;
            if (link_electrocute_on_touch != 0)
            {
                Link_ResetSwordAndItemUsage(); link_disable_sprite_damage = 1; player_handler_timer = 0;
                link_delay_timer_spin_attack = 2; link_animation_steps = 0; link_direction &= 0xF0;
                Misc.Ancilla_Sfx3_Near(43);
                link_player_handler_state = kPlayerState_Electrocution; LinkState_Zapped();
            }
            else { link_player_handler_state = kPlayerState_RecoilWall; LinkState_Recoil(); }
            return;
        }
        link_z_coord = 0xffff; link_actual_vel_z = 0xff; link_recoilmode_timer = 0;
        if (link_incapacitated_timer != 0)
        {
            link_var30d = 0; link_var30e = 0; some_animation_timer_steps = 0; bitfield_for_a_button = 0;
            link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0;
            if ((button_mask_b_y & 0x80) == 0) link_cant_change_direction &= 0xFE;
            Link_HandleRecoilAndTimer(false); return;
        }
        Link_HandleAPress();
        if ((joypad1H_last & kJoypadH_AnyDir) == 0)
        {
            link_y_vel = 0; link_x_vel = 0; link_direction = 0; link_direction_last = 0;
            link_animation_steps = 0; bitmask_of_dragstate &= 0xF6; link_timer_push_get_tired = 32; link_timer_jump_ledge = 19;
        }
        else
        {
            link_direction = (byte)(joypad1H_last & kJoypadH_AnyDir);
            if (link_direction != link_direction_last)
            {
                link_direction_last = link_direction; link_subpixel_x = 0; link_subpixel_y = 0;
                link_moving_against_diag_tile = 0; bitmask_of_dragstate = 0; link_timer_push_get_tired = 32; link_timer_jump_ledge = 19;
            }
        }
        Link_HandleMovingAnimation_FullLongEntry(); fallhole_var1 = 0; HandleIndoorCameraAndDoors();
    }
    public static void LinkState_Recoil()
    {
        link_y_coord_safe_return_lo = (byte)link_y_coord;
        link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
        link_x_coord_safe_return_lo = (byte)link_x_coord;
        link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
        Link_HandleChangeInZVelocity();
        link_cant_change_direction = 0;
        draw_water_ripples_or_grass = 0;
        if (!sign8((byte)link_z_coord) || !sign8(link_actual_vel_z))
        {
            Link_HandleRecoilAndTimer(false);
            return;
        }
        TileDetect.TileDetect_MainHandler(5);
        if ((tiledetect_deepwater & 1) != 0)
        {
            link_player_handler_state = kPlayerState_Swimming;
            Link_SetToDeepWater(); Link_ResetSwordAndItemUsage();
            Ancilla.AncillaAdd_Splash(21, 0);
            Link_HandleRecoilAndTimer(true);
        }
        else
        {
            if (++link_recoilmode_timer != 4)
            {
                byte t = link_actual_vel_z_copy; byte s = link_recoilmode_timer;
                do { t >>= 1; } while (--s == 0);  // C: while (!--s)
                link_actual_vel_z = t;
            }
            else link_recoilmode_timer = 3;
            Link_HandleRecoilAndTimer(false);
        }
    }

    public static void Link_HandleRecoilAndTimer(bool jump_into_middle)
    {  // 878711
        // The C jumps into the middle of a nested block (goto lbl_jump_into_middle); C# can't, so the
        // code after the label is split into JumpIntoMiddle() and LandedTail(), called in the same order.
        void JumpIntoMiddle()
        {
            if (link_is_on_lower_level == 2)
                link_is_on_lower_level = 0;
            if (about_to_jump_off_ledge != 0)
                Dungeon_HandleLayerChange();
        }
        void LandedTail()
        {
            link_z_coord = 0;
            link_auxiliary_state = 0;
            link_speed_setting = 0;
            link_cant_change_direction = 0;
            link_item_in_hand = 0;
            link_position_mode = 0;
            player_handler_timer = 0;
            link_disable_sprite_damage = 0;
            link_electrocute_on_touch = 0;
            link_actual_vel_x = 0;
            link_actual_vel_y = 0;
        }

        if (jump_into_middle)
        {
            JumpIntoMiddle();
            LandedTail();
            link_animation_steps = 0;
            link_incapacitated_timer = 0;
        }
        else
        {
            link_x_page_movement_delta = 0;
            link_y_page_movement_delta = 0;
            link_num_orthogonal_directions = 0;
            Link_HandleRecoiling();  // not
            if (--link_incapacitated_timer == 0)
            {
                link_incapacitated_timer = 1;
                sbyte z;
                z = (sbyte)(link_z_coord & 0xfe);
                if (z <= 0 && (sbyte)link_actual_vel_z < 0)
                {
                    if (link_auxiliary_state != 0)
                    {
                        link_disable_sprite_damage = 0;
                        scratch_0 = link_player_handler_state;
                        if (link_player_handler_state != 6)
                        {
                            button_b_frames = 0;
                            button_mask_b_y = 0;
                            link_delay_timer_spin_attack = 0;
                            link_spin_attack_step_counter = 0;
                        }
                        Link_SplashUponLanding();
                        if (link_is_bunny_mirror == 0 || link_is_in_deep_water == 0)
                        {
                            if (link_want_make_noise_when_dashed != 0)
                            {
                                link_want_make_noise_when_dashed = 0;
                                Misc.Ancilla_Sfx2_Near(33);
                            }
                            else if (scratch_0 != 2 && link_player_handler_state != 4)
                            {
                                Misc.Ancilla_Sfx2_Near(33);
                            }
                            if (link_player_handler_state == 4)
                            {
                                Link_ForceUnequipCape_quietly();
                                if (player_is_indoors != 0 && scratch_0 != 2 && link_item_flippers != 0)
                                    link_is_on_lower_level = 1;
                                Ancilla.AncillaAdd_Splash(21, 0);
                            }
                            TileDetect.TileDetect_MainHandler(0);
                            if ((tiledetect_thick_grass & 1) != 0)
                                Misc.Ancilla_Sfx2_Near(26);
                            if ((tiledetect_shallow_water & 1) != 0 && sound_effect_1 != 36)
                                Misc.Ancilla_Sfx2_Near(28);

                            if ((tiledetect_deepwater & 1) != 0)
                            {
                                link_player_handler_state = kPlayerState_Swimming;
                                Link_SetToDeepWater();
                                Link_ResetSwordAndItemUsage();
                                Ancilla.AncillaAdd_Splash(21, 0);
                            }

                            // OMG something jumps to here...
                            JumpIntoMiddle();
                        }
                        LandedTail();
                    }
                    link_animation_steps = 0;
                    link_incapacitated_timer = 0;
                }
            }
        }

        if (link_player_handler_state != 5 && link_incapacitated_timer >= 33)
        {
            if (!sign8(--byte_7E02C5)) goto timer_running;
            byte_7E02C5 = (byte)(link_incapacitated_timer >> 4);
        }
        Flag67WithDirections();
        if (link_player_handler_state != 6)
        {
            Link_HandleDiagonalCollision();
            if ((link_direction & 3) == 0) link_actual_vel_x = 0;
            if ((link_direction & 0xc) == 0) link_actual_vel_y = 0;
        }
        Link_MovePosition();
    timer_running:
        if (link_player_handler_state != 6) { Link_HandleCardinalCollision(); fallhole_var1 = 0; }
        HandleIndoorCameraAndDoors();
        if ((byte)link_z_coord == 0 || (byte)link_z_coord >= 0xe0)
        {
            TileDetect.Player_TileDetectNearby();
            if ((tiledetect_pit_tile & 0xf) == 0xf) { link_player_handler_state = kPlayerState_FallingIntoHole; link_speed_setting = 4; }
        }
        Ram.g_ram[0x25] = 0; // HIBYTE(link_z_coord) = 0
    }
    public static void LinkState_OnIce()
    {  // 878872
        System.Diagnostics.Debug.Assert(false);
    }
    public static void Link_HandleChangeInZVelocity() { Player_ChangeZ((byte)(link_player_handler_state == kPlayerState_TurtleRock ? 1 : 2)); }
    public static void Player_ChangeZ(byte zd)
    {
        if (sign8(link_actual_vel_z))
        {
            if ((byte)link_z_coord == 0) return;
            // C reference: if (sign8(link_z_coord)) - checks bit 7 of low byte
            if (((byte)link_z_coord & 0x80) != 0)
            {
                link_z_coord = 0xffff;
                link_actual_vel_z = 0xff;
                return;
            }
        }
        link_actual_vel_z -= zd;
    }

    public static void Link_ResetSwimmingState() { swimming_countdown = 0; link_swim_hard_stroke = 0; link_maybe_swim_faster = 0; ResetAllAcceleration(); }
    public static void ResetAllAcceleration() { for (int i = 0; i < 2; i++) { swimcoll_var1[i] = 0; swimcoll_var3[i] = 0; swimcoll_var5[i] = 0; swimcoll_var7[i] = 0; swimcoll_var9[i] = 0; } }
    public static void Link_SetToDeepWater() { link_is_in_deep_water = 1; link_some_direction_bits = link_direction_last; Link_ResetSwimmingState(); link_grabbing_wall = 0; link_speed_setting = 0; }
    public static void Link_ResetSwordAndItemUsage() { link_speed_setting = 0; bitmask_of_dragstate &= 0xF6; link_delay_timer_spin_attack = 0; button_b_frames = 0; button_mask_b_y &= 0x7E; link_cant_change_direction &= 0xFE; }

    // C: player.c:4572-4588
    public static bool RunLedgeHopTimer()
    {
        bool rv = false;
        if (link_auxiliary_state != 1)
        {
            if (link_is_running == 0)
            {
                if (sign8(--link_timer_jump_ledge))
                {
                    link_timer_jump_ledge = 19;
                    return true;
                }
            }
            else rv = true;
        }
        link_y_coord = link_y_coord_prev;
        link_x_coord = link_x_coord_prev;
        link_subpixel_y = link_subpixel_x = 0;
        return rv;
    }

    // C: player.c:4652-4673
    public static void Link_HopInOrOutOfWater_Y()
    {
        ReadOnlySpan<byte> kRecoilVelY = [24, 16, 16];
        ReadOnlySpan<byte> kRecoilVelZ = [36, 24, 24];
        int ts = player_is_indoors == 0 ? 2 : about_to_jump_off_ledge != 0 ? 0 : TS_copy;
        sbyte vel = (sbyte)kRecoilVelY[ts];
        if (link_last_direction_moved_towards == 0) vel = (sbyte)-vel;
        link_actual_vel_y = (byte)vel;
        link_actual_vel_x = 0;
        link_actual_vel_z_copy = link_actual_vel_z = kRecoilVelZ[ts];
        link_z_coord = 0;
        link_incapacitated_timer = 16;
        if (link_auxiliary_state != 2) { link_auxiliary_state = 1; link_electrocute_on_touch = 0; }
        link_player_handler_state = 6;
    }

    // C: player.c:5238-5257
    public static void Link_HopInOrOutOfWater_X()
    {
        ReadOnlySpan<byte> kRecoilVelX = [28, 24, 16];
        ReadOnlySpan<byte> kRecoilVelZ = [32, 24, 24];
        int ts = player_is_indoors == 0 ? 2 : about_to_jump_off_ledge != 0 ? 0 : TS_copy;
        sbyte vel = (sbyte)kRecoilVelX[ts];
        if ((link_last_direction_moved_towards & 1) == 0) vel = (sbyte)-vel;
        link_actual_vel_x = (byte)vel;
        link_actual_vel_y = 0;
        link_actual_vel_z_copy = link_actual_vel_z = kRecoilVelZ[ts];
        link_incapacitated_timer = 16;
        if (link_auxiliary_state != 2) { link_auxiliary_state = 1; link_electrocute_on_touch = 0; }
        link_player_handler_state = 6;
    }

    // C: player.c:6176-6186
    public static byte FindFreeMovingBlockSlot(int x)
    {
        if (Get_index_of_changable_dungeon_objs(1) == 0) { Set_index_of_changable_dungeon_objs(1, (byte)(x + 1)); return 1; }
        if (Get_index_of_changable_dungeon_objs(0) == 0) { Set_index_of_changable_dungeon_objs(0, (byte)(x + 1)); return 0; }
        return 0xff;
    }

    // C: player.c:6188-6213
    public static bool InitializePushBlock(byte r14, int idx)
    {
        ushort pos = Get_dung_object_tilemap_pos(idx >> 1);
        ushort x = (ushort)((pos & 0x007e) << 2);
        ushort y = (ushort)((pos & 0x1f80) >> 4);
        x = (ushort)(x + (dung_loade_bgoffs_h_copy & 0xff00));
        y = (ushort)(y + (dung_loade_bgoffs_v_copy & 0xff00));
        Set_pushedblocks_x_lo(r14, (byte)x);
        Set_pushedblocks_x_hi(r14, (byte)(x >> 8));
        Set_pushedblocks_y_lo(r14, (byte)y);
        Set_pushedblocks_y_hi(r14, (byte)(y >> 8));
        Set_pushedblocks_target(r14, 0);
        Set_pushedblocks_subpixel(r14, 0);
        if (Get_dung_hdr_tag(0) != 38 && ObjectSlots.State(idx >> 1) == 0)
        {
            if (!PushBlock_AttemptToPushTheBlock(0, x, y))
            {
                Misc.Ancilla_Sfx2_Near(0x22);
                ObjectSlots.SetState(idx >> 1, 1);
                return false;
            }
        }
        Set_index_of_changable_dungeon_objs(r14, 0);
        return true;
    }

    public static void Sprite_Dungeon_DrawSinglePushBlock(int j)
    {  // 87f0d9
        ReadOnlySpan<byte> kPushedBlock_Tab1 = [0, 1, 2, 3, 4, 0, 0, 0, 0];
        ReadOnlySpan<byte> kPushedblock_Char = [0xc, 0xc, 0xc, 0xff];
        j >>= 1;
        Sprite.Oam_AllocateFromRegionB(4);
        int oam = Oam.GetOamCurPtr();
        int y = (byte)Get_pushedblocks_y_lo(j) | (byte)Get_pushedblocks_y_hi(j) << 8;
        int x = (byte)Get_pushedblocks_x_lo(j) | (byte)Get_pushedblocks_x_hi(j) << 8;
        y -= BG2VOFS_copy2 + 1;
        x -= BG2HOFS_copy2;
        if (LooseThings.Here != null && LooseThings.Here.DrawBlock(j, x, y + 1))
            return;   // port: with another look
        byte ch = kPushedblock_Char[kPushedBlock_Tab1[pushedblocks_some_index]];
        if (ch != 0xff)
            Oam.SetOamPlain(oam, (byte)x, (byte)y, ch, 0x20, 2);
    }

    private static readonly sbyte[] kChangableDungeonObj_Func1B_y0 = { -4, 20, 4, 4 };
    private static readonly sbyte[] kChangableDungeonObj_Func1B_y1 = { -4, 20, 12, 12 };
    private static readonly sbyte[] kChangableDungeonObj_Func1B_x0 = { 4, 4, -4, 20 };
    private static readonly sbyte[] kChangableDungeonObj_Func1B_x1 = { 12, 12, -4, 20 };
    private static readonly byte[] kPushBlock_T = {
        0, 1, 2, 3, 2, 0, 0, 0, 0, 1, 0, 1, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 1, 1, 1,
        0, 1, 1, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 1, 1, 1, 1,
        0, 1, 1, 1, 1, 1, 1, 1, 0, 1, 0, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        0, 0, 0, 1, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1
    };

    public static bool PushBlock_AttemptToPushTheBlock(byte what, ushort x, ushort y)
    {  // 87d304
        byte idx = (byte)(what * 4 + link_last_direction_moved_towards), xt;
        ushort new_x, new_y;
        new_x = (ushort)(((x + kChangableDungeonObj_Func1B_x0[idx]) & tilemap_location_calc_mask) >> 3);
        new_y = (ushort)((y + kChangableDungeonObj_Func1B_y0[idx]) & tilemap_location_calc_mask);
        xt = PushBlock_GetTargetTileFlag(new_x, new_y);
        if (kPushBlock_T[xt] != 0 && xt != 9)
            return true;
        new_x = (ushort)(((x + kChangableDungeonObj_Func1B_x1[idx]) & tilemap_location_calc_mask) >> 3);
        new_y = (ushort)((y + kChangableDungeonObj_Func1B_y1[idx]) & tilemap_location_calc_mask);
        xt = PushBlock_GetTargetTileFlag(new_x, new_y);
        if (kPushBlock_T[xt] != 0 && xt != 9)
            return true;
        return false;
    }

    public static byte PushBlock_GetTargetTileFlag(ushort x, ushort y)
    {  // 87e026
        if (DungBigRoom.TryAttrNearLink(x, y, link_is_on_lower_level != 0 ? 0x1000 : 0, out byte bigAttr))
            return bigAttr;   // port: a mod's big room: the target is in another part (the block crosses the seam)
        return dung_bg2_attr_table[(y & ~7) * 8 + (x & 0x3f) + (link_is_on_lower_level != 0 ? 0x1000 : 0)];
    }

    // C: player.c:4675-4716
    public static void Link_FindValidLandingTile_North()
    {
        ushort y_bak = link_y_coord;
        link_y_coord_original = link_y_coord;
        for (;;)
        {
            link_y_coord -= 16;
            TileDetect.TileDetect_Movement_Y(link_last_direction_moved_towards);
            byte k = (byte)(tiledetect_normal_tiles | tiledetect_destruction_aftermath | tiledetect_thick_grass | tiledetect_deepwater);
            if ((k & 7) == 7) break;
        }
        if ((tiledetect_deepwater & 7) != 0)
        {
            link_auxiliary_state = 1; link_electrocute_on_touch = 0;
            link_is_in_deep_water = 1; link_some_direction_bits = link_direction_last;
            Link_ResetSwimmingState(); link_grabbing_wall = 0; link_speed_setting = 0;
        }
        link_y_coord -= 16;
        link_y_coord_original = (ushort)(link_y_coord_original - link_y_coord);
        link_y_coord = y_bak;
        ReadOnlySpan<byte> kDy = [16,16,20,20,24,24,28,28,32,32,36,36,40,40,44,44,48,48,48,48,48,48,48,48,48,48,48,48,48,48,48,48];
        ReadOnlySpan<byte> kDz = [24,24,24,24,28,28,28,28,32,32,32,32,36,36,36,36,40,40,40,40,44,44,44,44,48,48,48,48,52,52,52,52];
        ReadOnlySpan<byte> kTimer = [16,16,20,20,24,24,28,28,32,32,36,36,40,40,44,44,48,48,48,48,48,48,48,48,48,48,48,48,48,48,48,48];
        int o = (byte)link_y_coord_original >> 3;
        sbyte dy = (sbyte)kDy[o];
        link_actual_vel_y = (byte)(link_last_direction_moved_towards != 0 ? dy : -dy);
        link_actual_vel_x = 0;
        link_actual_vel_z_copy = link_actual_vel_z = kDz[o];
        link_z_coord = 0;
        link_incapacitated_timer = kTimer[o];
        link_auxiliary_state = 2; link_electrocute_on_touch = 0; link_player_handler_state = 6;
    }

    // C: player.c:4718-4746
    public static void Link_FindValidLandingTile_DiagonalNorth()
    {
        byte b0 = link_y_coord_safe_return_lo;
        ushort b1 = link_x_coord;
        byte dir = link_last_direction_moved_towards;
        link_actual_vel_x = (byte)(link_last_direction_moved_towards != 2 ? 1 : -1);
        link_last_direction_moved_towards = 0;
        LinkHop_FindLandingSpotDiagonallyDown();
        link_x_coord = b1;
        link_y_coord_safe_return_lo = b0;
        int o = (ushort)(link_y_coord_original - link_y_coord) >> 3;
        link_y_coord = link_y_coord_original;
        ReadOnlySpan<byte> kDx = [8,8,8,8,16,16,16,16,24,24,24,24,16,16,16,16,8,20,20,20,24,24,24,24,28,28,28,28,32,32,32,32];
        ReadOnlySpan<byte> kDy2 = [8,8,8,8,16,16,20,20,24,24,24,24,32,32,32,32,8,20,20,20,24,24,24,24,28,28,28,28,32,32,32,32];
        ReadOnlySpan<byte> kDz = [32,32,32,32,32,32,32,32,36,36,36,36,40,40,40,40,32,40,40,40,44,44,44,44,48,48,48,48,52,52,52,52];
        link_actual_vel_y = (byte)(-(sbyte)kDy2[o]);
        byte dx = kDx[o];
        link_actual_vel_x = (byte)(dir != 2 ? dx : -dx);
        link_actual_vel_z_copy = link_actual_vel_z = kDz[o];
        link_z_coord = 0;
        link_z_coord_mirror &= 0xff00;
        link_auxiliary_state = 2; link_electrocute_on_touch = 0; link_player_handler_state = 13;
    }

    // C: player.c:896-928
    private static readonly sbyte[] kLink_DoMoveXCoord_Outdoors_Helper2_y = { -8, 8 };
    private static readonly sbyte[] kLink_DoMoveXCoord_Outdoors_Helper2_y2 = { -16, 16 };
    private static readonly byte[] kLink_DoMoveXCoord_Outdoors_Helper2_velz = { 32, 32, 32, 40, 48, 56, 64, 72 };
    private static readonly byte[] kLink_DoMoveXCoord_Outdoors_Helper2_velx = { 16, 28, 28, 28, 28, 28, 28, 28 };

    public static void LinkHop_FindTileToLandOnSouth()
    {
        link_y_coord_original = link_y_coord;
        link_y_vel = (byte)(link_y_coord - link_y_coord_safe_return_lo);
        sbyte[] kHelpY = kLink_DoMoveXCoord_Outdoors_Helper2_y;
        sbyte[] kHelpY2 = kLink_DoMoveXCoord_Outdoors_Helper2_y2;
        for (;;)
        {
            link_y_coord = (ushort)(link_y_coord + kHelpY[link_last_direction_moved_towards]);
            TileDetect.TileDetect_Movement_Y(link_last_direction_moved_towards);
            byte k = (byte)(tiledetect_normal_tiles | tiledetect_pit_tile | tiledetect_destruction_aftermath | tiledetect_thick_grass | tiledetect_deepwater);
            if ((k & 7) == 7) break;
        }
        if ((tiledetect_deepwater & 7) != 0)
        {
            link_is_in_deep_water = 1;
            if (link_auxiliary_state != 4) link_auxiliary_state = 2;
            link_some_direction_bits = link_direction_last; Link_ResetSwimmingState();
            link_grabbing_wall = 0; link_speed_setting = 0;
        }
        if ((tiledetect_pit_tile & 7) != 0) { byte_7E005C = 9; link_this_controls_sprite_oam = 0; player_near_pit_state = 1; }
        link_y_coord = (ushort)(link_y_coord + kHelpY2[link_last_direction_moved_towards]);
        link_y_coord_safe_return_lo = (byte)link_y_coord;
        link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
        link_incapacitated_timer = 1;
        byte z = (byte)link_z_coord;
        if (z >= 0xf0) z = 0;
        link_z_coord = link_z_coord_mirror = (ushort)(link_y_coord - link_y_coord_original + z);
    }

    // C: player.c:939 - stub for diagonal down landing
    public static void LinkHop_FindLandingSpotDiagonallyDown()
    {
        ReadOnlySpan<sbyte> kLink_Ledge_Func1_dx = [-8, 8];
        ReadOnlySpan<sbyte> kLink_Ledge_Func1_dy = [-9, 9];
        ReadOnlySpan<byte> kLink_Ledge_Func1_bits = [6, 3];
        ReadOnlySpan<sbyte> kLink_Ledge_Func1_dy2 = [-24, 24];
        link_y_coord_original = link_y_coord;
        link_y_vel = (byte)(link_y_coord - link_y_coord_safe_return_lo);

        byte scratch;
        for (;;)
        {
            int o = (sbyte)link_actual_vel_x < 0 ? 0 : 1;

            link_x_coord = (ushort)(link_x_coord + kLink_Ledge_Func1_dx[o]);
            link_y_coord = (ushort)(link_y_coord + kLink_Ledge_Func1_dy[link_last_direction_moved_towards]);
            TileDetect.TileDetect_Movement_Y(link_last_direction_moved_towards);
            scratch = kLink_Ledge_Func1_bits[o];
            byte k = (byte)(tiledetect_normal_tiles | tiledetect_destruction_aftermath | tiledetect_thick_grass | tiledetect_deepwater);
            if ((k & scratch) == scratch)
                break;
        }

        if ((tiledetect_deepwater & scratch) != 0)
        {
            link_is_in_deep_water = 1;
            link_auxiliary_state = 2;
            link_some_direction_bits = link_direction_last;
            Link_ResetSwimmingState();
            link_speed_setting = 0;
            link_grabbing_wall = 0;
        }

        link_y_coord = (ushort)(link_y_coord + kLink_Ledge_Func1_dy2[link_last_direction_moved_towards]);
        link_y_coord_safe_return_lo = (byte)link_y_coord;
        link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
        link_incapacitated_timer = 1;
        link_z_coord_mirror = (ushort)(link_y_coord - link_y_coord_original + (byte)link_z_coord);
        link_z_coord = link_z_coord_mirror;
    }

    // C: player.c:989-1031
    public static byte Link_HoppingHorizontally_FindTile_X(byte o)
    {
        link_y_coord_original = link_x_coord;
        int i = 7;
        ReadOnlySpan<sbyte> kTab1 = [-8, 8];
        ReadOnlySpan<sbyte> kTab3 = [-16, 16];
        ReadOnlySpan<byte> kVelx = [20,20,20,24,24,24,24,28,28,36,36,36,36,36,36,38,38,38,38,38,38,38,40,40];
        ReadOnlySpan<byte> kVelz = [20,20,20,20,20,20,20,24,24,32,32,32,36,36,36,38,38,38,38,38,38,38,40,40];
        do
        {
            link_x_coord = (ushort)(link_x_coord + kTab1[o >> 1]);
            TileDetect.TileDetect_Movement_X(link_last_direction_moved_towards);
            byte tt = (byte)(tiledetect_normal_tiles | tiledetect_destruction_aftermath | tiledetect_thick_grass | tiledetect_deepwater | tiledetect_pit_tile);
            if ((tt & 7) == 7)
            {
                if ((tiledetect_deepwater & 7) == 7)
                {
                    link_is_in_deep_water = 1; link_auxiliary_state = 2;
                    link_some_direction_bits = link_direction_last; swimming_countdown = 0;
                    link_speed_setting = 0; link_grabbing_wall = 0; ResetAllAcceleration();
                }
                goto finish;
            }
        } while (--i >= 0);
        link_x_coord = (ushort)(link_y_coord_original + kTab3[o >> 1] * 2);
        finish:
        link_x_coord = (ushort)(link_x_coord + kTab3[o >> 1]);
        int xt = (short)(link_y_coord_original - link_x_coord);
        if (xt < 0) xt = -xt;
        xt >>= 3;
        byte velx = kVelx[xt];
        if (o != 2) velx = (byte)(-(sbyte)velx);
        link_actual_vel_x = velx;
        link_actual_vel_z_copy_mirror = link_actual_vel_z_mirror = kVelz[xt];
        return (byte)i;
    }

    // C: player.c:939-975
    public static void Link_HoppingHorizontally_FindTile_Y()
    {
        sbyte[] kHelpY = kLink_DoMoveXCoord_Outdoors_Helper2_y;
        sbyte[] kHelpY2 = kLink_DoMoveXCoord_Outdoors_Helper2_y2;
        link_y_coord_original = link_y_coord;
        link_y_vel = (byte)(link_y_coord - link_y_coord_safe_return_lo);
        link_y_coord = (ushort)(link_y_coord + kHelpY[link_last_direction_moved_towards]);
        TileDetect.TileDetect_Movement_Y(link_last_direction_moved_towards);
        byte tt = (byte)(tiledetect_normal_tiles | tiledetect_destruction_aftermath | tiledetect_thick_grass | tiledetect_deepwater);
        if ((tt & 7) != 7)
        {
            link_y_coord = link_y_coord_original;
            link_incapacitated_timer = 1;
            sbyte velx = (sbyte)link_actual_vel_x, org_velx = velx;
            if (velx < 0) velx = (sbyte)-velx;
            velx >>= 4;
            link_actual_vel_z_mirror = link_actual_vel_z_copy_mirror = kLink_DoMoveXCoord_Outdoors_Helper2_velz[velx];
            byte xt = kLink_DoMoveXCoord_Outdoors_Helper2_velx[velx];
            if (org_velx < 0) xt = (byte)(-(sbyte)xt);
            link_actual_vel_x = xt;
        }
        else
        {
            link_y_coord = (ushort)(link_y_coord + kHelpY2[link_last_direction_moved_towards]);
            link_y_coord_safe_return_lo = (byte)link_y_coord;
            link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
            link_incapacitated_timer = 1;
            byte z = (byte)link_z_coord;
            if (z == 255) z = 0;
            link_z_coord_mirror = link_z_coord = (ushort)(link_y_coord - link_y_coord_original + z);
        }
        if ((tiledetect_deepwater & 7) != 0) { link_auxiliary_state = 2; Link_SetToDeepWater(); }
    }

    public static void Link_SplashUponLanding()
    {
        if (link_is_bunny_mirror != 0) { if (link_is_in_deep_water != 0) { Ancilla.AncillaAdd_Splash(21, 0); LinkState_Bunny_recache(); return; } link_player_handler_state = (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0)) ? kPlayerState_TempBunny : kPlayerState_PermaBunny; }
        else if (link_is_in_deep_water != 0) { if (link_player_handler_state != kPlayerState_RecoilOther) Ancilla.AncillaAdd_Splash(21, 0); Link_ForceUnequipCape_quietly(); link_player_handler_state = kPlayerState_Swimming; }
        else link_player_handler_state = kPlayerState_Ground;
    }

    public static void Link_CancelDash() { if (link_is_running != 0) { for (int i = 4; i >= 0; i--) if (ancilla_type[i] == 0x1e) ancilla_type[i] = 0; link_countdown_for_dash = 0; link_speed_setting = 0; link_is_running = 0; link_cant_change_direction = 0; swimcoll_var5[0] = 0; } }
    public static void Flag67WithDirections() { link_direction = 0; if (link_actual_vel_y != 0) link_direction |= (byte)(sign8(link_actual_vel_y) ? 8 : 4); if (link_actual_vel_x != 0) link_direction |= (byte)(sign8(link_actual_vel_x) ? 2 : 1); }
    // C: player.c:3263
    public static void Link_ForceUnequipCape() { Ancilla.AncillaAdd_CapePoof(35, 4); Misc.Ancilla_Sfx2_Near(21); Link_ForceUnequipCape_quietly(); }
    // The C comma expression of the deep water checks: the cape goes only when the first operand of && holds.
    private static bool ForceUnequipCapeQuietlyThenHasFlippers() { Link_ForceUnequipCape_quietly(); return link_item_flippers != 0; }
    public static void Link_ForceUnequipCape_quietly() { link_bunny_transform_timer = 32; link_disable_sprite_damage = 0; link_cape_mode = 0; link_electrocute_on_touch = 0; }
    public static void HaltLinkWhenUsingItems()
    {
        if (dung_hdr_collision_2 == 2 && (byte_7E0322 & 3) == 3)
        {
            link_y_vel = 0;
            link_x_vel = 0;
            link_direction = 0;
            link_subpixel_y = 0;
            link_subpixel_x = 0;
            link_moving_against_diag_tile = 0;
        }
        if (player_on_somaria_platform != 0)
            link_direction = 0;
    }
    public static void Player_CheckHandleCapeStuff() { if (link_cape_mode != 0 && current_item_active == 19) { if (current_item_active == current_item_y || ButtonOfItemInUse(19) != 0) { if (--cape_decrement_counter != 0) return; cape_decrement_counter = (GameHost.Items.CapeDepletion ?? kCapeDepletionTimers)[link_magic_consumption]; if (link_magic_power != 0 && --link_magic_power != 0) return; } Link_ForceUnequipCape(); } }
    public static void Link_HandleCape_passive_LiftCheck()
    {
        if ((link_state_bits & 0x80) != 0 || ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 && link_grabbing_wall != 0))
            Player_CheckHandleCapeStuff();
    }

    // State handlers
    public static void LinkState_Zapped()
    {
        CacheCameraPropertiesIfOutdoors();
        LoadGfx.LinkZap_HandleMosaic();
        if (!sign8(--link_delay_timer_spin_attack))
            return;
        link_delay_timer_spin_attack = 2;
        player_handler_timer++;
        if ((player_handler_timer & 1) != 0)
            LoadGfx.Palette_ElectroThemedGear();
        else
            LoadGfx.LoadActualGearPalettes();
        if (player_handler_timer == 8)
        {
            player_handler_timer = 0;
            link_player_handler_state = kPlayerState_Ground;
            link_disable_sprite_damage = 0;
            link_electrocute_on_touch = 0;
            link_auxiliary_state = 0;
            LoadGfx.Player_SetCustomMosaicLevel(0);
        }
    }
    public static void PlayerHandler_15_HoldItem() { /* empty by design in C source */ }
    public static void LinkState_Sleeping()
    {
        // C reference (879a5a): Three-phase sleeping handler
        switch (player_sleep_in_bed_state)
        {
            case 0:
                // Snoring animation - spawn snoring ancilla every 32 frames
                if ((frame_counter & 0x1f) == 0)
                    Ancilla.AncillaAdd_Snoring(0x21, 1);
                break;
            case 1:
                // Waiting for player to press a button to wake up
                if (submodule_index == 0 && sign8((byte)(--link_countdown_for_dash)))
                {
                    link_countdown_for_dash = 0;
                    // Check for any directional or button input
                    if ((((filtered_joypad_H & 0xe0) | (filtered_joypad_H << 4) | filtered_joypad_L) & 0xf0) != 0)
                    {
                        link_pose_during_opening++;
                        link_direction_facing = 6;
                        player_sleep_in_bed_state++;
                        link_countdown_for_dash = 4;
                    }
                }
                break;
            case 2:
                // Getting out of bed animation
                if (sign8((byte)(--link_countdown_for_dash)))
                {
                    link_actual_vel_y = 4;
                    link_actual_vel_x = 21;
                    link_actual_vel_z = 24;
                    link_actual_vel_z_copy = 24;
                    link_incapacitated_timer = 16;
                    link_auxiliary_state = 2;
                    link_player_handler_state = kPlayerState_RecoilOther;
                }
                break;
        }
    }
    // C: player.c:796 - Hop state 11 (south ledge)
    public static void LinkHop_HoppingSouthOW()
    {
        link_last_direction_moved_towards = 1;
        link_cant_change_direction = 0;
        link_actual_vel_x = 0; link_actual_vel_y = 0;
        draw_water_ripples_or_grass = 0;
        if (link_incapacitated_timer == 0 && link_actual_vel_z_mirror == 0)
        {
            Misc.Ancilla_Sfx2_Near(32);
            LinkHop_FindTileToLandOnSouth();
            if (BonksInVain && player_near_pit_state == 1) player_near_pit_state = 0;   // port
            if (player_is_indoors == 0) link_is_on_lower_level = 2;
        }
        link_actual_vel_z = link_actual_vel_z_mirror;
        link_actual_vel_z_copy = link_actual_vel_z_copy_mirror;
        link_z_coord = link_z_coord_mirror;
        link_actual_vel_z -= 2;
        Link_MovePosition();
        if (sign8(link_actual_vel_z))
        {
            if ((sbyte)link_actual_vel_z < unchecked((sbyte)0xa0)) link_actual_vel_z = 0xa0;
            if (link_z_coord >= 0xfff0)
            {
                link_z_coord = 0;
                Link_SplashUponLanding();
                if (player_near_pit_state != 0) link_player_handler_state = kPlayerState_FallingIntoHole;
                if (link_player_handler_state != kPlayerState_Swimming && link_player_handler_state != kPlayerState_FallingIntoHole && link_is_in_deep_water == 0)
                    Misc.Ancilla_Sfx2_Near(33);
                link_disable_sprite_damage = 0; allow_scroll_z = 0; link_auxiliary_state = 0;
                link_actual_vel_z = 0xff; link_z_coord = 0xffff; link_incapacitated_timer = 0;
                if (player_is_indoors == 0) link_is_on_lower_level = 0;
            }
            else { link_y_vel = (byte)(link_z_coord_mirror - link_z_coord); }
        }
        else { link_y_vel = (byte)(link_z_coord_mirror - link_z_coord); }
        link_actual_vel_z_mirror = link_actual_vel_z;
        link_actual_vel_z_copy_mirror = link_actual_vel_z_copy;
        link_z_coord_mirror = link_z_coord;
    }

    // C: player.c:845 - Jump physics shared by hop states 12 and 14
    public static void LinkState_HandlingJump()
    {
        link_actual_vel_z = link_actual_vel_z_mirror;
        link_actual_vel_z_copy = link_actual_vel_z_copy_mirror;
        link_z_coord = (ushort)((link_z_coord & 0xff00) | (link_z_coord_mirror & 0xff));
        link_actual_vel_z -= 2;
        Link_MovePosition();
        if (sign8(link_actual_vel_z))
        {
            if ((sbyte)link_actual_vel_z < unchecked((sbyte)0xa0)) link_actual_vel_z = 0xa0;
            if ((byte)link_z_coord >= 0xf0)
            {
                link_z_coord = 0;
                if (link_player_handler_state == kPlayerState_FallOfLeftRightLedge || link_player_handler_state == 14)
                {
                    TileDetect.TileDetect_MainHandler(0);
                    if ((tiledetect_deepwater & 1) != 0)
                    { link_player_handler_state = kPlayerState_Swimming; Link_SetToDeepWater(); Link_ResetSwordAndItemUsage(); Ancilla.AncillaAdd_Splash(21, 0); }
                    else if ((tiledetect_pit_tile & 1) != 0)
                    { byte_7E005C = 9; link_this_controls_sprite_oam = 0; player_near_pit_state = 1; link_player_handler_state = kPlayerState_FallingIntoHole; goto after_pit; }
                }
                Link_SplashUponLanding();
                if (link_player_handler_state != kPlayerState_Swimming && link_is_in_deep_water == 0)
                    Misc.Ancilla_Sfx2_Near(33);
            after_pit:
                if (link_player_handler_state != kPlayerState_Swimming || link_is_bunny_mirror == 0)
                    link_disable_sprite_damage = 0;
                allow_scroll_z = 0; link_auxiliary_state = 0;
                link_actual_vel_z = 0xff; link_z_coord = 0xffff; link_incapacitated_timer = 0;
                if (player_is_indoors == 0) link_is_on_lower_level = 0;
            }
            else { link_y_vel = (byte)(link_z_coord_mirror - (byte)link_z_coord); }
        }
        else { link_y_vel = (byte)(link_z_coord_mirror - (byte)link_z_coord); }
        link_actual_vel_z_mirror = link_actual_vel_z;
        link_actual_vel_z_copy_mirror = link_actual_vel_z_copy;
        link_z_coord_mirror = (ushort)((link_z_coord_mirror & 0xff00) | ((byte)link_z_coord));
    }

    // C: player.c:931 - Hop state 12 (horizontal ledge)
    public static void LinkState_HoppingHorizontallyOW()
    {
        link_direction = (byte)(sign8(link_actual_vel_x) ? 6 : 5);
        link_cant_change_direction = 0; link_actual_vel_y = 0; draw_water_ripples_or_grass = 0;
        LinkState_HandlingJump();
    }

    // C: player.c:1034 - Hop state 13 (diagonal up)
    public static void LinkState_HoppingDiagonallyUpOW()
    {
        draw_water_ripples_or_grass = 0;
        Player_ChangeZ(2);
        Link_MovePosition();
        if (sign8((byte)link_z_coord))
        {
            Link_SplashUponLanding();
            if (link_player_handler_state != kPlayerState_Swimming && link_is_in_deep_water == 0)
                Misc.Ancilla_Sfx2_Near(33);
            link_disable_sprite_damage = 0; link_auxiliary_state = 0;
            link_actual_vel_z = 0xff; link_z_coord = 0xffff; link_incapacitated_timer = 0; link_cant_change_direction = 0;
        }
    }

    // C: player.c:1051 - Hop state 14 (diagonal down)
    private static readonly byte[] kLedgeVelX = { 4,4,4,10,10,10,11,18,18,18,20,20,20,20,22,22,26,26,26,26,28,28,28,28 };
    public static void LinkState_HoppingDiagonallyDownOW()
    {
        byte dir = (byte)(sign8(link_actual_vel_x) ? 2 : 3);
        link_last_direction_moved_towards = dir;
        link_cant_change_direction = 0; link_actual_vel_y = 0; draw_water_ripples_or_grass = 0;
        if (link_incapacitated_timer == 0 && link_actual_vel_z_mirror == 0)
        {
            link_last_direction_moved_towards = 1;
            ushort old_x = link_x_coord;
            Misc.Ancilla_Sfx2_Near(32);
            LinkHop_FindLandingSpotDiagonallyDown();
            link_x_coord = old_x;
            int t = (ushort)(link_y_coord - link_y_coord_original);
            int idx = t >> 3; if (idx > 23) idx = 23;
            sbyte velx = (sbyte)kLedgeVelX[idx];
            link_actual_vel_x = (byte)(dir != 2 ? velx : -velx);
            if (player_is_indoors == 0) link_is_on_lower_level = 2;
        }
        LinkState_HandlingJump();
    }

    public static void LinkState_0F()
    {  // 878c69
        System.Diagnostics.Debug.Assert(false);
    }

    // C: player.c:1136 - Full dash state handler (157 lines)
    private static readonly byte[] kDashTab1_C = { 7, 15, 15 };
    private static byte[] kDashTab1 => VersionTables.Bytes("kDashTab1", kDashTab1_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kDashTab2 = { 8, 4, 2, 1 };
    private static readonly byte[] kDashCtrlsToDir = { 0, 1, 2, 0, 4, 4, 4, 0, 8, 8, 8, 0, 0, 0, 0, 0 };
    public static void LinkState_Dashing()
    {
        CacheCameraPropertiesIfOutdoors();
        if (Link_HandleBunnyTransformation()) { if (link_player_handler_state == 23) PlayerHandler_17_Bunny(); return; }
        if (link_is_running == 0) { link_disable_sprite_damage = 0; link_countdown_for_dash = 0; link_speed_setting = 0; link_player_handler_state = kPlayerState_Ground; link_cant_change_direction = 0; return; }
        if ((button_mask_b_y & 0x80) != 0 && button_b_frames >= 9) button_b_frames = 9;
        fallhole_var2 = 0;
        if (link_auxiliary_state != 0)
        {
            link_disable_sprite_damage = 0; link_countdown_for_dash = 0; link_speed_setting = 0;
            link_cant_change_direction = 0; link_is_running = 0; bitmask_of_dragstate = 0;
            if (link_electrocute_on_touch != 0)
            {
                if (link_cape_mode != 0) Link_ForceUnequipCape_quietly();
                Link_ResetSwordAndItemUsage(); link_disable_sprite_damage = 1;
                player_handler_timer = 0; link_delay_timer_spin_attack = 2;
                link_animation_steps = 0; link_direction &= 0xf0; Misc.Ancilla_Sfx3_Near(43);
                link_player_handler_state = kPlayerState_Electrocution; LinkState_Zapped();
            }
            else { link_player_handler_state = kPlayerState_RecoilWall; LinkState_Recoil(); }
            return;
        }
        byte a = link_countdown_for_dash;
        if (a == 0) a = index_of_dashing_sfx--;
        if ((kDashTab1[link_countdown_for_dash >> 4] & a) == 0) Misc.Ancilla_Sfx2_Near(35);
        if (sign8(--link_countdown_for_dash))
        {
            link_countdown_for_dash = 0;
            if (follower_indicator == (byte)kTagalongArr1[follower_indicator])
                follower_indicator = (byte)kTagalongArr2[follower_indicator];
        }
        else
        {
            // Charging phase
            index_of_dashing_sfx = 0;
            if ((joypad1L_last & kJoypadL_A) == 0 && !LinkByCode.IsDashing)   // port: a mod's dash needs no button
            {
                link_animation_steps = 0; link_countdown_for_dash = 0; link_speed_setting = 0;
                link_player_handler_state = kPlayerState_Ground; link_is_running = 0;
                if ((button_mask_b_y & 0x80) == 0) link_cant_change_direction = 0;
                return;
            }
            Ancilla.AncillaAdd_DashDust_charging(30, 0);
            link_x_vel = link_y_vel = 0; link_dash_ctr = 64; link_speed_setting = 16;
            byte dir;
            if ((button_mask_b_y & 0x80) != 0 || is_standing_in_doorway != 0 || (dir = (byte)(joypad1H_last & kJoypadH_AnyDir)) == 0)
                dir = kDashTab2[link_direction_facing >> 1];
            link_some_direction_bits = link_direction = link_direction_last = dir;
            link_moving_against_diag_tile = 0;
            Link_HandleMovingAnimation_FullLongEntry();
            ushort org_x = link_x_coord, org_y = link_y_coord;
            link_y_coord_safe_return_lo = (byte)link_y_coord; link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
            link_x_coord_safe_return_lo = (byte)link_x_coord; link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
            Link_HandleMovingFloor(); Link_ApplyConveyor();
            if (player_on_somaria_platform != 0) Link_HandleVelocityAndSandDrag(org_x, org_y);
            link_y_vel = (byte)(link_y_coord - link_y_coord_safe_return_lo);
            link_x_vel = (byte)(link_x_coord - link_x_coord_safe_return_lo);
            Link_HandleCardinalCollision(); HandleIndoorCameraAndDoors();
            return;
        }
        // Active dash phase
        if (link_animation_steps >= 6) link_animation_steps = 0;
        link_dash_ctr--;
        if (link_dash_ctr < 32) link_dash_ctr = 32;
        Ancilla.AncillaAdd_DashDust(30, 0);
        link_spin_attack_step_counter = 0;
        if (((link_sword_type + 1) & 0xfe) != 0) TileDetect.TileDetect_MainHandler(7);
        if (GameHost.StoryAnswer(GameHost.kStoryEquipment, GearStory.CanFight)) { button_mask_b_y |= 0x80; button_b_frames = 9; }
        link_incapacitated_timer = 0;
        bool want_stop = false;
        if (ParallelWorlds.Of123 && (enhanced_features0 & Features.kFeatures0_TurnWhileDashing) == 0)
            want_stop = ParallelWorlds.DashStops();
        else if ((Features.enhanced_features0 & Features.kFeatures0_TurnWhileDashing) != 0)
        {
            if ((joypad1L_last & kJoypadL_A) == 0) { link_countdown_for_dash = 0x11; want_stop = true; }
            else
            {
                byte t = kDashCtrlsToDir[joypad1H_last & kJoypadH_AnyDir];
                if (t != 0 && t != link_direction_last)
                { link_direction = link_direction_last = t; link_some_direction_bits = t; Link_HandleMovingAnimation_FullLongEntry(); }
            }
        }
        else { want_stop = (joypad1H_last & kJoypadH_AnyDir) != 0 && (joypad1H_last & kJoypadH_AnyDir) != kDashTab2[link_direction_facing >> 1]; }
        if (LinkByCode.IsDashing) { link_countdown_for_dash = 0; want_stop = LinkByCode.StopsDash((byte)(joypad1H_last & kJoypadH_AnyDir)); }   // port: a mod's dash
        if (want_stop)
        {
            link_player_handler_state = kPlayerState_StopDash; button_mask_b_y &= unchecked((byte)~0x80);
            button_b_frames = 0; link_delay_timer_spin_attack = 0; LinkState_ExitingDash(); return;
        }
        if (link_speed_setting == 0 && (Features.enhanced_features0 & Features.kFeatures0_TurnWhileDashing) != 0) link_speed_setting = 16;
        byte ddir = (byte)(force_move_any_direction & 0xf);
        if (ddir == 0) ddir = kDashTab2[link_direction_facing >> 1];
        link_direction = link_direction_last = ddir;
        Link_HandleDiagonalCollision(); Link_HandleVelocity(); Link_HandleCardinalCollision();
        Link_HandleMovingAnimation_FullLongEntry(); fallhole_var1 = 0; HandleIndoorCameraAndDoors();
    }

    public static void LinkState_ExitingDash()
    {
        CacheCameraPropertiesIfOutdoors();
        if ((joypad1H_last & kJoypadH_AnyDir) != 0 || link_countdown_for_dash >= 16)
        { link_countdown_for_dash = 0; link_speed_setting = 0; link_player_handler_state = kPlayerState_Ground; link_is_running = 0; swimcoll_var5[0] &= 0xff00; if (button_b_frames < 9) link_cant_change_direction = 0; }
        else link_countdown_for_dash++;
        Link_HandleMovingAnimation_FullLongEntry();
    }

    // C: player.c:3072 - Full hookshot pull state (145 lines)
    private static readonly sbyte[] kHookshotArrA = { -8, -16, 0, 0 };
    private static readonly sbyte[] kHookshotArrB = { 0, 0, 4, -12 };
    private static readonly sbyte[] kHookshotArrC = { -64, 64, 0, 0 };
    private static readonly sbyte[] kHookshotArrD = { 0, 0, -64, 64 };
    public static void LinkState_Hookshotting()
    {  // 87ab7c
        link_give_damage = 0;
        link_auxiliary_state = 0;
        link_incapacitated_timer = 0;
        int i = 4;
        while (ancilla_type[i] != 0x1f)
        {
            if (--i < 0)
            {
                if (!sign8(--link_delay_timer_spin_attack))
                    return;
                player_handler_timer = 0;
                link_disable_sprite_damage = 0;
                button_mask_b_y &= unchecked((byte)~0x40);
                link_cant_change_direction &= unchecked((byte)~1);
                link_position_mode &= unchecked((byte)~4);
                link_player_handler_state = kPlayerState_Ground;
                if (button_b_frames >= 9)
                    button_b_frames = 9;
                return;
            }
        }

        if (sign8(--link_delay_timer_spin_attack))
            link_delay_timer_spin_attack = 0;

        if (related_to_hookshot == 0)
        {
            link_y_coord_safe_return_lo = (byte)link_y_coord;
            link_x_coord_safe_return_lo = (byte)link_x_coord;
            link_y_vel = link_x_vel = 0;
            Link_HandleCardinalCollision();
            return;
        }

        player_on_somaria_platform = 0;

        byte hei = hookshot_effect_index;
        byte t = Get_ancilla_item_to_link(hei);
        Set_ancilla_item_to_link(hei, --t);
        if (sign8(t))
        {
            Set_ancilla_item_to_link(hei, 0);
        }
        else
        {
            ushort x = (ushort)(Get_ancilla_x_lo(hei) | (Get_ancilla_x_hi(hei) << 8));
            ushort y = (ushort)(Get_ancilla_y_lo(hei) | (Get_ancilla_y_hi(hei) << 8));
            sbyte r4 = kHookshotArrA[Get_ancilla_dir(hei)];
            sbyte r6 = kHookshotArrB[Get_ancilla_dir(hei)];
            link_actual_vel_x = link_actual_vel_y = 0;
            sbyte r8 = kHookshotArrC[Get_ancilla_dir(hei)];
            sbyte r10 = kHookshotArrD[Get_ancilla_dir(hei)];

            ushort yd = (ushort)(short)(y + r4 - link_y_coord);
            if ((short)yd < 0)
                yd = (ushort)-yd;
            if (yd >= 2)
                link_actual_vel_y = (byte)r8;

            ushort xd = (ushort)(short)(x + r6 - link_x_coord);
            if ((short)xd < 0)
                xd = (ushort)-xd;
            if (xd >= 2)
                link_actual_vel_x = (byte)r10;

            if ((link_actual_vel_x | link_actual_vel_y) != 0)
                goto loc_87AD49;
        }

        ancilla_type[hei] = 0;
        tagalong_var7 = tagalong_var1;
        link_player_handler_state = kPlayerState_Ground;
        player_handler_timer = 0;
        link_delay_timer_spin_attack = 0;
        related_to_hookshot = 0;
        button_mask_b_y &= unchecked((byte)~0x40);
        link_cant_change_direction &= unchecked((byte)~1);
        link_position_mode &= unchecked((byte)~4);
        link_disable_sprite_damage = 0;

        if (Get_ancilla_arr1(hei) != 0)
        {
            link_is_on_lower_level_mirror ^= 1;
            dung_cur_floor--;
            if (kind_of_in_room_staircase == 0)
            {
                Ram.g_ram[0x48E] = (byte)dungeon_room_index;  // BYTE(dungeon_room_index2) = dungeon_room_index
                Ram.g_ram[0xA0] += 0x10;                       // BYTE(dungeon_room_index) += 0x10
            }
            if (kind_of_in_room_staircase != 2)
                link_is_on_lower_level ^= 1;
            Dungeon.Dungeon_FlagRoomData_Quadrants();
        }
        TileDetect.Player_TileDetectNearby();
        if ((tiledetect_deepwater & 0xf) != 0 && link_is_in_deep_water == 0)
        {
            link_is_in_deep_water = 1;
            link_some_direction_bits = link_direction_last;
            Link_ResetSwimmingState();
            Ancilla.AncillaAdd_Splash(21, 0);
            link_player_handler_state = kPlayerState_Swimming;
            Link_ForceUnequipCape_quietly();
            link_state_bits = 0;
            link_picking_throw_state = 0;
            link_grabbing_wall = 0;
            link_speed_setting = 0;
            if (player_is_indoors != 0)
                link_is_on_lower_level = 1;
            if (button_b_frames >= 9)
                button_b_frames = 9;
        }
        else if ((tiledetect_pit_tile & 0xf) != 0)
        {
            byte_7E005C = 9;
            link_this_controls_sprite_oam = 0;
            player_near_pit_state = 1;
            link_player_handler_state = kPlayerState_FallingIntoHole;
            if (button_b_frames >= 9)
                button_b_frames = 9;
        }
        else
        {
            link_y_coord_safe_return_lo = (byte)link_y_coord;
            link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
            link_x_coord_safe_return_lo = (byte)link_x_coord;
            link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
            Link_HandleCardinalCollision();
            HandleIndoorCameraAndDoors();
        }
        return;
    loc_87AD49:
        Link_MovePosition();
        TileDetect.TileDetect_MainHandler(5);
        if (player_is_indoors != 0)
        {
            byte xb = (byte)(tiledetect_vertical_ledge >> 4 | tiledetect_vertical_ledge | detection_of_ledge_tiles_horiz_uphoriz);
            if ((xb & 1) != 0 && sign8(--hookshot_var1))
            {
                hookshot_var1 = 3;
                related_to_hookshot ^= 2;
            }
        }
        draw_water_ripples_or_grass = 0;
        if ((related_to_hookshot & 2) == 0)
        {
            if ((tiledetect_thick_grass & 1) != 0)
            {
                draw_water_ripples_or_grass = 2;
                if (!Link_PermissionForSloshSounds())
                    Misc.Ancilla_Sfx2_Near(26);
            }
            else if (((tiledetect_shallow_water | tiledetect_deepwater) & 1) != 0)
            {
                draw_water_ripples_or_grass++;
                Misc.Ancilla_Sfx2_Near((byte)((byte)overworld_screen_index == 0x70 ? 27 : 28));
            }
        }

        HandleIndoorCameraAndDoors();
    }
    public static bool Link_PermissionForSloshSounds()
    { if ((link_direction & 0xf) == 0) return true; return link_player_handler_state != 17 ? (frame_counter & 0xf) != 0 : (frame_counter & 7) != 0; }
    // C: player.c:2959 - Mirror world crossing
    // C: player.c:2959
    private static void DoMirrorWarp()
    {
        submodule_index = 44; link_need_for_pullforrupees_sprite = 0;
        link_triggered_by_whirlpool_sprite = 1; subsubmodule_index = 0;
        link_actual_vel_x = link_actual_vel_y = 0;
        link_player_handler_state = kPlayerState_Mirror;
    }
    public static void LinkState_CrossingWorlds()
    {
        Link_ResetProperties_B();
        TileDetect.TileCheckForMirrorBonk();
        byte t = (byte)(R12 | R14);
        bool diffWorld = (overworld_screen_index & 0x40) != last_light_vs_dark_world;
        if (diffWorld && ((t & 0xc) != 0 && BitSum4(t) >= 2 || GameHost.World.MirrorBonksAt(link_x_coord, link_y_coord))) { DoMirrorWarp(); return; }   // port: a mod's bonk places
        if (BitSum4((byte)tiledetect_deepwater) >= 2)
        {
            if (link_item_flippers != 0)
            {
                link_is_in_deep_water = 1; link_some_direction_bits = link_direction_last;
                Link_ResetSwimmingState(); link_player_handler_state = kPlayerState_Swimming;
                Link_ForceUnequipCape_quietly(); link_speed_setting = 0; return;
            }
            if (diffWorld) { DoMirrorWarp(); return; }
            CheckAbilityToSwim();
        }
        if (link_is_in_deep_water != 0) { link_is_in_deep_water = 0; link_direction_last = link_some_direction_bits; }
        link_countdown_for_dash = 0; link_is_running = 0; link_speed_setting = 0;
        button_mask_b_y = 0; button_b_frames = 0; link_cant_change_direction = 0;
        swimcoll_var5[0] &= unchecked((ushort)~0xff); link_actual_vel_y = 0;
        if (diffWorld) num_memorized_tiles = 0;
        link_player_handler_state = (byte)((GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) || !GameHost.IsBunnyWorld((overworld_screen_index & 0x40) != 0)) ? kPlayerState_Ground : kPlayerState_PermaBunny);
    }
    // C: player.c:3707 - Tree/rupee pull state (76 lines)
    private static readonly byte[] kGrabWall_AnimSteps2 = { 0, 1, 2, 3, 4, 0, 1, 2, 3, 0x20 };
    public static void LinkState_TreePull()
    {
        CacheCameraPropertiesIfOutdoors();
        if (link_auxiliary_state != 0) { HandleLink_From1D(); return; }
        if (link_grabbing_wall != 0)
        {
            if (button_mask_b_y == 0)
            {
                if ((joypad1L_last & kJoypadL_A) == 0)
                {
                    link_grabbing_wall = 0; link_var30d = 0; some_animation_timer = 2;
                    some_animation_timer_steps = 0; link_cant_change_direction = 0;
                    link_player_handler_state = 0; LinkState_Default(); return;
                }
                if ((joypad1H_last & kJoypadH_Down) == 0) goto out_tree;
                button_mask_b_y = 4; Misc.Ancilla_Sfx2_Near(0x22);
            }
            if (!sign8(--some_animation_timer)) goto out_tree;
            int j = ++link_var30d;
            some_animation_timer_steps = kGrabWall_AnimSteps[j];
            some_animation_timer = kGrabWall_AnimTimer[j];
            if (j != 7) goto out_tree;
            link_grabbing_wall = 0; link_var30d = 0; some_animation_timer = 2;
            some_animation_timer_steps = 0; link_state_bits = 1; link_picking_throw_state = 0;
        }
        if ((bitmask_of_dragstate & 9) != 0)
        { link_direction_facing = 0; link_state_bits = 0; link_cant_change_direction = 0; link_player_handler_state = kPlayerState_Ground; return; }
        if (link_var30d == 9)
        { if ((filtered_joypad_H & kJoypadH_AnyDir) == 0) goto out2; link_player_handler_state = kPlayerState_Ground; LinkState_Default(); return; }
        Ancilla.AncillaAdd_DashDust_charging(0x1e, 0);
        if (sign8(--some_animation_timer))
        {
            int j2 = ++link_var30d;
            some_animation_timer_steps = kGrabWall_AnimSteps2[j2];
            some_animation_timer = 2; link_actual_vel_y = 48;
            if (j2 == 9) { link_direction_facing = 0; link_state_bits = 0; link_cant_change_direction = 0; link_player_handler_state = kPlayerState_Ground; return; }
        }
        Flag67WithDirections();
        if ((link_direction & 3) == 0) link_actual_vel_x = 0;
        if ((link_direction & 0xc) == 0) link_actual_vel_y = 0;
        out_tree:
        Link_MovePosition();
        out2:
        Link_HandleCardinalCollision(); HandleIndoorCameraAndDoors();
    }
    // C: player.c:1385 - Full pit/hole state handler (176 lines)
    private static readonly byte[] kFallHolePitDirs = { 12, 3, 10, 5 };
    private static readonly byte[] kFallHoleDirs = { 5, 6, 9, 10, 4, 8, 1, 2 };
    private static readonly byte[] kFallHoleDirs2 = { 10, 9, 6, 5, 8, 4, 2, 1 };
    public static void LinkState_Pits()
    {
        link_direction = 0;
        bool doAuxState = false;
        if (fallhole_var1 != 0 && ++fallhole_var2 == 0x20) { fallhole_var2 = 31; }
        else
        {
            if (link_is_running == 0) { doAuxState = true; }
            else
            {
                if (link_countdown_for_dash != 0 && ((Features.enhanced_features0 & Features.kFeatures0_MiscBugFixes) == 0 || (joypad1L_last & kJoypadL_A) != 0))
                { LinkState_Dashing(); return; }
                if ((joypad1H_last & kJoypadH_AnyDir) != 0 && (joypad1H_last & kJoypadH_AnyDir & link_direction) == 0)
                { Link_CancelDash(); doAuxState = true; }
            }
        }
        if (doAuxState && link_auxiliary_state != 1) link_direction = (byte)(joypad1H_last & kJoypadH_AnyDir);
        TileDetect.TileDetect_MainHandler(4);
        if ((tiledetect_pit_tile & 1) == 0)
        {
            if ((Features.enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0) player_near_pit_state = 0;
            if (link_is_running != 0) { LinkState_Dashing(); return; }
            link_speed_setting = 0; Link_CancelDash();
            if ((button_mask_b_y & 0x80) == 0) link_cant_change_direction &= unchecked((byte)~1);
            player_near_pit_state = 0;
            link_player_handler_state = (byte)(link_is_bunny_mirror == 0 ? kPlayerState_Ground :
                GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) ? kPlayerState_TempBunny : kPlayerState_PermaBunny);
            if (link_player_handler_state == kPlayerState_PermaBunny) PlayerHandler_17_Bunny();
            else if (link_player_handler_state == kPlayerState_TempBunny) LinkState_TemporaryBunny();
            else LinkState_Default();
            return;
        }
        TileDetect.Player_TileDetectNearby();
        link_speed_setting = 4;
        if ((tiledetect_pit_tile & 0xf) == 0)
        {
            player_near_pit_state = 0; link_speed_setting = 0;
            link_player_handler_state = (byte)(link_is_bunny_mirror == 0 ? kPlayerState_Ground :
                GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) ? kPlayerState_TempBunny : kPlayerState_PermaBunny);
            Link_CancelDash(); if ((button_mask_b_y & 0x80) == 0) link_cant_change_direction &= unchecked((byte)~1);
            return;
        }
        if ((tiledetect_pit_tile & 0xf) != 0xf)
        {
            int ii = 3;
            bool found = false;
            for (; ii >= 0; ii--) { if ((tiledetect_pit_tile & 0xf) == kFallHolePitDirs[ii]) { ii += 4; found = true; break; } }
            if (!found) { ii = 3; byte pit = (byte)tiledetect_pit_tile; while ((pit & 1) == 0) { ii--; pit >>= 1; } }
            byte_7E02C9 = (byte)ii;
            if ((link_direction & kFallHoleDirs[ii]) != 0)
            { link_direction_last = link_direction; link_speed_setting = 6; Link_HandleMovingAnimation_FullLongEntry(); }
            else { byte old = link_direction; link_direction |= kFallHoleDirs2[byte_7E02C9]; if (old != 0) Link_HandleMovingAnimation_FullLongEntry(); }
            Link_HandleDiagonalCollision(); Link_HandleVelocity(); Link_HandleCardinalCollision(); ApplyLinksMovementToCamera();
            return;
        }
        // Initiate fall
        if (player_near_pit_state != 2)
        {
            if (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0)) { link_need_for_poof_for_transform = 0; link_is_bunny = 0; link_is_bunny_mirror = 0; link_timer_tempbunny = 0; }
            link_direction = 0; player_near_pit_state = 2; link_disable_sprite_damage = 1;
            button_mask_b_y = 0; button_b_frames = 0; link_item_in_hand = 0; link_position_mode = 0;
            link_incapacitated_timer = 0; link_auxiliary_state = 0; Misc.Ancilla_Sfx3_Near(31);
        }
        link_cant_change_direction = 0; link_incapacitated_timer = 0; link_z_coord = 0;
        link_actual_vel_z = 0; link_auxiliary_state = 0; link_give_damage = 0; link_is_transforming = 0;
        Link_ForceUnequipCape_quietly();
        if (!GameCode.Has(CodeDifference.PitFallVulnerable))
            link_disable_sprite_damage++;
        if (!sign8(--byte_7E005C)) return;
        byte x = ++link_this_controls_sprite_oam;
        byte_7E005C = 9;
        if (follower_indicator != 13 && x == 1) tagalong_var5 = x;
        if (x == 6)
        {
            Link_CancelDash(); submodule_index = 7; link_this_controls_sprite_oam = 6;
            player_near_pit_state = 3; link_visibility_status = 12; link_speed_modifier = 16;
            ushort yOff = (ushort)((byte)(link_y_coord - BG2VOFS_copy2));
            link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0; some_animation_timer = 0;
            if (player_is_indoors != 0)
            {
                Ram.g_ram[0xA2] = (byte)dungeon_room_index;
                Dungeon.Dungeon_FlagRoomData_Quadrants();
                if (Dungeon.Dungeon_IsPitThatHurtsPlayer()) { DungeonPitDoDamage(); return; }
            }
            Ram.g_ram[0xA2] = (byte)dungeon_room_index;
            Ram.g_ram[0xA0] = Ram.Get_dung_hdr_travel_destinations(0);
            if (RoomStore.CurTravelHi[0] >= 0) Ram.g_ram[0xA1] = (byte)RoomStore.CurTravelHi[0];   // port: a mod's hole to another bank
            Ram.Set_tiledetect_which_y_pos(0, link_y_coord);
            link_y_coord = (ushort)(link_y_coord - yOff - 0x10);
            if (player_is_indoors != 0) { HandleLayerOfDestination(); }
            else
            {
                if ((byte)overworld_screen_index != (ParallelWorlds.On ? 0x35 : 5))   // (07:94DB)
                { Overworld.Overworld_GetPitDestination(); main_module_index = 17; submodule_index = 0; subsubmodule_index = 0; }
                else { Overworld.TakeDamageFromPit(); }
            }
        }
    }
    // C: player.c:1643 - uses kSwimmingTab1 defined at class level
    public static void PlayerHandler_04_Swimming()
    {
        if (link_item_flippers == 0 && GameCode.Has(CodeDifference.FlippersCheckedFirst)) return;
        if (link_auxiliary_state != 0)
        {
            link_player_handler_state = kPlayerState_RecoilWall; link_z_coord &= 0xff;
            ResetAllAcceleration(); link_maybe_swim_faster = 0; link_swim_hard_stroke = 0;
            if (GameHost.Items.SwordWhileSwimming) Link_ResetSwordAndItemUsage();   // port
            link_cant_change_direction &= unchecked((byte)~1); LinkState_Recoil(); return;
        }
        bool sword = GameHost.Items.SwordWhileSwimming && link_sword_type != 0 && link_sword_type != 0xff && link_is_bunny_mirror == 0;   // port
        if (!sword) { button_mask_b_y = 0; button_b_frames = 0; link_delay_timer_spin_attack = 0; }
        link_spin_attack_step_counter = 0; link_state_bits = 0; link_picking_throw_state = 0;
        if (sword) Link_SwingSwordInWater();   // port
        if (link_item_flippers == 0 && !GameCode.Has(CodeDifference.FakeFlippers)) return;
        if ((swimcoll_var7[0] | swimcoll_var7[1]) == 0)
        {
            if ((byte)swimcoll_var5[0] != 2 && (byte)swimcoll_var5[1] != 2) ResetAllAcceleration();
            link_animation_steps &= 1;
            if (++link_counter_var1 >= 16) { link_counter_var1 = 0; byte_7E02CC = 0; link_animation_steps = (byte)((link_animation_steps & 1) ^ 1); }
        }
        else
        {
            if (++link_counter_var1 >= 8) { link_counter_var1 = 0; link_animation_steps = (byte)((link_animation_steps + 1) & 3); byte_7E02CC = kSwimmingTab1[link_animation_steps]; }
        }
        if (link_swim_hard_stroke == 0)
        {
            byte t = 0;
            if ((swimcoll_var7[0] | swimcoll_var7[1]) == 0 || (t = (byte)(((filtered_joypad_L & kJoypadL_A) | filtered_joypad_H & (sword ? 0x7f : 0xff)) & 0xc0)) == 0)   // port: B is the sword's
            { Link_HandleSwimMovements(); return; }
            link_swim_hard_stroke = t; Misc.Ancilla_Sfx2_Near(37);
            link_maybe_swim_faster = 1; swimming_countdown = 7; Link_HandleSwimAccels();
        }
        if (sign8(--swimming_countdown))
        {
            swimming_countdown = 7;
            if (++link_maybe_swim_faster == 5) { link_maybe_swim_faster = 0; link_swim_hard_stroke &= unchecked((byte)~0xC0); }
        }
        Link_HandleSwimMovements();
    }

    // port: Game.Items.Functions.SwordWhileSwimming: the swing of the ground (Link_HandleSwordCooldown), without what comes
    // after it when B is held (the charge, the spin attack, the pokes at the walls): the swing over, the sword goes back.
    private static void Link_SwingSwordInWater()
    {
        button_mask_b_y &= 0x81;
        if (!sign8(--link_sword_delay_timer)) return;
        link_sword_delay_timer = 0;
        if (button_b_frames < 9) Link_CheckForSwordSwing();
        if (button_b_frames >= 9) { Link_ResetSwordAndItemUsage(); link_spin_attack_step_counter = 0; }
    }

    // C: player.c:1704
    public static void Link_HandleSwimMovements()
    {
        byte t;
        if ((t = (byte)(force_move_any_direction & 0xf)) == 0 && (t = (byte)(joypad1H_last & kJoypadH_AnyDir)) == 0)
        {
            link_y_vel = link_x_vel = 0;
            Link_FlagMaxAccels();
            if (link_flag_moving != 0)
            {
                if (link_is_running != 0) { t = link_some_direction_bits; }
                else { if ((swimcoll_var7[0] | swimcoll_var7[1]) == 0) { bitmask_of_dragstate = 0; Link_ResetSwimmingState(); } goto outSwim; }
            }
            else { if (link_player_handler_state != kPlayerState_Swimming) link_animation_steps = 0; goto outSwim; }
        }
        if (t != link_some_direction_bits)
        { link_some_direction_bits = t; link_subpixel_x = link_subpixel_y = 0; link_moving_against_diag_tile = 0; bitmask_of_dragstate = 0; }
        Link_SetIceMaxAccel(); Link_SetMomentum(); Link_SetTheMaxAccel();
        outSwim:
        Link_HandleDiagonalCollision(); Link_HandleVelocity(); Link_HandleCardinalCollision();
        Link_HandleMovingAnimation_FullLongEntry(); fallhole_var1 = 0; HandleIndoorCameraAndDoors();
    }

    public static void EtherTablet_StartCutscene() { button_b_frames = 0xc0; link_delay_timer_spin_attack = 0; link_player_handler_state = kPlayerState_ReceivingEther; link_disable_sprite_damage = 1; flag_block_link_menu = 1; }
    // C: player.c:560
    public static void LinkState_ReceivingEther()
    {
        link_auxiliary_state = 0; link_incapacitated_timer = 0; link_give_damage = 0;
        // C: int i = --WORD(button_b_frames) (16-bit, button_b_frames + the byte after it)
        ushort w = (ushort)(Ram.g_ram[0x3C] | Ram.g_ram[0x3D] << 8); w--;
        Ram.g_ram[0x3C] = (byte)w; Ram.g_ram[0x3D] = (byte)(w >> 8);
        int i = w;
        if (sign16(w)) { button_b_frames = 0; link_delay_timer_spin_attack = 0; }
        else if (i == 0xbf) link_force_hold_sword_up = 1;
        else if (i == 160) { ushort bx = link_x_coord, by = link_y_coord; link_x_coord = 0x6b0; link_y_coord = 0x37; Ancilla.AncillaAdd_EtherSpell(0x18, 0); link_x_coord = bx; link_y_coord = by; }
        else if (i == 0) { Ancilla.AncillaAdd_FallingPrize(0x29, 0, 4); flag_is_link_immobilized = 1; flag_block_link_menu = 0; }
    }
    public static void BombosTablet_StartCutscene() { button_b_frames = 0xe0; link_delay_timer_spin_attack = 0; link_player_handler_state = kPlayerState_ReceivingBombos; link_disable_sprite_damage = 1; flag_custom_spell_anim_active = 1; }
    // C: player.c:591
    public static void LinkState_ReceivingBombos()
    {
        link_auxiliary_state = 0; link_incapacitated_timer = 0; link_give_damage = 0;
        // C: int i = --WORD(button_b_frames) (16-bit, button_b_frames + the byte after it)
        ushort w = (ushort)(Ram.g_ram[0x3C] | Ram.g_ram[0x3D] << 8); w--;
        Ram.g_ram[0x3C] = (byte)w; Ram.g_ram[0x3D] = (byte)(w >> 8);
        int i = w;
        if (sign16(w)) { button_b_frames = 0; link_delay_timer_spin_attack = 0; }
        else if (i == 223) link_force_hold_sword_up = 1;
        else if (i == VersionTables.Byte("kReceivingBombos_SpellAt", 160)) { ushort bx = link_x_coord, by = link_y_coord; link_x_coord = 0x378; link_y_coord = 0xeb0; Ancilla.AncillaAdd_BombosSpell(0x19, 0); link_x_coord = bx; link_y_coord = by; }
        else if (i == 0) { Ancilla.AncillaAdd_FallingPrize(0x29, 5, 4); flag_is_link_immobilized = 1; }
    }
    public static void LinkState_ReadingDesertTablet() { if (--button_b_frames == 0) { link_player_handler_state = kPlayerState_Ground; Link_PerformDesertPrayer(); } }
    public static void HandleSomariaAndGraves()
    {
        if (player_is_indoors == 0 && link_something_with_hookshot != 0)
        {
            for (int i = 4; i >= 0; i--) if (ancilla_type[i] == 0x24) Gravestone_Move(i);
        }
        for (int i = 4; i >= 0; i--) { if (ancilla_type[i] == 0x2C) { SomariaBlock_HandlePlayerInteraction(i); return; } }
    }
    // C: player.c:2677 - uses kEtherAnimDelays/kEtherAnimStates defined below
    public static void LinkState_UsingEther()
    {
        flag_unk1++;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        step_counter_for_spin_attack++;
        if (step_counter_for_spin_attack == 4) Misc.Ancilla_Sfx3_Near(35);
        else if (step_counter_for_spin_attack == 9) Misc.Ancilla_Sfx2_Near(44);
        else if (step_counter_for_spin_attack == 12) step_counter_for_spin_attack = 10;
        byte[] table = (enhanced_features0 & Features.kFeatures0_DimFlashes) != 0 ? kEtherAnimDelaysNoFlash : kEtherAnimDelays;
        link_delay_timer_spin_attack = table[step_counter_for_spin_attack];
        state_for_spin_attack = kEtherAnimStates[step_counter_for_spin_attack];
        if (byte_7E0324 == 0 && step_counter_for_spin_attack == 10) { byte_7E0324 = 1; Ancilla.AncillaAdd_EtherSpell(24, 0); link_auxiliary_state = 0; link_incapacitated_timer = 0; }
    }

    // C: player.c:2726 - uses kBombosAnimDelays/kBombosAnimStates defined below
    public static void LinkState_UsingBombos()
    {
        flag_unk1++;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        step_counter_for_spin_attack++;
        if (step_counter_for_spin_attack == 4) Misc.Ancilla_Sfx3_Near(35);
        else if (step_counter_for_spin_attack == 10) Misc.Ancilla_Sfx2_Near(44);
        else if (step_counter_for_spin_attack == 20) step_counter_for_spin_attack = 19;
        link_delay_timer_spin_attack = kBombosAnimDelays[step_counter_for_spin_attack];
        state_for_spin_attack = kBombosAnimStates[step_counter_for_spin_attack];
        if (byte_7E0324 == 0 && step_counter_for_spin_attack == 19) { byte_7E0324 = 1; Ancilla.AncillaAdd_BombosSpell(25, 0); link_auxiliary_state = 0; link_incapacitated_timer = 0; }
    }

    // C: player.c:2777 - uses kQuakeAnimDelays/kQuakeAnimStates defined below
    public static void LinkState_UsingQuake()
    {
        flag_unk1++;
        link_actual_vel_x = link_actual_vel_y = 0;
        if (step_counter_for_spin_attack == 10)
        {
            link_actual_vel_z = link_actual_vel_z_mirror; link_actual_vel_z_copy = link_actual_vel_z_copy_mirror;
            link_z_coord = (ushort)((link_z_coord & 0xff00) | (link_z_coord_mirror & 0xff));
            link_auxiliary_state = 2; Player_ChangeZ(2); Link_MovePosition();
            link_actual_vel_z_mirror = link_actual_vel_z; link_actual_vel_z_copy_mirror = link_actual_vel_z_copy;
            link_z_coord_mirror = (ushort)((link_z_coord_mirror & 0xff00) | ((byte)link_z_coord));
            if (!sign8((byte)link_z_coord)) { state_for_spin_attack = (byte)(sign8(link_actual_vel_z) ? 21 : 20); return; }
        }
        else { if (!sign8(--link_delay_timer_spin_attack)) return; }
        step_counter_for_spin_attack++;
        if (step_counter_for_spin_attack == 4) Misc.Ancilla_Sfx3_Near(35);
        else if (step_counter_for_spin_attack == 10) Misc.Ancilla_Sfx2_Near(44);
        else if (step_counter_for_spin_attack == 11) Misc.Ancilla_Sfx2_Near(12);
        else if (step_counter_for_spin_attack == 12) step_counter_for_spin_attack = 11;
        link_delay_timer_spin_attack = kQuakeAnimDelays[step_counter_for_spin_attack];
        state_for_spin_attack = kQuakeAnimStates[step_counter_for_spin_attack];
        if (byte_7E0324 == 0 && step_counter_for_spin_attack == 11) { byte_7E0324 = 1; Ancilla.AncillaAdd_QuakeSpell(28, 0); link_auxiliary_state = 0; link_incapacitated_timer = 0; }
    }

    // C: player.c:2820
    public static void Link_ActivateSpinAttack() { Ancilla.AncillaAdd_SpinAttackInitSpark(42, 0, 0); Link_AnimateVictorySpin(); }
    public static void Link_AnimateVictorySpin()
    {
        link_player_handler_state = 3;
        link_spin_offsets = (byte)((link_direction_facing >> 1) * 12);
        link_delay_timer_spin_attack = 3;
        state_for_spin_attack = kLinkSpinGraphicsByDir[link_spin_offsets];
        step_counter_for_spin_attack = 0; button_b_frames = 144;
        link_cant_change_direction |= 1; button_mask_b_y = 0x80;
        LinkState_SpinAttack();
    }

    public static void LinkState_SpinAttack()
    {
        CacheCameraPropertiesIfOutdoors();
        if (link_auxiliary_state != 0)
        {
            int i = 4;
            do
            {
                if (ancilla_type[i] == 0x2a || ancilla_type[i] == 0x2b)
                    ancilla_type[i] = 0;
            } while (--i >= 0);
            link_z_coord &= 0xff;
            link_cant_change_direction &= unchecked((byte)~1);
            link_delay_timer_spin_attack = 0;
            button_b_frames = 0;
            button_mask_b_y = 0;
            bitfield_for_a_button = 0;
            state_for_spin_attack = 0;
            step_counter_for_spin_attack = 0;
            link_speed_setting = 0;
            if (link_electrocute_on_touch != 0)
            {
                if (link_cape_mode != 0)
                    Link_ForceUnequipCape_quietly();
                Link_ResetSwordAndItemUsage();
                link_disable_sprite_damage = 1;
                player_handler_timer = 0;
                link_delay_timer_spin_attack = 2;
                link_animation_steps = 0;
                link_direction &= unchecked((byte)~0xf);
                Misc.Ancilla_Sfx3_Near(43);
                link_player_handler_state = kPlayerState_Electrocution;
                LinkState_Zapped();
            }
            else
            {
                link_player_handler_state = kPlayerState_RecoilWall;
                LinkState_Recoil();
            }
            return;
        }
        if (link_incapacitated_timer != 0) Link_HandleRecoilAndTimer(false);
        else
        {
            link_direction = (byte)(GameHost.Player.SpinPace > 0 ? joypad1H_last & kJoypadH_AnyDir : 0);   // port: a mod lets him walk on
            byte state = link_player_handler_state;
            Link_HandleVelocity(); Link_HandleCardinalCollision();
            if (link_player_handler_state != state && GameHost.Player.SpinPace > 0)
            {   // port: he walked into a hole, into water, off a ledge: the spin is over
                SpinWalkedOff();
                return;
            }
            link_player_handler_state = kPlayerState_SpinAttacking; fallhole_var1 = 0; HandleIndoorCameraAndDoors();
        }
        if (!sign8(--link_delay_timer_spin_attack)) return;
        step_counter_for_spin_attack++;
        if (step_counter_for_spin_attack == 2)
            Misc.Ancilla_Sfx3_Near(35);
        if (step_counter_for_spin_attack == 12)
        {
            link_cant_change_direction &= unchecked((byte)~1);
            link_delay_timer_spin_attack = 0;
            button_b_frames = 0;
            state_for_spin_attack = 0;
            step_counter_for_spin_attack = 0;
            if (link_player_handler_state != kPlayerState_SpinAttackMotion)
            {
                button_mask_b_y = (byte)((button_b_frames != 0) ? (joypad1H_last & kJoypadH_B) : 0); // wtf, it's zero,
            }
            link_player_handler_state = kPlayerState_Ground;
        }
        else
        {
            state_for_spin_attack = kLinkSpinGraphicsByDir[step_counter_for_spin_attack + link_spin_offsets];
            link_delay_timer_spin_attack = kLinkSpinDelays[step_counter_for_spin_attack];
            TileDetect.TileDetect_MainHandler(8);
        }
    }

    // Item handlers
    public static void Link_HandleSwordCooldown()
    {
        if (!sign8(--link_sword_delay_timer)) return;
        link_sword_delay_timer = 0;
        if ((link_item_in_hand | link_position_mode) != 0) return;
        if (LinkByCode.TakeSpin()) { Link_ResetSwordAndItemUsage(); link_spin_attack_step_counter = 0; Link_ActivateSpinAttack(); return; }   // port
        if (button_b_frames < 9) { if (link_is_running == 0) Link_CheckForSwordSwing(); }
        else HandleSwordControls();
    }

    /// <summary>Port: the extra item button of that number (X 1, L 2, R 3) is pressed this frame.</summary>
    private static bool ItemButtonPressed(int button) => button == 1 ? FourthItem.IsPressed : button != 0 && (filtered_joypad_L & (button == 2 ? Hud.kJoypadL_L : Hud.kJoypadL_R)) != 0;
    /// <summary>Port: the item the button held now uses, Y's (<paramref name="onY"/>) unless one of the extra item buttons (X, L, R) is held.</summary>
    private static byte ItemUsedNow(byte onY)
    {
        int button = (link_item_in_hand | link_position_mode) == 0 && (joypad1H_last & kJoypadH_Y) == 0 ? Hud.GetCurrentItemButtonIndex() : 0;
        byte there = button != 0 ? Ram.g_ram[Hud.GetCurrentItemButtonPtr(button)] : (byte)0;
        return there != 0 ? Hud.Hud_LookupInventoryItem(there) : onY;
    }

    /// <summary>
    /// Port: the extra item button (X 1, L 2, R 3) that has <paramref name="item"/>, the one Link used last; 0: none. The cape and the
    /// cane of Byrna put on with it stay on until it is pressed again, as on Y (the C ends them as soon as the button is let go).
    /// </summary>
    private static int ButtonOfItemInUse(byte item) => current_item_active == item ? ButtonOfItem(item) : 0;

    private static int ButtonOfItem(byte item)
    {
        if (GameHost.PortAdditions && (enhanced_features0 & Features.kFeatures0_SwitchLR) != 0)
            for (int button = 1; button <= 3; button++)
                if (Ram.g_ram[Hud.GetCurrentItemButtonPtr(button)] is not 0 and var there && Hud.Hud_LookupInventoryItem(there) == item)
                    return button;
        return 0;
    }

    /// <summary>Port: the cane of Byrna's light comes from an extra item button, and stays on.</summary>
    public static bool ByrnaOnButton => ButtonOfItemInUse(13) != 0;
    /// <summary>Port: that button is pressed again.</summary>
    public static bool ByrnaButtonPressed => ItemButtonPressed(ButtonOfItemInUse(13));

    private static bool ByrnaLit()
    {
        for (int k = 0; k < 5; k++)
            if (ancilla_type[k] is 0x30 or 0x31)
                return true;
        return false;
    }

    private static bool StaysOn(byte item) => item switch
    {
        13 => ButtonOfItemInUse(13) != 0 && ByrnaLit(),
        19 => link_cape_mode != 0 && ButtonOfItemInUse(19) != 0,
        _ => false,
    };

    public static void Link_HandleYItem()
    {
        if (button_b_frames != 0 && button_b_frames < 9) return;
        byte item = current_item_y;
        if (link_is_bunny_mirror != 0 && ItemUsedNow(item) is not (11 or 20)) return;   // port: of the button held (the C looks at Y's only)
        if (is_archer_or_shovel_game != 0 && link_is_bunny_mirror == 0)
        {
            if (is_archer_or_shovel_game == 2)
                LinkItem_Bow();
            else
                LinkItem_Shovel();
            return;
        }
        byte old_down = joypad1H_last, old_pressed = filtered_joypad_H, old_bottle = link_item_bottle_index;
        byte slot = hud_cur_item;   // port: the item menu's place of what is used (CodeDifference.ItemMenuOf24)
        if ((old_pressed & kJoypadH_Y) == 0 && StaysOn(current_item_active))   // port
            item = current_item_active;
        // port: the time before the cape can be put on runs for a button's too (the C counts it while the cape is on Y)
        if (link_cape_mode == 0 && link_bunny_transform_timer != 0 && item != 19 && ButtonOfItem(19) != 0)
            link_bunny_transform_timer--;
        if ((link_item_in_hand | link_position_mode) == 0 && (old_down & kJoypadH_Y) == 0)
        {
            // Is any special key held down?
            int btn_index = Hud.GetCurrentItemButtonIndex();
            if (btn_index != 0)
            {
                int cur_item_ptr = Hud.GetCurrentItemButtonPtr(btn_index);
                if (Ram.g_ram[cur_item_ptr] != 0)
                {
                    if (Ram.g_ram[cur_item_ptr] >= Hud.kHudItem_Bottle1)
                        link_item_bottle_index = (byte)(Ram.g_ram[cur_item_ptr] - Hud.kHudItem_Bottle1 + 1);
                    slot = Ram.g_ram[cur_item_ptr];
                    item = Hud.Hud_LookupInventoryItem(slot);
                    // Pretend it's actually Y that's down
                    joypad1H_last = (byte)(old_down | kJoypadH_Y);
                    filtered_joypad_H = (byte)(old_pressed | (ItemButtonPressed(btn_index) ? kJoypadH_Y : 0));
                }
            }
        }
        // port: an item a mod has him use, as if Y were pressed for it
        if (LinkByCode.TakeItem() is not 0 and var asked)
        {
            item = (byte)asked;
            joypad1H_last = (byte)(old_down | kJoypadH_Y);
            filtered_joypad_H = (byte)(old_pressed | kJoypadH_Y);
            button_mask_b_y &= unchecked((byte)~0x40);
        }
        if (item != current_item_active)
        {
            if (current_item_active == 8 && (link_item_flute & 2) != 0)
                button_mask_b_y &= unchecked((byte)~0x40);
            if (current_item_active == 19 && link_cape_mode != 0)
                Link_ForceUnequipCape();
        }
        if ((link_item_in_hand | link_position_mode) == 0) current_item_active = item;
        if (current_item_active == 5 || current_item_active == 6) eq_selected_rod = (byte)(current_item_active - 5 + 1);
        // Port: a mod's item on Y (current_item_y is 0 then), used on a new press while Link's hands are free.
        if (current_item_active == 0 && (filtered_joypad_H & kJoypadH_Y) != 0 && (link_item_in_hand | link_position_mode) == 0 &&
            link_incapacitated_timer == 0 && GameHost.Menus.ModItems is { Equipped: >= 0 } modItems)
            modItems.Use();
        switch (current_item_active)
        {
            case 0: break;
            case 1: LinkItem_Bombs(); break;
            case 2: LinkItem_Boomerang(); break;
            case 3: LinkItem_Bow(); break;
            case 4: LinkItem_Hammer(); break;
            case 5: case 6: LinkItem_Rod(); break;
            case 7: LinkItem_Net(); break;
            case 8: if (GameCode.Has(CodeDifference.ShovelHasItsPlace)) LinkItem_BottleShovelOrFlute(slot); else LinkItem_ShovelAndFlute(); break;
            case 9: LinkItem_Lamp(); break;
            case 10: LinkItem_Powder(); break;
            case 11: if (GameCode.Has(CodeDifference.ShovelHasItsPlace)) LinkItem_BottleShovelOrFlute(slot); else LinkItem_Bottle(); break;
            case 12: LinkItem_Book(); break;
            case 13: LinkItem_CaneOfByrna(); break;
            case 14: LinkItem_Hookshot(); break;
            case 15: LinkItem_Bombos(); break;
            case 16: LinkItem_Ether(); break;
            case 17: LinkItem_Quake(); break;
            case 18: LinkItem_CaneOfSomaria(); break;
            case 19: LinkItem_Cape(); break;
            case 20: LinkItem_Mirror(); break;
            case 21: LinkItem_Shovel(); break;
            case LinkByCode.Flute: LinkItem_Flute(); break;   // port: the flute, whichever of the two he has
        }
        joypad1H_last = old_down;
        filtered_joypad_H = old_pressed;
        link_item_bottle_index = old_bottle;
    }

    // C: player.c:2058-2118 Link_HandleAPress
    private static readonly byte[] kAbilityBitmasks = { 0xE0, 0x40, 4, 0xE0, 0xE0, 0xE0, 0xE0, 0xE0 };

    public static void Link_APress_PerformBasic(byte action_x2)
    {  // 879c5f
        switch (action_x2 >> 1)
        {
            case 0: Link_PerformDesertPrayer(); break;
            case 1: Link_PerformThrow(); break;
            case 2: Link_PerformDash(); break;
            case 3: Link_PerformGrab(); break;
            case 4: Link_PerformRead(); break;
            case 5: Link_PerformOpenChest(); break;
            case 6: Link_PerformStatueDrag(); break;
            case 7: Link_PerformRupeePull(); break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }
    }

    public static void Link_HandleAPress()
    {
        flag_is_sprite_to_pick_up_cached = 0;
        if (link_item_in_hand != 0 || (link_position_mode & 0x1f) != 0 || byte_7E0379 != 0) return;
        if (button_b_frames < 9 && (button_mask_b_y & 0x80) != 0) return;
        byte action = tile_action_index;
        if ((link_state_bits | link_grabbing_wall) == 0)
        {
            if (!Link_CheckNewAPress()) { bitfield_for_a_button = 0; return; }
            if (link_need_for_pullforrupees_sprite != 0 && link_direction_facing == 0)
            {
                action = 7;
            }
            else if (link_is_near_moveable_statue != 0)
            {
                action = 6;
            }
            else
            {
                if (flag_is_ancilla_to_pick_up == 0)
                {
                    if (flag_is_sprite_to_pick_up == 0)
                    {
                        // C: action = Link_HandleLiftables(); goto attempt_action;
                        action = Link_HandleLiftables();
                        goto attempt_action;
                    }
                    flag_is_sprite_to_pick_up_cached = flag_is_sprite_to_pick_up;
                }
                if (button_b_frames != 0)
                    Link_ResetSwordAndItemUsage();
                if ((link_item_in_hand | link_position_mode) != 0)
                {
                    link_item_in_hand = 0;
                    link_position_mode = 0;
                    Link_ResetBoomerangYStuff();
                    flag_for_boomerang_in_place = 0;
                    if (ancilla_type[0] == 5) ancilla_type[0] = 0;
                }
                action = 1;
            }
        attempt_action:
            // C: kAbilityBitmasks check - prevents dash without boots, etc.
            bool dashes = GameHost.Items.DashWithoutBoots && (player_near_pit_state == 0 || tiledetect_pit_tile == 0);   // port
            if ((kAbilityBitmasks[action] & (link_ability_flags | (dashes ? 4 : 0))) == 0)
            {
                bitfield_for_a_button = 0;
                return;
            }
            tile_action_index = action;
            Link_APress_PerformBasic((byte)(action * 2));
        }
        unused_2 = tile_action_index;
        switch (tile_action_index)
        {
            case 1: Link_APress_LiftCarryThrow(); break;
            case 3: Link_APress_PullObject(); break;
            case 6: Link_APress_StatueDrag(); break;
        }
    }
    public static void LinkItem_Rod()
    {
        // Extra trailing 0: the C reads index 3 (one past the end) when player_handler_timer reaches 3; overwritten right after.
        ReadOnlySpan<byte> kRodAnimDelays = [3, 3, 5, 0];
        if ((button_mask_b_y & 0x40) == 0) { if (is_standing_in_doorway != 0 || !CheckYButtonPress()) return; if (!LinkCheckMagicCost(0)) goto @out; link_debug_value_2 = 1; if (eq_selected_rod == 1) Ancilla.AncillaAdd_FireRodShot(2, 1); else Ancilla.AncillaAdd_IceRodShot(11, 1); link_delay_timer_spin_attack = kRodAnimDelays[0]; link_animation_steps = 0; player_handler_timer = 0; link_item_in_hand = 1; }
        HaltLinkWhenUsingItems(); link_direction &= 0xF0;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        player_handler_timer++;
        link_delay_timer_spin_attack = kRodAnimDelays[player_handler_timer];
        if (player_handler_timer != 3) return;
        link_debug_value_2 = 0; link_speed_setting = 0; player_handler_timer = 0; link_delay_timer_spin_attack = 0; link_item_in_hand &= 0xFE;
        @out:
        button_mask_b_y &= 0xBF;
    }

    public static void LinkItem_Hammer()
    {
        // Extra trailing 0: the C reads index 3 (one past the end) when player_handler_timer reaches 3; overwritten right after.
        ReadOnlySpan<byte> kHammerAnimDelays = [3, 3, 16, 0];
        if ((link_item_in_hand & 0x10) != 0) return;
        if ((button_mask_b_y & 0x40) == 0)
        {
            if (is_standing_in_doorway != 0 || (filtered_joypad_H & kJoypadH_Y) == 0) return;
            button_mask_b_y |= 0x40; link_delay_timer_spin_attack = kHammerAnimDelays[0]; link_cant_change_direction |= 1;
            link_animation_steps = 0; player_handler_timer = 0; link_item_in_hand = 2;
        }
        HaltLinkWhenUsingItems(); link_direction &= 0xF0;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        player_handler_timer++;
        link_delay_timer_spin_attack = kHammerAnimDelays[player_handler_timer];
        if (player_handler_timer == 1)
        {
            TileDetect.TileDetect_MainHandler(3);
            Ancilla.Ancilla_AddHitStars(22, 0);
            if (sound_effect_1 == 0)
            {
                Misc.Ancilla_Sfx2_Near(16);
                SpawnHammerWaterSplash();
            }
        }
        else if (player_handler_timer == 3) { player_handler_timer = 0; link_delay_timer_spin_attack = 0; button_mask_b_y &= 0xBF; link_cant_change_direction &= 0xFE; link_item_in_hand &= 0xFD; }
    }

    public static void LinkItem_Bow()
    {
        // Extra trailing 0: the C reads kBowDelays[3] (one past the end) when player_handler_timer reaches 3;
        // the value is overwritten below (link_delay_timer_spin_attack = 0).
        ReadOnlySpan<byte> kBowDelays = [3, 3, 8, 0];
        if ((button_mask_b_y & 0x40) == 0) { if (is_standing_in_doorway != 0 || !CheckYButtonPress()) return; link_cant_change_direction |= 1; link_delay_timer_spin_attack = kBowDelays[0]; link_animation_steps = 0; player_handler_timer = 0; link_item_in_hand = 16; }
        HaltLinkWhenUsingItems(); link_direction &= 0xF0;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        player_handler_timer++;
        link_delay_timer_spin_attack = kBowDelays[player_handler_timer];
        if (player_handler_timer != 3) return;
        int obj = Ancilla.AncillaAdd_Arrow(9, link_direction_facing, 2, link_x_coord, link_y_coord);
        if (obj >= 0)
        {
            if (archery_game_arrows_left != 0)
            {
                archery_game_arrows_left--;
                link_num_arrows += 2;
            }
            if (((GameHost.Items.Endless & 1) != 0 || LinkByCode.IsFree) && archery_game_out_of_arrows == 0) { }   // port: Game.ItemFunctions, LinkByCode
            else if (GameHost.Items.ArrowRupees != 0 && archery_game_arrows_left == 0 && archery_game_out_of_arrows == 0)
            {
                // port: Game.ItemFunctions, the rupee bow: paid in rupees, once the quiver is had
                int cost = link_item_bow >= 3 ? GameHost.Items.SilverArrowRupees : GameHost.Items.ArrowRupees;
                if (GameHost.Items.RupeeQuiver && link_rupees_goal >= cost)
                    link_rupees_goal -= (ushort)cost;
                else
                {
                    ancilla_type[obj] = 0;
                    Misc.Ancilla_Sfx2_Near(60);
                }
            }
            else if (archery_game_out_of_arrows == 0 && link_num_arrows != 0)
            {
                if (--link_num_arrows == 0)
                    Hud.Hud_RefreshIcon();
            }
            else
            {
                ancilla_type[obj] = 0;
                Misc.Ancilla_Sfx2_Near(60);
            }
        }
        player_handler_timer = 0; link_delay_timer_spin_attack = 0; button_mask_b_y &= 0xBF; link_cant_change_direction &= 0xFE; link_item_in_hand &= 0xEF;
        if (button_b_frames >= 9) button_b_frames = 9;
    }

    public static void LinkItem_Boomerang()
    {
        if ((button_mask_b_y & 0x40) == 0)
        {
            if (is_standing_in_doorway != 0 || !CheckYButtonPress() || flag_for_boomerang_in_place != 0) return;
            link_animation_steps = 0; link_item_in_hand = 0x80; player_handler_timer = 0; link_delay_timer_spin_attack = 7;
            int s0 = Ancilla.AncillaAdd_Boomerang(5, 0);
            if (button_b_frames >= 9) { Link_ResetBoomerangYStuff(); return; }
            if (s0 == 0)
                link_direction_last = (byte)(joypad1H_last & kJoypadH_AnyDir);
            else
                link_cant_change_direction |= 1;
        }
        else link_cant_change_direction |= 1;
        if (link_item_in_hand != 0)
        {
            HaltLinkWhenUsingItems(); link_direction &= 0xF0;
            if (!sign8(--link_delay_timer_spin_attack)) return;
            link_delay_timer_spin_attack = 5;
            if (++player_handler_timer != 2) return;
        }
        Link_ResetBoomerangYStuff();
    }

    // C: player.c:2440
    public static void LinkItem_Bombs()
    {
        if (is_standing_in_doorway != 0 || follower_indicator == 13 || !CheckYButtonPress()) return;
        button_mask_b_y &= 0xBF;
        byte bombs = link_item_bombs;
        if (LinkByCode.IsFree) link_item_bombs = 9;   // port: one lent by a mod
        Ancilla.AncillaAdd_Bomb(7, (Features.enhanced_features0 & Features.kFeatures0_MoreActiveBombs) != 0 ? (byte)3 : (byte)1);
        if (LinkByCode.IsFree) link_item_bombs = bombs;
        link_item_in_hand = 0;
    }

    public static void LinkItem_Bottle()
    {
        if (!CheckYButtonPress()) return;
        button_mask_b_y &= 0xBF;
        int btidx = link_item_bottle_index - 1;
        byte b = Ram.Get_link_bottle_info(btidx);
        if (b == 0)
            return;
        if (b < 3)
        {
            goto fail;
        }
        else if (b == 3)
        {  // red potion
            if (link_health_capacity == link_health_current)
                goto fail;
            Ram.Set_link_bottle_info(btidx, 2);
            link_item_in_hand = 0;
            submodule_index = 4;
            saved_module_for_menu = main_module_index;
            main_module_index = 14;
            animate_heart_refill_countdown = 7;
            Hud.Hud_Rebuild();
        }
        else if (b == 4)
        { // green potion
            if (link_magic_power == 128)
                goto fail;
            Ram.Set_link_bottle_info(btidx, 2);
            link_item_in_hand = 0;
            submodule_index = 8;
            saved_module_for_menu = main_module_index;
            main_module_index = 14;
            animate_heart_refill_countdown = 7;
            Hud.Hud_Rebuild();
        }
        else if (b == 5)
        { // blue potion
            if (link_health_capacity == link_health_current && link_magic_power == 128)
                goto fail;
            Ram.Set_link_bottle_info(btidx, 2);
            link_item_in_hand = 0;
            submodule_index = 9;
            saved_module_for_menu = main_module_index;
            main_module_index = 14;
            animate_heart_refill_countdown = 7;
            Hud.Hud_Rebuild();
        }
        else if (b == 6)
        { // fairy
            link_item_in_hand = 0;
            if (Sprite.ReleaseFairy() < 0)
                goto fail;
            Ram.Set_link_bottle_info(btidx, 2);
            Hud.Hud_Rebuild();
        }
        else if (b == 9)
        {  // port: something a mod put in it
            link_item_in_hand = 0;
            if (!GameHost.Items.UseHeldBottle(btidx))
                goto fail;
        }
        else if (b == 7 || b == 8)
        {  // bad/good bee
            if (SpriteMain.ReleaseBeeFromBottle(btidx) == 0)
                goto fail;
            Ram.Set_link_bottle_info(btidx, 2);
            Hud.Hud_Rebuild();
        }
        return;
    fail:
        Misc.Ancilla_Sfx2_Near(60);
    }

    // port: AncillaAdd_MagicPowder's place from Link (kMagicPower_X / Y), for a mod's big room
    private static readonly sbyte[] kLampTorchX = { -2, -2, -12, 12 }, kLampTorchY = { 0, 20, 16, 16 };

    // C: player.c:2503
    public static void LinkItem_Lamp()
    {
        if (is_standing_in_doorway != 0 || !CheckYButtonPress()) return;
        if ((link_item_torch != 0 || LinkByCode.IsFree) && LinkCheckMagicCost(6))
        {
            Ancilla.AncillaAdd_MagicPowder(0x1a, 0);
            // port: a mod's big room: the torch's own part becomes the current room (the powder's place)
            if (DungBigRoom.FocusOnAttr(link_x_coord + kLampTorchX[link_direction_facing >> 1 & 3], link_y_coord + kLampTorchY[link_direction_facing >> 1 & 3],
                                        byte_7E0333, link_is_on_lower_level != 0 ? 0x1000 : 0))
            {
                ObjectSlots.AimAtTorch(link_x_coord + kLampTorchX[link_direction_facing >> 1 & 3], link_y_coord + kLampTorchY[link_direction_facing >> 1 & 3],
                                       byte_7E0333, link_is_on_lower_level != 0 ? 0x1000 : 0);
                Misc.Dungeon_LightTorch();
            }
            else
                byte_7E0333 = 0;
            Ancilla.AncillaAdd_LampFlame(0x2f, 2);
        }
        link_item_in_hand = 0; button_mask_b_y = 0; button_b_frames = 0; link_cant_change_direction = 0;
        if (button_b_frames == 9)
            link_speed_setting = 0;
    }

    public static void LinkItem_Powder()
    {
        ReadOnlySpan<byte> kMushroomTimer = [2, 1, 1, 3, 2, 2, 2, 2, 6, 0];
        if ((button_mask_b_y & 0x40) == 0)
        {
            if (is_standing_in_doorway != 0 || !CheckYButtonPress())
                return;
            if (link_item_mushroom != 2 && !LinkByCode.IsFree || GearStory.Mushroom == 1 && SpriteMain.IsWitchNear())   // port: a file that began again, the mushroom for her before his powder
            {
                Misc.Ancilla_Sfx2_Near(60);
                goto @out;
            }
            if (!LinkCheckMagicCost(2))
                goto @out;
            link_delay_timer_spin_attack = kMushroomTimer[0]; player_handler_timer = 0; link_animation_steps = 0; link_direction &= 0xF0; link_item_in_hand = 0x40;
        }
        link_x_vel = link_y_vel = 0;
        link_direction = 0;
        link_subpixel_x = link_subpixel_y = 0;
        link_moving_against_diag_tile = 0;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        player_handler_timer++;
        link_delay_timer_spin_attack = kMushroomTimer[player_handler_timer];
        if (player_handler_timer == 4)
            Ancilla.AncillaAdd_MagicPowder(26, 0);
        if (player_handler_timer != 9) return;
        if (submodule_index == 0)
            TileDetect.TileDetect_MainHandler(1);
        @out:
        link_item_in_hand = 0; player_handler_timer = 0; button_mask_b_y &= 0xBF;
    }

    /// <summary>CodeDifference.ShovelHasItsPlace (0D:EAF9): the bottle in use when it is on Y, else what the flute's place
    /// holds, or the 16th (7E:F34F: 1 the shovel, more a flute).</summary>
    private static void LinkItem_BottleShovelOrFlute(byte slot)
    {
        if (slot >= Hud.kHudItem_Bottle1 || slot == hud_cur_item && Hud.BottleOnY)
            LinkItem_Bottle();
        else if ((slot == Hud.kHudItem_Flute ? link_item_flute : Ram.g_ram[0xF34F]) is var held && held == 1 && slot != Hud.kHudItem_Flute)
            LinkItem_Shovel();
        else if (held != 0)
            LinkItem_Flute();
    }

    public static void LinkItem_ShovelAndFlute()
    {
        if (link_item_flute == 1 || GearStory.DigsForFlute) LinkItem_Shovel();
        else if (link_item_flute != 0) LinkItem_Flute();
    }

    public static void LinkItem_Shovel()
    {
        ReadOnlySpan<byte> kShovelAnimDelay = [7, 18, 16, 7, 18, 16];
        ReadOnlySpan<byte> kShovelAnimDelay2 = [0, 1, 2, 0, 1, 2];
        if ((button_mask_b_y & 0x40) == 0) { if (is_standing_in_doorway != 0 || !CheckYButtonPress()) return; link_delay_timer_spin_attack = kShovelAnimDelay[0]; link_var30d = 0; player_handler_timer = 0; link_position_mode = 1; link_cant_change_direction |= 1; link_animation_steps = 0; }
        HaltLinkWhenUsingItems(); link_direction &= 0xF0;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        link_var30d++; link_delay_timer_spin_attack = kShovelAnimDelay[link_var30d]; player_handler_timer = kShovelAnimDelay2[link_var30d];
        if (player_handler_timer == 1)
        {
            TileDetect.TileDetect_MainHandler(2);
            if ((byte)word_7E04B2 != 0)
            {
                Misc.Ancilla_Sfx3_Near(27);
                AncillaAdd_DugUpFlute(54, 0);
            }
            if (((tiledetect_thick_grass | tiledetect_destruction_aftermath) & 1) == 0)
            {
                Ancilla.Ancilla_AddHitStars(22, 0); // hit stars
                Misc.Ancilla_Sfx2_Near(5);
            }
            else
            {
                AncillaAdd_ShovelDirt(23, 0); // shovel dirt
                GameHost.Events.OnGroundDug(link_x_coord + 8, link_y_coord + 20);   // port: mods
                if (is_archer_or_shovel_game != 0 || ParallelWorlds.Of123)   // (07:A3B2)
                    DiggingGameGuy_AttemptPrizeSpawn();
                Misc.Ancilla_Sfx2_Near(18);
            }
        }
        if (link_var30d == 3) { link_var30d = 0; player_handler_timer = 0; button_mask_b_y &= 0x80; link_position_mode = 0; link_cant_change_direction &= 0xFE; }
    }

    public static void LinkItem_Flute()
    {
        if ((button_mask_b_y & 0x40) != 0) { if (--flute_countdown != 0) return; button_mask_b_y &= 0xBF; }
        if (!CheckYButtonPress()) return;
        flute_countdown = 128;
        if (GameHost.World.Inverted && link_item_flute != 3 && overworld_screen_index == 0x18 && link_y_coord >= 0x760 && link_y_coord < 0x7e0
            && link_x_coord >= 0x1cf && link_x_coord < 0x230)
        {
            submodule_index = 45;   // port: z3randomizer's FreeDuckCheck (no song)
            Ancilla.AncillaAdd_ExplodingWeatherVane(55, 0);
        }
        else
            Misc.Ancilla_Sfx2_Near(19);
        if (player_is_indoors != 0 || !GameHost.InHomeWorld(overworld_screen_index) || main_module_index == 11)   // port: inverted, the dark world
            return;
        if (link_item_flute != 2 && GameHost.InModWorld is { } mw && mw.PlayFlute())   // port: a mod's world's own places to fly to
            return;
        int i = 4;
        do
        {
            if (ancilla_type[i] == 0x27)
                return;
        } while (--i >= 0);
        if (link_item_flute == 2)
        {
            if (ParallelWorlds.On ? ParallelWorlds.AtWeatherVane()
                : overworld_screen_index == 0x18 && link_y_coord >= 0x760 && link_y_coord < 0x7e0 && link_x_coord >= 0x1cf && link_x_coord < 0x230)
            {
                submodule_index = 45;
                Ancilla.AncillaAdd_ExplodingWeatherVane(55, 0);
            }
        }
        else
        {
            Ancilla.AncillaAdd_Duck_take_off(39, 4);
            link_need_for_pullforrupees_sprite = 0;
        }
    }

    public static void LinkItem_Book()
    {
        if ((button_mask_b_y & 0x40) != 0 || is_standing_in_doorway != 0 || !CheckYButtonPress()) return;
        button_mask_b_y &= 0xBF;
        if (byte_7E02ED != 0) Link_PerformDesertPrayer();
        else if (ParallelWorlds.BookIsMirror()) LookIntoMirror();   // (07:FAC9)
        else Misc.Ancilla_Sfx2_Near(60);
    }

    public static void LinkItem_Ether()
    {
        if (!CheckYButtonPress()) return;
        button_mask_b_y &= 0xBF;
        if (is_standing_in_doorway != 0 || flag_block_link_menu != 0 || (dung_savegame_state_bits & 0x8000) != 0 ||
            (((byte)(link_sword_type + 1) & ~1) == 0 && !GameHost.Items.MedallionsWithoutSword && !LinkByCode.IsFree) ||   // port: a mod's game without a sword
            follower_dropped != 0 && follower_indicator == 13)
        {
            Misc.Ancilla_Sfx2_Near(60);
            return;
        }
        if ((ancilla_type[0] | ancilla_type[1] | ancilla_type[2]) != 0) return;
        if (!LinkCheckMagicCost(1)) return;
        link_player_handler_state = kPlayerState_Ether; link_cant_change_direction |= 1;
        link_delay_timer_spin_attack = kEtherAnimDelays[0]; state_for_spin_attack = 0; step_counter_for_spin_attack = 0; byte_7E0324 = 0;
        Misc.Ancilla_Sfx3_Near(35);
    }

    public static void LinkItem_Bombos()
    {
        if (!CheckYButtonPress()) return;
        button_mask_b_y &= 0xBF;
        if (is_standing_in_doorway != 0 || flag_block_link_menu != 0 || (dung_savegame_state_bits & 0x8000) != 0 ||
            (((byte)(link_sword_type + 1) & ~1) == 0 && !GameHost.Items.MedallionsWithoutSword && !LinkByCode.IsFree) ||   // port: a mod's game without a sword
            follower_dropped != 0 && follower_indicator == 13)
        {
            Misc.Ancilla_Sfx2_Near(60);
            return;
        }
        if ((ancilla_type[0] | ancilla_type[1] | ancilla_type[2]) != 0) return;
        if (!LinkCheckMagicCost(1)) return;
        link_player_handler_state = kPlayerState_Bombos; link_cant_change_direction |= 1;
        link_delay_timer_spin_attack = kBombosAnimDelays[0]; state_for_spin_attack = kBombosAnimStates[0]; step_counter_for_spin_attack = 0; byte_7E0324 = 0;
        Misc.Ancilla_Sfx3_Near(35);
    }

    public static void LinkItem_Quake()
    {
        if (!CheckYButtonPress()) return;
        button_mask_b_y &= 0xBF;
        if (is_standing_in_doorway != 0 || flag_block_link_menu != 0 || (dung_savegame_state_bits & 0x8000) != 0 ||
            (((byte)(link_sword_type + 1) & ~1) == 0 && !GameHost.Items.MedallionsWithoutSword && !LinkByCode.IsFree) ||   // port: a mod's game without a sword
            follower_dropped != 0 && follower_indicator == 13)
        {
            Misc.Ancilla_Sfx2_Near(60);
            return;
        }
        if ((ancilla_type[0] | ancilla_type[1] | ancilla_type[2]) != 0) return;
        if (!LinkCheckMagicCost(1)) return;
        link_player_handler_state = kPlayerState_Quake; link_cant_change_direction |= 1;
        link_delay_timer_spin_attack = kQuakeAnimDelays[0]; state_for_spin_attack = kQuakeAnimStates[0]; step_counter_for_spin_attack = 0; byte_7E0324 = 0;
        link_actual_vel_z_mirror = 40; link_actual_vel_z_copy_mirror = 40;
        Ram.g_ram[0x364] = 0; // BYTE(link_z_coord_mirror) = 0
        Misc.Ancilla_Sfx3_Near(35);
    }

    public static void LinkItem_Mirror()
    {
        if ((button_mask_b_y & 0x40) == 0)
        {
            if (!CheckYButtonPress())
                return;
            if (follower_indicator == 10)
            {
                dialogue_message_index = 289;
                Misc.Main_ShowTextMessage();
                return;
            }
        }
        LookIntoMirror();
    }

    // the rest of LinkItem_Mirror (07:A93C in Parallel Worlds, whose book comes here too)
    private static void LookIntoMirror()
    {
        button_mask_b_y &= 0xBF;
        if (is_standing_in_doorway == 0 && player_is_indoors == 0 && GameHost.InModWorld is { } mw && mw.UseMirror())   // port: a mod's world's other side
            return;
        if (is_standing_in_doorway != 0 ||
            ParallelWorlds.On && cheatWalkThroughWalls == 0 && !Features.MirrorToDarkWorld &&
            player_is_indoors == 0 && !ParallelWorlds.MirrorWorks() ||
            !ParallelWorlds.On && cheatWalkThroughWalls == 0 && !Features.MirrorToDarkWorld &&
            player_is_indoors == 0 && GameHost.InHomeWorld(overworld_screen_index))   // port: inverted, the dark world
        {
            Misc.Ancilla_Sfx2_Near(60);
            return;
        }
        DoSwordInteractionWithTiles_Mirror();
    }

    public static void LinkItem_Hookshot()
    {
        if ((button_mask_b_y & 0x40) != 0 || is_standing_in_doorway != 0 || (bitmask_of_dragstate & 2) != 0 || !CheckYButtonPress()) return;
        ResetAllAcceleration(); player_handler_timer = 0; link_cant_change_direction |= 1;
        link_delay_timer_spin_attack = 7; link_animation_steps = 0; link_direction &= 0xF0;
        link_position_mode = 4; link_player_handler_state = kPlayerState_Hookshot; link_disable_sprite_damage = 1;
        AncillaAdd_Hookshot(31, 3);
    }

    public static void LinkItem_Cape()
    {
        if (link_cape_mode == 0)
        {
            if (!sign8(--link_bunny_transform_timer)) { link_direction &= 0xF0; HaltLinkWhenUsingItems(); return; }
            link_bunny_transform_timer = 0;
            if (is_standing_in_doorway != 0 || !CheckYButtonPress()) return;
            button_mask_b_y &= 0xBF;
            if (link_magic_power == 0)
            {
                Misc.Ancilla_Sfx2_Near(60);
                dialogue_message_index = 123;
                Misc.Main_ShowTextMessage();
                return;
            }
            player_handler_timer = 0; link_cape_mode = 1;
            cape_decrement_counter = (GameHost.Items.CapeDepletion ?? kCapeDepletionTimers)[link_magic_consumption]; link_bunny_transform_timer = 20;
            Ancilla.AncillaAdd_CapePoof(35, 4);
            Misc.Ancilla_Sfx2_Near(20);
        }
        else
        {
            link_disable_sprite_damage = 1; HaltLinkWhenUsingItems(); link_direction &= 0xF0;
            if (--cape_decrement_counter == 0) { cape_decrement_counter = (GameHost.Items.CapeDepletion ?? kCapeDepletionTimers)[link_magic_consumption]; if (ExtStats.On ? !ExtStats.DrainMagic(1) || link_magic_power == 0 : link_magic_power == 0 && (enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 || --link_magic_power == 0) { Link_ForceUnequipCape(); return; } }   // port: Link's counters past the game's limits (mods)
            if (sign8(--link_bunny_transform_timer)) { link_bunny_transform_timer = 0; if ((filtered_joypad_H & kJoypadH_Y) != 0) Link_ForceUnequipCape(); }
        }
    }

    public static void LinkItem_CaneOfSomaria()
    {
        // Extra trailing 0: the C reads index 3 (one past the end) when player_handler_timer reaches 3; overwritten right after.
        ReadOnlySpan<byte> kRodAnimDelays = [3, 3, 5, 0];
        if ((button_mask_b_y & 0x40) == 0)
        {
            if (player_on_somaria_platform != 0 || is_standing_in_doorway != 0 || !CheckYButtonPress()) return;
            int i = 4;
            bool did_charge_magic = false;
            while (ancilla_type[i] != 0x2c)
            {
                if (--i < 0)
                {
                    if (!LinkCheckMagicCost(4))
                    {
                        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
                            goto @out;
                        return;
                    }
                    did_charge_magic = true;
                    break;
                }
            }
            link_debug_value_2 = 1;
            if (Ancilla.AncillaAdd_SomariaBlock(0x2c, 1) < 0)
            {
                if (did_charge_magic || (enhanced_features0 & Features.kFeatures0_MiscBugFixes) == 0)
                    Refund_Magic(4);
            }
            link_delay_timer_spin_attack = kRodAnimDelays[0]; link_animation_steps = 0;
            player_handler_timer = 0; link_item_in_hand = 0; link_position_mode |= 8;
        }
        HaltLinkWhenUsingItems(); link_direction &= 0xF0;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        player_handler_timer++; link_delay_timer_spin_attack = kRodAnimDelays[player_handler_timer];
        if (player_handler_timer != 3) return;
        link_speed_setting = 0; player_handler_timer = 0; link_delay_timer_spin_attack = 0; link_debug_value_2 = 0; link_position_mode &= 0xF7;
        @out:
        button_mask_b_y &= 0xBF;
    }

    public static void LinkItem_CaneOfByrna()
    {
        ReadOnlySpan<byte> kByrnaDelays = [19, 7, 13, 32];
        if (SearchForByrnaSpark()) return;
        if ((button_mask_b_y & 0x40) == 0)
        {
            if (is_standing_in_doorway != 0 || !CheckYButtonPress()) return;
            if (!LinkCheckMagicCost(8)) goto @out;
            AncillaAdd_CaneOfByrnaInitSpark(48, 0); link_spin_attack_step_counter = 0;
            link_delay_timer_spin_attack = kByrnaDelays[0]; link_var30d = 0; player_handler_timer = 0;
            link_position_mode = 8; link_cant_change_direction |= 1; link_animation_steps = 0;
        }
        HaltLinkWhenUsingItems(); link_direction &= 0xF0;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        player_handler_timer++; link_delay_timer_spin_attack = kByrnaDelays[player_handler_timer];
        if (player_handler_timer == 1)
        {
            Misc.Ancilla_Sfx3_Near(42);
        }
        else if (player_handler_timer == 3)
        {
            goto @out;
        }
        return;
    @out:
        link_var30d = 0; player_handler_timer = 0; button_mask_b_y &= 0x80; link_position_mode = 0; link_cant_change_direction &= 0xFE;
    }

    public static void LinkItem_Net()
    {
        // Extra trailing 0: the C reads kBugNetTimers[40] (one past the end) when facing right and link_var30d == 10;
        // the value is overwritten right after (player_handler_timer = 0).
        ReadOnlySpan<byte> kBugNetTimers = [11, 6, 7, 8, 1, 2, 3, 4, 5, 6, 1, 2, 3, 4, 5, 6, 7, 8, 1, 2, 9, 4, 5, 6, 7, 8, 1, 2, 3, 4, 10, 8, 1, 2, 3, 4, 5, 6, 7, 8, 0];
        if ((button_mask_b_y & 0x40) == 0)
        {
            if (is_standing_in_doorway != 0 || !CheckYButtonPress()) return;
            player_handler_timer = kBugNetTimers[(link_direction_facing >> 1) * 10]; link_delay_timer_spin_attack = VersionTables.Byte("kBugNet_FirstDelay", 3);
            link_var30d = 0; link_position_mode = 16; link_cant_change_direction |= 1; link_animation_steps = 0;
            Misc.Ancilla_Sfx2_Near(50);
        }
        HaltLinkWhenUsingItems(); link_direction &= 0xF0;
        if (!sign8(--link_delay_timer_spin_attack)) return;
        link_var30d++; link_delay_timer_spin_attack = VersionTables.Byte("kBugNet_NextDelay", 3); player_handler_timer = kBugNetTimers[(link_direction_facing >> 1) * 10 + link_var30d];
        if (link_var30d == 10) { link_var30d = 0; player_handler_timer = 0; button_mask_b_y &= 0x80; link_position_mode = 0; link_cant_change_direction &= 0xFE; player_oam_x_offset = 0x80; player_oam_y_offset = 0x80; }
    }
    public static bool CheckYButtonPress() { if ((button_mask_b_y & 0x40) != 0 || link_incapacitated_timer != 0 || (filtered_joypad_H & kJoypadH_Y) == 0) return false; button_mask_b_y |= 0x40; return true; }
    public static bool LinkCheckMagicCost(byte x)
    {
        if (LinkByCode.IsFree) return true;   // port: an item lent by a mod
        byte cost = (byte)GameHost.Items.MagicCost(x, link_magic_consumption, kLinkItem_MagicCosts[x * 3 + link_magic_consumption]);   // port: the game data's own costs
        byte a = link_magic_power;
        if (ExtStats.On)   // port: Link's counters past the game's limits (mods)
        {
            if (ExtStats.TakeMagic(cost))
                return true;
        }
        else if (a != 0 && (a = (byte)(a - cost)) < 0x80)
        {
            link_magic_power = a;
            return true;
        }
        if (x != 3)
        {
            Misc.Ancilla_Sfx2_Near(60);
            dialogue_message_index = 123;
            Misc.Main_ShowTextMessage();
        }
        return false;
    }
    public static void Refund_Magic(byte x)
    {
        if (LinkByCode.IsFree) return;   // port: it cost nothing
        byte cost = (byte)GameHost.Items.MagicCost(x, link_magic_consumption, kLinkItem_MagicCosts[x * 3 + link_magic_consumption]);   // port: the game data's own costs
        if (ExtStats.On) { ExtStats.AddMagic(cost); return; }   // port: Link's counters past the game's limits (mods)
        int new_magic = link_magic_power + cost;
        if ((enhanced_features0 & (uint)Features0.MiscBugFixes) != 0 && new_magic >= 128) new_magic = 128;
        link_magic_power = (byte)new_magic;
    }
    public static bool SearchForByrnaSpark() { if ((link_position_mode & 8) != 0) return false; for (int i = 4; i >= 0; i--) if (ancilla_type[i] == 0x31) return true; return false; }

    // Additional lookup tables
    private static readonly byte[] kFireBeamSounds = { 1, 2, 3, 4, 0, 9, 18, 27 };
    private static readonly sbyte[] kAvoidJudder1 = { 0, 1, 2, 3, 4, 5, 6, 7, 7, 6, 5, 4, 3, 2, 1, 0, 7, 6, 5, 4, 3, 2, 1, 0, 0, 1, 2, 3, 4, 5, 6, 7 };
    private static readonly byte[] kGrabWallDirs = { 4, 8, 1, 2 };
    // Extra trailing 0: LinkState_TreePull reads index 7 (one past the end in the C); both values are overwritten right after.
    private static readonly byte[] kGrabWall_AnimSteps = { 0, 1, 2, 3, 1, 2, 3, 0 };
    private static readonly byte[] kGrabWall_AnimTimer = { 0, 5, 5, 12, 5, 5, 12, 0 };
    private static readonly byte[] kBombosAnimDelays_C = { 5, 5, 5, 5, 5, 5, 5, 5, 3, 3, 3, 3, 3, 7, 1, 1, 1, 1, 1, 13 };
    private static byte[] kBombosAnimDelays => VersionTables.Bytes("kBombosAnimDelays", kBombosAnimDelays_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kBombosAnimStates = { 0, 1, 2, 3, 0, 1, 2, 3, 8, 9, 10, 11, 12, 10, 8, 13, 14, 15, 16, 17 };
    private static readonly byte[] kEtherAnimDelays_C = { 5, 5, 5, 5, 5, 5, 5, 5, 7, 7, 3, 3 };
    private static byte[] kEtherAnimDelays => VersionTables.Bytes("kEtherAnimDelays", kEtherAnimDelays_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kEtherAnimDelaysNoFlash = { 5, 5, 5, 5, 5, 5, 5, 5, 7, 7, 24, 24 };
    private static readonly byte[] kEtherAnimStates = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7 };
    private static readonly byte[] kQuakeAnimDelays_C = { 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 19 };
    private static byte[] kQuakeAnimDelays => VersionTables.Bytes("kQuakeAnimDelays", kQuakeAnimDelays_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kQuakeAnimStates = { 0, 1, 2, 3, 0, 1, 2, 3, 18, 19, 20, 22 };
    private static readonly sbyte[] kTagalongArr1 = { -1, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly sbyte[] kTagalongArr2 = { -1, 0, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] kSpeedMod_C = { 24, 16, 10, 24, 16, 8, 8, 4, 12, 16, 9, 25, 20, 13, 16, 8, 64, 42, 16, 8, 4, 2, 48, 24, 32, 21, 0 };
    /// <summary>The version's own speeds (kSpeedMod: 1/16 pixel a frame by Link's speed setting, +1 diagonal).</summary>
    public static byte[] GameSpeeds => VersionTables.BytesPrefix("kSpeedMod", kSpeedMod_C);   // (a version's own: tools/RomData/code_operands.txt)
    // port: the game data's own speeds (the editor's database; -1 the version's), null: the version's
    public static int[] OwnSpeeds;
    /// <summary>Port (modding): his swimming's speed in thousandths of the game's (0: the game's).</summary>
    public static int OwnSwimSpeed;
    private static byte[] s_speedsBase, s_speedsMade;
    private static int[] s_speedsOwn;
    private static byte[] kSpeedMod
    {
        get
        {
            var b = GameSpeeds;
            if (OwnSpeeds == null) return b;
            if (b != s_speedsBase || OwnSpeeds != s_speedsOwn)
            {
                s_speedsMade = (byte[])b.Clone();
                for (int i = 0; i < s_speedsMade.Length && i < OwnSpeeds.Length; i++) if (OwnSpeeds[i] >= 0) s_speedsMade[i] = (byte)OwnSpeeds[i];
                s_speedsBase = b; s_speedsOwn = OwnSpeeds;
            }
            return s_speedsMade;
        }
    }

    private static bool sign16(int v) => (v & 0x8000) != 0;
    private static byte BitSum4(byte t) => (byte)((t & 1) + ((t >> 1) & 1) + ((t >> 2) & 1) + ((t >> 3) & 1));

    // Movement/collision
    public static void Link_HandleDiagonalCollision()
    {
        if (Player.CheckIfRoomNeedsDoubleLayerCheck())
        {
            Player_LimitDirections_Inner();
            Player.CreateVelocityFromMovingBackground();
        }
        link_direction &= 0xf;
        Player_LimitDirections_Inner();
    }

    public static void Player_LimitDirections_Inner()
    {
        link_direction_mask_a = 0xf;
        link_direction_mask_b = 0xf;
        link_num_orthogonal_directions = 0;
        ReadOnlySpan<byte> kMasks = [7, 0xB, 0xD, 0xE];
        if ((link_direction & 0xC) != 0)
        {
            link_num_orthogonal_directions++;
            link_last_direction_moved_towards = (byte)((link_direction & 8) != 0 ? 0 : 1);
            TileDetect.TileDetect_Movement_VerticalSlopes(link_last_direction_moved_towards);
            if ((R14 & 0x30) != 0 && (tiledetect_var1 & 2) == 0 && (((R14 & 0x30) >> 4) & link_direction) == 0 && (link_direction & 3) != 0)
            {
                link_direction_mask_a = kMasks[(link_direction & 2) != 0 ? 2 : 3];
            }
            else
            {
                bool set_thingy = false;
                if (dung_hdr_collision == 0 && link_auxiliary_state != 0 && (R12 & 3) != 0) set_thingy = true;
                if (!set_thingy && (R14 & 3) != 0)
                {
                    link_moving_against_diag_tile = 0;
                    if (link_flag_moving != 0 && (bitfield_spike_cactus_tiles & 3) == 0 && (link_direction & 3) != 0)
                    { swimcoll_var1[0] = 0; swimcoll_var5[0] = 0; swimcoll_var7[0] = 0; swimcoll_var9[0] = 0; }
                    set_thingy = true;
                }
                if (set_thingy) { fallhole_var1 = 1; link_direction_mask_a = kMasks[link_last_direction_moved_towards]; }
            }
            if ((link_direction & 3) != 0)
            {
                link_num_orthogonal_directions++;
                link_last_direction_moved_towards = (byte)((link_direction & 2) != 0 ? 2 : 3);
                TileDetect.TileDetect_Movement_HorizontalSlopes(link_last_direction_moved_towards);
                if ((R14 & 0x30) != 0 && (tiledetect_var1 & 2) != 0 && (((R14 & 0x30) >> 2) & link_direction) == 0 && (link_direction & 0xC) != 0)
                {
                    link_direction_mask_b = kMasks[(link_direction & 8) != 0 ? 0 : 1];
                }
                else
                {
                    bool set_thingy_b = false;
                    if (dung_hdr_collision == 0 && link_auxiliary_state != 0 && (R12 & 3) != 0) set_thingy_b = true;
                    if (!set_thingy_b && (R14 & 3) != 0)
                    {
                        link_moving_against_diag_tile = 0;
                        if (link_flag_moving != 0 && (bitfield_spike_cactus_tiles & 3) == 0 && (link_direction & 0xC) != 0)
                        { swimcoll_var1[1] = 0; swimcoll_var5[1] = 0; swimcoll_var7[1] = 0; swimcoll_var9[1] = 0; }
                        set_thingy_b = true;
                    }
                    if (set_thingy_b) { fallhole_var1 = 1; link_direction_mask_b = kMasks[link_last_direction_moved_towards]; }
                }
                link_direction &= (byte)(link_direction_mask_a & link_direction_mask_b);
            }
        }
        if ((link_direction & 0xf) != 0 && (link_moving_against_diag_tile & 0xf) != 0)
            link_direction = (byte)(link_moving_against_diag_tile & 0xf);
        if (link_num_orthogonal_directions == 2)
            link_num_orthogonal_directions = (byte)((link_direction_facing & 4) != 0 ? 2 : 1);
        else
            link_num_orthogonal_directions = 0;
    }

    public static void Link_HandleCardinalCollision()
    {
        tiledetect_diag_state = 0;
        tiledetect_diagonal_tile = 0;

        bool diagCheck = (link_moving_against_diag_tile & 0x30) != 0;
        if (!diagCheck)
        {
            Link_HandleDiagonalKickback();
            diagCheck = moving_against_diag_deadlocked == 0;
        }
        if (diagCheck && CheckIfRoomNeedsDoubleLayerCheck())
        {
            bool useVerticalFirst = true; // default to yx path
            if (dung_hdr_collision >= 2 && dung_hdr_collision != 3)
            {
                tile_coll_flag = 2;
                TileDetect.Player_TileDetectNearby();
                byte_7E0316 = (byte)R14;
                if (byte_7E0316 != 0)
                {
                    link_y_vel = (byte)(link_y_vel + (byte)dung_floor_y_vel);
                    link_x_vel = (byte)(link_x_vel + (byte)dung_floor_x_vel);

                    byte a = (byte)R14;
                    if (a == 12 || a == 3)
                        useVerticalFirst = true;
                    else if (a == 10 || a == 5)
                        useVerticalFirst = false;
                    else if ((a & 0xc) == 0 && (a & 3) == 0)
                        useVerticalFirst = true;
                    else if (link_y_vel != 0)
                        useVerticalFirst = false;
                    else if (link_x_vel == 0)
                        useVerticalFirst = true;
                    else
                        useVerticalFirst = sign8((byte)dung_floor_y_vel);
                }
            }

            if (useVerticalFirst)
                RunSlopeCollisionChecks_VerticalFirst();
            else
                RunSlopeCollisionChecks_HorizontalFirst();
            CreateVelocityFromMovingBackground();
        } // endif_1

        if (dung_hdr_collision == 2)
        {
            TileDetect.Player_TileDetectNearby();
            if ((R14 | byte_7E0316) == 0xf)
            {
                if (countdown_for_blink == 0)
                    countdown_for_blink = 58;
                if (link_direction == 0)
                {
                    if ((byte)dung_floor_y_vel != 0)
                        link_y_vel = (byte)(-(sbyte)link_y_vel);
                    if ((byte)dung_floor_x_vel != 0)
                        link_x_vel = (byte)(-(sbyte)link_x_vel);
                }
            }
            tile_coll_flag = 1;
            RunSlopeCollisionChecks_VerticalFirst();
        }
        else if (dung_hdr_collision == 3)
        {
            tile_coll_flag = 1;
            RunSlopeCollisionChecks_HorizontalFirst();
        }
        else if (dung_hdr_collision == 4 || (link_x_vel | link_y_vel) != 0)
        {
            tile_coll_flag = 1;
            RunSlopeCollisionChecks_VerticalFirst();
        }
        else
        {
            byte st = link_player_handler_state;
            if (st != 19 && st != 8 && st != 9 && st != 10 && st != 3)
            {
                TileDetect.Player_TileDetectNearby();
                if ((tiledetect_pit_tile & 0xf) != 0)
                {
                    link_player_handler_state = kPlayerState_FallingIntoHole;
                    if (link_is_running == 0)
                        link_speed_setting = 4;
                }
            }
        }

        TileDetect.TileDetect_MainHandler(0);
        if (link_num_orthogonal_directions != 0)
            link_moving_against_diag_tile = 0;

        if (link_player_handler_state != 11)
        {
            link_y_vel = (byte)(link_y_coord - link_y_coord_safe_return_lo);
            if (link_y_vel != 0) link_direction = (byte)((link_direction & 3) | (sign8(link_y_vel) ? 8 : 4));
        }
        link_x_vel = (byte)(link_x_coord - link_x_coord_safe_return_lo);
        if (link_x_vel != 0) link_direction = (byte)((link_direction & 0xC) | (sign8(link_x_vel) ? 2 : 1));

        if (player_is_indoors == 0 || dung_hdr_collision != 4 || link_player_handler_state != kPlayerState_Swimming)
            return;

        if (dung_floor_y_vel != 0 && (byte)(link_y_vel - (byte)dung_floor_y_vel) == 0)
            link_direction = (byte)(link_direction & (sign8((byte)dung_floor_y_vel) ? unchecked((byte)~8) : unchecked((byte)~4)));

        if (dung_floor_x_vel != 0 && (byte)(link_x_vel - (byte)dung_floor_x_vel) == 0)
            link_direction = (byte)(link_direction & (sign8((byte)dung_floor_x_vel) ? unchecked((byte)~2) : unchecked((byte)~1)));
    }

    public static bool CheckIfRoomNeedsDoubleLayerCheck()
    {
        if (dung_hdr_collision == 0 || dung_hdr_collision == 4)
            return false;
        if (dung_hdr_collision >= 2)
        {
            link_y_coord = (ushort)(link_y_coord + BG1VOFS_copy2 - BG2VOFS_copy2);
            related_to_moving_floor_y = link_y_coord;
            link_x_coord = (ushort)(link_x_coord + BG1HOFS_copy2 - BG2HOFS_copy2);
            related_to_moving_floor_x = link_x_coord;
        }
        link_is_on_lower_level = 1;
        return true;
    }

    public static void CreateVelocityFromMovingBackground()
    {
        if (dung_hdr_collision != 1)
        {
            ushort x = (ushort)(link_x_coord - related_to_moving_floor_x);
            ushort y = (ushort)(link_y_coord - related_to_moving_floor_y);
            link_y_coord = (ushort)(link_y_coord + BG2VOFS_copy2 - BG1VOFS_copy2);
            link_x_coord = (ushort)(link_x_coord + BG2HOFS_copy2 - BG1HOFS_copy2);
            if (link_direction != 0)
            {
                link_x_vel = (byte)(link_x_vel + (byte)x);
                link_y_vel = (byte)(link_y_vel + (byte)y);
            }
        }
        link_is_on_lower_level = 0;
    }

    public static void Link_HandleDiagonalKickback()
    {
        bool diagKickbackDone = false;
        if (link_x_vel != 0 && link_y_vel != 0)
        {
            link_y_coord_copy = link_y_coord;
            link_x_coord_copy = link_x_coord;

            TileDetect.TileDetect_Movement_X((ushort)(sign8(link_x_vel) ? 2 : 3));
            if ((R12 & 5) != 0)
            {
                FlagMovingIntoSlopes_X();
                if ((link_moving_against_diag_tile & 0xf) != 0)
                {
                    sbyte xd = (sbyte)(link_x_coord - link_x_coord_copy);
                    link_x_coord = link_x_coord_copy;
                    link_x_vel = (byte)xd;

                    TileDetect.TileDetect_Movement_Y((ushort)(sign8(link_y_vel) ? 0 : 1));
                    if ((R12 & 5) != 0)
                    {
                        FlagMovingIntoSlopes_Y();
                        if ((link_moving_against_diag_tile & 0xf) != 0)
                        {
                            moving_against_diag_deadlocked = link_moving_against_diag_tile;

                            sbyte yd = (sbyte)(link_y_coord - link_y_coord_copy);
                            link_y_vel = (byte)yd;

                            sbyte[] x0 = { 0, 1, 1, 1, 2, 2, 2, 3, 3, 3 };
                            sbyte[] x1 = { 0, -1, -1, -1, -2, -2, -2, -3, -3, -3 };
                            link_x_coord = (ushort)(link_x_coord + (sign8(link_x_vel) ? x1[-(sbyte)link_x_vel] : x0[link_x_vel]));

                            sbyte[] y0 = { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3 };
                            // Bug in zelda, might read index 15
                            sbyte[] y1 = { 0, 1, 1, 2, 2, 2, 3, 3, 3, 3, -91, 48, -16, 4, -91, 49 };
                            link_y_coord = (ushort)(link_y_coord + (sign8(link_y_vel) ? y1[-(sbyte)link_y_vel] : y0[link_y_vel]));
                            diagKickbackDone = true;
                        }
                    }
                }
            }
        }
        if (!diagKickbackDone)
        {
            moving_against_diag_deadlocked = 0;
        }
        link_moving_against_diag_tile = 0;
    }

    public static void FlagMovingIntoSlopes_Y()
    {
        sbyte y = (sbyte)(Get_tiledetect_which_y_pos(0) & 7);
        int o = (tiledetect_diag_state * 4) + ((link_x_coord - ((R12 & 4) != 0 ? 1 : 0)) & 7);

        if ((tiledetect_diagonal_tile & 5) != 0)
        {
            sbyte ym = (sbyte)(Get_tiledetect_which_y_pos(0) & 7);
            if ((Features.enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
            {
                if ((tiledetect_diag_state & 2) != 0)
                    ym = (sbyte)(-ym);
                else
                    ym = (sbyte)(kAvoidJudder1[o] - (8 - ym));
            }
            else
            {
                if ((tiledetect_diag_state & 2) == 0)
                    ym = (sbyte)(8 - ym);
                else
                    ym = (sbyte)(ym + 8);
                ym = (sbyte)(kAvoidJudder1[o] - ym);
            }

            if (link_y_vel == 0)
                return;
            if (sign8(link_y_vel))
                ym = (sbyte)(-ym);
            y = ym;
        }
        else
        {
            y = (sbyte)(kAvoidJudder1[o] - y);
        }

        if (sign8(link_y_vel))
        {
            if (y <= 0)
                return;
            link_y_coord = (ushort)(link_y_coord + y);
            link_moving_against_diag_tile = 8;
        }
        else
        {
            if (y >= 0)
                return;
            link_y_coord = (ushort)(link_y_coord + y);
            link_moving_against_diag_tile = 4;
        }
        link_moving_against_diag_tile |= (byte)((R12 & 4) != 0 ? 0x10 + 2 : 0x10 + 1);
    }

    public static void FlagMovingIntoSlopes_X()
    {
        sbyte x = (sbyte)((link_x_coord - (tiledetect_diag_state == 6 ? 1 : 0)) & 7);
        int o = (tiledetect_diag_state * 4) + (Get_tiledetect_which_y_pos((R12 & 4) != 0 ? 1 : 0) & 7);

        if ((tiledetect_diagonal_tile & 5) != 0)
        {
            sbyte xm = (sbyte)(link_x_coord & 7);
            if (tiledetect_diag_state != 4 && tiledetect_diag_state != 6)
                xm = (sbyte)(-xm);
            else
                xm = (sbyte)(kAvoidJudder1[o] - (8 - xm));

            if (link_x_vel == 0)
                return;
            if (sign8(link_x_vel))
                xm = (sbyte)(-xm);
            x = xm;
        }
        else
        {
            x = (sbyte)(kAvoidJudder1[o] - x);
        }

        if (sign8(link_x_vel))
        {
            if (x <= 0)
                return;
            link_x_coord = (ushort)(link_x_coord + x);
            link_moving_against_diag_tile = 2;
        }
        else
        {
            if (x >= 0)
                return;
            link_x_coord = (ushort)(link_x_coord + x);
            link_moving_against_diag_tile = 1;
        }
        link_moving_against_diag_tile |= (byte)((tiledetect_diag_state & 2) != 0 ? 0x20 + 8 : 0x20 + 4);
    }

    public static void RunSlopeCollisionChecks_VerticalFirst()
    {
        if ((link_moving_against_diag_tile & 0x20) == 0) StartMovementCollisionChecks_Y();
        if ((link_moving_against_diag_tile & 0x10) == 0) StartMovementCollisionChecks_X();
    }

    public static void RunSlopeCollisionChecks_HorizontalFirst()
    {
        if ((link_moving_against_diag_tile & 0x10) == 0) StartMovementCollisionChecks_X();
        if ((link_moving_against_diag_tile & 0x20) == 0) StartMovementCollisionChecks_Y();
    }

    public static void StartMovementCollisionChecks_Y()
    {
        if (link_y_vel == 0) return;
        if (is_standing_in_doorway == 1)
            link_last_direction_moved_towards = (byte)((byte)link_y_coord < 0x80 ? 0 : 1);
        else
            link_last_direction_moved_towards = (byte)(sign8(link_y_vel) ? 0 : 1);
        TileDetect.TileDetect_Movement_Y(link_last_direction_moved_towards);
        if (player_is_indoors != 0)
            StartMovementCollisionChecks_Y_HandleIndoors();
        else
            StartMovementCollisionChecks_Y_HandleOutdoors();
    }

    // C: player.c:4076 - Indoor Y collision with door handling
    private static void StartMovementCollisionChecks_Y_HandleIndoors()
    {
        if (sign8(link_state_bits) || link_incapacitated_timer != 0)
        {
            R14 |= (ushort)(R14 >> 4);
        }
        else
        {
            if (is_standing_in_doorway == 2)
            {
                if (link_num_orthogonal_directions == 0)
                {
                    if (dung_hdr_collision != 3 || link_is_on_lower_level == 0)
                    {
                        Link_AddInVelocityY();
                        ChangeAxisOfPerpendicularDoorMovement_Y();
                        return;
                    }
                    goto indoors_common;
                }
                else if (Ram.tiledetect_var1 != 0)
                {
                    Link_AddInVelocityY();
                    goto after_door_check;
                }
            }
            // Check for door tiles (R14 bits 4-6)
            if ((R14 & 0x70) != 0)
            {
                if (((R14 >> 8) & 7) != 0)
                    force_move_any_direction = (ushort)(sign8(link_y_vel) ? 8 : 4);
                is_standing_in_doorway = 1;
                link_on_conveyor_belt = 0;
                if ((R14 & 0x70) != 0x70)
                {
                    if ((R14 & 5) != 0)
                    {
                        link_moving_against_diag_tile = 0;
                        Link_AddInVelocityYFalling();
                        CalculateSnapScratch_Y();
                        is_standing_in_doorway = 0;
                        if ((R14 & 0x20) != 0 && (R14 & 1) == 0 && (link_x_coord & 7) == 1)
                            link_x_coord &= unchecked((ushort)~7);
                        goto door_return;
                    }
                    if ((R14 & 0x20) != 0)
                        goto door_return;
                    goto endif_1;
                }
                door_return:
                if ((tile_coll_flag & 2) == 0)
                    link_cant_change_direction &= unchecked((byte)~2);
                return;
            }
        }
        endif_1:
        if ((tile_coll_flag & 2) == 0)
            is_standing_in_doorway = 0;
        after_door_check:
        if ((tile_coll_flag & 2) == 0)
        {
            link_cant_change_direction &= unchecked((byte)~2);
            room_transitioning_flags = 0;
            force_move_any_direction = 0;
        }
        indoors_common:
        // === Full indoor body: slopes, rupees, conveyors, ledges, water, stairs, pits, spikes, push blocks ===
        if ((R14 & 7) == 0 && (R12 & 5) != 0)
        {
            link_on_conveyor_belt = 0;
            FlagMovingIntoSlopes_Y();
            if ((link_moving_against_diag_tile & 0xf) != 0) return;
        }
        link_moving_against_diag_tile = 0;
        if ((tiledetect_key_lock_gravestones & 0x20) != 0)
        {
            ushort bak = R14;
            int dummy = 0; Dungeon.OpenChestForItem((byte)tiledetect_tile_type, ref dummy);
            tiledetect_tile_type = 0;
            R14 = bak;
        }
        if (link_is_on_lower_level == 0)
        {
            if ((tiledetect_water_staircase & 7) != 0) byte_7E0322 |= 1;
            else if ((bitfield_spike_cactus_tiles & 7) == 0 && (R14 & 2) == 0) byte_7E0322 &= unchecked((byte)~1);
        }
        else
        {
            if ((tiledetect_moving_floor_tiles & 7) != 0) byte_7E0322 |= 2;
            else byte_7E0322 &= unchecked((byte)~2);
        }
        if ((tiledetect_misc_tiles & 0x2200) != 0)
        {
            ushort dy = (ushort)((tiledetect_misc_tiles & 0x2000) != 0 ? 8 : 0);
            ReadOnlySpan<byte> kDx = [8, 8, 0, 15]; byte[] kDy = { 8, 24, 16, 16 };
            link_rupees_goal += 5;
            ushort ry = (ushort)(link_y_coord + kDy[link_last_direction_moved_towards] - dy);
            ushort rx = (ushort)(link_x_coord + kDx[link_last_direction_moved_towards]);
            Dungeon.Dungeon_DeleteRupeeTile(rx, ry);
            Misc.Ancilla_Sfx3_Near(10);
        }
        if ((tiledetect_var4 & 0x22) != 0) link_on_conveyor_belt = (byte)((tiledetect_var4 & 0x20) != 0 ? 2 : 1);
        else if ((tiledetect_var4 & 0x2200) != 0) link_on_conveyor_belt = (byte)((tiledetect_var4 & 0x2000) != 0 ? 4 : 3);
        else { if ((bitfield_spike_cactus_tiles & 7) == 0 && (R14 & 2) == 0) link_on_conveyor_belt = 0; }
        if ((tiledetect_vertical_ledge & 7) == 7 && RunLedgeHopTimer())
        {
            Link_CancelDash(); about_to_jump_off_ledge++;
            link_disable_sprite_damage = 1; link_auxiliary_state = 2;
            Misc.Ancilla_Sfx2_Near(0x20);
            link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_Y();
        }
        else if ((tiledetect_deepwater & 7) == 7 && link_is_in_deep_water == 0)
        {
            Link_CancelDash();
            if (TS_copy == 0) Dungeon_HandleLayerChange();
            else
            {
                link_is_in_deep_water = 1; link_some_direction_bits = link_direction_last;
                link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0;
                link_speed_setting = 0; Link_ResetSwimmingState(); Misc.Ancilla_Sfx2_Near(0x20);
            }
            link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_Y();
        }
        else
        {
            if ((tiledetect_normal_tiles & 2) != 0 && link_is_in_deep_water != 0)
            {
                if (link_auxiliary_state != 0) R14 = 7;
                else
                {
                    Link_CancelDash(); link_direction_last = link_some_direction_bits;
                    link_is_in_deep_water = 0;
                    if (Ancilla.AncillaAdd_Splash(0x15, 0)) { link_is_in_deep_water = 1; R14 = 7; }
                    else { link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_Y(); }
                }
            }
        }
        if ((tiledetect_stair_tile & 7) == 7)
        {
            if (link_incapacitated_timer != 0)
            { R14 = (ushort)(R14 & ~0xff | (tiledetect_stair_tile & 7)); HandlePushingBonkingSnaps_Y(); return; }
            if ((tiledetect_inroom_staircase & 0x77) != 0)
            {
                submodule_index = (byte)((tiledetect_inroom_staircase & 0x70) != 0 ? 16 : 8);
                main_module_index = 7; Link_CancelDash();
            }
            else if ((Features.enhanced_features0 & Features.kFeatures0_TurnWhileDashing) != 0)
                Link_CancelDash();
            if (ParallelWorlds.Of123 && link_player_handler_state == 0x11) link_player_handler_state = link_is_running = 0;   // (07:FF40) stairs end the dash
            if ((link_last_direction_moved_towards & 2) == 0) { link_speed_setting = 2; link_speed_modifier = 1; return; }
        }
        if (link_speed_setting == 2) link_speed_setting = (byte)(link_is_running != 0 ? 16 : 0);
        if (link_speed_modifier == 1) link_speed_modifier = 2;
        if ((tiledetect_pit_tile & 5) != 0 && (R14 & 2) == 0)
        {
            if (link_player_handler_state == 5 || link_player_handler_state == 2) return;
            byte_7E005C = 9; link_this_controls_sprite_oam = 0; player_near_pit_state = 1;
            link_player_handler_state = kPlayerState_FallingIntoHole; return;
        }
        link_this_controls_sprite_oam = 0;
        if ((bitfield_spike_cactus_tiles & 7) != 0)
        {
            if ((link_incapacitated_timer | countdown_for_blink | link_cape_mode) == 0)
            {
                bool spikeHit = link_last_direction_moved_towards == 0 ? (link_y_coord & 4) == 0 : (link_y_coord & 4) != 0;
                if (spikeHit && countdown_for_blink == 0)
                { link_give_damage = 8; Link_CancelDash(); Link_ForceUnequipCape_quietly(); LinkApplyTileRebound(); return; }
            }
            else { R14 = (ushort)(R14 & ~0xFF | (bitfield_spike_cactus_tiles & 7)); }
        }
        if (dung_hdr_collision == 0 || dung_hdr_collision == 4 || link_is_on_lower_level == 0)
        {
            if ((tiledetect_var2 != 0 || ObjectSlots.Pushed != 0) && link_num_orthogonal_directions == 0)
            {
                byte_7E02C2 = (byte)tiledetect_var2;
                if (!sign8(--gravestone_push_timeout)) goto endif_pushblock_y;
                ulong bits = tiledetect_var2 | ObjectSlots.Pushed;
                for (int i = ObjectSlots.End - 1; i >= 0; i--)
                {
                    if ((bits >> i & 1) == 0) continue;
                    byte idx = FindFreeMovingBlockSlot(i);
                    if (idx == 0xff) continue;
                    R14 = idx;
                    if (InitializePushBlock(idx, i * 2)) continue;
                    Sprite_Dungeon_DrawSinglePushBlock(idx * 2);
                    R14 = 4;
                    Set_pushedblock_facing(idx, (ushort)(link_last_direction_moved_towards * 2));
                    push_block_direction = (byte)(link_last_direction_moved_towards * 2);
                    Set_pushedblocks_target(idx, (byte)((Get_pushedblocks_y_lo(idx) - (link_last_direction_moved_towards == 1 ? 1 : 0)) & 0xf));
                }
            }
            gravestone_push_timeout = 21;
        }
        endif_pushblock_y:
        HandlePushingBonkingSnaps_Y();
    }

    public static void StartMovementCollisionChecks_X()
    {
        if (link_x_vel == 0) return;
        if (is_standing_in_doorway == 2)
            link_last_direction_moved_towards = (byte)((byte)link_x_coord < 0x80 ? 2 : 3);
        else
            link_last_direction_moved_towards = (byte)(sign8(link_x_vel) ? 2 : 3);
        TileDetect.TileDetect_Movement_X(link_last_direction_moved_towards);
        if (player_is_indoors != 0)
            StartMovementCollisionChecks_X_HandleIndoors();
        else
            StartMovementCollisionChecks_X_HandleOutdoors();
    }

    // C: player.c:4763 - Indoor X collision with door handling
    private static void StartMovementCollisionChecks_X_HandleIndoors()
    {
        if (sign8(link_state_bits) || link_incapacitated_timer != 0)
        {
            R14 |= (ushort)(R14 >> 4);
        }
        else
        {
            if (link_num_orthogonal_directions == 0)
                link_speed_modifier = 0;
            if (is_standing_in_doorway == 1 && link_num_orthogonal_directions == 0)
            {
                if (dung_hdr_collision != 3 || link_is_on_lower_level == 0)
                {
                    SnapOnX();
                    sbyte spd = ChangeAxisOfPerpendicularDoorMovement_X();
                    TileDetect.HandleNudgingInADoor(spd);
                    return;
                }
                goto indoors_common;
            }
            // Check for door tiles (R14 bits 4-6)
            if ((R14 & 0x70) != 0)
            {
                if (((R14 >> 8) & 7) != 0)
                    force_move_any_direction = (ushort)(sign8(link_x_vel) ? 2 : 1);
                is_standing_in_doorway = 2;
                link_on_conveyor_belt = 0;
                if ((R14 & 0x70) != 0x70)
                {
                    if ((R14 & 7) != 0)
                    {
                        link_moving_against_diag_tile = 0;
                        is_standing_in_doorway = 0;
                        SnapOnX();
                        CalculateSnapScratch_X();
                        return;
                    }
                    if ((R14 & 0x70) != 0)
                        goto door_return;
                }
                door_return:
                if ((tile_coll_flag & 2) == 0)
                    link_cant_change_direction &= unchecked((byte)~2);
                return;
            }
        }
        if ((tile_coll_flag & 2) == 0)
        {
            link_cant_change_direction &= unchecked((byte)~2);
            is_standing_in_doorway = 0;
            room_transitioning_flags = 0;
            force_move_any_direction = 0;
        }
        indoors_common:
        // === Full indoor body X: slopes, rupees, conveyors, ledges, water, pits, spikes, push blocks ===
        if ((R14 & 2) == 0 && (R12 & 5) != 0)
        {
            link_on_conveyor_belt = 0;
            FlagMovingIntoSlopes_X();
            if ((link_moving_against_diag_tile & 0xf) != 0) return;
        }
        link_moving_against_diag_tile = 0;
        if (link_is_on_lower_level == 0)
        {
            if ((tiledetect_water_staircase & 7) != 0) byte_7E0322 |= 1;
            else if ((bitfield_spike_cactus_tiles & 7) == 0 && (R14 & 2) == 0) byte_7E0322 &= unchecked((byte)~1);
        }
        else
        {
            if ((tiledetect_moving_floor_tiles & 7) != 0) byte_7E0322 |= 2;
            else byte_7E0322 &= unchecked((byte)~2);
        }
        if ((tiledetect_misc_tiles & 0x2200) != 0)
        {
            ushort dy = (ushort)((tiledetect_misc_tiles & 0x2000) != 0 ? 8 : 0);
            ReadOnlySpan<byte> kDx = [8, 8, 0, 15]; byte[] kDy = { 8, 24, 16, 16 };
            link_rupees_goal += 5;
            ushort ry = (ushort)(link_y_coord + kDy[link_last_direction_moved_towards] - dy);
            ushort rx = (ushort)(link_x_coord + kDx[link_last_direction_moved_towards]);
            Dungeon.Dungeon_DeleteRupeeTile(rx, ry);
            Misc.Ancilla_Sfx3_Near(10);
        }
        if ((tiledetect_var4 & 0x22) != 0) link_on_conveyor_belt = (byte)((tiledetect_var4 & 0x20) != 0 ? 2 : 1);
        else if ((tiledetect_var4 & 0x2200) != 0) link_on_conveyor_belt = (byte)((tiledetect_var4 & 0x2000) != 0 ? 4 : 3);
        else { if ((bitfield_spike_cactus_tiles & 7) == 0 && (R14 & 2) == 0) link_on_conveyor_belt = 0; }
        if ((detection_of_ledge_tiles_horiz_uphoriz & 7) == 7 && RunLedgeHopTimer())
        {
            Link_CancelDash(); about_to_jump_off_ledge++;
            link_auxiliary_state = 2;
            link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_X(); Misc.Ancilla_Sfx2_Near(0x20);
        }
        else if ((tiledetect_deepwater & 7) == 7 && link_is_in_deep_water == 0 && link_player_handler_state != 6)
        {
            link_y_coord = (ushort)(link_y_coord_safe_return_lo | (link_y_coord_safe_return_hi << 8));
            link_x_coord = (ushort)(link_x_coord_safe_return_lo | (link_x_coord_safe_return_hi << 8));
            Link_CancelDash();
            if (TS_copy == 0) Dungeon_HandleLayerChange();
            else
            {
                link_is_in_deep_water = 1; link_some_direction_bits = link_direction_last;
                link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0;
                link_speed_setting = 0; Link_ResetSwimmingState();
            }
            link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_X(); Misc.Ancilla_Sfx2_Near(0x20);
        }
        else
        {
            if ((tiledetect_normal_tiles & 7) == 7 && link_is_in_deep_water != 0)
            {
                if (link_auxiliary_state != 0) R14 = 7;
                else
                {
                    Link_CancelDash();
                    if (link_auxiliary_state == 0)
                    {
                        link_direction_last = link_some_direction_bits;
                        link_is_in_deep_water = 0;
                        Ancilla.AncillaAdd_Splash(0x15, 0);
                        link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_X();
                    }
                }
            }
        }
        if ((tiledetect_pit_tile & 5) != 0 && (R14 & 2) == 0)
        {
            if (link_player_handler_state == 5 || link_player_handler_state == 2) return;
            byte_7E005C = 9; link_this_controls_sprite_oam = 0; player_near_pit_state = 1;
            link_player_handler_state = kPlayerState_FallingIntoHole; return;
        }
        player_near_pit_state = 0;
        if ((bitfield_spike_cactus_tiles & 7) != 0)
        {
            if ((link_incapacitated_timer | countdown_for_blink | link_cape_mode) == 0)
            {
                bool spikeHit = link_last_direction_moved_towards == 2 ? (link_x_coord & 4) == 0 : (link_x_coord & 4) != 0;
                if (spikeHit && countdown_for_blink == 0)
                { link_give_damage = 8; Link_CancelDash(); Link_ForceUnequipCape_quietly(); LinkApplyTileRebound(); return; }
            }
            else { R14 = (ushort)(R14 & ~0xFF | (bitfield_spike_cactus_tiles & 7)); }
        }
        if (dung_hdr_collision == 0 || dung_hdr_collision == 4 || link_is_on_lower_level == 0)
        {
            if ((tiledetect_var2 != 0 || ObjectSlots.Pushed != 0) && link_num_orthogonal_directions == 0)
            {
                byte_7E02C2 = (byte)tiledetect_var2;
                if (!sign8(--gravestone_push_timeout)) goto endif_pushblock_x;
                ulong bits = tiledetect_var2 | ObjectSlots.Pushed;
                for (int i = ObjectSlots.End - 1; i >= 0; i--)
                {
                    if ((bits >> i & 1) == 0) continue;
                    byte idx = FindFreeMovingBlockSlot(i);
                    if (idx == 0xff) continue;
                    R14 = idx;
                    if (InitializePushBlock(idx, i * 2)) continue;
                    Sprite_Dungeon_DrawSinglePushBlock(idx * 2);
                    R14 = 4;
                    Set_pushedblock_facing(idx, (ushort)(link_last_direction_moved_towards * 2));
                    push_block_direction = (byte)(link_last_direction_moved_towards * 2);
                    Set_pushedblocks_target(idx, (byte)((Get_pushedblocks_x_lo(idx) - (link_last_direction_moved_towards != 2 ? 1 : 0)) & 0xf));
                }
            }
            gravestone_push_timeout = 21;
        }
        endif_pushblock_x:
        if (link_num_orthogonal_directions == 0)
        {
            link_speed_modifier = 0;
            if (link_speed_setting == 2) link_speed_setting = 0;
        }
        HandlePushingBonkingSnaps_X();
    }

    // C: player.c:5199
    private static void SnapOnX()
    {
        link_x_coord = (ushort)(link_x_coord - ((link_x_coord & 7) - (sign8(link_x_vel) ? 8 : 0)));
    }

    // C: player.c:4622
    private static void ChangeAxisOfPerpendicularDoorMovement_Y()
    {
        link_cant_change_direction |= 2;
        byte t = (byte)((R14 | (R14 >> 4)) & 0xf);
        if ((t & 7) == 0) { is_standing_in_doorway = 0; return; }
        sbyte vel;
        byte dir;
        if ((byte)link_x_coord >= 0x80)
        {
            int tv = link_y_vel;
            if (!sign8((byte)tv)) tv = -tv;
            vel = (sbyte)(sign8((byte)tv) ? -1 : 1);
            dir = 4;
        }
        else
        {
            int tv = link_y_vel;
            if (sign8((byte)tv)) tv = -tv;
            vel = (sbyte)(sign8((byte)tv) ? -1 : 1);
            dir = 6;
        }
        if ((link_cant_change_direction & 1) == 0)
            link_direction_facing = dir;
        link_x_coord = (ushort)(link_x_coord + vel);
    }

    // C: player.c:5215
    private static sbyte ChangeAxisOfPerpendicularDoorMovement_X()
    {
        link_cant_change_direction |= 2;
        byte r0 = (byte)((R14 | (R14 >> 4)) & 0xf);
        if ((r0 & 7) == 0) { is_standing_in_doorway = 0; return (sbyte)r0; }
        sbyte x_vel = (sbyte)link_x_vel;
        byte dir;
        if ((byte)link_y_coord >= 0x80)
        {
            if (x_vel >= 0) x_vel = (sbyte)-x_vel;
            dir = 0;
        }
        else
        {
            if (x_vel < 0) x_vel = (sbyte)-x_vel;
            dir = 2;
        }
        if ((link_cant_change_direction & 1) == 0)
            link_direction_facing = dir;
        link_y_coord = (ushort)(link_y_coord + x_vel);
        return x_vel;
    }

    // C: player.c:4607
    public static void Link_AddInVelocityY()
    {  // 87c29f
        link_y_coord = (ushort)(link_y_coord - (sbyte)link_y_vel);
    }

    private static void Link_AddInVelocityYFalling()
    {
        link_y_coord = (ushort)(link_y_coord - ((Ram.Get_tiledetect_which_y_pos(0) & 7) - (sign8(link_y_vel) ? 8 : 0)));
    }

    // C: player.c:4612
    private static void CalculateSnapScratch_Y()
    {
        byte yv = (byte)link_y_vel;
        if ((R14 & 4) != 0)
        { if (!sign8(yv)) yv = (byte)(-(sbyte)yv); }
        else
        { if (sign8(yv)) yv = (byte)(-(sbyte)yv); }
        link_x_coord = (ushort)(link_x_coord + (!sign8(yv) ? 1 : -1));
    }

    // C: player.c:5203
    private static void CalculateSnapScratch_X()
    {
        if ((R14 & 4) != 0)
        {
            sbyte x = (sbyte)link_x_vel;
            if (x >= 0) x = (sbyte)-x;
            link_y_coord = (ushort)(link_y_coord + (x < 0 ? -1 : 1));
        }
        else
        {
            sbyte x = (sbyte)link_x_vel;
            if (x < 0) x = (sbyte)-x;
            link_y_coord = (ushort)(link_y_coord + (x < 0 ? -1 : 1));
        }
    }

    // C: player.c:5539 - Nudge Link when colliding diagonally
    private static readonly byte[] kLink_Move_Helper6_tab0 = { 8, 8, 23, 23, 8, 23, 8, 23 };
    private static readonly byte[] kLink_Move_Helper6_tab1 = { 0, 15, 0, 15, 0, 0, 15, 15 };
    private static readonly byte[] kLink_Move_Helper6_tab2 = { 23, 23, 8, 8, 8, 23, 8, 23 };
    private static readonly byte[] kLink_Move_Helper6_tab3 = { 0, 15, 0, 15, 15, 15, 0, 0 };

    public static void HandleNudging(sbyte arg_r0)
    {
        byte p, o;
        if ((link_last_direction_moved_towards & 2) == 0)
        {
            p = (byte)((link_last_direction_moved_towards & 1) != 0 ? 4 : 0);
            o = (byte)((R14 & 4) != 0 ? 0 : 2);
        }
        else
        {
            p = (byte)((link_last_direction_moved_towards & 1) != 0 ? 12 : 8);
            o = (byte)((R14 & 4) != 0 ? 0 : 2);
        }
        o = (byte)((o + p) >> 1);
        Ram.tiledetect_pit_tile = 0;
        TileDetect.TileDetect_ResetState();
        ushort y0 = (ushort)((link_y_coord + kLink_Move_Helper6_tab0[o]) & tilemap_location_calc_mask);
        ushort x0 = (ushort)(((link_x_coord + kLink_Move_Helper6_tab1[o]) & tilemap_location_calc_mask) >> 3);
        ushort y1 = (ushort)((link_y_coord + kLink_Move_Helper6_tab2[o]) & tilemap_location_calc_mask);
        ushort x1 = (ushort)(((link_x_coord + kLink_Move_Helper6_tab3[o]) & tilemap_location_calc_mask) >> 3);
        TileDetect.TileDetection_Execute(x0, y0, 1);
        TileDetect.TileDetection_Execute(x1, y1, 2);
        if (((R14 | detection_of_ledge_tiles_horiz_uphoriz) & 3) != 0 ||
            ((tiledetect_vertical_ledge | detection_of_unknown_tile_types) & 0x33) != 0)
        {
            if ((link_last_direction_moved_towards & 2) != 0)
                link_y_coord = (ushort)(link_y_coord - arg_r0);
            else
                link_x_coord = (ushort)(link_x_coord - arg_r0);
        }
    }

    // C: player.c:4319-4397 - Full HandlePushingBonkingSnaps_Y
    public static void HandlePushingBonkingSnaps_Y()
    {
        if ((R14 & 7) != 0)
        {
            if (link_player_handler_state == kPlayerState_Swimming)
            {
                if ((byte)dung_floor_y_vel == 0)
                    ResetAllAcceleration();
                if (link_num_orthogonal_directions != 0)
                {
                    Link_AddInVelocityYFalling();
                    goto label_a;
                }
            }
            if ((R14 & 2) != 0 || (R14 & 5) == 5)
            {
                ushort bak = R14;
                Link_BonkAndSmash(); RepelDash();
                R14 = bak;
            }
            fallhole_var1 = 1;
            if ((R14 & 2) == 2)
            {
                Link_AddInVelocityYFalling();
            }
            else
            {
                if (link_num_orthogonal_directions == 1) goto returnb;
                Link_AddInVelocityYFalling();
                if (link_num_orthogonal_directions == 2) goto returnb;
            }
            label_a:
            if ((R14 & 5) == 5) { Link_BonkAndSmash(); RepelDash(); }
            else if ((R14 & 4) != 0)
            {
                byte tt = sign8(link_y_vel) ? (byte)link_y_vel : (byte)(-(sbyte)link_y_vel);
                sbyte r0 = (sbyte)(sign8(tt) ? -1 : 1);
                if ((R14 & 2) == 0 && (link_x_coord & 7) != 0)
                { link_x_coord = (ushort)(link_x_coord + r0); HandleNudging(r0); return; }
                if ((R14 & 2) == 0) { Link_BonkAndSmash(); RepelDash(); }
            }
            else
            {
                byte tt = sign8(link_y_vel) ? (byte)(-(sbyte)link_y_vel) : (byte)link_y_vel;
                sbyte r0 = (sbyte)(sign8(tt) ? -1 : 1);
                if ((R14 & 2) == 0 && (link_x_coord & 7) != 0)
                { link_x_coord = (ushort)(link_x_coord + r0); HandleNudging(r0); return; }
                if ((R14 & 2) == 0) { Link_BonkAndSmash(); RepelDash(); }
            }
            if (link_last_direction_moved_towards * 2 == link_direction_facing)
            {
                bitmask_of_dragstate |= (byte)((tile_coll_flag & 1) << 1);
                if (button_b_frames == 0 && !sign8(--link_timer_push_get_tired)) return;
                bitmask_of_dragstate |= (byte)((tiledetect_misc_tiles & 0x20) != 0 ? tile_coll_flag << 3 : tile_coll_flag);
            }
        }
        else
        {
            if (link_is_on_lower_level != 0) return;
            bitmask_of_dragstate &= unchecked((byte)~9);
        }
        returnb:
        link_timer_push_get_tired = 32;
        bitmask_of_dragstate &= unchecked((byte)~2);
    }

    // C: player.c:4964-5033 - Full HandlePushingBonkingSnaps_X
    public static void HandlePushingBonkingSnaps_X()
    {
        if ((R14 & 7) != 0)
        {
            if (link_player_handler_state == kPlayerState_Swimming && (byte)dung_floor_x_vel == 0)
                ResetAllAcceleration();
            if ((R14 & 2) != 0)
            {
                ushort bak = R14;
                Link_BonkAndSmash(); RepelDash();
                R14 = bak;
            }
            fallhole_var1 = 1;
            if ((R14 & 7) == 7)
            {
                SnapOnX();
            }
            else
            {
                if (link_num_orthogonal_directions == 2) goto returnb;
                SnapOnX();
                if (link_num_orthogonal_directions == 1) goto returnb;
            }
            if ((R14 & 5) == 5) { Link_BonkAndSmash(); RepelDash(); }
            else if ((R14 & 4) != 0)
            {
                byte tt = sign8(link_x_vel) ? (byte)link_x_vel : (byte)(-(sbyte)link_x_vel);
                sbyte r0 = (sbyte)(sign8(tt) ? -1 : 1);
                if ((R14 & 2) == 0 && (link_y_coord & 7) != 0)
                { link_y_coord = (ushort)(link_y_coord + r0); HandleNudging(r0); return; }
                if ((R14 & 2) == 0) { Link_BonkAndSmash(); RepelDash(); }
            }
            else
            {
                byte tt = sign8(link_x_vel) ? (byte)(-(sbyte)link_x_vel) : (byte)link_x_vel;
                sbyte r0 = (sbyte)(sign8(tt) ? -1 : 1);
                if ((R14 & 2) == 0 && (link_y_coord & 7) != 0)
                { link_y_coord = (ushort)(link_y_coord + r0); HandleNudging(r0); return; }
                if ((R14 & 2) == 0) { Link_BonkAndSmash(); RepelDash(); }
            }
            if (link_last_direction_moved_towards * 2 == link_direction_facing)
            {
                bitmask_of_dragstate |= (byte)((tile_coll_flag & 1) << 1);
                if (button_b_frames == 0 && !sign8(--link_timer_push_get_tired)) return;
                bitmask_of_dragstate |= (byte)((tiledetect_misc_tiles & 0x20) != 0 ? tile_coll_flag << 3 : tile_coll_flag);
            }
        }
        else
        {
            if (link_is_on_lower_level != 0) return;
            bitmask_of_dragstate &= unchecked((byte)~9);
        }
        returnb:
        link_timer_push_get_tired = 32;
        bitmask_of_dragstate &= unchecked((byte)~2);
    }

    // C: player.c:4590 - Smash terrain when dashing into it
    internal static readonly byte[] kLink_Lift_tab = { 0x54, 0x52, 0x50, 0xFF, 0x51, 0x53, 0x55, 0x56, 0x57 };
    public static void Link_BonkAndSmash()
    {
        if (link_is_running == 0 || link_dash_ctr == 64 || (bitmask_for_dashable_tiles & 0x70) == 0 || BonksInVain)
            return;
        for (int i = 0; i < 2; i++)
        {
            var pt = new Point16U();
            int j = Overworld.Overworld_SmashRockPile(i != 0, ref pt);
            if (j >= 0)
            {
                int k = Util.FindInByteArray(kLink_Lift_tab, (byte)j, 9);
                if (k >= 0)
                {
                    if (k == 2 || k == 4) Misc.Ancilla_Sfx3_Near(0x32);
                    Sprite.Sprite_SpawnImmediatelySmashedTerrain((byte)k, pt.x, pt.y);
                }
            }
        }
    }

    // C: player.c:4399 - Full outdoor Y collision handler
    private static void StartMovementCollisionChecks_Y_HandleOutdoors()
    {
        if (link_speed_setting == 2) link_speed_setting = (byte)(link_is_running != 0 ? 16 : 0);
        if ((tiledetect_pit_tile & 5) != 0 && (R14 & 2) == 0)
        {
            if (link_player_handler_state != 5 && link_player_handler_state != 2)
            { byte_7E005C = 9; link_this_controls_sprite_oam = 0; player_near_pit_state = 1; link_player_handler_state = kPlayerState_FallingIntoHole; }
            return;
        }
        if ((tiledetect_read_something & 2) != 0) interacting_with_liftable_tile_x1 = (byte)(interacting_with_liftable_tile_x2 >> 1);
        else interacting_with_liftable_tile_x1 = 0;
        if ((tiledetect_deepwater & 2) != 0 && link_is_in_deep_water == 0 && link_auxiliary_state == 0)
        {
            Link_ResetSwordAndItemUsage(); Link_CancelDash();
            link_is_in_deep_water = 1; link_some_direction_bits = link_direction_last;
            link_grabbing_wall = 0; link_speed_setting = 0; Link_ResetSwimmingState();
            // C: (draw_water_ripples_or_grass == 1) && (Link_ForceUnequipCape_quietly(), link_item_flippers != 0)
            if (draw_water_ripples_or_grass == 1 && ForceUnequipCapeQuietlyThenHasFlippers())
            { if (link_is_bunny_mirror == 0) link_player_handler_state = kPlayerState_Swimming; }
            else
            {
                Misc.Ancilla_Sfx2_Near(0x20);
                link_y_coord = (ushort)((link_y_coord_safe_return_hi << 8) | link_y_coord_safe_return_lo);
                link_x_coord = (ushort)((link_x_coord_safe_return_hi << 8) | link_x_coord_safe_return_lo);
                link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_Y();
            }
        }
        if (link_is_in_deep_water != 0)
        {
            if ((tiledetect_vertical_ledge & 7) != 0) { R14 = (ushort)(tiledetect_vertical_ledge & 7); HandlePushingBonkingSnaps_Y(); return; }
            if ((tiledetect_stair_tile & 7) == 7 || (tiledetect_normal_tiles & 7) == 7)
            {
                Link_CancelDash(); link_is_in_deep_water = 0;
                if (link_auxiliary_state == 0)
                { link_direction_last = link_some_direction_bits; link_disable_sprite_damage = 1; Ancilla.AncillaAdd_Splash(0x15, 0); Link_HopInOrOutOfWater_Y(); return; }
            }
        }
        if (((detection_of_ledge_tiles_horiz_uphoriz & 2) != 0) || ((detection_of_unknown_tile_types & 0x22) != 0))
        { R14 = 7; HandlePushingBonkingSnaps_Y(); return; }
        if ((tiledetect_vertical_ledge & 0x70) != 0 && RunLedgeHopTimer())
        {
            Link_CancelDash(); link_disable_sprite_damage = 1; allow_scroll_z = 1;
            link_player_handler_state = 11; link_incapacitated_timer = 0;
            link_z_coord_mirror = 0xffff; bitmask_of_dragstate = 0; link_speed_setting = 0;
            link_actual_vel_z_copy_mirror = link_actual_vel_z_mirror = (byte)(link_is_in_deep_water != 0 ? 14 : 20);
            link_auxiliary_state = (byte)(link_is_in_deep_water != 0 ? 4 : 2);
            return;
        }
        if ((tiledetect_vertical_ledge & 7) != 0 && RunLedgeHopTimer())
        {
            Misc.Ancilla_Sfx2_Near(0x20); link_disable_sprite_damage = 1;
            Link_CancelDash(); bitmask_of_dragstate = 0; link_speed_setting = 0;
            Link_FindValidLandingTile_North(); return;
        }
        if (link_is_in_deep_water == 0)
        {
            if ((tiledetect_ledges_down_leftright & 7) != 0 && (tiledetect_vertical_ledge & 0x77) == 0)
            {
                byte xand = (byte)(index_of_interacting_tile == 0x2f ? 4 : 1);
                if ((tiledetect_ledges_down_leftright & xand) != 0 && RunLedgeHopTimer())
                {
                    Link_CancelDash();
                    link_actual_vel_x = (byte)((tiledetect_ledges_down_leftright & 4) != 0 ? 16 : -16);
                    link_disable_sprite_damage = 1; bitmask_of_dragstate = 0; link_speed_setting = 0;
                    allow_scroll_z = 1; link_auxiliary_state = 2;
                    link_actual_vel_z_copy_mirror = link_actual_vel_z_mirror = 20;
                    link_z_coord_mirror |= 0xff; link_incapacitated_timer = 0;
                    link_player_handler_state = 14; return;
                }
            }
            if ((detection_of_ledge_tiles_horiz_uphoriz & 0x70) != 0 && (tiledetect_vertical_ledge & 0x77) == 0 && RunLedgeHopTimer())
            {
                Link_CancelDash(); Misc.Ancilla_Sfx2_Near(0x20);
                link_last_direction_moved_towards = (byte)((detection_of_ledge_tiles_horiz_uphoriz & 0x40) != 0 ? 3 : 2);
                link_disable_sprite_damage = 1; bitmask_of_dragstate = 0; link_speed_setting = 0;
                Link_FindValidLandingTile_DiagonalNorth(); return;
            }
        }
        if ((tiledetect_stair_tile & 7) == 7)
        {
            if (link_incapacitated_timer != 0) { R14 = (ushort)(tiledetect_stair_tile & 7); HandlePushingBonkingSnaps_Y(); return; }
            else if ((link_last_direction_moved_towards & 2) == 0) { link_speed_setting = 2; link_speed_modifier = 1; return; }
        }
        if (link_speed_setting == 2) link_speed_setting = (byte)(link_is_running != 0 ? 16 : 0);
        if (link_speed_modifier == 1) link_speed_modifier = 2;
        if ((R14 & 7) == 0 && (R12 & 5) != 0)
        { FlagMovingIntoSlopes_Y(); if ((link_moving_against_diag_tile & 0xf) != 0) return; }
        link_moving_against_diag_tile = 0;
        if ((tiledetect_key_lock_gravestones & 2) != 0 && link_last_direction_moved_towards == 0)
        {
            if (link_is_running != 0 && !BonksInVain || sign8(--gravestone_push_timeout))
            { ushort bak = R14; Ancilla.AncillaAdd_GraveStone(0x24, 4); R14 = bak; gravestone_push_timeout = 52; }
        }
        else gravestone_push_timeout = 52;
        if ((bitfield_spike_cactus_tiles & 7) != 0)
        {
            if (((GameCode.Has(CodeDifference.OutdoorSpikesWhileKnockedBack) ? 0 : link_incapacitated_timer) | countdown_for_blink | link_cape_mode) == 0)
            {
                bool hit = link_last_direction_moved_towards == 0 ? (link_y_coord & 4) == 0 : (link_y_coord & 4) != 0;
                if (hit) { link_give_damage = 8; Link_CancelDash(); Link_ForceUnequipCape_quietly(); LinkApplyTileRebound(); return; }
            }
            else R14 = (ushort)(bitfield_spike_cactus_tiles & 7);
        }
        HandlePushingBonkingSnaps_Y();
    }

    // C: player.c:5035 - Full outdoor X collision handler
    private static void StartMovementCollisionChecks_X_HandleOutdoors()
    {
        if (link_num_orthogonal_directions == 0) { link_speed_modifier = 0; if (link_speed_setting == 2) link_speed_setting = 0; }
        if ((tiledetect_pit_tile & 5) != 0 && (R14 & 2) == 0)
        {
            if (link_player_handler_state != 5 && link_player_handler_state != 2)
            { byte_7E005C = 9; link_this_controls_sprite_oam = 0; player_near_pit_state = 1; link_player_handler_state = kPlayerState_FallingIntoHole; }
            return;
        }
        if ((tiledetect_read_something & 2) != 0) interacting_with_liftable_tile_x1b = (byte)(interacting_with_liftable_tile_x2 >> 1);
        else interacting_with_liftable_tile_x1b = 0;
        if ((tiledetect_deepwater & 4) != 0 && link_is_in_deep_water == 0 && link_auxiliary_state == 0)
        {
            Link_CancelDash(); Link_ResetSwordAndItemUsage();
            link_is_in_deep_water = 1; link_some_direction_bits = link_direction_last;
            Link_ResetSwimmingState(); link_grabbing_wall = 0; link_speed_setting = 0;
            // C: (draw_water_ripples_or_grass == 1) && (Link_ForceUnequipCape_quietly(), link_item_flippers != 0)
            if (draw_water_ripples_or_grass == 1 && ForceUnequipCapeQuietlyThenHasFlippers())
            { if (link_is_bunny_mirror == 0) link_player_handler_state = kPlayerState_Swimming; }
            else
            {
                link_y_coord = (ushort)((link_y_coord_safe_return_hi << 8) | link_y_coord_safe_return_lo);
                link_x_coord = (ushort)((link_x_coord_safe_return_hi << 8) | link_x_coord_safe_return_lo);
                link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_X(); Misc.Ancilla_Sfx2_Near(0x20);
            }
        }
        if (link_is_in_deep_water != 0 ? (detection_of_ledge_tiles_horiz_uphoriz & 7) == 7 : (tiledetect_vertical_ledge & 0x42) != 0)
        { R14 = 7; HandlePushingBonkingSnaps_X(); return; }
        if ((tiledetect_normal_tiles & 7) == 7 && link_is_in_deep_water != 0)
        {
            Link_CancelDash();
            if (link_auxiliary_state == 0)
            { link_direction_last = link_some_direction_bits; link_is_in_deep_water = 0; Ancilla.AncillaAdd_Splash(0x15, 0); link_disable_sprite_damage = 1; Link_HopInOrOutOfWater_X(); return; }
        }
        if ((detection_of_ledge_tiles_horiz_uphoriz & 7) != 0 && RunLedgeHopTimer())
        {
            Misc.Ancilla_Sfx2_Near(0x20);
            link_actual_vel_x = (byte)((link_last_direction_moved_towards & 1) != 0 ? 0x10 : -0x10);
            Link_CancelDash(); link_auxiliary_state = 2;
            link_actual_vel_z_mirror = link_actual_vel_z_copy_mirror = 20;
            link_z_coord_mirror |= 0xff;
            link_player_handler_state = kPlayerState_FallOfLeftRightLedge;
            link_disable_sprite_damage = 1; allow_scroll_z = 1; bitmask_of_dragstate = 0; link_speed_setting = 0;
            if (player_is_indoors == 0) link_is_on_lower_level = 2;
            ushort xbak = link_x_coord;
            byte rv = Link_HoppingHorizontally_FindTile_X((byte)((link_last_direction_moved_towards & ~2) * 2));
            link_last_direction_moved_towards = 1;
            if (rv != 0xff) Link_HoppingHorizontally_FindTile_Y();
            else LinkHop_FindTileToLandOnSouth();
            link_x_coord = xbak;
            return;
        }
        if ((detection_of_unknown_tile_types & 0x77) != 0 && RunLedgeHopTimer())
        {
            byte sfx = Misc.Ancilla_Sfx2_Near(0x20);
            link_player_handler_state = (byte)((sfx & 7) == 0 ? 16 : 15);
            link_actual_vel_x = (byte)((link_last_direction_moved_towards & 1) != 0 ? 0x10 : -0x10);
            Link_CancelDash(); link_auxiliary_state = 2;
            link_actual_vel_z_mirror = link_actual_vel_z_copy_mirror = 20;
            link_z_coord_mirror |= 0xff; link_incapacitated_timer = 0;
            link_disable_sprite_damage = 1; allow_scroll_z = 1; bitmask_of_dragstate = 0; link_speed_setting = 0;
            return;
        }
        if ((detection_of_ledge_tiles_horiz_uphoriz & 0x70) != 0 && (detection_of_ledge_tiles_horiz_uphoriz & 7) == 0 &&
            (detection_of_unknown_tile_types & 0x77) == 0 && link_player_handler_state != 13 && RunLedgeHopTimer())
        {
            Misc.Ancilla_Sfx2_Near(0x20); Link_CancelDash();
            link_disable_sprite_damage = 1; bitmask_of_dragstate = 0; link_speed_setting = 0;
            Link_FindValidLandingTile_DiagonalNorth(); return;
        }
        if ((tiledetect_ledges_down_leftright & 7) != 0 && (detection_of_ledge_tiles_horiz_uphoriz & 7) == 0 &&
            (detection_of_unknown_tile_types & 0x77) == 0 && RunLedgeHopTimer())
        {
            link_actual_vel_x = (byte)((link_last_direction_moved_towards & 1) != 0 ? 0x10 : -0x10);
            Link_CancelDash(); link_auxiliary_state = 2;
            link_actual_vel_z_mirror = link_actual_vel_z_copy_mirror = 20;
            link_z_coord_mirror |= 0xff; link_player_handler_state = 14;
            link_incapacitated_timer = 0; link_disable_sprite_damage = 1;
            allow_scroll_z = 1; bitmask_of_dragstate = 0; link_speed_setting = 0; return;
        }
        if ((R14 & 2) == 0 && (R12 & 5) != 0)
        {
            bool skip = link_is_running != 0 && (link_direction_facing & 4) == 0;
            if (!skip || (Features.enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
            { FlagMovingIntoSlopes_X(); if ((link_moving_against_diag_tile & 0xf) != 0) return; }
        }
        link_moving_against_diag_tile = 0;
        if ((bitfield_spike_cactus_tiles & 7) != 0)
        {
            if (((GameCode.Has(CodeDifference.OutdoorSpikesWhileKnockedBack) ? 0 : link_incapacitated_timer) | countdown_for_blink | link_cape_mode) == 0)
            {
                bool hit = link_last_direction_moved_towards == 2 ? (link_x_coord & 4) == 0 : (link_x_coord & 4) != 0;
                if (hit) { link_give_damage = 8; Link_CancelDash(); LinkApplyTileRebound(); return; }
            }
            else R14 = (ushort)(bitfield_spike_cactus_tiles & 7);
        }
        HandlePushingBonkingSnaps_X();
    }

    public static void Link_HandleVelocity()
    {
        if ((submodule_index == 2 && main_module_index == 14) || link_prevent_from_moving != 0)
        {
            link_y_coord_safe_return_lo = (byte)link_y_coord;
            link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
            link_x_coord_safe_return_lo = (byte)link_x_coord;
            link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
            Link_HandleVelocityAndSandDrag(link_x_coord, link_y_coord);
            return;
        }
        if (link_player_handler_state == kPlayerState_Swimming) { HandleSwimStrokeAndSubpixels(); return; }
        byte r0;
        if (link_flag_moving != 0)
        {
            if (link_is_running == 0) { HandleSwimStrokeAndSubpixels(); return; }
            r0 = 24;
        }
        else
        {
            if (link_is_running != 0)
                link_speed_modifier = 0;  // C also asserts link_dash_ctr >= 32
            if ((byte_7E0316 | byte_7E0317) == 0xf) return;
            r0 = link_speed_setting;
            if (draw_water_ripples_or_grass != 0)
                r0 = (byte)(link_speed_setting == 16 ? 22 : link_speed_setting == 12 ? 14 : 12);
        }
        link_actual_vel_x = link_actual_vel_y = 0;
        link_y_page_movement_delta = link_x_page_movement_delta = 0;
        r0 += (byte)(((link_direction & 0xC) != 0 && (link_direction & 3) != 0) ? 1 : 0);
        if (player_near_pit_state != 0)
        {
            if (player_near_pit_state == 3)
                link_speed_modifier = (byte)(link_speed_modifier < 48 ? link_speed_modifier + 8 : 32);
        }
        else if (link_speed_modifier != 0)
        {
            r0 = (byte)((submodule_index == 8 || submodule_index == 16) ? 10 : 2);
            if (link_speed_modifier != 1)
            {
                if (link_speed_modifier < 16) { link_speed_modifier++; r0 = 26; }
                else { link_speed_modifier = 0; link_speed_setting = 0; }
            }
        }
        byte vel = (byte)(link_speed_modifier + kSpeedMod[r0]);
        if (GameHost.Player.LinkPace is var pace && pace != 100 && vel < 128)   // port: a mod's effect on him
            vel = (byte)Math.Clamp(vel * pace / 100, Math.Min((int)vel, 1), Math.Max((int)vel, 64));   // (never past a dash: walls and doors stop no more than that)
        if (link_player_handler_state == kPlayerState_SpinAttacking && GameHost.Player.SpinPace is var spin and > 0 && vel < 128)   // port
            vel = (byte)Math.Clamp(vel * spin / 100, 1, Math.Max((int)vel, 64));
        if ((link_direction & 3) != 0) link_actual_vel_x = (byte)((link_direction & 2) != 0 ? -vel : vel);
        if ((link_direction & 0xC) != 0) link_actual_vel_y = (byte)((link_direction & 8) != 0 ? -vel : vel);
        link_actual_vel_z = 0xff; link_z_coord = 0xffff; link_subpixel_z = 0;
        Link_MovePosition();
    }

    public static void Link_MovePosition()
    {
        ushort x = link_x_coord, y = link_y_coord;
        link_y_coord_safe_return_lo = (byte)link_y_coord;
        link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
        link_x_coord_safe_return_lo = (byte)link_x_coord;
        link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
        if (link_player_handler_state != 10 && player_on_somaria_platform == 2)
        {
            Link_HandleVelocityAndSandDrag(x, y);
            return;
        }
        uint tmp;
        tmp = (uint)(link_subpixel_x + (sbyte)link_actual_vel_x * 16 + link_x_coord * 256);
        link_subpixel_x = (byte)tmp; link_x_coord = (ushort)(tmp >> 8);
        tmp = (uint)(link_subpixel_y + (sbyte)link_actual_vel_y * 16 + link_y_coord * 256);
        link_subpixel_y = (byte)tmp; link_y_coord = (ushort)(tmp >> 8);
        if (link_auxiliary_state != 0)
        {
            tmp = (uint)(link_subpixel_z + (sbyte)link_actual_vel_z * 16 + link_z_coord * 256);
            link_subpixel_z = (byte)tmp; link_z_coord = (ushort)(tmp >> 8);
        }
        Link_HandleMovingFloor();
        Link_ApplyConveyor();
        Link_HandleVelocityAndSandDrag(x, y);
    }

    public static void Link_HandleMovingFloor()
    {
        if (dung_hdr_collision == 0) return;
        if ((byte)link_z_coord != 0 && (byte)link_z_coord != 255) return;
        if ((byte_7E0322 & 3) != 3) return;
        if (link_player_handler_state == 19) return;
        if (dung_floor_y_vel != 0) link_direction |= (byte)(sign8((byte)dung_floor_y_vel) ? 8 : 4);
        if (dung_floor_x_vel != 0) link_direction |= (byte)(sign8((byte)dung_floor_x_vel) ? 2 : 1);
        Link_ApplyMovingFloorVelocity();
    }

    public static void Link_ApplyMovingFloorVelocity()
    {
        link_num_orthogonal_directions = 0;
        link_y_coord = (ushort)(link_y_coord + (short)dung_floor_y_vel);
        link_x_coord = (ushort)(link_x_coord + (short)dung_floor_x_vel);
    }

    public static void Link_ApplyConveyor()
    {
        ReadOnlySpan<byte> kMovePosDirFlag = [8, 4, 2, 1];
        ReadOnlySpan<sbyte> kMovingBeltY = [-8, 8, 0, 0];
        ReadOnlySpan<sbyte> kMovingBeltX = [0, 0, -8, 8];
        if (link_on_conveyor_belt == 0) return;
        if ((byte)link_z_coord != 0 && (byte)link_z_coord != 0xff) return;
        if ((link_grabbing_wall & 1) != 0 || link_player_handler_state == kPlayerState_Hookshot || link_auxiliary_state != 0) return;
        int j = link_on_conveyor_belt - 1;
        if (link_is_running != 0 && link_dash_ctr == 32 && (link_direction & kMovePosDirFlag[j]) != 0)
            return;
        link_num_orthogonal_directions = 0;
        link_direction |= kMovePosDirFlag[j];
        uint t = (uint)(link_y_coord << 8 | Ram.Get_dung_some_subpixel(0));
        t = (uint)(t + (kMovingBeltY[j] << 4));
        Ram.Set_dung_some_subpixel(0, (byte)t);
        link_y_coord = (ushort)(t >> 8);
        t = (uint)(link_x_coord << 8 | Ram.Get_dung_some_subpixel(1));
        t = (uint)(t + (kMovingBeltX[j] << 4));
        Ram.Set_dung_some_subpixel(1, (byte)t);
        link_x_coord = (ushort)(t >> 8);
    }

    public static void Link_HandleMovingAnimation_FullLongEntry()
    {
        if (link_player_handler_state == 4) { Link_HandleMovingAnimationSwimming(); return; }
        ReadOnlySpan<byte> kTab = [8, 4, 2, 1];
        byte r0 = link_direction_last;
        if (r0 == 0) return;
        if (link_flag_moving != 0) r0 = link_some_direction_bits;
        byte y = 0;
        bool do_set = true;
        if (link_cant_change_direction != 0) { do_set = false; }
        else if (link_num_orthogonal_directions == 0) { y = (byte)((r0 & 0xc) != 0 ? 0 : 4); }
        else if (is_standing_in_doorway != 0) { y = (byte)((is_standing_in_doorway * 2) & ~3); }
        else if ((r0 & kTab[link_direction_facing >> 1]) != 0) { do_set = false; }
        else { y = (byte)((r0 & 0xc) != 0 ? 0 : 4); }
        if (do_set)
        {
            if (y != 4) y += (byte)((r0 & 4) != 0 ? 2 : 0);
            else y += (byte)((r0 & 1) != 0 ? 2 : 0);
            link_direction_facing = y;
        }
        Link_HandleMovingAnimation_StartWithDash();
    }

    public static void Link_HandleMovingAnimationSwimming()
    {
        ReadOnlySpan<byte> kTab = [8, 4, 2, 1];
        if (link_some_direction_bits == 0 || link_cant_change_direction != 0) return;
        byte y;
        if (link_num_orthogonal_directions != 0)
        {
            if (is_standing_in_doorway != 0) y = (byte)((is_standing_in_doorway * 2) & ~3);
            else
            {
                if ((link_some_direction_bits & kTab[link_direction_facing >> 1]) != 0) return;
                y = (byte)((link_some_direction_bits & 0xC) != 0 ? 0 : 4);
            }
        }
        else y = (byte)((link_some_direction_bits & 0xC) != 0 ? 0 : 4);
        if (y != 4) y += (byte)((link_some_direction_bits & 4) != 0 ? 2 : 0);
        else y += (byte)((link_some_direction_bits & 1) != 0 ? 2 : 0);
        link_direction_facing = y;
    }

    private static readonly byte[] kMovingAnim_tab2 = { 4, 4, 4, 4, 1, 1, 1, 1, 2, 2, 2, 2, 8, 8, 8, 8 };
    private static readonly byte[] kMovingAnim_tab3 = { 1, 2, 3, 2, 2, 2, 3, 2, 1, 1, 2, 1, 1, 1, 2, 1, 2, 2, 3, 2, 2, 2, 3, 2 };

    public static void Link_HandleMovingAnimation_StartWithDash()
    {  // 87e704
        if (link_is_running != 0)
        {
            Link_HandleMovingAnimation_Dash();
            return;
        }

        byte x = (byte)(link_direction_facing >> 1);
        if (link_speed_setting == 6)
        {
            x += 4;
        }
        else if (link_flag_moving != 0)
        {
            if ((joypad1H_last & kJoypadH_AnyDir) == 0)
            {
                link_animation_steps = 0;
                return;
            }
            x += 4;
        }

        byte[] tab2 = kMovingAnim_tab2, tab3 = kMovingAnim_tab3;

        //bugfix: tempbunny animation steps are wrong due to missing check
        if (link_player_handler_state == 23 || ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 && link_player_handler_state == 28))
        {  // bunny states
            if (link_animation_steps < 4 && player_on_somaria_platform != 2)
            {
                if (++link_counter_var1 >= tab2[x])
                {
                    link_counter_var1 = 0;
                    if (++link_animation_steps == 4)
                        link_animation_steps = 0;
                }
            }
            else
            {
                link_animation_steps = 0;
            }
            return;
        }

        if (submodule_index == 18 || submodule_index == 19)
        {
            x = 12;
        }
        else if (submodule_index != kPlayerState_JumpOffLedgeDiag && (link_state_bits & 0x80) == 0)
        {
            if ((bitmask_of_dragstate & 0x8d) != 0)
            {
                x = 12;
            }
            else if (draw_water_ripples_or_grass == 0 && button_b_frames == 0)
            {
                // else_6
                x = link_animation_steps;
                if (link_speed_setting == 6)
                    x += 8;
                if (link_flag_moving != 0)
                    x += 8;
                if (player_on_somaria_platform == 2)
                    return;
                if (++link_counter_var1 >= tab3[x])
                {
                    link_counter_var1 = 0;
                    if (++link_animation_steps == 9)
                        link_animation_steps = 1;
                }
                return;
            }
        }
        // endif_4

        if (link_animation_steps < 6 && player_on_somaria_platform != 2)
        {
            if (++link_counter_var1 >= tab2[x])
            {
                link_counter_var1 = 0;
                if (++link_animation_steps == 6)
                    link_animation_steps = 0;
            }
        }
        else
        {
            link_animation_steps = 0;
        }
    }

    public static void Link_HandleMovingAnimation_Dash()
    {
        ReadOnlySpan<byte> kDashTab3 = [48, 36, 24, 16, 12, 8, 4];
        ReadOnlySpan<byte> kDashTab4 = [3, 3, 5, 3, 3, 3, 5, 3, 2, 2, 4, 2, 2, 2, 4, 2, 2, 2, 3, 2, 2, 2, 3, 2, 1, 1, 2, 1, 1, 1, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        ReadOnlySpan<byte> kDashTab5 = [1, 2, 2, 2, 2, 2, 2];
        byte t = 6;
        while (link_countdown_for_dash >= kDashTab3[t] && t != 0)
            t--;
        if (button_b_frames < 9 && draw_water_ripples_or_grass == 0)
        {
            if (++link_counter_var1 >= kDashTab4[t * 8])
            {
                link_counter_var1 = 0;
                link_animation_steps++;
                if (link_animation_steps == 9)
                    link_animation_steps = 1;
            }
        }
        else
        {
            if (++link_counter_var1 >= kDashTab5[t])
            {
                link_counter_var1 = 0;
                link_animation_steps++;
                if (link_animation_steps >= 6) link_animation_steps = 0;
            }
        }
    }

    public static void HandleIndoorCameraAndDoors() { if (player_is_indoors != 0) { if (is_standing_in_doorway != 0) HandleDoorTransitions(); else ApplyLinksMovementToCamera(); } }

    public static void HandleDoorTransitions()
    {
        link_x_page_movement_delta = 0;
        link_y_page_movement_delta = 0;
        if ((enhanced_features0 & (uint)Features0.MiscBugFixes) != 0 && !(main_module_index == 7 && submodule_index == 0)) return;
        ushort t;
        if ((link_direction_last & 0xC) != 0 && is_standing_in_doorway == 1)
        {
            if ((link_direction_last & 4) != 0)
            {
                bool pal = GameCode.Has(CodeDifference.DoorPageCountedAlways);
                t = (ushort)(link_y_coord + (pal ? 30 : 28));
                if ((t & 0xfc) == 0 || pal) link_y_page_movement_delta = (byte)((t >> 8) - link_y_coord_safe_return_hi);
            }
            else
            {
                t = (ushort)(link_y_coord - 18);
                link_y_page_movement_delta = (byte)((t >> 8) - link_y_coord_safe_return_hi);
            }
        }
        if ((link_direction_last & 3) != 0 && is_standing_in_doorway == 2)
        {
            if ((link_direction_last & 1) != 0)
            {
                t = (ushort)(link_x_coord + 21);
                if ((t & 0xfc) == 0 || GameCode.Has(CodeDifference.DoorPageCountedAlways)) link_x_page_movement_delta = (byte)((t >> 8) - link_x_coord_safe_return_hi);
            }
            else
            {
                t = (ushort)(link_x_coord - 8);
                link_x_page_movement_delta = (byte)((t >> 8) - link_x_coord_safe_return_hi);
            }
        }
        if (DungBigRoom.Active && !DungBigRoom.DoorwayLeaves(link_x_page_movement_delta, link_y_page_movement_delta))
        {
            ApplyLinksMovementToCamera();   // port: a doorway inside a mod's big room: Link walks through it
            return;
        }
        if ((link_x_page_movement_delta | link_y_page_movement_delta) != 0 && DungBigRoom.GlideBeforeExit())
            return;   // port: a doorway out of a mod's big room: the view first glides inside the part Link leaves from
        if (link_x_page_movement_delta != 0)
        {
            some_animation_timer = 0; link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0;
            if (sign8(link_x_page_movement_delta)) Dungeon.Dung_StartInterRoomTrans_Left_Plus();
            else Dungeon.HandleEdgeTransitionMovementEast_RightBy8();
        }
        else if (link_y_page_movement_delta != 0)
        {
            some_animation_timer = 0; link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0;
            if (sign8(link_y_page_movement_delta)) Dungeon.Dungeon_StartInterRoomTrans_Up();
            else Dungeon.HandleEdgeTransitionMovementSouth_DownBy16();
        }
    }

    public static void ApplyLinksMovementToCamera()
    {
        g_ApplyLinksMovementToCamera_called = true;
        link_y_page_movement_delta = (byte)((link_y_coord >> 8) - link_y_coord_safe_return_hi);
        link_x_page_movement_delta = (byte)((link_x_coord >> 8) - link_x_coord_safe_return_hi);
        if (link_x_page_movement_delta != 0)
        {
            if (sign8(link_x_page_movement_delta)) Dungeon.AdjustQuadrantAndCamera_left();
            else Dungeon.AdjustQuadrantAndCamera_right();
        }
        if (link_y_page_movement_delta != 0)
        {
            if (sign8(link_y_page_movement_delta)) Dungeon.AdjustQuadrantAndCamera_up();
            else Dungeon.AdjustQuadrantAndCamera_down();
        }
    }

    // C: player.c:5495 Link_HandleLiftables - determines action based on tile in front of Link
    private static readonly sbyte[] kGetBestAction_Y = { 6, 24, 12, 12 };
    private static readonly sbyte[] kGetBestAction_X = { 7, 7, -3, 16 };
    private static readonly byte[] kGetBestAction_A = { 0, 1, 0, 0, 2, 1, 2 };
    private static readonly byte[] kGetBestAction_B = { 2, 3, 1, 4, 0, 5, 6 };

    public static byte Link_HandleLiftables()
    {
        tiledetect_pit_tile = 0;
        TileDetect.TileDetect_ResetState();

        int dir = link_direction_facing >> 1;
        ushort y0 = (ushort)((link_y_coord + kGetBestAction_Y[dir]) & tilemap_location_calc_mask);
        ushort y1 = (ushort)((link_y_coord + 20) & tilemap_location_calc_mask);
        ushort x0 = (ushort)(((link_x_coord + kGetBestAction_X[dir]) & tilemap_location_calc_mask) >> 3);
        ushort x1 = (ushort)(((link_x_coord + 8) & tilemap_location_calc_mask) >> 3);

        TileDetect.TileDetection_Execute(x0, y0, 1);
        TileDetect.TileDetection_Execute(x1, y1, 2);

        byte action = (byte)(((R14 | tiledetect_vertical_ledge) & 1) != 0 ? 3 : 2);

        if (player_is_indoors != 0)
        {
            byte a = (byte)Dungeon.Dungeon_CheckForAndIDLiftableTile();
            if (a != 0xff)
            {
                interacting_with_liftable_tile_x1 = kGetBestAction_B[a & 0xf];
            }
            else
            {
                if ((tiledetect_read_something & 1) != 0 && link_direction_facing == 0 && interacting_with_liftable_tile_x2 == 0)
                    action = 4;
                goto getout;
            }
        }
        else
        {
            if ((tiledetect_read_something & 1) == 0)
                goto getout;
            if (link_direction_facing == 0 && interacting_with_liftable_tile_x2 == 0)
            {
                action = 4;
                goto getout;
            }
            interacting_with_liftable_tile_x1 = (byte)(interacting_with_liftable_tile_x2 >> 1);
        }
        bool lifts = kGetBestAction_A[interacting_with_liftable_tile_x1] - link_item_gloves <= 0;
        if (GameHost.Events.OnLifting(link_x_coord + kGetBestAction_X[dir], link_y_coord + kGetBestAction_Y[dir], interacting_with_liftable_tile_x1,
                kGetBestAction_A[interacting_with_liftable_tile_x1], lifts))   // port: mods
            action = 1;
    getout:
        if ((tiledetect_chest & 1) != 0)
            action = 5;
        return action;
    }

    // A press actions
    public static void Link_PerformDesertPrayer()
    {
        submodule_index = 5;
        saved_module_for_menu = main_module_index;
        main_module_index = 14;
        flag_unk1 = 1;
        some_animation_timer = 22;
        some_animation_timer_steps = 0;
        link_state_bits = 2;
        link_cant_change_direction |= 1;
        link_animation_steps = 0;
        link_direction &= unchecked((byte)~0xf);
        sound_effect_ambient = 17;
        music_control = 242;
    }
    public static void Link_PerformThrow()
    {
        if ((flag_is_sprite_to_pick_up | flag_is_ancilla_to_pick_up) == 0)
        {
            Link_ResetSwordAndItemUsage();
            bitfield_for_a_button = 0;
            int i = 15;
            while (sprite_state[i] != 0)
            {
                if (--i < 0)
                    return;
            }

            if (interacting_with_liftable_tile_x1 == 5 || interacting_with_liftable_tile_x1 == 6)
            {
                player_handler_timer = 1;
                (s_liftX, s_liftY) = (link_x_coord, link_y_coord);
            }
            else
            {
                Point16U pt = default;
                byte attr = (player_is_indoors != 0) ? Dungeon.Dungeon_LiftAndReplaceLiftable(ref pt) : Overworld.Overworld_HandleLiftableTiles(ref pt);

                i = 8;
                while (kLink_Lift_tab[i] != attr)
                {
                    if (--i < 0)
                        return;
                }

                flag_is_sprite_to_pick_up = 1;
                Sprite.Sprite_SpawnThrowableTerrain((byte)i, pt.x, pt.y);
                filtered_joypad_L &= unchecked((byte)~0x80);  // ~kJoypadL_A
                player_handler_timer = 0;
            }
        }
        else
        {
            player_handler_timer = 0;
        }

        button_mask_b_y = 0; some_animation_timer = 6; link_picking_throw_state = 1; link_state_bits = 0x80;
        some_animation_timer_steps = 0; link_speed_setting = 12; link_animation_steps = 0; link_direction &= 0xf0; link_cant_change_direction |= 1;
    }

    public static void Link_APress_LiftCarryThrow()
    {
        if (link_state_bits == 0) return;
        if ((link_picking_throw_state & 2) != 0 && some_animation_timer >= 5) some_animation_timer = 5;
        if (link_picking_throw_state != 0) HaltLinkWhenUsingItems();
        if ((link_picking_throw_state & 1) != 0) { link_animation_steps = 0; link_counter_var1 = 0; link_direction &= 0xF0; }
        if (--some_animation_timer != 0) return;
        if ((link_picking_throw_state & 2) != 0) { link_state_bits = 0; bitmask_of_dragstate = 0; link_speed_setting = 0; if (link_player_handler_state == 24) link_player_handler_state = 0; }
        else
        {
            if (player_handler_timer != 0)
            {
                if (player_handler_timer + 1 != 9)
                {
                    player_handler_timer++;
                    some_animation_timer = kLiftTab0[player_handler_timer];
                    some_animation_timer_steps = kLiftTab1[player_handler_timer];
                    if (player_handler_timer == 6)
                    {
                        dung_secrets_unk1 = (ushort)(dung_secrets_unk1 & 0xff00);  // BYTE(dung_secrets_unk1) = 0
                        Point16U pt = default;
                        byte what = LiftBigThing(ref pt);
                        if (GameHost.PortAdditions && (what & 0xf8) != 0x50)
                        {
                            // port: nothing to lift there any more: he lets go (the C takes a thing past its tables)
                            link_state_bits = 0; link_picking_throw_state = 0; link_speed_setting = 0; player_handler_timer = 0;
                            link_cant_change_direction &= 0xFE;
                            return;
                        }
                        link_player_handler_state = 24;
                        flag_is_sprite_to_pick_up = 1;
                        Sprite.Sprite_SpawnThrowableTerrain((byte)((what & 0xf) + 1), pt.x, pt.y);
                        filtered_joypad_L &= unchecked((byte)~0x80);  // ~kJoypadL_A
                    }
                    return;
                }
            }
            else
            {
                // fix OOB read triggered when lifting for too long
                if (some_animation_timer_steps >= kLiftTab2.Length - 1)
                    return;
                some_animation_timer = kLiftTab2[++some_animation_timer_steps];
                if (some_animation_timer_steps != 3)
                    return;
            }
        }
        // stop animation
        link_picking_throw_state = 0; link_cant_change_direction &= 0xFE;
    }
    // port: where Link took hold of a big rock. In the C he cannot move before it is off the ground, where the game looks
    // for it again; a mod may move him meanwhile (a wind that pushes him): it is then looked for from here.
    private static ushort s_liftX, s_liftY;
    private static byte LiftBigThing(ref Point16U pt)
    {
        byte what = (player_is_indoors != 0) ? Dungeon.Dungeon_LiftAndReplaceLiftable(ref pt) : Overworld.Overworld_HandleLiftableTiles(ref pt);
        if (!GameHost.PortAdditions || (what & 0xf8) == 0x50)
            return what;
        var (x, y) = (link_x_coord, link_y_coord);
        (link_x_coord, link_y_coord) = (s_liftX, s_liftY);
        what = (player_is_indoors != 0) ? Dungeon.Dungeon_LiftAndReplaceLiftable(ref pt) : Overworld.Overworld_HandleLiftableTiles(ref pt);
        (link_x_coord, link_y_coord) = (x, y);
        return what;
    }
    static readonly byte[] kLiftTab0 = { 8, 24, 8, 24, 8, 32, 6, 8, 13, 13 };
    static readonly byte[] kLiftTab1 = { 0, 1, 0, 1, 0, 1, 0, 1, 2, 3 };
    static readonly byte[] kLiftTab2 = { 6, 7, 7, 5, 10, 0, 23, 0, 18, 0, 18, 0, 8, 0, 8, 0, 254, 255, 17, 0,
        0x54, 0x52, 0x50, 0xFF, 0x51, 0x53, 0x55, 0x56, 0x57 };

    public static void Link_PerformDash()
    {
        if (player_on_somaria_platform != 0 || (flag_is_sprite_to_pick_up | flag_is_ancilla_to_pick_up) != 0 || (link_state_bits & 0x80) != 0) return;
        LinkByCode.DashBegins();   // port
        bitfield_for_a_button = 0; link_countdown_for_dash = 29; link_dash_ctr = 64;
        link_player_handler_state = kPlayerState_StartDash; link_is_running = 1;
        button_mask_b_y &= 0x80; link_state_bits = 0; link_item_in_hand = 0; bitmask_of_dragstate = 0; link_moving_against_diag_tile = 0;
        if (follower_indicator == (byte)kTagalongArr1[follower_indicator])
        {
            // C: printf("Warning: Write to CART!\n");
            link_speed_setting = 0;
            timer_tagalong_reacquire = 64;
        }
    }

    public static void Link_PerformGrab()
    {
        if ((button_mask_b_y & 0x80) != 0 && button_b_frames >= 9) return;
        link_grabbing_wall = 1; link_cant_change_direction |= 1; link_animation_steps = 0;
        some_animation_timer_steps = 0; some_animation_timer = 0; link_var30d = 0;
    }

    public static void Link_APress_PullObject()
    {
        link_direction &= 0xF0;
        if ((kGrabWallDirs[link_direction_facing >> 1] & joypad1H_last) == 0)
        {
            link_var30d = 0;
            some_animation_timer_steps = kGrabWall_AnimSteps[link_var30d]; some_animation_timer = kGrabWall_AnimTimer[link_var30d];
        }
        else if (sign8(--some_animation_timer))
        {
            link_var30d = (byte)(link_var30d + 1 == 7 ? 1 : link_var30d + 1);
            some_animation_timer_steps = kGrabWall_AnimSteps[link_var30d]; some_animation_timer = kGrabWall_AnimTimer[link_var30d];
        }
        if ((joypad1L_last & kJoypadL_A) == 0) { link_var30d = 0; some_animation_timer_steps = 0; link_grabbing_wall = 0; bitfield_for_a_button = 0; link_cant_change_direction &= 0xFE; }
    }

    public static void Link_PerformStatueDrag()
    {
        link_grabbing_wall = 2; link_cant_change_direction |= 1; link_animation_steps = 0;
        some_animation_timer_steps = 0; some_animation_timer = kGrabWall_AnimTimer[0]; link_var30d = 0;
    }

    public static void Link_APress_StatueDrag()
    {
        link_speed_setting = 20;
        if ((joypad1H_last & kGrabWallDirs[link_direction_facing >> 1]) == 0) { link_direction = 0; link_x_vel = link_y_vel = 0; link_animation_steps = 0; link_var30d = 0; }
        else
        {
            link_direction = (byte)(joypad1H_last & kGrabWallDirs[link_direction_facing >> 1]);
            if (sign8(--some_animation_timer)) link_var30d = (byte)(link_var30d + 1 == 7 ? 1 : link_var30d + 1);
            else goto skip_set;
        }
        some_animation_timer_steps = kGrabWall_AnimSteps[link_var30d]; some_animation_timer = kGrabWall_AnimTimer[link_var30d];
    skip_set:
        if ((joypad1L_last & kJoypadL_A) == 0)
        {
            link_speed_setting = 0; link_is_near_moveable_statue = 0; link_var30d = 0;
            some_animation_timer_steps = 0; link_grabbing_wall = 0; bitfield_for_a_button = 0; link_cant_change_direction &= 0xFE;
        }
    }

    public static void Link_PerformRupeePull()
    {
        if (link_direction_facing != 0) return;
        Link_ResetProperties_A(); link_grabbing_wall = 2; link_cant_change_direction |= 2;
        link_animation_steps = 0; some_animation_timer_steps = 0; some_animation_timer = kGrabWall_AnimTimer[0]; link_var30d = 0;
        link_player_handler_state = kPlayerState_PullForRupees; link_actual_vel_y = 0; link_actual_vel_x = 0; button_mask_b_y = 0;
    }

    // C: player.c:3785
    public static void Link_PerformRead()
    {
        if (player_is_indoors != 0)
            dialogue_message_index = Dungeon.Dungeon_GetTeleMsg(dungeon_room_index);
        else
            dialogue_message_index = (ushort)(GameHost.Story.WorldStep() < 2 && !ParallelWorlds.On ? 0x3A : GameHost.World.SignMessage(overworld_screen_index, Overworld.Overworld_GetSignText(overworld_screen_index)));   // port: a mod may choose
        Misc.Main_ShowTextMessage(); bitfield_for_a_button = 0;
    }

    // C: player.c:3795
    private static byte[] kReceiveItemAlternates => VersionTables.Bytes("kReceiveItemAlternates", kReceiveItemAlternates_Own);
    private static readonly byte[] kReceiveItemAlternates_Own = { 255,255,255,255,255,255,255,255,255,255,255,255,68,255,255,255,255,255,53,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,70,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255,255 };
    public static void Link_PerformOpenChest()
    {
        if (ItemReceipts.LeftOn()) item_receipt_method = 0;   // port: a receipt left on does not keep the chests shut
        if (link_direction_facing != 0 || item_receipt_method != 0 || link_auxiliary_state != 0) return;
        bitfield_for_a_button = 0;
        int chest_position = -1;
        byte item = Dungeon.OpenChestForItem((byte)index_of_interacting_tile, ref chest_position);
        if (sign8(item)) { item_receipt_method = 0; return; }
        item_receipt_method = 1;
        byte alt = kReceiveItemAlternates[item];
        if (alt != 0xff)
        {
            ushort ram_addr = Misc.kMemoryLocationToGiveItemTo[item];
            if (Ram.g_ram[ram_addr] != 0) item = alt;
        }
        Link_ReceiveItem(item, chest_position);
    }
    public static bool Link_CheckNewAPress() { if ((bitfield_for_a_button & 0x80) != 0 || link_incapacitated_timer != 0 || (filtered_joypad_L & kJoypadL_A) == 0) return false; bitfield_for_a_button |= 0x80; return true; }
    public static bool Link_HandleToss() { if ((bitfield_for_a_button & 0x80) == 0 || (filtered_joypad_L & kJoypadL_A) == 0 || (link_picking_throw_state & 1) != 0) return false; link_var30d = 0; link_var30e = 0; some_animation_timer_steps = 0; bitfield_for_a_button = 0; link_cant_change_direction &= 0xFE; return true; }
    public static void Link_ReceiveItem(byte item, int chest_position)
    {  // 8799ad
        if (item is 0x22 or 0x23 && (enhanced_features0 & Features.kFeatures0_MailsInOrder) != 0)
            item = (byte)(link_armor == 0 ? 0x22 : 0x23);   // port: the Blue Mail first, then the Red Mail
        byte given = GameHost.ItemFlow.ItemToGive(item);   // port: mods may give another item
        HeldItem.BossHeartReplaced = item == 0x3e && given != 0x3e;
        item = given;
        BegunAgain.Received(item);
        GameHost.Events.OnItemReceived(item);   // port: modding events (null in the original game)
        if (link_auxiliary_state != 0)
        {
            link_auxiliary_state = 0;
            link_incapacitated_timer = 0;
            countdown_for_blink = 0;
            link_state_bits = 0;
        }
        link_receiveitem_index = item;
        if (item == 0x3e)
            Misc.Ancilla_Sfx3_Near(0x2e);
        link_receiveitem_var1 = 0x60;
        if (item_receipt_method == 0 || item_receipt_method == 3)
        {
            link_state_bits = 0;
            button_mask_b_y = 0;
            bitfield_for_a_button = 0;
            button_b_frames = 0;
            link_speed_setting = 0;
            link_cant_change_direction = 0;
            link_item_in_hand = 0;
            link_position_mode = 0;
            player_handler_timer = 0;
            link_player_handler_state = kPlayerState_HoldUpItem;
            link_pose_for_item = 1;
            link_disable_sprite_damage = 1;
            if (item == 0x20)
                link_pose_for_item = 2;
        }
        Misc.AncillaAdd_ItemReceipt(0x22, 4, chest_position);
        if (item != 0x20 && item != 0x37 && item != 0x38 && item != 0x39)
            Hud.Hud_RefreshIcon();
        Link_CancelDash();
    }
    public static void Link_TuckIntoBed() { link_y_coord = 0x215a; link_x_coord = 0x940; link_player_handler_state = kPlayerState_AsleepInBed; player_sleep_in_bed_state = 0; link_pose_during_opening = 0; link_countdown_for_dash = 3; Ancilla.AncillaAdd_Blanket(0x20); }

    // Initialize/Reset
    public static void Link_Initialize()
    {
        link_direction_facing = 2; link_direction_last = 0; link_item_in_hand = 0; link_position_mode = 0;
        link_debug_value_1 = 0; link_debug_value_2 = 0; link_var30d = 0; link_var30e = 0;
        some_animation_timer_steps = 0; link_is_transforming = 0; bitfield_for_a_button = 0;
        button_mask_b_y &= 0xBF; link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0;
        Link_ResetSwimmingState(); link_cant_change_direction &= 0xFE; link_z_coord &= 0xff;
        link_auxiliary_state = 0; link_incapacitated_timer = 0; countdown_for_blink = 0;
        link_electrocute_on_touch = 0; link_pose_for_item = 0; link_cape_mode = 0;
        Link_ForceUnequipCape_quietly(); Link_ResetSwordAndItemUsage();
        link_disable_sprite_damage = 0; player_handler_timer = 0; link_direction &= 0xF0;
        player_on_somaria_platform = 0; link_spin_attack_step_counter = 0;

        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
        {
            about_to_jump_off_ledge = 0;
            link_is_near_moveable_statue = 0;
            link_on_conveyor_belt = 0;
            link_flag_moving = 0;
            bg1_y_offset = bg1_x_offset = 0;
            if (!GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) && GameHost.IsBunnyWorld(savegame_is_darkworld != 0))
            {
                link_player_handler_state = kPlayerState_PermaBunny;
                link_is_bunny = 1;
                link_is_bunny_mirror = 1;
                LoadGfx.LoadGearPalettes_bunny();
            }
        }
    }

    public static void Link_ResetProperties_A()
    {
        link_direction_last = 0; link_direction = 0; link_flag_moving = 0; Link_ResetSwimmingState();
        link_is_transforming = 0; countdown_for_blink = 0; ancilla_arr24[0] = 0; link_is_bunny = 0; link_is_bunny_mirror = 0;
        Ram.g_ram[0x3F5] = 0; // BYTE(link_timer_tempbunny) = 0
        link_need_for_poof_for_transform = 0;
        is_archer_or_shovel_game = 0;
        link_need_for_pullforrupees_sprite = 0;
        Ram.g_ram[0x3FA] = 0; // BYTE(bit9_of_xcoord) = 0
        link_something_with_hookshot = 0;
        link_give_damage = 0;
        link_spin_offsets = 0;
        tagalong_event_flags = 0;
        link_want_make_noise_when_dashed = 0;
        Ram.g_ram[0x2EA] = 0; // BYTE(tiledetect_tile_type) = 0
        item_receipt_method = 0;
        link_triggered_by_whirlpool_sprite = 0; Link_ResetProperties_B();
    }

    public static void Link_ResetProperties_B()
    {
        player_on_somaria_platform = 0; link_spin_attack_step_counter = 0; fallhole_var1 = 0;
        flag_is_sprite_to_pick_up_cached = 0; bitmask_of_dragstate = 0; link_this_controls_sprite_oam = 0;
        player_near_pit_state = 0; Link_ResetProperties_C();
    }

    public static void Link_ResetProperties_C()
    {
        if ((enhanced_features0 & (uint)Features0.MiscBugFixes) != 0) flag_custom_spell_anim_active = 0;
        tile_action_index = 0; state_for_spin_attack = 0; step_counter_for_spin_attack = 0;
        tile_coll_flag = 0; link_force_hold_sword_up = 0; link_sword_delay_timer = 0; tiledetect_misc_tiles = 0;
        link_item_in_hand = 0; link_position_mode = 0; link_debug_value_1 = 0; link_debug_value_2 = 0;
        link_var30d = 0; link_var30e = 0; some_animation_timer_steps = 0; bitfield_for_a_button = 0;
        button_mask_b_y = 0; button_b_frames = 0; link_state_bits = 0; link_picking_throw_state = 0;
        link_grabbing_wall = 0; link_cant_change_direction = 0; link_auxiliary_state = 0;
        link_incapacitated_timer = 0; link_electrocute_on_touch = 0; link_pose_for_item = 0; link_cape_mode = 0;
        Link_ResetSwordAndItemUsage(); link_disable_sprite_damage = 0; player_handler_timer = 0;
        related_to_hookshot = 0; flag_is_ancilla_to_pick_up = 0; flag_is_sprite_to_pick_up = 0;
        link_need_for_pullforrupees_sprite = 0; link_is_near_moveable_statue = 0;
    }

    public static bool Link_CheckForEdgeScreenTransition()
    {
        byte st = link_player_handler_state;
        if (st == 3 || st == 8 || st == 9 || st == 10 || link_incapacitated_timer == 0) return false;
        link_actual_vel_x = link_actual_vel_y = 0; link_recoilmode_timer = 3;
        link_x_coord = link_x_coord_prev; link_y_coord = link_y_coord_prev; return true;
    }

    public static void CacheCameraPropertiesIfOutdoors() { if (player_is_indoors == 0) OwWalls.Without(CacheCameraProperties); }   // port: OwWalls: the game's own camera
    public static void HandleFollowersAfterMirroring()
    {
        TileDetect.TileDetect_MainHandler(0);
        link_animation_steps = 0;
        if (follower_indicator == 12 || follower_indicator == 13)
        {
            if (follower_indicator == 13)
            {
                super_bomb_indicator_unk2 = 0xfe;
                super_bomb_indicator_unk1 = 0;
            }
            if (follower_dropped != 0)
            {
                follower_dropped = 0;
                follower_indicator = 0;
            }
        }
        else if (follower_indicator == 9 || follower_indicator == 10)
        {
            follower_indicator = 0;
        }
        else if (follower_indicator == 7 || follower_indicator == 8)
        {
            follower_indicator = (byte)(follower_indicator ^ (7 ^ 8));
            LoadGfx.LoadFollowerGraphics();
            Ancilla.AncillaAdd_DwarfPoof(0x40, 4);
        }

        if (!GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0))
        {
            Ancilla.AncillaAdd_BunnyPoof(0x23, 4);
            Link_ForceUnequipCape_quietly();
            link_bunny_transform_timer = 0;
        }
        else if (link_cape_mode != 0)
        {
            Link_ForceUnequipCape();
            link_bunny_transform_timer = 0;
        }
    }
    public static void Link_ItemReset_FromOverworldThings() { some_animation_timer_steps = 0; bitfield_for_a_button = 0; link_state_bits = 0; link_picking_throw_state = 0; link_grabbing_wall = 0; link_cant_change_direction &= 0xFE; }
    public static void Link_ResetStateAfterDamagingPit() { Link_ResetSwimmingState(); link_player_handler_state = (link_is_bunny != 0 && !GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0)) ? kPlayerState_PermaBunny : kPlayerState_Ground; link_direction_last = link_some_direction_bits; link_is_in_deep_water = 0; link_disable_sprite_damage = 0; link_this_controls_sprite_oam = 0; player_near_pit_state = 0; }
    // C: player.c:1575 - Full pit landing logic
    public static void HandleDungeonLandingFromPit()
    {
        PlayerOam.LinkOam_Main();
        link_x_coord_prev = link_x_coord;
        link_y_coord_prev = link_y_coord;
        if (submodule_index == 7)
            link_visibility_status = 0;
        if ((frame_counter & 3) == 0 && ++link_this_controls_sprite_oam == 10)
            link_this_controls_sprite_oam = 6;
        link_direction = 4;
        Link_HandleVelocity();
        // Check if Link has landed (y reached target)
        ushort target = Ram.Get_tiledetect_which_y_pos(0);
        if ((short)link_y_coord < 0 && (short)target >= 0)
        {
            if ((short)(target - link_y_coord) >= 0)
                return;
        }
        else
        {
            if (target >= link_y_coord)
                return;
        }
        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
        {
            about_to_jump_off_ledge = 0;
        }
        link_y_coord = target;
        link_animation_steps = 0;
        link_speed_modifier = 0;
        link_this_controls_sprite_oam = 0;
        player_near_pit_state = 0;
        link_speed_setting = 0;
        subsubmodule_index = 0;
        submodule_index = 0;
        link_disable_sprite_damage = 0;
        if (follower_indicator != 0 && follower_indicator != 3)
        {
            tagalong_var5 = 0;
            if (follower_indicator == 13)
            {
                follower_indicator = 0;
                super_bomb_indicator_unk2 = 0;
                super_bomb_indicator_unk1 = 0;
                follower_dropped = 0;
            }
            else
            {
                Tagalong.Follower_Initialize();
            }
        }
        TileDetect.TileDetect_MainHandler(0);
        if ((tiledetect_shallow_water & 1) != 0)
            Misc.Ancilla_Sfx2_Near(0x24);
        TileDetect.Player_TileDetectNearby();
        if ((sound_effect_1 & 0x3f) != 0x24)
            Misc.Ancilla_Sfx2_Near(0x21);
        if (dung_hdr_collision_2 == 2 && (tiledetect_water_staircase & 0xf) != 0)
            byte_7E0322 = 3;
        if ((tiledetect_deepwater & 0xf) == 0xf)
        {
            link_is_in_deep_water = 1;
            link_some_direction_bits = link_direction_last;
            Link_ResetSwimmingState();
            link_is_on_lower_level = 1;
            Ancilla.AncillaAdd_Splash(0x15, 1);
            link_player_handler_state = kPlayerState_Swimming;
            Link_ForceUnequipCape_quietly();
            link_state_bits = 0;
            link_picking_throw_state = 0;
            link_grabbing_wall = 0;
            link_speed_setting = 0;
        }
        else
        {
            link_player_handler_state = (byte)((tiledetect_pit_tile & 0xf) != 0 ? kPlayerState_FallingIntoHole : kPlayerState_Ground);
        }
    }
    public static void DungeonPitDoDamage() { submodule_index = (byte)(main_module_index == 18 && GameFaults.Corrected(GameFaults.PitAfterDeath) ? 0 : 20); byte fall = GameHost.Player.DamageFromFall(8);   // port: mods
        if (ExtStats.On) { link_health_current = ExtStats.Damage(fall); return; }   // port: Link's counters past the game's limits (mods)
        link_health_current -= fall; if (link_health_current >= 0xa8) link_health_current = 0; }
    public static void HandleLayerOfDestination() { link_is_on_lower_level_mirror = (byte)(dung_hdr_hole_teleporter_plane >= 1 ? 1 : 0); link_is_on_lower_level = (byte)(dung_hdr_hole_teleporter_plane >= 2 ? 1 : 0); }
    public static void ResetSomeThingsAfterDeath(byte a)
    {  // 8bffbf
        link_is_in_deep_water = 0;
        link_speed_setting = a;
        link_on_conveyor_belt = 0;
        byte_7E0322 = 0;
        flag_is_link_immobilized = 0;
        palette_swap_flag = 0;
        player_unk1 = 0;
        link_give_damage = 0;
        link_actual_vel_y = 0;
        link_actual_vel_x = 0;
        link_actual_vel_z = 0;
        Ram.g_ram[0x24] = 0;  // BYTE(link_z_coord)
        draw_water_ripples_or_grass = 0;
        byte_7E0316 = 0;
        countdown_for_blink = 0;
        link_player_handler_state = 0;
        link_visibility_status = 0;
        Ancilla.Ancilla_TerminateSelectInteractives(0);
        Link_ResetProperties_A();
    }

    public static void DoSwordInteractionWithTiles_Mirror()
    {
        if (player_is_indoors != 0)
        {
            if (flag_block_link_menu != 0)
                return;
            if (ParallelWorlds.On && ParallelWorlds.MirrorRefusedIndoors())   // (02:A1B1, 07:FDB0)
            {
                sound_effect_1 = 60;
                return;
            }
            Dungeon.Mirror_SaveRoomData();
            if (sound_effect_1 != 60 || GameCode.Has(CodeDifference.MirrorBlockErase))
            {
                Set_index_of_changable_dungeon_objs(0, 0);
                Set_index_of_changable_dungeon_objs(1, 0);
            }
        }
        else if (main_module_index != 11)
        {
            last_light_vs_dark_world = (byte)(overworld_screen_index & 0x40);
            if (!GameHost.InHomeWorld(overworld_screen_index))   // port: inverted, from the light world
            {
                bird_travel_y_lo[15] = (byte)link_y_coord;
                bird_travel_y_hi[15] = (byte)(link_y_coord >> 8);
                bird_travel_x_lo[15] = (byte)link_x_coord;
                bird_travel_x_hi[15] = (byte)(link_x_coord >> 8);
            }
            submodule_index = 35;
            link_need_for_pullforrupees_sprite = 0;
            link_triggered_by_whirlpool_sprite = 1;
            subsubmodule_index = 0;
            link_actual_vel_x = link_actual_vel_y = 0;
            link_player_handler_state = kPlayerState_Mirror;
        }
    }
    public static void LinkState_CrossingWorlds_Impl()
    {
        Link_ResetProperties_B();
        TileDetect.TileCheckForMirrorBonk();

        bool doMirror = false;
        byte t = (byte)(R12 | R14);
        if ((overworld_screen_index & 0x40) != last_light_vs_dark_world && ((t & 0xc) != 0 && BitSum4(t) >= 2 || GameHost.World.MirrorBonksAt(link_x_coord, link_y_coord)))
            doMirror = true;

        if (!doMirror && BitSum4((byte)tiledetect_deepwater) >= 2)
        {
            if (link_item_flippers != 0)
            {
                link_is_in_deep_water = 1;
                link_some_direction_bits = link_direction_last;
                Link_ResetSwimmingState();
                link_player_handler_state = kPlayerState_Swimming;
                Link_ForceUnequipCape_quietly();
                link_speed_setting = 0;
                return;
            }
            if ((overworld_screen_index & 0x40) != last_light_vs_dark_world)
                doMirror = true;
            else
                CheckAbilityToSwim();
        }

        if (doMirror)
        {
            submodule_index = 44;
            link_need_for_pullforrupees_sprite = 0;
            link_triggered_by_whirlpool_sprite = 1;
            subsubmodule_index = 0;
            link_actual_vel_x = link_actual_vel_y = 0;
            link_player_handler_state = kPlayerState_Mirror;
            return;
        }

        if (link_is_in_deep_water != 0)
        {
            link_is_in_deep_water = 0;
            link_direction_last = link_some_direction_bits;
        }

        link_countdown_for_dash = 0;
        link_is_running = 0;
        link_speed_setting = 0;
        button_mask_b_y = 0;
        button_b_frames = 0;
        link_cant_change_direction = 0;
        swimcoll_var5[0] &= unchecked((ushort)~0xff);
        link_actual_vel_y = 0;

        if ((overworld_screen_index & 0x40) != last_light_vs_dark_world)
            num_memorized_tiles = 0;

        link_player_handler_state = (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) || !GameHost.IsBunnyWorld((overworld_screen_index & 0x40) != 0)) ? kPlayerState_Ground : kPlayerState_PermaBunny;
    }
    public static void SomariaBlock_HandlePlayerInteraction(int k)
    {
        cur_object_index = (byte)k;
        if (Get_ancilla_G(k) != 0)
            return;

        if (Get_ancilla_H(k) == 0)
        {
            if (link_auxiliary_state != 0 || (link_state_bits & 1) != 0 || (ancilla_z[k] != 0 && ancilla_z[k] != 0xff) || Get_ancilla_K(k) != 0 || Get_ancilla_L(k) != 0)
                return;
            if ((joypad1H_last & kJoypadH_AnyDir) == 0)
            {
                Set_ancilla_arr3(k, 0);
                bitmask_of_dragstate = 0;
                Set_ancilla_A(k, 255);
                if (link_is_running == 0) { link_speed_setting = 0; return; }
            }
            else if ((joypad1H_last & kJoypadH_AnyDir) == Get_ancilla_arr3(k))
            {
                if (link_speed_setting == 18)
                    bitmask_of_dragstate |= 0x81;
            }
            else
            {
                Set_ancilla_arr3(k, (byte)(joypad1H_last & kJoypadH_AnyDir));
                link_speed_setting = 0;
            }

            if (!Ancilla.Ancilla_CheckLinkCollision(k, 4) || ancilla_floor[k] != link_is_on_lower_level)
                return;

            if (link_is_running == 0 || link_dash_ctr == 64)
            {
                byte t;
                ancilla_x_vel[k] = 0;
                ancilla_y_vel[k] = 0;
                Set_ancilla_arr3(k, t = (byte)(joypad1H_last & kJoypadH_AnyDir));
                if ((t & 3) != 0)
                {
                    ancilla_x_vel[k] = (byte)((t & 1) != 0 ? 16 : -16);
                    Set_ancilla_dir(k, (byte)((t & 1) != 0 ? 3 : 2));
                }
                else
                {
                    ancilla_y_vel[k] = (byte)((t & 8) != 0 ? -16 : 16);
                    Set_ancilla_dir(k, (byte)((t & 8) != 0 ? 0 : 1));
                }
                if (link_actual_vel_y == 0 || link_actual_vel_x == 0)
                {
                    if (!Ancilla.Ancilla_CheckTileCollision_Class2(k))
                    {
                        Ancilla.Ancilla_MoveY(k);
                        Ancilla.Ancilla_MoveX(k);
                        // C: !(link_state_bits & 0x80) && !(++ancilla_A[k] & 7): the counter only moves when the first operand holds
                        if ((link_state_bits & 0x80) == 0 && (++ancilla_A[k] & 7) == 0)
                            Ancilla.Ancilla_Sfx2_Pan(k, 0x22);
                    }
                    bitmask_of_dragstate = 0x81;
                    link_speed_setting = 0x12;
                }
                Sprite.Sprite_NullifyHookshotDrag();
                return;
            }
            ReadOnlySpan<sbyte> kSomarianBlock_Yvel = [-40, 40, 0, 0];
            ReadOnlySpan<sbyte> kSomarianBlock_Xvel = [0, 0, -40, 40];
            if (flag_is_ancilla_to_pick_up == k + 1)
                flag_is_ancilla_to_pick_up = 0;
            Link_CancelDash();
            Ancilla.Ancilla_Sfx3_Pan(k, 0x32);
            int j = link_direction_facing >> 1;
            Set_ancilla_dir(k, (byte)j);
            ancilla_y_vel[k] = (byte)kSomarianBlock_Yvel[j];
            ancilla_x_vel[k] = (byte)kSomarianBlock_Xvel[j];
            Set_ancilla_z_vel(k, 48);
            Set_ancilla_H(k, 1);
            ancilla_z[k] = 0;
        }

        Set_ancilla_z_vel(k, (byte)(Get_ancilla_z_vel(k) - 2));
        Ancilla.Ancilla_MoveY(k);
        Ancilla.Ancilla_MoveX(k);
        Ancilla.Ancilla_MoveZ(k);
        if (ancilla_z[k] != 0 && ancilla_z[k] < 252)
            return;

        Ancilla.Ancilla_Sfx2_Pan(k, 0x21);
        ancilla_z[k] = 0;
        int jj = Get_ancilla_H(k);
        Set_ancilla_H(k, (byte)(jj + 1));
        if (jj == 3)
        {
            Set_ancilla_arr4(k, 0);
            Set_ancilla_H(k, 0);
        }
        else
        {
            ReadOnlySpan<sbyte> kSomarianBlock_Zvel = [48, 24, 16, 8];
            Set_ancilla_z_vel(k, (byte)kSomarianBlock_Zvel[jj - 1]);
            ancilla_y_vel[k] = (byte)((sbyte)ancilla_y_vel[k] / 2);
            ancilla_x_vel[k] = (byte)((sbyte)ancilla_x_vel[k] / 2);
        }
    }
    public static void Gravestone_Move(int k)
    {
        if (submodule_index != 0)
            return;
        ancilla_y_vel[k] = unchecked((byte)-8);
        Ancilla.Ancilla_MoveY(k);

        bool byMod = ancilla_U[k] != 0;   // port: pushed by a mod (Ancilla.PushGrave), 0 for Link's
        if (!byMod)
            Gravestone_ActAsBarrier(k);
        ushort y_target = (ushort)(Get_ancilla_B(k) << 8 | Get_ancilla_A(k));
        ushort y_cur = Ancilla.Ancilla_GetY(k);

        if (y_cur >= y_target)
            return;

        ancilla_type[k] = 0;
        link_something_with_hookshot = 0;
        if (!byMod)
            bitmask_of_dragstate &= unchecked((byte)~4);
        // BYTE(scratch_0) = door_debris_y byte at k, HIBYTE(scratch_0) = door_debris_x byte at k
        scratch_0 = (ushort)(Ram.g_ram[door_debris_y_offset + k] | (Ram.g_ram[door_debris_x_offset + k] << 8));
        big_rock_starting_address = scratch_0;

        door_open_closed_counter = big_rock_starting_address == 0x532 ? (ushort)0x48 :
            big_rock_starting_address == 0x488 ? (ushort)0x60 : (ushort)0x40;
        Overworld.Overworld_DoMapUpdate32x32_B();
    }
    public static void Gravestone_ActAsBarrier(int k)
    {
        ushort x = Ancilla.Ancilla_GetX(k);
        ushort y = Ancilla.Ancilla_GetY(k);
        ushort r4 = (ushort)(y + 0x18);
        ushort r6 = (ushort)(x + 0x20);
        ushort lx = (ushort)(link_x_coord + 8);
        ushort ly = (ushort)(link_y_coord + 8);
        if (ly >= y && ly < r4 && lx >= x && lx < r6)
        {
            ushort r10 = (ushort)Math.Abs((short)(ly - r4));
            link_y_coord = (ushort)(link_y_coord + r10);
            link_y_vel = (byte)(link_y_vel + r10);
            bitmask_of_dragstate |= 4;
        }
        if (link_direction_facing != 0)
            link_direction_facing &= unchecked((byte)~4);
    }
    public static void SpawnHammerWaterSplash()
    {
        ReadOnlySpan<sbyte> kItem_Hammer_SpawnWater_X = [0, 12, -8, 24];
        ReadOnlySpan<sbyte> kItem_Hammer_SpawnWater_Y = [8, 32, 24, 24];
        if ((submodule_index | flag_is_link_immobilized | flag_unk1) != 0)
            return;
        int i = link_direction_facing >> 1;
        ushort x = (ushort)(link_x_coord + kItem_Hammer_SpawnWater_X[i]);
        ushort y = (ushort)(link_y_coord + kItem_Hammer_SpawnWater_Y[i]);
        byte tiletype;
        if (player_is_indoors != 0)
        {
            int t = (link_is_on_lower_level >= 1) ? 0x1000 : 0;
            t += (x & 0x1f8) >> 3;
            t += (y & 0x1f8) << 3;
            tiletype = Get_dung_bg2_attr_table(t);
            if (DungBigRoom.TryAttr(x, y, t & 0x1000, out byte bigAttr))
                tiletype = bigAttr;   // port: a mod's big room: another part
        }
        else
        {
            tiletype = Overworld.Overworld_ReadTileAttribute((ushort)(x >> 3), y);
        }

        if (tiletype == 8 || tiletype == 9)
        {
            int j = Sprite.Sprite_SpawnSmallSplash(0);
            if (j >= 0)
            {
                Sprite.Sprite_SetX(j, (ushort)(x - 8));
                Sprite.Sprite_SetY(j, (ushort)(y - 16));
                sprite_floor[j] = link_is_on_lower_level;
                sprite_z[j] = 0;
            }
        }
    }
    internal static readonly byte[] kDiggingGameGuy_Items = { 0xdb, 0xda, 0xd9, 0xdf };
    public static void DiggingGameGuy_AttemptPrizeSpawn()
    {
        ReadOnlySpan<sbyte> kDiggingGameGuy_Xvel = [-16, 16];
        ReadOnlySpan<sbyte> kDiggingGameGuy_X = [0, 19];

        beamos_x_hi[1]++;
        if (link_y_coord >= 0xb18 && !ParallelWorlds.Of123)
            return;
        int last = GameHost.World.DigsForPrize;   // port: Game.Rules.World
        bool sure = last >= 0 && beamos_x_hi[1] >= last && beamos_x_hi[0] == 0;
        int j = sure ? 4 : Misc.GetRandomNumber() & 7;
        byte item_to_spawn;
        switch (j)
        {
            case 0: case 1: case 2: case 3:
                item_to_spawn = (GameHost.Items.DigPrizes ?? VersionTables.Bytes("kDiggingGameGuy_Items", kDiggingGameGuy_Items))[j];   // port: the game data's own
                break;
            case 4:
                if (ParallelWorlds.Of123 || last >= 0 ? !sure : beamos_x_hi[1] < 25 || beamos_x_hi[0] != 0 || (Misc.GetRandomNumber() & 3) != 0)
                    return;
                item_to_spawn = beamos_x_hi[0] = 0xeb;
                if (last >= 0)
                    sound_effect_2 = 0x1b;   // port: a prize known beforehand is told by a riddle's sound (mods)
                break;
            default:
                return;
        }
        Sprite.SpriteSpawnInfo info;
        j = Sprite.Sprite_SpawnDynamically(4, item_to_spawn, out info);
        if (j >= 0)
        {
            int i = link_direction_facing != 4 ? 1 : 0;
            sprite_x_vel[j] = (byte)kDiggingGameGuy_Xvel[i];
            sprite_y_vel[j] = 0;
            sprite_z_vel[j] = 24;
            sprite_stunned[j] = 255;
            sprite_delay_aux4[j] = 48;
            Sprite.Sprite_SetX(j, (int)((link_x_coord + kDiggingGameGuy_X[i]) & ~0xf));
            Sprite.Sprite_SetY(j, (int)((link_y_coord + 22) & ~0xf));
            sprite_floor[j] = 0;
            Misc.SpriteSfx_QueueSfx3WithPan(j, 0x30);
        }
    }
    // port: Items.BonksNeedBoots, and Link has none
    internal static bool BonksInVain => GameHost.Items.BonksNeedBoots && link_item_boots == 0;

    public static void RepelDash()
    {
        if (link_is_running != 0 && link_dash_ctr != 64)
        {
            if (link_incapacitated_timer == 0)
                GameHost.Events.OnBonk();   // port: modding event
            Link_ResetSwimmingState();
            if (!BonksInVain)   // port
            {
                Ancilla.AncillaAdd_DashTremor(29, 1);
                Sprite.Prepare_ApplyRumbleToSprites();
            }
            if ((sound_effect_2 & 0x3f) != 27 && (sound_effect_2 & 0x3f) != 50)
                Misc.Ancilla_Sfx3_Near(3);
            LinkApplyTileRebound();
        }
    }

    public static void LinkApplyTileRebound()
    {
        ReadOnlySpan<sbyte> kDashTab6Y = [24, -24, 0, 0];
        ReadOnlySpan<sbyte> kDashTab6X = [0, 0, 24, -24];
        ReadOnlySpan<sbyte> kDashTabSw11Y = [1, 0, 0, 0];
        ReadOnlySpan<sbyte> kDashTabSw11X = [0, 0, 1, 0];
        ReadOnlySpan<ushort> kDashTabSw7Y = [384, 384, 0, 0, 256, 256, 0, 0];
        ReadOnlySpan<ushort> kDashTabSw7X = [0, 0, 384, 384, 0, 0, 256, 256];
        ReadOnlySpan<byte> kDashTabDir = [8, 4, 2, 1];
        link_actual_vel_y = (byte)kDashTab6Y[link_last_direction_moved_towards];
        link_actual_vel_x = (byte)kDashTab6X[link_last_direction_moved_towards];
        link_incapacitated_timer = 24;
        link_actual_vel_z = link_actual_vel_z_copy = (byte)(BonksInVain ? 22 : 36);   // port
        if (link_flag_moving != 0)
        {
            link_some_direction_bits = link_direction = kDashTabDir[link_last_direction_moved_towards];
            swimcoll_var11[0] = (ushort)kDashTabSw11Y[link_last_direction_moved_towards];
            swimcoll_var11[1] = (ushort)kDashTabSw11X[link_last_direction_moved_towards];
            int i = (link_flag_moving - 1) * 4 + link_last_direction_moved_towards;
            swimcoll_var7[0] = kDashTabSw7Y[i];
            swimcoll_var7[1] = kDashTabSw7X[i];
        }
        link_auxiliary_state = 1; link_want_make_noise_when_dashed = 1;
        Ram.g_ram[0x74] = 0; // BYTE(scratch_1) = 0
        link_electrocute_on_touch = 0; link_speed_setting = 0; link_cant_change_direction = 0; link_moving_against_diag_tile = 0;
        if ((link_last_direction_moved_towards & 2) != 0) link_y_vel = 0; else link_x_vel = 0;
    }

    public static void Sprite_RepelDash() { link_last_direction_moved_towards = (byte)(link_direction_facing >> 1); RepelDash(); }
    // C: player.c:2135
    public static void HandleSwordSfxAndBeam()
    {
        link_direction &= 0xF0; button_b_frames = 0; link_spin_attack_step_counter = 0;
        byte health = (byte)(link_health_capacity - 4);
        bool beam = health < link_health_current && ((link_sword_type + 1) & 0xfe) != 0 && link_sword_type >= (ParallelWorlds.On ? 4 : 2);   // (07:9C8A)
        if (GameHost.Items.SwordBeam(link_sword_type, health < link_health_current, beam))   // port: the game data's own (the editor's database)
        {
            int i = 4;
            while (i >= 0 && ancilla_type[i] != 0x31) i--;
            if (i < 0) Ancilla.AddSwordBeam(0);
        }
        byte sword = (byte)(link_sword_type - 1);
        if (sword != 0xfe && sword != 0xff) sound_effect_1 = (byte)(kFireBeamSounds[sword] | Misc.Link_CalculateSfxPan());
        link_delay_timer_spin_attack = 1;
    }

    public static void Link_CheckForSwordSwing()
    {
        if ((bitfield_for_a_button & 0x10) != 0)
            return;

        if ((button_mask_b_y & 0x80) == 0)
        {
            if ((filtered_joypad_H & 0x80) == 0 && !LinkByCode.TakeSwing()) return;   // port: a mod has him swing it
            if (is_standing_in_doorway != 0)
            {
                TileDetect.TileDetect_SwordSwingDeepInDoor(is_standing_in_doorway);
                if ((R14 & 0x30) == 0x30)
                    return;
            }
            button_mask_b_y |= 0x80; HandleSwordSfxAndBeam(); link_cant_change_direction |= 1; link_animation_steps = 0;
        }

        if ((joypad1H_last & kJoypadH_B) == 0)
            button_mask_b_y |= 1;
        HaltLinkWhenUsingItems();
        link_direction &= 0xF0;
        if (sign8(--link_delay_timer_spin_attack))
        {
            if (++button_b_frames >= 9)
            {
                HandleSwordControls();
                return;
            }
            link_delay_timer_spin_attack = kSpinAttackDelays[button_b_frames];
            if (button_b_frames == 5)
            {
                if (link_sword_type != 0 && link_sword_type != 1 && link_sword_type != 0xff)
                    Ancilla.AncillaAdd_SwordSwingSparkle(0x26, 4);
                if (link_sword_type != 0 && link_sword_type != 0xff)
                {
                    byte reach = (byte)((link_sword_type == 1) != ParallelWorlds.On ? 1 : 6);   // (07:9D4E: the other way round)
                    Breakables.BesideSword(reach);   // port: the option « Wide sword cut »
                    TileDetect.TileDetect_MainHandler(reach);
                }
            }
            else if (button_b_frames >= 4 && (button_mask_b_y & 1) != 0 && (joypad1H_last & kJoypadH_B) != 0)
            { button_mask_b_y &= 0xFE; HandleSwordSfxAndBeam(); return; }
        }
        PlayerOam.CalculateSwordHitBox();
    }

    public static void HandleSwordControls()
    {
        if ((joypad1H_last & kJoypadH_B) != 0) Player_Sword_SpinAttackJerks_HoldDown();
        else { if (link_spin_attack_step_counter < 48) Link_ResetSwordAndItemUsage(); else { Link_ResetSwordAndItemUsage(); link_spin_attack_step_counter = 0; Link_ActivateSpinAttack(); } }
    }

    public static void Player_Sword_SpinAttackJerks_HoldDown()
    {
        if ((bitmask_of_dragstate & 0x80) != 0 || (bitmask_of_dragstate & 9) == 0)
        {
            if (set_when_damaging_enemies == 0)
            {
                button_b_frames = 9; link_cant_change_direction |= 1; link_delay_timer_spin_attack = 0;
                if (link_speed_setting != 4 && link_speed_setting != 16)
                {
                    link_speed_setting = 12;
                    if (((byte)(link_sword_type + 1) & ~1) == 0)
                        return;
                    int i = 4;
                    do
                    {
                        if (ancilla_type[i] == 0x30 || ancilla_type[i] == 0x31)
                            return;
                    } while (--i >= 0);
                    if (link_spin_attack_step_counter >= 6 && (frame_counter & 3) == 0)
                        Ancilla.AncillaSpawn_SwordChargeSparkle();
                    if (link_spin_attack_step_counter < 64 && ++link_spin_attack_step_counter == 48)
                    {
                        Misc.Ancilla_Sfx2_Near(55);
                        Ancilla.AncillaAdd_ChargedSpinAttackSparkle();
                    }
                }
                else
                {
                    PlayerOam.CalculateSwordHitBox();
                }
                return;
            }
            else if (set_when_damaging_enemies == 1)
            {
                Link_ResetSwordAndItemUsage();
                return;
            }
        }
        // endif_2
        if (button_b_frames == 9)
        {
            button_b_frames = 10;
            link_delay_timer_spin_attack = kSpinAttackDelays[button_b_frames];
        }

        if (sign8(--link_delay_timer_spin_attack))
        {
            byte frames = (byte)(button_b_frames + 1);
            // port: >=, the C has ==: a spin attack cut short by a blow leaves 144 here, and with the sword against a wall the delays are
            // then read past their table, on and on up to 255 (the console reads its own code there)
            if (frames >= 13)
            {
                if ((((byte)(link_sword_type + 1) & ~1) != 0) && (bitmask_of_dragstate & 9) != 0)
                {
                    Ancilla.AncillaAdd_WallTapSpark(27, 1);
                    Misc.Ancilla_Sfx2_Near((byte)((bitmask_of_dragstate & 8) != 0 ? 6 : 5));
                    TileDetect.TileDetect_MainHandler(1);
                }
                frames = 10;
            }
            button_b_frames = frames; link_delay_timer_spin_attack = kSpinAttackDelays[button_b_frames];
        }
        PlayerOam.CalculateSwordHitBox();
    }

    public static void Link_ResetBoomerangYStuff()
    {
        link_item_in_hand = 0; player_handler_timer = 0; link_delay_timer_spin_attack = 0;
        button_mask_b_y &= 0xBF; if ((button_mask_b_y & 0x80) == 0) link_cant_change_direction &= 0xFE;
    }

    public static void Link_HandleRecoiling()
    {
        link_direction = 0;
        if (link_actual_vel_y != 0) { link_direction_last = link_direction |= (byte)(sign8(link_actual_vel_y) ? 8 : 4); Player_HandleIncapacitated_Inner2(); }
        if (link_actual_vel_x != 0) link_direction_last = link_direction |= (byte)(sign8(link_actual_vel_x) ? 2 : 1);
        Player_HandleIncapacitated_Inner2();
    }

    public static void Player_HandleIncapacitated_Inner2()
    {
        if ((link_moving_against_diag_tile & 0xc) != 0 && (link_moving_against_diag_tile & 3) != 0 && link_player_handler_state == 2)
        { link_actual_vel_x = (byte)(-(sbyte)link_actual_vel_x); link_actual_vel_y = (byte)(-(sbyte)link_actual_vel_y); }
        if (is_standing_in_doorway == 1) { link_direction_last &= 0xc; link_direction &= 0xc; link_actual_vel_x = 0; }
        else if (is_standing_in_doorway == 2) { link_direction_last &= 3; link_direction &= 3; link_actual_vel_y = 0; }
    }

    public static void Link_HandleVelocityAndSandDrag(ushort x, ushort y)
    {
        link_y_coord = (ushort)(link_y_coord + (short)drag_player_y);
        link_x_coord = (ushort)(link_x_coord + (short)drag_player_x);
        if (Partners.Together) Partners.KeepInPicture(x, y);   // port: several players in one picture
        link_y_vel = (byte)(link_y_coord - y); link_x_vel = (byte)(link_x_coord - x);
    }

    public static void HandleSwimStrokeAndSubpixels()
    {
        link_actual_vel_x = link_actual_vel_y = 0;
        ReadOnlySpan<sbyte> kSwimmingTab4 = [8, -12, -8, -16, 4, -6, -12, -6, 10, -16, -12, -6];
        ReadOnlySpan<byte> kSwimmingTab5 = [~0xc & 0xff, ~3 & 0xff]; // ~0xc, ~3
        ReadOnlySpan<byte> kSwimmingTab6 = [8, 4, 2, 1];
        ushort[] S = new ushort[2];
        for (int i = 1; i >= 0; i--)
        {
            if ((short)--swimcoll_var3[i] < 0) { swimcoll_var3[i] = 0; swimcoll_var5[i] = 1; }
            ushort t = swimcoll_var5[i];
            if (link_flag_moving != 0) t += (ushort)(link_flag_moving * 4);
            short sum = (short)(swimcoll_var7[i] + kSwimmingTab4[t]);
            if (sum <= 0)
            {
                link_direction &= kSwimmingTab5[i]; link_direction_last = link_direction;
                if (swimcoll_var5[i] == 2) { swimcoll_var5[i] = 0; swimcoll_var9[i] = 240; swimcoll_var7[i] = 2; }
                else { swimcoll_var5[i] = 0; swimcoll_var9[i] = 0; swimcoll_var7[i] = 0; }
            }
            else
            {
                link_direction |= kSwimmingTab6[swimcoll_var11[i] + i * 2];
                if ((ushort)sum >= swimcoll_var9[i]) sum = (short)swimcoll_var9[i];
                swimcoll_var7[i] = (ushort)sum;
            }
            S[i] = swimcoll_var7[i];
            if ((link_num_orthogonal_directions | link_moving_against_diag_tile) != 0) S[i] -= (ushort)(S[i] >> 2);
            if (swimcoll_var11[i] == 0) S[i] = (ushort)(-S[i]);
        }
        if (OwnSwimSpeed != 0 && link_player_handler_state == kPlayerState_Swimming)   // port (modding, Game.Link.Speeds.Swimming)
            for (int i = 0; i < 2; i++) S[i] = (ushort)(short)((short)S[i] * OwnSwimSpeed / 1000);
        Player_SomethingWithVelocity_TiredOrSwim(S[1], S[0]);
    }

    public static void Player_SomethingWithVelocity_TiredOrSwim(ushort xvel, ushort yvel)
    {
        ushort org_x = link_x_coord, org_y = link_y_coord;
        link_y_coord_safe_return_lo = (byte)link_y_coord; link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
        link_x_coord_safe_return_lo = (byte)link_x_coord; link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
        uint tmp;
        tmp = (uint)(link_subpixel_x + (short)xvel + link_x_coord * 256);
        link_subpixel_x = (byte)tmp; link_x_coord = (ushort)(tmp >> 8);
        byte u = (byte)(xvel >> 8);
        link_actual_vel_x = (byte)(((sign8(u) ? (byte)(~u + 1) : u) << 4) | ((byte)xvel >> 4));
        tmp = (uint)(link_subpixel_y + (short)yvel + link_y_coord * 256);
        link_subpixel_y = (byte)tmp; link_y_coord = (ushort)(tmp >> 8);
        u = (byte)(yvel >> 8);
        link_actual_vel_y = (byte)(((sign8(u) ? (byte)(~u + 1) : u) << 4) | ((byte)yvel >> 4));
        if (dung_hdr_collision == 4)
            Link_ApplyMovingFloorVelocity();
        link_x_page_movement_delta = 0; link_y_page_movement_delta = 0;
        Link_HandleVelocityAndSandDrag(org_x, org_y);
    }

    public static void Link_FlagMaxAccels()
    {
        if (link_flag_moving == 0) return;
        for (int i = 1; i >= 0; i--) { if (swimcoll_var7[i] != 0) { swimcoll_var9[i] = swimcoll_var7[i]; swimcoll_var5[i] = 1; } }
    }

    public static void Link_SetIceMaxAccel()
    {
        if (link_flag_moving == 0) return;
        swimcoll_var9[0] = 0x180; swimcoll_var9[1] = 0x180;
    }

    public static void Link_SetMomentum()
    {
        byte joy = (byte)(joypad1H_last & kJoypadH_AnyDir);
        byte mask = 12; byte bit = 8;
        for (int i = 0; i < 2; i++, mask >>= 2, bit >>= 2)
        {
            if ((joy & mask) != 0)
            {
                swimcoll_var3[i] = (ushort)(link_flag_moving != 0 ? kSwimmingTab2[link_flag_moving - 1] : 32);
                if (((link_some_direction_bits | link_direction) & mask) == mask) swimcoll_var5[i] = 2;
                else { swimcoll_var11[i] = (ushort)((joy & bit) != 0 ? 0 : 1); swimcoll_var5[i] = 0; }
                if (swimcoll_var9[i] == 0) swimcoll_var9[i] = 240;
            }
        }
    }

    public static void Link_HandleSwimAccels()
    {
        ReadOnlySpan<ushort> kSwimmingTab3 = [128, 160, 192, 224, 256, 288, 320, 352, 384];
        byte mask = 12;
        for (int i = 0; i < 2; i++, mask >>= 2)
        {
            if ((joypad1H_last & mask) != 0)
            {
                if (swimcoll_var7[i] != 0 && swimcoll_var9[i] >= 384)
                {
                    ushort t = 0;
                    for (int j = 0; j < 9 && (t = kSwimmingTab3[j]) < swimcoll_var7[i]; j++) { }
                    swimcoll_var9[i] = t;
                }
                else
                {
                    ushort t = swimcoll_var9[i];
                    if (t != 0) { t += 160; if (t >= 384) t = 384; swimcoll_var9[i] = t; }
                    else { swimcoll_var7[i] = 1; swimcoll_var9[i] = 240; }
                }
            }
        }
    }

    public static void Link_SetTheMaxAccel()
    {
        if (link_flag_moving != 0 || link_swim_hard_stroke != 0) return;
        byte mask = 12;
        for (int i = 0; i < 2; i++, mask >>= 2)
        {
            if ((joypad1H_last & mask) != 0 && swimcoll_var5[i] != 2)
            {
                if (swimcoll_var1[i] != 0 || (swimcoll_var7[i] >= 240 && swimcoll_var7[i] >= swimcoll_var9[i]))
                {
                    swimcoll_var5[i] = 0;
                    if (swimcoll_var7[i] >= 240) { swimcoll_var1[i] = 1; swimcoll_var5[i] = 1; }
                    else { swimcoll_var9[i] = 240; swimcoll_var1[i] = 0; }
                }
            }
            else { swimcoll_var9[i] = 240; swimcoll_var1[i] = 0; }
        }
    }
    public static void AncillaAdd_DugUpFlute(byte a, byte y)
    {
        int k = Ancilla.Ancilla_AddAncilla(a, y);
        if (k < 0) return;
        Set_ancilla_step(k, 0);
        ancilla_z[k] = 0;
        Set_ancilla_z_vel(k, 24);
        ancilla_x_vel[k] = (byte)(link_direction_facing == 4 ? -8 : 8);
        LoadGfx.DecodeAnimatedSpriteTile_variable(12);
        Ancilla.Ancilla_SetXY(k, 0x490, 0xa8a);
    }

    public static void AncillaAdd_CaneOfByrnaInitSpark(byte a, byte y)
    {
        for (int k = 4; k >= 0; k--)
        {
            if (ancilla_type[k] == 0x31)
                ancilla_type[k] = 0;
        }
        int kk = Ancilla.Ancilla_AddAncilla(a, y);
        if (kk >= 0)
        {
            Set_ancilla_item_to_link(kk, 0);
            Set_ancilla_aux_timer(kk, 9);
            link_disable_sprite_damage = 1;
            Set_ancilla_arr3(kk, 2);
        }
    }

    public static void AncillaAdd_ShovelDirt(byte a, byte y)
    {
        int k = Ancilla.Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            Set_ancilla_item_to_link(k, 0);
            Set_ancilla_timer(k, 20);
            Ancilla.Ancilla_SetXY(k, link_x_coord, link_y_coord);
        }
    }

    public static void AncillaAdd_Hookshot(byte a, byte y)
    {
        ReadOnlySpan<sbyte> kHookshot_Yvel = [-64, 64, 0, 0];
        ReadOnlySpan<sbyte> kHookshot_Xvel = [0, 0, -64, 64];
        ReadOnlySpan<sbyte> kHookshot_Yd = [4, 20, 8, 8];
        ReadOnlySpan<sbyte> kHookshot_Xd = [0, 0, -4, 11];

        int k = Ancilla.Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            Set_ancilla_aux_timer(k, 3);
            Set_ancilla_item_to_link(k, 0);
            Set_ancilla_step(k, 0);
            Set_ancilla_L(k, 0);
            related_to_hookshot = 0;
            hookshot_effect_index = (byte)k;
            Set_ancilla_K(k, 0);
            Set_ancilla_G(k, 255);
            Set_ancilla_arr1(k, 0);
            Set_ancilla_timer(k, 0);
            int j = link_direction_facing >> 1;
            Set_ancilla_dir(k, (byte)j);
            ancilla_x_vel[k] = (byte)kHookshot_Xvel[j];
            ancilla_y_vel[k] = (byte)kHookshot_Yvel[j];
            Ancilla.Ancilla_SetXY(k, link_x_coord + kHookshot_Xd[j], link_y_coord + kHookshot_Yd[j]);
        }
    }
}
