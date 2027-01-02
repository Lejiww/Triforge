using System;
using Microsoft.Xna.Framework;
using Triforge.Modding;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

/// <summary>
/// A scene the game's picture is a part of (<see cref="PictureStage.Show"/>): it says where that picture goes in the window, and draws what is around it or over it:
/// a tracker beside the game, a frame, the room of a streamer's camera.
/// </summary>
/// <example><code>
/// using Microsoft.Xna.Framework;
/// using Triforge.Presentation.Ui;
///
/// class Column : PictureScene   // the game at the right, a column of 300 pixels at the left
/// {
///     public override Rectangle GamePlace(int width, int height) => new(300, 0, width - 300, height);
///     public override void Draw(UiPainter p) => p.Text("Hello", 20, 20, UiTheme.Gold);
///
///     public static void ShowIt() => Game.Ui.Stage.Show(new Column());
/// }
/// </code></example>
public abstract class PictureScene
{
    /// <summary>Where the game's picture goes in a window of that size, in pixels. Asked at each picture: a quick answer. Too small a place, or none: the whole window.</summary>
    public abstract Rectangle GamePlace(int width, int height);

    /// <summary>
    /// The game's picture takes the shape of its place, seeing more or less of the world at the left and the right, so that it fills it. False: it keeps the
    /// shape the player chose, in the middle of its place. Never beyond what the widest screens show, nor in a game played together (the host's shape is everybody's).
    /// </summary>
    public virtual bool TakesShape => true;

    /// <summary>
    /// The game's picture hangs crooked: turned around its middle by that many degrees, as the hands of a clock go (below 0: the other way), 45 at most; 0, as at
    /// first: straight. Asked at each picture, so it can swing. Its HUD is turned with it; what is drawn over the picture (the mods' HD drawings, the menus) stays
    /// straight, <see cref="UiPainter.GamePoint"/> says where a point of the crooked picture shows, and <see cref="GameMouse"/> points at what is seen.
    /// <code>
    /// public override float Turn(int width, int height) =&gt; _struck ? 3.5f : 0;
    /// </code>
    /// </summary>
    public virtual float Turn(int width, int height) => 0;

    /// <summary>
    /// Draws the scene, over the game's picture and under everything else (the mods' drawings of the HUD, the menus), once a picture, the game paused too. What is
    /// outside the game's place is black until it is drawn. What throws is written in the mods' log, and the scene goes away.
    /// </summary>
    public abstract void Draw(UiPainter painter);
}

/// <summary>The window around the game's picture (<c>Game.Ui.Stage</c>): a mod's scene with the game's picture in it. One at a time.</summary>
public sealed class PictureStage
{
    /// <summary>The one PictureStage (<c>Game.Ui</c> gives it).</summary>
    internal static readonly PictureStage Instance = new();

    private PictureStage() { }

    /// <summary>The scene shown, null when there is none.</summary>
    public PictureScene Scene { get; private set; }

    /// <summary>Shows a scene, in the place of another one.</summary>
    public void Show(PictureScene scene) => Scene = scene ?? throw new ArgumentNullException(nameof(scene));

    /// <summary>The game's picture has the whole window again.</summary>
    public void Hide() => Scene = null;

    /// <summary>Hides that one, unless another has its place already.</summary>
    public void Hide(PictureScene scene)
    {
        if (Scene == scene)
            Scene = null;
    }

    // (too small to be played in)
    private const int kLeast = 96;

    /// <summary>The place of the game's picture, null when it has the whole window.</summary>
    internal Rectangle? Place(int width, int height)
    {
        if (Scene is not { } scene)
            return null;
        try
        {
            var place = Rectangle.Intersect(scene.GamePlace(width, height), new Rectangle(0, 0, width, height));
            return place.Width < kLeast || place.Height < kLeast ? null : place;
        }
        catch (Exception ex)
        {
            Fell(scene, ex);
            return null;
        }
    }

    /// <summary>By how much the game's picture is turned, in radians.</summary>
    internal float Turn(int width, int height)
    {
        if (Scene is not { } scene)
            return 0;
        try { return scene.Turn(width, height) is var turn && float.IsFinite(turn) ? MathHelper.ToRadians(Math.Clamp(turn, -45, 45)) : 0; }
        catch (Exception ex)
        {
            Fell(scene, ex);
            return 0;
        }
    }

    internal void Draw(UiPainter painter)
    {
        if (Scene is not { } scene)
            return;
        try { scene.Draw(painter); }
        catch (Exception ex) { Fell(scene, ex); }
        finally
        {
            painter.Alpha = 1;
            painter.Clip(null);
        }
    }

    private void Fell(PictureScene scene, Exception ex)
    {
        ModLog.Error(ModLoader.OwnerOf(scene.GetType().Assembly), "the scene around the game's picture", ex);
        Scene = null;
    }
}
