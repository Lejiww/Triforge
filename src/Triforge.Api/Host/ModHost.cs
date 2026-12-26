using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Modding;

/// <summary>
/// The modding layer's answers to the game's questions (<see cref="GameHost"/>): one object per part, set by the
/// modding classes as mods use them. Each answer left as it is (null, the default value) is the original game's.
/// They take the place of <see cref="OriginalGame"/> the first time the modding layer touches one.
/// </summary>
internal static class ModHost
{
    public static readonly ModItemRules Items = new();
    public static readonly ModItemFlow ItemFlow = new();
    public static readonly ModEnemyRules Enemies = new();
    public static readonly ModPlayerHost Player = new();
    public static readonly ModWorldRules World = new();
    public static readonly ModDoorRules Doors = new();
    public static readonly ModStoryRules Story = new();
    public static readonly ModMenuHost Menus = new();
    public static readonly ModGameEvents Events = new();
    public static readonly ModSoundHost Sound = new();

    static ModHost()
    {
        GameHost.Items = Items;
        GameHost.ItemFlow = ItemFlow;
        GameHost.Enemies = Enemies;
        GameHost.Player = Player;
        GameHost.World = World;
        GameHost.Doors = Doors;
        GameHost.Story = Story;
        GameHost.Menus = Menus;
        GameHost.Events = Events;
        GameHost.Sound = Sound;
        OpenWorld.AllocExtSlot = Triforge.Api.ModSpriteRunner.Instance.AllocGameSlot;   // the open world: no 16-sprite limit
    }

    /// <summary>Puts the modding layer's answers in (they are also put in the first time one is set).</summary>
    public static void Connect() { }
}

internal sealed class ModItemRules : IItemRules
{
    public int[] MagicCosts;   // the game data's own costs by kLinkItem_MagicCosts' row (full magic), 0: the game's
    public int MagicCost(int x, int consumption, int game) =>
        MagicCosts is { } c && x >= 0 && x < c.Length && c[x] > 0 ? Math.Max(1, c[x] >> consumption) : game;
    public byte[] PrizeMasks { get; set; }
    public byte[] SecretItems { get; set; }
    public Func<int, int> SecretGives;
    public int SecretSprite(int code) => SecretGives?.Invoke(code) ?? -1;
    public byte[] BushSecrets { get; set; }
    public int SecretOutdoorMask { get; set; } = 8;
    public byte[] DigPrizes { get; set; }
    public int[] WeaponDamages;   // the game data's own kEnemyDamages (128: class * 8 + row), -1: the game's
    public byte WeaponDamage(int index, byte game) => WeaponDamages is { } d && index >= 0 && index < d.Length && d[index] >= 0 ? (byte)d[index] : game;
    public int BeamFrom = -1;        // the first sword with a beam (1-4, 0 none), -1: the game's
    public bool BeamAnyHealth;       // the beam whatever Link's hearts
    public bool SwordBeam(int sword, bool healthy, bool game) =>
        BeamFrom < 0 && !BeamAnyHealth ? game
        : sword is >= 1 and <= 4 && (healthy || BeamAnyHealth) && (BeamFrom < 0 ? sword >= 2 : BeamFrom > 0 && sword >= BeamFrom);
    public bool SwordWhileSwimming { get; set; }
    public bool DashWithoutBoots { get; set; }
    public bool BonksNeedBoots { get; set; }
    public bool MedallionsWithoutSword { get; set; }
    public bool TabletsWithHammer { get; set; }
    public bool CurtainsOpen { get; set; }
    public bool HammerBreaksBarrier { get; set; }
    public bool HammerHurtsGanon { get; set; }
    public Func<int, bool> HeldBottleUsed;
    public bool UseHeldBottle(int bottle) => HeldBottleUsed?.Invoke(bottle) == true;
    public Func<int, string> HeldBottle;
    public string HeldBottleName(int bottle) => HeldBottle?.Invoke(bottle);
    public int PotionHealth { get; set; } = 0xa0;
    public int PotionMagic { get; set; } = 0x80;
    public int Stuns { get; set; } = 3;
    public byte[] CapeDepletion { get; set; }
    public bool ByrnaNoProtection { get; set; }
    public byte[] ByrnaDepletion { get; set; }
    public int Endless { get; set; }
    public bool NoFairyCatching { get; set; }
    public bool SilverArrowsOnlyOnGanon { get; set; }
    public byte PowderFairy { get; set; } = 0xe3;
    public Func<byte, byte> PrizeReplace;
    public byte Prize(byte type) => PrizeReplace?.Invoke(type) ?? type;
    public Func<byte, byte> HiddenPrizeReplace;
    public byte HiddenPrize(byte type) => (HiddenPrizeReplace ?? PrizeReplace)?.Invoke(type) ?? type;
    public byte[] PrizePacks { get; set; }
    public byte[] TreePullPrizes { get; set; }
    public int CrabPrize { get; set; } = -1;
    public int CrabLastPrize { get; set; } = -1;
    public int StunPrize { get; set; } = -1;
    public int FishPrize { get; set; } = -1;
    public int BombCapacity { get; set; } = -1;
    public int ArrowCapacity { get; set; } = -1;
    public int RupeeCapacity { get; set; } = -1;
    public int ArrowRupees { get; set; }
    public int SilverArrowRupees { get; set; }
    public bool RupeeQuiver { get; set; }
    public bool UniversalKeys { get; set; }
    public int RealSword { get; set; } = -1;
    public int RealShield { get; set; } = -1;
    public int RealArmor { get; set; } = -1;
    public Func<int, int> ShieldBlocking;
    public int ShieldLevel(int shield) => ShieldBlocking?.Invoke(shield) ?? shield;
    public Func<int, bool> AncillaActive;
    public bool RunsOwnAncilla(int k) => AncillaActive?.Invoke(k) == true;
    public Action<int> AncillaBeforeDraw, AncillaAfterDraw;
    public void AncillaDrawing(int k) => AncillaBeforeDraw?.Invoke(k);
    public void AncillaDrawn(int k) => AncillaAfterDraw?.Invoke(k);
}

internal sealed class ModItemFlow : IItemFlow
{
    public Func<byte, byte> ItemGiving;
    /// <summary>The game data's own gifts: (the sprite type giving, the game's item) to the item given instead.</summary>
    public Dictionary<(int Sprite, byte Item), byte> PersonGifts;
    /// <summary>The game data's own pictures of items (a receipt id to a PNG file), held up as Link gets them.</summary>
    public Dictionary<int, string> ItemPictures;
    public byte ItemToGive(byte item)
    {
        int k = Triforge.ZeldaGame.ItemOrigin.RunningSprite;
        if (PersonGifts != null && k >= 0 && Triforge.ZeldaGame.ItemOrigin.ChestIndex == -1 && PersonGifts.TryGetValue((Triforge.ZeldaGame.Ram.sprite_type[k], item), out byte own)) item = own;
        return ItemGiving?.Invoke(item) ?? item;
    }
    public Func<int, int> PickingUp;
    public int PickUpItem(int k) => PickingUp?.Invoke(k) ?? -1;
    public Func<int, bool> ItemLook;
    public bool DrawsItemLook(int k) => ItemLook?.Invoke(k) == true;
    public Action<int, int> DrawReceiptPicture;
    public void DrawHeldPicture(int x, int y) => DrawReceiptPicture?.Invoke(x, y);
}

/// <summary>A game item held up drawn by this action (screen x, y, the game item's width).</summary>
internal sealed class HeldPicture : IHeldPicture
{
    private readonly Action<int, int, int> _draw;
    public HeldPicture(Action<int, int, int> draw) => _draw = draw;
    public void Draw(int x, int y, int width) => _draw(x, y, width);
}

internal sealed class ModEnemyRules : IEnemyRules
{
    public byte[] SpriteHealth { get; set; }
    public byte[] SpriteBumpDamage { get; set; }
    public byte[] PlayerDamages { get; set; }
    public byte[] SpriteSpeeds { get; set; }
    public byte[] SpriteSlotSpeeds { get; set; }
    public Func<bool> BlindAtOnce;
    public bool BlindFightsAtOnce() => BlindAtOnce?.Invoke() == true;
    public bool HeartContainerMiddle { get; set; }
    public int HeartContainerOnLinkRoom { get; set; } = -1;
    public bool ArrghusOnGround { get; set; }
    public bool TrinexxNoIceFloor { get; set; }
    public Func<bool> MothulaNoSpikes;
    public bool MothulaHasNoSpikes() => MothulaNoSpikes?.Invoke() == true;
    public byte[] HurtLikeTypes;   // by type, null: each as itself
    public int HurtLike(int type) => HurtLikeTypes?[type] ?? type;
    public bool CopyingEyegores { get; set; }
    public bool TerrorpinsWander { get; set; }
    public bool KodongosGiveUp { get; set; }
    public int GroveRabbitSays { get; set; }
    public bool SetUpNumbersStay { get; set; }
    public int MoldormEyes { get; set; } = 2;
    public bool VitreousEyesEmpty { get; set; }
    public byte[] FlyingTiles { get; set; }
    public Func<int, bool> SpriteWades;
    public bool Wades(int k) => SpriteWades?.Invoke(k) == true;
    public Func<int, int> SpritePalettesFrom;
    public int PalettesFrom(int palette) => SpritePalettesFrom?.Invoke(palette) ?? -1;
    public int TrinexxShellRow { get; set; } = 4;
    public int KholdstareShellRow { get; set; } = -1;
    public Func<int, Triforge.Snes.Ppu.AreaBank> SpriteOwnBank;
    public Triforge.Snes.Ppu.AreaBank OwnBank(int k) => SpriteOwnBank?.Invoke(k);
    public Func<int, ushort[][]> SpriteColors;
    public bool HasSpriteColors => SpriteColors != null;
    public ushort[][] ColorsOf(int k) => SpriteColors?.Invoke(k);
    public Func<int, byte, byte> SpriteDamage;
    public byte DamageTo(int k, byte damage) => SpriteDamage?.Invoke(k, damage) ?? damage;
    // the objects' API's behaviors (Triforge.Api)
    public Func<int, bool> SpriteBehavior;
    public bool RunsOwnBehavior(int k) => SpriteBehavior?.Invoke(k) == true;
    public Func<int, int> SpriteHitBoxScale;
    public int HitBoxScale(int k) => SpriteHitBoxScale?.Invoke(k) ?? 1000;
    public Action<int, int, int> SpriteAfterDraw;
    public void SpriteDrawn(int k, int oamStart, int oamBytes) => SpriteAfterDraw?.Invoke(k, oamStart, oamBytes);
    public Action<int, bool> Starts;
    public Action<int, bool> BossStarts;   // (BossesAway: a boss put away from its room)
    public void SpriteStarts(int k, bool prepared)
    {
        if (!prepared && k < LostFrames.Length) LostFrames[k] = 0;   // (another sprite had the slot)
        if (!prepared && k < Unguarded.Length) Unguarded[k] = PulledFromAfar[k] = Untouchable[k] = false;   // (another sprite had the slot)
        if (prepared && _kept.Remove(k, out int type) && Ram.sprite_type[k] == type && Ram.sprite_state[k] == 0)
            Ram.sprite_state[k] = 9;   // its set-up took it away: active all the same
        BossStarts?.Invoke(k, prepared);
        Starts?.Invoke(k, prepared);
    }
    private readonly Dictionary<int, int> _kept = new();   // by slot, its type: set up, whatever the game's set-up decides
    public void KeepOnceSetUp(int k, int type) => _kept[k] = type;
    public readonly bool[] Unguarded = new bool[64], PulledFromAfar = new bool[64], Untouchable = new bool[64];   // by slot
    public bool IsUnguarded(int k) => k < Unguarded.Length && Unguarded[k];
    public bool IsUntouchable(int k) => k < Untouchable.Length && Untouchable[k];
    // (a lever back up, its room left for a moment, is Link's to pull again)
    public bool IsPulledFromAfar(int k) => k < PulledFromAfar.Length && (PulledFromAfar[k] &= ZeldaGame.Ram.sprite_graphics[k] != 0);
    public Func<int, bool> SpriteRemoved;
    public Func<int, bool> BossMoved;
    public bool IsRemoved(int k) => BossMoved?.Invoke(k) == true || SpriteRemoved?.Invoke(k) == true;
    public Action<int, int, bool, bool> SpriteHit;
    public void OnSpriteHit(int k, int damageClass, bool hammer, bool thrown) => SpriteHit?.Invoke(k, damageClass, hammer, thrown);
    public bool AllHeld { get; set; }
    public readonly int[] LostFrames = new int[64];   // by slot: for how long the sprite has lost sight of Link
    public bool LosesLink(int k) => k < LostFrames.Length && LostFrames[k] > 0 && LostFrames[k]-- > 0;
    public Func<string, int, int, int> RespawnModSprite;
    public int RespawnSprite(string type, int x, int y) => RespawnModSprite?.Invoke(type, x, y) ?? -1;
}

internal sealed class ModPlayerHost : IPlayerHost
{
    public bool LinkHidden { get; set; }
    public int LinkPose { get; set; } = -1;
    public Func<byte, byte> LinkDamage;
    public byte? DamageToLink(byte damage) => LinkDamage?.Invoke(damage);
    public Action<int> LinkRecoil;
    public void OnLinkRecoil(int k) => LinkRecoil?.Invoke(k);
    public Func<byte, byte> LinkFall;
    public byte DamageFromFall(byte game) => LinkFall?.Invoke(game) ?? game;
    public Func<int, bool> FairyComes;
    public bool FairyRevives(int bottle) => FairyComes?.Invoke(bottle) ?? true;
    public Action<int> ShieldStopped;
    public void OnShieldStopped(int k) => ShieldStopped?.Invoke(k);
}

internal sealed class ModWorldRules : IWorldRules
{
    public bool DarkRoomsLit { get; set; }
    public bool InvisibleFloorsShown { get; set; }
    public Func<int, int, int, bool> GameSpriteHidden;
    public bool HidesGameSprite(int area, int x, int y) => GameSpriteHidden?.Invoke(area, x, y) == true;
    public Func<int, IReadOnlyList<(int X, int Y, byte Type)>> ExtraAreaSprites;
    public IReadOnlyList<(int X, int Y, byte Type)> ExtraSpritesIn(int area) => ExtraAreaSprites?.Invoke(area);
    public Func<int, int, int, bool> OverworldSpriteLoading;
    public bool SpriteLoadsNow(int type, int x, int y) => OverworldSpriteLoading?.Invoke(type, x, y) ?? true;
    public Action<int> OverworldDecoded;
    public void OnOverworldDecoded(int area) => OverworldDecoded?.Invoke(area);
    public Func<int, int, byte, byte> OverworldTileAttr;
    public byte TileAttrAt(int x, int y, byte game) => OverworldTileAttr?.Invoke(x, y, game) ?? game;
    public Func<int, byte[]> AreaTileAttr;
    public byte[] TileAttrsOf(int area) => AreaTileAttr?.Invoke(area);
    public Func<int, byte[]> BgSheet;
    public byte[] BackgroundSheet(int sheet) => BgSheet?.Invoke(sheet);
    public Func<int, byte[]> SprSheet;
    public byte[] SpriteSheet(int sheet) => SprSheet?.Invoke(sheet);
    public int MireMedallion { get; set; } = -1;
    public int TurtleRockMedallion { get; set; } = -1;
    public bool[] PrizeCrystal { get; set; }
    public byte[] PrizeBit { get; set; }
    public byte[] PrizeFalling { get; set; }

    /// <summary>The inverted world; setting it moves the pyramid's portal to the other world.</summary>
    public bool Inverted
    {
        get => _inverted;
        set
        {
            _inverted = value;
            ZeldaGame.Sprite.SetInvertedPortal(value);
        }
    }
    private bool _inverted;

    public Func<bool?> AgahnimDoorLocked;
    public bool? AgahnimDoorLocks() => AgahnimDoorLocked?.Invoke();
    public Func<int, int, bool> MirrorBonk;
    /// <summary>The game data's own places where the mirror cannot put Link (the GD Editor's: 16-pixel world cells, Link's feet).</summary>
    public HashSet<(int X, int Y)> MirrorBlocks;
    public bool MirrorBonksAt(int x, int y) => MirrorBonk?.Invoke(x, y) == true || MirrorBlocks != null && MirrorBlocks.Contains(((x + 8) >> 4, (y + 16) >> 4));
    public bool SmithEntersAnyDoor { get; set; }
    public bool FloodgateStays { get; set; }
    public float DarkRoomLight { get; set; }
    public bool FlashesOff { get; set; }
    public Func<uint, uint> OwnGroundColor;
    public ushort GroundColor(ushort game) => OwnGroundColor == null ? game : (ushort)Triforge.Api.Colors.ToSnes(OwnGroundColor(Triforge.Api.Colors.FromSnes(game)));
    public bool PowderAnyTime { get; set; }
    public Func<bool, bool> LampCone;
    public bool LampLights(bool game) => LampCone?.Invoke(game) ?? game;
    public Func<bool, bool> MantlePushed;
    public bool MantleMoves(bool game) => MantlePushed?.Invoke(game) ?? game;
    public Func<int, ushort, ushort> SignRead;
    public ushort SignMessage(int area, ushort message) => SignRead?.Invoke(area, message) ?? message;
    public byte HeraMusic => (byte)Triforge.Api.Game.World.Entrances[Triforge.Api.EntranceId.TowerOfHera].Music;
    public Func<bool, IEnumerable<Triforge.Api.MapMark>> MapMarksNow;
    public IReadOnlyList<int[]> MapMarks(bool darkWorld) => MapMarksNow?.Invoke(darkWorld)?.Take(7).Select(m => new[] { m.X, m.Y, m.Icon, m.Number }).ToList();
    public bool MenuAfterBoss { get; set; }
    public int DigsForPrize { get; set; } = -1;
    public bool ChestGameLastWins { get; set; }
    public Func<bool?> SmithsGiving;
    public bool? SmithsGive() => SmithsGiving?.Invoke();
    public bool PondsTakeBottles { get; set; }
    public int UncleHolds { get; set; } = 3;
    public Func<int, int> SpikeFloor;
    public byte SpikeFloorDamage(byte game) => (byte)Math.Clamp(SpikeFloor?.Invoke(game) ?? game, 0, 0xa0);
    public Func<int, int?> FightDraw;
    public int Draw(int who) => FightDraw?.Invoke(who) ?? -1;
    public Func<int, int> OverworldSong;
    public int SongFor(int game) => OverworldSong?.Invoke(game) ?? game;
    public bool PlaysSongList { get; set; }
    public bool SongsByPlace { get; set; }
    public bool VillageSongStays { get; set; }
    public Func<SongMoment, int, int> OverworldSongAt;
    public int SongAt(SongMoment moment, int game) => OverworldSongAt?.Invoke(moment, game) ?? game;
    public long Corrected { get; set; }
    public Func<bool, bool> BirdAfterAgahnim;
    public bool BirdComes(bool game) => BirdAfterAgahnim?.Invoke(game) ?? game;
    public int AreaLookDifference(int from, int seen) => Triforge.Api.OverworldLooks.Difference(from, seen);
    public Func<int, bool> WhirlpoolTouched;
    public bool HoldsWhirlpool(int k) => WhirlpoolTouched?.Invoke(k) == true;
    public int WhirlpoolRow { get; set; } = -1;
    public void OnWhirlpoolOver() => WhirlpoolRow = -1;
    public IModWorldHost ModWorld { get; set; }
}

internal sealed class ModDoorRules : IDoorRules
{
    public Func<int, int, bool, int> EntranceEntering;
    public int EnterEntrance(int entrance, int door, bool goingIn) => EntranceEntering?.Invoke(entrance, door, goingIn) ?? -1;
    public Action IrisClosed;
    public void OnIrisClosed() => IrisClosed?.Invoke();
    public Func<int, int?> RoomExit;
    public int? ExitOf(int room) => RoomExit?.Invoke(room);
    public Action<int> RoomDrawn;
    public void OnRoomDrawn(int room) => RoomDrawn?.Invoke(room);
    public Action<int> DoorTaken;
    public void OnDoorTaken(int door) => DoorTaken?.Invoke(door);
    public Func<(int, int)?> EntranceDoorFrame;
    public (int, int)? DoorFrameOnArrival() => EntranceDoorFrame?.Invoke();
    public Func<bool?> WalkDownInto;
    public bool? WalksDownInto() => WalkDownInto?.Invoke();
    public Action OverworldFromDungeon;
    public void OnOverworldFromDungeon() => OverworldFromDungeon?.Invoke();
    public Action<int> StartingPointLoading;
    public void OnStartingPointLoading(int point) => StartingPointLoading?.Invoke(point);
    public Func<int, bool> StartAtExit;
    public bool StartsAtExit(int place) => StartAtExit?.Invoke(place) == true;
}

internal sealed class ModStoryRules : IStoryRules
{
    public Func<int, int> StoryRule;
    public int RuleAnswer(int rule) => StoryRule?.Invoke(rule) ?? -1;
    public Func<int, bool> StoryEvent;
    public bool GameWritesEvent(int ev) => StoryEvent?.Invoke(ev) ?? true;
    public Func<int> WorldStepOf;
    public int WorldStep() => WorldStepOf?.Invoke() ?? Ram.sram_progress_indicator;
    public byte[] SpawnMenu { get; set; }
    public Func<int> SpawnMenuChoose;
    public bool HasSpawnBox => SpawnMenuChoose != null;
    public int ChooseSpawn() => SpawnMenuChoose?.Invoke() ?? -1;
    public int EndingRoom { get; set; }
    public int FirstStartingPoint { get; set; } = -1;
    public Func<bool> OutdoorStart;
    public bool StartsOutdoors() => OutdoorStart?.Invoke() == true;
    public Func<int, int> FortuneReading;
    public int FortuneFor(int message) => FortuneReading?.Invoke(message) ?? message;
    public Func<int, bool> CreditsSkip;
    public bool SkipsCreditsScene(int scene) => CreditsSkip?.Invoke(scene) == true;
    public Func<bool> CreditsFast;
    public bool CreditsAreFast() => CreditsFast?.Invoke() == true;
    public bool CreditsTellDeaths { get; set; } = true;
    public Func<int, int> TextOpening;
    public int AnswerBeforeText(int message) => TextOpening?.Invoke(message) ?? -1;
    public Func<int, byte[]> CustomMessage;
    public byte[] CustomMessageText(int message) => CustomMessage?.Invoke(message);
    public Action<byte[], int> NewFile;
    public void NewFileMade(byte[] sram, int offset) => NewFile?.Invoke(sram, offset);
}

internal sealed class ModMenuHost : IMenuHost
{
    public Action InventoryMenuOpened;
    public void OnItemMenuOpened() => InventoryMenuOpened?.Invoke();
    public Func<bool, bool> InventoryMenuInput;
    public bool ItemMenuTakesInput(bool lrHoldItems) => InventoryMenuInput?.Invoke(lrHoldItems) == true;
    public Func<int> InventoryPageCount;
    public int ItemMenuPageCount() => InventoryPageCount?.Invoke() ?? 0;
    public IModItemHost ModItems { get; set; }
    public bool HideHudKeyIcon { get; set; }
    public bool HideMenuBigKey { get; set; }
    public int MenuStep { get; set; }
    public int HeartBeep { get; set; } = -1;
    public bool? LRSwapItems { get; set; }
    public Func<int, int> FileHeartPalette { get; set; }   // (by game file 1-3; -1: the game's)
    public ushort FileHeart(int file, ushort game) => (FileHeartPalette?.Invoke(file + 1) ?? -1) is >= 0 and var palette ? (ushort)(game & ~0x1c00 | palette << 10) : game;
    public Func<bool> MapOpening;
    public bool MapOpens() => MapOpening?.Invoke() ?? true;
    public Action ModDungeonMap;
    public void OpenModDungeonMap() => ModDungeonMap?.Invoke();
    public Func<Triforge.Api.DungeonId, Triforge.Api.ModImage> FloorBoss;
    public bool DrawsFloorBoss(int dungeon, int x, int y)
    {
        if (FloorBoss?.Invoke((Triforge.Api.DungeonId)dungeon) is not { } picture)
            return false;
        Triforge.Api.Game.Graphics.DrawHud(picture, 0, x + 4 - picture.FrameWidth / 2, y + 5 - picture.FrameHeight / 2);
        return true;
    }
    public Action<ushort[]> HudLayout;
    public bool LaysOutHud => HudLayout != null;
    public void LayoutHud(ushort[] tiles) => HudLayout?.Invoke(tiles);
    public (int Dx, int Dy, bool Hidden) HudPieceMoved(HudPiece piece) => HudLayout == null ? default : Triforge.Api.HudDrawings.Instance.PartMoved((Triforge.Api.HudPart)piece);
    public int[] WarePrices;   // the game data's own prices (wares 7-13), 0: the game's, -1: free
    // the game data's own shops, by room and the area Link came in from: each place's ware (0 the game's, -1 empty,
    // 7-13) and price (0 the game's or WarePrices', -1 free)
    public Dictionary<(int Room, int Area), (int[] Wares, int[] Prices)> Shops;
    private (int[] Wares, int[] Prices)? ShopHere() =>
        Shops != null && Shops.TryGetValue((Triforge.ZeldaGame.Ram.dungeon_room_index, Triforge.ZeldaGame.Ram.overworld_area_index), out var s) ? s : null;
    public int WarePrice(int ware, int price)
    {
        if (ShopHere() is { } s)
            for (int i = 0; i < 3; i++)
                if (s.Prices[i] != 0 && s_placed[i] == ware) return Math.Max(0, s.Prices[i]);
        return WarePrices is { } p && ware - 7 is >= 0 and < 7 && p[ware - 7] != 0 ? Math.Max(0, p[ware - 7]) : price;
    }
    private readonly int[] s_placed = new int[3];
    public int ShopItem(int place, int item)
    {
        if (ShopHere() is { } s && place is >= 0 and < 3 && s.Wares[place] is >= 7 and <= 13) item = s.Wares[place];
        if (place is >= 0 and < 3) s_placed[place] = item;
        return item;
    }
    public void DrawWarePrice(int x, int y, int price) => Triforge.Api.GameShops.DrawPrice(x, y, price);
    public Func<int, int, IShopWare> ShopWare;
    public IShopWare WareAt(int place, int item) =>
        ShopWare?.Invoke(place, item) ?? (ShopHere() is { } s && place is >= 0 and < 3 && s.Wares[place] < 0 ? EmptyWare.One : null);

    // a place the game data leaves empty
    private sealed class EmptyWare : IShopWare
    {
        public static readonly EmptyWare One = new();
        public bool CanBuy() => false;
        public int Refusal => -1;
        public bool Pay() => false;
        public bool Stays => false;
        public void Bought() { }
        public void Draw(int x, int y) { }
        public bool Gone() => true;
        public bool Empty => true;
    }
    public bool HappinessPondSells { get; set; }
    public Func<bool> ShopKeeperHidden;
    public bool IsShopKeeperHidden() => ShopKeeperHidden?.Invoke() == true;
    public Func<bool> ShopKeeperSilent;
    public bool IsShopKeeperSilent() => ShopKeeperSilent?.Invoke() == true;
    public Func<bool?> ShopKeeperDark;
    public bool IsShopKeeperDark(bool game) => ShopKeeperDark?.Invoke() ?? game;
    public Func<int, int, int, int, bool, bool> DrawBomb;
    public bool DrawsBomb(int k, int x, int y, int z, bool flashing) => DrawBomb?.Invoke(k, x, y, z, flashing) == true;
    public Func<bool> TitleWaits;
    public bool TitleStays() => TitleWaits?.Invoke() == true;
}

internal sealed class ModGameEvents : IGameEvents
{
    public Action<byte> ItemReceived;
    public void OnItemReceived(byte item) => ItemReceived?.Invoke(item);
    public Action<int> SpriteKilled;
    public void OnSpriteKilled(int k) => SpriteKilled?.Invoke(k);
    public Action<int, int, int> TerrainBroken;
    public void OnTerrainBroken(int kind, int x, int y) => TerrainBroken?.Invoke(kind, x, y);
    public Action<int, int> GroundDug;
    public void OnGroundDug(int x, int y) => GroundDug?.Invoke(x, y);
    public Action Bonk;
    public void OnBonk() => Bonk?.Invoke();
    public Action<string> StateLoaded;
    public void OnStateLoaded(string file) => StateLoaded?.Invoke(file);
    public Action<string> StateSaved;
    public void OnStateSaved(string file) => StateSaved?.Invoke(file);
    public Func<byte[]> StateCapture;
    public byte[] CaptureState() => StateCapture?.Invoke();
    public Action<byte[]> StateRestored;
    public void OnStateRestored(byte[] part) => StateRestored?.Invoke(part);
    public Action<bool> FileWriting;
    public void OnFileWriting(bool before) => FileWriting?.Invoke(before);
    public Action<int> FileSaved;
    public void OnFileSaved(int file) => FileSaved?.Invoke(file);
    public Action<int, int> FileCopied;
    public void OnFileCopied(int from, int to) => FileCopied?.Invoke(from, to);
    public Action<int> FileErased;
    public void OnFileErased(int file) => FileErased?.Invoke(file);
    public Func<int, byte, byte> FileChoosing;
    public byte ChooseFileButtons(int file, byte buttons) => FileChoosing?.Invoke(file, buttons) ?? buttons;
    public Action<int, int> FileSelectLink;
    public void OnFileSelectLinkDrawn(int file, int oam) => FileSelectLink?.Invoke(file, oam);
}

internal sealed class ModSoundHost : ISoundHost
{
    public void ProcessBuses(int samples, int sampleRate) => Triforge.Api.SoundBus.ProcessAll(samples, sampleRate);
    public bool MusicOff { get; set; }
    public bool FanfaresAreShort { get; set; }
    public EffectTables Effects { get; set; }
    public Func<int, IEnumerable<int>> Recordings;
    public int RecordingFor(int track, Func<int, bool> isThere)
    {
        foreach (int recording in Recordings?.Invoke(track) ?? Array.Empty<int>())
            if (isThere(recording))
                return recording;
        return track;
    }
}
