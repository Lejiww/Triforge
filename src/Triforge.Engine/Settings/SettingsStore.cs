using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Triforge.Diagnostics;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Settings;

/// <summary>
/// The engine's settings and the game files' options, kept in JSON in the profile played (GameFolders): settings.json (general,
/// applied at every start) and saves/file1.json ... file3.json (each game file's options, beside sram.dat). The game
/// reads them through its own config (<see cref="ConfigTranslation"/>): the general settings at start, a game
/// file's options when it is played, the new games' defaults while none is.
/// </summary>
public static class SettingsStore
{
    private static readonly JsonSerializerOptions s_json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static readonly GameFileOptions[] s_files = new GameFileOptions[4];

    /// <summary>The folder settings.json is in: the profile's (GameFolders; the game's own for the tools).</summary>
    public static string Folder => GameFolders.Profile;

    public static string SettingsPath => Path.Combine(Folder, "settings.json");
    public static string FilePath(int file) => Path.Combine(GameFolders.Saves, $"file{file}.json");   // the profile's

    /// <summary>The general settings.</summary>
    public static EngineSettings General { get; private set; } = new();

    /// <summary>The game file being played (1-3), 0 while none is (title, file select).</summary>
    public static int CurrentFile { get; private set; }

    /// <summary>The options in effect: the game file's being played, else the new games' defaults.</summary>
    public static GameFileOptions Current => Imposed ?? (CurrentFile != 0 ? FileOptions(CurrentFile) : General.NewGameDefaults);

    /// <summary>Another player's options, in effect instead while his game is played here (a bug report); never written. Null: none.</summary>
    public static GameFileOptions Imposed { get; private set; }

    /// <summary>Those options in effect from now on (null: the player's own again).</summary>
    public static void Impose(GameFileOptions options)
    {
        Imposed = options;
        ApplyCurrent();
    }

    /// <summary>Raised after options were applied to the game while it runs (a game file opened or closed).</summary>
    public static event Action Applied;

    /// <summary>At start: settings.json read (the defaults when there is none), the game's config made from it.</summary>
    public static void Load()
    {
        General = Read<EngineSettings>(SettingsPath) ?? new EngineSettings();
        Array.Clear(s_files);
        CurrentFile = 0;
        Config.Load(Lines(atStart: true));
    }

    /// <summary>A setting changed in the menu: the game's config follows (all but the start-only ones).</summary>
    public static void ApplyLive() => Config.Apply(Lines(atStart: false));

    private static EngineSettings s_own;   // the player's, while others are tried (Try)

    /// <summary>A copy of the player's settings, to change and <see cref="Try"/>.</summary>
    internal static EngineSettings CopyOfOwn() => JsonSerializer.Deserialize<EngineSettings>(JsonSerializer.Serialize(s_own ?? General, s_json), s_json);

    /// <summary>
    /// The game plays with other settings for a while (the speed test's), null: with the player's again. They are never
    /// written: a program stopped meanwhile starts with the player's own.
    /// </summary>
    internal static void Try(EngineSettings settings)
    {
        s_own ??= General;
        General = settings ?? s_own;
        if (settings == null)
            s_own = null;
        ApplyLive();
    }

    /// <summary>settings.json and the game file's options being played written.</summary>
    public static void Save()
    {
        Write(SettingsPath, s_own ?? General);
        SaveFileOptions();
    }

    /// <summary>The options of the game file being played written.</summary>
    internal static void SaveFileOptions()
    {
        if (CurrentFile != 0)
            Write(FilePath(CurrentFile), FileOptions(CurrentFile));
    }

    /// <summary>A game file's options (its file, else the new games' defaults it starts with).</summary>
    public static GameFileOptions FileOptions(int file)
    {
        if (file is < 1 or > 3)
            throw new ArgumentOutOfRangeException(nameof(file));
        return s_files[file] ??= Read<GameFileOptions>(FilePath(file)) ?? General.NewGameDefaults.Copy();
    }

    /// <summary>A game file is played: its options apply (a new one starts with the defaults, written at once).</summary>
    public static void OpenFile(int file, bool isNew)
    {
        if (file is < 1 or > 3)
            return;
        if (isNew)
        {
            s_files[file] = General.NewGameDefaults.Copy();
            Write(FilePath(file), s_files[file]);
        }
        CurrentFile = file;
        ApplyCurrent();
    }

    /// <summary>Back to the title: no game file is played.</summary>
    public static void CloseFile()
    {
        if (CurrentFile == 0)
            return;
        CurrentFile = 0;
        ApplyCurrent();
    }

    /// <summary>The file select copied a game file: its options go with it.</summary>
    public static void CopyFile(int from, int to)
    {
        if (from is < 1 or > 3 || to is < 1 or > 3)
            return;
        s_files[to] = FileOptions(from).Copy();
        Write(FilePath(to), s_files[to]);
    }

    /// <summary>The file select erased a game file: its options go with it.</summary>
    public static void EraseFile(int file)
    {
        if (file is < 1 or > 3)
            return;
        s_files[file] = null;
        try { File.Delete(FilePath(file)); }
        catch (IOException ex) { GameLog.LogError($"settings: {ex.Message}"); }
    }

    private static void ApplyCurrent()
    {
        Config.Apply(ConfigTranslation.GameFile(Current));
        Applied?.Invoke();
    }

    private static System.Collections.Generic.IEnumerable<(string, string, string)> Lines(bool atStart)
    {
        foreach (var l in ConfigTranslation.General(General, atStart))
            yield return l;
        foreach (var l in ConfigTranslation.GameFile(Current))
            yield return l;
    }

    private static T Read<T>(string path) where T : class
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), s_json) : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or NotSupportedException)
        {
            GameLog.LogError($"settings: {Path.GetFileName(path)} unreadable ({ex.Message}), defaults used");
            return null;
        }
    }

    private static void Write<T>(string path, T value)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonSerializer.Serialize(value, s_json));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GameLog.LogError($"settings: cannot write {Path.GetFileName(path)}: {ex.Message}");
        }
    }
}
