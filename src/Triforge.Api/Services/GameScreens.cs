using System;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>What Link chooses on the game over screen.</summary>
public enum GameOverChoice
{
    /// <summary>Save and continue.</summary>
    SaveAndContinue = 0,
    /// <summary>Save and quit.</summary>
    SaveAndQuit = 1,
    /// <summary>Continue without saving.</summary>
    Continue = 2,
}

/// <summary>
/// The game over (Game.Ui.GameOver): Link's death, then the choice of continuing or quitting. A mod draws its own screen
/// over it (<see cref="Replace"/>) and chooses for the player (<see cref="Choose"/>), or lets the game's choice run under.
/// </summary>
public sealed class GameOverScreen
{
    internal static readonly GameOverScreen Instance = new();

    private GameOverScreen() { }

    private Action<UiPainter> s_own;
    private bool s_added;

    /// <summary>The game over is on (Link's death to his choice).</summary>
    public bool IsShown => main_module_index == 0x12;

    /// <summary>The choice is on the screen: Up and Down move it, a button takes it.</summary>
    public bool IsChoosing => main_module_index == 0x12 && submodule_index == 9;

    /// <summary>The choice the cursor is on now.</summary>
    public GameOverChoice Selected => (GameOverChoice)Math.Clamp((int)subsubmodule_index, 0, 2);

    /// <summary>Takes a choice as the player would (only while <see cref="IsChoosing"/>; false otherwise).</summary>
    public bool Choose(GameOverChoice choice)
    {
        if (!IsChoosing) return false;
        subsubmodule_index = (byte)choice;
        sound_effect_1 = 44;
        Messaging.Death_Func15(choice != GameOverChoice.Continue);
        return true;
    }

    /// <summary>
    /// A screen of one's own drawn over the whole game view while the game over is on, from Link's fall on (null: the
    /// game's again). The game's choice still runs under it: <see cref="Selected"/> tells which line to show.
    /// </summary>
    public void Replace(Action<UiPainter> draw)
    {
        s_own = draw;
        if (draw != null && !s_added)
        {
            s_added = true;
            HudDrawings.Instance.Add(p =>
            {
                if (s_own != null && IsShown && submodule_index >= 3) s_own(p);
            });
        }
    }

    /// <summary>The game over screen is replaced (<see cref="Replace"/>).</summary>
    public bool IsReplaced => s_own != null;
}

/// <summary>
/// The file select (Game.Ui.FileSelect): the three files, copy, erase. A mod draws its own screen over it
/// (<see cref="Replace"/>); the game's cursor and choices run under it (<see cref="Cursor"/>), each file read with
/// <see cref="FileExists"/>, <see cref="FileName"/>, <see cref="FileHearts"/>.
/// </summary>
public sealed class FileSelectScreen
{
    internal static readonly FileSelectScreen Instance = new();

    private FileSelectScreen() { }

    private Action<UiPainter> s_own;
    private bool s_added;

    /// <summary>The file select is on (not the copy, erase or naming screens).</summary>
    public bool IsShown => main_module_index == 1;

    /// <summary>Any of its screens is on: the files, copy, erase, the name.</summary>
    public bool IsAnyShown => main_module_index is 1 or 2 or 3 or 4;

    /// <summary>Where the cursor is: 0-2 a file, 3 copy, 4 erase, 5 the options (when the engine shows them).</summary>
    public int Cursor => Ram.g_ram[0xc8];   // selectfile_R16

    /// <summary>File <paramref name="file"/> (1-3) has a game saved.</summary>
    public bool FileExists(int file) => file is >= 1 and <= 3 && BitConverter.ToUInt16(ZeldaRtl.Env.sram, (file - 1) * 0x500 + 0x3e5) == 0x55aa;

    /// <summary>The player's name of file <paramref name="file"/> (1-3), or null when it is empty.</summary>
    public string FileName(int file) => FileExists(file) ? NameLanguages.NameOf(file - 1) : null;

    /// <summary>The heart containers of file <paramref name="file"/> (1-3), or 0 when it is empty.</summary>
    public int FileHearts(int file) => FileExists(file) ? ZeldaRtl.Env.sram[(file - 1) * 0x500 + LoadGfx.kSrmOffs_Health] >> 3 : 0;

    /// <summary>
    /// A screen of one's own drawn over the whole game view while the file select (and its copy, erase and name screens)
    /// is on; null: the game's again.
    /// </summary>
    public void Replace(Action<UiPainter> draw)
    {
        s_own = draw;
        if (draw != null && !s_added)
        {
            s_added = true;
            HudDrawings.Instance.Add(p =>
            {
                if (s_own != null && IsAnyShown) s_own(p);
            });
        }
    }

    /// <summary>The file select is replaced (<see cref="Replace"/>).</summary>
    public bool IsReplaced => s_own != null;
}
