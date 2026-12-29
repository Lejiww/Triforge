using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>A mod as a game played together sees it: its id, its version and its code.</summary>
public sealed record ModPrint(string Id, string Name, string Version, string Code);

/// <summary>
/// What two games must share to play the same frames (a replay, a network game): the game's code, the game data
/// (the player's ROM and what the editor changed in it), the game's options that change play, the mods with their
/// versions. <see cref="Differences"/> says what is not the same, in words for the player.
/// </summary>
public sealed class SessionFingerprint
{
    /// <summary>The game's code (its assemblies' hash).</summary>
    public string Code { get; init; }
    /// <summary>The game data's language (the ROM's version).</summary>
    public string Language { get; init; }
    /// <summary>The game data's hash (the data and every file beside it).</summary>
    public string GameData { get; init; }
    /// <summary>The game's features of the options (Features0), and the original game alone or with the engine's additions.</summary>
    public uint Features { get; init; }
    public bool OriginalGame { get; init; }
    /// <summary>
    /// How far the picture reaches past the SNES screen (the wide view's extra columns each side, the taller screen's
    /// lines, the wide camera): the port's wide view keeps the enemies there awake, so it changes play.
    /// </summary>
    public int ViewSides { get; init; }
    public int ViewBottom { get; init; }
    public bool WideCamera { get; init; }
    /// <summary>The options of the game file played, hashed.</summary>
    public string FileOptions { get; init; }
    public List<ModPrint> Mods { get; init; } = new();

    /// <summary>The mods loaded, given by the modding layer once they are.</summary>
    public static Func<IEnumerable<ModPrint>> ModsProvider { get; set; }

    /// <summary>This game, now.</summary>
    public static SessionFingerprint Current() => new()
    {
        Code = CodeHash(),
        Language = VersionTables.Language ?? "",
        GameData = DataHash(),
        Features = ZeldaRtl.g_wanted_zelda_features,
        OriginalGame = !GameHost.PortAdditions,
        ViewSides = ZeldaRtl.Env.ppu?.ownLeftRight ?? 0,
        ViewBottom = ZeldaRtl.Env.ppu?.ownBottomMax ?? 0,
        WideCamera = Config.Instance.WideCamera,
        FileOptions = Hash(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(Settings.SettingsStore.Current))),
        Mods = (ModsProvider?.Invoke() ?? Enumerable.Empty<ModPrint>()).OrderBy(m => m.Id, StringComparer.Ordinal).ToList(),
    };

    public string ToJson() => JsonSerializer.Serialize(this);
    public static SessionFingerprint FromJson(string json) => JsonSerializer.Deserialize<SessionFingerprint>(json);

    /// <summary>One hash of everything (equal: the same game).</summary>
    public string Hash() => Hash(Encoding.UTF8.GetBytes(ToJson()));

    /// <summary>What differs from <paramref name="other"/> (theirs), in words; empty when nothing does.</summary>
    public List<string> Differences(SessionFingerprint other, string theirs = "the other game")
    {
        var d = new List<string>();
        if (Code != other.Code)
            d.Add($"The game itself is not the same version as {theirs}'s.");
        if (Language != other.Language || GameData != other.GameData)
            d.Add(Language != other.Language
                ? $"The game data is not the same version ({Show(Language)} here, {Show(other.Language)} for {theirs})."
                : $"The game data is not the same as {theirs}'s (another ROM, or changed in the editor).");
        if (Features != other.Features || OriginalGame != other.OriginalGame)
            d.Add($"The game's options are not the same as {theirs}'s.");
        if (ViewSides != other.ViewSides || ViewBottom != other.ViewBottom || WideCamera != other.WideCamera)
            d.Add($"The picture's shape is not the same as {theirs}'s (wide or 4:3, the taller screen, the wide camera): it changes which enemies are awake.");
        if (FileOptions != other.FileOptions)
            d.Add($"The game file's options are not the same as {theirs}'s.");
        var mine = Mods.ToDictionary(m => m.Id);
        var them = other.Mods.ToDictionary(m => m.Id);
        foreach (var m in other.Mods.Where(m => !mine.ContainsKey(m.Id)))
            d.Add($"The mod {m.Name} {m.Version} is missing here.");
        foreach (var m in Mods.Where(m => !them.ContainsKey(m.Id)))
            d.Add($"The mod {m.Name} is not in {theirs}.");
        foreach (var m in Mods.Where(m => them.ContainsKey(m.Id)))
        {
            var t = them[m.Id];
            if (m.Version != t.Version)
                d.Add($"The mod {m.Name} is {m.Version} here, {t.Version} for {theirs}.");
            else if (m.Code != t.Code)
                d.Add($"The mod {m.Name} {m.Version} is not the same build as {theirs}'s.");
        }
        return d;
    }

    /// <summary>
    /// What keeps a player from joining a server (as Minecraft's): another version of the game, a mod missing, one
    /// more, or one at another version - in short lines for the player (the server's are <paramref name="other"/>).
    /// </summary>
    public List<string> ModDifferences(SessionFingerprint other)
    {
        var d = new List<string>();
        if (Code != other.Code || Hack(Language) != Hack(other.Language))
            d.Add("Another version of the game");
        var mine = Mods.ToDictionary(m => m.Id);
        var them = other.Mods.ToDictionary(m => m.Id);
        foreach (var m in other.Mods.Where(m => !mine.ContainsKey(m.Id)))
            d.Add($"Missing {m.Name} {m.Version}");
        foreach (var m in Mods.Where(m => !them.ContainsKey(m.Id)))
            d.Add($"{m.Name} is not on the server");
        foreach (var m in Mods.Where(m => them.ContainsKey(m.Id) && them[m.Id].Version != m.Version))
            d.Add($"{m.Name} {them[m.Id].Version} needed (yours {m.Version})");
        return d;
    }

    // (Parallel Worlds, Parallel Remodel: each a game of its own, whatever the mods)
    private static string Hack(string language) => language is "pw" or "pr" ? language : null;

    private static string Show(string language) => string.IsNullOrEmpty(language) ? "unknown" : language;

    private static string s_code, s_data, s_dataOf;

    private static string CodeHash()
    {
        if (s_code != null)
            return s_code;
        var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var asm in new[] { typeof(ZeldaRtl).Assembly, typeof(SessionFingerprint).Assembly }
                     .Concat(AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name is "Triforge.Api" or "Triforge")))
            if (!string.IsNullOrEmpty(asm.Location) && File.Exists(asm.Location))
                h.AppendData(File.ReadAllBytes(asm.Location));
        return s_code = Convert.ToHexString(h.GetHashAndReset())[..16];
    }

    // The game data and every file beside it (the editor's database, its pictures and sounds, another version's tables).
    private static string DataHash()
    {
        string file = GameFolders.AssetsFile;
        if (s_data != null && s_dataOf == file)
            return s_data;
        var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        string dir = Path.GetDirectoryName(file);
        var files = Directory.Exists(dir) ? Directory.GetFiles(dir, "*", SearchOption.AllDirectories) : new[] { file };
        foreach (string f in files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(f))
                continue;
            h.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(dir ?? "", f).Replace('\\', '/').ToLowerInvariant()));
            h.AppendData(File.ReadAllBytes(f));
        }
        s_dataOf = file;
        return s_data = Convert.ToHexString(h.GetHashAndReset())[..16];
    }

    /// <summary>A short hash of a file's bytes (a mod's code).</summary>
    public static string HashFile(string path) => s_files.GetOrAdd(path, static p => File.Exists(p) ? Hash(File.ReadAllBytes(p)) : "");

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> s_files = new();   // (the code loaded does not change)

    private static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data))[..16];
}
