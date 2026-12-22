using System;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Host.Rendering;

/// <summary>
/// A texture given new pixels at each picture: three of them in turn. Writing into one the graphics card still draws the
/// last picture with makes the game wait for the card, so the two work one after the other instead of side by side (the
/// big world map then showed every other refresh only).
/// </summary>
internal sealed class TextureRing : IDisposable
{
    private readonly Texture2D[] _all = new Texture2D[3];
    private int _at;

    /// <summary>The one last written.</summary>
    public Texture2D Now => _all[_at];

    /// <summary>The next one to write, of this size (its old pixels are of no use: all of it is to be written).</summary>
    public Texture2D Next(GraphicsDevice gd, int w, int h, SurfaceFormat format = SurfaceFormat.Color)
    {
        _at = (_at + 1) % _all.Length;
        ref var t = ref _all[_at];
        if (t == null || t.Width != w || t.Height != h)
        {
            t?.Dispose();
            t = new Texture2D(gd, w, h, false, format);
        }
        return t;
    }

    public void Dispose()
    {
        for (int i = 0; i < _all.Length; i++)
        {
            _all[i]?.Dispose();
            _all[i] = null;
        }
    }
}
