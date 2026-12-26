using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// The HUD at another size than the game's (Ppu.hudPictures), drawn over the game's picture at the window's resolution: its
/// pixels stay sharp at any size.
/// </summary>
public sealed class HudLayer
{
    private readonly GraphicsDevice _gd;
    private readonly SpriteBatch _spriteBatch;

    // One texture a part, sent again only when its pixels change (they rarely do).
    private sealed class Part
    {
        public Texture2D Texture;
        public uint[] Sent;
    }
    private Part[] _parts = Array.Empty<Part>();

    // The colors only: the picture keeps its own alpha (0 where the PPU drew it), which counts when its kept copy is blended
    // over the map as it opens (WorldMapZoom.StillAlpha): the HUD alone would show there.
    private static readonly BlendState s_colors = new()
    {
        ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.InverseSourceAlpha,
        AlphaSourceBlend = Blend.One, AlphaDestinationBlend = Blend.InverseSourceAlpha,
        ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue,
    };

    public HudLayer(GraphicsDevice gd, SpriteBatch spriteBatch)
    {
        _gd = gd;
        _spriteBatch = spriteBatch;
    }

    /// <summary>The picture drawn last has a part of the HUD to draw over it.</summary>
    public static bool Any => ZeldaRtl.Env.ppu.hudPictures.Count != 0;

    /// <summary>Draws the HUD over the game's picture, which is at <paramref name="dest"/> on the target set now.</summary>
    public void Draw(Rectangle dest, int snesWidth, int snesHeight)
    {
        var pictures = ZeldaRtl.Env.ppu.hudPictures;
        if (pictures.Count == 0)
            return;
        // (the textures first: none is changed inside a batch)
        if (_parts.Length < pictures.Count)
            Array.Resize(ref _parts, pictures.Count);
        for (int i = 0; i < pictures.Count; i++)
            Send(_parts[i] ??= new Part(), pictures[i]);
        float px = (float)dest.Width / snesWidth, py = (float)dest.Height / snesHeight;
        // a pixel of the HUD about as small as one of the window: its columns averaged rather than some of them skipped
        var sampler = pictures[0].Scale * Math.Min(px, py) < 2f ? SamplerState.LinearClamp : SamplerState.PointClamp;
        _spriteBatch.Begin(SpriteSortMode.Deferred, s_colors, sampler);
        for (int i = 0; i < pictures.Count; i++)
        {
            var p = pictures[i];
            int x0 = dest.X + (int)MathF.Round(p.X * px), x1 = dest.X + (int)MathF.Round((p.X + p.Width * p.Scale) * px);
            int y0 = dest.Y + (int)MathF.Round(p.Y * py), y1 = dest.Y + (int)MathF.Round((p.Y + p.Height * p.Scale) * py);
            _spriteBatch.Draw(_parts[i].Texture, new Rectangle(x0, y0, x1 - x0, y1 - y0), Color.White);
        }
        _spriteBatch.End();
    }

    private void Send(Part part, Snes.Ppu.HudPicture p)
    {
        if (part.Texture == null || part.Texture.Width != p.Width || part.Texture.Height != p.Height)
        {
            part.Texture?.Dispose();
            part.Texture = new Texture2D(_gd, p.Width, p.Height, false, SurfaceFormat.Color);
            part.Sent = null;
        }
        if (part.Sent != null && part.Sent.AsSpan().SequenceEqual(p.Pixels))
            return;
        part.Sent = (uint[])p.Pixels.Clone();
        part.Texture.SetData(p.Pixels);
    }
}
