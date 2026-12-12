namespace Triforge.ZeldaGame;

/// <summary>
/// Everything the original game asks of the layers above it (the program running it, the mods), the only way it
/// reaches them: it never names them. Each part is an interface; until the layers above put theirs in, each one is
/// <see cref="OriginalGame"/> (the C exactly) and the services <see cref="HeadlessServices"/>.
/// </summary>
public static class GameHost
{
    public static IHostServices Services { get; set; } = new HeadlessServices();
    public static IItemRules Items { get; set; } = OriginalGame.Instance;
    public static IItemFlow ItemFlow { get; set; } = OriginalGame.Instance;
    public static IEnemyRules Enemies { get; set; } = OriginalGame.Instance;
    public static IPlayerHost Player { get; set; } = OriginalGame.Instance;
    public static IWorldRules World { get; set; } = OriginalGame.Instance;
    public static IDoorRules Doors { get; set; } = OriginalGame.Instance;
    public static IStoryRules Story { get; set; } = OriginalGame.Instance;
    public static IMenuHost Menus { get; set; } = OriginalGame.Instance;
    public static IGameEvents Events { get; set; } = OriginalGame.Instance;
    public static ISoundHost Sound { get; set; } = OriginalGame.Instance;

    /// <summary>The port's additions on top of the C (<see cref="IHostServices.PortAdditions"/>).</summary>
    public static bool PortAdditions => Services.PortAdditions;

    // ------------------------------------------------------------------ answers made of the parts' answers

    /// <summary>The prize <paramref name="over"/> when one is set (>= 0), else the game's; then as the prizes are replaced.</summary>
    public static byte PrizeOr(byte game, int over) => Items.Prize(over >= 0 ? (byte)over : game);

    /// <summary>Link's keys where there is no dungeon: the game's none (0xFF), or the universal count.</summary>
    public static byte KeysOutsideDungeons => Items.UniversalKeys ? Ram.Get_link_keys_earned_per_dungeon(0) : (byte)0xff;

    /// <summary>The world Link is in when it is not the game's own overworld, else null (exactly as the original).</summary>
    public static IModWorldHost InModWorld => World.ModWorld is { Active: true } w ? w : null;

    /// <summary>Whether the world (dark: true) makes Link a bunny without the Moon Pearl (the game: the dark one).</summary>
    public static bool IsBunnyWorld(bool dark) => dark != World.Inverted;

    /// <summary>Link's home world (where the mirror does not work, the portal is left in the other): the light one, or
    /// the dark one inverted.</summary>
    public static bool InHomeWorld(int area) => ((area & 0x40) != 0) == World.Inverted;

    // ------------------------------------------------------------------ the story's questions and events

    public const int kStoryMasterSword = 0, kStoryGanonsTower = 1, kStorySpawnMenu = 2, kStoryDarkWorldRespawn = 3,
        kStoryEquipment = 4, kStorySaveOnDeath = 5, kStoryIntro = 6, kStoryRain = 7, kStoryMoonPearl = 8, kStoryCastleBarrier = 9, kStoryRules = 10;

    /// <summary>The answer to a story rule: the game's (<paramref name="game"/>, the C's expression) unless another is given.</summary>
    public static bool StoryAnswer(int rule, bool game) => Story.RuleAnswer(rule) is var v && v >= 0 ? v != 0 : game;

    public const int kEvUncleLeftHouse = 0, kEvUncleGaveSword = 1, kEvZeldaFreed = 2, kEvZeldaAtSanctuary = 3, kEvPriestDying = 4,
        kEvMantlePushed = 5, kEvOldManFollows = 6, kEvOldManHome = 7, kEvAgahnimBeaten = 8, kEvMasterSwordDrawn = 9,
        kEvPyramidOpened = 10, kEvPendantGot = 11, kEvCrystalGot = 12, kEvMaidenSpoke = 13, kEvPriestSentLink = 14,
        kEvTroughBoySpoke = 15, kEvSahasrahlaSpoke = 16, kEvHoboGaveBottle = 17, kEvBottleVendorSold = 18, kEvFluteKidDone = 19,
        kEvLocksmithRewarded = 20, kEvSmithyPartnerHome = 21, kEvSmithyTookSword = 22, kEvSmithyGaveSword = 23, kStoryEvents = 24;
}
