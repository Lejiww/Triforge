using System;
using System.Collections.Generic;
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
///     public override string Author => "Me";
///     public override string Description => "Says when Link is hurt.";
///     public override void LoadServer(ModServer server) { }   // its part on a server: none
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
    /// Version of the modding API the mod was built with, read from its library (never written by hand). The mod is
    /// refused when the game's API has another major version or an older minor version
    /// (<see cref="ModApi.IsCompatible"/>).
    /// </summary>
    public Version ApiVersion => ModApi.BuiltWith(GetType().Assembly);

    /// <summary>
    /// The mods this one needs, each its id ("ExtendedPlus") or its id and the oldest version that will do
    /// ("ExtendedPlus>=1.2"); they are loaded first. A missing one, an older one or one that cannot run keeps this mod
    /// from loading (the loading screen and the log say why), as does a circle of mods needing each other.
    /// </summary>
    public virtual string[] Dependencies => Array.Empty<string>();

    /// <summary>
    /// The kinds of files this mod opens (".aplttp"): a player who opens one with Triforge from their computer or their phone
    /// is offered the profiles that have this mod, and the game gives it the file (<c>Game.Events.Program.FileGiven</c>).
    /// </summary>
    public virtual string[] Opens => Array.Empty<string>();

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

    // Ids no mod may take: the game's own stores, and the names Windows keeps for its devices (a mod's id is a folder).
    private static readonly HashSet<string> kReserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "Triforge", "MapEvents", "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>True when <paramref name="id"/> is kept by the game or the system: no mod may use it.</summary>
    public static bool IsReservedId(string id) => id != null && kReserved.Contains(id);
}

/// <summary>The modding API of this build of the game.</summary>
public static class ModApi
{
    /// <summary>
    /// Major: changes that can break mods. Minor: additions only (a mod built for 1.0 runs on 1.3, not the reverse).
    /// </summary>
    public static readonly Version Version = Of(typeof(ModApi).Assembly) ?? new Version(0, 0);

    // The API's version is the library's own (Triforge.Api.csproj: ModApiVersion), so a mod's library records the one
    // it was built with: its reference to Triforge.Api.
    private static Version Of(System.Reflection.Assembly api) =>
        api.GetName().Version is { } v ? new Version(v.Major, v.Minor) : null;

    /// <summary>
    /// The version of the modding API a mod's library was built with (its reference to Triforge.Api); null when it
    /// references none.
    /// </summary>
    public static Version BuiltWith(System.Reflection.Assembly mod)
    {
        string name = typeof(ModApi).Assembly.GetName().Name;
        foreach (var r in mod.GetReferencedAssemblies())
            if (string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase) && r.Version is { } v)
                return new Version(v.Major, v.Minor);
        return null;
    }

    // The game's own libraries under the API: a mod reaches the game through Triforge.Api (and draws with
    // Triforge.Presentation), never through them, whose every name may change from a version to the next.
    private static readonly string[] kBeneath = { "Triforge.Game", "Triforge.Engine", "Triforge" };

    /// <summary>
    /// The game's libraries a mod's library references beside the API (the game's own code, the engine, the program):
    /// none for a mod that goes through the API alone. Such a mod is outside the API's promise: it may stop working
    /// at any version, and is refused as a package.
    /// </summary>
    public static IReadOnlyList<string> ReachesBeneath(System.Reflection.Assembly mod)
    {
        var found = new List<string>();
        foreach (var r in mod.GetReferencedAssemblies())
            if (Array.Exists(kBeneath, n => string.Equals(n, r.Name, StringComparison.OrdinalIgnoreCase)))
                found.Add(r.Name);
        return found;
    }

    /// <summary>True when a mod built for <paramref name="built"/> can run on this API.</summary>
    public static bool IsCompatible(Version built) =>
        built != null && built.Major == Version.Major && built.Minor <= Version.Minor;

    /// <summary>Why a mod built for <paramref name="built"/> cannot run here, in words for the player.</summary>
    public static string WhyNot(Version built) =>
        built == null ? "it was not built with Triforge's modding API"
        : built.Major > Version.Major || (built.Major == Version.Major && built.Minor > Version.Minor)
            ? $"made for a newer Triforge (modding API {built.Major}.{built.Minor}, this game has {Version}): update the game"
            : built.Major < 14   // (built before the library carried the API's version: no number to show)
                ? $"made for an older Triforge (this game has modding API {Version}): it needs its author's update"
                : $"made for an older Triforge (modding API {built.Major}.{built.Minor}, this game has {Version}): it needs its author's update";
}
