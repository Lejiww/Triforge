namespace Triforge.Engine.Settings;

/// <summary>
/// The debug mode: the mod makers' tools (the inspector) work only in it. On when the game is started with --debug
/// (a mod's project run from Visual Studio: its Play), or when the player turned it on (settings.json
/// System.DebugMode, the options' SYSTEM tab, asked first).
/// </summary>
public static class DebugMode
{
    /// <summary>Started with --debug (not saved: that run only).</summary>
    public static bool FromLaunch { get; set; }

    public static bool IsOn => FromLaunch || SettingsStore.General.System.DebugMode;
}
