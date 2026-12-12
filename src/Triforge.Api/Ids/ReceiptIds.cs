namespace Triforge.Api;

/// <summary>
/// The items the game gives Link, held up over his head with their text (a chest's, a person's, a prize's): the
/// game's receipt ids (0x00-0x4B), as <see cref="ItemGivingArgs.Item"/>, <see cref="PlayerCharacter.Receive"/> and a
/// room's chests take them.
/// </summary>
public enum ReceiptId
{
    FightersSwordAndShield = 0x00, MasterSword = 0x01, TemperedSword = 0x02, GoldenSword = 0x03,
    FightersShield = 0x04, FireShield = 0x05, MirrorShield = 0x06,
    FireRod = 0x07, IceRod = 0x08, Hammer = 0x09, Hookshot = 0x0A, Bow = 0x0B, Boomerang = 0x0C, MagicPowder = 0x0D,
    Bee = 0x0E, Bombos = 0x0F, Ether = 0x10, Quake = 0x11, Lamp = 0x12, Shovel = 0x13,
    /// <summary>The flute, before the bird is woken.</summary>
    Flute = 0x14,
    CaneOfSomaria = 0x15, Bottle = 0x16, PieceOfHeart = 0x17, CaneOfByrna = 0x18, Cape = 0x19, MagicMirror = 0x1A,
    PowerGlove = 0x1B, TitansMitt = 0x1C, BookOfMudora = 0x1D, Flippers = 0x1E, MoonPearl = 0x1F, Crystal = 0x20,
    BugNet = 0x21, BlueMail = 0x22, RedMail = 0x23, SmallKey = 0x24, Compass = 0x25,
    /// <summary>A heart container with no fanfare.</summary>
    HeartContainerNoAnimation = 0x26,
    Bomb = 0x27, ThreeBombs = 0x28, Mushroom = 0x29, MagicBoomerang = 0x2A,
    BottleWithRedPotion = 0x2B, BottleWithGreenPotion = 0x2C, BottleWithBluePotion = 0x2D,
    RedPotion = 0x2E, GreenPotion = 0x2F, BluePotion = 0x30, TenBombs = 0x31, BigKey = 0x32, Map = 0x33,
    OneRupee = 0x34, FiveRupees = 0x35, TwentyRupees = 0x36,
    PendantOfCourage = 0x37, PendantOfWisdom = 0x38, PendantOfPower = 0x39,
    BowAndArrows = 0x3A, BowAndSilverArrows = 0x3B, BottleWithBee = 0x3C, BottleWithFairy = 0x3D,
    /// <summary>A boss's heart container.</summary>
    BossHeartContainer = 0x3E,
    HeartContainer = 0x3F, OneHundredRupees = 0x40, FiftyRupees = 0x41, Heart = 0x42, Arrow = 0x43, TenArrows = 0x44,
    SmallMagic = 0x45, ThreeHundredRupees = 0x46,
    /// <summary>Twenty rupees (the game's second one).</summary>
    TwentyRupees2 = 0x47,
    BottleWithGoodBee = 0x48,
    /// <summary>The fighter's sword alone.</summary>
    FightersSword = 0x49,
    /// <summary>The flute, the bird woken.</summary>
    FluteActive = 0x4A,
    PegasusBoots = 0x4B,
}
