using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Triforge.Diagnostics;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>
/// The screens of the overworld Link has been to in the game file played (0-63 the Light World, 64-127 the Dark World):
/// what the world's map shows through its clouds (the option Map fog), with or without mods. Kept beside the game file
/// (saves/fileN.places.json), written when the game saves it, copied and erased with it. Read from the game's memory
/// after each frame, never changing it.
/// </summary>
public static class ExploredPlaces
{
    private static readonly bool[] s_seen = new bool[128];
    private static int s_file;        // the game file they are of (0: none yet)
    private static int s_opened;      // opened since the last frame's end: once a load, whoever asks first
    private static int s_area = -1;   // the area Link was in last
    private static bool s_recover;    // a file played before its places were kept: found again once it plays

    /// <summary>Link has been to this screen (a large area counts for its four).</summary>
    public static bool Has(int screen) => (uint)screen < 128 && s_seen[screen];

    /// <summary>Counts the area of a screen as seen: a large one's four screens. Past the overworld (0x80 on): nothing.</summary>
    public static void Explore(int screen)
    {
        if ((uint)screen >= 128)
            return;
        s_area = screen;
        int head = Overworld.GameAreaHead(screen & 0x3f), world = screen & 0x40;
        s_seen[world | head] = true;
        if (Assets.GetAssetU8(Assets.kOverworldMapIsSmall_idx, head) == 0 && (head & 7) != 7 && head < 56)
            s_seen[world | head + 1] = s_seen[world | head + 8] = s_seen[world | head + 9] = true;
    }

    /// <summary>Forgets every place (as a new game file).</summary>
    public static void Forget() => Array.Clear(s_seen);

    /// <summary>The screens seen (kept in a state of the game).</summary>
    public static int[] All
    {
        get => Enumerable.Range(0, 128).Where(i => s_seen[i]).ToArray();
        set
        {
            Forget();
            foreach (int i in value ?? Array.Empty<int>())
                if ((uint)i < 128)
                    s_seen[i] = true;
            s_recover = false;
        }
    }

    // ---- the game file

    /// <summary>A game file's places (saves/fileN.places.json).</summary>
    public static string PathOf(int file) => Path.Combine(GameFolders.Saves, $"file{file}.places.json");

    /// <summary>
    /// A game file is loaded from the file select (<paramref name="isNew"/>: just named): its places. The mods' hooks see
    /// it before the engine does, for a mod that asks at once: the second call of the same frame changes nothing.
    /// </summary>
    public static void Open(int file, bool isNew)
    {
        if (file is < 1 or > 3 || s_opened == file)
            return;
        s_opened = s_file = file;
        s_area = -1;
        All = null;
        if (isNew)
        {
            if (!ZeldaRtl.ForeignGame)
                Write(file);   // (none: a file of that number played before is not taken for this one)
            return;
        }
        if (Read(PathOf(file), null) is { } own)
            All = own;
        else if (Read(Path.Combine(GameFolders.Saves, "mods", "Triforge", $"file{file}.json"), "Overworld.Explored") is { } mods)
            All = mods;   // (up to 1.0.4 they were counted with a mod on only, and kept with the mods' data)
        else
            s_recover = true;
    }

    /// <summary>A state was loaded: the places of the game file it holds, when it is another one.</summary>
    public static void StateLoaded(int file)
    {
        if (file != s_file)
            Open(file, false);
    }

    /// <summary>After each game frame: the area Link is in.</summary>
    public static void AfterFrame()
    {
        s_opened = 0;
        int module = Ram.main_module_index;
        if (module is not (0x07 or 0x09 or 0x0b or 0x0e))
            return;
        if (s_recover)
            Recover();
        if (module is 0x09 or 0x0b && Ram.player_is_indoors == 0 && GameHost.InModWorld == null && Ram.overworld_area_index != s_area)
            Explore(Ram.overworld_area_index);
    }

    // A game file begun before its places were kept: those its save tells. A room seen has its door in an area Link has
    // been to; so has an area where something was taken or opened (its flags 0x40 and 0x02).
    private static void Recover()
    {
        s_recover = false;
        int exits = (int)Assets.GetAssetSize(Assets.kExitDataRooms_idx) / 2;
        for (int i = 0; i < exits; i++)
        {
            int room = Assets.GetAssetU16(Assets.kExitDataRooms_idx, i);
            if (room < 0x128 && (Ram.Get_save_dung_info(room) & 0xf) != 0)
                Explore(Assets.GetAssetU8(Assets.kExitData_ScreenIndex_idx, i));
        }
        for (int area = 0; area < 128; area++)
            if ((Ram.Get_save_ow_event_info(area) & 0x42) != 0)
                Explore(area);
        s_area = -1;
    }

    /// <summary>The game saved the file: its places with it (not a replay's or another player's game).</summary>
    public static void Save(int file)
    {
        if (file is >= 1 and <= 3 && file == s_file && !ZeldaRtl.ForeignGame)
            Write(file);
    }

    /// <summary>The file select copied a game file: its places go with it.</summary>
    public static void CopyFile(int from, int to)
    {
        if (from is < 1 or > 3 || to is < 1 or > 3)
            return;
        try
        {
            if (File.Exists(PathOf(from)))
                File.Copy(PathOf(from), PathOf(to), overwrite: true);
            else
                File.Delete(PathOf(to));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GameLog.LogError($"places: {ex.Message}"); }
    }

    /// <summary>The file select erased a game file: its places go with it.</summary>
    public static void EraseFile(int file)
    {
        if (file is < 1 or > 3)
            return;
        try { File.Delete(PathOf(file)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GameLog.LogError($"places: {ex.Message}"); }
    }

    // A list of screens: the whole file, or one value of it; null when there is none.
    private static int[] Read(string path, string value)
    {
        try
        {
            if (!File.Exists(path))
                return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var list = doc.RootElement;
            if (value != null && !(list.ValueKind == JsonValueKind.Object && list.TryGetProperty(value, out list)))
                return null;
            return list.ValueKind == JsonValueKind.Array ? list.Deserialize<int[]>() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            GameLog.LogError($"places: {Path.GetFileName(path)}: {ex.Message}");
            return null;
        }
    }

    private static void Write(int file)
    {
        string path = PathOf(file);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(All));
            File.Move(path + ".tmp", path, overwrite: true);   // (never half a file)
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GameLog.LogError($"places: {Path.GetFileName(path)}: {ex.Message}");
        }
    }
}
