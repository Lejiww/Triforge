using System.Collections.Generic;
using System.Linq;
using RomDiff.Emulation;
using static RomDiff.Versions.Zelda3PatchPlaces;

namespace RomDiff.Versions;

/// <summary>
/// zelda3's PatchRom (src/zelda_cpu_infra.c), for any version: the C, and so the port, is the USA's ROM with these
/// patches, so a version's original ROM is compared with them too. Each patch is written once here; a version gives
/// where each one is (<see cref="Zelda3PatchPlaces"/>) and where its BRK hooks moved. Every write checks what it
/// replaces (<see cref="RomImage"/>).
/// </summary>
public static class Zelda3Patches
{
    /// <summary>The instructions snes/cpu.c's hooks run by hand, at their USA address, with the opcode a BRK takes the
    /// place of.</summary>
    public static readonly IReadOnlyList<(int Usa, byte Opcode, string What)> Hooks =
    [
        (0x05DEC7, 0xb9, "Uncle_AtHome reads random memory"),
        (0x09BE5E, 0xa9, "Overlord05_FallingStalfos: sprite_D uninitialized"),
        (0x1AF9A4, 0x69, "Lanmola_SpawnShrapnel: undefined carry"),
        (0x1E8A46, 0xe5, "Helmasaur: carry junk"),
        (0x1E8A52, 0xe5, "Helmasaur: carry junk"),
        (0x09A966, 0x64, "Follower_AnimateMovement: scratch uninitialized"),
        (0x1DE0E5, 0xb0, "GreatCatfish_ConversateThenSubmerge: carry"),
        (0x06D0B6, 0xe9, "Sprite_CommonItemPickup: carry chain"),
        (0x06D0C6, 0xe9, "Sprite_CommonItemPickup: carry chain"),
        (0x1D8F29, 0x69, "ADC instead of ADD"),
        (0x1DDBD3, 0x69, "ADC instead of ADD"),
        (0x1DF856, 0x69, "ADC instead of ADD"),
        (0x1E88DA, 0x65, "ADC instead of ADD"),
        (0x06ED0B, 0x69, "ADC instead of ADD"),
        (0x1DC812, 0x69, "ADC instead of ADD"),
        (0x09B46C, 0x69, "ADC instead of ADD"),
        (0x09B478, 0x69, "ADC instead of ADD"),
        (0x09B468, 0xe5, "SBC instead of SUB"),
        (0x09B46A, 0xe5, "SBC instead of SUB"),
        (0x09B474, 0xe5, "SBC instead of SUB"),
        (0x09B476, 0xe5, "SBC instead of SUB"),
        (0x09B60C, 0xe9, "SBC instead of SUB"),
        (0x08F708, 0xc8, "scratch_c not initialized"),
        (0x1DCDEB, 0x8a, "Y destroyed earlier"),
        (0x07B269, 0xe8, "Link_APress_LiftCarryThrow reads out of bounds"),
    ];

    public static void Apply(RomImage rom, Zelda3PatchPlaces at, IReadOnlyList<AddressMove> hookSites)
    {
        FixUninitializedRead(rom, at);
        GuardMap16Stripes(rom, at);
        UseBetterRandomNumbers(rom, at);
        PreserveScratchAroundMapUpdate(rom, at);
        DefineUndefinedReads(rom, at);
        RunUndefinedReadsAsHooks(rom, hookSites);
        FixRegisterClobbers(rom, at);
        ReadSoundChipStateFromRam(rom, at);
        SkipSongBankUpload(rom, at);
        FixDesertPrayerHdmaClear(rom, at);
        RelocateVariables(rom, at);
        RebuildHudInsteadOfUpdate(rom, at);
        DecompressOnlyRealSheets(rom, at);
    }

    /// <summary>A read of uninitialized memory: the branch moved after the load (USA rom+0x36434).</summary>
    private static void FixUninitializedRead(RomImage rom, Zelda3PatchPlaces at)
    {
        int place = at.UninitializedRead;
        rom.ReplaceByte(place, 0xb0, 0xb0);
        rom.Move(place + 2, place, 7);
        rom.Write(place + 7, 0xb0, 0x40 - 7);
    }

    /// <summary>BufferAndBuildMap16Stripes_Y reads bad memory with a negative index: its 4 stores through a guard.</summary>
    private static void GuardMap16Stripes(RomImage rom, Zelda3PatchPlaces at)
    {
        Require(at.Map16StripeStores.Length == 4, "Map16StripeStores (4)");
        int guard = at.Map16StripeGuard;
        rom.WriteInFreeSpace(guard,
            0xc0, 0x00, 0x20,   // CPY #$2000
            0x90, 0x03,         // BCC +3
            0xa9, 0x00, 0x00,   // LDA #$0000
            0x9d, 0x00, 0x05,   // STA $0500,X
            0x60);              // RTS
        foreach (int store in at.Map16StripeStores)
        {
            rom.ReplaceByte(store, 0x9d, 0x20);                        // STA $0500,X -> JSR guard
            rom.ReplaceWord(store + 1, 0x0500, Operand16(guard));
        }
    }

    /// <summary>zelda3's random number generator, jumped to from the game's.</summary>
    private static void UseBetterRandomNumbers(RomImage rom, Zelda3PatchPlaces at)
    {
        int routine = at.RandomGenerator;
        rom.WriteInFreeSpace(routine,
            0xad, 0xa1, 0x0f,   // LDA $0FA1
            0x18, 0x65, 0x1a,   // CLC : ADC $1A (frame counter)
            0x4a,               // LSR
            0xb0, 0x02,         // BCS +2
            0x49, 0xb8,         // EOR #$B8
            0x8d, 0xa1, 0x0f,   // STA $0FA1
            0x18, 0x6b);        // CLC : RTL
        rom.ReplaceByte(at.RandomNumbers, 0xad, 0x4c);                 // LDA $2137 -> JMP routine
        rom.ReplaceWord(at.RandomNumbers + 1, 0x2137, Operand16(routine));
    }

    /// <summary>SmashRockPile_fromLift: Overworld_DoMapUpdate32x32_B destroys R0 and R2; called through a routine
    /// that keeps them.</summary>
    private static void PreserveScratchAroundMapUpdate(RomImage rom, Zelda3PatchPlaces at)
    {
        int keeper = at.ScratchKeeper, update = at.MapUpdateRoutine;
        rom.WriteInFreeSpace(keeper,
            0xa5, 0x00, 0x48,                                                  // LDA $00 : PHA
            0xa5, 0x02, 0x48,                                                  // LDA $02 : PHA
            0x22, (byte)update, (byte)(update >> 8), Bank(update),             // JSL Overworld_DoMapUpdate32x32_B
            0xc2, 0x30,                                                        // REP #$30
            0x68, 0x85, 0x02,                                                  // PLA : STA $02
            0x68, 0x85, 0x00,                                                  // PLA : STA $00
            0x6b);                                                             // RTL
        rom.ReplaceByte(at.MapUpdateCall, 0x22, 0x22);
        rom.ReplaceWord(at.MapUpdateCall + 1, Operand16(update), Operand16(keeper));
        rom.ReplaceByte(at.MapUpdateCall + 3, Bank(update), Bank(keeper));
    }

    /// <summary>Instructions that read undefined values, replaced.</summary>
    private static void DefineUndefinedReads(RomImage rom, Zelda3PatchPlaces at)
    {
        rom.ReplaceByte(at.TalkingTreeRead, 0xbd, 0xb9);                // TalkingTree_SpitBomb: LDA abs,Y
        rom.ReplaceByte(at.AgahnimCloneReturn, 0x6b, 0xa2);             // Palette_AgahnimClone keeps X: LDX #3 : RTL
        rom.WriteInFreeSpace(at.AgahnimCloneReturn + 1, 0x03, 0x6b);
    }

    /// <summary>The instructions snes/cpu.c's hooks run by hand: a BRK in place of each, where the version has it.</summary>
    private static void RunUndefinedReadsAsHooks(RomImage rom, IReadOnlyList<AddressMove> hookSites)
    {
        foreach (var (usa, opcode, _) in Hooks)
        {
            int here = hookSites.FirstOrDefault(m => m.Usa == usa) is { What: not null } moved ? moved.Here : usa;
            rom.ReplaceByte(here, opcode, opcode);
            rom.Breakpoint(here);
        }
    }

    /// <summary>Routines that destroy a register their callers keep using.</summary>
    private static void FixRegisterClobbers(RomImage rom, Zelda3PatchPlaces at)
    {
        int smithy = at.SmithyCall;                                     // Smithy_Frog: PLX before the call
        rom.ReplaceByte(smithy, 0x22, 0x22);
        rom.ReplaceByte(smithy + 4, 0xfa, 0xfa);
        rom.Move(smithy, smithy + 1, 4);
        rom.Write(smithy, 0xfa);
        rom.ReplaceWord(at.AncillaScratch, 0x0e85, 0xfada);             // AncillaAdd: STA $0E -> PHX : PLX
        rom.ReplaceWord(at.AncillaScratch + 3, 0x0ea5, 0xfada);         //   LDA $0E -> PHX : PLX
    }

    /// <summary>The ancilla code reads the sound chip's port 0: zelda3 keeps it at $0648.</summary>
    private static void ReadSoundChipStateFromRam(RomImage rom, Zelda3PatchPlaces at)
    {
        foreach (int read in at.SoundChipReads)
            rom.ReplaceWord(read, 0x2140, 0x0648);
    }

    /// <summary>LoadSongBank waits on the sound chip, which is not emulated: an RTS.</summary>
    private static void SkipSongBankUpload(RomImage rom, Zelda3PatchPlaces at) => rom.ReplaceByte(at.SongBankUpload, 0x08, 0x60);

    /// <summary>CleanUpAndPrepDesertPrayerHDMA clears too much.</summary>
    private static void FixDesertPrayerHdmaClear(RomImage rom, Zelda3PatchPlaces at) =>
        rom.ReplaceWord(at.DesertPrayerClear, 0x01df, 0x01cf);

    /// <summary>zelda3 moved variables to make room (5 door debris instead of 2; ancilla_arr22/23 merged with
    /// boomerang_arr1).</summary>
    private static void RelocateVariables(RomImage rom, Zelda3PatchPlaces at)
    {
        void Move(ushort from, ushort to, int[] operands)
        {
            foreach (int operand in operands)
                rom.ReplaceWord(operand, from, to);
        }
        Move(0x3b6, 0x728, at.DoorDebrisX);
        Move(0x3b7, 0x729, at.DoorDebrisXHigh);
        Move(0x3ba, 0x732, at.DoorDebrisY);
        Move(0x3be, 0x73c, at.DoorDebrisDirection);
        Move(0x3c0, 0x741, at.AncillaArr26);
        Move(0x3c2, 0x746, at.AncillaArr25);
        Move(0x3e1, 0x74b, at.AncillaArr22);
        foreach (int operand in at.AncillaArr23)
            rom.ReplaceByte(operand, 0xd2, 0xcf);
    }

    /// <summary>The C rebuilds the HUD where the ROM only updates it.</summary>
    private static void RebuildHudInsteadOfUpdate(RomImage rom, Zelda3PatchPlaces at) =>
        rom.ReplaceWord(at.HudCall, Operand16(at.HudUpdateOnly), Operand16(at.HudRebuild));

    /// <summary>Decomp_spr never on tile sheets under 12: a check before it.</summary>
    private static void DecompressOnlyRealSheets(RomImage rom, Zelda3PatchPlaces at)
    {
        int check = at.DecompressCheck, routine = at.DecompressRoutine;
        rom.WriteInFreeSpace(check,
            0xc0, 0x0c,                                     // CPY #$0C
            0xb0, 0x02,                                     // BCS +2
            0xa0, 0x0c,                                     // LDY #$0C
            0x4c, (byte)routine, (byte)(routine >> 8));     // JMP Decomp_spr_low
        rom.ReplaceWord(at.DecompressCall, Operand16(routine), Operand16(check));
    }
}
