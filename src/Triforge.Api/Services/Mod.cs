using System;
using System.Text.RegularExpressions;

namespace Triforge.Api;

/// <summary>
/// Base class of every mod. A mod is a C# class library (.dll) in its own folder under Mods/; the loader creates
/// one instance of each non-abstract class deriving from Mod it finds in the library. At start, while the loading
/// screen shows every mod's progress, it calls in turn for all the mods: <see cref="Load"/> (initialization),
/// <see cref="LoadContent"/> (pictures, sounds, data files) and <see cref="PostLoad"/> (once every mod is in).
/// <see cref="ModContext.Progress"/> shows what a mod is doing under its name on the loading screen.
/// <code>
/// public sealed class MyMod : Mod
/// {
///     public override string Id => "MyMod";
///     public override string Name => "My first mod";
///     public override Version Version => new(1, 0, 0);
///     public override void Load(ModContext ctx) =>
///         Game.Events.Player.Damaged.Subscribe(e => ctx.Log($"Ouch: {e.Amount}"));
/// }
/// </code>
/// </summary>
public abstract class Mod
{
    /// <summary>
    /// Internal name: letters, digits and '_', starting with a letter, at most 64 characters, unique among the
    /// loaded mods. Used to register things (sprites, menus, saved data) and by other mods to depend on this one.
    /// Never change it once the mod is published: saved data is stored under it.
    /// </summary>
    public abstract string Id { get; }

    /// <summary>Name shown to the player (menus, list of mods). Required, as Id, Version, Author and Description.</summary>
    public abstract string Name { get; }

    /// <summary>Version of the mod (major.minor.patch).</summary>
    public abstract Version Version { get; }

    /// <summary>Who made it. Required: a mod without it does not load.</summary>
    public virtual string Author => "";

    /// <summary>One or two sentences shown in the list of mods. Required: a mod without it does not load.</summary>
    public virtual string Description => "";

    /// <summary>Where to find it or report problems (optional).</summary>
    public virtual string Website => "";

    /// <summary>
    /// Version of the modding API the mod was written for (<see cref="ModApi.Version"/> when it was built). The mod
    /// is refused when the game's API has another major version or an older minor version.
    /// </summary>
    public virtual Version ApiVersion => ModApi.Version;

    /// <summary>
    /// The mods this one needs, each its id ("ExtendedPlus") or its id and the oldest version that will do
    /// ("ExtendedPlus>=1.2"); they are loaded first. A missing one, an older one or one that cannot run keeps this mod
    /// from loading (the loading screen and the log say why), as does a circle of mods needing each other.
    /// </summary>
    public virtual string[] Dependencies => Array.Empty<string>();

    /// <summary>The mod's context (folder, log, settings, registration), set before <see cref="Load"/>.</summary>
    public ModContext Context { get; internal set; }

    /// <summary>Writes a line to Mods/mods.log under the mod's id (as <see cref="ModContext.Log"/>).</summary>
    public void Log(string message) => Context?.Log(message);

    /// <summary>A warning in the mods' log (as <see cref="ModContext.LogWarning"/>).</summary>
    public void LogWarning(string message) => Context?.LogWarning(message);

    /// <summary>An error in the mods' log, with the exception's stack if given (as <see cref="ModContext.LogError"/>).</summary>
    public void LogError(string message, Exception exception = null) => Context?.LogError(message, exception);

    /// <summary>
    /// Initialization, called once at start after the game data is loaded (mods in dependency order): subscribe to
    /// events, register sprites, items, rooms, worlds, texts... It runs while the loading screen shows (not on the
    /// game's drawing thread): load pictures with the context (<see cref="ModContext.LoadImage"/>), never make
    /// graphics device objects yourself.
    /// </summary>
    public abstract void Load(ModContext context);

    /// <summary>
    /// The mod's part on the server, required of every mod (as Minecraft's): called once at start, after
    /// <see cref="Load"/>. Register there what the server decides and tells the players' parts (<see cref="ModServer.Share{T}"/>,
    /// <see cref="ModServer.Send{T}(string, T)"/>), what it does with their messages (<see cref="ModServer.On{T}"/>) and
    /// its own time (<see cref="ModServer.Frame"/>). It runs when this game is the server (alone, or hosting; later a
    /// dedicated server's Mods folder); the player's part applies what it says (<see cref="ModContext.Server"/>), on every
    /// PC this one included. A mod whose world nothing decides (a look, a screen) leaves it empty and says why.
    /// </summary>
    public abstract void LoadServer(ModServer server);

    /// <summary>
    /// Content, called after every mod's <see cref="Load"/>: load the mod's pictures, sounds and data files (each
    /// shown on the loading screen with <see cref="ModContext.Progress"/>). Optional: content may as well be
    /// loaded in Load.
    /// </summary>
    public virtual void LoadContent(ModContext context) { }

    /// <summary>
    /// Called once every mod is loaded (its Load and LoadContent ran): work with what the other mods registered
    /// (their sprite types, items, worlds...). Optional.
    /// </summary>
    public virtual void PostLoad(ModContext context) { }

    /// <summary>
    /// Called on every mod each time the game writes the game file played to its save (a save point, Link's death,
    /// Save and Quit...), before the mods' file data is written with it: put everything the mod keeps for that file
    /// into <paramref name="data"/> now (the hour, counters, what Link owns of the mod's...). A mod that keeps data in
    /// its file (<see cref="ModContext.FileData"/>) must override it: the loader warns about one that does not, as what
    /// it changed since its last Set would be lost. <see cref="EventHub.GameEvents.Saving"/> is raised just before. It is
    /// also called before a save state is taken, which keeps the mods' file data of that moment.
    /// </summary>
    public virtual void OnSaving(ModFileData data) { }

    /// <summary>True when the mod's own class overrides <see cref="OnSaving"/>.</summary>
    internal bool SavesItsFile => GetType().GetMethod(nameof(OnSaving), new[] { typeof(ModFileData) })?.DeclaringType != typeof(Mod);

    /// <summary>Called when the game closes.</summary>
    public virtual void Unload() { }

    private static readonly Regex kIdPattern = new("^[A-Za-z][A-Za-z0-9_]{0,63}$", RegexOptions.Compiled);

    /// <summary>True when <paramref name="id"/> is a valid internal name (see <see cref="Id"/>).</summary>
    public static bool IsValidId(string id) => id != null && kIdPattern.IsMatch(id);
}

/// <summary>The modding API of this build of the game.</summary>
public static class ModApi
{
    /// <summary>
    /// Major: changes that can break mods. Minor: additions only (a mod built for 1.0 runs on 1.3, not the reverse).
    /// </summary>
    public static readonly Version Version = new(13, 0);   // 13.0: every sheet named (SpriteSheetId, BackgroundSheetId: no SheetNNN left; DarkWorldCommon4 / LightWorldCommon4 become MountainAnimatedTiles2 / WaterAnimatedTiles2), Graphics.Object by RoomObject or its id's enum (the family number gone), EventBook.MapKey(AreaId / RoomId) (the number form gone), Scripts.CallCommon(name). 12.0: names for every number of the game's the API asked (MessageId, SpriteSheetId, BackgroundSheetId, PaletteId, HitBoxShape, RoomLayout, FileField; exits as objects: Exits[RoomId], Add / AddExit give the Exit, AddWarp / Warp / Room.Exit take it; Area.SignMessage a Message). 11.0: the rooms by name (RoomId: Game.World.Rooms[RoomId.LinksHouse], every member that took a room's number; a mod's rooms: Rooms.NewId) - 10.0: a complete game through the API alone (what the GD Editor does, a mod does: its database, maps, rooms and events go through the public API, checked by tools/ApiCheck) - one way to make room content (new RoomObject / RoomDoor / RoomSprite / RoomSecret, the Make factories gone), Game.Edition; tiles and looks (Area.Graphics, Colours, SignMessage, MusicAt / SetMusic, SpriteSetAt, SetLarge, SetPicture, SetBehavior, AddSprite(ModSpriteType); OverworldTiles, OverworldPlaces, GameDataFile, IGameTables); mod worlds as real places (ModWorld.AddSecret, SetMusic, SetBiome, AddSprite(ModSpriteType), AddFluteSpot, MirrorSide, AddWhirlpool, SetTileSize, PixelWidth / PixelHeight; Story.NewFile.StartOutdoors); rewards and people (mod items in chests and gifts: RoomChest(ModItemType), ModItemRegistry.SetGift; ModDungeon.Prize; Effects.DefeatBoss, BossExplosion, BossHeartContainer; PersonLook; Texts.Ask; Shops.Open / OpenInn; Link.Receive(ModItemType); Entrances.Add); screens (title, file select, game over, a mod dungeon's map); every database setting public; the events with commands public (Game.Scripts, EventBook, ScriptEvent, EventPage, EventCommand, CommonEvent, StoryGate, EventCommands); Game.Log; Sound.PlayMusicAt / PlayEffectAt; Data.AssetsFile / Folder; Effects.Tremor; Ui.ShowSelectMenu; Controls.HeldBefore; World.IsOpenWorld, Overworld.ShowTile, Rooms.ShowTile / Enter / WorldX / WorldY, Dungeons.PrizeBitHere / CreateForData, ModWorlds.CreateForData; Graphics.DrawGamePicture / DrawScreenInFront / FitSprites; Events.World.RoomReady (a room's sprites put once it is ready); every version of the game the same for the mods (an area's song set on the Japanese versions, the credits' letters of each version, letters drawn where a version's HUD has kana); Actors.Register(Mod, ModSpriteType), Items.Mods.Register(Mod, ModItemType); 9.4: StoryRule.CastleBarrier (the castle's barrier lets Link through); 9.3: ModServer.Print (the dedicated server's console) and ConsoleSaid (its say, for a chat), UiScreen.DimsGame (a screen over the bright running game); 9.2: operators (ServerConfig.Operators, Player.IsOperator; the console's op / deop); 9.1: servers as Minecraft's - ServerConfig (server.json: port, listen address, players, message, password, whitelist, bans, wrong passwords' ban), NetSession.Config / Kick / Logged / Join with a password (a challenge, never sent), ServerQuery / ServerStatus (a server list's status), the dedicated server (Triforge.Server; Peer.IsDedicatedServer, ModServer.IsDedicated / Command); 9.0: every mod has a part on the server (Mod.LoadServer, required; ModServer: Share, Send, On, Frame, PlayerJoined/Left) and its player's part follows it (ModContext.Server: ServerLink OnShared, On, Send) - as Minecraft's, the server (alone or hosting: this game) decides the world; Game.Players.IsServer / IsRemote; joining needs the same game and the same mods at their versions (NetSession.RequireSameMods); the time and the weather are the server's; 8.11: replays keep Link's track (ReplayRecord.Ghost, GhostTrack; saved beside as .tfghost, sent with ToBytes), ReplayRecord.StartOnly(), Game.Replay.ShowGhost / HideGhost / IsShowingGhost; 8.10: Game.Graphics.View (ViewShape: Current, Impose, Release), Game.Replay.Moment(), ReplayRecord.ToBytes / FromBytes, Game.Ui.CloseMenus(); a replay or another player's moment is a foreign game (its saves, autosave, mods' file data, time played and achievements not the player's); 8.9: Game.Players (Player, PlayerColor, ShowsLinks: the players' Links on each other's screens), Game.Link.Picture() (ActorPicture); 8.8: the game's moments as events (Game.Events.Program, Title, FileSelect, Bosses.Defeated, Menus; World.ChestOpened, DungeonEntered / Left; Player.ItemUsing, BunnyChanged; Text.Closed; Story.Ended; ItemArgs.Source; Sprites.Died for the bosses too), Game.Ui.Title (TitleScreen), Game.Ui.OpenOptions / QuitGame, Game.Version, ModScreen.RunsGame / DimsGame, ScreenInput.Seconds, Actor.Scale / ActorType.Scale (picture and hit box), every number and flag of a sprite as a property (Sprite.Invincible, Harmless, PrizePack, Drop, HitBoxShape...; State, Subtype2, OamFlags settable); 8.7: Game.Replay (record, play back: ReplayRecord), UdpTransport (the default transport), INetTransport.SendUnreliable / RoundTrip / PacketLoss, NetSession.SendUnreliable, RequireSameGame, Peer.Differences; 8.6: Game.Graphics.Sky.SetRainbow (an HD rainbow), WeatherKind.Blizzard; 8.5: Game.Weather.Wind (signed: its way), Sky.Wind negative blows left; 8.4: Game.Link.IsSwingingSword; 8.3: Game.Sound.PlayLoop (SoundLoop: volume, pan, Stop), PlayEffectFile with a volume; 8.2: Biome (Game.World.Areas[...].Biome, Game.World.Biome), ModMenu.Entry; SpriteType.Pictures (SpritePictures, SpriteFrame: a game sprite's pictures by its name, made by the game's code from the player's data, any version); 8.1: Game.Events.Time (HourChanged, DayChanged, SeasonChanged) and Game.Events.Weather.Changed, Game.Sound.Ambient, Game.World.Map.IsShown, Game.World.IsOutdoorsOnScreen, Game.Graphics.IsHudShown, Game.Launch.TryGet/Get<T>, ModMenu.Choice by values, OnSaving before a save state, NightLights.Radius obsolete; 8.0: the game's codes as enums (SoundEffect, MusicTrack, AmbientSound, AreaId, EntranceId, DungeonId, RoomTag, RoomDoorType...); 7.7: sound buses (Game.Sound.CreateBus, SoundBus); 7.6: Dependencies "Id>=version" (.tfmod packages); 7.5: achievement sounds (AchievementSound); 7.4: Game.Launch (7.3: Game.Achievements, ModContext.Achievements)

    /// <summary>True when a mod built for <paramref name="built"/> can run on this API.</summary>
    public static bool IsCompatible(Version built) =>
        built != null && built.Major == Version.Major && built.Minor <= Version.Minor;
}
