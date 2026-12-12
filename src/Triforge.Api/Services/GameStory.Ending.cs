using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

public sealed partial class GameStory
{
    // ---------------------------------------------------------------- ending

    private Func<ModHdScreen> s_ending;
    private bool s_endingShown;

    /// <summary>
    /// The adventure's ending, a mod's screen in place of the game's (the Triforce room and the credits): it opens
    /// when the ending begins (the <see cref="EndingRoom"/>'s hole or <see cref="EndGame"/>), the game paused below;
    /// closing it goes back to the title, as the game's own end does. Null: the game's ending.
    /// </summary>
    public Func<ModHdScreen> Ending
    {
        get => s_ending;
        set => s_ending = value;
    }

    /// <summary>
    /// Ends the game now (a mod's last boss beaten...): the Triforce room and the credits, or the mod's
    /// <see cref="Ending"/>. Call it while Link plays.
    /// </summary>
    public void EndGame()
    {
        if (player_is_indoors != 0)
            Triforge.ZeldaGame.Dungeon.SaveDungeonKeys();
        main_module_index = 25;   // as the game's ending hole (Dungeon.cs, room 0)
        submodule_index = 0;
        subsubmodule_index = 0;
        ModuleChanged(0x19);   // called from mods' handlers, after the frame's module check
    }

    /// <summary>The main module changed (ModHooks, after the frame).</summary>
    internal void ModuleChanged(int module)
    {
        if (module != 0x19 || s_ending == null || s_endingShown)
        {
            if (module == 0x00)
                s_endingShown = false;
            return;
        }
        ModHdScreen screen;
        try { screen = s_ending(); }
        catch (Exception e) { ModLog.Error(null, "Story.Ending failed", e); return; }
        if (screen == null)
            return;
        s_endingShown = true;
        screen.Closed += () => GameHost.Services.ResetToTitle();
        ModScreens.Instance.Open(screen);
    }

    // ---------------------------------------------------------------- file select

    private Func<int, string> s_chapter;
    private readonly Dictionary<string, ModImage> s_chapterImages = new();
    private bool s_chapterHooked;
    private readonly int[] kFileRowY = { 0x43, 0x63, 0x83 };   // SelectFile's kSelectFile_Draw_Y

    /// <summary>
    /// A line under each game file's name on the file select screen (the chapter it is at, its world...), from its
    /// file number 1-3 (read its data with <see cref="ModFileData.GetOf{T}"/> or <see cref="GameFile"/>);
    /// null or empty: nothing. In the game's 8x8 letters (A-Z, 0-9, a few signs), 20 letters fit.
    /// </summary>
    public Func<int, string> FileChapter
    {
        get => s_chapter;
        set
        {
            s_chapter = value;
            if (value != null && !s_chapterHooked)
            {
                s_chapterHooked = true;
                EventHub.Instance.Frame.Ended.Subscribe(_ => DrawChapters());
            }
        }
    }

    private void DrawChapters()
    {
        if (s_chapter == null || main_module_index != 0x01)
            return;
        for (int file = 1; file <= 3; file++)
        {
            if (!GameFile.Instance.HasSave(file))
                continue;
            string text;
            try { text = s_chapter(file); }
            catch (Exception e) { ModLog.Error(null, "Story.FileChapter failed", e); continue; }
            if (string.IsNullOrEmpty(text))
                continue;
            if (!s_chapterImages.TryGetValue(text, out var img))
                s_chapterImages[text] = img = ModImage.Text(text.ToUpperInvariant());
            GraphicsRegistry.Instance.DrawHud(img, 0, 0x50, kFileRowY[file - 1] + 0x12);
        }
    }
}
