using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Modding;

/// <summary>A mod found in the Mods folder, loaded or not.</summary>
internal sealed class ModEntry
{
    public Mod Mod { get; internal set; }
    public string Folder { get; internal set; }
    /// <summary>Running: its Load succeeded.</summary>
    public bool Loaded { get; internal set; }
    /// <summary>Its Load has run, and nothing of it failed since: the others may already use it while the mods still load.</summary>
    public bool IsThere => Began && Problem.Length == 0;
    internal bool Began;
    /// <summary>Why it is not running (empty when loaded).</summary>
    public string Problem { get; internal set; } = "";
    /// <summary>Not running because it is made for the original game and a hack is played: no error (<see cref="Problem"/> says it).</summary>
    public bool StaysOff { get; internal set; }
    internal ModContext Context;
    internal Assembly Assembly;
    /// <summary>The file it was read from (a phone's assembly does not say it).</summary>
    internal string File;
}

/// <summary>
/// Finds the mods (Mods/&lt;folder&gt;/*.dll, one or more classes deriving from <see cref="Mod"/>), checks them
/// (valid unique ids, API version, dependencies), loads them in dependency order and calls their Load.
/// Each mod gets its own load context so two mods may ship different versions of a library.
/// </summary>
internal static class ModLoader
{
    private static readonly List<ModEntry> s_entries = new();

    /// <summary>Every mod found, in load order.</summary>
    public static IReadOnlyList<ModEntry> Entries => s_entries;

    /// <summary>The mods running.</summary>
    public static IEnumerable<Mod> Loaded => s_entries.Where(e => e.Loaded).Select(e => e.Mod);

    /// <summary>The same, those included that are still being loaded, from the end of their Load on.</summary>
    public static IEnumerable<Mod> There => s_entries.Where(e => e.IsThere).Select(e => e.Mod);

    /// <summary>True once at least one mod runs (the game is then no longer the original one).</summary>
    public static bool AnyLoaded { get; private set; }

    /// <summary>The Mods folder next to the game.</summary>
    public static string ModsFolder => FolderOverride ?? Triforge.ZeldaGame.GameFolders.Mods;   // the profile's (the game's own by default)

    /// <summary>
    /// The folder the mods are loaded from instead of the game's Mods (the program's --mods: a mod being made, run
    /// from its project), or null.
    /// </summary>
    public static string FolderOverride { get; internal set; }

    /// <summary>A solution or a project built (dotnet build) before the mods are loaded (the program's --build), or null.</summary>
    public static string BuildFirst { get; internal set; }

    /// <summary>The configuration <see cref="BuildFirst"/> is built in (the program's --build-config), or null: dotnet's (Debug).</summary>
    public static string BuildConfiguration { get; internal set; }

    /// <summary>
    /// Finds and loads the mods: every mod in the Mods folder runs (unless it has a problem). The phases, as a
    /// mod loader's: looking for the mods (their libraries), checking them (ids, API version, dependencies), then
    /// for every mod in dependency order its Load (initialization), its LoadContent (content), its PostLoad. Each
    /// step is reported to <see cref="ModLoading"/> for the loading screen; it may run on a thread of its own while
    /// the screen is drawn (the game does not run meanwhile).
    /// </summary>
    public static void LoadAll()
    {
        string own = typeof(ModLoader).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?";
        string root = ModsFolder;
        Directory.CreateDirectory(root);
        ModLog.Open(root);
        ModLog.Reported = ModLoading.OnLogged;   // warnings and errors while loading: on the loading screen too
        ModLog.Write("loader", $"[START] Triforge {own}, {System.Runtime.InteropServices.RuntimeInformation.OSDescription.Trim()}");
        ModLog.Write("loader", $"Modding API {ModApi.Version}, mods folder {root}");
        if (BuildFirst != null)
            Build(BuildFirst);
        // the mods put in as one file (.tfmod): installed into their folder first, then loaded as every mod
        ModLoading.SetPhase("Installing mods");
        ModPackages.InstallAll(root);
        var dirs = Directory.Exists(root)
            ? Directory.GetDirectories(root).Where(d => !Path.GetFileName(d).StartsWith('.'))
                .OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray()
            : Array.Empty<string>();

        ModLoading.SetPhase("Looking for mods");
        foreach (string dir in dirs)
            Discover(dir, s_entries);

        ModLoading.SetPhase("Checking mods");
        // What every mod must give (Id, Name, Version, Author, Description); ids valid and unique.
        var byId = new Dictionary<string, ModEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in s_entries)
        {
            if (e.Problem.Length != 0)
                continue;
            if (CheckInfo(e.Mod) is { Length: > 0 } missing)
                e.Problem = missing;
            else if (!Mod.IsValidId(e.Mod.Id))
                e.Problem = $"invalid id '{e.Mod.Id}' (letters, digits and '_', starting with a letter)";
            else if (Mod.IsReservedId(e.Mod.Id) || string.Equals(e.Mod.Id, CoreFileData.Id, StringComparison.OrdinalIgnoreCase))
                e.Problem = $"the id '{e.Mod.Id}' is kept by the game: choose another";
            else if (!byId.TryAdd(e.Mod.Id, e))
                e.Problem = $"id '{e.Mod.Id}' already used by {byId[e.Mod.Id].Folder}";
            else if (Safe(() => e.Mod.ApiVersion, out var api) is { } apiError)
                e.Problem = apiError;
            else if (!ModApi.IsCompatible(api))
                e.Problem = ModApi.WhyNot(api);
            else if (e.Assembly != null && ModApi.ReachesBeneath(e.Assembly) is { Count: > 0 } beneath)
                ModLog.Write("loader", ModLogLevel.Warning, $"{e.Mod.Id} references {string.Join(", ", beneath)}, the game's own code under the API: it may stop working at any version");
            if (e.Problem.Length != 0 || !GameCode.Revision.IsHack)
                continue;
            if (Safe(() => e.Mod.OriginalGameOnly, out var only) is { } onlyError)
                e.Problem = onlyError;
            else if (ModsPerVersion.OriginalOnly(e.Mod.Id, only))
            {
                e.StaysOff = true;
                e.Problem = $"made for the original game: off with {GameCode.Revision.Label}";
            }
        }

        // Dependency order (a mod after the ones it needs, "Id" or "Id>=1.2"); a missing, too old or broken dependency
        // stops the mod, and so does a circle of mods needing each other.
        var ordered = new List<ModEntry>();
        var visiting = new HashSet<ModEntry>();
        void Visit(ModEntry e)
        {
            if (ordered.Contains(e) || !visiting.Add(e))
                return;
            if (Safe(() => e.Mod.Dependencies, out var deps) is { } depsError && e.Problem.Length == 0)
                e.Problem = depsError;
            foreach (string text in deps ?? Array.Empty<string>())
            {
                if (ModDependency.Parse(text) is not { } dep)
                {
                    if (e.Problem.Length == 0) e.Problem = $"dependency '{text}' is not a mod's id or id>=version";
                    continue;
                }
                if (!byId.TryGetValue(dep.Id, out var d))
                {
                    if (e.Problem.Length == 0) e.Problem = $"needs the mod '{dep}'";
                    continue;
                }
                if (visiting.Contains(d) && !ordered.Contains(d))
                {
                    // a circle: each waits for the other
                    string circle = $"'{e.Mod.Id}' and '{d.Mod.Id}' need each other (a circle of dependencies)";
                    if (e.Problem.Length == 0) e.Problem = circle;
                    if (d.Problem.Length == 0) d.Problem = circle;
                    continue;
                }
                Visit(d);
                Version has = null;
                if (dep.Minimum != null && Safe(() => d.Mod.Version, out has) == null && !dep.Accepts(has) && e.Problem.Length == 0)
                    e.Problem = $"needs {dep.Id} {dep.Minimum} or newer, the one here is {has}";
                else if (d.Problem.Length != 0 && e.Problem.Length == 0)
                {
                    e.StaysOff = d.StaysOff;
                    e.Problem = d.StaysOff ? $"needs the mod '{dep.Id}', off with {GameCode.Revision.Label}" : $"needs the mod '{dep.Id}', which cannot run";
                }
            }
            ordered.Add(e);
        }
        foreach (var e in s_entries.Where(e => e.Mod != null))
            Visit(e);
        ordered.AddRange(s_entries.Where(e => e.Mod == null));
        s_entries.Clear();
        s_entries.AddRange(ordered);
        foreach (var e in s_entries)
            ModLoading.AddMod(e.Mod, e.Folder, e.Problem, e.StaysOff);   // a mod that cannot run: an error under its id
        var running = s_entries.Where(e => e.Problem.Length == 0).ToList();
        // The bar: the three phases of the mods that can run (looking for and checking them is quick).
        ModLoading.SetTotal(running.Count * 3);

        // The three phases, every mod through one before the next.
        ModLoading.SetPhase("Initializing mods");
        foreach (var e in running)
        {
            e.Context = new ModContext(e.Mod, e.Folder) { CodeFile = e.File };
            e.Mod.Context = e.Context;
            Step(e, "Initializing", () =>
            {
                e.Mod.Load(e.Context);
                e.Mod.LoadServer(e.Context.ServerPart);   // its part on the server (it runs when this game is the server)
            }, "Load", "Initialized");
            e.Began = e.Problem.Length == 0;
        }
        ModLoading.SetPhase("Loading mods' content");
        foreach (var e in running)
            Step(e, "Loading content", () => e.Mod.LoadContent(e.Context), "LoadContent", "Content loaded");
        foreach (var e in running.Where(e => e.Problem.Length == 0))
        {
            // its Content/achievements.json (a mistake in it: the mod's log says so, the mod still runs)
            try { GameAchievements.Instance.LoadFile(e.Context); }
            catch (Exception ex) { ModLog.Write(e.Mod.Id, $"error: Content/achievements.json: {ex.Message}"); }
        }
        ModLoading.SetPhase("Finishing");
        foreach (var e in running)
            Step(e, "Finishing", () => e.Mod.PostLoad(e.Context), "PostLoad", "Finished");

        foreach (var e in running.Where(e => e.Problem.Length == 0))
        {
            e.Loaded = true;
            AnyLoaded = true;
            ModLoading.End(e.Mod, ModLoadState.Ready, "Ready");
            ModLog.Write(e.Mod.Id, $"loaded: {e.Mod.Name} {e.Mod.Version}");
        }
        ModLoading.Finish();
        ModLog.Reported = null;
    }

    /// <summary>
    /// What a mod lacks of what every mod must give: its Id, Name, Version, Author and Description (shown in the list
    /// of mods and on the loading screen); "" when it has them all. A property that throws counts as missing.
    /// </summary>
    internal static string CheckInfo(Mod m)
    {
        var missing = new List<string>();
        void Need(string what, Func<object> get)
        {
            if (Safe(get, out var v) is { } error)
                missing.Add($"{what} ({error})");
            else if (v == null || v is string s && string.IsNullOrWhiteSpace(s))
                missing.Add(what);
        }
        Need("Id", () => m.Id);
        Need("Name", () => m.Name);
        Need("Version", () => m.Version);
        Need("Author", () => m.Author);
        Need("Description", () => m.Description);
        return missing.Count == 0 ? ""
            : $"missing {string.Join(", ", missing)} (every mod must give its Id, Name, Version, Author and Description)";
    }

    // A property of a mod read safely: null, or what its code threw.
    private static string Safe<T>(Func<T> get, out T value)
    {
        try
        {
            value = get();
            return null;
        }
        catch (Exception ex)
        {
            value = default;
            return $"throws {ex.GetType().Name}: {ex.Message}";
        }
    }

    // One phase of a mod (skipped once the mod failed): its line shows the step, then that it is done with the phase;
    // a throw stops the mod.
    private static void Step(ModEntry e, string step, Action run, string what, string done)
    {
        if (e.Problem.Length == 0)
        {
            ModLoading.Begin(e.Mod, step);
            try
            {
                run();
                ModLoading.End(e.Mod, ModLoadState.Done, done);
            }
            catch (Exception ex)
            {
                e.Problem = $"failed in {what}: {ex.Message}";
                ModLog.Error(e.Mod, what, ex);
                ModLoading.End(e.Mod, ModLoadState.Failed, e.Problem);
            }
        }
        ModLoading.Advance();
    }

    /// <summary>
    /// The mods of one folder as the loader finds them (created, not loaded: nothing of theirs runs but their
    /// constructor and properties): the packer reads a mod built this way.
    /// </summary>
    internal static List<ModEntry> Describe(string dir)
    {
        var list = new List<ModEntry>();
        Discover(dir, list);
        return list;
    }

    private static void Discover(string dir, List<ModEntry> into)
    {
        var dlls = Directory.GetFiles(dir, "*.dll");
        if (dlls.Length == 0)
            return;
        var alc = new ModLoadContext(dir);
        int found = 0;
        foreach (string dll in dlls)
        {
            string name = Path.GetFileNameWithoutExtension(dll);
            if (AssemblyLoadContext.Default.Assemblies.Any(a => string.Equals(a.GetName().Name, name, StringComparison.OrdinalIgnoreCase)))
                continue;   // a copy of the game's own assembly (Triforge.dll, MonoGame...): the game's is used
            Assembly asm;
            try { asm = alc.LoadFromAssemblyPath(Path.GetFullPath(dll)); }
            catch (BadImageFormatException) { continue; }   // a native library shipped with the mod
            catch (Exception ex)
            {
                into.Add(new ModEntry { Folder = dir, Problem = $"cannot read {Path.GetFileName(dll)}: {ex.Message}" });
                continue;
            }
            Type[] types;
            try { types = asm.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
            foreach (var t in types.Where(t => typeof(Mod).IsAssignableFrom(t) && !t.IsAbstract))
            {
                found++;
                var entry = new ModEntry { Folder = dir, Assembly = asm, File = dll };
                try { entry.Mod = (Mod)Activator.CreateInstance(t); }
                catch (Exception ex) { entry.Problem = $"cannot create {t.FullName}: {ex.InnerException?.Message ?? ex.Message}"; }
                into.Add(entry);
            }
        }
        if (found == 0)
            ModLog.Write("loader", $"{Path.GetFileName(dir)}: no class deriving from Mod");
    }

    /// <summary>Contexts of the running mods.</summary>
    // The mods being made built first (their project, or every project of their solution), with no window: what
    // failed on the loading screen, the output in the log.
    private static void Build(string path)
    {
        ModLoading.SetPhase("Building the mods");
        string config = string.IsNullOrWhiteSpace(BuildConfiguration) ? "" : $" -c \"{BuildConfiguration}\"";
        ModLog.Write("build", $"dotnet build {path}{config}");
        try
        {
            // built against this game (the mod template's -p:TriforgeGame: its copy is made from it when it has none)
            string game = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var psi = new System.Diagnostics.ProcessStartInfo("dotnet", $"build \"{path}\"{config} -nologo -v q -clp:NoSummary \"-p:TriforgeGame={game}\"")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(path)),
                StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8,
            };
            using var p = System.Diagnostics.Process.Start(psi);
            void Line(string line)
            {
                if (!string.IsNullOrWhiteSpace(line))
                    ModLog.Write("build", line.Contains(": error ") ? ModLogLevel.Error : ModLogLevel.Info, line.Trim());
            }
            p.OutputDataReceived += (_, e) => Line(e.Data);   // as it comes: the dev panel shows the build live (a warning stays Info: not a problem on the loading screen)
            p.ErrorDataReceived += (_, e) => Line(e.Data);
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            p.WaitForExit();
            if (p.ExitCode != 0)
                ModLog.Write("build", ModLogLevel.Error, $"the build failed (exit code {p.ExitCode}): the mods as they were last built are loaded");
        }
        catch (Exception ex) { ModLog.Write("build", ModLogLevel.Error, $"cannot build {path}: {ex.Message} (is the .NET SDK installed?)"); }
    }

    internal static IEnumerable<ModContext> Contexts => s_entries.Where(e => e.Loaded).Select(e => e.Context);

    /// <summary>The modding layer's own game-file data (mods' items owned...), saved like a mod's.</summary>
    internal static readonly ModFileData CoreFileData = new("Triforge");
    /// <summary>No game file was picked yet, the mods load: what one puts in place now (a weapon, a companion, a quest) every game file begins with, once.</summary>
    internal static bool IsBeforeFiles => CoreFileData.File == 0 && Triforge.ZeldaGame.Ram.main_module_index < 5;
    /// <summary>The game data's events' switches, variables and self switches (MapEventRunner), saved with the game file.</summary>
    internal static readonly ModFileData EventsFileData = new("MapEvents");

    /// <summary>Every game-file data store: the layer's own, then each running mod's.</summary>
    internal static IEnumerable<ModFileData> FileStores => Contexts.Select(c => c.FileData).Prepend(EventsFileData).Prepend(CoreFileData);

    /// <summary>The mod an assembly belongs to (for error messages).</summary>
    /// <summary>The libraries of the mods that run.</summary>
    internal static IEnumerable<Assembly> Assemblies => s_entries.Where(e => e.Mod != null && e.Assembly != null).Select(e => e.Assembly);

    internal static Mod OwnerOf(Assembly asm) => s_entries.FirstOrDefault(e => e.Assembly == asm)?.Mod;

    /// <summary>The loaded mods' startup screens, in load order (ModContext.AddStartupScreen).</summary>
    internal static IEnumerable<ModMenuEntry> StartupScreens =>
        s_entries.Where(e => e.Loaded).SelectMany(e => e.Context.StartupScreens);

    internal static IEnumerable<ModMenuEntry> MenuEntries =>
        s_entries.Where(e => e.Loaded).SelectMany(e => e.Context.Menus);

    internal static void UnloadAll()
    {
        foreach (var e in s_entries.Where(e => e.Loaded))
        {
            try { e.Mod.Unload(); }
            catch (Exception ex) { ModLog.Error(e.Mod, "Unload", ex); }
        }
        Engine.Play.ComputerPlayers.Clear();
        (GamePlayers.Instance.ShareOnePicture, GamePlayers.Instance.SpectatorControls) = (false, true);
        ModLog.Close();
    }

    // The game's own assemblies (the game, MonoGame...) are shared with the mods; anything else a mod ships is
    // loaded from its folder.
    private sealed class ModLoadContext : AssemblyLoadContext
    {
        private readonly string _dir;
        public ModLoadContext(string dir) : base(Path.GetFileName(dir)) { _dir = dir; }

        protected override Assembly Load(AssemblyName name)
        {
            foreach (var a in Default.Assemblies)
                if (string.Equals(a.GetName().Name, name.Name, StringComparison.OrdinalIgnoreCase))
                    return a;
            string path = Path.Combine(_dir, name.Name + ".dll");
            return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
        }
    }
}
