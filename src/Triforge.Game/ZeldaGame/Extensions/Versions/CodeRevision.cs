using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.ZeldaGame;

/// <summary>
/// A version of the game's code: the differences it has from the C's (<see cref="CodeDifference"/>). Its name is the
/// one the game's data carries (Triforge.RomData's RomLayout.CodeRevision, written in zelda3_assets.tables); the USA's
/// has none. Another version is one more line in <see cref="All"/>, its differences named (new ones added to
/// CodeDifference and ported where they are).
/// </summary>
public sealed class CodeRevision
{
    /// <summary>The name its data carries (us, jp10, fr...).</summary>
    public string Name { get; }
    /// <summary>For the player and the logs.</summary>
    public string Label { get; }
    /// <summary>Its differences from the C's code.</summary>
    public IReadOnlyCollection<CodeDifference> Differences { get; }

    private readonly bool[] _has;

    private CodeRevision(string name, string label, params CodeDifference[] differences)
    {
        Name = name;
        Label = label;
        Differences = differences;
        _has = new bool[Enum.GetValues<CodeDifference>().Length];
        foreach (var d in differences)
            _has[(int)d] = true;
    }

    /// <summary>Its code has that difference.</summary>
    public bool Has(CodeDifference d) => _has[(int)d];

    /// <summary>The USA's code: the C's.</summary>
    public static readonly CodeRevision Usa = new("us", "USA");

    /// <summary>The Japanese first version (the speedrunners'): the glitches later versions fixed, without the USA's
    /// additions.</summary>
    public static readonly CodeRevision Japan10 = new("jp10", "Japan 1.0",
        CodeDifference.PitFallVulnerable,
        CodeDifference.FakeFlippers,
        CodeDifference.SuperBunny,
        CodeDifference.ItemDash,
        CodeDifference.MirrorBlockErase,
        CodeDifference.OutdoorSpikesWhileKnockedBack,
        CodeDifference.CarriedSpriteWholeLayer,
        CodeDifference.OverworldTransitionAddsSubmodule,
        CodeDifference.OverworldMusicByRules,
        CodeDifference.SpecialOverworldGroveOnly,
        CodeDifference.CastleGateKeepsWorldCache,
        CodeDifference.BirdResetsDroppedFollower,
        CodeDifference.DrowningRestoresCameraOutdoors,
        CodeDifference.StairsKeepSpinSparkle,
        CodeDifference.DungeonLoadKeepsSounds,
        CodeDifference.SlashAnyDoor,
        CodeDifference.WallmasterClearsSpeedOnce,
        CodeDifference.CuccoLandingReturns,
        CodeDifference.FakeMaidenAnyFollower,
        CodeDifference.FortuneTellerSilentNo,
        CodeDifference.AttractSpearGuardsOnly,
        CodeDifference.TitleWithoutSword,
        CodeDifference.TitleOlderPaletteSets,
        CodeDifference.AttractWithoutOverworldPalette,
        CodeDifference.BombRecoilKeepsAltitude,
        CodeDifference.BombTossAnyBomb,
        CodeDifference.NoBombRipples,
        CodeDifference.LodgedArrowWaitsLonger,
        CodeDifference.DecompressorPointerKept,
        CodeDifference.DeathKeepsSongQueue,
        CodeDifference.DeathWithZeldaChangesNothing,
        CodeDifference.GameOverKeepsSpritePalette,
        CodeDifference.GameOverFairyFurtherRight,
        CodeDifference.AbilityTextInFours,
        CodeDifference.SelectedItemOnlyWithItems,
        CodeDifference.MenuCursorHeldByDirectionsOnly,
        CodeDifference.SecondPadDeletesItem,
        CodeDifference.RasterInterruptAt56,
        CodeDifference.JapaneseText,
        CodeDifference.JapaneseFileSelect);

    /// <summary>The Japanese second version (Rev 1): Japan 1.0's code with most of its glitches fixed as the USA has
    /// them (falling into pits, fake flippers, item dash, mirror block erase, outdoor spikes while knocked back, bush
    /// toss, overworld YBA, the bird and the dropped follower, the castle gate's world cache, the dungeon's sounds, the
    /// stairs' sparkle, the cucco's landing, the fake maiden, the game over's palette, the special overworld's music);
    /// its music by rules keeps the haunted grove's song after a mosaic. Found by comparing its code with Japan 1.0's
    /// (tools/RomData/compare_code.py --from).</summary>
    public static readonly CodeRevision Japan11 = new("jp11", "Japan 1.1",
        CodeDifference.SuperBunny,
        CodeDifference.OverworldMusicByRules,
        CodeDifference.MosaicKeepsSongOnGroveAndFalls,
        CodeDifference.FlippersCheckedFirst,
        CodeDifference.DrowningRestoresCameraOutdoors,
        CodeDifference.SlashAnyDoor,
        CodeDifference.WallmasterClearsSpeedOnce,
        CodeDifference.FortuneTellerSilentNo,
        CodeDifference.AttractSpearGuardsOnly,
        CodeDifference.TitleWithoutSword,
        CodeDifference.TitleOlderPaletteSets,
        CodeDifference.AttractWithoutOverworldPalette,
        CodeDifference.BombRecoilKeepsAltitude,
        CodeDifference.BombTossAnyBomb,
        CodeDifference.NoBombRipples,
        CodeDifference.LodgedArrowWaitsLonger,
        CodeDifference.DecompressorPointerKept,
        CodeDifference.DeathKeepsSongQueue,
        CodeDifference.DeathWithZeldaChangesNothing,
        CodeDifference.GameOverFairyFurtherRight,
        CodeDifference.AbilityTextInFours,
        CodeDifference.SelectedItemOnlyWithItems,
        CodeDifference.MenuCursorHeldByDirectionsOnly,
        CodeDifference.SecondPadDeletesItem,
        CodeDifference.RasterInterruptAt56,
        CodeDifference.JapaneseText,
        CodeDifference.JapaneseFileSelect);

    /// <summary>The Japanese third version (Rev 2): Japan 1.1's code with more glitches fixed as the USA has them
    /// (super bunny, the slash on any door, the drowning's camera outdoors, the Wallmaster's speeds, the song queue
    /// after dying in a cave, the flippers' check) and two changes of its own (the mirror's portal, Ganon's torches).
    /// Found by comparing its code with Japan 1.1's.</summary>
    public static readonly CodeRevision Japan12 = new("jp12", "Japan 1.2",
        CodeDifference.OverworldMusicByRules,
        CodeDifference.MosaicKeepsSongOnGroveAndFalls,
        CodeDifference.MirrorPortalInOverworldModuleOnly,
        CodeDifference.GanonTorchesBeforeHisBlink,
        CodeDifference.FortuneTellerSilentNo,
        CodeDifference.AttractSpearGuardsOnly,
        CodeDifference.TitleWithoutSword,
        CodeDifference.TitleOlderPaletteSets,
        CodeDifference.AttractWithoutOverworldPalette,
        CodeDifference.BombRecoilKeepsAltitude,
        CodeDifference.BombTossAnyBomb,
        CodeDifference.NoBombRipples,
        CodeDifference.LodgedArrowWaitsLonger,
        CodeDifference.DecompressorPointerKept,
        CodeDifference.DeathWithZeldaChangesNothing,
        CodeDifference.GameOverFairyFurtherRight,
        CodeDifference.AbilityTextInFours,
        CodeDifference.SelectedItemOnlyWithItems,
        CodeDifference.MenuCursorHeldByDirectionsOnly,
        CodeDifference.SecondPadDeletesItem,
        CodeDifference.RasterInterruptAt56,
        CodeDifference.JapaneseText,
        CodeDifference.JapaneseFileSelect);

    /// <summary>The PAL versions' code (Europe, France, Germany): the USA's with Japan 1.2's two last changes and its
    /// own for 50 frames a second - its timings and speeds are its operands (VersionTables), these its other changes;
    /// and the fake maiden of Japan 1.0 still there.</summary>
    private static readonly CodeDifference[] PalCode =
    {
        CodeDifference.MirrorPortalInOverworldModuleOnly,
        CodeDifference.GanonTorchesBeforeHisBlink,
        CodeDifference.FakeMaidenAnyFollower,
        CodeDifference.IntroSkippedFromItsFourthStep,
        CodeDifference.DungeonMapRunsGameFromStep7,
        CodeDifference.PalTriforceRoom,
        CodeDifference.TriforceRoomSideTrianglesRise,
        CodeDifference.BonkItemStartsFalling,
        CodeDifference.HoboAddsToSlot0Projectiles,
        CodeDifference.CatfishItemOnlyForLinkOnGround,
        CodeDifference.CatfishRumbleAsSoundEffect,
        CodeDifference.KikiFallsFaster,
        CodeDifference.DoorPageCountedAlways,
        CodeDifference.TurtleRockEntranceShorter,
        CodeDifference.CreditsScrollPalCadence,
        CodeDifference.CreditsPalFadeCounters,
        CodeDifference.IntroBackgroundWaitsHalf,
    };

    /// <summary>Europe (English): the PAL code.</summary>
    public static readonly CodeRevision Europe = new("eu", "Europe", PalCode);

    /// <summary>The French version: the PAL code with its screens' own floor names and LEVEL label.</summary>
    public static readonly CodeRevision France = new("fr", "France",
        [.. PalCode, CodeDifference.PalFloorNames, CodeDifference.PalLevelLabel, CodeDifference.CreditsTextColor,
            CodeDifference.PalNameScreen, CodeDifference.AbilityTextInFoursAligned]);

    /// <summary>The German version: the PAL code with its screens' own floor names and LEVEL label, its HUD's words
    /// drawn over the HUD's tiles.</summary>
    public static readonly CodeRevision Germany = new("de", "Germany",
        [.. PalCode, CodeDifference.PalFloorNames, CodeDifference.PalLevelLabel, CodeDifference.HudTilesOverlaid,
            CodeDifference.PalNameScreen, CodeDifference.AbilityTextInFoursAligned]);

    /// <summary>Canada (NTSC, French): the USA's code with the French screens' floor names and LEVEL label, two of the
    /// PAL intro's changes (its background's shorter fade, its skip from the 4th step) and a few PAL speeds (the menu,
    /// the attract mode, the Triforce: CodeOperands, read from its ROM). Its text in the European codes.</summary>
    public static readonly CodeRevision Canada = new("fc", "Canada",
        [CodeDifference.PalFloorNames, CodeDifference.PalLevelLabel, CodeDifference.IntroBackgroundWaitsHalf,
            CodeDifference.IntroSkippedFromItsFourthStep]);

    /// <summary>Every version of the code the game knows.</summary>
    public static readonly IReadOnlyList<CodeRevision> All = new[] { Usa, Japan10, Japan11, Japan12, Europe, France, Germany, Canada };

    /// <summary>The version with that name, or null.</summary>
    public static CodeRevision Find(string name) =>
        All.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
}
