using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Triforge.Launcher.Model;

/// <summary>
/// A game file of a profile, read from its saves\sram.dat as the game's file select reads it: three slots of 0x500
/// bytes, a slot in use when its 0x280 words add up to 0x5A5A (Intro_CheckCksum); the hearts at 0x36C (the most) and
/// 0x36D (now), in eighths of a heart; the pendants (bits) at 0x374, the crystals at 0x37A; the name, 6 letters at
/// 0x3D9 (Text_WritePlayerName). The time played and the place Link was last are the engine's, in
/// saves\fileN.achievements.json (its date: when the file was last played).
/// </summary>
public sealed class SaveFile
{
    public int Slot { get; init; }
    public string Name { get; init; }
    public int Hearts { get; init; }
    public int MaxHearts { get; init; }
    /// <summary>Game frames played (60 a second), -1 when not counted.</summary>
    public long Frames { get; init; } = -1;
    /// <summary>The pendants and the crystals got (0-3, 0-7).</summary>
    public int Pendants { get; init; }
    public int Crystals { get; init; }
    /// <summary>Where Link was last (a dungeon, a region of the world), or null.</summary>
    public string Place { get; init; }
    /// <summary>When it was last played (its time played last written), or null.</summary>
    public DateTime? LastPlayed { get; init; }

    // The game's alphabet (US), by letter code (the API's TextRegistry has the same).
    private const string kLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!?-.,";

    /// <summary>The three slots (null: empty).</summary>
    public static SaveFile[] Read(string savesFolder)
    {
        var files = new SaveFile[3];
        byte[] sram;
        try
        {
            string path = Path.Combine(savesFolder, "sram.dat");
            if (!File.Exists(path))
                return files;
            sram = File.ReadAllBytes(path);
        }
        catch (IOException) { return files; }
        catch (UnauthorizedAccessException) { return files; }
        for (int k = 0; k < 3; k++)
        {
            int at = 0x500 * k;
            if (sram.Length < at + 0x500 || !Valid(sram, at))
                continue;
            string stats = Path.Combine(savesFolder, $"file{k + 1}.achievements.json");
            var (frames, place) = StatsOf(stats);
            files[k] = new SaveFile
            {
                Slot = k + 1, MaxHearts = sram[at + 0x36C] >> 3, Hearts = sram[at + 0x36D] >> 3, Name = NameOf(sram, at),
                Pendants = System.Numerics.BitOperations.PopCount((uint)sram[at + 0x374] & 7),
                Crystals = System.Numerics.BitOperations.PopCount((uint)sram[at + 0x37A] & 0x7f),
                Frames = frames, Place = place, LastPlayed = File.Exists(stats) ? File.GetLastWriteTime(stats) : null,
            };
        }
        return files;
    }

    private static bool Valid(byte[] s, int at)
    {
        ushort sum = 0;
        for (int i = 0; i < 0x280; i++)
            sum += (ushort)(s[at + 2 * i] | s[at + 2 * i + 1] << 8);
        return sum == 0x5A5A;
    }

    private static string NameOf(byte[] s, int at)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 6; i++)
        {
            int a = s[at + 0x3D9 + 2 * i] | s[at + 0x3D9 + 2 * i + 1] << 8;
            int c = a & 0xF | (a >> 1) & 0xF0;
            if (c >= 0x5F)   // Text_FilterPlayerNameCharacters
                c = c >= 0x76 ? c - 0x42 : c == 0x5F ? 8 : c == 0x60 ? 0x22 : c == 0x61 ? 0x3E : c;
            sb.Append(c < kLetters.Length ? kLetters[c] : ' ');
        }
        return sb.ToString().TrimEnd();
    }

    // The time played (-1: not counted) and the place Link was last (null: none).
    private static (long Frames, string Place) StatsOf(string achievementsFile)
    {
        try
        {
            if (!File.Exists(achievementsFile))
                return (-1, null);
            using var doc = JsonDocument.Parse(File.ReadAllText(achievementsFile));
            if (!doc.RootElement.TryGetProperty("Stats", out var st))
                return (-1, null);
            string place = st.TryGetProperty("Place", out var pl) && pl.ValueKind == JsonValueKind.String ? pl.GetString() : null;
            long frames = st.TryGetProperty("Known", out var k) && k.GetBoolean() && st.TryGetProperty("Frames", out var f) ? f.GetInt64() : -1;
            return (frames, place);
        }
        catch (JsonException) { }
        catch (IOException) { }
        catch (InvalidOperationException) { }
        return (-1, null);
    }

    /// <summary>A time played as "12 h 34" (or "34 min").</summary>
    public static string Time(long frames)
    {
        long min = Math.Max(0, frames) / 60 / 60;
        return min < 60 ? $"{min} min" : $"{min / 60} h {min % 60:00}";
    }
}
