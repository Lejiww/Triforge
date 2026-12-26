using System;
using Triforge.ZeldaGame;
using Triforge.Diagnostics;

namespace Triforge.Presentation.Ui;

/// <summary>What the HD screens ask of the layer that runs other screens beside them (the mods' screens and log).</summary>
internal interface IUiHost
{
    /// <summary>A screen of that layer is open over the game (the HD HUD is not drawn then).</summary>
    bool OtherScreenOpen { get; }

    /// <summary>An HD HUD drawing threw (it is removed).</summary>
    void HudFailed(Delegate draw, Exception ex);

    /// <summary>The id of the mod a drawing comes from; null: the engine's own.</summary>
    string OwnerOf(Delegate draw);

    /// <summary>A mod's name as the player reads it, by its id; null: none runs with that id.</summary>
    string ModName(string id);

    /// <summary>A screen threw in <paramref name="where"/> (it is closed).</summary>
    void ScreenFailed(UiScreen screen, string where, Exception ex);
}

/// <summary>No other screens: the errors go to the game's log.</summary>
internal sealed class StandaloneUiHost : IUiHost
{
    public bool OtherScreenOpen => false;
    public void HudFailed(Delegate draw, Exception ex) => GameLog.Log($"[UI] HUD drawing: {ex.Message}");
    public string OwnerOf(Delegate draw) => null;
    public string ModName(string id) => null;
    public void ScreenFailed(UiScreen screen, string where, Exception ex) => GameLog.Log($"[UI] {screen.GetType().Name}.{where}: {ex.Message}");
}
