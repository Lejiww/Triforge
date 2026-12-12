namespace Triforge.Api;

/// <summary>
/// The game's music tracks, numbered as the game asks for them (music_control) and as the MSU-1 packs number their
/// files: <see cref="GameSound.PlayMusic"/>, <see cref="GameSound.ReplaceMusic"/>, an area's or an entrance's music.
/// The last four are commands, not tracks. A music pack's extra tracks (MSU Deluxe, 35 on) are reached by number:
/// <c>(MusicTrack)40</c>.
/// </summary>
public enum MusicTrack
{
    /// <summary>No music (an area's or entrance's: the music goes on as it is).</summary>
    None = 0x00,
    Title = 0x01,
    /// <summary>The Light World's overworld theme.</summary>
    LightWorld = 0x02,
    /// <summary>The rainy night of the beginning.</summary>
    RainyNight = 0x03,
    /// <summary>Link as a bunny.</summary>
    Bunny = 0x04,
    LostWoods = 0x05,
    /// <summary>The story told at the start (the prologue).</summary>
    Prologue = 0x06,
    Kakariko = 0x07,
    /// <summary>The mirror's warp and the portals.</summary>
    Warp = 0x08,
    DarkWorld = 0x09,
    /// <summary>The Master Sword drawn from its pedestal.</summary>
    MasterSword = 0x0A,
    FileSelect = 0x0B,
    /// <summary>Soldiers on alert (the castle's escape).</summary>
    Soldiers = 0x0C,
    DeathMountain = 0x0D,
    Shop = 0x0E,
    /// <summary>An item's fanfare (played once).</summary>
    Fanfare = 0x0F,
    HyruleCastle = 0x10,
    /// <summary>The Light World's dungeons.</summary>
    LightWorldDungeon = 0x11,
    Cave = 0x12,
    /// <summary>A boss beaten, its dungeon cleared (played once).</summary>
    BossBeaten = 0x13,
    Sanctuary = 0x14,
    Boss = 0x15,
    /// <summary>The Dark World's dungeons.</summary>
    DarkWorldDungeon = 0x16,
    /// <summary>The fortune teller.</summary>
    FortuneTeller = 0x17,
    /// <summary>The castle's secret way (the sewers' escape).</summary>
    SecretWay = 0x18,
    /// <summary>Zelda rescued, the escape through the sewers.</summary>
    ZeldaRescue = 0x19,
    /// <summary>A crystal maiden's room.</summary>
    CrystalMaiden = 0x1A,
    /// <summary>The great fairy's fountain.</summary>
    FairyFountain = 0x1B,
    /// <summary>The pyramid, Agahnim gone to Ganon.</summary>
    Pyramid = 0x1C,
    /// <summary>Agahnim beaten.</summary>
    AgahnimBeaten = 0x1D,
    /// <summary>Ganon's message in the pyramid's room.</summary>
    GanonsMessage = 0x1E,
    /// <summary>The fight with Ganon.</summary>
    GanonFight = 0x1F,
    Triforce = 0x20,
    Ending = 0x21,
    /// <summary>The staff roll.</summary>
    Credits = 0x22,

    /// <summary>A command: the music fades out (<see cref="GameSound.FadeOutMusic"/>).</summary>
    FadeOut = 0xF1,
    /// <summary>A command: the music at half volume, as in the houses (<see cref="GameSound.LowerMusic"/>).</summary>
    LowerVolume = 0xF2,
    /// <summary>A command: the music back at full volume (<see cref="GameSound.RaiseMusic"/>).</summary>
    FullVolume = 0xF3,
    /// <summary>An area's music: the same as before (the music goes on).</summary>
    Same = 0xFF,
}

/// <summary>
/// The game's ambient sound loops and commands (sound_effect_ambient): <see cref="GameSound.PlayAmbient"/>,
/// <see cref="SoundBus.SetAmbient"/>.
/// </summary>
public enum AmbientSound
{
    None = 0x00,
    /// <summary>Rain outdoors.</summary>
    HeavyRain = 0x01,
    /// <summary>Rain heard indoors.</summary>
    LightRain = 0x03,
    /// <summary>A command: the ambient loop stops.</summary>
    Stop = 0x05,
    Earthquake = 0x07,
    Wind = 0x09,
    /// <summary>The flute boy's song.</summary>
    FluteBoysSong = 0x0B,
    /// <summary>A chime (the witch's mushroom, the magic bat).</summary>
    Chime1 = 0x0D,
    /// <summary>A chime (a crystal received, the save menu).</summary>
    Chime2 = 0x0F,
    /// <summary>Link's prayer at the desert's stone.</summary>
    DesertPrayer = 0x11,
    /// <summary>A boss's rumble (the Lanmolas, Blind).</summary>
    BossRumble = 0x13,
    /// <summary>A great opening (the Triforce's door, the pyramid's hole).</summary>
    GreatOpening = 0x15,
    /// <summary>The flute's song, long (the weather vane, the stumpy flute boy).</summary>
    FluteSongLong = 0x17,
}

/// <summary>
/// The game's sound effects (<see cref="GameSound.PlayEffect"/>, <see cref="GameSound.ReplaceEffect"/>,
/// <see cref="SoundBus.SetEffect"/>). The sound driver has two channels with their own effects: the value holds the
/// channel (0x100 channel 1, the game's sound_effect_1: Link, his items, the menus; 0x200 channel 2, sound_effect_2:
/// the sprites, the doors, the pick-ups) and the effect id (0x01-0x3F). A few effects are the same sound with
/// several uses (the low-health beep also confirms a choice).
/// </summary>
public enum SoundEffect
{
    // ---- channel 1 ----
    /// <summary>The fighter's sword's swing.</summary>
    SwordSwing1 = 0x101,
    /// <summary>The Master Sword's swing (also a bone thrown).</summary>
    SwordSwing2 = 0x102,
    /// <summary>The tempered sword's swing.</summary>
    SwordSwing3 = 0x103,
    /// <summary>The golden sword's swing.</summary>
    SwordSwing4 = 0x104,
    /// <summary>A weapon hits something hard it cannot hurt.</summary>
    Tink = 0x105,
    /// <summary>A dull clank: the shield blocks, a fireball deflected.</summary>
    Clank = 0x106,
    /// <summary>An arrow or a projectile shot.</summary>
    ArrowShoot = 0x107,
    /// <summary>An arrow sticks in a wall.</summary>
    ArrowHit = 0x108,
    Boomerang = 0x109,
    Hookshot = 0x10A,
    /// <summary>A soft thump: a bomb set down, a boulder's bounce.</summary>
    Thud = 0x10B,
    Explosion = 0x10C,
    MagicPowder = 0x10D,
    FireRod = 0x10E,
    /// <summary>The ice rod's shot, an enemy frozen.</summary>
    IceRod = 0x10F,
    /// <summary>The hammer hits the ground.</summary>
    HammerPound = 0x110,
    /// <summary>The hammer drives a peg in.</summary>
    HammerPeg = 0x111,
    ShovelDig = 0x112,
    /// <summary>Link plays the flute.</summary>
    Flute = 0x113,
    /// <summary>A magic poof in: the cape on, Link turning into a bunny.</summary>
    PoofIn = 0x114,
    /// <summary>A puff of smoke: the cape off, a bush's poof, an enemy vanishing.</summary>
    Poof = 0x115,
    /// <summary>Stairs going up, first part.</summary>
    StairsUpStart = 0x116,
    StairsUp = 0x117,
    /// <summary>Stairs going down, first part.</summary>
    StairsDownStart = 0x118,
    StairsDown = 0x119,
    /// <summary>Walking in tall grass.</summary>
    GrassRustle = 0x11A,
    /// <summary>Wading in the swamp (Misery Mire's).</summary>
    SwampWade = 0x11B,
    /// <summary>Wading in shallow water.</summary>
    WaterWade = 0x11C,
    /// <summary>Picking something up.</summary>
    Lift = 0x11D,
    /// <summary>A soft break: a curtain slashed, falling ice.</summary>
    Break = 0x11E,
    /// <summary>A pot, a rock or a tile shatters.</summary>
    Shatter = 0x11F,
    /// <summary>A falling whistle: a ledge hopped down, a block into a pit.</summary>
    Fall = 0x120,
    /// <summary>A landing's thud.</summary>
    Land = 0x121,
    /// <summary>Pushing or pulling something heavy.</summary>
    HeavyPush = 0x122,
    /// <summary>The Pegasus boots' run.</summary>
    DashStep = 0x123,
    /// <summary>Falling into deep water.</summary>
    BigSplash = 0x124,
    SwimStroke = 0x125,
    LinkHurt = 0x126,
    /// <summary>Link faints.</summary>
    LinkDies = 0x127,
    /// <summary>A small splash: a thing into water, a Zora surfacing.</summary>
    SmallSplash = 0x128,
    /// <summary>The rupee counter's tick.</summary>
    RupeeCounter = 0x129,
    /// <summary>A fire's burst: the lamp, a torch lit.</summary>
    Flame = 0x12A,
    /// <summary>The low-health beep (also a choice confirmed in a text).</summary>
    LowHealthBeep = 0x12B,
    /// <summary>The sword's shine: the Master Sword got, the victory spin, a medallion raised.</summary>
    SwordShine = 0x12C,
    /// <summary>The magic meter refilling.</summary>
    MagicRefill = 0x12D,
    WaterDrain = 0x12E,
    WaterFill = 0x12F,
    Cucco = 0x130,
    /// <summary>A fairy appears or heals.</summary>
    Fairy = 0x131,
    BugNet = 0x132,
    /// <summary>A magic warp's shimmer: the mirror, a warp tile.</summary>
    Warp = 0x133,
    Whirlpool = 0x134,
    /// <summary>A deep rumble: Quake, King Zora rising.</summary>
    Quake = 0x135,
    /// <summary>Thunder in the rain.</summary>
    Thunder = 0x136,
    /// <summary>The spin attack charged.</summary>
    SwordCharged = 0x137,
    /// <summary>A sound of channel 1 the game itself never asks for.</summary>
    Channel1Sound38 = 0x138,
    /// <summary>A sound of channel 1 the game itself never asks for.</summary>
    Channel1Sound39 = 0x139,
    /// <summary>A sound of channel 1 the game itself never asks for.</summary>
    Channel1Sound3A = 0x13A,
    /// <summary>A sound of channel 1 the game itself never asks for.</summary>
    Channel1Sound3B = 0x13B,
    /// <summary>The "can't" buzzer: no magic, an empty bottle, not enough rupees.</summary>
    Error = 0x13C,
    /// <summary>A sound of channel 1 the game itself never asks for.</summary>
    Channel1Sound3D = 0x13D,
    /// <summary>A sound of channel 1 the game itself never asks for.</summary>
    Channel1Sound3E = 0x13E,
    /// <summary>A sound of channel 1 the game itself never asks for.</summary>
    Channel1Sound3F = 0x13F,

    // ---- channel 2 ----
    /// <summary>The sword's beam (also the cane of Somaria's blast).</summary>
    SwordBeam = 0x201,
    /// <summary>A big whoosh or flap (Mothula's wings).</summary>
    BigFlap = 0x202,
    /// <summary>A heavy crash: a dash into a wall.</summary>
    Crash = 0x203,
    /// <summary>An enemy spots Link (a soldier's alert).</summary>
    EnemyAlert = 0x204,
    /// <summary>An enemy throws (a soldier's arrow or spear).</summary>
    EnemyThrow = 0x205,
    /// <summary>A weapon or a tail swung.</summary>
    Swish = 0x206,
    Cannon = 0x207,
    /// <summary>An enemy hurt.</summary>
    EnemyHit = 0x208,
    EnemyDefeated = 0x209,
    RupeePickup = 0x20A,
    /// <summary>A heart, bombs, arrows or magic picked up.</summary>
    ItemPickup = 0x20B,
    /// <summary>A letter of a text printed.</summary>
    TextLetter = 0x20C,
    /// <summary>The hearts filling.</summary>
    HeartRefill = 0x20D,
    ChestOpen = 0x20E,
    /// <summary>An item received (held up).</summary>
    ItemGet = 0x20F,
    /// <summary>The world or dungeon map opens or closes.</summary>
    MapOpen = 0x210,
    /// <summary>The item menu opens.</summary>
    MenuOpen = 0x211,
    MenuClose = 0x212,
    /// <summary>Something thrown.</summary>
    Throw = 0x213,
    /// <summary>A key used on a door.</summary>
    KeyClink = 0x214,
    /// <summary>A door slides open.</summary>
    DoorOpen = 0x215,
    /// <summary>A shutter slams shut.</summary>
    DoorShut = 0x216,
    RatSqueak = 0x217,
    /// <summary>The sanctuary's mantle pushed aside.</summary>
    MantleSlide = 0x218,
    /// <summary>An enemy's fireball or laser.</summary>
    EnemyFireball = 0x219,
    /// <summary>A hidden chest appears.</summary>
    ChestAppear = 0x21A,
    /// <summary>The secret's jingle (a puzzle solved).</summary>
    Secret = 0x21B,
    /// <summary>A soldier-like enemy hurt.</summary>
    EnemyHitBig = 0x21C,
    /// <summary>Magic drained.</summary>
    MagicDrain = 0x21D,
    /// <summary>A bird's, bat's or duck's wings.</summary>
    WingFlap = 0x21E,
    /// <summary>Link falls into a pit.</summary>
    LinkFallPit = 0x21F,
    /// <summary>A menu's cursor moves.</summary>
    MenuCursor = 0x220,
    BossHit = 0x221,
    BossDefeated = 0x222,
    /// <summary>The spin attack, a medallion's spin.</summary>
    Spin = 0x223,
    /// <summary>A blip: a text's page done, a floor changed.</summary>
    Blip = 0x224,
    /// <summary>A floor or crystal switch pressed.</summary>
    Switch = 0x225,
    /// <summary>A laser or lightning (Ether, Beamos).</summary>
    Zap = 0x226,
    /// <summary>Agahnim's magic.</summary>
    AgahnimSpell = 0x227,
    /// <summary>Agahnim or Ganon warping away.</summary>
    Teleport = 0x228,
    /// <summary>Agahnim's energy ball.</summary>
    EnergyBall = 0x229,
    /// <summary>A cane's magic (Somaria, Byrna).</summary>
    CaneMagic = 0x22A,
    /// <summary>Link shocked.</summary>
    Electrocuted = 0x22B,
    BeeBuzz = 0x22C,
    /// <summary>A small jingle: a heart piece, an archery hit.</summary>
    Chime = 0x22D,
    /// <summary>A boss's heart container received.</summary>
    HeartContainer = 0x22E,
    KeyPickup = 0x22F,
    /// <summary>Something pops up: an item from a tree or the ground.</summary>
    Pop = 0x230,
    /// <summary>A repeating rattle: a sprite falling into a hole, the giant Moldorm.</summary>
    Rattle = 0x231,
    /// <summary>A bump: Link bonks, a bumper.</summary>
    Bonk = 0x232,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound33 = 0x233,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound34 = 0x234,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound35 = 0x235,
    /// <summary>Magic beams split (Helmasaur's fireball, a Wizzrobe's beam).</summary>
    MagicSplit = 0x236,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound37 = 0x237,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound38 = 0x238,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound39 = 0x239,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound3A = 0x23A,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound3B = 0x23B,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound3C = 0x23C,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound3D = 0x23D,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound3E = 0x23E,
    /// <summary>A sound of channel 2 the game itself never asks for.</summary>
    Channel2Sound3F = 0x23F,
}
