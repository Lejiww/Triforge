using System.Collections.Generic;
using System.IO;
using System.Linq;
using Triforge.Presentation.Settings;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The options' MODS tab: a line per mod found. Choosing it opens the mod's page: its information and the screens
/// the mod made for itself (settings, previews...). Mods are only seen here: adding, updating, turning off and removing
/// them is the launcher's (each line's help says so); every mod in the profile's Mods folder runs.
/// </summary>
internal static class ModsTab
{
    public static void Fill(IEnumerable<ModEntry> mods, IEnumerable<ModMenuEntry> screens)
    {
        var lines = new List<Setting>();
        var all = screens.ToList();
        foreach (var m in mods)
        {
            if (m.Mod == null || ModLoader.CheckInfo(m.Mod).Length != 0)
                continue;   // a mod lacking its id, name... is only on the loading screen and in the log
            var entry = m;
            var own = all.FindAll(e => e.Mod == entry.Mod);
            string help = $"{ModPageScreen.Lead(m.Mod.Description).Lead}\nVersion {m.Mod.Version} by {m.Mod.Author}."
                        + (m.Problem.Length != 0 ? $"\nCannot run: {m.Problem}." : "");
            lines.Add(new Setting
            {
                Label = m.Mod.Name, Help = help, Tab = "MODS", HelpNote = () => "\n" + Presentation.Ui.EngineTexts.OptionsModsLauncher.Text,
                IconFile = File.Exists(Path.Combine(m.Folder, "package", "icon.png")) ? Path.Combine(m.Folder, "package", "icon.png") : "",
                Choices = new[] { m.Problem.Length != 0 ? "ERROR" : "OPEN" }, Get = () => 0, Set = v => { },
                Run = () => Presentation.Ui.UiScreens.Open(new ModPageScreen(entry, own)),
            });
        }
        GameSettings.SetModLines(lines);
    }
}
