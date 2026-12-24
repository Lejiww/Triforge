using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.ZeldaRtl;

namespace Triforge.ZeldaGame;

/// <summary>
/// All individual sprite/enemy/NPC/boss implementations.
/// Ported from zelda3-reference/src/sprite_main.c (25,878 lines)
/// Split into partial classes for manageability.
/// </summary>
public static partial class SpriteMain
{
    private static bool sign8(int v) => (v & 0x80) != 0;
    private static bool sign16(int v) => (v & 0x8000) != 0;

    // Main dispatch - called from Sprite.SpriteActive_Main
    public static void SpriteActive_Main(int k)
    {
        if (GameHost.Enemies.LosesLink(k))
            LostLink.Run(k, SpriteActive_Behave);   // port: a mod's sprite that does not know where Link is
        else
            SpriteActive_Behave(k);
    }

    private static void SpriteActive_Behave(int k)
    {
        if (k >= ExtSpriteSlots.First && ExtSpriteSlots.ActiveRoutine != null && ExtSpriteSlots.IsGame[k] == 0)
        {
            ExtSpriteSlots.ActiveRoutine(k);   // port: a mod's sprite (only in the extra slots; game types there run below)
            return;
        }
        if (GameHost.Enemies.RunsOwnBehavior(k))
            return;   // port: a mod's behavior for this game sprite type
        byte type = sprite_type[k];
        if (type < kSpriteActiveRoutines.Length)
            kSpriteActiveRoutines[type](k);
    }

    /// <summary>The game's own behavior of active sprite k this frame (for a mod's behavior that runs it too).</summary>
    public static void RunGameRoutine(int k)   // port: the modding API's behaviors
    {
        byte type = sprite_type[k];
        if (type < kSpriteActiveRoutines.Length)
            kSpriteActiveRoutines[type](k);
    }

    // Dispatch table - 243 sprite types
    private static readonly Action<int>[] kSpriteActiveRoutines = new Action<int>[243];

    public static void InitDispatchTable()
    {
        // Fill with default stub
        for (int i = 0; i < kSpriteActiveRoutines.Length; i++)
            kSpriteActiveRoutines[i] = Sprite_Stub;

        // Will be populated by partial class files
        RegisterHandlers_Part1(); // Lines 1-5200
        RegisterHandlers_Part2(); // Lines 5200-10400
        RegisterHandlers_Part3(); // Lines 10400-15600
        RegisterHandlers_Part4(); // Lines 15600-20800
        RegisterHandlers_Part5(); // Lines 20800-25878
    }

    private static void Sprite_Stub(int k) { }

    // These will be defined in partial class files
    static partial void RegisterHandlers_Part1();
    static partial void RegisterHandlers_Part2();
    static partial void RegisterHandlers_Part3();
    static partial void RegisterHandlers_Part4();
    static partial void RegisterHandlers_Part5();

    public static int Sprite_SpawnSuperficialBombBlast(int k)
    {
        Sprite.SpriteSpawnInfo info;
        int j = Sprite.Sprite_SpawnDynamically(k, 0x4a, out info);
        if (j >= 0)
        {
            sprite_state[j] = 6;
            sprite_delay_aux1[j] = 31;
            sprite_C[j] = 3;
            sprite_flags2[j] = 3;
            sprite_oam_flags[j] = 4;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x15);
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
        }
        return j;
    }
}
