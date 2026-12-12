using System;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A mod's own channel in the mods' log (Mods/mods.log), every line under the mod's id: <c>ctx.Logger.Info("...")</c>,
/// <c>Warning</c>, <c>Error</c> (with the exception, its stack written below). Warnings and errors logged while the
/// mods load show on the loading screen; an error there stops the screen until the player has seen it.
/// </summary>
internal sealed class ModLogger
{
    private readonly Mod _mod;

    internal ModLogger(Mod mod) => _mod = mod;

    public void Info(string message) => ModLog.Write(_mod.Id, ModLogLevel.Info, message);

    public void Warning(string message) => ModLog.Write(_mod.Id, ModLogLevel.Warning, message);

    public void Error(string message, Exception exception = null) =>
        ModLog.Write(_mod.Id, ModLogLevel.Error, exception == null ? message : $"{message}: {exception.GetType().Name}: {exception.Message}",
                     exception?.ToString());
}
