using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// The whole game, as objects. Its types by kind, each with its numbers and events
/// (<c>Game.Enemies[EnemyId.Octorok].Health = 6</c>, <c>Game.Bosses[BossId.Moldorm].Died += ...</c>), the actors
/// there now (<c>Game.Actors.Enemies</c>), Link (<c>Game.Link</c>).
/// </summary>
public static partial class Game
{
    /// <summary>Every sprite type of the game (0x00-0xF2), whatever its kind.</summary>
    public static Registry<SpriteId, SpriteType> Sprites { get; }

    /// <summary>The game's enemies' types.</summary>
    public static Registry<EnemyId, EnemyType> Enemies { get; }
    /// <summary>The game's bosses' types.</summary>
    public static Registry<BossId, BossType> Bosses { get; }
    /// <summary>The game's people's and animals' types.</summary>
    public static Registry<NpcId, NpcType> Npcs { get; }
    /// <summary>The types of the things to pick up (hearts, rupees, keys...).</summary>
    public static Registry<PickupId, PickupType> Pickups { get; }
    /// <summary>The game's objects' types (pots, signs, switches...).</summary>
    public static Registry<PropId, PropType> Props { get; }
    /// <summary>The game's hazards' types (traps, spikes...).</summary>
    public static Registry<HazardId, HazardType> Hazards { get; }
    /// <summary>The game's shots' types.</summary>
    public static Registry<ProjectileId, ProjectileType> Projectiles { get; }

    /// <summary>Every ancilla type of the game (0x01-0x43): what Link's items and the scenes put in the world.</summary>
    public static Registry<AncillaId, AncillaType> Ancillas { get; }

    /// <summary>The mods' sprite types, by id.</summary>
    public static ModTypeRegistry ModTypes { get; } = new();

    /// <summary>The sprites and ancillas there now (the game's and the mods'), as actors.</summary>
    public static ActorQuery Actors { get; } = new(LiveActors);

    /// <summary>The game's rules a mod may turn around: the worlds', without a sword, the bosses', the enemies' numbers.</summary>
    public static GameRules Rules => GameRules.Instance;

    /// <summary>Link.</summary>
    public static PlayerCharacter Link => PlayerCharacter.Instance;

    /// <summary>Every text of the text box: the game's messages by number, the mods' (<see cref="TextRegistry"/>).</summary>
    public static TextRegistry Texts => TextRegistry.Instance;

    /// <summary>The world: the place Link is in, the rooms, the areas, the entrances, the dungeons.</summary>
    public static WorldRegistry World => WorldRegistry.Instance;

    /// <summary>The network: the session most mods use, a mod's own sessions, the remote actors' looks, the local network's games.</summary>
    public static GameNet Net => GameNet.Instance;

    /// <summary>Replays: the game recorded from now, played back frame for frame.</summary>
    public static GameReplay Replay => GameReplay.Instance;

    /// <summary>The players of the game played together: who, their colors, their Links on each other's screens.</summary>
    public static GamePlayers Players => GamePlayers.Instance;

    /// <summary>Link's items and equipment, the bottles.</summary>
    public static ItemRegistry Items => ItemRegistry.Instance;

    /// <summary>The game file played: its counters, pendants, crystals, progress, flags, bytes.</summary>
    public static GameFile File => GameFile.Instance;

    /// <summary>Every graphic of the game and the engine: sheets, palettes, screen colors, Link, the font, the buttons.</summary>
    public static GraphicsRegistry Graphics => GraphicsRegistry.Instance;

    /// <summary>What a mod shows over the game: its screens, HD drawings, notification cards, the debug overlay.</summary>
    public static UiLayer Ui => UiLayer.Instance;

    // ---- the rest of the game, each part an object
    /// <summary>The game's sound effects and music, and the mods' sounds.</summary>
    public static GameSound Sound => GameSound.Instance;

    /// <summary>Every event a mod can listen to, by subject: Game.Events.Frame.Ended.Subscribe(...).</summary>
    public static EventHub Events => EventHub.Instance;

    /// <summary>The camera, led by a mod.</summary>
    public static GameCamera Camera => GameCamera.Instance;

    /// <summary>The cutscenes running.</summary>
    public static GameCutscenes Cutscenes => GameCutscenes.Instance;

    /// <summary>The player's controls: keys and controller buttons for each SNES button.</summary>
    public static GameControls Controls => GameControls.Instance;

    /// <summary>The main story's rules, starting points and ending.</summary>
    public static GameStory Story => GameStory.Instance;

    /// <summary>The game's own bombs, arrows and effects, started for a mod.</summary>
    public static GameEffects Effects => GameEffects.Instance;

    /// <summary>The mods' wares in the game's shops.</summary>
    public static GameShops Shops => GameShops.Instance;

    /// <summary>The game's data: its assets' blocks and its code's tables.</summary>
    public static GameData Data => GameData.Instance;

    /// <summary>The game's RAM, read and written directly, by address or by name.</summary>
    public static GameMemory Memory => GameMemory.Instance;

    /// <summary>The world's time: the hour, the days, the seasons, the moon, the night (driven by the mod that makes time pass).</summary>
    public static GameTime Time => GameTime.Instance;

    /// <summary>The world's weather and the snow on the ground (driven by the mod that makes the weather).</summary>
    public static GameWeather Weather => GameWeather.Instance;

    /// <summary>The achievements: the original game's set and the mods', as the game file being played has them.</summary>
    public static GameAchievements Achievements => GameAchievements.Instance;

    /// <summary>The run's own settings, given when the game is started (<c>--NAME=value</c>): a mod's test switches.</summary>
    public static GameLaunch Launch => GameLaunch.Instance;

    /// <summary>The mods' chance: seeded, apart from the game's, kept with the game file and save states (deterministic).</summary>
    public static GameRandom Random => GameRandom.Instance;

    /// <summary>The version of the game the player's data comes from: region, revision, language of its texts.</summary>
    public static GameEdition Edition => GameEdition.Instance;

    /// <summary>The events with commands (RPG Maker's events): a book of one's own, switches, variables, commands run.</summary>
    public static GameScripts Scripts => GameScripts.Instance;

    /// <summary>The mods' log: information, warnings and errors under a source.</summary>
    public static ModsLog Log => ModsLog.Instance;

    /// <summary>The game's version (Triforge's own, major.minor.patch), as the launcher shows it.</summary>
    public static System.Version Version { get; } = OwnVersion();

    // Triforge's version is the library's file version (the library's own version is the modding API's: ModApi).
    private static System.Version OwnVersion()
    {
        var file = System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyFileVersionAttribute>(typeof(Game).Assembly);
        return System.Version.TryParse(file?.Version, out var v) ? new System.Version(v.Major, v.Minor, System.Math.Max(v.Build, 0)) : new System.Version(1, 0, 0);
    }


    static Game()
    {
        var all = new SpriteType[SpriteCatalog.Types.Length];
        for (int i = 0; i < all.Length; i++)
        {
            var id = (SpriteId)i;
            all[i] = SpriteCatalog.Types[i].Kind switch
            {
                ActorKind.Enemy => new EnemyType(id),
                ActorKind.Boss => new BossType(id),
                ActorKind.Npc => new NpcType(id),
                ActorKind.Pickup => new PickupType(id),
                ActorKind.Prop => new PropType(id),
                ActorKind.Hazard => new HazardType(id),
                ActorKind.Projectile => new ProjectileType(id),
                _ => new EffectType(id),
            };
        }
        Sprites = new(all.Select(t => ((int)t.Id, t)));
        Enemies = new(Of<EnemyType>(all));
        Bosses = new(Of<BossType>(all));
        Npcs = new(Of<NpcType>(all));
        Pickups = new(Of<PickupType>(all));
        Props = new(Of<PropType>(all));
        Hazards = new(Of<HazardType>(all));
        Projectiles = new(Of<ProjectileType>(all));
        Ancillas = new(Enumerable.Range(1, AncillaCatalog.Types.Length - 1)
            .Select(i => (i, new AncillaType((AncillaId)i))));
        ActorTable.Start();
    }

    private static IEnumerable<(int, T)> Of<T>(SpriteType[] all) where T : SpriteType =>
        all.OfType<T>().Select(t => ((int)t.Id, t));

    private static IEnumerable<Actor> LiveActors()
    {
        for (int k = 0; k < ActorTable.SlotCount; k++)
            if (ActorTable.At(k) is { } a)
                yield return a;
        for (int k = 0; k < AncillaTable.SlotCount; k++)
            if (AncillaTable.At(k) is { } a)
                yield return a;
    }
}
