using System;
using System.Linq;
using Triforge.Presentation.Ui;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>The HD screens beside the mods' screens: a mod's screen open, errors logged under their mod's id.</summary>
internal sealed class ModUiHost : IUiHost
{
    public bool OtherScreenOpen => ModScreens.Instance.IsOpen;

    public void HudFailed(Delegate draw, Exception ex)
    {
        var mod = ModLoader.OwnerOf(draw.Method.Module.Assembly);
        if (mod != null) ModLog.Error(mod, "HdHud", ex);
    }

    public string OwnerOf(Delegate draw) => ModLoader.OwnerOf(draw.Method.Module.Assembly)?.Id;

    public string ModName(string id) => ModLoader.Loaded.FirstOrDefault(m => m.Id == id)?.Name;

    // logged under its mod's id (a mod's HD screen) or the engine's
    public void ScreenFailed(UiScreen screen, string where, Exception ex)
    {
        var mod = ModLoader.OwnerOf(screen.GetType().Assembly);
        if (mod != null)
            ModLog.Error(mod, $"screen {screen.GetType().Name}.{where}", ex);
        else
            ModLog.Write("ui", ModLogLevel.Error, $"{screen.GetType().Name}.{where}: {ex.Message}", ex.ToString());
    }
}
