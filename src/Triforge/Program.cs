using Triforge;
using Triforge.Host;

// --mods <folder>: the mods loaded from that folder only (a mod being made, run from its project: the mod template's
// Play); --build <solution or project>: built first (dotnet build; --build-config <Debug or Release>: in that
// configuration); --debug: the debug mode (the mod makers' tools); --panel: the dev panel opened beside the game
// (DevPanel\Triforge.DevPanel.exe), --panel-pipe NAME: linked to the panel listening there (it started this game).
// The game plays a profile (GameFolders: its saves\, Mods\ and settings.json): --profile <folder> (the launcher's);
// --assets <file>: the game's data to read (the launcher's, made from the profile's ROM; else Assets\zelda3_assets.dat);
// --debug-profile, or --mods: the debug profile (Profiles\Debug; a mod maker's run, from Visual Studio). With neither,
// it does not play: it says to start it from the launcher (LauncherGate).
// --settings-export / --settings-set: no game; the profile's options read or stored (the launcher's Settings page).
// --pack BUILD: no game; makes a mod's .tfmod from its build (the mod template's Publish; ModPackages.PackCommand).
if (System.Array.IndexOf(args, "--pack") >= 0)
{
    Triforge.Host.ConsoleOutput.Attach();
    System.Environment.Exit(Triforge.Modding.ModPackages.PackCommand(args));
}
// --check-files DIR: no game; warns about the original game's files in a mod's build (the mod template's build).
if (System.Array.IndexOf(args, "--check-files") >= 0)
{
    Triforge.Host.ConsoleOutput.Attach();
    System.Environment.Exit(Triforge.Modding.ModPackages.CheckFilesCommand(args));
}
bool debugProfile = false;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--debug")
        Triforge.Engine.Settings.DebugMode.FromLaunch = true;
    else if (args[i] == "--debug-profile")
        debugProfile = true;
    else if (i + 1 >= args.Length)
        break;
    else if (args[i] == "--mods")
    {
        Triforge.Modding.ModLoader.FolderOverride = System.IO.Path.GetFullPath(args[++i]);
        debugProfile = true;   // a mod being made
    }
    else if (args[i] == "--profile")
        Triforge.ZeldaGame.GameFolders.PlayProfile(args[++i]);
    else if (args[i] == "--assets")
        Triforge.ZeldaGame.GameFolders.UseAssets(args[++i]);
    else if (args[i] == "--build")
        Triforge.Modding.ModLoader.BuildFirst = System.IO.Path.GetFullPath(args[++i]);
    else if (args[i] == "--build-config")
        Triforge.Modding.ModLoader.BuildConfiguration = args[++i];
}

// --settings-export FILE / --settings-set TAB/key=choice...: no game; the profile's options for the launcher (its
// Settings page), read as JSON or stored (Presentation's SettingsExport, the options menu's own lines).
// --install-mods: no game; the profile's .tfmod installed now (the launcher installing a mod into a profile).
if (System.Array.IndexOf(args, "--install-mods") >= 0)
{
    Triforge.Host.ConsoleOutput.Attach();
    if (!Triforge.ZeldaGame.GameFolders.Chosen)
    {
        System.Console.Error.WriteLine("--profile <folder> is needed.");
        System.Environment.Exit(2);
    }
    System.Environment.Exit(Triforge.Modding.ModPackages.InstallCommand(Triforge.ZeldaGame.GameFolders.Mods));
}
int settingsExport = System.Array.IndexOf(args, "--settings-export"), settingsSet = System.Array.IndexOf(args, "--settings-set");
if (settingsExport >= 0 || settingsSet >= 0)
{
    Triforge.Host.ConsoleOutput.Attach();
    if (!Triforge.ZeldaGame.GameFolders.Chosen)
    {
        System.Console.Error.WriteLine("--profile <folder> is needed.");
        System.Environment.Exit(2);
    }
    if (settingsExport >= 0 && settingsExport + 1 < args.Length)
        Triforge.Presentation.Settings.SettingsExport.Export(args[settingsExport + 1]);
    if (settingsSet >= 0)
    {
        var changes = new System.Collections.Generic.List<string>();
        for (int i = settingsSet + 1; i < args.Length && !args[i].StartsWith("--"); i++)
            changes.Add(args[i]);
        foreach (string problem in Triforge.Presentation.Settings.SettingsExport.Set(changes))
            System.Console.Error.WriteLine(problem);
    }
    System.Environment.Exit(0);
}

if (!Triforge.ZeldaGame.GameFolders.Chosen)
{
    if (!debugProfile)
    {
        LauncherGate.Show();
        return;
    }
    Triforge.ZeldaGame.GameFolders.PlayDebugProfile();
}

if (!LauncherGate.GameDataThere(debugProfile))
    return;

using var instance = SingleInstance.TryAcquire();
if (instance == null)
    return;

Triforge.Host.DevTools.DevPanelLink.Start(args);

using var engine = new TriforgeEngine();
engine.Run();
