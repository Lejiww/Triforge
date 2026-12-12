using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>What the game gives a mod: its folder, a log, saved settings and data, and the ways to add content.</summary>
public sealed class ModContext
{
    /// <summary>The mod.</summary>
    public Mod Mod { get; }

    /// <summary>The mod's own folder (Mods/ModId): its pictures, data and settings.</summary>
    public string Folder { get; }

    /// <summary>Settings kept between plays (saved in the mod's folder, settings.json).</summary>
    public ModSettings Settings { get; }

    /// <summary>
    /// Data of the game file being played (quest progress, things found...): saved when the game saves the
    /// file, read back when the file is played again, empty for a new file. Like the game's own progress, what
    /// was not saved is lost when Link dies or the game is quit without saving.
    /// </summary>
    public ModFileData FileData { get; }

    /// <summary>The mod's own achievements: add them here (or in its Content/achievements.json), unlock them as it likes.</summary>
    public ModAchievementSet Achievements => _achievements ??= new ModAchievementSet(Mod);
    private ModAchievementSet _achievements;

    internal readonly List<ModMenuEntry> Menus = new();

    internal ModContext(Mod mod, string folder)
    {
        Mod = mod;
        Folder = folder;
        Settings = new ModSettings(Path.Combine(folder, "settings.json"));
        FileData = new ModFileData(mod.Id);
        Logger = new ModLogger(mod);
        (ServerPart, Server) = ServerHub.Of(mod);
    }

    /// <summary>The player's part's line to the mod's double on the server (what it shares and says, applied here).</summary>
    public ServerLink Server { get; }

    /// <summary>The mod's server part (given to <see cref="Mod.LoadServer"/>).</summary>
    internal ModServer ServerPart { get; }

    // the mod's channel in the mods' log (Mods/mods.log, every line under the mod's id)
    internal ModLogger Logger { get; }

    /// <summary>Writes a line to Mods/mods.log under the mod's id.</summary>
    public void Log(string message) => Logger.Info(message);

    /// <summary>A warning in the mods' log (shown on the loading screen while the mods load).</summary>
    public void LogWarning(string message) => Logger.Warning(message);

    /// <summary>An error in the mods' log, with the exception's stack if given (shown on the loading screen while the mods load).</summary>
    public void LogError(string message, Exception exception = null) => Logger.Error(message, exception);

    /// <summary>
    /// What the mod is doing now, shown under its name on the loading screen ("Building the rooms", "Music"...)
    /// while it loads; <paramref name="done"/> of <paramref name="total"/> moves its part of the progress bar.
    /// </summary>
    public void Progress(string step, int done = 0, int total = 0) => ModLoading.Report(Mod, step, done, total);

    /// <summary>Full path of a file of the mod's folder.</summary>
    public string PathOf(string relativePath) => Path.Combine(Folder, relativePath);

    /// <summary>Loads a PNG of the mod's folder, cut in frames of frameWidth x frameHeight (0 = whole picture).</summary>
    public ModImage LoadImage(string relativePath, int frameWidth = 0, int frameHeight = 0) =>
        ModImage.Load(PathOf(relativePath), frameWidth, frameHeight);

    /// <summary>Registers a new kind of sprite; put sprites of it with its <see cref="ModSpriteType.Spawn"/>.</summary>
    public T RegisterSprite<T>(T type) where T : ModSpriteType
    {
        ModSpriteRunner.Instance.Register(Mod, type);
        return type;
    }

    /// <summary>Creates a new overworld of the mod (see <see cref="ModWorld"/>).</summary>
    public ModWorld CreateWorld(string id) => ModWorldRegistry.Instance.Create(Mod, id);

    /// <summary>Creates a dungeon of the mod with its own keys, big key, map and compass (see <see cref="ModDungeon"/>).</summary>
    public ModDungeon CreateDungeon(string id) => DungeonRegistry.Instance.Create(Mod, id);

    /// <summary>Registers a new item for Link's item menu; give it with <see cref="ModItemRegistry.Give"/>.</summary>
    public T RegisterItem<T>(T item) where T : ModItemType
    {
        ModItemRegistry.Instance.Register(Mod, item);
        return item;
    }

    /// <summary>
    /// Adds an entry to the mod's page (the options' MODS tab, title screen and in game). Choosing it pauses the
    /// game and shows the screen <paramref name="open"/> returns, until that screen closes itself.
    /// </summary>
    public void AddMenu(string label, Func<ModScreen> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        Menus.Add(new ModMenuEntry(Mod, label, open, null, null));
    }

    /// <summary>A line on the mod's page (Options > Mods > the mod) opening an HD screen the mod draws itself.</summary>
    public void AddMenu(string label, Func<ModHdScreen> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        Menus.Add(new ModMenuEntry(Mod, label, null, open, null));
    }

    /// <summary>
    /// A line on the mod's page (Options > Mods > the mod) opening a menu the mod describes (switches, choices,
    /// sliders, buttons, submenus...) and the engine draws and runs (see <see cref="ModMenu"/>). Built each time it opens.
    /// </summary>
    public void AddMenu(string label, Func<ModMenu> build)
    {
        ArgumentNullException.ThrowIfNull(build);
        Menus.Add(new ModMenuEntry(Mod, label, null, null, build));
    }

    internal readonly List<ModMenuEntry> StartupScreens = new();

    /// <summary>
    /// A screen in the game's startup: once every mod is loaded, before the title screen, the game waits until it
    /// closes (the mods' startup screens come one after the other, in load order). For what must be chosen before
    /// playing (a mode, a seed, a difficulty) and then holds for the whole run.
    /// </summary>
    public void AddStartupScreen(Func<ModHdScreen> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        StartupScreens.Add(new ModMenuEntry(Mod, "startup", null, open, null));
    }

    /// <summary>Same as <see cref="AddStartupScreen(Func{ModHdScreen})"/> with a menu the mod describes (Back closes it).</summary>
    public void AddStartupScreen(Func<ModMenu> build)
    {
        ArgumentNullException.ThrowIfNull(build);
        StartupScreens.Add(new ModMenuEntry(Mod, "startup", null, null, build));
    }
}

/// <summary>An entry of a mod's page: a retro screen (Open), an HD one the mod draws (OpenHd), or a described menu (Build).</summary>
internal sealed record ModMenuEntry(Mod Mod, string Label, Func<ModScreen> Open, Func<ModHdScreen> OpenHd, Func<ModMenu> Build);

/// <summary>Named values (anything System.Text.Json can write: numbers, strings, lists, simple classes - their
/// public properties and their public fields).</summary>
public abstract class ModValues
{
    private protected readonly Dictionary<string, JsonElement> Values = new();
    internal static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    /// <summary>The value under <paramref name="key"/>, or <paramref name="fallback"/>.</summary>
    public T Get<T>(string key, T fallback = default)
    {
        if (!Values.TryGetValue(key, out var e))
            return fallback;
        try { return e.Deserialize<T>(Json); }
        catch (JsonException) { return fallback; }
    }

    /// <summary>Keeps a value under a key.</summary>
    public void Set<T>(string key, T value)
    {
        Values[key] = JsonSerializer.SerializeToElement(value, Json);
        Changed();
    }

    /// <summary>A value is kept under that key.</summary>
    public bool Has(string key) => Values.ContainsKey(key);

    /// <summary>Nothing stored.</summary>
    internal bool IsEmpty => Values.Count == 0;

    /// <summary>Forgets the value under that key.</summary>
    public void Remove(string key)
    {
        if (Values.Remove(key))
            Changed();
    }

    private protected abstract void Changed();

    private protected void Read(string path)
    {
        Values.Clear();
        try
        {
            if (File.Exists(path))
                foreach (var kv in JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(path)))
                    Values[kv.Key] = kv.Value;
        }
        catch (Exception ex) when (ex is IOException or JsonException) { }
    }

    private protected void Write(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonSerializer.Serialize(Values, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (IOException) { }
    }
}

/// <summary>A mod's settings, in its folder (settings.json); written at once when changed.</summary>
public sealed class ModSettings : ModValues
{
    private readonly string _path;
    internal ModSettings(string path) { _path = path; Read(path); }
    private protected override void Changed() => Write(_path);
}

/// <summary>A mod's data for the game file played (saves/mods/ModId/fileN.json), written when the game saves it.</summary>
public sealed class ModFileData : ModValues
{
    private readonly string _modId;
    internal ModFileData(string modId) { _modId = modId; }

    internal string Id => _modId;

    /// <summary>Game file played (1-3), 0 before one is picked.</summary>
    public int File { get; private set; }

    private string PathOf(int file) =>
        Path.Combine(Triforge.ZeldaGame.GameFolders.Saves, "mods", _modId, $"file{file}.json");

    private protected override void Changed() { }   // written with the game file

    /// <summary>The game file played was just named (a new game), not loaded from its save.</summary>
    public bool IsNewFile { get; private set; }

    /// <summary>
    /// The version of this mod the game file played was last saved with ("1.2.0"), null when unknown (a new file, a
    /// file saved before this was recorded, or by a game without the mod): to convert the data an older version kept.
    /// </summary>
    public string SavedVersion => ModLoader.CoreFileData.Get<System.Collections.Generic.List<SaveMods.Used>>("Mods")
        ?.Find(u => string.Equals(u.Id, _modId, StringComparison.OrdinalIgnoreCase))?.Version;

    internal void Open(int file, bool newFile)
    {
        File = file;
        IsNewFile = newFile;
        if (newFile)
            Values.Clear();
        else
            Read(PathOf(file));
    }

    internal void Save(int file)
    {
        if (file >= 1 && file <= 3 && !Triforge.ZeldaGame.ZeldaRtl.ForeignGame)   // (a replay, another player's game: not the player's)
            Write(PathOf(file));
    }

    /// <summary>
    /// Writes the mod's data of the game file played now, without waiting for the game to save it: for a choice
    /// that is not progress (a look, a preference of that file). All the mod's values of the file are written.
    /// </summary>
    public void Save() => Save(File);

    /// <summary>
    /// The value under <paramref name="key"/> of game file 1-3 as last written (by the game saving it, or
    /// <see cref="Save()"/>), or <paramref name="fallback"/>: to show something of each file on the file select.
    /// </summary>
    public T GetOf<T>(int file, string key, T fallback = default)
    {
        if (file < 1 || file > 3)
            return fallback;
        try
        {
            string path = PathOf(file);
            if (!System.IO.File.Exists(path))
                return fallback;
            var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(System.IO.File.ReadAllText(path));
            return values != null && values.TryGetValue(key, out var e) ? e.Deserialize<T>(ModValues.Json) : fallback;
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException) { return fallback; }
    }

    // The file select copied a game file: its data goes with it (or the target's goes, the source having none).
    internal void CopyFile(int from, int to)
    {
        try
        {
            if (System.IO.File.Exists(PathOf(from)))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathOf(to)));
                System.IO.File.Copy(PathOf(from), PathOf(to), true);
            }
            else
                System.IO.File.Delete(PathOf(to));
        }
        catch (IOException) { }
    }

    // The file select erased a game file: its data goes too.
    internal void EraseFile(int file)
    {
        try { System.IO.File.Delete(PathOf(file)); }
        catch (IOException) { }
    }

    // A save state keeps the data as it was at that moment (saved to its file or not).
    internal Dictionary<string, JsonElement> Export() => new(Values);

    internal void Import(int file, Dictionary<string, JsonElement> values)
    {
        File = file;
        IsNewFile = false;
        Values.Clear();
        foreach (var kv in values)
            Values[kv.Key] = kv.Value;
    }
}
