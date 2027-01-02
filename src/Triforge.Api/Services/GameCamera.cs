using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The camera, led by a mod (in cutscenes or not): it travels with the game's own scrolling (its bounds, and
/// outdoors the map's tiles streaming in), so it stays inside the area or the room part Link is in.
/// </summary>
public sealed partial class GameCamera
{
    /// <summary>The one GameCamera (<c>Game</c> gives it).</summary>
    internal static readonly GameCamera Instance = new();

    private GameCamera() { }

    /// <summary>World position of the top left of the game's view.</summary>
    public int X => Triforge.ZeldaGame.FarObjects.ViewX;
    /// <summary>The view's top, world pixels.</summary>
    public int Y => Triforge.ZeldaGame.FarObjects.ViewY;

    /// <summary>
    /// Moves the view toward world point (x, y) (the view's center goes there, as far as the area or room allows),
    /// <paramref name="speed"/> pixels a frame. The camera stays there until <see cref="Follow"/>.
    /// </summary>
    public void PanTo(int x, int y, int speed = 2)
    {
        ExtCamera.Start();
        // The game's camera keeps Link's body (8, 12 below his top left) near the view's center.
        ExtCamera.TargetX = x - 8;
        ExtCamera.TargetY = y - 12;
        ExtCamera.Speed = Math.Max(1, speed);
    }

    /// <summary>Back to following Link (moving there at <paramref name="speed"/> pixels a frame).</summary>
    public void Follow(int speed = 2)
    {
        if (!ExtCamera.Active)
            return;
        ExtCamera.Returning = true;
        ExtCamera.Speed = Math.Max(1, speed);
    }

    /// <summary>A mod leads the camera (until it is back on Link after <see cref="Follow"/>).</summary>
    public bool IsLed => ExtCamera.Active;

    /// <summary>The camera reached the point of <see cref="PanTo"/>, or follows Link again.</summary>
    public bool Arrived => ExtCamera.Arrived;

    /// <summary>
    /// Leads the camera through a scene's shots, one after the other: from where it is, in one smooth curve through their places, each
    /// reached in its own time and with its own zoom. It starts and stops gently and does not stop on the way; two shots of the same
    /// place keep it there. It stays at the last one until <see cref="Follow"/>, or goes on following Link when that is
    /// <see cref="CameraShot.OnLink"/>. In a cutscene: <see cref="Cutscene.Camera"/>.
    /// <code>
    /// Game.Camera.Play(
    ///     new CameraShot(2300, 2840, 90, Zoom: 0.6),    // up over the land, in a second and a half
    ///     new CameraShot(2620, 2700, 120),              // across it
    ///     new CameraShot(2620, 2700, 60, Zoom: 2),      // down to that place
    ///     CameraShot.OnLink(90, zoom: 1));              // and back to Link
    /// </code>
    /// Where it can go: the area or the room Link is in; with the player's Open world option, all the land around it.
    /// </summary>
    public void Play(params CameraShot[] shots)
    {
        ArgumentNullException.ThrowIfNull(shots);
        if (shots.Length == 0)
            return;
        var points = new CameraPath.Point[shots.Length];
        for (int i = 0; i < shots.Length; i++)
        {
            if (shots[i].Zoom is { } zoom && !double.IsFinite(zoom))
                throw new ArgumentOutOfRangeException(nameof(shots));
            points[i] = shots[i].Point;
        }
        ExtCamera.Follow(points);
    }

    // ---------------------------------------------------------------- a mod's own way of following Link

    /// <summary>
    /// The camera follows Link a mod's own way: <paramref name="point"/> is asked each game frame while he is played and gives the
    /// place of the world to look at (null: Link himself), and the view goes there by at most <paramref name="speed"/> pixels a frame
    /// more than Link moves. It scrolls as the game's does: inside the area or the room part he is in, and by his side near its
    /// edges, so that he leaves it as always. He always stays in the picture. It lasts through doors and areas until it
    /// is changed or taken away (null; the camera goes back to him); one at a time, the last one set. <see cref="PanTo"/> and the
    /// cutscenes go before it. When it fails it is taken away, and the mods' log says why.
    /// <code>
    /// // the camera looks ahead, where Link is going
    /// Game.Camera.FollowWith(() =&gt; Game.Link.Facing switch
    /// {
    ///     Facing.Up =&gt; (Game.Link.X + 8, Game.Link.Y - 36),
    ///     Facing.Down =&gt; (Game.Link.X + 8, Game.Link.Y + 60),
    ///     Facing.Left =&gt; (Game.Link.X - 56, Game.Link.Y + 12),
    ///     _ =&gt; (Game.Link.X + 72, Game.Link.Y + 12),
    /// }, speed: 2);
    /// </code>
    /// </summary>
    public void FollowWith(Func<(int X, int Y)?> point, int speed = 4)
    {
        ExtCamera.RuleSpeed = Math.Clamp(speed, 1, 32);
        ExtCamera.Rule = point == null ? null : () =>
        {
            try { return point(); }
            catch (Exception ex)
            {
                ExtCamera.Rule = null;
                Triforge.Modding.ModLog.Write("camera", Triforge.Modding.ModLogLevel.Error, $"Game.Camera.FollowWith failed, the camera follows Link again: {ex.Message}", ex.ToString());
                return null;
            }
        };
    }

    /// <summary>A mod's own way of following Link is set (<see cref="FollowWith"/>).</summary>
    public bool HasOwnFollow => ExtCamera.Rule != null;

    // ---------------------------------------------------------------- nearer and farther away

    /// <summary>How near the camera is now: 1 the game's picture as it is, 2 everything twice as large, 0.5 half as large.</summary>
    public double Zoom => ExtZoom.Zoom;

    /// <summary>
    /// The same in the picture being shown (1 on a screen that has no zoom: the map, the title...). For a drawing at the window's
    /// size (<see cref="HudDrawings"/>): what is placed with <see cref="WorldRegistry.PointOn"/> is as large as the world with
    /// <c>p.GameScale * Game.Camera.ShownZoom</c>.
    /// </summary>
    public float ShownZoom => Presentation.Hd.Lens.ShownZoom;

    /// <summary>
    /// The world is shown as in a mirror, its left on the right: the player asked for it where Link is (their options "Mirrored Light
    /// World", "Mirrored Dark World", "Mirrored dungeons"). Nothing to do in most mods: the game and its places are as ever, the picture
    /// alone is turned around, with what is drawn in the world (its texts stay readable), and left and right are swapped on the
    /// controller. Of use to a map of the mod's own, to turn it around too.
    /// </summary>
    public bool IsMirrored => Triforge.ZeldaGame.MirrorWorld.Here;

    /// <summary>The camera is still coming nearer or going back (<see cref="ZoomTo"/>), or turning to another place (<see cref="ZoomOn"/>).</summary>
    public bool IsZooming => ExtZoom.Moving;

    /// <summary>
    /// How far away the camera can go here (0.5 to 1, for <see cref="ZoomTo"/>). Outdoors it stops where the area fills the picture, with
    /// the player's Open world option the whole land; in a room, once all of it shows. How much the picture can show then, in pixels of
    /// the game (the shape of the player's screen counts):
    /// <code>
    /// double width = (256 + 2 * Game.Graphics.View.Current.Sides) / Game.Camera.FarthestZoom;      // 852 at 16:9 with 0.5, 1120 and more at 21:9
    /// double height = (Game.Graphics.View.Current.Taller ? 240 : 224) / Game.Camera.FarthestZoom;
    /// </code>
    /// </summary>
    public double FarthestZoom => ExtZoom.FarthestHere;

    /// <summary>
    /// Brings the camera nearer (above 1, to 8) or farther away (below 1, to 0.5: twice as much of the world each way), in
    /// <paramref name="frames"/> game frames; 1: as the game has it. 0 frames: at once, also while a room loads or right after a saved
    /// state. What the camera follows is kept in the middle, or the place of <see cref="ZoomOn"/>. The HUD, the texts and the menus keep
    /// their size. Nearer, only the picture changes. Farther away, the enemies of all that shows are awake, as in a wide picture, and it
    /// goes no farther than <see cref="FarthestZoom"/>. It lasts until it is changed, or the game goes back to its title.
    /// <code>
    /// Game.Camera.ZoomTo(2, frames: 45);   // nearer, in three quarters of a second
    /// Game.Camera.ZoomTo(0.6, frames: 60); // far away
    /// Game.Camera.ZoomTo(1);               // and back
    /// </code>
    /// </summary>
    public void ZoomTo(double zoom, int frames = 30)
    {
        if (!double.IsFinite(zoom))
            throw new ArgumentOutOfRangeException(nameof(zoom));
        ExtZoom.ZoomTo(zoom, frames);
    }

    /// <summary>
    /// A zoom looks at this place of the world (world pixels) rather than at what the camera follows, turning to it in
    /// <paramref name="frames"/> frames, as far as the game's picture goes: to a place out of it, lead the camera (<see cref="PanTo"/>).
    /// </summary>
    public void ZoomOn(int x, int y, int frames = 30) => ExtZoom.LookAt((x, y), frames);

    /// <summary>A zoom looks at what the camera follows again (Link, the point it is led to, a mod's own way of following him).</summary>
    public void ZoomOnFollowed(int frames = 30) => ExtZoom.LookAt(null, frames);

    internal void Reset() => ExtCamera.Stop();
}

/// <summary>
/// A shot of <see cref="GameCamera.Play"/>: the place of the world the camera looks at (world pixels, the middle of the picture), how
/// many game frames it takes to get there from the shot before (60 a second), and how near it is then (<see cref="GameCamera.ZoomTo"/>;
/// null: as it was).
/// </summary>
public readonly record struct CameraShot(int X, int Y, int Frames, double? Zoom = null)
{
    private bool IsOnLink { get; init; }

    /// <summary>A shot of Link, wherever he is by then. The last one: the camera follows him again.</summary>
    public static CameraShot OnLink(int frames, double? zoom = null) => new(0, 0, frames, zoom) { IsOnLink = true };

    // (the game's camera keeps Link's body, 8 and 12 below his top left, in the middle)
    internal CameraPath.Point Point => new(X - 8, Y - 12, IsOnLink, Frames, Zoom);
}
