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
    public bool SwordWhileSwimming => false;
    public bool DashWithoutBoots => false;
    public bool BonksNeedBoots => false;
    public bool MedallionsWithoutSword => false;
    public bool TabletsWithHammer => false;
    public bool CurtainsOpen => false;
    public bool HammerBreaksBarrier => false;
    public bool HammerHurtsGanon => false;
    public bool UseHeldBottle(int bottle) => false;
    public string HeldBottleName(int bottle) => null;
    public int PotionHealth => 0xa0;
    public int PotionMagic => 0x80;
    public int Stuns => 3;
    public byte[] CapeDepletion => null;
    public bool ByrnaNoProtection => false;
    public byte[] ByrnaDepletion => null;
    public int Endless => 0;
    public bool NoFairyCatching => false;
    public bool SilverArrowsOnlyOnGanon => false;
    public byte PowderFairy => 0xe3;
    public byte Prize(byte type) => type;
    public bool NoPrize(int sprite) => false;
    public bool NoSecret(int kind) => false;
    public byte HiddenPrize(byte type) => type;
    public byte[] PrizePacks => null;
    public byte[] PrizeMasks => null;
    public byte[] SecretItems => null;
    public int SecretSprite(int code) => -1;
    public int PotGives(int room, int place) => -1;
    public byte[] BushSecrets => null;
    public int SecretOutdoorMask => 8;
    public byte[] DigPrizes => null;
    public byte[] TreePullPrizes => null;
    public int CrabPrize => -1;
    public int CrabLastPrize => -1;
    public int StunPrize => -1;
    public int FishPrize => -1;
    public int BombCapacity => -1;
    public int ArrowCapacity => -1;
    public int RupeeCapacity => -1;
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
    public int HurtLike(int type) => type;
    public int WeaponRow(int type, int weapon, int game) => game;
    public bool CopyingEyegores => false;
    public bool TerrorpinsWander => false;
    public bool KodongosGiveUp => false;
    public int GroveRabbitSays => 0;
    public int MoldormEyes => 2;
    public bool VitreousEyesEmpty => false;
    public byte[] FlyingTiles => null;
    public bool Wades(int k) => false;
    public int PalettesFrom(int palette) => -1;
    public int TrinexxShellRow => 4;
    public int KholdstareShellRow => -1;
    public bool ShellTakenOff(int k) => false;
    public Triforge.Snes.Ppu.AreaBank OwnBank(int k) => null;
    public bool HasSpriteColors => false;
    public ushort[][] ColorsOf(int k) => null;
    public byte DamageTo(int k, byte damage) => damage;
    public (int X, int Y)? AimOf(int k) => null;
    public bool RunsOwnBehavior(int k) => false;
    public bool WatchesDrawing(int k) => false;
    public void SpriteDrawn(int k, byte[] before) { }
    public bool IsRemoved(int k) => false;
    public void OnSpriteHit(int k, int damageClass, bool hammer, bool thrown) { }
    public bool Flies(int k) => false;
    public byte Resisted(int k, int damageClass, bool hammer, bool thrown, byte damage) => damage;
    public int RespawnSprite(string type, int x, int y) => -1;
    public bool IsUnguarded(int k) => false;
    public bool IsHeld(int k) => false;
    public bool IsUntouchable(int k) => false;
    public bool IsPulledFromAfar(int k) => false;
    public bool AllHeld => false;
    public bool LosesLink(int k) => false;

    // IPlayerHost
    public bool LinkHidden => false;
    public int HiddenLinkParts => 0;
    public bool DrawsLinkBody => false;
    public int DrawLinkBody(int entry, byte priority) => 0;
    public int LinkPose => -1;
    public bool RunMove() => false;
    public int LinkPace => 100;
    public int SpinPace => 0;
    public System.Func<ushort, ushort> LinkTint => null;
    public bool LinkInAir => false;
    public byte? DamageToLink(byte damage) => null;
    public void OnLinkRecoil(int k) { }
    public byte DamageFromFall(byte game) => game;
    public bool FairyRevives(int bottle) => true;
    public int GetsUp(int player, bool comes, int hearts) => hearts;
    public int FallsBelow(int player, int room, ref int hearts) => 0;
    public void DrawSpectator(int player, int x, int y, int points) { }
    public void OnShieldStopped(int k) { }
    public void DrawPartner(int player, int x, int y, ushort[] tiles) { }
    public void DrawPartnerMark(int player, int x, int y, bool small) { }

    // IWorldRules
    public bool HidesChests(int room) => false;
    public bool DarkRoomsLit => false;
    public bool InvisibleFloorsShown => false;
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
    public IDungeonPrize OwnPrize(int dungeon) => null;
    public ushort[] TurtleRockPegs => null;
    public bool StarsHoldDoors => true;
    public bool Inverted => false;
    public bool? AgahnimDoorLocks() => null;
    public bool MirrorBonksAt(int x, int y) => false;
    public bool SmithEntersAnyDoor => false;
    public bool FloodgateStays => false;
    public bool FlashesOff => false;
    public ushort GroundColor(ushort game) => game;
    public void TilesDrawing(Triforge.Snes.Ppu ppu) { }
    public float DarkRoomLight => 0;
    public bool PowderAnyTime => false;
    public bool LampLights(bool game) => game;
    public bool MantleMoves(bool game) => game;
    public ushort SignMessage(int area, ushort message) => message;
    public byte HeraMusic => 0x11;
    public IReadOnlyList<int[]> MapMarks(bool darkWorld) => null;
    public bool MenuAfterBoss => false;
    public int DigsForPrize => -1;
    public bool ChestGameLastWins => false;
    public bool? SmithsGive() => null;
    public bool PondsTakeBottles => false;
    public int UncleHolds => 3;
    public byte SpikeFloorDamage(byte game) => game;
    public int Draw(int who) => -1;
    public int SongFor(int game) => game;
    public bool PlaysSongList => false;
    public bool SongsByPlace => false;
    public bool VillageSongStays => false;
    public int SongAt(SongMoment moment, int game) => game;
    public long Corrected => 0;
    public bool BirdComes(bool game) => game;
    public int AreaLookDifference(int from, int seen) => -1;
    public bool HoldsWhirlpool(int k) => false;
    public int WhirlpoolRow => -1;
    public void OnWhirlpoolOver() { }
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
    public bool CreditsAreFast() => false;
    public bool CreditsTellDeaths => true;
    public int AnswerBeforeText(int message) => -1;
    public byte[] CustomMessageText(int message) => null;
    public void NewFileMade(byte[] sram, int offset) { }

    // IMenuHost
    public int WarePrice(int ware, int price) => price;
    public bool LaysOutHud => false;
    public void LayoutHud(ushort[] tiles) { }
    public (int Dx, int Dy, bool Hidden) HudPieceMoved(HudPiece piece) => default;
    public void DrawWarePrice(int x, int y, int price) { }
    public void OnItemMenuOpened() { }
    public bool ItemMenuTakesInput(bool lrHoldItems) => false;
    public int ItemMenuPageCount() => 0;
    public IModItemHost ModItems => null;
    public bool HideHudKeyIcon => false;
    public bool HideMenuBigKey => false;
    public bool PrizesTogether => false;
    public int MenuStep => 0;
    public int HeartBeep => -1;
    public bool? LRSwapItems => null;
    public ushort FileHeart(int file, ushort game) => game;
    public bool MapOpens() => true;
    public void OpenModDungeonMap() { }
    public bool DrawsFloorBoss(int dungeon, int x, int y) => false;
    public IShopWare WareAt(int place, int item) => null;
    public int ShopItem(int place, int item) => item;
    public bool HappinessPondSells => false;
    public bool IsShopKeeperHidden() => false;
    public bool IsShopKeeperSilent() => false;
    public bool IsShopKeeperDark(bool game) => game;
    public bool TitleStays() => false;
    public void OnSpriteKilled(int k) { }
    public int HitBoxScale(int k) => 1000;
    public Sprite.SpriteHitBox.Own? BodyOf(int k) => null;
    public bool DrawsBomb(int k, int x, int y, int z, bool flashing) => false;

    // IGameEvents
    public void OnItemReceived(byte item) { }
    public void OnTerrainBroken(int kind, int x, int y) { }
    public void OnGroundDug(int x, int y) { }
    public void OnPegPounded(int x, int y) { }
    public bool OnLifting(int x, int y, int kind, int gloves, bool can) => can;
    public void OnTorchChanged(int x, int y, bool lit) { }
    public void OnBonk() { }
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
    public int RecordingFor(int track, System.Func<int, bool> isThere) => track;
    public bool MusicOff => false;
    public bool GameOff => false;
    public bool FanfaresAreShort => false;
    public EffectTables Effects => null;
    public byte EffectSent(int channel, byte value) => value;
    public void ProcessBuses(int samples, int sampleRate) { }
}
