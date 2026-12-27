using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// How the panel beside the game sees the Real world map or the Parchment: from over the point <paramref name="Eye"/> of
/// the map's plane, <paramref name="Span"/> of its pixels high at the view's middle, leaning back as on the game's screen
/// (WorldMap.fx, Untilt).
/// </summary>
internal readonly record struct PanelMapView(Point Size, bool Dark, Vector2 Eye, float Span)
{
    /// <summary>The world on the plane: its first pixel, and how many (16 of the world's each).</summary>
    private const float kFirst = 128, kSide = 256;
    private const float kTilt = 0.32f, kDistance = 1.6f;   // (the shader's)

    private static readonly float s_cos = MathF.Cos(kTilt), s_sin = MathF.Sin(kTilt);
    private static readonly float s_top = Row(0.5f), s_bottom = -Row(-0.5f);   // how far the view reaches up and down, in spans

    private static float Row(float s) => s * kDistance / (kDistance * s_cos - s * s_sin);
    private static float Depth(float y) => (kDistance + y * s_sin) / kDistance;

    /// <summary>The whole world, or a part of it round a place (in the plane's pixels from the world's corner), as wide as the view
    /// where it can be, seen <paramref name="closer"/> times nearer.</summary>
    public static PanelMapView Of(Point size, bool dark, (float X, float Y)? near, float closer = 1)
    {
        const float close = 0.6f;
        float past = WorldMapArt.Parchment ? 24 : 12;   // round the world: the sheet's border, or the sea
        float aspect = size.X / (float)size.Y, wide = kSide + 2 * past;
        float narrowest = aspect * Depth(-s_bottom);
        float span = Math.Max(wide / (s_top + s_bottom), wide / narrowest);
        if (near != null)
            span = Math.Min(close * span, wide / aspect) / closer;
        float Between(float at, float before, float after)
        {
            float low = kFirst - past + before, high = kFirst + kSide + past - after;
            return low < high ? Math.Clamp(at, low, high) : (low + high) / 2;
        }
        var (x, y) = near ?? (kSide / 2, kSide / 2);
        return new PanelMapView(size, dark, new Vector2(Between(kFirst + x, span * aspect / 2, span * aspect / 2), Between(kFirst + y, span * s_top, span * s_bottom)), span);
    }

    /// <summary>Where a place shows (in the plane's pixels from the world's corner), in the view's pixels.</summary>
    public Vector2 PointOf(float x, float y)
    {
        float up = -(kFirst + y - Eye.Y) / Span, depth = Depth(up);
        float row = up * kDistance * s_cos / (kDistance + up * s_sin);
        return new Vector2(Size.X / 2f + (kFirst + x - Eye.X) / Span / depth * Size.Y, (0.5f - row) * Size.Y);
    }
}

public sealed partial class ShaderPipeline
{
    private RenderTarget2D _panelMap;
    private Texture2D _nothing;

    /// <summary>The Real world map or the Parchment as the panel sees it, the ground alone (no marks); null when it is not
    /// ready yet, or cannot be drawn.</summary>
    internal Texture2D PanelMap(PanelMapView view)
    {
        if (!GameHost.PortAdditions || !LoadWorldMap() || !WorldMapArt.ForPanel(_gd, view.Dark, out var world, out var shore))
            return null;
        if (_nothing == null)
        {
            _nothing = new Texture2D(_gd, 1, 1);
            _nothing.SetData(new[] { Color.Transparent });
        }
        const float lines = 224;
        var fx = _worldMapEffect;
        var labels = MapLook(fx, view.Dark, world, shore, Engine.Settings.SettingsStore.Current.MapFog);
        var picture = new Vector2(lines * view.Size.X / view.Size.Y, lines);
        fx.Parameters["PictureSize"]?.SetValue(picture);
        fx.Parameters["SpriteTexture"]?.SetValue(_nothing);
        fx.Parameters["SpriteMaskTexture"]?.SetValue(_nothing);
        fx.Parameters["MarkCount"]?.SetValue(0f);
        // the game's plane, looked at straight: no perspective of its own
        fx.Parameters["Mode7"]?.SetValue(new Vector3(view.Span / lines, 0, 0));
        fx.Parameters["Mode7Perspective"]?.SetValue(Vector2.Zero);
        fx.Parameters["Mode7Origin"]?.SetValue(new Vector4(0.625f - picture.X / 2, -0.375f - picture.Y / 2, view.Eye.X, view.Eye.Y));
        fx.Parameters["SideSpace"]?.SetValue(0f);
        fx.Parameters["MapZoom"]?.SetValue(1f);
        fx.Parameters["CameraZoom"]?.SetValue(1f);
        fx.Parameters["CameraPan"]?.SetValue(Vector2.Zero);
        fx.Parameters["Fade"]?.SetValue(1f);
        fx.Parameters["StillMix"]?.SetValue(0f);
        fx.Parameters["LabelTexture"]?.SetValue(labels);
        fx.Parameters["LabelsOn"]?.SetValue(labels != null ? 1f : 0f);
        // the birds, the ships and the rest are the game's map's own
        var none = new Vector4(0, 0, 1, -1000);
        foreach (string life in new[] { "EventBirds", "EventBoat", "EventFish", "EventMonster" })
            fx.Parameters[life]?.SetValue(none);
        fx.Parameters["EventNow"]?.SetValue(WorldMapEvents.Now);
        var target = PassTarget(ref _panelMap, view.Size.X, view.Size.Y);
        _gd.SetRenderTarget(target);
        DrawQuad(fx, new Rectangle(Point.Zero, view.Size), view.Size.X, view.Size.Y, SamplerState.AnisotropicClamp);
        return target;
    }
}
