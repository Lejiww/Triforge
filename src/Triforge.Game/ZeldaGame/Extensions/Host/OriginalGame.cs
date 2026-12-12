using System.Collections.Generic;

namespace Triforge.ZeldaGame;

/// <summary>
/// The answers of the original game, exactly as the C plays it: every rule the game's own, every event heard by
/// no one. <see cref="GameHost"/> uses it until the layers above put theirs in.
/// </summary>
public sealed class OriginalGame : IItemRules, IItemFlow, IEnemyRules, IPlayerHost, IWorldRules, IDoorRules, IStoryRules,
    IMenuHost, IGameEvents, ISoundHost
{
    public static readonly OriginalGame Instance = new();

    private OriginalGame() { }

    // IItemRules
    public int MagicCost(int x, int consumption, int game) => game;
    public byte WeaponDamage(int index, byte game) => game;
    public bool SwordBeam(int sword, bool healthy, bool game) => game;
    public bool MedallionsWithoutSword => false;
    public bool TabletsWithHammer => false;
    public bool CurtainsOpen => false;
    public bool HammerBreaksBarrier => false;
    public bool HammerHurtsGanon => false;
    public int PotionHealth => 0xa0;
    public int PotionMagic => 0x80;
    public int Stuns => 3;
    public byte[] CapeDepletion => null;
    public bool ByrnaNoProtection => false;
    public bool NoFairyCatching => false;
    public bool SilverArrowsOnlyOnGanon => false;
    public byte PowderFairy => 0xe3;
    public byte Prize(byte type) => type;
    public byte[] PrizePacks => null;
    public byte[] PrizeMasks => null;
    public byte[] SecretItems => null;
    public int SecretOutdoorMask => 8;
    public byte[] DigPrizes => null;
    public byte[] TreePullPrizes => null;
    public int CrabPrize => -1;
    public int CrabLastPrize => -1;
    public int StunPrize => -1;
    public int FishPrize => -1;
    public int ArrowRupees => 0;
    public int SilverArrowRupees => 0;
    public bool RupeeQuiver => false;
    public bool UniversalKeys => false;
    public int RealSword => -1;
    public int RealShield => -1;
    public int RealArmor => -1;
    public int ShieldLevel(int shield) => shield;
    public bool RunsOwnAncilla(int k) => false;
    public void AncillaDrawing(int k) { }
    public void AncillaDrawn(int k) { }

    // IItemFlow
    public byte ItemToGive(byte item) => item;
    public int PickUpItem(int k) => -1;
    public bool DrawsItemLook(int k) => false;
    public void DrawHeldPicture(int x, int y) { }

    // IEnemyRules
    public byte[] SpriteHealth => null;
    public byte[] SpriteBumpDamage => null;
    public byte[] PlayerDamages => null;
    public byte[] SpriteSpeeds => null;
    public byte[] SpriteSlotSpeeds => null;
    public void SpriteStarts(int k, bool prepared) { }
    public bool BlindFightsAtOnce() => false;
    public bool HeartContainerMiddle => false;
    public int HeartContainerOnLinkRoom => -1;
    public bool ArrghusOnGround => false;
    public bool TrinexxNoIceFloor => false;
    public bool MothulaHasNoSpikes() => false;
    public bool Wades(int k) => false;
    public int PalettesFrom(int palette) => -1;
    public int TrinexxShellRow => 4;
    public int KholdstareShellRow => -1;
    public Triforge.Snes.Ppu.AreaBank OwnBank(int k) => null;
    public bool HasSpriteColors => false;
    public ushort[][] ColorsOf(int k) => null;
    public byte DamageTo(int k, byte damage) => damage;
    public bool RunsOwnBehavior(int k) => false;
    public void SpriteDrawn(int k, int oamStart, int oamBytes) { }
    public bool IsRemoved(int k) => false;
    public void OnSpriteHit(int k, int damageClass, bool hammer) { }
    public int RespawnSprite(string type, int x, int y) => -1;

    // IPlayerHost
    public bool LinkHidden => false;
    public byte? DamageToLink(byte damage) => null;
    public void OnLinkRecoil(int k) { }

    // IWorldRules
    public bool HidesGameSprite(int area, int x, int y) => false;
    public IReadOnlyList<(int X, int Y, byte Type)> ExtraSpritesIn(int area) => null;
    public bool SpriteLoadsNow(int type, int x, int y) => true;
    public void OnOverworldDecoded(int area) { }
    public byte TileAttrAt(int x, int y, byte game) => game;
    public byte[] TileAttrsOf(int area) => null;
    public byte[] BackgroundSheet(int sheet) => null;
    public byte[] SpriteSheet(int sheet) => null;
    public int MireMedallion => -1;
    public int TurtleRockMedallion => -1;
    public bool[] PrizeCrystal => null;
    public byte[] PrizeBit => null;
    public byte[] PrizeFalling => null;
    public bool Inverted => false;
    public bool? AgahnimDoorLocks() => null;
    public bool MirrorBonksAt(int x, int y) => false;
    public bool SmithEntersAnyDoor => false;
    public bool FloodgateStays => false;
    public bool PowderAnyTime => false;
    public int SongFor(int game) => game;
    public bool PlaysSongList => false;
    public int AreaLookDifference(int from, int seen) => -1;
    public IModWorldHost ModWorld => null;

    // IDoorRules
    public int EnterEntrance(int entrance, int door, bool goingIn) => -1;
    public void OnIrisClosed() { }
    public int? ExitOf(int room) => null;
    public void OnRoomDrawn(int room) { }
    public void OnDoorTaken(int door) { }
    public (int, int)? DoorFrameOnArrival() => null;
    public bool? WalksDownInto() => null;
    public void OnOverworldFromDungeon() { }
    public void OnStartingPointLoading(int point) { }
    public bool StartsAtExit(int place) => false;

    // IStoryRules
    public int RuleAnswer(int rule) => -1;
    public bool GameWritesEvent(int ev) => true;
    public int WorldStep() => Ram.sram_progress_indicator;
    public byte[] SpawnMenu => null;
    public bool HasSpawnBox => false;
    public int ChooseSpawn() => -1;
    public int EndingRoom => 0;
    public int FirstStartingPoint => -1;
    public bool StartsOutdoors() => false;
    public int FortuneFor(int message) => message;
    public bool SkipsCreditsScene(int scene) => false;
    public int AnswerBeforeText(int message) => -1;
    public byte[] CustomMessageText(int message) => null;
    public void NewFileMade(byte[] sram, int offset) { }

    // IMenuHost
    public int WarePrice(int ware, int price) => price;
    public bool LaysOutHud => false;
    public void LayoutHud(ushort[] tiles) { }
    public void DrawWarePrice(int x, int y, int price) { }
    public void OnItemMenuOpened() { }
    public bool ItemMenuTakesInput(bool lrHoldItems) => false;
    public int ItemMenuPageCount() => 0;
    public IModItemHost ModItems => null;
    public bool HideHudKeyIcon => false;
    public bool HideMenuBigKey => false;
    public bool MapOpens() => true;
    public void OpenModDungeonMap() { }
    public IShopWare WareAt(int place, int item) => null;
    public int ShopItem(int place, int item) => item;
    public bool IsShopKeeperHidden() => false;
    public bool TitleStays() => false;
    public void OnSpriteKilled(int k) { }
    public int HitBoxScale(int k) => 1000;
    public bool DrawsBomb(int k, int x, int y, int z, bool flashing) => false;

    // IGameEvents
    public void OnItemReceived(byte item) { }
    public void OnTerrainBroken(int kind, int x, int y) { }
    public void OnStateLoaded(string file) { }
    public void OnStateSaved(string file) { }
    public byte[] CaptureState() => null;
    public void OnStateRestored(byte[] part) { }
    public void OnFileWriting(bool before) { }
    public void OnFileSaved(int file) { }
    public void OnFileCopied(int from, int to) { }
    public void OnFileErased(int file) { }
    public byte ChooseFileButtons(int file, byte buttons) => buttons;
    public void OnFileSelectLinkDrawn(int file, int oam) { }

    // ISoundHost
    public void ProcessBuses(int samples, int sampleRate) { }
}
