using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Host;

/// <summary>
/// Small pictures of the game while it is played (the launcher's clips, the options' previews), taken without holding it
/// up. Reading the window back waits for the graphics card to finish everything it was given, then brings millions of
/// pixels over: tens of milliseconds, a refresh or two missed each time. So a picture somebody asks for is drawn into a
/// texture the window's size, shown in the window from there, and made small by the card itself; the small one is read a few
/// pictures later, once the card is long done with it.
/// </summary>
internal sealed class PictureGrab
{
    private const int kWait = 3;   // pictures between drawing a small one and reading it

    private sealed record Asked(int Width, Action<Color[], int, int> Then);

    private readonly List<Asked> _asked = new();
    private readonly Queue<(RenderTarget2D Small, long At, Action<Color[], int, int> Then)> _drawn = new();
    private readonly List<RenderTarget2D> _free = new();
    private readonly List<RenderTarget2D> _steps = new();   // each half the size of the one before
    private RenderTarget2D _whole;
    private long _picture;
    private int _idle;

    /// <summary>The picture about to be drawn wanted, made <paramref name="width"/> wide (its height in proportion, even):
    /// <paramref name="then"/> gets its pixels and size on the game's thread, a few pictures later. The array is the
    /// caller's to keep.</summary>
    public void Ask(int width, Action<Color[], int, int> then) => _asked.Add(new(width, then));

    /// <summary>Before the game's picture is drawn: where to draw it instead of the window (null: the window).</summary>
    public RenderTarget2D Target(GraphicsDevice gd)
    {
        if (_asked.Count == 0)
            return null;
        int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
        if (_whole == null || _whole.Width != w || _whole.Height != h)
        {
            Release();
            _whole = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
        }
        return _whole;
    }

    /// <summary>After it is drawn into <see cref="Target"/>: shown in the window, and its small ones made.</summary>
    public void Shown(GraphicsDevice gd, SpriteBatch batch, Rectangle picture)
    {
        var from = Rectangle.Intersect(picture, _whole.Bounds);
        foreach (var a in _asked)
        {
            if (from.Width < 64 || from.Height < 64)
                break;
            int w = Math.Min(a.Width, from.Width) & ~1, h = Math.Max(2, (int)Math.Round(from.Height * (double)w / from.Width) & ~1);
            Texture2D src = _whole;
            var part = from;
            // by halves while it is more than twice too large (each pixel the mean of four), then to its size
            for (int i = 0; part.Width > w * 2; i++)
            {
                int hw = (part.Width + 1) / 2, hh = (part.Height + 1) / 2;
                if (i == _steps.Count)
                    _steps.Add(null);
                if (_steps[i] is not { } s || s.Width != hw || s.Height != hh)
                {
                    _steps[i]?.Dispose();
                    _steps[i] = new RenderTarget2D(gd, hw, hh, false, SurfaceFormat.Color, DepthFormat.None);
                }
                Copy(gd, batch, src, part, _steps[i], _steps[i].Bounds, SamplerState.LinearClamp);
                src = _steps[i];
                part = _steps[i].Bounds;
            }
            int f = _free.FindIndex(t => t.Width == w && t.Height == h);
            var small = f >= 0 ? _free[f] : new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
            if (f >= 0)
                _free.RemoveAt(f);
            Copy(gd, batch, src, part, small, small.Bounds, SamplerState.LinearClamp);
            _drawn.Enqueue((small, _picture, a.Then));
        }
        _asked.Clear();
        Copy(gd, batch, _whole, _whole.Bounds, null, _whole.Bounds, SamplerState.PointClamp);
    }

    /// <summary>Once a picture: the small ones the card is done with, given to those who asked.</summary>
    public void Read()
    {
        _picture++;
        if (_drawn.Count == 0)
        {
            // nobody asked for a while: the textures (the window's size) given back
            if (_whole != null && ++_idle > 600)
                Release();
            return;
        }
        _idle = 0;
        var (small, at, then) = _drawn.Peek();
        if (_picture - at < kWait)
            return;
        _drawn.Dequeue();   // (one a picture at most)
        var pixels = new Color[small.Width * small.Height];
        small.GetData(pixels);
        _free.Add(small);
        then(pixels, small.Width, small.Height);
    }

    private static void Copy(GraphicsDevice gd, SpriteBatch batch, Texture2D from, Rectangle part, RenderTarget2D to, Rectangle at, SamplerState sampler)
    {
        gd.SetRenderTarget(to);
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, sampler);
        batch.Draw(from, at, part, Color.White);
        batch.End();
    }

    private void Release()
    {
        _whole?.Dispose();
        _whole = null;
        foreach (var t in _steps) t?.Dispose();
        _steps.Clear();
        foreach (var t in _free) t.Dispose();
        _free.Clear();
        _idle = 0;
    }
}
