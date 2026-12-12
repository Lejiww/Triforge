using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Settings;

/// <summary>
/// The options of the game for the launcher, with no window: the same lines as the options menu (<see cref="GameSettings"/>,
/// so nothing is written twice), as JSON (--settings-export), and choices stored (--settings-set key=choice...), in
/// the profile played (its settings.json). The GAME FILE tab gives the new game files' options (no game file is
/// open). Lines that only show something or run an action are left out.
/// </summary>
public static class SettingsExport
{
    private static readonly JsonSerializerOptions s_json = new() { WriteIndented = true };

    private static IEnumerable<int> Tabs() =>
        Enumerable.Range(0, GameSettings.Tabs.Length).Where(t => GameSettings.Tabs[t] != "MODS");

    private static bool Shown(Setting s) => s.Run == null && s.Value == null && s.Choices is { Length: > 0 } && s.Key != "Reset";

    /// <summary>Every option of the profile's settings.json with its choices, as JSON written to that file.</summary>
    public static void Export(string path)
    {
        SettingsStore.Load();
        var tabs = Tabs().Select(t => new
        {
            tab = GameSettings.Tabs[t],
            settings = GameSettings.Grouped(t).Where(g => Shown(g.Setting)).Select(g => new
            {
                key = g.Setting.Key,
                group = g.Group ?? "",
                label = g.Setting.Label,
                help = g.Setting.Help ?? "",
                choiceHelp = g.Setting.ChoiceHelp,
                choices = g.Setting.Choices,
                current = Math.Clamp(g.Setting.Current, 0, g.Setting.Choices.Length - 1),
                original = g.Setting.Original,
                restart = g.Setting.NeedsRestart,
                color = g.Setting.Swatch?.Invoke() is int c and >= 0 ? Bgr555(c) : null,
            }).ToArray(),
        }).Where(t => t.settings.Length > 0).ToArray();
        File.WriteAllText(path, JsonSerializer.Serialize(new { tabs }, s_json));
    }

    /// <summary>Stores choices given as "TAB/key=choice" (the tab's name, the line's key, the choice's number); the problems, if any.</summary>
    public static IReadOnlyList<string> Set(IEnumerable<string> changes)
    {
        SettingsStore.Load();
        var problems = new List<string>();
        foreach (string c in changes)
        {
            int eq = c.LastIndexOf('='), slash = c.IndexOf('/');
            if (eq < 0 || slash < 0 || slash > eq || !int.TryParse(c.AsSpan(eq + 1), out int choice))
            {
                problems.Add($"not understood: {c}");
                continue;
            }
            string tab = c[..slash], key = c[(slash + 1)..eq];
            var s = GameSettings.All.FirstOrDefault(x => x.Tab == tab && x.Key == key && Shown(x));
            if (s == null || choice < 0 || choice >= s.Choices.Length)
            {
                problems.Add($"no such choice: {c}");
                continue;
            }
            s.Set(choice);
        }
        SettingsStore.Save();
        return problems;
    }

    private static string Bgr555(int c) => $"#{(c & 31) * 255 / 31:X2}{(c >> 5 & 31) * 255 / 31:X2}{(c >> 10 & 31) * 255 / 31:X2}";
}
