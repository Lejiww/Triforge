using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The game host's side of the modding layer: called around each game frame (only while mods run). It turns
/// what changed during the frame into <see cref="Game.Events"/>, by comparing the game's state with the previous
/// frame's: the game code itself is not filled with event calls, and the events stay right whatever path of the
/// game made the change.
/// </summary>
internal static partial class ModHooks
{
    private static long s_frame;
    private static readonly System.Collections.Generic.HashSet<string> s_noSaveWarned = new();
    private static Buttons s_prevButtons;
    private static readonly InputArgs s_input = new();
    private static readonly List<(int Item, ItemSource Source)> s_items = new();
    private static ItemSource? s_givingSource;   // where the item the game is giving comes from (ItemGiving, then ItemReceived)
    private static readonly Dictionary<int, (int cls, bool hammer, bool thrown, SwordBlow? sword)> s_hitClass = new();   // the last hit of each sprite slot (ModHost.Enemies.SpriteHit)

    // State seen at the end of the previous frame.
    private static bool s_started;
    private static int s_module, s_area = -1, s_room = -1, s_health, s_rupees, s_magic;
    private static bool s_loaded = true;   // a load since the last room entered (Game.Graphics.SpritePalettes)
    private static int s_loads;            // (RoomFrame.Loads, last seen)
    private static int s_namedFile;   // the game file just named (1-3), not played yet

    /// <summary>A game file made new outside the name screen (the editor's Test here): its data then starts empty.</summary>
    internal static void FileMadeNew(int file) => s_namedFile = file;
    private static bool s_indoors;
    private static ModWorld s_world;
    private static byte[] s_spriteState = new byte[16], s_spriteHealth = new byte[16], s_spriteType = new byte[16];
    private static ModSpriteType[] s_spriteMod = new ModSpriteType[16];
    private static bool s_messageOpen, s_stateLoaded, s_stateHadMods;

    /// <summary>The hooks run: a mod is loaded, or the game data has events with commands (MapEventRunner).</summary>
    public static bool Started { get; private set; }

    /// <summary>A frame of the game is being played: what the mods do now comes from it (host).</summary>
    public static bool InFrame { get; set; }

    private const int kButtons = 0xfff | FourthItem.Button;   // (the bits of a frame's inputs that Api.Buttons names)

    /// <summary>The frame's buttons as the mods press them in the player's place: before a replay keeps them.</summary>
    public static int PlayerButtons(int inputs)
    {
        var e = Game.Events.Input.Player;
        if (!Started || !e.HasHandlers)
            return inputs;
        var args = new PlayerInputArgs((Buttons)(inputs & kButtons));
        e.Raise(args);
        return inputs & ~kButtons | (int)args.Held & kButtons;
    }

    /// <summary>The mods' frame count (Game.Events' FrameArgs), kept in the states held in memory.</summary>
    internal static long Frame => s_frame;
    internal static int PreviousButtons => (int)s_prevButtons;
    internal static void SetFrame(long frame, int previous) => (s_frame, s_prevButtons) = (frame, (Buttons)previous);

    /// <summary>A state was loaded and the mods are not told yet (Game.Events.Game.StateLoaded comes after the next frame).</summary>
    internal static bool StateLoadedWaits => s_stateLoaded;

    /// <summary>What the hooks saw at the end of the last frame (the place, Link's counters...), kept in the states held in memory.</summary>
    internal static (int[] Seen, string World) SaveSeen() =>
        (System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(
            new[] { s_module, s_area, s_room, s_health, s_rupees, s_magic, s_loaded ? 1 : 0, s_namedFile, s_indoors ? 1 : 0, s_messageOpen ? 1 : 0, s_openMessage },
            SaveLifecycle())),
         s_world?.FullId);

    // A state held in memory put back: what was seen then, so nothing of it is news (no AreaEntered...); the sprites as
    // they are in it; the mods told at once (Game.Events.Game.StateLoaded), before the next frame runs.
    internal static void RestoreSeen(int[] seen, string world)
    {
        if (seen is not { Length: >= 10 })
            return;
        (s_module, s_area, s_room, s_health, s_rupees, s_magic) = (seen[0], seen[1], seen[2], seen[3], seen[4], seen[5]);
        (s_loaded, s_namedFile, s_indoors, s_messageOpen) = (seen[6] != 0, seen[7], seen[8] != 0, seen[9] != 0);
        s_openMessage = seen.Length > 10 ? seen[10] : -1;
        RestoreLifecycle(seen, 11);
        s_world = world != null && ModWorldRegistry.Instance.Current?.FullId == world ? ModWorldRegistry.Instance.Current : null;
        s_exactRestore = true;
    }

    private static bool s_exactRestore;

    // the sprite that last touched Link, and when
    private static (int slot, long frame, int maker, int makerType) s_linkHitBy = (-1, -10, -1, -1);

    // A state was loaded or put back: at once, before the next frame runs, the mods' sprites and data of that moment
    // (withMods: the state had them), or those of its game file as last saved.
    // (the game takes it from a byte: more than he has would wrap round and give him hearts)
    private static int NoMoreThanHis(int amount) => System.Math.Clamp(amount, 0, ZeldaGame.ExtStats.On ? 0xa0 : System.Math.Clamp((int)link_health_current, 1, 0xa0));

    private static void StateReplaced(bool withMods)
    {
        ItemEffectRunner.Clear();
        if (!withMods)
        {
            ModSpriteRunner.Instance.Clear();
            TraitRunner.PutBack(null);
            StatusRunner.PutBackLink(null);
            WaveRunner.PutBack(null);
            RoomPlayRunner.PutBack(null);
            ScoreRunner.PutBack(null);
            HealthRunner.PutBack(null);
            HealthWatch.PutBack(null);
            ShopRunner.PutBack(null);
            PerkRunner.PutBack(null);
            WeaponRunner.PutBack(null);
            ToolRunner.Clear();
            SpotRunner.PutBack(null);
            PuzzleRunner.PutBack(null);
            LootRunner.PutBack(null);
            LinkMoves.PutBack(null);
            int file = srm_var1 >> 1;   // the state's game file: its data as last saved
            if (file >= 1 && file <= 3)
                foreach (var d in ModLoader.FileStores)
                    d.Open(file, false);
            FloorRunner.RemakeFromFileData();
            RoomRegistry.Instance.FlagsFromFileData();
            ModWorldRegistry.Instance.Load();
            LinkLimits.Instance.FileStarted();
            LinkBonusHealth.Instance.FileStarted();
            LinkWornGear.Instance.FileStarted();
            GameRandom.Instance.FileStarted();
            BottleHolds.Instance.FromFileData();
            PerkRunner.FromFileData();
            WeaponRunner.FromFileData();
            SpotRunner.FromFileData();
            QuestRunner.FromFileData();
            FloorRunner.FromFileData();
            CompanionRunner.FromFileData();
            LootRunner.FromFileData();
            RoomStore.EntranceHi = 0;
            RoomPictures.Clear();
            ModStates.PutBackWaiting(null);
        }
        TextRegistry.Instance.Clear();
        // a cutscene ends with the moment it was in, and the zoom it (or a way the camera went) had set; a mod's own zoom stays
        if (GameCutscenes.Instance.IsRunning || ExtCamera.Active)
            ExtZoom.Reset();
        GameCutscenes.Instance.Reset();
        ExtCamera.BackToLinkOffScreen();
        LetGo();
        LinkGraphics.Instance.OnStateLoaded();
        SpritePalettes.Instance.StateLoaded();
        s_stateLoaded = true;
        s_stateHadMods = withMods;
    }

    /// <summary>The mods as in a new game file, whatever was played: nothing kept, the same chances every time (<see cref="GameStarts"/>). They are told at the next frame (Game.Events.Game.StateLoaded).</summary>
    internal static void StartAfresh()
    {
        foreach (var d in ModLoader.FileStores)
            d.Import(0, new());
        Engine.Play.ExploredPlaces.All = null;
        RoomRegistry.Instance.FlagsFromFileData();
        GameMap.Instance.FromState();
        ModWorldRegistry.Instance.NewFile();
        LinkLimits.Instance.FileStarted();
        LinkBonusHealth.Instance.FileStarted();
        LinkWornGear.Instance.FileStarted();
        BottleHolds.Instance.FromFileData();
        PerkRunner.FromFileData();
        WeaponRunner.FromFileData();
        SpotRunner.FromFileData();
        QuestRunner.FromFileData();
        FloorRunner.FromFileData();
        CompanionRunner.FromFileData();
        LootRunner.FromFileData();
        GameRandom.Instance.Seed = 1;
        SetFrame(0, 0);
    }

    // what a mod holds of the game for a moment (the sprites waiting, Link's pose): never into another game file or state
    private static void LetGo()
    {
        ItemEffectRunner.Clear();
        ModHost.Enemies.AllHeld = false;
        ModHost.World.WhirlpoolRow = -1;   // (a passage cut short by a save state)
        ModHost.Player.LinkPose = -1;
        RegionScroll.ResetWalk();       // (a border of a project's world being crossed)
        System.Array.Clear(ModHost.Enemies.Unguarded);
        System.Array.Clear(ModHost.Enemies.PulledFromAfar);
        System.Array.Clear(ModHost.Enemies.Untouchable);
    }

    /// <summary>
    /// A state was loaded and Link's place is entered again: its sprites came back with the state, the mods' too, so what puts some
    /// as he comes in puts none. Until AreaEntered or RoomReady was told. (A state without the mods' part brought none of theirs.)
    /// </summary>
    internal static bool SpritesAreBack { get; set; }

    /// <summary>Called once the mods are loaded.</summary>
    public static void Start()
    {
        Started = true;
        Triforge.Engine.Play.Worlds.Draws = GraphicsRegistry.Instance.PlaceBegins;
        Triforge.Engine.Play.Worlds.Drew = GraphicsRegistry.Instance.PlaceEnded;
        Triforge.Engine.Play.Worlds.AllDrew = GraphicsRegistry.Instance.PlacesEnded;
        Triforge.Engine.Play.SessionFingerprint.ModsProvider = () => System.Linq.Enumerable.Select(ModLoader.Contexts, c =>
            new Triforge.Engine.Play.ModPrint(c.Mod.Id, c.Mod.Name, c.Mod.Version?.ToString() ?? "",
                Triforge.Engine.Play.SessionFingerprint.HashFile(c.CodeFile)));   // a game played together: the mods it has
        ModHost.Menus.InventoryMenuOpened = Inventory.Instance.OnMenuOpen;
        ModHost.Menus.InventoryMenuInput = Inventory.Instance.MenuInput;
        ModHost.Menus.InventoryPageCount = () => Inventory.Instance.Pages.Count;
        ModHost.Menus.TitleWaits = TitleWaits;
        ModHost.World.GameSpriteHidden = OverworldMap.Instance.IsGameSpriteHidden;
        ModHost.World.ExtraAreaSprites = OverworldMap.Instance.ExtraSprites;
        ModHost.Events.ItemReceived = item =>
        {
            if (!(ModItemRegistry.HoldingUp && item == 0x42)) HeldItem.ModPicture = false;   // a game's item: no mod's picture held (a mod's item held up keeps its own)
            ModItemRegistry.HoldingUp = false;
            s_items.Add((item, s_givingSource ?? ItemSource.Here(ItemSourceKind.Other, -1, -1)));
            s_givingSource = null;
        };
        ModHost.Events.SpriteKilled = SpriteKilled;
        ModHost.Events.TerrainBroken = (kind, x, y) =>
        {
            if (EventHub.Instance.World.TerrainBroken.HasHandlers)
                EventHub.Instance.World.TerrainBroken.Raise(new TerrainArgs((Terrain)kind, x, y));
        };
        ModHost.Events.GroundDug = (x, y) =>
        {
            BlowRunner.Dug(x, y);
            if (EventHub.Instance.World.GroundDug.HasHandlers)
                EventHub.Instance.World.GroundDug.Raise(new DigArgs(x, y));
        };
        ModHost.Events.PegPounded = (x, y) =>
        {
            if (EventHub.Instance.World.PegPounded.HasHandlers)
                EventHub.Instance.World.PegPounded.Raise(new PegArgs(x, y));
        };
        ModHost.Events.Lifting = (x, y, kind, gloves, can) =>
        {
            if (!EventHub.Instance.Player.Lifting.HasHandlers)
                return can;
            var args = new LiftingArgs(x, y, kind, gloves, can);
            EventHub.Instance.Player.Lifting.Raise(args);
            return args.CanLift;
        };
        ModHost.Events.TorchChanged = (x, y, lit) =>
        {
            if (EventHub.Instance.World.TorchChanged.HasHandlers)
                EventHub.Instance.World.TorchChanged.Raise(new TorchArgs(x, y, lit));
        };
        ModHost.Events.Bonk = () => EventHub.Instance.Player.Bonked.Raise(new FrameArgs(s_frame));
        ModHost.Player.LinkDamage = dmg =>
        {
            if (!EventHub.Instance.Player.Damaging.HasHandlers && !TraitRunner.Any && !PerkRunner.Any)
                return (byte)HealthWatch.Hurting(dmg);
            var (by, frame, maker, makerType) = s_linkHitBy;
            var attacker = frame >= s_frame - 1 ? ActorTable.At(by) : null;
            var a = new DamageArgs { Amount = dmg, Attacker = attacker, Shooter = attacker == null && frame >= s_frame - 1 && maker >= 0 && sprite_type[maker] == makerType ? ActorTable.At(maker) : null };
            s_linkHitBy = (-1, -10, -1, -1);
            TraitRunner.HurtingLink(a);
            StatusRunner.Damaging(Game.Link, a);
            PerkRunner.Hurting(a);
            EventHub.Instance.Player.Damaging.Raise(a);
            PerkRunner.Hurt(a);
            if (!a.Cancel)
                TraitRunner.Inflict(a.Attacker ?? a.Shooter, Game.Link);
            return a.Cancel ? (byte)0 : (byte)HealthWatch.Hurting(NoMoreThanHis(a.Amount));
        };
        ModHost.Enemies.SpriteDamage = (k, dmg) =>
        {
            if (!EventHub.Instance.Sprites.Damaging.HasHandlers && TraitRunner.At(k) == null && !PerkRunner.Any && !WeaponRunner.Any || dmg == 0)
                return dmg;
            var hit = s_hitClass.Remove(k, out var h) ? h : (cls: -1, hammer: false, thrown: false, sword: null);
            var a = new DamageArgs { Sprite = ActorTable.At(k), Amount = dmg, DamageClass = hit.cls, ByHammer = hit.hammer && !hit.thrown, ByThrown = hit.thrown, Sword = hit.sword };
            a.Status = hit.cls < 0 ? StatusRunner.HurtingNow(k) : null;
            TraitRunner.Damaging(a.Sprite, a);
            StatusRunner.Damaging(a.Sprite, a);
            WeaponRunner.Striking(a);
            PerkRunner.Striking(a);
            EventHub.Instance.Sprites.Damaging.Raise(a);
            PerkRunner.Struck(a);
            return a.Cancel ? (byte)0 : (byte)System.Math.Clamp(a.Amount, 0, 250);
        };
        ModHost.Enemies.SpriteHit = (k, cls, hammer, thrown) =>
        {
            s_hitClass[k] = (cls, hammer, thrown, cls is < 1 or > 5 || hammer || thrown ? null : !ZeldaGame.Sprite.ByHand ? SwordBlow.Beam :
                link_is_running != 0 ? SwordBlow.Dash : button_b_frames >= 0x80 ? SwordBlow.Spin : button_b_frames >= 9 ? SwordBlow.Held : SwordBlow.Cut);
            ScoreRunner.Hit(k, cls, hammer, thrown);
            FightDrawing.Attacked(k);
        };
        ModHost.Events.StateSaved = ModStates.Save;
        ModHost.Story.StoryEvent = GameStory.Instance.OnEvent;   // story events reach Game.Events.Story; the game writes unless taken over
        ModHost.Enemies.RespawnModSprite = (id, x, y) =>
            ModSpriteRunner.Instance.Types.TryGetValue(id, out var t) && ModSpriteRunner.Instance.Spawn(t, x, y, false) is { } s ? s.Slot : -1;
        ModHost.Events.StateLoaded = path => StateReplaced(ModStates.Load(path));
        ModHost.Events.StateCapture = ModStates.Capture;
        ModHost.Events.StateRestored = part =>
        {
            s_exactRestore = false;
            StateReplaced(ModStates.Restore(part));
            if (s_exactRestore)
            {
                s_stateLoaded = false;
                ResyncSprites();
                EventHub.Instance.Game.StateLoaded.Raise(new FrameArgs(s_frame));
            }
        };
        ModHost.Events.FileChoosing = SaveMods.Choosing;
        ModHost.Events.FileWriting = before => { LinkBonusHealth.Instance.Writing(before); LinkWornGear.Instance.Writing(before); BottleHolds.Instance.Writing(before); };
        ModHost.Events.FileSaved = file =>
        {
            EventHub.Instance.Game.Saving.Raise(new FrameArgs(s_frame));   // the mods put their latest state in, before it is written
            foreach (var c in ModLoader.Contexts)   // every mod, without its having to subscribe
            {
                try { c.Mod.OnSaving(c.FileData); }
                catch (System.Exception ex) { ModLog.Error(c.Mod, "OnSaving", ex); }
                if (!c.Mod.SavesItsFile && !c.FileData.IsEmpty && s_noSaveWarned.Add(c.Mod.Id))
                    c.Logger.Warning("keeps data in the game file (FileData) but does not override OnSaving: what it changed since its last Set may be lost when the game saves");
            }
            RoomRegistry.Instance.FlagsToFileData();
            LinkLimits.Instance.ToFileData();
            GameMap.Instance.ToFileData();
            GameRandom.Instance.ToFileData();
            BottleHolds.Instance.ToFileData();
            PerkRunner.ToFileData();
            WeaponRunner.ToFileData();
            SpotRunner.ToFileData();
            QuestRunner.ToFileData();
            CompanionRunner.ToFileData();
            FloorRunner.ToFileData();
            LootRunner.ToFileData();
            SaveMods.Record();   // which mods (and versions) this file was saved with
            foreach (var d in ModLoader.FileStores)
                d.Save(file);
        };
        ModHost.Events.FileCopied = (from, to) =>
        {
            foreach (var d in ModLoader.FileStores)
                d.CopyFile(from, to);
            EventHub.Instance.FileSelect.FileCopied.Raise(new FileCopiedArgs(from, to));
        };
        ModHost.Story.TextOpening = TextRegistry.Instance.Opening;
        ModHost.Doors.OverworldFromDungeon = () =>
        {
            if (EventHub.Instance.World.CameOutdoors.HasHandlers)
                EventHub.Instance.World.CameOutdoors.Raise(new AreaArgs(WorldRegistry.Instance.Areas[(AreaId)overworld_screen_index], ModWorldRegistry.Instance.Current));
        };
        ModHost.Doors.RoomDrawn = room =>
        {
            if (EventHub.Instance.World.RoomDrawn.HasHandlers)
                EventHub.Instance.World.RoomDrawn.Raise(new RoomArgs(WorldRegistry.Instance.Rooms[RoomStore.PlayedAs(room)]));
        };
        ModHost.Doors.DoorTaken = door =>
        {
            if (EventHub.Instance.World.DoorTaken.HasHandlers)
                EventHub.Instance.World.DoorTaken.Raise(new DoorArgs(door));
        };
        ModHost.Doors.StartingPointLoading = point =>
        {
            if (EventHub.Instance.World.StartingPointLoading.HasHandlers)
                EventHub.Instance.World.StartingPointLoading.Raise(new StartingPointArgs(point));
        };
        ModHost.Events.FileErased = file =>
        {
            foreach (var d in ModLoader.FileStores)
                d.EraseFile(file);
            EventHub.Instance.FileSelect.FileErased.Raise(new FileArgs(file));
        };
        ModHost.Events.FileMade = file => EventHub.Instance.FileSelect.FileCreated.Raise(new FileArgs(file));
        ModHost.Events.FileSelectLink = LinkGraphics.Instance.DrawFileSelect;
        ModHost.Player.LinkFall = game =>
        {
            if (!EventHub.Instance.Player.FallHurting.HasHandlers)
                return (byte)HealthWatch.Hurting(game);
            var a = new FallArgs { Amount = game };
            EventHub.Instance.Player.FallHurting.Raise(a);
            return (byte)HealthWatch.Hurting(NoMoreThanHis(a.Amount));
        };
        ModHost.Player.FairyComes = bottle =>
        {
            if (!EventHub.Instance.Player.Reviving.HasHandlers)
                return true;
            var a = new RevivingArgs(bottle + 1);
            EventHub.Instance.Player.Reviving.Raise(a);
            return !a.Cancel;
        };
        ModHost.Player.Stands = (player, comes, hearts) =>
        {
            if (!EventHub.Instance.Player.GettingUp.HasHandlers)
                return hearts;
            var a = new GettingUpArgs(GamePlayers.Instance.LinkOf(player), comes, hearts);
            EventHub.Instance.Player.GettingUp.Raise(a);
            return a.StaysOut ? 0 : System.Math.Max(a.Health, 1);
        };
        ModHost.Player.Falls = (int player, int room, ref int hearts) =>
        {
            if (!EventHub.Instance.Player.FallingBelow.HasHandlers)
                return 0;
            var a = new FallingBelowArgs(GamePlayers.Instance.LinkOf(player), WorldRegistry.Instance.Rooms[room], hearts);
            EventHub.Instance.Player.FallingBelow.Raise(a);
            hearts = System.Math.Max(a.Health, 1);
            return a.StaysHere ? System.Math.Max(a.Frames, 1) : 0;
        };
        ModHost.Player.ShieldStopped = k =>
        {
            if (EventHub.Instance.Player.ShieldStopped.HasHandlers && ActorTable.Previous(k) is { } stopped)   // (the game has emptied its slot already)
                EventHub.Instance.Player.ShieldStopped.Raise(new SpriteArgs(stopped));
        };
        ModHost.Items.HeldBottleUsed = BottleHolds.Instance.Use;
        ModHost.Items.HeldBottle = BottleHolds.Instance.NameOf;
        ModHost.Player.LinkRecoil = k =>
        {
            s_linkHitBy = (k, s_frame, SpriteMakers.LastSlotOf(k), SpriteMakers.LastTypeOf(k));   // (the damage comes with Link's own turn, this frame or the next)
            if (!EventHub.Instance.Player.PushedBack.HasHandlers)
                return;
            var a = new PushBackArgs
            {
                Sprite = ActorTable.At(k), VelocityX = (sbyte)link_actual_vel_x, VelocityY = (sbyte)link_actual_vel_y,
                VelocityZ = link_actual_vel_z,
            };
            EventHub.Instance.Player.PushedBack.Raise(a);
            link_actual_vel_x = (byte)(sbyte)System.Math.Clamp(a.VelocityX, -128, 127);
            link_actual_vel_y = (byte)(sbyte)System.Math.Clamp(a.VelocityY, -128, 127);
            g_ram[0xc7] = link_actual_vel_z = (byte)System.Math.Clamp(a.VelocityZ, 0, 255);
        };
        ModHost.Items.ShieldBlocking = shield =>
        {
            if (!EventHub.Instance.Player.ShieldChecking.HasHandlers)
                return shield;
            var a = new ShieldArgs { Shield = shield, Blocks = shield };
            EventHub.Instance.Player.ShieldChecking.Raise(a);
            return System.Math.Clamp(a.Blocks, 0, 3);
        };
        ModHost.Doors.EntranceEntering = (entrance, door, entering) =>
        {
            var redirect = EntranceRegistry.Instance.RedirectOf(door);
            if (!EventHub.Instance.World.EntranceEntering.HasHandlers && redirect == null)
                return -1;
            var a = new EntranceArgs
            {
                Entrance = EntranceRegistry.Instance[(EntranceId)entrance], Room = WorldRegistry.Instance.Rooms[EntranceRegistry.Instance.RoomOf((EntranceId)entrance)],
                Area = WorldRegistry.Instance.Areas[(AreaId)overworld_screen_index], Door = door,
                GameEntrance = EntranceRegistry.Instance[(EntranceId)EntranceRegistry.Instance.GameEntranceOf(door, entrance)],
            };
            EventHub.Instance.World.EntranceEntering.Raise(a);
            if (DoorChoices.Shared(a, redirect, entering))
                return -1;   // several mods use the door: in through it, where to asked once the iris is closed
            if (a.WarpWorld != null || a.WarpExit >= 0)
            {
                if (a.WarpFacing is Facing f) ModWorldRegistry.Instance.Warp(a.WarpWorld, a.WarpExit, f);
                else ModWorldRegistry.Instance.Warp(a.WarpWorld, a.WarpExit);
                return -2;
            }
            return a.Message?.Number ?? -1;
        };
        ModHost.Menus.MapOpening = () =>
        {
            if (!EventHub.Instance.World.MapOpening.HasHandlers)
                return true;
            var w = ModWorldRegistry.Instance.Current;
            var a = new MapOpeningArgs { World = w, ShowsGameMap = w == null || w.GameMapAt != null };
            EventHub.Instance.World.MapOpening.Raise(a);
            return !a.Cancel;
        };
        ModHost.World.OverworldSpriteLoading = (type, x, y) =>
        {
            if (!EventHub.Instance.Sprites.Loading.HasHandlers)
                return true;
            var a = new SpriteLoadingArgs { Type = (SpriteId)type, X = x, Y = y, Area = WorldRegistry.Instance.Areas[(AreaId)overworld_area_index] };
            EventHub.Instance.Sprites.Loading.Raise(a);
            return !a.Cancel;
        };
        ModHost.World.SignRead = (area, message) =>
        {
            if (!EventHub.Instance.World.SignReading.HasHandlers || TextRegistry.Instance.Find(message) is not { } text)
                return message;
            bool large = overworld_area_is_big != 0;
            var a = new SignArgs(WorldRegistry.Instance.Areas[(AreaId)area], large && ((link_y_coord >> 9 ^ area >> 3) & 1) != 0, large && ((link_x_coord >> 9 ^ area) & 1) != 0) { Message = text };
            EventHub.Instance.World.SignReading.Raise(a);
            return (ushort)a.Message.Number;
        };
        ModHost.World.WhirlpoolTouched = k =>
        {
            if (!EventHub.Instance.World.WhirlpoolEntering.HasHandlers)
                return false;
            var a = new WhirlpoolArgs(ActorTable.At(k) as Triforge.Api.Sprite, WorldRegistry.Instance.Areas[(AreaId)overworld_screen_index]);
            EventHub.Instance.World.WhirlpoolEntering.Raise(a);
            return a.Cancel;
        };
        ModHost.Items.PotOpening = (room, place) =>
        {
            if (!EventHub.Instance.World.PotOpening.HasHandlers)
                return -1;
            var a = new PotOpeningArgs { Pot = RoomPot.Of(room, place) };
            EventHub.Instance.World.PotOpening.Raise(a);
            return a.IsFind ? PotFinds.Find : a.Sprite is { } sprite ? PotFinds.OfSprite + System.Math.Clamp((int)sprite, 0, 0xff)
                : a.Secret is { } secret ? System.Math.Clamp((int)secret, 0, 22) : -1;
        };
        ModHost.ItemFlow.PickingUp = k =>
        {
            if (!EventHub.Instance.Sprites.PickingUp.HasHandlers)
                return -1;
            var here = ItemSource.Here(ItemSourceKind.Sprite, -1, k);
            var a = new PickingUpArgs { Sprite = here.Sprite, Type = here.SpriteType.Value, Room = here.Room, Area = here.Area, Pot = here.Pot };
            EventHub.Instance.Sprites.PickingUp.Raise(a);
            return a.GiveItem is { } give ? System.Math.Clamp((int)give, 0, 0x4b) : -1;
        };
        ModHost.ItemFlow.ItemGiving = item =>
        {
            int chest = ItemOrigin.ChestIndex, k = ItemOrigin.RunningSprite;
            ItemOrigin.ChestIndex = -1;
            var kind = chest == -2 ? ItemSourceKind.GameChest : chest >= 0 ? ItemSourceKind.Chest
                     : k >= 0 ? ItemSourceKind.Sprite : ItemSourceKind.Other;
            var source = ItemSource.Here(kind, chest >= 0 ? chest : -1, k);
            s_givingSource = source;
            if (!EventHub.Instance.Player.ItemGiving.HasHandlers)
            {
                ChestGiven(source, item);
                if (ModItemRegistry.RewardFor(source, item) is { } reward) return ModItemRegistry.HoldUp(reward);
                if (LootRunner.FromChest(source, item) is { } loot) return loot;
                if (ModHost.ItemFlow.ItemPictures?.GetValueOrDefault(item) is { } own) PlayerCharacter.Instance.HoldPhoto(own);   // the game data's picture of it
                return item;
            }
            var a = new ItemGivingArgs { Item = (ReceiptId)item, Original = (ReceiptId)item, Source = source, ModItem = ModItemRegistry.RewardFor(source, item) };
            EventHub.Instance.Player.ItemGiving.Raise(a);
            s_givingSource = a.Source;
            ChestGiven(a.Source, (byte)System.Math.Clamp((int)a.Item, 0, 0x4b));
            if (a.ModItem != null) return ModItemRegistry.HoldUp(a.ModItem);
            // (only what is still the game's own: not what a mod put there)
            if (a.Item == a.Original && !a.GivesNothing && a.Picture == null && a.PicturePhoto == null && LootRunner.FromChest(a.Source, item) is { } found) return found;
            if (a.GivesNothing && a.Picture != null) return ModItemRegistry.HoldUp(a.Picture, a.PictureFrame);
            if (a.PicturePhoto != null) PlayerCharacter.Instance.HoldPhoto(a.PicturePhoto);                         // 3.7: held up in the item's place
            else if (a.Picture != null) PlayerCharacter.Instance.HoldPicture(a.Picture, a.PictureFrame, a.PictureHd);
            else if (ModHost.ItemFlow.ItemPictures?.GetValueOrDefault(System.Math.Clamp((int)a.Item, 0, 0x4b)) is { } own) PlayerCharacter.Instance.HoldPhoto(own);
            return (byte)System.Math.Clamp((int)a.Item, 0, 0x4b);
        };
    }

    /// <summary>The player's buttons this frame and the previous one, before any mod changed them.</summary>
    internal static Buttons HeldButtons, RawPrevious;

    /// <summary>Before a game frame: input event (may change the buttons), then Game.Events.Frame.Starting.</summary>
    public static int BeforeFrame(int inputs)
    {
        GraphicsRegistry.Instance.BeginFrame();
        LinkMoves.BeforeFrame();
        RawPrevious = HeldButtons;
        HeldButtons = (Buttons)(inputs & kButtons);
        inputs=RegionScroll.Step(inputs);
        FieldTerrain.TrackRoutes();
        ModControls.BeforeFrame();
        GameMouse.Instance.BeforeFrame();
        PlayerControllers.BeforeFrame();
        if (EventHub.Instance.Input.Read.HasHandlers)
        {
            s_input.Frame = s_frame;
            s_input.Previous = s_prevButtons;
            s_input.Held = (Buttons)(inputs & kButtons);
            s_input.XIsTheMap = (inputs & FourthItem.XIsTheMap) != 0;
            s_input.Player = GamePlayers.Instance.LinkOf(0);
            EventHub.Instance.Input.Read.Raise(s_input);
            inputs = (inputs & ~kButtons) | ((int)s_input.Held & kButtons);
        }
        inputs = ItemUsing(inputs, 0, s_prevButtons);
        OthersBeforeFrame();
        inputs = GameCutscenes.Instance.Inputs(inputs);
        inputs = WithoutModsButtons(inputs, 0);
        for (int i = 1; i < ZeldaGame.Partners.Count; i++)
            ZeldaGame.Partners.Hold(i, WithoutModsButtons(GameCutscenes.Instance.HoldsOthers ? ZeldaGame.Partners.Held(i) & ~kButtons : ZeldaGame.Partners.Held(i), i));
        s_prevButtons = (Buttons)(inputs & kButtons);
        LightRegistry.Instance.NewFrame();
        EventHub.Instance.Frame.Starting.Raise(new FrameArgs(s_frame));
        inputs = PlayerControllers.WithoutJoining(inputs);
        TakenButtons = s_prevButtons = (Buttons)(inputs & kButtons);
        HealthWatch.Look(byMod: true);   // (what the mods did since the last frame: their screens, their menus, its buttons)
        LinkBonusHealth.Instance.Apply();
        LinkWornGear.Instance.BeforeFrame();
        LinkLimits.Instance.BeforeFrame();
        (ZeldaGame.Sprite.AskedForA, ZeldaGame.Sprite.WareTouched, GamePeople.Asked) = (-1, -1, null);   // (told again by the sprites of this frame)
        return inputs;
    }

    // A Link's buttons for the coming frame, without those the perks' cards, the mods' weapons and the companions took.
    private static int WithoutModsButtons(int inputs, int link)
    {
        int player = ZeldaGame.Partners.On ? Engine.Play.Worlds.PlayerOf(link) : Engine.Play.Worlds.PlayerHere;
        inputs = PerkRunner.Inputs(inputs, player, first: link == 0);
        if (!ZeldaGame.Partners.IsSpectator(link))
            inputs = WeaponRunner.Inputs(inputs, link);
        return CompanionRunner.Inputs(inputs, player);
    }

    /// <summary>The first player's buttons as the game takes them this frame.</summary>
    internal static Buttons TakenButtons;

    private static readonly InputArgs s_other = new();
    private static readonly Buttons[] s_otherPrevious = new Buttons[ZeldaGame.Partners.Most];

    // Several players in the game: the others' buttons, with the same events as the first one's.
    private static void OthersBeforeFrame()
    {
        for (int i = 1; i < ZeldaGame.Partners.Most; i++)
        {
            if (i >= ZeldaGame.Partners.Count)
            {
                s_otherPrevious[i] = 0;
                continue;
            }
            int held = ZeldaGame.Partners.Held(i);
            if (EventHub.Instance.Input.ReadOther.HasHandlers)
            {
                (s_other.Frame, s_other.Player, s_other.Previous, s_other.Held) = (s_frame, GamePlayers.Instance.LinkOf(i), s_otherPrevious[i], (Buttons)(held & kButtons));
                s_other.XIsTheMap = (held & FourthItem.XIsTheMap) != 0;
                EventHub.Instance.Input.ReadOther.Raise(s_other);
                held = held & ~kButtons | (int)s_other.Held & kButtons;
            }
            held = ItemUsing(held, i, s_otherPrevious[i]);
            s_otherPrevious[i] = (Buttons)(held & kButtons);
            ZeldaGame.Partners.Hold(i, held);
        }
    }

    /// <summary>After a game frame: the events of what changed, then Game.Events.Frame.Ended, then the mods' pictures are sorted.</summary>
    public static void AfterFrame()
    {
        var f = new FrameArgs(s_frame);
        TitleScreen.Instance.AfterFrame();
        LinkLimits.Instance.AfterFrame();
        PlayerCharacter.Instance.DrawHeldPicture();
        if (!s_started)
        {
            Snapshot();
            s_started = true;
        }

        // Game
        int module = main_module_index;
        if (s_stateLoaded)
        {
            // The game jumped to another moment: what changed is not news (no Damaged, Spawned...), but the place
            // is (AreaEntered / RoomEntered).
            s_stateLoaded = false;
            Snapshot();
            ResyncSprites();
            s_area = s_room = -1;
            SpritesAreBack = s_stateHadMods && (SpritesAreBack || RoomRegistry.Instance.SpritesPending < 0);   // (saved between two rooms: the next one's were not there yet)
            EventHub.Instance.Game.StateLoaded.Raise(f);
        }
        TitleAfterFrame(module, f);
        if (module == 0x00)   // (whichever way the game came back to it)
        {
            (GamePlayers.Instance.ShareOnePicture, GamePlayers.Instance.SpectatorControls) = (false, true);
            Engine.Play.ComputerPlayers.Clear();
            ZeldaGame.Partners.ForgetGuests();
        }
        if (module != s_module)
        {
            ModuleLifecycle(s_module, module, f);
            if (module is 0x12 or 0x00 || module == 0x05 && s_module <= 0x04)
                StatusRunner.PutBackLink(null);   // his last heart, the title, another game file: nothing stays on him
            if (module == 0x05 && s_module == 0x12 && GameCutscenes.Instance.IsRunning)
            {
                ExtZoom.Reset();                  // he goes on from where he starts again: not in the scene he died in
                GameCutscenes.Instance.Reset();
            }
            EventHub.Instance.Game.ModuleChanged.Raise(new ModuleChangedArgs((GameModule)s_module, (GameModule)module));
            GameStory.Instance.ModuleChanged(module);
            if (s_module == 0x04)
                s_namedFile = srm_var1 >> 1;   // naming done: the file select shows the new file, played next
            if (module == 0x05 && s_module <= 0x04)
            {
                // A game file is loaded from the file select (one just named is a new one, its first play); the
                // module also runs after a game over and the mirror out of a dungeon, with the file's data in hand.
                int file = srm_var1 >> 1;
                bool named = s_module == 0x04 || file == s_namedFile;
                bool newFile = named || Engine.Settings.SettingsStore.FileOptions(file).NotPlayed;   // (the engine takes that mark off just after)
                s_namedFile = 0;
                foreach (var d in ModLoader.FileStores)
                    d.Open(file, newFile);
                FloorRunner.RemakeFromFileData();
                RoomRegistry.Instance.FlagsFromFileData();
                Engine.Play.ExploredPlaces.Open(file, named);   // (before the engine does: FileStarted's mods may ask for them)
                ModWorldRegistry.Instance.NewFile();   // a game file starts in the game's own overworld (house, sanctuary...)
                LinkLimits.Instance.FileStarted();
                LinkBonusHealth.Instance.FileStarted();
                LinkWornGear.Instance.FileStarted();
                GameRandom.Instance.FileStarted();
                BottleHolds.Instance.FromFileData();
                PerkRunner.FromFileData();
                WeaponRunner.FromFileData();
                SpotRunner.FromFileData();
                QuestRunner.FromFileData();
                FloorRunner.FromFileData();
                CompanionRunner.FromFileData();
                LootRunner.FromFileData();
                SpritesAreBack = false;
                EventHub.Instance.Game.FileStarted.Raise(f);
            }
            else if (module == 0x00 && s_module != 0x00)
            {
                ModSpriteRunner.Instance.Clear();
                LinkLimits.Instance.Stop();
                GameCutscenes.Instance.Reset();
                ExtZoom.Reset();
                LetGo();
                GamePlayers.Instance.StayTogether = false;
                EventHub.Instance.Game.Reset.Raise(f);
            }
            else if (module == 0x12)
                EventHub.Instance.Player.Died.Raise(f);
        }
        EventHub.Instance.TimeAndWeather();   // a new hour, day, season, weather (Game.Time / Game.Weather)

        // A door, a warp or a load (rooms from an entrance, the overworld from an exit): a mod's camera (Game.Camera.PanTo)
        // ends there, its point left in the place Link leaves (in the new place it drifted over the view from there).
        if (module == 0x06 || module == 0x08)
            ZeldaGame.ExtCamera.Stop();
        // A load (an entrance, back from dying: continue, a file) draws its room or area anew: entered again, even the
        // same one (its mods' graphics and sprites put back). An entrance taken by a mod between two frames (the next floor
        // of a tower: the same rooms, made again) is loaded within one: module 06 is never seen here.
        if (module == 0x05 || module == 0x06 || module == 0x08 || ZeldaGame.RoomFrame.Loads != s_loads)
        {
            s_loads = ZeldaGame.RoomFrame.Loads;
            s_room = -1;
            s_area = -1;
            s_loaded = true;
        }

        // World: an area or room counts once the game shows it (overworld / dungeon module).
        bool playing = module == 0x07 || module == 0x09 || module == 0x0b || module == 0x0e;
        int walkedInto = ZeldaGame.OpenWorld.WalkedInto;
        ZeldaGame.OpenWorld.WalkedInto = -1;
        if (playing)
        {
            bool indoors = player_is_indoors != 0;
            if (!indoors && (module == 0x09 || module == 0x0b) && (s_indoors || overworld_area_index != s_area || ModWorldRegistry.Instance.Current != s_world))
            {
                bool walked = s_area >= 0 && !s_indoors && walkedInto == overworld_area_index;
                s_area = overworld_area_index;
                s_world = ModWorldRegistry.Instance.Current;
                s_room = -1;
                ModLog.Write("game", $"area {s_area:x2}{(s_world != null ? " (world " + s_world.FullId + ")" : "")}, Link at {link_x_coord:x4},{link_y_coord:x4}");
                ModWorldRegistry.Instance.AreaEntered(s_area);
                TileRegistry.Instance.AreaEntered();
                if (s_world == null)
                    GameMap.Instance.Explore((AreaId)s_area);   // (the engine counts it too, after this frame: AreaEntered's mods find it counted)
                EventHub.Instance.World.AreaEntered.Raise(new AreaArgs(WorldRegistry.Instance.Areas[(AreaId)s_area], s_world) { WalkedOn = walked });
                SpritesAreBack = false;
            }
            else if (indoors && module == 0x07 && s_indoors && dungeon_room_index != s_room && DungBigRoom.SameBigRoom(s_room, dungeon_room_index))
            {
                // Another part of the same big room: still the room Link entered (no RoomEntered), but its dungeon
                // map marks the part.
                s_room = dungeon_room_index;
                DungeonRegistry.Instance.RoomEntered(s_room);
                EventHub.Instance.World.RoomChanged.Raise(new RoomArgs(WorldRegistry.Instance.Rooms[RoomStore.PlayedAs(s_room)]));
            }
            else if (indoors && module == 0x07 && (!s_indoors || dungeon_room_index != s_room))
            {
                s_room = dungeon_room_index;
                s_area = -1;
                ModLog.Write("game", $"room {s_room:x}, Link at {link_x_coord:x4},{link_y_coord:x4}");
                RoomRegistry.Instance.RoomEntered(s_room);
                if (ModHost.Enemies.SpritePalettesFrom != null || s_loaded)
                    SpritePalettes.Instance.RoomEntered(s_room, s_loaded);
                s_loaded = false;
                DungeonRegistry.Instance.RoomEntered(s_room);
                TileRegistry.Instance.RoomEntered(s_room);
                var entered = new RoomArgs(WorldRegistry.Instance.Rooms[RoomStore.PlayedAs(s_room)]);
                EventHub.Instance.World.RoomEntered.Raise(entered);
                EventHub.Instance.World.RoomChanged.Raise(entered);
            }
            s_indoors = indoors;
            if (indoors && module == 0x07)
                RoomRegistry.Instance.Frame(dungeon_room_index);
        }

        // Link
        HealthWatch.Look(byMod: false);
        if (module >= 0x06)
        {
            int health = PlayerCharacter.Instance.Health, max = PlayerCharacter.Instance.MaxHealth;
            if (health < s_health && EventHub.Instance.Player.Damaged.HasHandlers)
                EventHub.Instance.Player.Damaged.Raise(new HealthArgs(s_health - health, health, max));
            else if (health > s_health && module != 0x05 && EventHub.Instance.Player.Healed.HasHandlers)
                EventHub.Instance.Player.Healed.Raise(new HealthArgs(health - s_health, health, max));
            if (PlayerCharacter.Instance.Rupees != s_rupees)
                EventHub.Instance.Player.RupeesChanged.Raise(new ValueChangedArgs(s_rupees, PlayerCharacter.Instance.Rupees));
            if (PlayerCharacter.Instance.Magic != s_magic)
                EventHub.Instance.Player.MagicChanged.Raise(new ValueChangedArgs(s_magic, PlayerCharacter.Instance.Magic));
        }
        foreach (var (item, source) in s_items)
            EventHub.Instance.Player.ItemReceived.Raise(new ItemArgs((ReceiptId)item) { Source = source });
        s_items.Clear();
        RaiseChests();
        PlayerLifecycle(module);
        GameStory.Instance.RaiseEvents();

        // Sprites (the game's 16 slots and the mods' extra ones)
        int slots = FitSlots();
        for (int k = 0; k < slots; k++)
        {
            byte st = sprite_state[k], hp = sprite_health[k];
            var mod = ModSpriteRunner.Instance.TypeAt(k);
            byte prev = s_spriteState[k];
            bool replaced = prev != 0 && st != 0 && (mod != s_spriteMod[k] || sprite_type[k] != s_spriteType[k]);   // (another sprite put over it: a boss's eyes take their slots)
            // the sprite as last seen (the slot not looked at again yet: the one that was there), then the one there now
            var was = prev != 0 ? ActorTable.Peek(k) : null;
            // burnt to death (the fire rod, a lamp's fire: SpriteModule_Burn goes straight to Sprite_DoTheDeath,
            // never through the dying state 6): killed as well, as the sprite it was
            if (prev == 7 && st != 7 && !replaced && was != null)
                EventHub.Instance.Sprites.Died.Raise(new SpriteArgs(was));
            if (((prev != 0 && st == 0) || replaced) && was != null)
                EventHub.Instance.Sprites.Removed.Raise(new SpriteArgs(was));
            if ((prev == 0 && st != 0) || replaced)
            {
                if (ActorTable.At(k) is { } now)
                    EventHub.Instance.Sprites.Spawned.Raise(new SpriteArgs(now));
            }
            else if (st != 0 && was != null)
            {
                if (hp < s_spriteHealth[k])
                    EventHub.Instance.Sprites.Damaged.Raise(new SpriteArgs(was, s_spriteHealth[k] - hp));
                if (st == 6 && prev != 6 || KilledThisFrame(k))
                    EventHub.Instance.Sprites.Died.Raise(new SpriteArgs(was));
            }
            HealthRunner.See(k, prev == 0 || replaced);
            s_spriteState[k] = sprite_state[k];
            s_spriteType[k] = sprite_type[k];
            s_spriteHealth[k] = sprite_health[k];
            s_spriteMod[k] = ModSpriteRunner.Instance.TypeAt(k);
        }
        BossesAfterFrame();

        // Text
        bool messageOpen = module == 0x0e && submodule_index == 0x02;
        if (messageOpen && !s_messageOpen)
        {
            TextRegistry.Instance.Opened(dialogue_message_index);
            s_openMessage = dialogue_message_index;
        }
        else if (!messageOpen && s_messageOpen)
            TextClosed();
        s_messageOpen = messageOpen;

        if (module == 0x1a)
            CreditsMarks.Draw();

        LinkGraphics.Instance.AfterFrame();
        GameReplay.Instance.AfterFrame();   // Link's track recorded, a replay's track shown
        ModItemRegistry.Instance.AfterFrame();
        OwnPictures.Draw();
        GameEffects.Instance.AfterFrame();
        LiveFiles.AfterFrame();
        TiledPlace.AfterFrame();
        TileRegistry.Instance.AfterFrame();
        RoomRegistry.Instance.AfterFrame();   // a room's mods' sprites, once it is ready
        ModWorldRegistry.Instance.AfterFrame();
        GameCutscenes.Instance.AfterFrame();
        ExtZoom.Advance();
        TraitRunner.AfterFrame();
        ShopRunner.AfterFrame();
        PerkRunner.AfterFrame();
        WeaponRunner.AfterFrame();
        ToolRunner.AfterFrame();
        ItemEffectRunner.AfterFrame();
        BlowRunner.AfterFrame();
        SpotRunner.AfterFrame();
        MapEventRunner.Instance.SyncPuzzleRoom();
        PuzzleRunner.AfterFrame();
        LootRunner.AfterFrame();
        QuestRunner.AfterFrame();
        CompanionRunner.AfterFrame();
        FloorRunner.AfterFrame();
        ScoreRunner.AfterFrame();   // (before the waves: the blow that ends a fight counts)
        WaveRunner.AfterFrame();
        RoomPlayRunner.AfterFrame();
        EventHub.Instance.Frame.Ended.Raise(f);
        SaveMods.DrawSigns();   // the file select: a warning sign before files saved with other mods
        FieldTerrain.TrackRoutes();
        RegionScroll.EndFrame();
        MapEventRunner.Instance.AfterFrame();   // the game data's events with commands
        WorldBook.AfterFrame();                 // the game data's own maps: their music and weather
        TextRegistry.Instance.AfterFrame();
        HealthWatch.Look(byMod: true);
        Snapshot();
        GraphicsRegistry.Instance.RunParticles();
        GraphicsRegistry.Instance.SortForDrawing();
        s_frame++;
    }

    /// <summary>Two slots' sprites exchanged in the middle of a frame: what the last one saw of them as well.</summary>
    internal static void SlotsSwapped(int a, int b)
    {
        FitSlots();
        HealthRunner.Swap(a, b);
        (s_spriteState[a], s_spriteState[b]) = (s_spriteState[b], s_spriteState[a]);
        (s_spriteHealth[a], s_spriteHealth[b]) = (s_spriteHealth[b], s_spriteHealth[a]);
        (s_spriteType[a], s_spriteType[b]) = (s_spriteType[b], s_spriteType[a]);
        (s_spriteMod[a], s_spriteMod[b]) = (s_spriteMod[b], s_spriteMod[a]);
        (s_killedInRoom[a], s_killedInRoom[b]) = (s_killedInRoom[b], s_killedInRoom[a]);
    }

    // The tables by slot as long as there are slots (the extra ones come as they are needed).
    private static int FitSlots()
    {
        int slots = ExtSpriteSlots.First + ExtSpriteSlots.Count;
        if (s_spriteState.Length < slots)
        {
            System.Array.Resize(ref s_spriteState, slots);
            System.Array.Resize(ref s_spriteHealth, slots);
            System.Array.Resize(ref s_spriteType, slots);
            System.Array.Resize(ref s_spriteMod, slots);
        }
        return slots;
    }

    private static void ResyncSprites()
    {
        int slots = FitSlots();
        for (int k = 0; k < slots; k++)
        {
            s_spriteState[k] = sprite_state[k];
            s_spriteHealth[k] = sprite_health[k];
            s_spriteType[k] = sprite_type[k];
            s_spriteMod[k] = ModSpriteRunner.Instance.TypeAt(k);
        }
    }

    private static void Snapshot()
    {
        s_module = main_module_index;
        s_health = PlayerCharacter.Instance.Health;
        s_rupees = PlayerCharacter.Instance.Rupees;
        s_magic = PlayerCharacter.Instance.Magic;
    }
}
