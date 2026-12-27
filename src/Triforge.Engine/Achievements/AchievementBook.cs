using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Achievements;

/// <summary>
/// The achievements: every one known (the game's own set, the mods'), and the game file being played's: each game file
/// has its own (saves/fileN.achievements.json), copied and erased with it on the file select. A game file's option
/// (<see cref="GameFileOptions.Achievements"/>) turns them off. The game's own read the game's memory after each frame
/// and never change it.
/// </summary>
public static class AchievementBook
{
    private static readonly List<Achievement> s_all = new();
    private static readonly Dictionary<string, Achievement> s_byId = new();
    private static int s_file;            // the game file whose achievements are loaded (0: none)
    private static bool s_primed;         // the game's own were read once since the file opened
    private static int s_sinceOpen;       // game frames played since the file opened
    private static int s_foundQuiet;      // achievements found already done since it opened (one card says how many)
    private static bool s_stateLoaded;    // a state was loaded: the session is not clean, whichever file it opens
    private const int FoundWindow = 120;  // the first two seconds of a file: what unlocks then was already done
    private static bool s_unclean;        // a state loaded, the turbo or the debug mode since the file opened
    private static bool s_gameSetAdded;
    private static int s_lastModule = -1;

    private static int s_sinceSaved;

    /// <summary>
    /// The game file's play, counted by the achievements (the original game counts none): its time in game frames
    /// (60 a second, whatever the speed), its Game Overs, and whether they were counted from its start (a game file
    /// begun before the achievements were there has no known past: the timed and deathless ones cannot be earned).
    /// </summary>
    public sealed class PlayStats
    {
        public long Frames { get; set; }
        public int GameOvers { get; set; }
        public bool FromStart { get; set; }
        public bool Known { get; set; }
        /// <summary>Where Link was last (GamePlaces: a dungeon or a region of the world), shown by the launcher.</summary>
        public string Place { get; set; }
    }

    /// <summary>The game file's play (see <see cref="PlayStats"/>).</summary>
    public static PlayStats Stats { get; private set; } = new();

    /// <summary>
    /// An achievement unlocked in the game file played. <c>quiet</c>: found already done when the file opened (its
    /// progress before the achievements were there), shown as a count rather than one card each.
    /// </summary>
    public static event Action<Achievement, bool> Unlocked;

    /// <summary>Several found already done when a game file opened (their count).</summary>
    public static event Action<int> FoundDone;

    /// <summary>Every achievement known: the game's own set first, then the mods' in the order they came.</summary>
    public static IReadOnlyList<Achievement> All
    {
        get
        {
            AddGameSet();
            return s_all;
        }
    }

    /// <summary>The one with that id ("game.sword", "mymod.boss"), else null.</summary>
    public static Achievement Get(string id)
    {
        AddGameSet();
        return id != null && s_byId.TryGetValue(id, out var a) ? a : null;
    }

    // ------------------------------------------------------------------ sounds

    /// <summary>What plays when a card shows, for those with no sound of their own nor of their mod: the game's
    /// "game file chosen" (channel 1, 0x2C).</summary>
    public static UnlockSound DefaultSound { get; set; } = UnlockSound.GameEffect(0x2c, channel: 1);

    /// <summary>A mod's sound for its achievements with none of their own (by the mod's id).</summary>
    public static readonly Dictionary<string, UnlockSound> SourceSounds = new();

    /// <summary>What plays when its card shows (its own, else its mod's, else the default); the "found already done"
    /// card (null) has the default.</summary>
    public static UnlockSound SoundOf(Achievement a) =>
        a?.Sound ?? (a != null && SourceSounds.TryGetValue(a.Source, out var s) ? s : null) ?? DefaultSound ?? UnlockSound.None;

    /// <summary>The game file played has its achievements on (a file opened, its option on).</summary>
    public static bool Active => s_file != 0 && SettingsStore.CurrentFile == s_file && SettingsStore.Current.Achievements
                                 && !ZeldaRtl.ForeignGame;   // a replay, another player's game: not this file's

    /// <summary>The game file whose achievements are loaded (0: none).</summary>
    public static int File => s_file;

    /// <summary>A new achievement (a mod's): known from now on, with the game file's progress if it has some.</summary>
    public static Achievement Add(Achievement a)
    {
        ArgumentNullException.ThrowIfNull(a);
        AddGameSet();
        if (s_byId.ContainsKey(a.Id))
            throw new ArgumentException($"an achievement {a.Id} is already there", nameof(a));
        s_all.Add(a);
        s_byId[a.Id] = a;
        if (s_file != 0 && s_saved.TryGetValue(a.Id, out var r))
            Apply(a, r);
        return a;
    }

    private static void AddGameSet()
    {
        if (s_gameSetAdded)
            return;
        s_gameSetAdded = true;
        foreach (var a in GameAchievements.Make())
        {
            s_all.Add(a);
            s_byId[a.Id] = a;
        }
    }

    // ------------------------------------------------------------------ unlocking

    /// <summary>Unlocks it in the game file played (nothing when the achievements are off or it already is).</summary>
    public static bool Unlock(Achievement a) => Unlock(a, quiet: s_sinceOpen < FoundWindow);   // (a mod's, read from its saved progress as the file opens: found already done)

    /// <summary>Its progress in the game file played (clamped to its goal; reaching the goal unlocks it).</summary>
    public static void SetProgress(Achievement a, int progress)
    {
        ArgumentNullException.ThrowIfNull(a);
        if (!Active || a.IsUnlocked || a.Goal <= 0)
            return;
        progress = Math.Clamp(progress, 0, a.Goal);
        if (progress == a.Progress)
            return;
        a.Progress = progress;
        if (progress >= a.Goal)
            Unlock(a, quiet: s_sinceOpen < FoundWindow);
        else
            Save();
    }

    private static bool Unlock(Achievement a, bool quiet)
    {
        ArgumentNullException.ThrowIfNull(a);
        if (!Active || a.IsUnlocked)
            return false;
        if (a.Goal > 0)
            a.Progress = a.Goal;
        a.UnlockedAt = DateTime.Now;
        a.Clean = !s_unclean && !quiet;
        if (quiet)
            s_foundQuiet++;
        Save();
        GameLog.Log($"achievement: {a.Id} unlocked{(quiet ? " (found done)" : "")}{(a.Clean ? "" : " (not clean)")}");
        Unlocked?.Invoke(a, quiet);
        return true;
    }

    /// <summary>
    /// Something that makes the achievements of this session not clean (a state loaded, the turbo, the debug mode):
    /// those unlocked from now on until the game file is opened again say so.
    /// </summary>
    public static void MarkUnclean(string why)
    {
        if (s_unclean || s_file == 0)
            return;   // (a state loaded: see StateLoaded)
        s_unclean = true;
        GameLog.Log($"achievement: not clean from now on ({why})");
    }

    /// <summary>A state was loaded (a save state, a replay): the session is not clean, also when the state opens a game file.</summary>
    public static void StateLoaded()
    {
        s_stateLoaded = true;
        MarkUnclean("a state loaded");
    }

    /// <summary>Whether the session is clean, to put back after a game that was not the player's (the speed test's): his own was not touched.</summary>
    internal static (bool Unclean, bool StateLoaded) Cleanness
    {
        get => (s_unclean, s_stateLoaded);
        set => (s_unclean, s_stateLoaded) = value;
    }

    /// <summary>After each game frame: the game file opened or left, the game's own read from the game's memory.</summary>
    public static void AfterFrame()
    {
        WriteOut();   // (the last frame's changes)
        if (!s_catalogWritten)
            WriteCatalog();   // the first frame played: the mods are loaded, the whole set known
        int file = SettingsStore.CurrentFile;
        if (file != s_file)
            Open(file);
        if (s_file == 0 || ZeldaRtl.ForeignGame)
            return;   // (another's game: not this file's time played)
        if (DebugMode.IsOn)
            MarkUnclean("debug mode");
        int module = Ram.main_module_index;
        if (module <= 0x05 || module == 0x14)
            return;   // the title, the file select, a file loading, the attract mode: the memory is not the file's yet
        // the game file's time played: counted whether its achievements are on or not
        if (!Stats.Known)
        {
            // first seen: a game file just begun (no story step, no sword, the first three hearts) is counted from its start
            Stats.Known = true;
            Stats.FromStart = Ram.sram_progress_indicator == 0 && Ram.link_sword_type == 0 && Ram.link_health_capacity == 24;
            Save();
        }
        if (!InPauseMenu(module))
        {
            // the game's own time: every frame the game runs counts, so the fast forward (x2, the turbo) makes it go as
            // fast as the game (the game's own pause menus count no time, as the engine's pause runs no frame)
            Stats.Frames++;
        }
        if (module == 0x12 && s_lastModule != 0x12)
            Stats.GameOvers++;
        s_lastModule = module;
        if (GamePlaces.Current() is { } place && place != Stats.Place)
        {
            Stats.Place = place;
            Save();   // the place kept as it changes
        }
        if (++s_sinceSaved >= 3600)
            Save();   // the time kept once a minute (and with each change)
        if (!Active)
            return;   // the game file's achievements turned off
        AddGameSet();
        bool quiet = !s_primed;
        int found = 0;
        foreach (var a in s_all)
        {
            if (a.IsUnlocked || a.Source != Achievement.GameSource)
                continue;
            if (a.Tally != null && a.Goal > 0)
            {
                int add = a.Tally();   // (its first call takes its start: nothing counted)
                if (add > 0 && !quiet)
                {
                    if (a.Progress + add >= a.Goal)
                        Unlock(a, false);
                    else
                    {
                        a.Progress += add;
                        Save();
                    }
                }
            }
            else if (a.Measure != null && a.Goal > 0)
            {
                int p = Math.Clamp(a.Measure(), 0, a.Goal);
                if (p != a.Progress && p < a.Goal)
                {
                    a.Progress = p;
                    if (!quiet)
                        Save();
                }
                if (p >= a.Goal && Unlock(a, quiet))
                    found++;
            }
            else if (a.Condition != null && a.Condition() && Unlock(a, quiet))
                found++;
        }
        if (quiet)
            s_primed = true;
        if (++s_sinceOpen == FoundWindow && s_foundQuiet > 0)
            FoundDone?.Invoke(s_foundQuiet);   // the game's and the mods' found already done: one card
    }

    // The game's menus that pause it (module 0x0E: the item menu 1, the dungeon's map 3, the world map 7, the flute's
    // places 10, Save and Continue 11); a text box (2) and the rest count.
    private static bool InPauseMenu(int module) => module == 0x0e && Ram.submodule_index is 1 or 3 or 7 or 10 or 11;

    /// <summary>
    /// A game file's time played (game frames) and whether it is counted from its start, -1 when nothing was counted for
    /// it (an empty game file, or never played with the achievements on). The game file played: its time now.
    /// </summary>
    public static (long Frames, bool FromStart) PlayTimeOf(int file)
    {
        if (file is < 1 or > 3)
            return (-1, false);
        if (file == s_file)
            return Stats.Known ? (Stats.Frames, Stats.FromStart) : (-1, false);   // the game file played: never read again
        var (_, stats) = Read(file);
        return stats.Known ? (stats.Frames, stats.FromStart) : (-1, false);
    }

    /// <summary>The game file's achievements and time played written now (the game closing, the game file saved).</summary>
    public static void Flush()
    {
        Save();
        WriteOut();
        s_writing.Wait();
        WriteCatalog();
    }

    private static bool s_catalogWritten;

    /// <summary>
    /// Every achievement known in this run (the game's own set and the loaded mods'), for the launcher: the profile's
    /// saves/achievements.json (id, source, name, description, hidden, goal). The unlocks stay each game file's.
    /// </summary>
    public static void WriteCatalog()
    {
        s_catalogWritten = true;
        if (s_all.Count == 0)
            return;   // a run that loaded none (the launcher's quick runs: a profile's options read or written) keeps the last one
        try
        {
            string path = System.IO.Path.Combine(Triforge.ZeldaGame.GameFolders.Saves, "achievements.json");
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            var list = s_all.Select(a => new { id = a.Id, source = a.Source, name = a.Name, description = a.Description, hidden = a.Hidden, goal = a.Goal }).ToList();
            System.IO.File.WriteAllText(path, JsonSerializer.Serialize(new { achievements = list }, s_json));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GameLog.LogError($"achievements: catalogue: {ex.Message}");
        }
    }

    /// <summary>A time in game frames as "h:mm:ss" (60 frames a second).</summary>
    public static string FormatTime(long frames)
    {
        long s = Math.Max(0, frames) / 60;
        return $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}";
    }

    // ------------------------------------------------------------------ the game files' achievements

    private sealed record Record(DateTime? At, int Progress, bool Clean);
    private static Dictionary<string, Record> s_saved = new();

    /// <summary>A game file's achievements file (saves/fileN.achievements.json).</summary>
    public static string PathOf(int file) => System.IO.Path.Combine(Triforge.ZeldaGame.GameFolders.Saves, $"file{file}.achievements.json");

    // The game file played changed (opened, left, another one): its achievements loaded, the session clean again.
    private static void Open(int file)
    {
        AddGameSet();
        if (s_file != 0 && file != s_file)
        {
            Save();   // the time played in the game file left
            WriteOut();
        }
        s_file = file;
        s_primed = false;
        s_unclean = s_stateLoaded && file != 0;   // (a state that opened this file)
        if (file != 0)
            s_stateLoaded = false;
        s_sinceOpen = 0;
        s_foundQuiet = 0;
        s_lastModule = -1;
        foreach (var a in s_all)
            a.Forget();
        (s_saved, Stats) = file != 0 ? Read(file) : (new(), new PlayStats());
        foreach (var a in s_all)
            if (s_saved.TryGetValue(a.Id, out var r))
                Apply(a, r);
    }

    private static void Apply(Achievement a, Record r)
    {
        a.UnlockedAt = r.At;
        a.Progress = r.At != null && a.Goal > 0 ? a.Goal : Math.Max(0, r.Progress);
        a.Clean = r.Clean;
    }

    /// <summary>The file select copied a game file: its achievements go with it.</summary>
    public static void CopyFile(int from, int to)
    {
        if (from is < 1 or > 3 || to is < 1 or > 3)
            return;
        WriteOut();
        s_writing.Wait();
        try
        {
            if (System.IO.File.Exists(PathOf(from)))
                System.IO.File.Copy(PathOf(from), PathOf(to), overwrite: true);
            else if (System.IO.File.Exists(PathOf(to)))
                System.IO.File.Delete(PathOf(to));
        }
        catch (IOException ex) { GameLog.LogError($"achievements: {ex.Message}"); }
        if (to == s_file)
            Open(s_file);
    }

    /// <summary>The file select erased a game file: its achievements go with it.</summary>
    public static void EraseFile(int file)
    {
        if (file is < 1 or > 3)
            return;
        s_dirty &= file != s_file;
        s_writing.Wait();
        try { System.IO.File.Delete(PathOf(file)); }
        catch (IOException ex) { GameLog.LogError($"achievements: {ex.Message}"); }
        if (file == s_file)
            Open(s_file);
    }

    // The file: { "Stats": {...}, "Achievements": { id: record } } (the first version: the records alone).
    private sealed class FileData
    {
        public PlayStats Stats { get; set; }
        public Dictionary<string, Record> Achievements { get; set; }
    }

    private static (Dictionary<string, Record>, PlayStats) Read(int file)
    {
        s_writing.Wait();
        try
        {
            string path = PathOf(file);
            if (!System.IO.File.Exists(path))
                return (new(), new PlayStats());
            string text = System.IO.File.ReadAllText(path);
            using (var doc = JsonDocument.Parse(text))
                if (!doc.RootElement.TryGetProperty(nameof(FileData.Achievements), out _))
                    return (JsonSerializer.Deserialize<Dictionary<string, Record>>(text) ?? new(), new PlayStats());
            var d = JsonSerializer.Deserialize<FileData>(text);
            return (d?.Achievements ?? new(), d?.Stats ?? new PlayStats());
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            GameLog.LogError($"achievements: file {file}: {ex.Message}");
            return (new(), new PlayStats());
        }
    }

    private static readonly JsonSerializerOptions s_json = new() { WriteIndented = true };
    private static bool s_dirty;                           // noted by Save, not written yet
    private static Task s_writing = Task.CompletedTask;    // the files being written, one after the other

    // What Save noted, written beside the game: several changes come in one frame (a moment of a mod's journal: its
    // page, two counts, its achievement), and making and writing the file each time held that frame up.
    private static void WriteOut()
    {
        if (!s_dirty || s_file == 0)
            return;
        s_dirty = false;
        string path = PathOf(s_file);
        int file = s_file;
        var data = new FileData
        {
            Stats = new PlayStats { Frames = Stats.Frames, GameOvers = Stats.GameOvers, FromStart = Stats.FromStart, Known = Stats.Known, Place = Stats.Place },
            Achievements = new Dictionary<string, Record>(s_saved),
        };
        s_writing = s_writing.ContinueWith(_ =>
        {
            try
            {
                data.Achievements = data.Achievements.OrderBy(kv => kv.Key, StringComparer.Ordinal).ToDictionary(kv => kv.Key, kv => kv.Value);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                System.IO.File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(data, s_json));
                System.IO.File.Move(path + ".tmp", path, overwrite: true);   // (never half a file)
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                GameLog.LogError($"achievements: file {file}: {ex.Message}");
            }
        }, TaskScheduler.Default);
    }

    // The game file's achievements to write: those known now, and those of mods not loaded this time kept as they were.
    private static void Save()
    {
        if (s_file == 0)
            return;
        foreach (var a in s_all)
            if (a.IsUnlocked || a.Progress > 0)
                s_saved[a.Id] = new Record(a.UnlockedAt, a.Progress, a.Clean);
            else
                s_saved.Remove(a.Id);
        // the game's own set is always loaded: an id of it no longer there is forgotten (a mod's waits for its mod)
        foreach (var id in s_saved.Keys.Where(id => id.StartsWith(Achievement.GameSource + ".", StringComparison.Ordinal) && !s_byId.ContainsKey(id)).ToList())
            s_saved.Remove(id);
        s_sinceSaved = 0;
        s_dirty = true;
    }

    /// <summary>
    /// What the game file holds of achievements no mod of this run knows (a mod not loaded): id, when, kept as they were.
    /// </summary>
    public static IEnumerable<(string Id, DateTime? At)> Unknown =>
        s_saved.Where(kv => !s_byId.ContainsKey(kv.Key)).Select(kv => (kv.Key, kv.Value.At));
}
