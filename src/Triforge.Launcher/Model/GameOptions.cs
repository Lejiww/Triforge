using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;

namespace Triforge.Launcher.Model;

/// <summary>
/// A profile's game options, through the game itself (never written twice): its --settings-export gives every line of
/// its options menu (tab, group, label, help, choices, the profile's choice, the original game's), its --settings-set
/// stores choices in the profile's settings.json. The game runs with no window for that, a second or so.
/// </summary>
public static class GameOptions
{
    // One at a time: the game reads the whole settings.json then writes it, two at once and the second loses the first's.
    private static readonly object s_one = new();

    /// <summary>The profile's options as the game gives them (JSON: {tabs: [...]}).</summary>
    public static JsonNode Read(Profile p)
    {
        lock (s_one)
            return ReadNow(p);
    }

    private static JsonNode ReadNow(Profile p)
    {
        string tmp = Path.Combine(Path.GetTempPath(), $"triforge-options-{Guid.NewGuid():N}.json");
        try
        {
            RunGame(p, "--settings-export", tmp);
            return JsonNode.Parse(File.ReadAllText(tmp));
        }
        finally
        {
            try { File.Delete(tmp); } catch (IOException) { }
        }
    }

    /// <summary>Stores choices ("TAB/key=choice"); the options as they are then.</summary>
    public static JsonNode Write(Profile p, IReadOnlyList<string> changes)
    {
        lock (s_one)
        {
            if (changes.Count > 0)
            {
                var args = new List<string> { "--settings-set" };
                args.AddRange(changes);
                RunGame(p, args.ToArray());
            }
            return ReadNow(p);
        }
    }

    private static void RunGame(Profile p, params string[] args)
    {
        if (GameInstall.Folder == null)
            throw new InvalidOperationException(GameInstall.Missing);
        var call = new List<string> { "--profile", p.Folder };
        call.AddRange(args);
        var (exit, _, errors) = GameSystem.Current.Run(call, 30000) ?? throw new InvalidOperationException("The game did not answer about its options.");
        if (exit != 0)
            throw new InvalidOperationException("The game could not read its options: " + errors.Trim());
    }
}
