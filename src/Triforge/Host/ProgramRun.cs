using System;
using System.Collections.Generic;
using System.IO;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The program's arguments (Program.cs lists them): what the run plays, and the pieces of work done with no game
/// shown (a mod packed or checked, a profile's mods installed, its options read or stored). Used by the program and by
/// the Android app (src/Triforge.Android), whose launcher asks for the same work without starting a program.
/// </summary>
internal static class ProgramRun
{
    /// <summary>Reads what the run plays (the profile, the game's data, the mods being made); true for the debug profile.</summary>
    public static bool Read(string[] args)
    {
        bool debugProfile = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--debug")
                Engine.Settings.DebugMode.FromLaunch = true;
            else if (args[i] == "--debug-profile")
                debugProfile = true;
            else if (args[i] == "--launcher-after")
                LauncherGate.OpensAfter = true;
            else if (i + 1 >= args.Length)
                break;
            else if (args[i] == "--mods")
            {
                Modding.ModLoader.FolderOverride = Path.GetFullPath(args[++i]);
                debugProfile = true;   // a mod being made
            }
            else if (args[i] == "--profile")
                GameFolders.PlayProfile(args[++i]);
            else if (args[i] == "--assets")
                GameFolders.UseAssets(args[++i]);
            else if (args[i] == "--build")
                Modding.ModLoader.BuildFirst = Path.GetFullPath(args[++i]);
            else if (args[i] == "--build-config")
                Modding.ModLoader.BuildConfiguration = args[++i];
        }
        return debugProfile;
    }

    /// <summary>The work asked with no game (its exit code), or null: the run plays.</summary>
    public static int? Work(string[] args)
    {
        if (Has(args, "--pack"))
        {
            ConsoleOutput.Attach();
            return Modding.ModPackages.PackCommand(args);
        }
        // --check-files DIR: warns about the original game's files in a mod's build (the mod template's build).
        if (Has(args, "--check-files"))
        {
            ConsoleOutput.Attach();
            return Modding.ModPackages.CheckFilesCommand(args);
        }
        // --install-mods: the profile's .tfmod installed now (the launcher installing a mod into a profile).
        // --settings-export FILE / --settings-set TAB/key=choice...: the profile's options for the launcher (its
        // Settings page), read as JSON or stored (Presentation's SettingsExport, the options menu's own lines).
        bool install = Has(args, "--install-mods");
        int export = Array.IndexOf(args, "--settings-export"), set = Array.IndexOf(args, "--settings-set");
        if (!install && export < 0 && set < 0)
            return null;
        ConsoleOutput.Attach();
        if (!GameFolders.Chosen)
        {
            Console.Error.WriteLine("--profile <folder> is needed.");
            return 2;
        }
        if (install)
            return Modding.ModPackages.InstallCommand(GameFolders.Mods);
        if (export >= 0 && export + 1 < args.Length)
            Presentation.Settings.SettingsExport.Export(args[export + 1]);
        if (set >= 0)
        {
            var changes = new List<string>();
            for (int i = set + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                changes.Add(args[i]);
            foreach (string problem in Presentation.Settings.SettingsExport.Set(changes))
                Console.Error.WriteLine(problem);
        }
        return 0;
    }

    private static bool Has(string[] args, string name) => Array.IndexOf(args, name) >= 0;
}
