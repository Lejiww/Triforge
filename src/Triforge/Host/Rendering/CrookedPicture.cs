using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Presentation;

namespace Triforge.Host.Rendering;

/// <summary>
/// The game's picture hung crooked (Api.PictureScene.Turn): drawn into a target of its own, straight, then turned around its middle into the window. A dark line
/// around it there makes its edges smooth, as the graphics card mixes them with it.
/// </summary>
internal sealed class CrookedPicture
{
    private const int kEdge = 2;
    private RenderTarget2D _target;

    /// <summary>Before the picture is drawn: what it is drawn into, and where in it.</summary>
    public (RenderTarget2D Target, Rectangle Picture) Begin(GraphicsDevice gd, Point size)
    {
        int w = size.X + 2 * kEdge, h = size.Y + 2 * kEdge;
        if (_target == null || _target.Width != w || _target.Height != h)
        {
            _target?.Dispose();
            _target = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
        }
        WindowPicture.Set(gd, _target);
        gd.Clear(Color.Black);
        return (_target, new Rectangle(kEdge, kEdge, size.X, size.Y));
    }

    /// <summary>It is drawn: shown in the window at its place, turned by so much (radians, as the hands of a clock go).</summary>
    public void Show(GraphicsDevice gd, SpriteBatch batch, Rectangle picture, float turn)
    {
        WindowPicture.Set(gd);
        gd.Clear(Color.Black);
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
        batch.Draw(_target, new Vector2(picture.X + picture.Width / 2f, picture.Y + picture.Height / 2f), null, Color.White, turn,
            new Vector2(_target.Width / 2f, _target.Height / 2f), 1, SpriteEffects.None, 0);
        batch.End();
    }
}
