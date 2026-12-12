using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Presentation.Ui;

namespace Triforge.Host;

/// <summary>
/// The GD Editor's test getting ready (Triforge.Modding.EditorTest.Covering): a loading screen over the whole window
/// instead of the game's picture, in the Triforge look (the logo, what is got ready, three dots going round), while
/// the game runs its start, its file select and the way to the map at once. It fades out once Link is there.
/// </summary>
internal sealed class TestCover
{
    private double _time, _fade = -1;

    /// <summary>The cover is shown (still getting ready, or fading out).</summary>
    public bool Shown => Modding.EditorTest.Started && (Modding.EditorTest.Covering || _fade >= 0 && _fade < FadeSeconds);

    /// <summary>The cover hides the game: its frames are run at once, silent.</summary>
    public static bool Hiding => Modding.EditorTest.Covering;

    private const double FadeSeconds = 0.35;

    private long _last = Environment.TickCount64;

    public void Update()
    {
        long now = Environment.TickCount64;
        double seconds = Math.Min(0.1, (now - _last) / 1000.0);
        _last = now;
        _time += seconds;
        if (Modding.EditorTest.Covering) _fade = -1;
        else if (_fade < 0) _fade = 0;
        else _fade += seconds;
    }

    public void Draw(SpriteBatch sb, Viewport view)
    {
        if (!UiTheme.Ready) return;
        float alpha = _fade < 0 ? 1f : (float)Math.Max(0, 1 - _fade / FadeSeconds);
        if (alpha <= 0) return;
        int w = view.Width, h = view.Height;
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        sb.Draw(UiTheme.Pixel, new Rectangle(0, 0, w, h), UiTheme.Top * alpha);
        float scale = Math.Clamp(h / 720f, 0.6f, 2f);
        float y = h * 0.30f;
        if (UiTheme.Logo is { } logo)
        {
            float lw = Math.Min(w * 0.5f, 420 * scale), lh = lw * logo.Height / logo.Width;
            sb.Draw(logo, new Rectangle((int)(w / 2f - lw / 2), (int)y, (int)lw, (int)lh), Color.White * alpha);
            y += lh + 36 * scale;
        }
        void Centered(SpriteFont font, string text, Color c, float s)
        {
            var size = font.MeasureString(text) * s;
            sb.DrawString(font, text, new Vector2((int)(w / 2f - size.X / 2), (int)y), c * alpha, 0, Vector2.Zero, s, SpriteEffects.None, 0);
            y += size.Y + 10 * scale;
        }
        Centered(UiTheme.TitleFont, "Getting your test ready", UiTheme.Text, 0.8f * scale);
        Centered(UiTheme.TextFont, Modding.EditorTest.Target, UiTheme.Dim, scale);
        // three dots, the one going on in gold
        y += 14 * scale;
        int on = (int)(_time * 3) % 3;
        float d = 12 * scale, gap = 14 * scale;
        for (int i = 0; i < 3; i++)
        {
            float x = w / 2f + (i - 1) * (d + gap) - d / 2;
            sb.Draw(UiTheme.Circle, new Rectangle((int)x, (int)y, (int)d, (int)d), (i == on ? UiTheme.Gold : UiTheme.PanelLine) * alpha);
        }
        sb.End();
    }
}
