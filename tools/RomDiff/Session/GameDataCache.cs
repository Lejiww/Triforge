using System;
using System.IO;
using Triforge.RomData;

namespace RomDiff.Session;

/// <summary>
/// The port's game data made from the version's ROM, as the launcher makes it (zelda3_assets.dat and the code's tables
/// beside it), kept in local/romdiff/&lt;sha1&gt;/ and made again when the data builder changes.
/// </summary>
public static class GameDataCache
{
    private const string StampFile = "builder.txt";

    /// <summary>The data file for this ROM, made first if needed.</summary>
    public static string For(string romPath, string repoRoot)
    {
        var rom = Rom.Load(romPath);
        string folder = Path.Combine(repoRoot, "local", "romdiff", rom.Sha1);
        string data = Path.Combine(folder, "zelda3_assets.dat");
        string stamp = Path.Combine(folder, StampFile);
        string version = GameDataBuilder.Version.ToString();
        if (File.Exists(data) && File.Exists(stamp) && File.ReadAllText(stamp) == version)
            return data;

        Console.WriteLine($"Making the game's data from {Path.GetFileName(romPath)}...");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(data, GameDataBuilder.Build(rom));
        byte[] tables = GameDataBuilder.BuildTables(rom);
        string tablesPath = Path.Combine(folder, GameDataBuilder.TablesFileName);
        if (tables != null)
            File.WriteAllBytes(tablesPath, tables);
        else
            File.Delete(tablesPath);
        File.WriteAllText(stamp, version);
        return data;
    }
}
