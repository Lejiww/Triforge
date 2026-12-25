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
// --launcher-after: the launcher, closed for the game, opened again once it is over (LauncherGate).
// --settings-export / --settings-set: no game; the profile's options read or stored (the launcher's Settings page).
// --pack BUILD: no game; makes a mod's .tfmod from its build (the mod template's Publish; ModPackages.PackCommand).
Triforge.Presentation.Input.SdlLibrary.KnownTo(typeof(TriforgeEngine).Assembly);
// A run nobody sees (a preview's scene, the launcher's title clip): on Windows made again on a hidden desktop.
if (Triforge.Host.HiddenRun.Relay(args) is int hiddenExit)
    System.Environment.Exit(hiddenExit);
bool debugProfile = ProgramRun.Read(args);
if (ProgramRun.Work(args) is int workExit)
    System.Environment.Exit(workExit);

CrashReport.Watch();   // an error that ends the game leaves its report in the profile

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
{
    LauncherGate.After();
    return;
}

// (a run making a preview's scene, started by the game itself, plays beside it: --TF_PREVIEWSCENE)
using var instance = SceneMaker.Active ? null : SingleInstance.TryAcquire();
if (instance == null && !SceneMaker.Active)
{
    LauncherGate.After();
    return;
}

Triforge.Host.DevTools.DevPanelLink.Start(args);

using (var engine = new TriforgeEngine())
    engine.Run();
LauncherGate.After();
