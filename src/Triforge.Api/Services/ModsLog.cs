using System;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The mods' log (Mods/mods.log, the dev panel's log): a line under a source of one's own (a mod logs under its id
/// through ModContext.Log; a part of a game of its own: its name), an information, a warning or an error. Warnings and
/// errors are shown on the loading screen too.
/// </summary>
public sealed class ModsLog
{
    internal static readonly ModsLog Instance = new();

    private ModsLog() { }

    /// <summary>An information line.</summary>
    public void Write(string source, string message) => ModLog.Write(source ?? "", ModLogLevel.Info, message ?? "");

    /// <summary>A warning.</summary>
    public void Warning(string source, string message) => ModLog.Write(source ?? "", ModLogLevel.Warning, message ?? "");

    /// <summary>An error, with its detail (a stack trace...) on the lines after it.</summary>
    public void Error(string source, string message, string detail = null) => ModLog.Write(source ?? "", ModLogLevel.Error, message ?? "", detail);
}
