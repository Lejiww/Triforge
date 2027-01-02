using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// The places' names on the world map (Effects: Place names): each world's names drawn once, where the places are,
/// into a picture of the world (2048 x 2048, a pixel for 2 of the world's) - R the letters, G their outline - that the
/// map's shader lays on the Real world map (white, outlined) or inks on the Parchment.
/// </summary>
public static class WorldMapLabels
{
    private const int Size = 2048;
    private static readonly RenderTarget2D[] s_labels = new RenderTarget2D[2];
    private static readonly bool[] s_mirrored = new bool[2];
    private static SpriteFont s_font;
    private static bool s_failed;

    /// <summary>The names' picture of world <paramref name="w"/> (0 Light, 1 Dark), made the first time; null if it cannot be.</summary>
    public static Texture2D For(int w, GraphicsDevice gd, ContentManager content, SpriteBatch batch)
    {
        if (s_failed)
            return null;
        bool mirrored = MirrorWorld.Here;
        if (s_labels[w] is { } made)
        {
            if (s_mirrored[w] == mirrored)
                return made;
            made.Dispose();
            s_labels[w] = null;
        }
        try
        {
            s_font ??= content.Load<SpriteFont>(Language.Writes('\u4e00', '\u9fff') ? "Fonts/HanMapNames" : "Fonts/MapNames");
            var rt = new RenderTarget2D(gd, Size, Size, false, SurfaceFormat.Color, DepthFormat.None);
            var old = gd.GetRenderTargets();
            gd.SetRenderTarget(rt);
            gd.Clear(Color.Transparent);
            // Additive blending builds a saturated mask in each channel: letters in R, outline in G.
            batch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp);
            var turned = mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None;   // (to be read on a mirrored map)
            const float scale = 0.74f;   // the letters about 70 world pixels high
            foreach (var (x, y, english) in Triforge.Presentation.Hd.MapPlaceNames.Now[w])   // (the game data's own, else Triforge's)
            {
                string name = Language.Say(english);
                var size = s_font.MeasureString(name) * scale;
                var at = new Vector2(x / 2f, y / 2f) - size / 2;
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                        if (dx * dx + dy * dy <= 10)
                            batch.DrawString(s_font, name, at + new Vector2(dx, dy), new Color(0, 255, 0, 255), 0, Vector2.Zero, scale, turned, 0);
                batch.DrawString(s_font, name, at, new Color(255, 0, 0, 255), 0, Vector2.Zero, scale, turned, 0);
            }
            batch.End();
            gd.SetRenderTargets(old);
            s_mirrored[w] = mirrored;
            return s_labels[w] = rt;
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("worldmaplabels", $"the world map's names: {ex.Message}");
            s_failed = true;
            return null;
        }
    }
}
