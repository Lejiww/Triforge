using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.ZeldaRtl;

namespace Triforge.ZeldaGame;

/// <summary>
/// Sprite initialization (prep) dispatch table.
/// Ported from zelda3-reference/src/sprite_main.c kSpritePrep_Main[243].
/// Called from SpriteModule_Initialize (state 8 -> 9 transition) to perform
/// sprite-type-specific setup after SpritePrep_LoadProperties.
/// </summary>
public static partial class SpritePrep
{
    private static readonly Action<int>[] kSpritePrep_Main = new Action<int>[243];

    public static void Initialize()
    {
        // Fill with default no-op
        for (int i = 0; i < kSpritePrep_Main.Length; i++)
            kSpritePrep_Main[i] = Prep_DoNothingA;
        kSpritePrep_Main[0x51] = Prep_DoNothingD;
        kSpritePrep_Main[0x70] = Prep_DoNothingG;
        kSpritePrep_Main[0x7B] = Prep_DoNothingG;
        kSpritePrep_Main[0x80] = Prep_DoNothingG;
        kSpritePrep_Main[0x81] = Prep_DoNothingG;
        kSpritePrep_Main[0x85] = Prep_DoNothingG;
        kSpritePrep_Main[0x87] = Prep_DoNothingG;
        kSpritePrep_Main[0x89] = Prep_DoNothingG;
        kSpritePrep_Main[0x8B] = Prep_DoNothingG;
        kSpritePrep_Main[0x8E] = Prep_DoNothingG;
        kSpritePrep_Main[0x90] = Prep_DoNothingG;
        kSpritePrep_Main[0x91] = Prep_DoNothingG;
        kSpritePrep_Main[0xAA] = Prep_DoNothingC;
        kSpritePrep_Main[0xAB] = Prep_DoNothingH;
        // --- Index 0x00-0x0F ---
        kSpritePrep_Main[0x00] = Prep_Raven;
        kSpritePrep_Main[0x01] = Prep_Vulture;
        // 0x02 = DoNothingA
        // 0x03 = NULL in C (safe as DoNothing)
        kSpritePrep_Main[0x04] = Prep_Switch;
        // 0x05 = DoNothingA
        kSpritePrep_Main[0x06] = Prep_Switch;
        kSpritePrep_Main[0x07] = Prep_SwitchFacingUp;
        kSpritePrep_Main[0x08] = Prep_Octorok;
        kSpritePrep_Main[0x09] = Prep_Moldorm;
        kSpritePrep_Main[0x0A] = Prep_Octorok;
        // 0x0B-0x0E = DoNothingA
        kSpritePrep_Main[0x0F] = Prep_Octoballoon;

        // --- Index 0x10-0x1F ---
        // 0x10-0x12 = DoNothingA
        kSpritePrep_Main[0x13] = Prep_MiniHelmasaur;
        kSpritePrep_Main[0x14] = Prep_ThievesTownGrate;
        kSpritePrep_Main[0x15] = Prep_Antifairy;
        kSpritePrep_Main[0x16] = Prep_Sage;
        // 0x17 = DoNothingA
        kSpritePrep_Main[0x18] = Prep_MiniMoldorm_bounce;
        kSpritePrep_Main[0x19] = Prep_Poe;
        kSpritePrep_Main[0x1A] = Prep_Smithy;
        // 0x1B = DoNothingA
        kSpritePrep_Main[0x1C] = Prep_Statue;
        kSpritePrep_Main[0x1D] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x1E] = Prep_CrystalSwitch;
        kSpritePrep_Main[0x1F] = Prep_SickKid;

        // --- Index 0x20-0x2F ---
        // 0x20 = DoNothingA
        kSpritePrep_Main[0x21] = Prep_WaterLever;
        // 0x22 = DoNothingA
        kSpritePrep_Main[0x23] = Prep_Bari;
        kSpritePrep_Main[0x24] = Prep_Bari;
        kSpritePrep_Main[0x25] = Prep_TalkingTree;
        kSpritePrep_Main[0x26] = Prep_HardhatBeetle;
        // 0x27 = DoNothingA
        kSpritePrep_Main[0x28] = Prep_Storyteller;
        kSpritePrep_Main[0x29] = Prep_Adults;
        kSpritePrep_Main[0x2A] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x2B] = Prep_Hobo;
        kSpritePrep_Main[0x2C] = Prep_MagicBat;
        kSpritePrep_Main[0x2D] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x2E] = Prep_FluteKid;
        kSpritePrep_Main[0x2F] = Prep_IgnoreProjectiles;

        // --- Index 0x30-0x3F ---
        kSpritePrep_Main[0x30] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x31] = Prep_FortuneTeller;
        kSpritePrep_Main[0x32] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x33] = Prep_RupeePull;
        kSpritePrep_Main[0x34] = Prep_Snitch_bounce_2;
        kSpritePrep_Main[0x35] = Prep_Snitch_bounce_3;
        kSpritePrep_Main[0x36] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x37] = Prep_IgnoreProjectiles;
        // 0x38 = DoNothingA
        kSpritePrep_Main[0x39] = Prep_Locksmith;
        kSpritePrep_Main[0x3A] = Prep_MagicBat;
        kSpritePrep_Main[0x3B] = Prep_BonkItem;
        kSpritePrep_Main[0x3C] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x3D] = Prep_Snitch_bounce_1;
        // 0x3E-0x3F = DoNothingA

        // --- Index 0x40-0x4F ---
        kSpritePrep_Main[0x40] = Prep_AgahnimsBarrier;
        kSpritePrep_Main[0x41] = Prep_StandardGuard;
        kSpritePrep_Main[0x42] = Prep_StandardGuard;
        kSpritePrep_Main[0x43] = Prep_StandardGuard;
        kSpritePrep_Main[0x44] = Prep_TrooperAndArcherSoldier;
        kSpritePrep_Main[0x45] = Prep_TrooperAndArcherSoldier;
        kSpritePrep_Main[0x46] = Prep_TrooperAndArcherSoldier;
        kSpritePrep_Main[0x47] = Prep_TrooperAndArcherSoldier;
        kSpritePrep_Main[0x48] = Prep_TrooperAndArcherSoldier;
        kSpritePrep_Main[0x49] = Prep_TrooperAndArcherSoldier;
        kSpritePrep_Main[0x4A] = Prep_TrooperAndArcherSoldier;
        kSpritePrep_Main[0x4B] = Prep_WeakGuard;
        kSpritePrep_Main[0x4C] = Prep_Geldman;
        kSpritePrep_Main[0x4D] = Prep_Kyameron;
        kSpritePrep_Main[0x4E] = Prep_Popo;
        kSpritePrep_Main[0x4F] = Prep_Popo2;

        // --- Index 0x50-0x5F ---
        // 0x50 = DoNothingA
        // 0x51 = DoNothingD
        kSpritePrep_Main[0x52] = Prep_KingZora;
        kSpritePrep_Main[0x53] = Prep_ArmosKnight;
        kSpritePrep_Main[0x54] = Prep_Lanmolas;
        kSpritePrep_Main[0x55] = Prep_SwimmingZora;
        kSpritePrep_Main[0x56] = Prep_WalkingZora;
        kSpritePrep_Main[0x57] = Prep_DesertStatue;
        // 0x58 = DoNothingA
        kSpritePrep_Main[0x59] = Prep_LostWoodsBird;
        kSpritePrep_Main[0x5A] = Prep_LostWoodsSquirrel;
        kSpritePrep_Main[0x5B] = Prep_Spark;
        kSpritePrep_Main[0x5C] = Prep_Spark;
        kSpritePrep_Main[0x5D] = Prep_Roller_VerticalDownFirst;
        kSpritePrep_Main[0x5E] = Prep_RollerUpDown;
        kSpritePrep_Main[0x5F] = Prep_Roller_HorizontalRightFirst;

        // --- Index 0x60-0x6F ---
        kSpritePrep_Main[0x60] = Prep_RollerLeftRight;
        // 0x61 = DoNothingA
        kSpritePrep_Main[0x62] = Prep_MasterSword;
        kSpritePrep_Main[0x63] = Prep_DebirandoPit;
        kSpritePrep_Main[0x64] = Prep_FireDebirando;
        kSpritePrep_Main[0x65] = Prep_ArrowGame_bounce;
        kSpritePrep_Main[0x66] = Prep_WallCannon;
        kSpritePrep_Main[0x67] = Prep_WallCannon;
        kSpritePrep_Main[0x68] = Prep_WallCannon;
        kSpritePrep_Main[0x69] = Prep_WallCannon;
        // 0x6A-0x6C = DoNothingA
        kSpritePrep_Main[0x6D] = Prep_Rat;
        kSpritePrep_Main[0x6E] = Prep_Rope;
        kSpritePrep_Main[0x6F] = Prep_Keese;

        // --- Index 0x70-0x7F ---
        // 0x70 = DoNothingG
        kSpritePrep_Main[0x71] = Prep_FairyPond;
        kSpritePrep_Main[0x72] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x73] = Prep_UncleAndPriest_bounce;  // CRITICAL for Uncle sprite
        kSpritePrep_Main[0x74] = Prep_RunningMan;
        kSpritePrep_Main[0x75] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0x76] = Prep_Zelda_bounce;
        kSpritePrep_Main[0x77] = Prep_Antifairy;
        kSpritePrep_Main[0x78] = Prep_MrsSahasrahla;
        kSpritePrep_Main[0x79] = Prep_OverworldBonkItem;
        kSpritePrep_Main[0x7A] = Prep_Agahnim;
        // 0x7B = DoNothingG
        kSpritePrep_Main[0x7C] = Prep_GreenStalfos;
        kSpritePrep_Main[0x7D] = Prep_BigSpike;
        kSpritePrep_Main[0x7E] = Prep_FireBar;
        kSpritePrep_Main[0x7F] = Prep_FireBar;

        // --- Index 0x80-0x8F ---
        // 0x80-0x81 = DoNothingG
        kSpritePrep_Main[0x82] = SpritePrep_AntifairyCircle;
        kSpritePrep_Main[0x83] = Prep_Eyegore;
        kSpritePrep_Main[0x84] = Prep_Eyegore;
        // 0x85 = DoNothingG
        kSpritePrep_Main[0x86] = Prep_Kodongo;
        // 0x87 = DoNothingG
        kSpritePrep_Main[0x88] = Prep_Mothula;
        // 0x89 = DoNothingG
        kSpritePrep_Main[0x8A] = Prep_Spike;
        // 0x8B = DoNothingG
        kSpritePrep_Main[0x8C] = Prep_Arrghus;
        kSpritePrep_Main[0x8D] = Prep_Arrghi;
        // 0x8E = DoNothingG
        kSpritePrep_Main[0x8F] = Prep_Blob;

        // --- Index 0x90-0x9F ---
        // 0x90-0x91 = DoNothingG
        kSpritePrep_Main[0x92] = Prep_HelmasaurKing;
        kSpritePrep_Main[0x93] = Prep_Bumper;
        // 0x94 = DoNothingA
        kSpritePrep_Main[0x95] = Prep_LaserEye_bounce;
        kSpritePrep_Main[0x96] = Prep_LaserEye_bounce;
        kSpritePrep_Main[0x97] = Prep_LaserEye_bounce;
        kSpritePrep_Main[0x98] = Prep_LaserEye_bounce;
        // 0x99 = DoNothingA
        kSpritePrep_Main[0x9A] = Prep_Kyameron;
        // 0x9B = DoNothingA
        kSpritePrep_Main[0x9C] = Prep_Zoro;
        kSpritePrep_Main[0x9D] = Prep_Babasu;
        kSpritePrep_Main[0x9E] = Prep_HauntedGroveOstritch;
        kSpritePrep_Main[0x9F] = Prep_HauntedGroveAnimal;

        // --- Index 0xA0-0xAF ---
        kSpritePrep_Main[0xA0] = Prep_HauntedGroveAnimal;
        kSpritePrep_Main[0xA1] = Prep_MoveDown_8px;
        kSpritePrep_Main[0xA2] = Prep_Kholdstare;
        kSpritePrep_Main[0xA3] = Prep_KholdstareShell;
        kSpritePrep_Main[0xA4] = Prep_FallingIce;
        kSpritePrep_Main[0xA5] = Prep_Zazakku;
        kSpritePrep_Main[0xA6] = Prep_Zazakku;
        kSpritePrep_Main[0xA7] = Prep_Stalfos;
        kSpritePrep_Main[0xA8] = Prep_Bomber;
        kSpritePrep_Main[0xA9] = Prep_Bomber;
        // 0xAA = DoNothingC
        // 0xAB = DoNothingH
        kSpritePrep_Main[0xAC] = Prep_OverworldBonkItem;
        kSpritePrep_Main[0xAD] = Prep_OldMan_bounce;
        // 0xAE-0xB1 = DoNothingA
        kSpritePrep_Main[0xB2] = Prep_NiceBee;
        kSpritePrep_Main[0xB3] = Prep_PedestalPlaque;

        // --- Index 0xB4-0xBF ---
        kSpritePrep_Main[0xB4] = Prep_PurpleChest;
        kSpritePrep_Main[0xB5] = Prep_BombShoppe;
        kSpritePrep_Main[0xB6] = Prep_Kiki;
        kSpritePrep_Main[0xB7] = Prep_BlindMaiden;
        kSpritePrep_Main[0xB8] = Prep_CopyingEyegore;   // port: nothing in the game
        kSpritePrep_Main[0xB9] = Prep_BullyAndVictim;
        kSpritePrep_Main[0xBA] = Prep_Whirlpool;
        kSpritePrep_Main[0xBB] = Prep_Shopkeeper;
        kSpritePrep_Main[0xBC] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0xBD] = Prep_Vitreous;
        kSpritePrep_Main[0xBE] = Prep_MiniVitreous;
        // 0xBF = DoNothingA

        // --- Index 0xC0-0xCF ---
        kSpritePrep_Main[0xC0] = Prep_Catfish;
        kSpritePrep_Main[0xC1] = Prep_CutsceneAgahnim;
        // 0xC2 = DoNothingA
        kSpritePrep_Main[0xC3] = Prep_Gibo;
        // 0xC4 = DoNothingA
        kSpritePrep_Main[0xC5] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0xC6] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0xC7] = Prep_Pokey;
        kSpritePrep_Main[0xC8] = Prep_BigFairy;
        kSpritePrep_Main[0xC9] = Prep_Tektite;
        kSpritePrep_Main[0xCA] = Prep_Chainchomp_bounce;
        kSpritePrep_Main[0xCB] = Prep_Trinexx;
        kSpritePrep_Main[0xCC] = Prep_Trinexx;
        kSpritePrep_Main[0xCD] = Prep_Trinexx;
        kSpritePrep_Main[0xCE] = Prep_Blind;
        kSpritePrep_Main[0xCF] = Prep_Swamola;

        // --- Index 0xD0-0xDF ---
        // 0xD0-0xD1 = DoNothingA
        kSpritePrep_Main[0xD2] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0xD3] = Prep_RockStal;
        kSpritePrep_Main[0xD4] = Prep_IgnoreProjectiles;
        kSpritePrep_Main[0xD5] = Prep_DiggingGameGuy_bounce;
        kSpritePrep_Main[0xD6] = Prep_Ganon;
        kSpritePrep_Main[0xD7] = Prep_Ganon;
        kSpritePrep_Main[0xD8] = Prep_Absorbable;
        kSpritePrep_Main[0xD9] = Prep_Absorbable;
        kSpritePrep_Main[0xDA] = Prep_Absorbable;
        kSpritePrep_Main[0xDB] = Prep_Absorbable;
        kSpritePrep_Main[0xDC] = Prep_Absorbable;
        kSpritePrep_Main[0xDD] = Prep_Absorbable;
        kSpritePrep_Main[0xDE] = Prep_Absorbable;
        kSpritePrep_Main[0xDF] = Prep_Absorbable;

        // --- Index 0xE0-0xEF ---
        kSpritePrep_Main[0xE0] = Prep_Absorbable;
        kSpritePrep_Main[0xE1] = Prep_Absorbable;
        kSpritePrep_Main[0xE2] = Prep_Absorbable;
        kSpritePrep_Main[0xE3] = Prep_Fairy;
        kSpritePrep_Main[0xE4] = Prep_SmallKey;
        kSpritePrep_Main[0xE5] = Prep_BigKey;
        kSpritePrep_Main[0xE6] = Prep_ShieldPickup;
        kSpritePrep_Main[0xE7] = Prep_Mushroom;
        kSpritePrep_Main[0xE8] = Prep_FakeSword;
        kSpritePrep_Main[0xE9] = Prep_PotionShop;
        kSpritePrep_Main[0xEA] = Prep_HeartContainer;
        kSpritePrep_Main[0xEB] = Prep_HeartPiece;
        kSpritePrep_Main[0xEC] = Prep_ThrowableScenery;
        // 0xED = DoNothingA
        kSpritePrep_Main[0xEE] = Prep_Mantle;
        // 0xEF-0xF1 = DoNothingA

        // --- Index 0xF2 ---
        kSpritePrep_Main[0xF2] = Prep_MedallionTable;
    }

    /// <summary>
    /// Dispatch to the appropriate prep function for the given sprite type.
    /// Called from SpriteModule_Initialize after SpritePrep_LoadProperties and state increment.
    /// </summary>
    public static void DispatchPrep(int k)
    {
        kSpritePrep_Main[sprite_type[k]](k);
    }

    // =====================================================================
    // Common prep functions
    // =====================================================================

    // C: sprite_main.c:7260
    private static void Prep_DoNothingA(int k) { }  // 868873
    // C: sprite_main.c:7391
    private static void Prep_DoNothingC(int k) { }  // 86899b
    // C: sprite_main.c:7931
    private static void Prep_DoNothingD(int k) { }  // 868f6c
    // C: sprite_main.c:8159
    private static void Prep_DoNothingG(int k) { }  // 8691ae
    // C: sprite_main.c:8232
    private static void Prep_DoNothingH(int k) { }  // 86924d

    private static void Prep_IgnoreProjectiles(int k)
    {
        sprite_ignore_projectile[k]++;
    }

    private static void Prep_Absorbable(int k)
    {
        // C: sprite_main.c line 8126
        if (player_is_indoors == 0)
        {
            sprite_E[k]++;
            sprite_ignore_projectile[k]++;
        }
    }

    private static void Prep_Fairy(int k)
    {
        // C: sprite_main.c line 8120
        sprite_A[k] = (byte)(Misc.GetRandomNumber() & 1);
        sprite_D[k] = (byte)(sprite_A[k] ^ 1);
        Prep_Absorbable(k);
    }

    private static void Prep_Mantle(int k)
    {
        // C: sprite_main.c line 7242
        sprite_y_lo[k] += 3;
        sprite_x_lo[k] += 8;
    }

    private static void Prep_MasterSword(int k)
    {
        // C: sprite_main.c line 7831
        sprite_x_lo[k] += 6;
        sprite_y_lo[k] += 6;
    }

    // C: sprite_main.c:8054
    private static void Prep_MoveDown_8px(int k)  // 8690cc
    {
        sprite_y_lo[k] += 8;
    }

    // C: sprite_main.c:8094 SpritePrep_MoveDown_8px_Right8px
    private static void Prep_MoveDown_8px_Right8px(int k)
    {
        sprite_x_lo[k] += 8;
        sprite_y_lo[k] += 8;
    }

    private static void Prep_OverworldBonkItem(int k)
    {
        // C: sprite_main.c line 8133
        sprite_E[k]++;
        sprite_ignore_projectile[k]++;
    }

    private static void Prep_MiniHelmasaur(int k)
    {
        // C: sprite_main.c line 8115
        sprite_A[k] = 16;
        sprite_ai_state[k] = 1;
    }

    // C: sprite_main.c:7885
    private static readonly sbyte[] kBubble_Xvel = { 16, -16 };
    private static void Prep_Antifairy(int k)  // 868ef2
    {
        sprite_x_vel[k] = (byte)kBubble_Xvel[sprite_x_lo[k] >> 4 & 1];
        sprite_y_vel[k] = unchecked((byte)-16);
    }

    private static void Prep_SmallKey(int k)
    {
        Sprite.SpritePrep_SmallKey(k);
    }

    // C: sprite_main.c:8236
    private static void Prep_BigKey(int k)  // 86924e
    {
        sprite_x_lo[k] += 8;
        sprite_subtype[k] = 0xff;
        Sprite.SpritePrep_BigKey_load_graphics(k);
    }

    // =====================================================================
    // CRITICAL: Uncle and Priest prep
    // C: sprite_main.c line 10859 - SpritePrep_UncleAndPriest_bounce
    // =====================================================================

    // C: sprite_main.c:10859
    private static void Prep_UncleAndPriest_bounce(int k)  // 86bfe5
    {
        byte roomLo = (byte)RoomStore.Here;

        if (roomLo == 18) // 0x12 = Sanctuary
        {
            SpriteMain.Priest_SpawnMantle(k);
            bool stays = GameFaults.Corrected(GameFaults.MasterSwordEndsEscape);   // port: he is always there (mods)
            if (sram_progress_indicator >= 3 && !stays)
                sram_progress_flags |= 0x02;
            if ((sram_progress_flags & 0x02) != 0 && !stays)
            {
                sprite_state[k] = 0;
                return;
            }
            sprite_E[k] = 1;
            sprite_flags2[k] = (byte)((sprite_flags2[k] & 0xf0) | 0x02);
            sprite_flags4[k] = 3;
            int j;
            if ((ParallelWorlds.On ? Ram.g_ram[0xF278] >= 2 : GearStory.IsEscapePast) && !stays)   // (05:DA7B)
            {
                sprite_D[k] = 4;
                sprite_graphics[k] = 0;
                j = 0;
            }
            else
            {
                byte dir = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);
                sprite_D[k] = dir;
                sprite_head_dir[k] = dir;
                if (follower_indicator == 1)
                {
                    sram_progress_flags |= 0x04;
                    Set_save_ow_event_info(0x1b, (byte)(Get_save_ow_event_info(0x1b) | 0x20));
                    sprite_delay_main[k] = 170;
                    j = 1;
                }
                else
                {
                    j = 2;
                }
            }
            sprite_subtype2[k] = (byte)j;
            ReadOnlySpan<short> kUncleAndSage_Y = [0, -9, 0];
            Sprite.Sprite_SetX(k, (ushort)(Sprite.Sprite_GetX(k) - 6));
            Sprite.Sprite_SetY(k, (ushort)(Sprite.Sprite_GetY(k) + kUncleAndSage_Y[j]));
            sprite_ignore_projectile[k]++;
            Ram.g_ram[0x1FE01] = 0; // byte_7FFE01
        }
        else if (roomLo == 4) // 0x04 = Link's House (room 0x104 low byte)
        {
            if ((sram_progress_flags & 0x10) == 0)
                sprite_x_lo[k] += 8;
            else
                sprite_state[k] = 0; // Uncle already left
        }
        else
        {
            // Secret Passage (room 0x55 etc.)
            if ((sram_progress_flags & 0x01) == 0)
            {
                sprite_D[k] = 3;
                sprite_subtype2[k] = 1;
            }
            else
            {
                sprite_state[k] = 0;
            }
        }
    }

    // =====================================================================
    // Zelda prep - needed for Zelda's cell
    // C: sprite_main.c line 11124
    // =====================================================================

    // C: sprite_main.c:11124
    private static void Prep_Zelda_bounce(int k)  // 86c06c
    {
        if (GameFaults.Corrected(GameFaults.MasterSwordEndsEscape) ? follower_indicator is 7 or 8 or 12 : ParallelWorlds.On ? GearStory.Sword >= 2 : GearStory.IsEscapePast) {   // port: she is there whatever his sword, unless he leads a smith or carries the chest (mods)
            sprite_state[k] = 0;
            return;
        }
        sprite_ignore_projectile[k]++;
        sprite_D[k] = sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);
        byte bak0 = follower_indicator;
        follower_indicator = 1;
        LoadGfx.LoadFollowerGraphics();
        follower_indicator = bak0;

        if (RoomStore.RoomByte(dungeon_room_index, 0x12)) {
            sprite_subtype2[k] = 2;
            if ((sram_progress_flags & 4) == 0) {
                sprite_state[k] = 0;
            } else {
                Sprite.Sprite_SetX(k, Sprite.Sprite_GetX(k) + 6);
                Sprite.Sprite_SetY(k, Sprite.Sprite_GetY(k) + 15);
                sprite_flags4[k] = 3;
            }
        } else {
            sprite_subtype2[k] = 0;
            if (follower_indicator == 1 || (sram_progress_flags & 4) != 0)
                sprite_state[k] = 0;
        }
    }

    // =====================================================================
    // HeartPiece / HeartContainer - check if already obtained
    // =====================================================================

    private static void Prep_HeartPiece(int k)
    {
        HeartUpgrade_CheckIfAlreadyObtained(k);
    }

    private static void Prep_HeartContainer(int k)
    {
        HeartUpgrade_CheckIfAlreadyObtained(k);
    }

    internal static void HeartUpgrade_CheckIfAlreadyObtained(int k)
    {
        if (player_is_indoors == 0) {
            byte area = OpenWorld.AreaOf(k);   // port: the open world sets it up while Link is still in the next area
            if (area == 0x3b && (Get_save_ow_event_info(0x3b) & 0x20) == 0 ||
                (Get_save_ow_event_info(area) & 0x40) != 0)
                sprite_state[k] = 0;
        } else {
            int j = sprite_x_hi[k] & 1;
            if ((dung_savegame_state_bits & (j != 0 ? 0x2000 : 0x4000)) != 0)
                sprite_state[k] = 0;
        }
    }

    private static void Prep_Poe(int k)
    {
        sprite_z[k] = 12;
        sprite_subtype[k] = 254;
    }

    // =====================================================================
    // Switch prep
    // =====================================================================

    private static void Prep_Switch(int k)
    {
        // C: sprite_main.c line 7247
        byte j = (byte)RoomStore.Here2;
        if (j == 0xce || j == 4 || j == 0x3f)
            sprite_oam_flags[k] = 0xD;
    }

    // C: sprite_main.c:7253
    private static void Prep_SwitchFacingUp(int k)  // 86886d
    {
    }

    // =====================================================================
    // Stubs for sprites whose prep functions are not yet fully ported.
    // These default to DoNothing which is safe -- the sprite will still
    // be created in active state; it just won't have type-specific tweaks.
    // =====================================================================

    // C: sprite_main.c:7332 SpritePrep_Raven
    private static void Prep_Raven(int k)
    {
        ReadOnlySpan<byte> kBD = [0x81, 0x88]; byte[] kHP = { 4, 8 }; byte[] kF5 = { 6, 2 };
        int j = is_in_dark_world;
        sprite_bump_damage[k] = kBD[j]; sprite_health[k] = kHP[j]; sprite_flags5[k] = kF5[j];
        sprite_z[k] = 0; sprite_A[k] = (byte)((sprite_x_lo[k] & 16) >> 4); sprite_subtype[k] = 254;
    }
    // C: sprite_main.c:7344 SpritePrep_Vulture
    private static void Prep_Vulture(int k)
    {
        sprite_z[k] = 0; sprite_A[k] = (byte)((sprite_x_lo[k] & 16) >> 4); sprite_subtype[k] = 254;
    }
    // C: sprite_main.c:7935
    private static readonly byte[] kOctorock_BumpDamage = { 3, 5 };
    private static readonly byte[] kOctorock_Health = { 2, 4 };
    private static void Prep_Octorok(int k)  // 868f71
    {
        int j = is_in_dark_world;
        sprite_health[k] = kOctorock_Health[j];
        sprite_bump_damage[k] = kOctorock_BumpDamage[j];
        sprite_delay_main[k] = (byte)(Misc.GetRandomNumber() & 127);
    }
    // C: sprite_main.c:7944 SpritePrep_Moldorm
    private static void Prep_Moldorm(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        sprite_ignore_projectile[k]++;
        SpriteMain.Sprite_InitializedSegmented(k);
    }
    // C: sprite_main.c:7372 SpritePrep_Octoballoon
    private static void Prep_Octoballoon(int k)
    {
        ReadOnlySpan<byte> kDelay = [192, 208, 224, 240];
        sprite_delay_main[k] = kDelay[k & 3];
    }
    // C: sprite_main.c:7558 SpritePrep_ThievesTownGrate
    private static void Prep_ThievesTownGrate(int k)
    {
        if ((Ram.Get_save_ow_event_info(0x58) & 0x20) != 0) sprite_state[k] = 0;
        sprite_ignore_projectile[k]++;
        Sprite.Sprite_SetX(k, Sprite.Sprite_GetX(k) - 8);
    }
    // C: sprite_main.c:7708
    private static void Prep_Sage(int k)  // 868cde
    {
        sprite_ignore_projectile[k]++;
        if (RoomStore.RoomByte(dungeon_room_index, 10)) {
            sprite_subtype2[k]++;
            sprite_oam_flags[k] = 11;
        }
    }
    // C: sprite_main.c:8115
    // C: sprite_main.c:7411
    private static void Prep_MiniMoldorm_bounce(int k)  // 8689d3
    {
        if (k >= SpriteTrails.MoldormSlots) { SpriteTrails.Gather(k); return; }   // port: a slot past the game's tables
        int j = 32 * k;
        for (int i = 0; i < 32; i++, j++) {
            moldorm_x_lo[j] = sprite_x_lo[k];
            moldorm_x_hi[j] = sprite_x_hi[k];
            moldorm_y_lo[j] = sprite_y_lo[k];
            moldorm_y_hi[j] = sprite_y_hi[k];
        }
    }
    // C: 7459
    // C: sprite_main.c:7459
    private static void Prep_Smithy(int k)  // 868a79
    {
        sprite_ignore_projectile[k]++;
        if ((savegame_is_darkworld & 64) != 0) {
            if ((sram_progress_indicator_3 & 32) != 0 || follower_indicator != 0)
                sprite_state[k] = 0;
            else
                sprite_subtype2[k] = 2;
            return;
        }
        SpriteMain.Smithy_SpawnDumbBarrierSprite_ext(k);
        if ((sram_progress_indicator_3 & 32) == 0) {
            sprite_x_lo[k] += 2;
            sprite_y_lo[k] -= 3;
            return;
        }
        sprite_x_lo[k] += 2;
        sprite_y_lo[k] -= 3;
        int j = SpriteMain.Smithy_SpawnDwarfPal(k);
        SpriteMain.Smithy_SpawnDumbBarrierSprite_ext(j);
        sprite_E[j] = (byte)k;
        sprite_E[k] = (byte)j;

        if ((sram_progress_indicator_3 & 0x80) != 0) {
            sprite_ai_state[k] = 5;
            sprite_ai_state[j] = 5;
        }
    }
    // C: 7520
    private static void Prep_Statue(int k) { sprite_y_lo[k] += 7; }
    // C: sprite_main.c:8030
    private static void Prep_CrystalSwitch(int k) { byte[] kPal = { 2, 4 }; sprite_oam_flags[k] |= kPal[orange_blue_barrier_state & 1]; }
    // C: sprite_main.c:7758
    private static void Prep_SickKid(int k)  // 868d7f
    {
        if (GearStory.BugNet != 0)
            sprite_ai_state[k] = 3;
        sprite_ignore_projectile[k]++;
    }
    private static void Prep_WaterLever(int k) { sprite_y_lo[k] += 5; }
    // C: sprite_main.c:7524
    private static void Prep_Bari(int k) { sprite_z[k] = 6; if (RoomStore.RoomByte(dungeon_room_index2, 206)) sprite_C[k]--; sprite_delay_aux1[k] = (byte)((Misc.GetRandomNumber() & 63) + 128); }
    // C: sprite_main.c:8023
    private static void Prep_TalkingTree(int k)  // 869043
    {
        sprite_ignore_projectile[k]++;
        Sprite.Sprite_SetX(k, Sprite.Sprite_GetX(k) - 8);
        SpriteMain.SpritePrep_TalkingTree_SpawnEyeball(k, 0);
        SpriteMain.SpritePrep_TalkingTree_SpawnEyeball(k, 1);
    }
    // C: sprite_main.c:8099
    private static void Prep_HardhatBeetle(int k)
    {
        ReadOnlySpan<byte> kOF = [6, 8]; byte[] kHP = { 32, 6 }; byte[] kA = { 16, 12 }; byte[] kSt = { 1, 3 }; byte[] kF5 = { 2, 6 }; byte[] kBD = { 5, 3 };
        int j = (sprite_x_lo[k] & 0x10) != 0 ? 1 : 0;
        sprite_oam_flags[k] = kOF[j]; sprite_health[k] = kHP[j]; sprite_A[k] = kA[j];
        sprite_ai_state[k] = kSt[j]; sprite_flags5[k] = kF5[j]; sprite_bump_damage[k] = kBD[j];
    }
    // C: sprite_main.c:7688
    private static readonly byte[] kStoryTellerRooms = { 0xe, 0xe, 0x12, 0x1a, 0x14 };
    private static void Prep_Storyteller(int k)  // 868c9e
    {
        int r = Util.FindInByteArray(kStoryTellerRooms, (byte)RoomStore.Here, 5);
        if (r == 0 && (sprite_x_hi[k] & 1) != 0)
            r = 1;
        sprite_subtype2[k] = (byte)r;
        sprite_ignore_projectile[k]++;
    }
    // C: sprite_main.c:7697
    private static readonly byte[] kHumanMultiTypes = { 3, 0xe1, 0x19 };
    private static void Prep_Adults(int k)  // 868cc1
    {
        sprite_ignore_projectile[k]++;
        sprite_subtype2[k] = (byte)Util.FindInByteArray(kHumanMultiTypes, (byte)RoomStore.Here, 3);
    }
    // C: sprite_main.c:7818
    private static void Prep_Hobo(int k)  // 868dfd
    {
        for (int i = 15; i != 0; i--)
            SpriteMain.SpritePrep_Hobo_SpawnSmoke(k);
        for (int i = 15; i != 0; i--) {
            if (sprite_type[i] == 0x2b)
                sprite_state[i] = 0;
        }
        SpriteMain.SpritePrep_Hobo_SpawnFire(k);
        int his = k >= ExtSpriteSlots.First ? k : 0;   // port: the game's own is the first sprite of his area; in an extra slot, himself
        if ((sram_progress_indicator_3 & 1) != 0)
            sprite_ai_state[his] = 3;
        if (GameCode.Has(CodeDifference.HoboAddsToSlot0Projectiles))
            sprite_ignore_projectile[his]++;
        else
            sprite_ignore_projectile[his] = 1;
    }
    // C: sprite_main.c:7801
    private static void Prep_MagicBat(int k)  // 868dda
    {
        sprite_x_lo[k] += 8;
        sprite_ignore_projectile[k]++;
    }
    private static void Prep_FluteKid(int k)
    {
        sprite_ignore_projectile[k]++;
        sprite_subtype2[k] = (byte)((savegame_is_darkworld >> 6) & 1);
        if (sprite_subtype2[k] != 0) {
            if ((sram_progress_indicator_3 & 8) != 0 || GearStory.Flute > 2) { sprite_graphics[k] = 3; sprite_ai_state[k] = 5; }
            else if (GearStory.Flute == 2) sprite_graphics[k] = 1;
            sprite_x_lo[k] += 8; sprite_y_lo[k] -= 8;
        } else { if (GearStory.Flute >= 2) sprite_state[k] = 0; else sprite_x_lo[k] += 7; }
    }
    // C: sprite_main.c:7806
    private static void Prep_FortuneTeller(int k)  // 868de0
    {
        SpriteMain.SpritePrep_IncrXYLow8(k);
        sprite_ignore_projectile[k]++;
    }
    private static void Prep_RupeePull(int k) { sprite_ignore_projectile[k]++; Sprite.Sprite_SetX(k, Sprite.Sprite_GetX(k) - 8); }
    private static void Prep_Snitches(int k) { sprite_D[k] = 2; sprite_head_dir[k] = 2; sprite_ignore_projectile[k]++; sprite_A[k] = sprite_x_lo[k]; sprite_B[k] = sprite_x_hi[k]; sprite_x_vel[k] = unchecked((byte)-9); }
    // C: sprite_main.c:7256
    private static void Prep_Snitch_bounce_1(int k)  // 86886e
    {
        Prep_Snitches(k);
    }
    // C: sprite_main.c:11017
    private static void Prep_Snitch_bounce_2(int k)  // 86c026
    {
        Prep_Snitches(k);
    }
    // C: sprite_main.c:11021
    private static void Prep_Snitch_bounce_3(int k)  // 86c030
    {
        Prep_Snitches(k);
    }
    // C: sprite_main.c:7745
    private static void Prep_Locksmith(int k)  // 868d59
    {
        sprite_ignore_projectile[k]++;
        if (follower_indicator == 9) {
            sprite_state[k] = 0;
            return;
        }
        if (follower_indicator == 12) {
            sprite_ai_state[k] = 2;
        }
        if ((sram_progress_indicator_3 & 0x10) != 0)
            sprite_ai_state[k] = 4;
    }
    // C: sprite_main.c:7716
    private static readonly ushort[] kDashItemMask = { 0x4000, 0x2000 };
    private static void Prep_BonkItem(int k)  // 868cf2
    {
        if (player_is_indoors == 0) {
            sprite_graphics[k] = 2;
            return;
        }
        sprite_floor[k] = 2;
        if (GameCode.Has(CodeDifference.BonkItemStartsFalling))
        {
            sprite_z_vel[k] = 0xfe;
            sprite_z_subpos[k] = 0;
        }
        if (RoomStore.Here == 0x107) {
            if (GearStory.Book != 0)
                sprite_state[k] = 0;
            else
                LoadGfx.DecodeAnimatedSpriteTile_variable(0xe);
        } else {
            int j = byte_7E0B9B++;
            sprite_die_action[k] = (byte)j;
            if ((dung_savegame_state_bits & kDashItemMask[j]) != 0)
                sprite_state[k] = 0;
            sprite_graphics[k]++;
            sprite_oam_flags[k] = 8;
            sprite_flags3[k] |= 0x20;
        }
    }
    // C: sprite_main.c:7335
    private static void Prep_AgahnimsBarrier(int k)  // 86891b
    {
        if (GameHost.World.Inverted)   // port: the inverted world has no barrier (z3randomizer's Electric_Barrier)
            Ram.Set_save_ow_event_info(OpenWorld.AreaOf(k), (byte)(Ram.Get_save_ow_event_info(OpenWorld.AreaOf(k)) | 0x40));
        if ((Ram.Get_save_ow_event_info(OpenWorld.AreaOf(k)) & 0x40) != 0)
            sprite_graphics[k] = 4;
        Prep_MoveDown_8px_Right8px(k);
        sprite_y_lo[k] -= 12;
        sprite_ignore_projectile[k]++;
    }
    // C: sprite_main.c:7989
    private static readonly byte[] kSpriteSoldier_Tab0 = { 0, 2, 1, 3, 6, 4, 5, 7 };
    private static void Prep_StandardGuard(int k)  // 868fd6
    {
        byte subtype = sprite_subtype[k];
        if (subtype != 0) {
            if ((subtype & 7) >= 5) {
                int j = ((subtype & 7) != 5 ? 1 : 0) * 4 + (subtype >> 3 & 3);
                sprite_B[k] = kSpriteSoldier_Tab0[j];
                sprite_flags[k] = (byte)(sprite_flags[k] & 0xf | 0x50);
                Prep_TrooperAndArcherSoldier(k);
                return;
            }
            sprite_D[k] = (byte)(((subtype & 7) - 1) ^ 1);
        }
        if (player_is_indoors != 0) {
            sprite_flags5[k] &= unchecked((byte)~0x80);
            return;
        }
        sprite_ai_state[k] = 1;
        sprite_delay_main[k] = 112;
        sprite_D[k] = sprite_head_dir[k] = (byte)Sprite.Sprite_DirectionToFaceLink(k);
        Prep_TrooperAndArcherSoldier(k);
    }
    // C: sprite_main.c:8013
    private static void Prep_TrooperAndArcherSoldier(int k)  // 869001
    {
        byte bak0 = submodule_index;
        submodule_index = 0;
        sprite_defl_bits[k] = (byte)((sprite_defl_bits[k] >> 1) | 0x80);
        SpriteMain.SpriteActive_Main(k);
        SpriteMain.SpriteActive_Main(k);
        sprite_defl_bits[k] <<= 1;
        submodule_index = bak0;
    }
    // C: sprite_main.c:7563
    private static void Prep_WeakGuard(int k)  // 868b81
    {
        sprite_D[k] = sprite_head_dir[k] = (byte)(Misc.GetRandomNumber() & 3);
        sprite_delay_main[k] = 16;
    }
    // C: sprite_main.c:7960 SpritePrep_Geldman
    private static void Prep_Geldman(int k) { sprite_x_lo[k] += 8; Prep_Kyameron(k); }
    // C: sprite_main.c:7965 SpritePrep_Kyameron
    private static void Prep_Kyameron(int k)
    {
        sprite_A[k] = sprite_x_lo[k]; sprite_B[k] = sprite_x_hi[k];
        sprite_C[k] = sprite_y_lo[k]; sprite_head_dir[k] = sprite_y_hi[k];
    }
    // C: sprite_main.c:7536 SpritePrep_Popo
    private static void Prep_Popo(int k) { sprite_B[k] = 7; }
    // C: sprite_main.c:7538 SpritePrep_Popo2
    private static void Prep_Popo2(int k) { sprite_B[k] = 15; }
    // C: sprite_main.c:7897
    private static void Prep_KingZora(int k)  // 868f0f
    {
        if (GearStory.Flippers != 0)
            sprite_state[k] = 0;
        else
            sprite_ignore_projectile[k]++;
    }
    // C: sprite_main.c:7904 SpritePrep_ArmosKnight
    private static void Prep_ArmosKnight(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        sprite_delay_main[k] = 255; byte_7E0FF8++; Prep_MoveDown_8px_Right8px(k);
    }
    // C: sprite_main.c:7950 SpritePrep_Lanmolas
    private static void Prep_Lanmolas(int k)
    {
        ReadOnlySpan<byte> kDelay = [128, 192, 255];
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        // port: in a fourth place (Parallel Worlds has another sprite before them in room 1D), what the version's ROM has after the table (05:A37A)
        sprite_delay_main[k] = k < kDelay.Length ? kDelay[k] : VersionTables.Byte("kPrepLanmolas_Past", kDelay[^1]);
        sprite_z[k] = unchecked((byte)-1);
        for (int i = 0; i < 64; i++) beamos_x_hi[k * 0x40 + i] = 0xff;
        garnish_y_lo[k] = 7;
    }
    // C: sprite_main.c:7957 SpritePrep_SwimmingZora
    private static void Prep_SwimmingZora(int k) { sprite_delay_main[k] = 64; Prep_Geldman(k); }
    // C: sprite_main.c:7975 SpritePrep_WalkingZora
    private static void Prep_WalkingZora(int k) { sprite_delay_main[k] = 96; }
    // C: sprite_main.c:7912 SpritePrep_DesertStatue
    private static void Prep_DesertStatue(int k)
    {
        sprite_A[k] = sprite_limit_instance; sprite_limit_instance++;
        Prep_MoveDown_8px_Right8px(k);
        sprite_D[k] = (byte)(sprite_x_lo[k] < 0x30 ? 1 : sprite_x_lo[k] < 0xe0 ? 3 : 2);
    }
    // C: sprite_main.c:7804 SpritePrep_LostWoodsBird
    private static void Prep_LostWoodsBird(int k)
    {
        sprite_z_vel[k] = (byte)((Misc.GetRandomNumber() & 0x1f) - 0x10);
        sprite_z[k] = 64; Prep_LostWoodsSquirrel(k);
    }
    // C: sprite_main.c:7810 SpritePrep_LostWoodsSquirrel
    private static void Prep_LostWoodsSquirrel(int k)
    {
        sprite_x_vel[k] = Sprite.Sprite_IsRightOfLink(k).a != 0 ? unchecked((byte)-16) : (byte)16;
        sprite_ignore_projectile[k] = sprite_y_vel[k] = (byte)(((sbyte)byte_7E069E[0] < 0) ? 4 : unchecked((byte)-4));
    }
    // C: sprite_main.c:7786 SpritePrep_Spark
    private static void Prep_Spark(int k) { sprite_subtype[k]--; }
    // C: sprite_main.c:7766 SpritePrep_Roller_VerticalDownFirst
    private static void Prep_Roller_VerticalDownFirst(int k)
    {
        sprite_ai_state[k] = (byte)((sprite_y_lo[k] & 16) >> 4);
        if (sprite_ai_state[k] != 0) sprite_flags4[k]++;
        sprite_D[k] = 2;
    }
    // C: sprite_main.c:7770 SpritePrep_RollerUpDown
    private static void Prep_RollerUpDown(int k)
    {
        sprite_ai_state[k] = (byte)((sprite_y_lo[k] & 16) >> 4);
        if (sprite_ai_state[k] != 0) sprite_flags4[k]++;
        sprite_D[k] = 3;
    }
    private static void Prep_Roller_HorizontalRightFirst(int k)
    {
        sprite_ai_state[k] = (byte)((~sprite_x_lo[k] & 16) >> 4);
        if (sprite_ai_state[k] != 0)
            sprite_flags4[k]++;
        sprite_D[k] = 0;
    }
    // C: sprite_main.c:7762 SpritePrep_RollerLeftRight
    private static void Prep_RollerLeftRight(int k)
    {
        sprite_ai_state[k] = (byte)((~sprite_x_lo[k] & 16) >> 4);
        if (sprite_ai_state[k] != 0) sprite_flags4[k]++;
        sprite_D[k] = 1;
    }
    // C: sprite_main.c:7582 SpritePrep_DebirandoPit
    private static void Prep_DebirandoPit(int k)
    {
        ReadOnlySpan<byte> kOF = [6, 8];
        sprite_G[k]++; sprite_delay_main[k] = 0; sprite_graphics[k] = 6;
        Prep_IgnoreProjectiles(k);
        int j = Sprite.Sprite_SpawnDynamically(k, 0x64, out Sprite.SpriteSpawnInfo info);
        if (j >= 0) {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_delay_main[j] = 96; sprite_head_dir[k] = (byte)j;
            sprite_G[j] = sprite_G[k]; sprite_oam_flags[j] = kOF[sprite_G[j]];
        }
    }
    // C: sprite_main.c:7576 SpritePrep_FireDebirando
    private static void Prep_FireDebirando(int k)
    {
        sprite_type[k] = 0x63; Sprite.SpritePrep_LoadProperties(k);
        sprite_G[k]--; Prep_DebirandoPit(k);
    }
    // C: sprite_main.c:7573
    private static readonly byte[] kArcheryGameGuy_X = { 0, 0x40, 0x80, 0xc0, 0x30, 0x60, 0x90, 0xc0 };
    private static readonly byte[] kArcheryGameGuy_Y = { 0, 0x4f, 0x4f, 0x4f, 0x5a, 0x5a, 0x5a, 0x5a };
    private static readonly byte[] kArcheryGameGuy_A = { 0, 1, 1, 1, 2, 2, 2, 2 };
    private static readonly sbyte[] kArcheryGameGuy_Xvel = { -8, 12 };
    private static readonly byte[] kArcheryGameGuy_Flags4 = { 0x1c, 0x15 };
    private static void Prep_ArrowGame_bounce(int k)  // 868ba2
    {
        byte_7E0B88 = 0;
        sprite_y_lo[k] -= 9;
        for (int i = 7; i != 0; i--) {
            DungBigRoom.Spawned(i);   // port: a mod's big room
            RoomPictures.Spawned(i, k);
            sprite_type[i] = 0x65;
            sprite_state[i] = 9;
            Sprite.SpritePrep_LoadProperties(i);
            sprite_x_hi[i] = DungBigRoom.ScreenX(k);   // (Link's screen; port: a mod's big room: in its part)
            sprite_x_lo[i] = kArcheryGameGuy_X[i];
            sprite_y_hi[i] = DungBigRoom.ScreenY(k);
            sprite_y_lo[i] = kArcheryGameGuy_Y[i];
            sprite_A[i] = kArcheryGameGuy_A[i];
            int j = kArcheryGameGuy_A[i] - 1;
            sprite_graphics[i] = (byte)j;
            sprite_x_vel[i] = (byte)kArcheryGameGuy_Xvel[j];
            sprite_flags4[i] = kArcheryGameGuy_Flags4[j];
            sprite_oam_flags[i] = 13;
            sprite_floor[i] = link_is_on_lower_level;
            sprite_subtype2[i] = Misc.GetRandomNumber();
        }
        sprite_ignore_projectile[k]++;
        sprite_subtype[k] = link_num_arrows;
    }
    // C: sprite_main.c:7612 SpritePrep_WallCannon
    private static void Prep_WallCannon(int k) { sprite_D[k] = (byte)(sprite_type[k] - 0x66); sprite_A[k] = (byte)(sprite_D[k] & 2); }
    // C: sprite_main.c:7263
    private static readonly byte[] kSpriteRat_BumpDamage = { 0, 5 };
    private static readonly byte[] kSpriteRat_Health = { 2, 8 };
    private static void Prep_Rat(int k)  // 868878
    {
        int j = is_in_dark_world;
        sprite_bump_damage[k] = kSpriteRat_BumpDamage[j];
        sprite_health[k] = kSpriteRat_Health[j];
    }
    // C: sprite_main.c:7281
    private static void Prep_Rope(int k) { byte[] kBD = { 1, 5 }; byte[] kHP = { 4, 8 }; byte[] kF5 = { 1, 7 }; int j = is_in_dark_world; sprite_bump_damage[k] = kBD[j]; sprite_health[k] = kHP[j]; sprite_flags5[k] = kF5[j]; }
    // C: sprite_main.c:7271
    // port: GameFaults.DarkBatsInTowers: the caves of Death Mountain and the castle's tower keep the light world's bats
    private static bool LightBats => (byte)RoomStore.Here is 0xb0 or 0xd0 or 0xf0 or 0xf1 && GameFaults.Corrected(GameFaults.DarkBatsInTowers);

    private static void Prep_Keese(int k) { byte[] kBD = { 0x80, 0x85 }; byte[] kHP = { 1, 4 }; byte[] kF5 = { 0, 7 }; int j = is_in_dark_world, l = j != 0 && LightBats ? 0 : j; sprite_bump_damage[k] = kBD[l]; sprite_health[k] = kHP[l]; sprite_flags5[k] = kF5[j]; }
    // C: sprite_main.c:7811
    private static readonly byte[] kLeever_OamFlags = { 10, 2 };
    private static void Prep_FairyPond(int k)  // 868de9
    {
        int j = sprite_x_lo[k] >> 4 & 1;
        sprite_A[k] = (byte)j;
        sprite_oam_flags[k] = kLeever_OamFlags[j];
    }
    // C: sprite_main.c:6050
    private static void Prep_RunningMan(int k) { sprite_head_dir[k] = 2; sprite_D[k] = 2; sprite_ignore_projectile[k]++; }
    // C: sprite_main.c:7796
    private static void Prep_MrsSahasrahla(int k)  // 868dd1
    {
        sprite_y_lo[k] += 8;
        Prep_MagicBat(k);
    }
    // C: sprite_main.c:8149
    private static readonly byte[] kAgahnim_OamFlags = { 11, 7 };
    private static void Prep_Agahnim(int k)  // 869195
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k))
            return;
        sprite_graphics[k] = 0;
        sprite_D[k] = 3;
        Prep_MoveDown_8px_Right8px(k);
        sprite_oam_flags[k] = kAgahnim_OamFlags[is_in_dark_world];
    }
    private static void Prep_GreenStalfos(int k) { sprite_z[k] = 9; }
    // C: sprite_main.c:7963
    private static void Prep_BigSpike(int k)  // 868f9d
    {
        Prep_MoveDown_8px_Right8px(k);
        Prep_Kyameron(k);
    }
    // C: sprite_main.c:8163
    private static void Prep_FireBar(int k)  // 8691b4
    {
        sprite_B[k]++;
        sprite_ignore_projectile[k]++;
    }
    private static readonly sbyte[] kBubbleGroup_X = {10, 20, 10};
    private static readonly sbyte[] kBubbleGroup_Y = {-10, 0, 10};
    private static readonly sbyte[] kBubbleGroup_Xvel = {18, 0, -18};
    private static readonly sbyte[] kBubbleGroup_Yvel = {0, 18, 0};
    private static readonly sbyte[] kBubbleGroup_A = {1, 1, 0};
    private static readonly sbyte[] kBubbleGroup_B = { 0, 1, 1 };
    private static void SpritePrep_AntifairyCircle(int k) {  // 9ecb0c
        Sprite.Sprite_SetX(k, Sprite.Sprite_GetX(k) - 10);
        sprite_y_vel[k] = unchecked((byte)-18);
        sprite_x_vel[k] = 0;
        sprite_A[k] = 0;
        sprite_B[k] = 0;
        tmp_counter = 2;
        do {
            int j = Sprite.Sprite_SpawnDynamically(k, 0x82, out Sprite.SpriteSpawnInfo info);
            if (j >= 0) {
                int i = tmp_counter;
                Sprite.Sprite_SetX(j, info.r0_x + kBubbleGroup_X[i]);
                Sprite.Sprite_SetY(j, info.r2_y + kBubbleGroup_Y[i]);
                sprite_x_vel[j] = (byte)kBubbleGroup_Xvel[i];
                sprite_y_vel[j] = (byte)kBubbleGroup_Yvel[i];
                sprite_A[j] = (byte)kBubbleGroup_A[i];
                sprite_B[j] = (byte)kBubbleGroup_B[i];
            }
        } while ((sbyte)--tmp_counter >= 0);
    }
    // port: a mod's: the green eyegore that copies Link's steps wherever it is (the C: 0xB8 is never used)
    private static void Prep_CopyingEyegore(int k)
    {
        if (!GameHost.Enemies.CopyingEyegores) return;
        sprite_type[k] = 0x83; Sprite.SpritePrep_LoadProperties(k); sprite_type[k] = 0xb8;
        sprite_defl_bits[k] = (byte)(sprite_defl_bits[k] & 0xfb | 0x80); sprite_B[k]++;
    }
    private static void Prep_Eyegore(int k) { if (GameHost.Enemies.CopyingEyegores) return; byte t = (byte)RoomStore.Here2; if (t == 12 || t == 27 || t == 75 || t == 107) { sprite_B[k]++; if (sprite_type[k] == 0x83) sprite_defl_bits[k] = 0; } }
    private static void Prep_Kodongo(int k) { sprite_x_lo[k] += 4; Sprite.Sprite_SetY(k, Sprite.Sprite_GetY(k) - 5); sprite_subtype[k]--; }
    // C: sprite_main.c:8222
    private static void Prep_Mothula(int k)  // 86922f
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k))
            return;
        sprite_delay_main[k] = 80;
        sprite_ignore_projectile[k]++;
        sprite_graphics[k] = 2;
        Ram.g_ram[0x41A]++;  // BYTE(dung_floor_move_flags)++
        sprite_C[k] = 112;
    }
    private static void Prep_Spike(int k) { sprite_x_vel[k] = 32; sprite_y_vel[k] = unchecked((byte)-16); Sprite.Sprite_MoveY(k); sprite_y_vel[k] = 0; }
    private static void Prep_Arrghus(int k) { if (Sprite.Sprite_ReturnIfBossFinished(k)) return; sprite_z[k] = 24; }
    // C: sprite_main.c:8207
    private static void Prep_Arrghi(int k)  // 8691fa
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k))
            return;
        sprite_subtype2[k] = Misc.GetRandomNumber();
        if (k == 13) {
            overlord_x_lo[2] = 0;
            overlord_x_lo[3] = 0;
            SpriteMain.Arrghus_HandlePuffs_ext(0);
        }
        sprite_x_lo[k] = overlord_x_lo[k + 7];
        sprite_x_hi[k] = overlord_y_lo[k + 7];
        sprite_y_lo[k] = overlord_gen1[k + 7];
        sprite_y_hi[k] = overlord_gen3[k + 7];
    }
    // C: sprite_main.c:8196
    private static void Prep_Blob(int k)  // 8691e8
    {
        sprite_graphics[k] = 4;
        Prep_IgnoreProjectiles(k);
    }
    // C: sprite_main.c:8176
    private static void Prep_HelmasaurKing(int k)  // 8691c5
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k))
            return;
        SpriteMain.HelmasaurKing_Initialize_ext(k);
        for (int i = 0; i < 16; i++)
            alt_sprite_state[i] = 0;
    }
    // C: sprite_main.c:8089
    private static void Prep_Bumper(int k)  // 869107
    {
        sprite_ignore_projectile[k]++;
        Prep_MoveDown_8px_Right8px(k);
    }
    // C: sprite_main.c:7497
    private static void Prep_LaserEye_bounce(int k)  // 868b03
    {
        int t = sprite_type[k];
        sprite_D[k] = (byte)(t - 0x95);
        if (t >= 0x97) {
            sprite_x_lo[k] += 8;
            sprite_head_dir[k] = (byte)(sprite_x_lo[k] & 16 ^ 16);
            if (sprite_head_dir[k] == 0)
                sprite_y_lo[k] += (byte)((t & 1) != 0 ? -8 : 8);
        } else {
            sprite_head_dir[k] = (byte)(sprite_y_lo[k] & 16);
            if (sprite_head_dir[k] == 0)
                sprite_x_lo[k] += (byte)((t & 1) != 0 ? -8 : 8);
        }
    }
    private static void Prep_Zoro(int k) { sprite_D[k] = (byte)((sprite_type[k] - 0x9c) << 1); sprite_graphics[k]--; }
    // C: sprite_main.c:7487
    private static void Prep_Babasu(int k)  // 868af0
    {
        Prep_MoveDown_8px(k);
        Prep_Zoro(k);
    }
    private static void Prep_HauntedGroveOstritch(int k) { if (GearStory.Flute >= 2) sprite_state[k] = 0; sprite_ignore_projectile[k]++; }
    // C: sprite_main.c:7606
    private static void Prep_HauntedGroveAnimal(int k)  // 868bab
    {
        sprite_D[k] = Sprite.Sprite_IsRightOfLink(k).a;
        Prep_HauntedGroveOstritch(k);
    }
    // C: sprite_main.c:8081 SpritePrep_Kholdstare
    private static void Prep_Kholdstare(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        sprite_ai_state[k] = 3; Prep_IgnoreProjectiles(k); Prep_MoveDown_8px_Right8px(k);
    }
    // C: sprite_main.c:8074 SpritePrep_KholdstareShell
    private static void Prep_KholdstareShell(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        sprite_delay_aux1[k] = 192; Prep_MoveDown_8px_Right8px(k);
    }
    // C: sprite_main.c:7891 SpritePrep_FallingIce
    private static void Prep_FallingIce(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        sprite_ignore_projectile[k]++;
    }
    // C: empty in reference
    private static void Prep_Zazakku(int k) { }
    // C: sprite_main.c:8068
    private static void Prep_Stalfos(int k) { sprite_subtype[k] = (byte)(sprite_x_lo[k] & 16); if (sprite_subtype[k] != 0) sprite_oam_flags[k] = 7; }
    // C: sprite_main.c:7421 SpritePrep_Bomber
    private static void Prep_Bomber(int k) { sprite_z[k] = 16; sprite_subtype[k] = 254; }
    // C: sprite_main.c:10908
    private static void Prep_OldMan_bounce(int k)  // 86bff9
    {
        sprite_ignore_projectile[k]++;
        if (RoomStore.RoomByte(dungeon_room_index, 0xe4)) {
            sprite_subtype2[k] = 2;
            return;
        }
        if (GameFaults.Corrected(GameFaults.FollowerHidesOthers) ? follower_indicator != 4 : follower_indicator == 0) {
            if (GearStory.Mirror == 2)
                sprite_state[k] = 0;
            follower_indicator = 4;
            LoadGfx.LoadFollowerGraphics();
            follower_indicator = 0;
        } else {
            sprite_state[k] = 0;
            LoadGfx.LoadFollowerGraphics();
        }
    }
    // C: sprite_main.c:8141 SpritePrep_NiceBee
    private static void Prep_NiceBee(int k)
    {
        byte or_bottle = (byte)(Ram.Get_link_bottle_info(0) | Ram.Get_link_bottle_info(1) | Ram.Get_link_bottle_info(2) | Ram.Get_link_bottle_info(3));
        if ((or_bottle & 8) != 0) sprite_state[k] = 0;
        sprite_E[k]++; sprite_ignore_projectile[k]++;
    }
    // C: sprite_main.c:8062
    private static void Prep_PedestalPlaque(int k)  // 8690d6
    {
        sprite_ignore_projectile[k]++;
        if (OpenWorld.AreaOf(k) == 48)
            sprite_x_lo[k] += 7;
    }
    // C: sprite_main.c:7452 SpritePrep_PurpleChest
    private static void Prep_PurpleChest(int k)
    {
        if (follower_indicator != 12 && (sram_progress_indicator_3 & 16) == 0 && (sram_progress_indicator_3 & 32) != 0)
            sprite_ignore_projectile[k]++;
        else
            sprite_state[k] = 0;
    }
    // C: sprite_main.c:7426
    private static void Prep_BombShoppe(int k)  // 8689df
    {
        sprite_ignore_projectile[k]++;
        Sprite.SpriteSpawnInfo info;
        int j = Sprite.Sprite_SpawnDynamically(k, 0xb5, out info);
        if (j >= 0) {
            Sprite.Sprite_SetX(j, (ushort)(info.r0_x - 24));
            Sprite.Sprite_SetY(j, (ushort)(info.r2_y - 24));
            sprite_subtype2[j] = 1;
            sprite_ignore_projectile[j] = 1;
        }
        if (ParallelWorlds.On ? link_has_crystals != 0 : (link_has_crystals & 5) == 5 && ((sram_progress_indicator_3 & 32) != 0 || GameFaults.Corrected(GameFaults.BigBombNeedsSmiths))) {
            int j2 = Sprite.Sprite_SpawnDynamically(k, 0xb5, out info);
            if (j2 >= 0) {
                Sprite.Sprite_SetX(j2, (ushort)(info.r0_x - 56));
                Sprite.Sprite_SetY(j2, (ushort)(info.r2_y - 24));
                sprite_subtype2[j2] = 2;
                sprite_ignore_projectile[j2] = 2;
            }
        }
    }
    // C: sprite_main.c:7739 SpritePrep_Kiki
    private static void Prep_Kiki(int k)
    {
        sprite_ignore_projectile[k]++;
        if ((Ram.Get_save_ow_event_info(OpenWorld.AreaOf(k)) & 0x20) != 0)
            sprite_state[k] = 0;
    }
    // C: sprite_main.c:7395 SpritePrep_BlindMaiden
    private static void Prep_BlindMaiden(int k)
    {
        if ((Ram.Get_save_dung_info(0xac) & 0x800) == 0) {
            sprite_ignore_projectile[k]++;
            if (GameCode.Has(CodeDifference.FakeMaidenAnyFollower) && !GameFaults.Corrected(GameFaults.FollowerHidesOthers) ? follower_indicator == 0 : follower_indicator != 6) {
                follower_indicator = 6; if (!GameCode.Has(CodeDifference.FakeMaidenAnyFollower)) follower_dropped = 0; tagalong_var5 = 0;
                LoadGfx.LoadFollowerGraphics(); Tagalong.Follower_Initialize();
                follower_indicator = 0; return;
            }
        }
        sprite_state[k] = 0;
    }
    // C: sprite_main.c:7441 SpritePrep_BullyAndVictim
    private static void Prep_BullyAndVictim(int k)
    {
        SpawnBully(k); sprite_ignore_projectile[k]++;
    }
    // C: sprite_main.c:7694 SpritePrep_Whirlpool
    private static void Prep_Whirlpool(int k) { sprite_ignore_projectile[k]++; sprite_A[k] = 1; }
    // C: sprite_main.c:7638
    private static readonly byte[] kShopKeeperWhere = { 0xf, 0x10, 0, 6, 0x18, 0x12, 0x1e, 0xff, 0x1f, 0x23, 0x24, 0x25, 0x27 };
    private static void Prep_Shopkeeper(int k)  // 868bf1
    {
        sprite_ignore_projectile[k]++;
        sprite_flags2[k] |= 2;
        sprite_oam_flags[k] |= 12;
        sprite_flags3[k] |= 16;
        byte room = (byte)RoomStore.Here;
        int j = Util.FindInByteArray(kShopKeeperWhere, room, 13);
        switch (j) {
        case 0:
            SpriteMain.ShopKeeper_SpawnShopItem(k, 0, 7);
            SpriteMain.ShopKeeper_SpawnShopItem(k, 1, 8);
            SpriteMain.ShopKeeper_SpawnShopItem(k, 2, 12);
            break;
        case 1:
            SpriteMain.ShopKeeper_SpawnShopItem(k, 0, 9);
            SpriteMain.ShopKeeper_SpawnShopItem(k, 1, 13);
            SpriteMain.ShopKeeper_SpawnShopItem(k, 2, 11);
            break;
        case 2:
            sprite_subtype2[k] = 4;
            minigame_credits = 0xff;
            break;
        case 3:
            sprite_subtype2[k] = sprite_graphics[k] = 1;
            minigame_credits = 0xff;
            break;
        case 4:
            sprite_subtype2[k] = 3;
            minigame_credits = 0xff;
            break;
        case 5: case 7: case 8:
            SpriteMain.ShopKeeper_SpawnShopItem(k, 0, 7);
            SpriteMain.ShopKeeper_SpawnShopItem(k, 1, 10);
            SpriteMain.ShopKeeper_SpawnShopItem(k, 2, 12);
            break;
        case 6: case 9: case 12:
            sprite_subtype2[k] = 2;
            break;
        case 10:
            sprite_subtype2[k] = 5;
            break;
        case 11:
            sprite_subtype2[k] = 6;
            break;
        }
    }
    // C: sprite_main.c:7380 SpritePrep_Vitreous
    private static void Prep_Vitreous(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        Prep_MoveDown_8px_Right8px(k); sprite_y_lo[k] -= 16;
        SpriteMain.Vitreous_SpawnSmallerEyes(k); sprite_ignore_projectile[k]++;
    }
    // C: sprite_main.c:7325 SpritePrep_MiniVitreous
    private static void Prep_MiniVitreous(int k) { Sprite.Sprite_ReturnIfBossFinished(k); }
    // C: sprite_main.c:7367 SpritePrep_Catfish
    private static void Prep_Catfish(int k)
    {
        Prep_MoveDown_8px_Right8px(k); sprite_y_lo[k] -= 12; Prep_IgnoreProjectiles(k);
    }
    // C: sprite_main.c:7374 SpritePrep_CutsceneAgahnim
    private static void Prep_CutsceneAgahnim(int k)
    {
        if ((dung_savegame_state_bits & 0x4000) != 0)
            sprite_state[k] = 0;
        else { CutsceneAgahnim_SpawnZeldaOnAltar(k); sprite_ignore_projectile[k]++; }
    }
    // C: sprite_main.c:7330 SpritePrep_Gibo
    private static void Prep_Gibo(int k) { sprite_z[k] = 16; sprite_G[k] = 8; }
    // C: sprite_main.c:7316 SpritePrep_Pokey
    private static void Prep_Pokey(int k)
    {
        ReadOnlySpan<sbyte> kXV = [16, -16, 16, -16]; sbyte[] kYV = { 16, 16, -16, -16 };
        sprite_A[k] = 3; sprite_B[k] = 8;
        int j = Misc.GetRandomNumber() & 3;
        sprite_x_vel[k] = unchecked((byte)kXV[j]); sprite_y_vel[k] = unchecked((byte)kYV[j]);
    }
    // C: sprite_main.c:7790
    private static void Prep_BigFairy(int k)  // 868dc6
    {
        sprite_z[k] = 24;
        Prep_MoveDown_8px_Right8px(k);
        sprite_ignore_projectile[k]++;
    }
    // C: sprite_main.c:7751 SpritePrep_Tektite
    private static void Prep_Tektite(int k)
    {
        ReadOnlySpan<byte> kOF = [9, 7]; byte[] kHP = { 8, 12 }; byte[] kBD = { 3, 5 };
        int j; sprite_A[k] = (byte)(j = (sprite_x_lo[k] >> 4) & 1);
        sprite_oam_flags[k] = kOF[j]; sprite_health[k] = kHP[j]; sprite_bump_damage[k] = kBD[j];
        Sprite.Sprite_ApplySpeedTowardsLink(k, 16); sprite_z_vel[k] = 32; sprite_ai_state[k]++;
    }
    // C: sprite_main.c:7780 SpritePrep_Chainchomp
    // C: sprite_main.c:7778
    private static void Prep_Chainchomp_bounce(int k)  // 868dc1
    {
        int i = k * 8;
        for (int j = 5; j >= 0; j--, i++) {
            SpriteTrails.ChainX(i) = cur_sprite_x;
            SpriteTrails.ChainY(i) = cur_sprite_y;
        }
        sprite_A[k] = sprite_x_lo[k];
        sprite_B[k] = sprite_x_hi[k];
        sprite_C[k] = sprite_y_lo[k];
        sprite_G[k] = sprite_y_hi[k];
    }
    // C: sprite_main.c:8155 SpritePrep_Trinexx
    private static void Prep_Trinexx(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        SpriteMain.TrinexxComponents_Initialize(k);
        for (int i = 15; i >= 0; i--) alt_sprite_state[i] = 0;
    }
    // C: sprite_main.c:7305 SpritePrep_Blind
    private static void Prep_Blind(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        SpritePrep_Blind_PrepareBattle(k);
    }
    // C: sprite_main.c:7297 SpritePrep_Swamola
    private static void Prep_Swamola(int k)
    {
        SpritePrep_Swamola_InitializeSegments(k); Prep_Kyameron(k);
    }
    // C: sprite_main.c:8169 SpritePrep_RockStal
    private static void Prep_RockStal(int k)
    {
        sprite_y_vel[k] = unchecked((byte)-16); Sprite.Sprite_MoveY(k); sprite_y_vel[k] = 0;
    }
    // C: sprite_main.c:7617
    private static void Prep_DiggingGameGuy_bounce(int k)  // 868bbf
    {
        if (link_y_coord < Sprite.Sprite_GetY(k)) {
            sprite_ai_state[k] = 5;
            sprite_x_lo[k] -= 9;
            sprite_graphics[k] = 1;
        }
        sprite_ignore_projectile[k]++;
    }
    // C: sprite_main.c:7310 SpritePrep_Ganon
    private static void Prep_Ganon(int k)
    {
        if (Sprite.Sprite_ReturnIfBossFinished(k)) return;
        SpriteMain.Ganon_HandleAnimation_Idle(k);
        sprite_delay_main[k] = 128; sprite_room[k] = 2; music_control = 0x1e;
    }
    // C: sprite_main.c:8136 (empty)
    private static void Prep_ShieldPickup(int k)  // 869174
    {
    }
    // C: sprite_main.c:6365 SpritePrep_Mushroom
    private static void Prep_Mushroom(int k)  // 85ee53
    {
        // port: MushroomOnce - gone once taken (Link holds it, or the witch has it: room 0x109's flag)
        if (GearStory.Mushroom >= 2 || (Features.enhanced_features0 & Features.kFeatures0_MushroomOnce) != 0
                && (GearStory.Mushroom != 0 || (Get_save_dung_info(0x109) & 0x80) != 0)) {
            sprite_state[k] = 0;
        } else {
            sprite_graphics[k] = 0;
            sprite_oam_flags[k] |= 8;
            sprite_ignore_projectile[k]++;
        }
    }
    // C: confirmed empty in reference
    private static void Prep_FakeSword(int k) { }
    // C: sprite_main.c:6722 SpritePrep_PotionShop
    private static void Prep_PotionShop(int k)  // 85f529
    {
        SpriteMain.MagicShopAssistant_SpawnPowder(k);
        if (!SpriteMain.MagicShop_SpawnWare(k, 1, 15))   // port: a mod's wares there (Api.Shops)
            SpriteMain.MagicShopAssistant_SpawnGreenCauldron(k);
        if (!SpriteMain.MagicShop_SpawnWare(k, 2, 16))
            SpriteMain.MagicShopAssistant_SpawnBlueCauldron(k);
        if (!SpriteMain.MagicShop_SpawnWare(k, 0, 14))
            SpriteMain.MagicShopAssistant_SpawnRedCauldron(k);
        sprite_ignore_projectile[k]++;
    }
    // C: confirmed empty in reference
    private static void Prep_ThrowableScenery(int k) { }
    // C: sprite_main.c:1590 SpritePrep_MedallionTable
    private static void Prep_MedallionTable(int k)
    {
        sprite_ignore_projectile[k]++;
        if (OpenWorld.AreaOf(k) != 3) {
            sprite_x_lo[k] += 8;
            if (GearStory.Bombos != 0) {
                sprite_graphics[k] = 4;
                sprite_ai_state[k] = 3;
            }
        } else {
            if (GearStory.Ether != 0) {
                sprite_graphics[k] = 4;
                sprite_ai_state[k] = 3;
            }
        }
    }

    // =====================================================================
    // Helper functions called by prep routines
    // =====================================================================

    // C: sprite_main.c:24902 SpawnBully
    private static void SpawnBully(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xB9, out Sprite.SpriteSpawnInfo info);
        if (j >= 0) {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_subtype2[j] = 2; sprite_head_dir[j] = (byte)k;
            sprite_ignore_projectile[j] = 1;
        }
    }

    // C: sprite_main.c:17664 CutsceneAgahnim_SpawnZeldaOnAltar
    private static void CutsceneAgahnim_SpawnZeldaOnAltar(int k)
    {
        sprite_x_lo[k] += 8; sprite_y_lo[k] += 6;
        int j = Sprite.Sprite_SpawnDynamically(k, 0xc1, out Sprite.SpriteSpawnInfo info);
        if (j >= 0) {
            sprite_A[j] = 1; sprite_ignore_projectile[j] = 1;
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_y_lo[j] = (byte)(info.r2_y + 40);
            sprite_flags2[j] = 0; sprite_oam_flags[j] = 12;
        }
    }

    // C: sprite_main.c:15374 SpritePrep_Blind_PrepareBattle
    private static void SpritePrep_Blind_PrepareBattle(int k)
    {
        if (GameHost.Enemies.BlindFightsAtOnce()   // port: a mod's boss shuffle (Api.BossFights)
            || follower_indicator != 6 && (dung_savegame_state_bits & 0x2000) != 0) {
            sprite_delay_aux2[k] = 96; sprite_C[k] = 1; sprite_D[k] = 2;
            sprite_head_dir[k] = 4; sprite_graphics[k] = 7; byte_7E0B69 = 0;
        } else {
            sprite_state[k] = 0;
        }
    }

    // C: sprite_main.c:15202 SpritePrep_Swamola_InitializeSegments
    private static void SpritePrep_Swamola_InitializeSegments(int k)
    {
        if (k >= SpriteTrails.SwamolaSlots) { SpriteTrails.Gather(k); return; }   // port: a slot past the game's tables
        int j;
        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0) {
            j = k * 32;
        } else {
            ReadOnlySpan<byte> kBuggy = [0x1c, 0xa9, 0x03, 0x9d, 0x90, 0x0d];
            j = kBuggy[k];
        }
        for (int i = 0; i < 32; i++, j++) {
            Ram.Set_swamola_x_lo(j, sprite_x_lo[k]); Ram.Set_swamola_x_hi(j, sprite_x_hi[k]);
            Ram.Set_swamola_y_lo(j, sprite_y_lo[k]); Ram.Set_swamola_y_hi(j, sprite_y_hi[k]);
        }
    }

    // Access bridge for SpriteMain (Sprite_18_MiniMoldorm)
    internal static void SpritePrep_MiniMoldorm_bounce_ext(int k) => Prep_MiniMoldorm_bounce(k);
}
