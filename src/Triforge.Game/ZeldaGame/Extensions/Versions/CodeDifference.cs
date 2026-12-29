namespace Triforge.ZeldaGame;

/// <summary>
/// The ways a version's code differs from the C's (zelda3 plays the USA's code): each one named for what that version
/// does, so the game's code asks for a behaviour (<c>GameCode.Has(CodeDifference.FakeFlippers)</c>), never for a
/// version. A version is the list of the differences its code has (<see cref="CodeRevision"/>); a difference shared by
/// several versions is written once.
/// <para>Each one says what that code does, what the C does instead, and where it is in the versions that have it
/// (Japan 1.0: jpdasm's BANK:ADDR, the disassembly in external/jpdasm; spannerisms' "Version Differences" names the
/// glitches). In the game's code it is where the C's function asks <c>GameCode.Has</c> for it: a line's worth there,
/// anything longer a method of that class's <c>.Versions.cs</c> file (Messaging.Versions.cs...), so the C's functions
/// stay as the C writes them.</para>
/// <para>The bytes a version holds differently (its words in tiles, its colours) are not code differences but its
/// tables (<see cref="VersionTables"/>); its language's letters are <see cref="DialogueAlphabets"/>'.</para>
/// </summary>
public enum CodeDifference
{
    // ---- Link ----

    /// <summary>Falling into a pit leaves Link open to the sprites (the C makes him invulnerable while he falls).
    /// Japan 1.0: 07:9433.</summary>
    PitFallVulnerable,

    /// <summary>Swimming goes on without the flippers (the C stops there when Link has none: fake flippers).
    /// Japan 1.0: 07:964E.</summary>
    FakeFlippers,

    /// <summary>Whether Link is a bunny is read from BG1's horizontal scroll's low byte ($E0) instead of the bunny flag
    /// ($02E0): super bunny. Japan 1.0: 1C:FCEA (CheckIfBunny).</summary>
    SuperBunny,

    /// <summary>The Y item can be used while a dash starts (the C waits for the dash: spinspeed, item dash).
    /// Japan 1.0: 07:81B3.</summary>
    ItemDash,

    /// <summary>Swimming without the flippers stops before anything else: no knock back handled, the sword's and the
    /// throw's states not cleared (the C: after them). Japan 1.1: 07:963B.</summary>
    FlippersCheckedFirst,

    /// <summary>The mirror clears the pushed blocks even where it fails (the C keeps them when it plays its failure
    /// sound: mirror block erase). Japan 1.0: 07:A955.</summary>
    MirrorBlockErase,

    /// <summary>Outdoors, the spikes hurt Link while he is knocked back ($46 not checked: owee). Japan 1.0: 07:C11F,
    /// 07:CB37.</summary>
    OutdoorSpikesWhileKnockedBack,

    /// <summary>A carried sprite takes Link's whole layer, not only its low bit (bush toss). Japan 1.0: 06:DF28.</summary>
    CarriedSpriteWholeLayer,

    // ---- The world ----

    /// <summary>An overworld screen transition adds one to the submodule instead of setting it to 1 (overworld YBA).
    /// Japan 1.0: 02:A9BA.</summary>
    OverworldTransitionAddsSubmodule,

    /// <summary>The bird setting Link down starts his follower again even when it is the purple chest or the super bomb
    /// left on the ground (its trail starts again where he lands; the C leaves it). Japan 1.0: 08:DF5F.</summary>
    BirdResetsDroppedFollower,

    /// <summary>The castle gate's warp does not cache the world it leaves (the mirror's does). Japan 1.0: 1E:EE92.
    /// </summary>
    CastleGateKeepsWorldCache,

    /// <summary>After drowning, the four camera scroll limits are restored outdoors too (the C only indoors:
    /// lifeguard). Japan 1.0: 02:94CB.</summary>
    DrowningRestoresCameraOutdoors,

    /// <summary>Loading a dungeon neither stops the ambient sound nor clears the queued sound effect (the C sends the
    /// ambient's stop, 05, first; the rain's own setting still runs). Japan 1.0: 02:812E.</summary>
    DungeonLoadKeepsSounds,

    /// <summary>The spiral stairs leave the spin attack's sparkle (ancilla 0x0D) where the C takes it away.
    /// Japan 1.0: 07:F243.</summary>
    StairsKeepSpinSparkle,

    /// <summary>Slashing a door that cannot be cut still sends the tilemap update (with what $08 holds) and plays the
    /// grass sound (fwsh). Japan 1.0: 01:D19F.</summary>
    SlashAnyDoor,

    // ---- Sprites ----

    /// <summary>A Wallmaster holding Link clears his speed once, on the grab, not his knock back and speeds every
    /// frame. Japan 1.0: 1E:AEE5, 1E:AF71.</summary>
    WallmasterClearsSpeedOnce,

    /// <summary>A cucco landing with its delay over returns at once (no bounce, no animation, no lift check that
    /// frame). Japan 1.0: 06:A6E4.</summary>
    CuccoLandingReturns,

    /// <summary>The Blind maiden is gone when Link has any follower (the C: when he has her), and the parked flag is
    /// left as it is (fake maiden). Japan 1.0: 06:89A7.</summary>
    FakeMaidenAnyFollower,

    /// <summary>Answering no to the fortune teller shows no message (the C's "goodbye", 0xF5) before she lets Link go.
    /// Japan 1.0: 0D:C818.</summary>
    FortuneTellerSilentNo,

    /// <summary>The intro's soldiers are all spear guards (its check compares the value it has just written: never
    /// the blue guard). Japan 1.0: 1D:EBC5.</summary>
    AttractSpearGuardsOnly,

    // ---- Ancillas ----

    /// <summary>A bomb's push on Link is aimed with sprite slot 0's altitude left as it is (the C sets it to 0 for the
    /// aim: bomb recoil). Japan 1.0: 03:EAE1.</summary>
    BombRecoilKeepsAltitude,

    /// <summary>Any bomb skips the floor's tiles while Link holds something (the C: only the bomb he holds: bomb
    /// tossing). Japan 1.0: 08:961D.</summary>
    BombTossAnyBomb,

    /// <summary>No ripples or grass under a bomb in shallow water or grass: its small or big shadow only, none while
    /// it is lifted (the C's ripples, its arrays $03D2/$03E1: smoke on the water). Japan 1.0: 09:8168 (none to clear),
    /// 08:9F87, 08:9F92.</summary>
    NoBombRipples,

    /// <summary>An arrow stuck in a wall waits 160 frames before it fades (the C: 128). Japan 1.0: 08:A4F5.</summary>
    LodgedArrowWaitsLonger,

    /// <summary>The graphics' decompressor leaves its pointer in the ROM after the sheet it read in $C8-$CA, as the
    /// console does (the C keeps none): the chest game reads $C8 as its last prize, so after the plaque's sheet the heart
    /// piece may never come from the first chest (chest game). The pointers: VersionTables kGfxSheetEnds, made from that
    /// version's ROM. Japan 1.0: 00:E883 (its GetNextByte).</summary>
    DecompressorPointerKept,

    /// <summary>The dungeon map (module 0E, step 3) runs the game again from its step 7 on (the C: at step 7 only).
    /// The PAL versions: 00:F811 (BCS).</summary>
    DungeonMapRunsGameFromStep7,

    /// <summary>The Triforce's room: Link's height set (236) as its graphics and its area load, the screen left blank
    /// (0x80) where the C lights it. The PAL versions: 02:A06B, 02:A09C.</summary>
    PalTriforceRoom,

    /// <summary>The Triforce's room: the side triangles rise with the middle one (speed -7; the middle one's speed is
    /// its operand kTriforceRoom_TriangleSpeed). The PAL versions and Canada: 0C:CA62.</summary>
    TriforceRoomSideTrianglesRise,

    // ---- The PAL versions' other changes (Europe, France, Germany; their timings and speeds are their own
    //      operands: tools/RomData/code_operands.txt) ----

    /// <summary>An item that falls out of a dashed-into thing (SpritePrep_BonkItem) starts falling (z speed -2, its
    /// subpixel 0; the C: still). The PAL versions: 06:8CF8.</summary>
    BonkItemStartsFalling,

    /// <summary>The hobo's preparation adds one to sprite slot 0's projectile flag (the C sets it to 1). The PAL
    /// versions: 06:8E2D.</summary>
    HoboAddsToSlot0Projectiles,

    /// <summary>The great catfish's medallion (a standalone item down on the ground) shows its ripple and is taken only
    /// while Link is in his ground state ($5D zero). The PAL versions: 1D:DF5A.</summary>
    CatfishItemOnlyForLinkOnGround,

    /// <summary>The great catfish's rumble: no ambient sound stopped as it surfaces, and its rumble a sound effect (0x35,
    /// second channel; the C: the ambient sound 7). The PAL versions: 1D:E046, 1D:E05F.</summary>
    CatfishRumbleAsSoundEffect,

    /// <summary>Kiki offering to open the Palace of Darkness falls twice as fast (z speed -2 a frame; the C: -1). The PAL
    /// versions: 1E:E4D5.</summary>
    KikiFallsFaster,

    /// <summary>Walking through a door, the page Link enters is counted whatever the low bits of his coordinate (the C:
    /// only when they are 0-3), downward from his y + 30 (the C's 28). The PAL versions: 07:E91B.</summary>
    DoorPageCountedAlways,

    /// <summary>The Turtle Rock's entrance: its last step's counter starts at 0xD0 (the C: 0, 256 frames). The PAL
    /// versions: 1B:CEF3.</summary>
    TurtleRockEntranceShorter,

    /// <summary>The credits' scenes scroll on odd frames and every 8th (5 in 8; the C: even frames, 4 in 8). The PAL
    /// versions: 0E:997B, 0E:99E7.</summary>
    CreditsScrollPalCadence,

    /// <summary>The end's text scrolls every 3, 3 and 4 frames by its own counters ($D1, $D5: the C every 4th frame),
    /// and THE END's fade every 8 frames from its start ($D3: the C on the frame counter's multiples of 8). The PAL
    /// versions: 0E:BCE7, 0E:BDA7, 0E:C3F4.</summary>
    CreditsPalFadeCounters,

    /// <summary>The intro's background, once faded in, waits 128 frames before the title waits for the player (the
    /// sword's step sets the wait; the C: 256 frames). The PAL versions: 0C:C217.</summary>
    IntroBackgroundWaitsHalf,

    /// <summary>The mirror's portal takes Link back only in the overworld's module (9). Japan 1.2: 05:AFC4 (and the
    /// European versions).</summary>
    MirrorPortalInOverworldModuleOnly,

    /// <summary>Ganon returns when inactive and his torches go out before his blink after a hit (the C: his blink
    /// first, then the rest). Japan 1.2: 1D:8EF6 (and the European versions).</summary>
    GanonTorchesBeforeHisBlink,

    // ---- Game over ----

    /// <summary>Dying in a cave keeps the song queue (Link comes back to silence; the C empties it). Japan 1.0: 09:F5AB
    /// (Japan 1.2 empties it: 09:F5C7).</summary>
    DeathKeepsSongQueue,

    /// <summary>Dying indoors with Zelda as follower changes nothing where Link comes back (the C takes him out of
    /// the castle, the song queue emptied, as from a cave). Japan 1.0: 09:F5AB, Japan 1.2: 09:F5B9.</summary>
    DeathWithZeldaChangesNothing,

    /// <summary>The game over does not load the sprites' main palette again. Japan 1.0: 09:F476.</summary>
    GameOverKeepsSpritePalette,

    /// <summary>The game over's choice fairy at x 0x3c, two lines lower (its choices are written elsewhere).
    /// Japan 1.0: 09:F67C.</summary>
    GameOverFairyFurtherRight,

    // ---- The item menu ----

    /// <summary>The ability box's words in lines of four (the eight ability flags' bits, the fourth and the eighth
    /// shown too), each line two rows down and one column right of the one before, from column 3; the gloves' word at
    /// column 3. The C: lines of three from column 4, bits 4 and 0 skipped. Japan 1.0: 0D:E6B6 (DrawAbilityText),
    /// 0D:E81A (SetLiftText).</summary>
    AbilityTextInFours,

    /// <summary>The item menu shows the selected item (its icon and its name) only when Link has any item; with none,
    /// its box stays empty. The C: the box always gets a name (with no item, the 20th one). Japan 1.0: 0D:DDE6 (the
    /// menu's init: DrawEquippedYItem only after its check of the items).</summary>
    SelectedItemOnlyWithItems,

    /// <summary>The item menu holds its cursor (until no button is held) only after a direction moved it: another
    /// button pressed does not. The C: any button pressed holds it. Japan 1.0: 0D:DF73 (ItemMenu_YItemSelection, its
    /// $BD written at .picked_item only).</summary>
    MenuCursorHeldByDirectionsOnly,

    /// <summary>The item menu's debug delete: R on the second controller ($F7, its new presses) takes the selected
    /// item away ($7EF33F + the item). The C: none (and it reads no second controller). Japan 1.0: 0D:DF38.</summary>
    SecondPadDeletesItem,

    // ---- The overworld's music ----

    /// <summary>No song list (the C's Overworld_SetSongList and its table at $7F5B00, where this version keeps its
    /// font's offsets): each place chooses the music by its own rules (Kakariko's song 7 before Agahnim, the woods',
    /// the dark world's 9, the dark Death Mountain's 0x0D and wind...) and sets the ambient sound only for the rain
    /// and the mountain's wind; rooms 0xE3 and 0x18 are not among those that go out to Kakariko's song.
    /// Japan 1.0: 00:F3F6, 02:82D1, 02:A968, 02:AD6C, 02:AF5F, 02:B021, 02:B1C1, 02:B37C, 02:B434, 02:C1B3, 0A:B949,
    /// 0A:B9C7, 0A:BC9B, 09:874F.</summary>
    OverworldMusicByRules,

    /// <summary>After a mosaic transition, only the Master Sword's grove (0x80) keeps its music, not the whole special
    /// overworld (the C: from 0x80 on). Japan 1.0: 02:B0C6.</summary>
    SpecialOverworldGroveOnly,

    /// <summary>With <see cref="OverworldMusicByRules"/>: a mosaic transition's end leaves the music as it is on the
    /// haunted grove (0x2A) and screen 0x0F too, not only on the pedestal's (0x80). Japan 1.1: 02:B033
    /// (Module09_FadeBackInFromMosaic).</summary>
    MosaicKeepsSongOnGroveAndFalls,

    // ---- The title and the attract mode ----

    /// <summary>The title and the attract mode load the overworld's palette sets 4 and 3 (the C: the USA's title's own
    /// sets 5 and 0, and its Sp0L palette). Japan 1.0: 02:C343.</summary>
    TitleOlderPaletteSets,

    /// <summary>The title has no sword: once the logo has faded in, a subtitle card (scene sprite 1) after 32 frames,
    /// then 256 frames before the attract mode; a button skips it from step 4; its steps 8 and 9 are the C's 10 and 11
    /// (the triforce again, where Death_Func31 goes back, without clearing BG2's scroll); the attract mode's fade runs
    /// neither the triforce nor the sword. Japan 1.0: 0C:C100, 0C:C26B, 0C:C290, 0C:C2A5, 0C:C6FD, 0C:ED5A, 0C:F03B.
    /// </summary>
    TitleWithoutSword,

    /// <summary>The attract mode keeps the overworld's palette mode and does not load its main background palette.
    /// Japan 1.0: 0C:ED82.</summary>
    AttractWithoutOverworldPalette,

    // ---- The screen ----

    /// <summary>The raster interrupt (the file select's text layer split) at line 56 (the C: 128). Japan 1.0:
    /// 00:8208.</summary>
    RasterInterruptAt56,

    // ---- The text ----

    /// <summary>The Japanese text engine (Messaging.JapaneseText): the messages are bank 1C's own bytes (no
    /// dictionary), their pointers built at boot into $7F71C0 and the font's glyph offsets into $7F5B00 (where the C
    /// keeps the song list); a message is parsed into $7F1200 as 2-byte characters (kana, kanji) and commands, then
    /// drawn at a fixed 11-pixel pitch from 11x16 glyphs decompressed to $7EBFC0, in a window 23 tiles wide whose text
    /// area is 20x6 tiles ($7F0000, 0x780 bytes to VRAM 0x7C00); the menus' 8-pixel font is built from the same glyphs
    /// into $7E2000-$7E5FFF (DecompressFontGFX: in the intro's init, one step more, at the game over, the credits, the
    /// triforce's return and the attract mode's skip), and the screens upload it from there (TransferFontToVRAM,
    /// LoadFileSelectGraphics); BG3 is erased with its blank tile 0x188. The C: the USA's variable-width engine and
    /// dictionary, its font from the data, a 21x6 text area (0x7E0 bytes), BG3 blank 0xA9. Japan 1.0: 0E:EE10-0E:FD7D
    /// (RenderText ... RenderText_MaskerThing), 0E:F572 (DecompressFontGFX), 1C:F37A (CreateMessagePointers), 02:8022
    /// (Intro_CreateTextPointers), 0C:C17C, 00:8333, 00:8CE4, 00:E529, 00:E596, 02:8579, 09:F430, 0C:F046, 0C:F675,
    /// 0E:E64D.</summary>
    JapaneseText,

    /// <summary>The Japanese file select, copy, erase and name entry screens (SelectFile.Japanese.cs), played with the
    /// Japanese text's data: no patterned background step (Module_EraseFile_1, Module_NamePlayer_1: each module's
    /// submodules one fewer), the screens only the data's tile maps and the code's own stripes (VersionTables:
    /// FileSelectNamesTilemap, CopyFile_*, KILLFile_BlankNameStripes, KILL_OK_stripes), 4-letter names drawn in palette
    /// 7, Link and the death count drawn on the erase screens too, its own positions (the fairy at x 0x14), and a name
    /// entry of 4 letters picked from a kana grid of 10 rows by 32 columns (NameFile_CharacterLayout) scrolled
    /// sideways on BG3 under a bar moved to the row, which confirms an all-blank name without a sound. The save keeps
    /// the C's layout (the file's mark at $3E5, the death count at $405: the Japanese code's $3E1 / $401); the name is
    /// the first 4 of its 6 words. The C: the USA's screens (select_file.c). Japan 1.0: 0C:CC6C (Module01_FileSelect)
    /// - 0C:DCC6 (NameFile_DrawSelectedCharacter).</summary>
    JapaneseFileSelect,

    // ---- PAL versions' screens (their letters in VersionTables) ----

    /// <summary>The floors are named with letters around the number: the ground floor its own word, the upper floors
    /// from 1, a basement with a sign (the France one: "RC", "1E", "-1"), on the HUD and the dungeon map's list and
    /// boxes (VersionTables kHudFloorIndicator_Base / _Ground, kDungMapFloorsPal). France: 8AE4F9, 8AEC1A.</summary>
    PalFloorNames,

    /// <summary>The dungeon map's LEVEL label: its stripes one word longer, a blank after the number
    /// (VersionTables kDungMap_Tab3 / Tab4). France: 8AE1C4.</summary>
    PalLevelLabel,

    /// <summary>After loading the HUD's tiles, the version's own as the text layer's tiles 0x200 and on (the German
    /// version's HUD words; VersionTables kHudTilesOverlay). Germany: 00:E2BF.</summary>
    HudTilesOverlaid,

    /// <summary>The credits' scenes set their text's colour (main palette colour 29) to the version's own as they load
    /// (VersionTables kCreditsTextColor). France: 02:85BB, 02:8769.</summary>
    CreditsTextColor,

    /// <summary>The PAL name entry screen (bank 0E; France 0E:9944, Germany 0E:9950): its routine raises the NMI's
    /// colour flag ($15) each time it starts again; the grid keeps scrolling past a column only while the same direction
    /// is held, its last steps (2 and -2 of index 0x30/0x32) kept on 4 pixels; the bar stops at the grid's first and
    /// last rows (y 0x83, France 0x82, and 0xB3: VersionTables kNameFile_BarTop) instead of going on. (Erasing a file there
    /// also sets BG3's screen, $9F, to its text layer at $7800: the port keeps that layer at the USA's place.)</summary>
    PalNameScreen,

    /// <summary>AbilityTextInFours with its lines one under the other (0x58 added after the 4 words: no column on), the
    /// box's border drawn after its words, its words and the gloves' from column 4 (the German version's longer words:
    /// from column 3, VersionTables kHudAbilityText_Column). France, Germany: 0D:E5EA.</summary>
    AbilityTextInFoursAligned,

    /// <summary>The intro is left for the file select by a button from its 4th step on (the triforce's animation).
    /// The C: from its 8th (the title waiting; its 4th only with the SkipIntroOnKeypress feature). France: 0E:8000
    /// (Module00_Intro: CMP #4).</summary>
    IntroSkippedFromItsFourthStep,

    // ---- Parallel Worlds, the hack of the USA's code (Hud.ParallelWorlds.cs...) ----

    /// <summary>The status display is a whole picture of tiles (0x600 bytes, 00:8B7D) from a template of its own: the
    /// magic gauge lying under the hearts, at the left; the item on Y at the right with its count under it; rupees,
    /// keys and the place's name on the last rows (0D:FA70, 0D:FB91-FDEF, 20:A7D3). It stays out of the video memory
    /// while a message is there (7E:CD00; 0E:C42C, 0E:C435). Magic comes back by itself, 1 each 128 frames, sooner with
    /// two items (00:E852, 07:FE40).</summary>
    WideStatusDisplay,

    /// <summary>The item menu is one page of 24 places, 6 a row, each bottle its own (0D:DDAC-EE8A), with the
    /// medallions' numbers, the equipment, the dungeon's things and a clock around them.</summary>
    ItemMenuOf24,

    /// <summary>In the menu of 24 (0D:EAF9): 7E:F34F is another item, the shovel, on the 16th place, beside the flute. The bottle in use is in
    /// 7F:5020 and on Y when 7F:5021 is 1. Without it the shovel is the flute's first step and the 16th item is the bottle on Y.</summary>
    ShovelHasItsPlace,

    /// <summary>Its small rules: the story's, the places', the clock's, each at its address in ParallelWorlds.cs.</summary>
    ParallelWorldsRules,

    /// <summary>What Parallel Remodel, the easier Parallel Worlds, does otherwise than it (with ParallelWorldsRules): the songs' list, the
    /// way through the maze of graves, the guards' speed, the hour a file begins at; and it lacks what 1.23 added (ParallelWorlds.Of123).</summary>
    ParallelRemodelRules,
}
