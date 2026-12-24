namespace Triforge.ZeldaGame;

/// <summary>What the game tells the layers above as it happens: items, terrain, states, game files.</summary>
public interface IGameEvents
{
    /// <summary>Link_ReceiveItem started (item id).</summary>
    void OnItemReceived(byte item);
    /// <summary>The damage taken brought sprite k's health to 0 (Sprite_MiniMoldorm_Recoil, the C's 86eec8): it starts
    /// to die, the game about to set its dying state (a boss's: its own).</summary>
    void OnSpriteKilled(int k);
    /// <summary>Overworld ground broken (kind: 1 grass cut, 2 bush cut or lifted, 3 dark bush, 4 small rock lifted, 6 big rock lifted; world x, y).</summary>
    void OnTerrainBroken(int kind, int x, int y);
    /// <summary>Link's shovel turned the earth over (not stone nor a floor), at world x, y.</summary>
    void OnGroundDug(int x, int y);
    /// <summary>Link running ran into something (RepelDash).</summary>
    void OnBonk();
    /// <summary>A state was loaded from this file (save state or replay): the whole game state was replaced.</summary>
    void OnStateLoaded(string file);
    /// <summary>A state was saved to this file.</summary>
    void OnStateSaved(string file);
    /// <summary>
    /// The layers' own part of a state kept in memory (<see cref="ZeldaRtl.CaptureState"/>: replays, network games),
    /// null when they have none.
    /// </summary>
    byte[] CaptureState();
    /// <summary>A state kept in memory was put back (<see cref="ZeldaRtl.RestoreState"/>): the layers' part of it (null: none).</summary>
    void OnStateRestored(byte[] part);

    /// <summary>SaveGameFile: true before the file played is copied to SRAM, false after it was written.</summary>
    void OnFileWriting(bool before);
    /// <summary>SaveGameFile wrote game file 1-3 to SRAM.</summary>
    void OnFileSaved(int file);
    /// <summary>CopyFile_HandleConfirmation copied game file (1-3) to another one.</summary>
    void OnFileCopied(int from, int to);
    /// <summary>The file select erased game file (1-3).</summary>
    void OnFileErased(int file);
    /// <summary>
    /// The file select is about to act on these pressed buttons with the cursor on game file 1-3 (it holds a save):
    /// the buttons to act on instead (0 holds the choice back, to ask first).
    /// </summary>
    byte ChooseFileButtons(int file, byte buttons);
    /// <summary>SelectFile_Func5_DrawOams drew Link of game file 0-2: his head and body are OAM entries oam, oam + 1.</summary>
    void OnFileSelectLinkDrawn(int file, int oam);
}
