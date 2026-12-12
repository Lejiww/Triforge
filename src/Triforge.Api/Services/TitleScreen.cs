using System;
using System.IO;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The game's title screen (<c>Game.Ui.Title</c>): the triforce, the logo and the sword (module 0, the intro). Once it
/// waits for the player it turns into the attract mode (the story told) after a while, and Start leaves it for the file
/// select. A mod's menu over it (a <see cref="ModScreen"/> with <see cref="ModScreen.RunsGame"/>) keeps it up with
/// <see cref="Stays"/> and leaves it with <see cref="ToFileSelect"/>.
/// </summary>
public sealed class TitleScreen
{
    /// <summary>The one TitleScreen (<c>Game.Ui</c> gives it).</summary>
    internal static readonly TitleScreen Instance = new();

    private TitleScreen() { }

    /// <summary>The intro is on: the title screen being built or shown (not the attract mode, not the file select).</summary>
    public bool IsShown => main_module_index == 0;

    /// <summary>
    /// The title is all there and waits for the player: the logo up (with its sword, or its subtitle card in the
    /// versions without one), Start taken.
    /// </summary>
    public bool IsWaiting => main_module_index == 0 && (GameCode.Has(CodeDifference.TitleWithoutSword)
        ? submodule_index == 7
        : submodule_index == 8 || submodule_index == 7 && (byte)palette_filter_countdown == 0);   // Intro_FadeInBg's fade done

    /// <summary>The attract mode is on (the story told after the title's wait).</summary>
    public bool IsAttractMode => main_module_index == 0x14;

    /// <summary>
    /// The title keeps waiting instead of turning into the attract mode (set by the mod showing a menu over it; false
    /// gives the game its own wait back). Set for every title until unset.
    /// </summary>
    public bool Stays { get; set; }

    /// <summary>
    /// Leaves the title for the file select, as Start does there (the music fades, the file select builds itself);
    /// false when the title is not on (the attract mode, a game playing).
    /// </summary>
    public bool ToFileSelect()
    {
        if (main_module_index != 0 || submodule_index < 2)
            return false;   // (its first steps clear the memory the file select needs)
        Ending.FadeMusicAndResetSRAMMirror();
        return true;
    }

    private Action<UiPainter> s_own;
    private bool s_drawAdded;
    private static readonly Color kBack = new(22, 13, 19), kName = new(240, 196, 120), kHint = new(235, 222, 214);

    /// <summary>
    /// A title screen of one's own, drawn over the whole game view while the game's title is on (its intro and its
    /// wait); the title then waits for Start (<see cref="Stays"/>: no attract mode, the game's story not being the
    /// mod's). The painter draws in the game view (<see cref="UiPainter.GameView"/>). Null: the game's title again.
    /// </summary>
    public void Replace(Action<UiPainter> draw)
    {
        s_own = draw;
        Stays = draw != null;
        if (draw != null && !s_drawAdded)
        {
            s_drawAdded = true;
            HudDrawings.Instance.Add(p =>
            {
                if (s_own != null && (IsShown || IsAttractMode)) s_own(p);
            });
        }
    }

    /// <summary>A title of one's own: a name on a plain dark screen, "Press Start" under it once the title waits.</summary>
    public void ReplaceWithName(string name) => Replace(p => DrawOwn(p, null, name ?? ""));

    /// <summary>A title of one's own: a picture file (its full path) over the whole view, "Press Start" under it once the title waits.</summary>
    public void ReplaceWithPicture(string path) => Replace(p => DrawOwn(p, path, ""));

    /// <summary>The game's own title is replaced (<see cref="Replace"/>).</summary>
    public bool IsReplaced => s_own != null;

    private void DrawOwn(UiPainter p, string picture, string name)
    {
        var v = p.GameView;
        p.Fill(v, kBack);
        if (picture != null && File.Exists(picture)) p.Photo(picture, v);
        else p.TextCentered(name, v.Center.X, v.Y + v.Height * 0.34f, kName, UiTextSize.Title, 2.2f);
        if (IsWaiting) p.TextCentered("Press Start", v.Center.X, v.Y + v.Height * 0.74f, kHint, UiTextSize.Normal);
    }

    /// <summary>Back to the title from anywhere (as the pause menu's Reset: a game playing is left unsaved).</summary>
    public void Show() => GameHost.Services.ResetToTitle();
}
