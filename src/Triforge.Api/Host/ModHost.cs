using System;
using System.Collections.Generic;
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
    public int SecretOutdoorMask { get; set; } = 8;
    public byte[] DigPrizes { get; set; }
    public int[] WeaponDamages;   // the game data's own kEnemyDamages (128: class * 8 + row), -1: the game's
    public byte WeaponDamage(int index, byte game) => WeaponDamages is { } d && index >= 0 && index < d.Length && d[index] >= 0 ? (byte)d[index] : game;
    public int BeamFrom = -1;        // the first sword with a beam (1-4, 0 none), -1: the game's
    public bool BeamAnyHealth;       // the beam whatever Link's hearts
    public bool SwordBeam(int sword, bool healthy, bool game) =>
        BeamFrom < 0 && !BeamAnyHealth ? game
        : sword is >= 1 and <= 4 && (healthy || BeamAnyHealth) && (BeamFrom < 0 ? sword >= 2 : BeamFrom > 0 && sword >= BeamFrom);
    public bool MedallionsWithoutSword { get; set; }
    public bool TabletsWithHammer { get; set; }
    public bool CurtainsOpen { get; set; }
    public bool HammerBreaksBarrier { get; set; }
    public bool HammerHurtsGanon { get; set; }
    public int PotionHealth { get; set; } = 0xa0;
    public int PotionMagic { get; set; } = 0x80;
    public int Stuns { get; set; } = 3;
    public byte[] CapeDepletion { get; set; }
    public bool ByrnaNoProtection { get; set; }
    public bool NoFairyCatching { get; set; }
    public bool SilverArrowsOnlyOnGanon { get; set; }
    public byte PowderFairy { get; set; } = 0xe3;
    public Func<byte, byte> PrizeReplace;
    public byte Prize(byte type) => PrizeReplace?.Invoke(type) ?? type;
    public byte[] PrizePacks { get; set; }
    public byte[] TreePullPrizes { get; set; }
    public int CrabPrize { get; set; } = -1;
    public int CrabLastPrize { get; set; } = -1;
    public int StunPrize { get; set; } = -1;
    public int FishPrize { get; set; } = -1;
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
    public void SpriteStarts(int k, bool prepared) { BossStarts?.Invoke(k, prepared); Starts?.Invoke(k, prepared); }
    public Func<int, bool> SpriteRemoved;
    public Func<int, bool> BossMoved;
    public bool IsRemoved(int k) => BossMoved?.Invoke(k) == true || SpriteRemoved?.Invoke(k) == true;
    public Action<int, int, bool> SpriteHit;
    public void OnSpriteHit(int k, int damageClass, bool hammer) => SpriteHit?.Invoke(k, damageClass, hammer);
    public Func<string, int, int, int> RespawnModSprite;
    public int RespawnSprite(string type, int x, int y) => RespawnModSprite?.Invoke(type, x, y) ?? -1;
}

internal sealed class ModPlayerHost : IPlayerHost
{
    public bool LinkHidden { get; set; }
    public Func<byte, byte> LinkDamage;
    public byte? DamageToLink(byte damage) => LinkDamage?.Invoke(damage);
    public Action<int> LinkRecoil;
    public void OnLinkRecoil(int k) => LinkRecoil?.Invoke(k);
}

internal sealed class ModWorldRules : IWorldRules
{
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
    public bool PowderAnyTime { get; set; }
    public Func<int, int> OverworldSong;
    public int SongFor(int game) => OverworldSong?.Invoke(game) ?? game;
    public bool PlaysSongList { get; set; }
    public int AreaLookDifference(int from, int seen) => Triforge.Api.OverworldLooks.Difference(from, seen);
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
    public Func<bool> MapOpening;
    public bool MapOpens() => MapOpening?.Invoke() ?? true;
    public Action ModDungeonMap;
    public void OpenModDungeonMap() => ModDungeonMap?.Invoke();
    public Action<ushort[]> HudLayout;
    public bool LaysOutHud => HudLayout != null;
    public void LayoutHud(ushort[] tiles) => HudLayout?.Invoke(tiles);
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
        public int Price => 0;
        public bool CanBuy() => false;
        public void Bought() { }
        public void Draw(int x, int y) { }
        public bool Gone() => true;
        public bool Empty => true;
    }
    public Func<bool> ShopKeeperHidden;
    public bool IsShopKeeperHidden() => ShopKeeperHidden?.Invoke() == true;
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
}
