using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Triforge.Snes;

// Port: the mods' pictures drawn in a style (Game.Graphics.DrawWorld with a PictureStyle): turned and resized as the line's
// sprites are put together, and see-through. What is see-through is no pixel of the console's: it is kept beside the picture
// (extMix) and mixed with it once it is finished, or by the program after the HD water, which would cover it.
// Without such a picture nothing here runs.
public partial class Ppu
{
    /// <summary>How a picture is drawn when not as it is.</summary>
    public sealed class ExtStyle
    {
        /// <summary>0 (not seen) to 1.</summary>
        public readonly float Opacity;
        /// <summary>Added to what is under it, as light.</summary>
        public readonly bool Adds;
        /// <summary>Its colors multiplied by these (0-1).</summary>
        public readonly Vector3 Tint;
        /// <summary>Turned (radians, clockwise) and resized around this point, in pixels from its top left corner as it is.</summary>
        public readonly float PivotX, PivotY, Angle, ScaleX, ScaleY;
        /// <summary>The rectangle it covers, from its top left corner as it is.</summary>
        public readonly int Left, Top, Right, Bottom;
        /// <summary>Some of it is mixed with what is under it, whatever its pixels are.</summary>
        public bool IsMixed => Adds || Opacity < 1f;

        // from a pixel of the screen to the picture's: x = Xx * dx + Xy * dy + X0...
        internal readonly float Xx, Xy, X0, Yx, Yy, Y0;

        /// <param name="partX">The part of a pixel its place has beside the whole one (0-1).</param>
        /// <param name="partY">The same down the screen.</param>
        public ExtStyle(int width, int height, float opacity, bool adds, Vector3 tint, float pivotX, float pivotY, float angle, float scaleX, float scaleY, float partX = 0, float partY = 0)
        {
            (Opacity, Adds, Tint) = (opacity, adds, tint);
            (PivotX, PivotY, Angle, ScaleX, ScaleY) = (pivotX, pivotY, angle, scaleX, scaleY);
            if (!(scaleX > 0 && scaleY > 0 && opacity > 0) || !float.IsFinite(scaleX * scaleY * width * height) || !float.IsFinite(angle + pivotX + pivotY))
                return;   // (an empty rectangle: nothing is drawn)
            var (sin, cos) = angle == 0 ? (0f, 1f) : MathF.SinCos(angle);
            float atX = pivotX + partX, atY = pivotY + partY;
            (Xx, Xy) = (cos / scaleX, sin / scaleX);
            (Yx, Yy) = (-sin / scaleY, cos / scaleY);
            X0 = pivotX - Xx * atX - Xy * atY;
            Y0 = pivotY - Yx * atX - Yy * atY;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                float cx = ((i & 1) * width - pivotX) * scaleX, cy = ((i >> 1) * height - pivotY) * scaleY;
                float x = atX + cx * cos - cy * sin, y = atY + cx * sin + cy * cos;
                (x0, x1, y0, y1) = (MathF.Min(x0, x), MathF.Max(x1, x), MathF.Min(y0, y), MathF.Max(y1, y));
            }
            const float kFar = 4096;   // (past any screen)
            (Left, Top) = ((int)MathF.Floor(Math.Clamp(x0, -kFar, kFar)), (int)MathF.Floor(Math.Clamp(y0, -kFar, kFar)));
            (Right, Bottom) = ((int)MathF.Ceiling(Math.Clamp(x1, -kFar, kFar)), (int)MathF.Ceiling(Math.Clamp(y1, -kFar, kFar)));
        }

        private ExtStyle(ExtStyle from,float opacity)
        {
            Opacity=opacity; Adds=from.Adds; Tint=from.Tint;
            (PivotX,PivotY,Angle,ScaleX,ScaleY)=(from.PivotX,from.PivotY,from.Angle,from.ScaleX,from.ScaleY);
            (Left,Top,Right,Bottom)=(from.Left,from.Top,from.Right,from.Bottom);
            (Xx,Xy,X0,Yx,Yy,Y0)=(from.Xx,from.Xy,from.X0,from.Yx,from.Yy,from.Y0);
        }
        public ExtStyle WithOpacity(float factor) => new(this,Math.Clamp(Opacity*factor,0,1));

        /// <summary>The same for a picture <paramref name="times"/> as big (its pivot's place on the screen is the caller's).</summary>
        public ExtStyle Resized(int width, int height, float times) =>
            new(width, height, Opacity, Adds, Tint, PivotX, PivotY, Angle, ScaleX * times, ScaleY * times);
    }

    /// <summary>
    /// What the see-through pictures put over the finished picture, a pixel of the console's each (roomWidth a line): red, green, blue
    /// already multiplied by how much they cover (from the low byte up), then how much of what is under them they hide.
    /// </summary>
    public uint[] extMix;
    /// <summary>This picture has some.</summary>
    public bool extMixed;
    /// <summary>Set before the picture: they are left in <see cref="extMix"/>, for the program to lay.</summary>
    public bool extMixKept;

    // A line's, by the sprite priority they have (0-3), those a sprite is before at that pixel apart (4-7): front to back,
    // the light that reaches the eye and how much is hidden behind it.
    private readonly Vector4[][] _mix = new Vector4[8][];
    private int _mixUsed;
    private int _mixFrom, _mixTo;   // the pixels of the line there are some at

    // The lines each of extObjs is on, close together in memory: looked up at every line of the picture.
    private (int Top, uint Height)[] _extRows = Array.Empty<(int, uint)>();
    private int _extRowCount;

    /// <summary>It is in the picture drawn now: one made for a player alone (<see cref="ExtObj.Viewer"/>) is in their own, and in one for everybody.</summary>
    public static bool Shows(in ExtObj o) => o.Viewer == 0 || ZeldaGame.Partners.ViewOf is var player && (player < 0 || player == o.Viewer - 1);

    private void BeginMix()
    {
        var objs = CollectionsMarshal.AsSpan(extObjs);
        if (_extRows.Length < objs.Length)
            _extRows = new (int, uint)[objs.Length * 2];
        _extRowCount = objs.Length;
        for (int n = 0; n < objs.Length; n++)
        {
            ref var o = ref objs[n];
            _extRows[n] = !Shows(o) ? default : o.Style is { } s ? (o.Y + s.Top, (uint)(s.Bottom - s.Top)) : o.Screen ? (int.MinValue / 2, uint.MaxValue) : (o.Y, (uint)Math.Max(o.Height, 0));
        }
        if (extMixed)
            Array.Clear(extMix);
        extMixed = false;
    }

    // One line of a picture in a style.
    private void EvaluateStyled(ref ExtObj o, int x0, int row, int line, ushort z)
    {
        var s = o.Style;
        if (row < s.Top || row >= s.Bottom)
            return;
        var pixels = o.Image.Pixels;
        var soft = o.Image.Soft;
        var alphas = o.Image.Alpha;
        int from = Math.Max(s.Left, -(x0 + roomSide)), to = Math.Min(s.Right, roomWidth - roomSide - x0);
        bool tinted = s.Tint != Vector3.One;
        int prio = o.Priority & 3;
        // where the line starts in the picture, and only its part inside it (a pixel more at each end: the test below decides)
        float cy = row + 0.5f, lineX = s.Xy * cy + s.X0, lineY = s.Yy * cy + s.Y0;
        Inside(s.Xx, lineX, o.Width, ref from, ref to);
        Inside(s.Yx, lineY, o.Height, ref from, ref to);
        for (int c = from; c < to; c++)
        {
            float cx = c + 0.5f;
            int sx = (int)MathF.Floor(s.Xx * cx + lineX), sy = (int)MathF.Floor(s.Yx * cx + lineY);
            if ((uint)sx >= (uint)o.Width || (uint)sy >= (uint)o.Height)
                continue;
            int at = (o.SrcY + (o.VFlip ? o.Height - 1 - sy : sy)) * o.Image.Width + o.SrcX + (o.HFlip ? o.Width - 1 - sx : sx);
            float alpha = s.Opacity;
            ushort px;
            if (alphas != null)
            {
                if (alphas[at] == 0)
                    continue;
                px = soft[at];
                alpha *= alphas[at] / 255f;
            }
            else
            {
                px = pixels[at];
                if ((px & 0x8000) == 0)
                    continue;
            }
            if (o.Flash)   // halfway to white
                px = (ushort)(((px & 0x7bde) >> 1) + 0x3def);
            if (tinted)
                px = (ushort)((int)((px & 31) * s.Tint.X + 0.5f) | (int)((px >> 5 & 31) * s.Tint.Y + 0.5f) << 5 | (int)((px >> 10 & 31) * s.Tint.Z + 0.5f) << 10);
            int dst = x0 + c + roomSide;
            int there = objBuffer[dst] & 0xff;
            bool behind = there != 0 && (objOver[dst] || !(o.Front || InRects(o.FrontRects, o.X + c, line)));
            px = ObjColor(px);
            if (alpha >= 1f && !s.Adds)
            {
                if (behind)
                    continue;
                objBuffer[dst] = z;
                extObjColor[dst] = px;
                objOver[dst] = objOverLine = extObjLine = true;
                continue;
            }
            int of = behind ? prio + 4 : prio;
            var mix = _mix[of] ??= new Vector4[roomWidth];
            _mixUsed |= 1 << of;
            if (dst < _mixFrom)
                _mixFrom = dst;
            if (dst >= _mixTo)
                _mixTo = dst + 1;
            ref var m = ref mix[dst];
            float share = (1f - m.W) * alpha;
            m += new Vector4((px & 31) * share, (px >> 5 & 31) * share, (px >> 10 & 31) * share, s.Adds ? 0f : share);
        }
    }

    // The columns c for which step * (c + 0.5) + start is in 0..size, and one more on each side.
    private static void Inside(float step, float start, int size, ref int from, ref int to)
    {
        if (MathF.Abs(step) < 1e-4f)
            return;
        float a = -start / step, b = (size - start) / step;
        if (a > b)
            (a, b) = (b, a);
        from = Math.Max(from, (int)Math.Clamp(a - 2, -1e6f, 1e6f));
        to = Math.Min(to, (int)Math.Clamp(b + 2, -1e6f, 1e6f));
    }

    // The line's see-through pixels, those nothing of the picture is before, put in extMix.
    private void EndMixLine(int y)
    {
        int used = _mixUsed, first = _mixFrom, end = _mixTo;
        (_mixUsed, _mixFrom, _mixTo) = (0, roomWidth, 0);
        if (y >= 1 && y <= roomLines && IsScreenEnabled(0, 4))
        {
            var into = extMix.AsSpan((y - 1) * roomWidth, roomWidth);
            bool flat = mode != 7;   // (of mode 7's picture nothing is known here: no plane is before a sprite there)
            float light = Math.Min((int)brightness, 15) / 15f * 255f / 31f;
            var scale = new Vector4(light, light, light, 255f);
            // those of this line, the highest priority first, and what each needs the picture's to be under
            Span<(int Of, int Under)> layers = stackalloc (int, int)[8];
            int count = 0;
            for (int prio = 3; prio >= 0; prio--)
                for (int of = prio; of < 8; of += 4)
                    if ((used & 1 << of) != 0)
                        layers[count++] = (of, flat ? SpritePrioToPrio(prio, true) >> 4 : 0xf);
            layers = layers[..count];
            bool one = count == 1 && layers[0].Of < 4;
            var win = GetWindows(0, 4);
            var colors = PpuWindowsCalc(5);
            int clipped = clipMode switch { 0 => 0, 1 => ~colors.bits, 2 => colors.bits, _ => 0xff };   // (as cw_clip_math's: where the picture is made black)
            for (int w = 0; w < win.nr; w++)
            {
                if ((win.bits & 1 << w) != 0)
                    continue;
                int cw = 0;
                int last = Math.Min(win.edges[w + 1], end - roomSide);
                for (int x = Math.Max(win.edges[w], first - roomSide); x < last; x++)
                {
                    int i = x + roomSide;
                    int main = bgBuffers[0][i];
                    Vector4 sum = default;
                    if (one)
                    {
                        if (main >> 12 <= layers[0].Under)
                            sum = _mix[layers[0].Of][i];
                    }
                    else
                    {
                        bool sprite = !flat || (main >> 8 & 0xf) is 4 or 6;   // (a sprite there: over those it is before)
                        foreach (var (of, under) in layers)
                            if (main >> 12 <= under && !(sprite && of >= 4))
                                sum += _mix[of][i] * (1f - sum.W);
                    }
                    if (sum == default)
                        continue;
                    while (cw < colors.nr - 1 && x >= colors.edges[cw + 1])
                        cw++;
                    if ((clipped & 1 << cw) != 0)
                        sum = new Vector4(0, 0, 0, sum.W);
                    // (to four bytes, rounded, 255 at the most)
                    var whole = Vector128.ConvertToInt32(Vector128.Min((sum * scale).AsVector128() + Vector128.Create(0.5f), Vector128.Create(255f))).AsUInt32();
                    into[i] = whole[0] | whole[1] << 8 | whole[2] << 16 | whole[3] << 24;
                    extMixed = true;
                }
            }
        }
        for (int n = 0; n < 8; n++)
            if ((used & 1 << n) != 0)
                Array.Clear(_mix[n], first, end - first);
    }

    /// <summary>Lays <see cref="extMix"/> over a finished picture (BGR0, <paramref name="scale"/> times the console's size).</summary>
    public void LayMix(byte[] pixels, int pitch, int scale)
    {
        var to = MemoryMarshal.Cast<byte, uint>(pixels.AsSpan());
        int width = 256 + extraLeftRight * 2, stride = pitch / 4;
        for (int y = 0; y < roomLines && (y + 1) * scale * stride <= to.Length; y++)
        {
            var line = extMix.AsSpan(y * roomWidth + roomSide - extraLeftRight, width);
            for (int x = line.IndexOfAnyExcept(0u); x >= 0 && x < width; x++)
            {
                uint m = line[x];
                if (m == 0)
                    continue;
                uint keep = 255 - (m >> 24);
                for (int sy = 0; sy < scale; sy++)
                    for (int sx = 0; sx < scale; sx++)
                    {
                        ref uint p = ref to[(y * scale + sy) * stride + x * scale + sx];
                        // (x * 257 >> 16: divided by 255)
                        uint r = Math.Min(255, ((p >> 16 & 0xff) * keep * 257 + 0x8000 >> 16) + (m & 0xff));
                        uint g = Math.Min(255, ((p >> 8 & 0xff) * keep * 257 + 0x8000 >> 16) + (m >> 8 & 0xff));
                        uint b = Math.Min(255, ((p & 0xff) * keep * 257 + 0x8000 >> 16) + (m >> 16 & 0xff));
                        p = p & 0xff000000 | r << 16 | g << 8 | b;
                    }
            }
        }
    }

    /// <summary>Every line is drawn: what is see-through laid over them, unless the program does it.</summary>
    public void EndDrawing()
    {
        if (extMixed && !extMixKept)
            LayMix(renderBuffer, (int)renderPitch, GetCurrentRenderScale(renderFlags));
    }
}
