using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    /// <summary>The profile's options as the game gives them (JSON: {tabs: [...]}).</summary>
    public static JsonNode Read(Profile p)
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
        if (changes.Count > 0)
        {
            var args = new List<string> { "--settings-set" };
            args.AddRange(changes);
            RunGame(p, args.ToArray());
        }
        return Read(p);
    }

    private static void RunGame(Profile p, params string[] args)
    {
        if (GameInstall.Folder == null)
            throw new InvalidOperationException("The game was not found beside the launcher.");
        var psi = new ProcessStartInfo(Path.Combine(GameInstall.Folder, GameInstall.ExeName))
        {
            WorkingDirectory = GameInstall.Folder, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardError = true, RedirectStandardOutput = true,
        };
        psi.ArgumentList.Add("--profile");
        psi.ArgumentList.Add(p.Folder);
        foreach (string a in args)
            psi.ArgumentList.Add(a);
        using var game = Process.Start(psi) ?? throw new InvalidOperationException("The game could not start.");
        string errors = game.StandardError.ReadToEnd();
        game.StandardOutput.ReadToEnd();
        if (!game.WaitForExit(30000))
        {
            try { game.Kill(); } catch (InvalidOperationException) { }
            throw new InvalidOperationException("The game did not answer about its options.");
        }
        if (game.ExitCode != 0)
            throw new InvalidOperationException("The game could not read its options: " + errors.Trim());
    }
}
