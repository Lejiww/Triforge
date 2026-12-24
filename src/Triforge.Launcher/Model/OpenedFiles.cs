using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Triforge.Launcher.Model;

/// <summary>
/// The files opened with Triforge from outside, or dropped on the launcher, that are for a mod (a seed, settings...): a mod
/// says in its mod.json which kinds it opens; the file goes to the Opened folder of a profile that has it, where the game
/// looks every second (GivenFiles in the engine), running already or started then.
/// </summary>
public static class OpenedFiles
{
    /// <summary>The profile's folder the game empties, and the biggest file it takes (GivenFiles, in the engine).</summary>
    public const string Folder = "Opened";
    public const long Most = 64L << 20;

    /// <summary>A file waiting for the player to say which profile it is for.</summary>
    public sealed record Waiting(string Key, string Path, string Name, bool Temporary);

    private static readonly List<Waiting> s_waiting = new();
    private static FileStream s_lock;

    private static string Asked => Path.Combine(ProfileStore.LauncherFolder, "asked");

    /// <summary>A file to open: a system's temporary copy (<paramref name="temporary"/>) goes once it is given.</summary>
    public static Waiting Add(string path, bool temporary, string name = null)
    {
        var file = new Waiting(Guid.NewGuid().ToString("N"), Path.GetFullPath(path), name ?? Path.GetFileName(path), temporary);
        lock (s_waiting)
            s_waiting.Add(file);
        return file;
    }

    public static Waiting[] All { get { lock (s_waiting) return s_waiting.ToArray(); } }

    public static Waiting Of(string key) => All.FirstOrDefault(w => w.Key == key) ?? throw new InvalidOperationException("This file is no longer there.");

    /// <summary>It waits no more, and stays where it is: another part of the launcher has it.</summary>
    public static void Left(Waiting file)
    {
        lock (s_waiting)
            s_waiting.Remove(file);
    }

    public static void Forget(Waiting file)
    {
        Left(file);
        if (!file.Temporary)
            return;
        try { File.Delete(file.Path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>The profile's mods, those the game loads, that open this kind of file.</summary>
    public static string[] Mods(Profile p, string name)
    {
        string kind = Path.GetExtension(name).ToLowerInvariant();
        return kind.Length == 0 ? Array.Empty<string>() : p.Mods.Where(m => !m.Off && GameApi.Loads(m.Api) != false && m.Opens.Contains(kind, StringComparer.OrdinalIgnoreCase)).Select(m => m.Name).ToArray();
    }

    /// <summary>Leaves the file for that profile's game.</summary>
    public static void Give(Waiting file, Profile p)
    {
        if (new FileInfo(file.Path).Length > Most)
            throw new InvalidDataException($"{file.Name} is too big.");
        string folder = Path.Combine(p.Folder, Folder), name = string.Concat(file.Name.Select(c => c < ' ' || "<>:\"/\\|?*".Contains(c) ? '_' : c));
        Directory.CreateDirectory(folder);
        string to = Path.Combine(folder, name);
        for (int n = 2; File.Exists(to); n++)
            to = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} ({n}){Path.GetExtension(name)}");
        // (the game does not look at a ".part")
        File.Copy(file.Path, to + ".part", true);
        File.Move(to + ".part", to);
        Forget(file);
    }

    // ---- one launcher ------------------------------------------------------------------------------------------------------
    /// <summary>
    /// Started with files while another launcher of this folder is open: they are left to it. True: this one has nothing to do.
    /// </summary>
    public static bool LeftToTheOther(IReadOnlyList<string> files)
    {
        Directory.CreateDirectory(ProfileStore.LauncherFolder);
        try
        {
            s_lock = new FileStream(Path.Combine(ProfileStore.LauncherFolder, "launcher.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (files.Count == 0)
                return false;
            Directory.CreateDirectory(Asked);
            string note = Path.Combine(Asked, Guid.NewGuid().ToString("N"));
            File.WriteAllLines(note + ".part", files);
            File.Move(note + ".part", note + ".txt");
            ShowTheOther();
            return true;
        }
        foreach (string file in files)
            Add(file, false);
        return false;
    }

    // (Windows lets a program come forward only when the one the player just started asks for it)
    private static void ShowTheOther()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var me = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var p in System.Diagnostics.Process.GetProcessesByName(me.ProcessName))
            using (p)
                if (p.Id != me.Id)
                    WindowsFront.Show(p);
    }

    /// <summary>What another start of the launcher left to this one since: how many files.</summary>
    public static int Look()
    {
        if (s_lock == null || !Directory.Exists(Asked))
            return 0;
        int found = 0;
        foreach (string note in Directory.GetFiles(Asked, "*.txt"))
            try
            {
                string[] files = File.ReadAllLines(note);
                File.Delete(note);
                foreach (string file in files.Where(File.Exists))
                {
                    Add(file, false);
                    found++;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return found;
    }
}
