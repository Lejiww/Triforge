using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Host.Rendering;

/// <summary>An effect's passes drawn once into a tiny picture nobody sees: the graphics driver makes a pass ready the first
/// time it is drawn, a few hundredths of a second each.</summary>
internal static class EffectWarmup
{
    /// <param name="only">The techniques to draw (null: all of them).</param>
    public static void Draw(GraphicsDevice gd, Effect fx, IEnumerable<string> only = null)
    {
        var names = only?.ToHashSet();
        var quad = new VertexPositionColorTexture[3];
        quad[0] = new(new Vector3(0, 0, 0), Color.White, Vector2.Zero);
        quad[1] = new(new Vector3(4, 0, 0), Color.White, Vector2.UnitX);
        quad[2] = new(new Vector3(0, 4, 0), Color.White, Vector2.UnitY);
        using var target = new RenderTarget2D(gd, 4, 4, false, SurfaceFormat.Color, DepthFormat.None);
        gd.SetRenderTarget(target);
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.None;
        gd.RasterizerState = RasterizerState.CullNone;
        fx.Parameters["MatrixTransform"]?.SetValue(Matrix.CreateOrthographicOffCenter(0, 4, 4, 0, 0, 1));
        foreach (var technique in fx.Techniques)
        {
            if (names != null && !names.Contains(technique.Name))
                continue;
            fx.CurrentTechnique = technique;
            foreach (var pass in technique.Passes)
            {
                pass.Apply();
                gd.DrawUserPrimitives(PrimitiveType.TriangleList, quad, 0, 1);
            }
        }
        gd.SetRenderTarget(null);
    }
}
