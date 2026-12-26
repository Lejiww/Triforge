using System;
using System.Collections.Generic;
using System.IO;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>Level of a line of the mods' log.</summary>
internal enum ModLogLevel { Info, Warning, Error }

/// <summary>
/// Mods/mods.log: what was loaded, what each mod logs, and every error a mod caused. Each line: the time, the source
/// in brackets (a mod's id for everything a mod logs or causes; the layer's own parts: loader, game, states...), the
/// level and the message. Written from the loader's thread and the game's: every write is locked.
/// </summary>
internal static class ModLog
{
    private static readonly object s_lock = new();
    private static StreamWriter s_writer;
    private static readonly HashSet<string> s_reported = new();
    private static int s_lines;
    private const int MaxLines = 20000;

    /// <summary>Warnings and errors as they are written (source, level, message, detail): the loading screen shows them.</summary>
    internal static Action<string, ModLogLevel, string, string> Reported;

    /// <summary>Every line as it is written (source, level, message, detail), the file open or not: the program's dev panel shows them.</summary>
    internal static Action<string, ModLogLevel, string, string> Written;

    /// <summary>The log file.</summary>
    internal static string FilePath { get; private set; }

    internal static void Open(string folder)
    {
        lock (s_lock)
            try
            {
                Directory.CreateDirectory(folder);
                FilePath = Path.Combine(folder, "mods.log");
                s_writer = new StreamWriter(FilePath, false) { AutoFlush = true };
            }
            catch (IOException) { }
    }

    internal static void Write(string source, string message) => Write(source, ModLogLevel.Info, message);

    internal static void Write(string source, ModLogLevel level, string message, string detail = null)
    {
        Written?.Invoke(source, level, message, detail);
        lock (s_lock)
        {
            if (s_writer != null && s_lines < MaxLines)
            {
                s_lines++;
                string tag = level switch { ModLogLevel.Warning => "WARN ", ModLogLevel.Error => "ERROR ", _ => "" };
                // (the file is sent to others: the player's folder, their name in it, is written "~")
                s_writer.WriteLine($"{DateTime.Now:HH:mm:ss} [{source}] {tag}{Diagnostics.HomeFolder.Hidden(message)}");
                if (detail != null)
                    s_writer.WriteLine(Diagnostics.HomeFolder.Hidden(detail));
                if (s_lines == MaxLines)
                    s_writer.WriteLine("--- log limit reached ---");
            }
        }
        if (level != ModLogLevel.Info)
            Reported?.Invoke(source, level, message, detail);
    }

    /// <summary>An exception a mod's code threw (a handler, a sprite, a screen, its Load...), under the mod's id.</summary>
    internal static void Error(Mod mod, string where, Exception ex)
    {
        // Once per place: a handler failing every frame must not flood the log.
        bool first;
        lock (s_lock)
            first = s_reported.Add($"{mod?.Id}:{where}:{ex.GetType().Name}");
        if (first)
            Write(mod?.Id ?? "game", ModLogLevel.Error, $"in {where}: {ex.GetType().Name}: {ex.Message}", ex.ToString());
    }

    internal static void HandlerFailed(string eventName, Delegate handler, Exception ex)
    {
        var mod = ModLoader.OwnerOf(handler.Method.DeclaringType?.Assembly);
        Error(mod, $"handler of {eventName}", ex);
    }

    internal static void Close()
    {
        lock (s_lock)
            s_writer?.Dispose();
    }
}
