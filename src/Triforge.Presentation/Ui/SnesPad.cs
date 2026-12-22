using System;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The Super Nintendo controller of the buttons screen: its shape in "units" (the picture is 1000 x 500 units), and a
/// picture of it computed pixel by pixel (signed distances, smooth edges, shading) at the size it is shown, laid on
/// the panel's colour along its edges. The highlights (the chosen button, the buttons held) are drawn over it each frame.
/// </summary>
internal static class SnesPad
{
    public const float UnitsW = 1000, UnitsH = 500;   // the body is 450 high, its shadow below

    // Where each SNES button is, and how big (units): what the screen draws its glows on and points its labels at.
    public static readonly Vector2 Dpad = new(250, 245);
    public static readonly Vector2 Face = new(750, 245);
    public const float ButtonR = 42, ArmHalfW = 33, ArmHalfL = 112;

    public static Vector2 Center(SnesButton b) => b switch
    {
        SnesButton.Up => Dpad + new Vector2(0, -78),
        SnesButton.Down => Dpad + new Vector2(0, 78),
        SnesButton.Left => Dpad + new Vector2(-78, 0),
        SnesButton.Right => Dpad + new Vector2(78, 0),
        SnesButton.Select => new Vector2(445, 268),
        SnesButton.Start => new Vector2(555, 268),
        SnesButton.X => Face + new Vector2(0, -85),
        SnesButton.A => Face + new Vector2(85, 0),
        SnesButton.B => Face + new Vector2(0, 85),
        SnesButton.Y => Face + new Vector2(-85, 0),
        SnesButton.L => new Vector2(200, 48),
        SnesButton.R => new Vector2(800, 48),
        _ => new Vector2(500, 225),
    };

    /// <summary>The radius of a button's highlight (units).</summary>
    public static float Radius(SnesButton b) => b switch
    {
        SnesButton.Up or SnesButton.Down or SnesButton.Left or SnesButton.Right => 40,
        SnesButton.Select or SnesButton.Start => 34,
        SnesButton.L or SnesButton.R => 60,
        _ => ButtonR + 6,
    };

    // ---------------------------------------------------------------- the picture

    private static uint[] s_pixels;
    private static int s_w, s_h;

    /// <summary>The controller's picture for a width in pixels (its height out), on the panel's colour. Cached until
    /// the width changes.</summary>
    public static uint[] Picture(int w, out int h)
    {
        h = (int)(w * UnitsH / UnitsW);
        if (s_pixels != null && s_w == w && s_h == h)
            return s_pixels;
        s_w = w; s_h = h;
        s_pixels = Render(w, h);
        return s_pixels;
    }

    private static uint[] Render(int w, int h)
    {
        var px = new uint[w * h];
        float k = w / UnitsW;          // pixels per unit
        float aa = 0.75f / k;          // half a pixel, in units: the edges' smoothing
        var pal = Palette.Pad;
        var bg = UiTheme.Panel.ToVector3();
        uint bgPx = 0xff000000u | (uint)UiTheme.Panel.B << 16 | (uint)UiTheme.Panel.G << 8 | UiTheme.Panel.R;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2((x + 0.5f) / k, (y + 0.5f) / k);
                var c = Shade(p, aa, pal, out float cover);
                if (cover <= 0.004f)
                {
                    px[y * w + x] = bgPx;
                    continue;
                }
                var o = Vector3.Clamp(Vector3.Lerp(bg, c, Math.Clamp(cover, 0, 1)), Vector3.Zero, Vector3.One);   // lit colors go past 1
                px[y * w + x] = 0xff000000u | (uint)(o.Z * 255) << 16 | (uint)(o.Y * 255) << 8 | (uint)(o.X * 255);
            }
        }
        return px;
    }

    private sealed class Palette
    {
        public Vector3 BodyTop, BodyBottom, Shoulder, Well, Dpad, Pill, A, B, X, Y;
        // the four colours of the face buttons, as the rows' button pictures (UiPainter.PadButton)
        public static readonly Palette Pad = new()
        {
            BodyTop = V(214, 214, 220), BodyBottom = V(176, 176, 186), Shoulder = V(140, 140, 152), Well = V(190, 190, 198),
            Dpad = V(52, 52, 58), Pill = V(86, 86, 96),
            A = V(214, 44, 54), B = V(236, 196, 40), X = V(44, 86, 204), Y = V(40, 156, 80),
        };
        private static Vector3 V(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);
    }

    // The color of one point and how much of the pixel the controller (and its shadow) covers.
    private static Vector3 Shade(Vector2 p, float aa, Palette pal, out float cover)
    {
        float dBody = Body(p);
        // drop shadow: the body moved down, blurred
        float dShadow = Body(p - new Vector2(0, 16));
        float shadow = 0.45f * Smooth(28, -10, dShadow);
        var c = Vector3.Zero;
        cover = shadow;

        // shoulder buttons, behind the body
        foreach (int side in new[] { -1, 1 })
        {
            var sc = new Vector2(500 + side * 285, 64);
            float d = RoundRect(Rotate(p - sc, side * 0.17f), new Vector2(128, 34), 34);
            float a = Edge(d, aa);
            if (a > 0)
            {
                float t = Math.Clamp((p.Y - 30) / 70, 0, 1);
                var col = pal.Shoulder * (1.12f - 0.25f * t) * (1 - 0.2f * Smooth(-6, 0, d));
                Over(ref c, ref cover, col, a);
            }
        }

        float aBody = Edge(dBody, aa);
        if (aBody > 0)
        {
            float t = Math.Clamp((p.Y - 40) / 370, 0, 1);
            var col = Vector3.Lerp(pal.BodyTop, pal.BodyBottom, t);
            col *= 1 - 0.18f * Smooth(-14, 0, dBody);                // darker rim
            col += new Vector3(0.05f) * Smooth(-30, -8, dBody) * (1 - t); // light along the top inside
            // the wells: the d-pad's and the face buttons' recesses, the select / start strip
            float dWellL = Circle(p, Dpad, 122), dWellR = Circle(p, Face, 152);
            float dStrip = RoundRect(Rotate(p - new Vector2(500, 268), 0.49f), new Vector2(120, 34), 34);
            float well = MathF.Max(Edge(dWellL, aa), MathF.Max(Edge(dWellR, aa), Edge(dStrip, aa)));
            if (well > 0)
            {
                var wc = pal.Well * (0.94f - 0.10f * Smooth(-18, 0, MathF.Min(dWellL, MathF.Min(dWellR, dStrip))));
                // inner shadow on the upper side of a recess
                wc *= 1 - 0.12f * Smooth(30, -30, p.Y - (dWellL < 0 ? Dpad.Y : dWellR < 0 ? Face.Y : 268));
                col = Vector3.Lerp(col, wc, well);
            }
            // d-pad
            var q = p - Dpad;
            float dCross = MathF.Min(RoundRect(q, new Vector2(ArmHalfL, ArmHalfW), 9), RoundRect(q, new Vector2(ArmHalfW, ArmHalfL), 9));
            float dShadowCross = MathF.Min(RoundRect(q - new Vector2(0, 6), new Vector2(ArmHalfL, ArmHalfW), 9),
                                           RoundRect(q - new Vector2(0, 6), new Vector2(ArmHalfW, ArmHalfL), 9));
            col *= 1 - 0.25f * Edge(dShadowCross, 6);
            float aCross = Edge(dCross, aa);
            if (aCross > 0)
            {
                var dc = pal.Dpad * (1.25f - 0.35f * Math.Clamp((q.Y + ArmHalfL) / (2 * ArmHalfL), 0, 1));
                dc += new Vector3(0.10f) * Smooth(-8, -2, dCross) * (q.Y < 0 ? 1 : 0.3f);   // bevel
                dc *= 1 - 0.30f * (1 - Smooth(14, 26, q.Length()));                          // dimple in the middle
                foreach (var dir in new[] { new Vector2(0, -1), new Vector2(0, 1), new Vector2(-1, 0), new Vector2(1, 0) })
                {
                    // a small raised triangle on each arm
                    var tq = q - dir * 84;
                    var local = new Vector2(Vector2.Dot(tq, new Vector2(-dir.Y, dir.X)), -Vector2.Dot(tq, dir));
                    float tri = Triangle(local, 11);
                    dc *= 1 + 0.18f * Edge(tri, aa);
                }
                col = Vector3.Lerp(col, dc, aCross);
            }
            // select / start
            foreach (float cx in new[] { 445f, 555f })
            {
                var pq = Rotate(p - new Vector2(cx, 268), 0.49f);
                float dsh = RoundRect(pq - new Vector2(0, 5), new Vector2(34, 12), 12);
                col *= 1 - 0.2f * Edge(dsh, 4);
                float dp = RoundRect(pq, new Vector2(34, 12), 12);
                float ap = Edge(dp, aa);
                if (ap > 0)
                {
                    var pc = pal.Pill * (1.2f - 0.4f * Math.Clamp((pq.Y + 12) / 24, 0, 1));
                    col = Vector3.Lerp(col, pc, ap);
                }
            }
            // face buttons: domes lit from the top left
            foreach (var (b, bc) in new[] { (SnesButton.X, pal.X), (SnesButton.A, pal.A), (SnesButton.B, pal.B), (SnesButton.Y, pal.Y) })
            {
                var cc = Center(b);
                float ds = Circle(p, cc + new Vector2(3, 7), ButtonR);
                col *= 1 - 0.30f * Edge(ds, 7);
                float d = Circle(p, cc, ButtonR);
                float ab = Edge(d, aa);
                if (ab > 0)
                {
                    var n = (p - cc) / ButtonR;
                    float lit = Math.Clamp(-0.55f * n.X - 0.75f * n.Y, -1, 1);
                    var bcol = bc * (0.86f + 0.30f * lit);
                    float spec = MathF.Pow(Math.Clamp(1 - (n - new Vector2(-0.38f, -0.45f)).Length() / 0.42f, 0, 1), 2);
                    bcol = Vector3.Lerp(bcol, Vector3.One, 0.55f * spec);
                    bcol *= 1 - 0.22f * Smooth(-6, 0, d);   // rim
                    col = Vector3.Lerp(col, bcol, ab);
                }
            }
            Over(ref c, ref cover, col, aBody);
        }
        return c;
    }

    // Paints a layer of color col and coverage a over what is there (premultiplied "over").
    private static void Over(ref Vector3 c, ref float cover, Vector3 col, float a)
    {
        float n = a + cover * (1 - a);
        if (n > 0)
            c = (col * a + c * cover * (1 - a)) / n;
        cover = n;
    }

    // ---------------------------------------------------------------- shapes (signed distances, units)

    // The "dog bone": two round grips joined by a narrower middle, smoothly.
    private static float Body(Vector2 p)
    {
        float l = Circle(p, Dpad, 205), r = Circle(p, Face, 205);
        float mid = RoundRect(p - new Vector2(500, 245), new Vector2(250, 158), 20);
        return SMin(SMin(l, r, 40), mid, 70);
    }

    private static float Circle(Vector2 p, Vector2 c, float r) => (p - c).Length() - r;

    private static float RoundRect(Vector2 p, Vector2 half, float r)
    {
        var q = new Vector2(MathF.Abs(p.X), MathF.Abs(p.Y)) - half + new Vector2(r);
        return Vector2.Max(q, Vector2.Zero).Length() + MathF.Min(MathF.Max(q.X, q.Y), 0) - r;
    }

    // An upward triangle of the given size centred at the origin (y down).
    private static float Triangle(Vector2 p, float s)
    {
        const float k = 1.7320508f;
        p.X = MathF.Abs(p.X) - s;
        p.Y = -p.Y + s / k;
        if (p.X + k * p.Y > 0)
            p = new Vector2(p.X - k * p.Y, -k * p.X - p.Y) / 2;
        p.X -= Math.Clamp(p.X, -2 * s, 0);
        return -p.Length() * MathF.Sign(p.Y);
    }

    private static Vector2 Rotate(Vector2 p, float a)
    {
        float c = MathF.Cos(a), s = MathF.Sin(a);
        return new Vector2(c * p.X + s * p.Y, -s * p.X + c * p.Y);
    }

    private static float SMin(float a, float b, float k)
    {
        float h = Math.Clamp(0.5f + 0.5f * (b - a) / k, 0, 1);
        return MathHelper.Lerp(b, a, h) - k * h * (1 - h);
    }

    private static float Edge(float d, float soft) => Math.Clamp(0.5f - d / (2 * soft), 0, 1);
    private static float Smooth(float e0, float e1, float x)
    {
        float t = Math.Clamp((x - e0) / (e1 - e0), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
