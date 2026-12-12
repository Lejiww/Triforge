using System;
using System.IO;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The save files of a session: read once the mods are loaded (they may change the game's data), with the autosave's
/// state; written when the game closes. Closed on the loading screen, nothing was played: nothing is written.
/// </summary>
public sealed class SessionSaves
{
    /// <summary>The saves were read: quitting before must not write over them.</summary>
    public bool Read { get; private set; }

    public void Load()
    {
        Directory.CreateDirectory(GameFolders.Saves);
        ZeldaRtl.ZeldaReadSram();
        Read = true;
        if (Config.Instance.Autosave)
            ZeldaRtl.SaveLoadSlot(ZeldaRtl.kSaveLoad_Load, 0);
    }

    public void SaveOnExit()
    {
        if (!Read)
            return;
        if (Config.Instance.Autosave && !ZeldaRtl.ForeignGame)   // (not a replay's or another player's game)
            ZeldaRtl.SaveLoadSlot(ZeldaRtl.kSaveLoad_Save, 0);
        if (ZeldaRtl.SramChanged)
            ZeldaRtl.ZeldaWriteSram();   // not over a newer file with an unchanged copy
    }
}
