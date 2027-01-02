using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Presentation.Ui;

/// <summary>Size of text: the help and details, the lists, the titles.</summary>
public enum UiTextSize { Small, Normal, Large, Title }

/// <summary>
/// Drawing of the HD screens at the window's size: the theme's background, panels, text (any letter the font has,
/// '?' for the others), wrapping, icons, toggles, arrows, pictures. Positions are window pixels; <see cref="S"/> is
/// the scale of the design (1 at a 720-pixel high window) to size things with. Used between Begin and End.
/// </summary>
public sealed class UiPainter
{
    private readonly SpriteBatch _sb;
    private readonly GraphicsDevice _gd;
    private readonly List<Texture2D> _pool;
    private int _poolUsed;

    /// <summary>The window's width, pixels (for a drawing of the HUD at another size, <see cref="DrawAt"/>: as many of those it draws with).</summary>
    public int Width { get; private set; }
    /// <summary>The window's height, pixels.</summary>
    public int Height { get; private set; }
    /// <summary>The scale of the design: 1 when the design's 1280 x 720 just fits the window, more in a bigger window. Multiply sizes by it.</summary>
    public float S { get; internal set; }

    /// <summary>
    /// What <paramref name="draw"/> draws, its texts and <see cref="S"/> with them, so many times as large: for a player's part of the window on a split
    /// screen, where everything is smaller and must still be read.
    /// </summary>
    public void Larger(float times, Action draw)
    {
        float s = S;
        S *= times;
        try { draw(); }
        finally { S = s; }
    }

    /// <summary>
    /// The screen is used with the fingers (a phone, no controller connected), and it is one made for them: it has no key to
    /// explain (<c>Hints</c> draws nothing), and what is tapped is big enough for a finger, 44 * <see cref="S"/> high or more.
    /// </summary>
    public bool Touching { get; internal set; }
    /// <summary>The opacity everything is drawn with, 0 to 1 (1: opaque); the screens' fades set it.</summary>
    public float Alpha { get; set; } = 1;
    /// <summary>The screens' clock in seconds, to animate with.</summary>
    public double Time { get; }

    /// <summary>Where the game's picture is in the window (window pixels).</summary>
    public Rectangle GameView { get; internal set; }
    internal int GameWidth = 256, GameHeight = 224;
    // Drawn under the HUD, into the world's picture: before a mod's own zoom (Hd.Lens).
    internal bool Under;

    /// <summary>
    /// A point of the game's 256-wide view (game pixels: the wide sides are negative / past 256, as Game.Link.ScreenX)
    /// in window pixels, e.g. to draw around Link. Where the picture hangs crooked (Game.Ui.Stage), the point as it shows there.
    /// </summary>
    public Vector2 GamePoint(float x, float y) => Turned(new Vector2(
        Whole.View.X + (x + (GameWidth - 256) / 2f) * Whole.View.Width / GameWidth,
        Whole.View.Y + y * Whole.View.Height / GameHeight)) / _size;

    // (only what is drawn over the game's picture in the window: another picture of the game's is straight)
    private Vector2 Turned(Vector2 at, bool back = false) =>
        HudPlaces.Turned == 0 || Under || !HudPlaces.View.Window.Contains(Whole.View) ? at : HudPlaces.AsTurned(at, back);

    // A part of the game's picture (0 to 1 across, 0 to 1 down) in window pixels.
    internal Vector2 PicturePoint(Vector2 part) => Turned(new Vector2(Whole.View.X + part.X * Whole.View.Width, Whole.View.Y + part.Y * Whole.View.Height)) / _size;

    // The other way round.
    internal Vector2 PictureOf(Vector2 at) => (Turned(at * _size, back: true) - Whole.View.Location.ToVector2()) / Whole.View.Size.ToVector2();
    internal Vector2 GameOf(Vector2 at) => PictureOf(at) * new Vector2(GameWidth, GameHeight) - new Vector2((GameWidth - 256) / 2f, 0);

    /// <summary>
    /// Window pixels per game pixel. A drawing of the HUD that is to be as big as the game's own there multiplies it by the HUD's
    /// size (Game.Ui.Hud.Size).
    /// </summary>
    public float GameScale => Whole.View.Height / (float)GameHeight / _size;

    /// <summary>
    /// The top right corner left free over the game (window pixels): under the signs the game shows there itself (the time
    /// played, the frames per second, the sound off, the game sped up) and beside the touch screen's buttons. What a mod keeps
    /// in that corner is drawn left of this point and down from it.
    /// </summary>
    public Vector2 Corner
    {
        get
        {
            float px = Whole.View.Width / (float)GameWidth;
            var free = Input.TouchPad.ClearCorner(Whole.View, (int)(56 * px), (int)(30 * px));
            int counters = PerfCounter.ScreenHeight;
            return new Vector2(free.Right - AudioIcons.Margin * px, free.Y + (AudioIcons.Margin + (counters != 0 ? counters + 2 : 0) + AudioIcons.Height) * px) / _size;
        }
    }

    /// <summary>
    /// How high what is drawn over the game must be to be tapped with a finger (window pixels), about the height of the
    /// buttons drawn on the touch screen; 0 when the game is not played by touch.
    /// </summary>
    public float FingerHeight => Input.TouchPad.Shown ? Math.Min(40 * Input.TouchPad.Density, Whole.Height * 0.12f) / _size : 0;

    /// <summary>
    /// The bottom left corner over the game, where what is said is written: the height its lines start from, going up
    /// (window pixels: the window's foot until something is written there). A mod that writes there does it above this
    /// height, then puts it at the top of its own lines: those of the next mod stand over them.
    /// </summary>
    public float Foot { get; set; }

    /// <summary>
    /// The height <paramref name="y"/> of what a mod draws at the top of the picture's middle, or lower while the card of an
    /// achievement reaches it (it shows at the right, under the HUD: a narrow picture only): it goes down under that card, and back.
    /// </summary>
    public float UnderAchievement(float y) => UnderAchievement(y, Width * 0.25f, Width * 0.75f);

    /// <summary>
    /// The height <paramref name="y"/> of what a mod draws between <paramref name="left"/> and <paramref name="right"/> (window
    /// pixels), or lower while the card of an achievement shows there: it goes down under that card as it comes, and back.
    /// </summary>
    public float UnderAchievement(float y, float left, float right) =>
        !Moved && AchievementToast.Place is { IsEmpty: false } card && card.X < right * _size && card.Right > left * _size
        ? MathHelper.Lerp(y, Math.Max(y, card.Bottom / _size + 10 * S), AchievementToast.Presence) : y;

    internal UiPainter(SpriteBatch sb, GraphicsDevice gd, List<Texture2D> pool, double time)
    {
        _sb = sb;
        _gd = gd;
        _pool = pool;
        Time = time;
        Width = gd.Viewport.Width;
        Height = gd.Viewport.Height;
        Foot = Height;
        S = Math.Min(Height / 720f, Width / 1280f);   // the design's 1280 x 720 fits, whatever the window's shape
    }

    internal void Begin() => Begin(BlendState.AlphaBlend, SamplerState.LinearClamp);
    private void Begin(BlendState blend, SamplerState sampler) => _sb.Begin(SpriteSortMode.Deferred, blend, sampler, null, Raster, null, _to);

    private static readonly RasterizerState s_scissor = new() { ScissorTestEnable = true, CullMode = CullMode.None };
    private bool _clipped;
    private RasterizerState Raster => _clipped ? s_scissor : null;

    /// <summary>From now on only what falls inside <paramref name="r"/> is drawn (a scrolled panel); null: everywhere again.</summary>
    public void Clip(Rectangle? r)
    {
        _sb.End();
        _clipped = r != null;
        _clip = r;
        if (r is Rectangle c)
        {
            c = WhereShown(c);
            c.Offset(_gd.Viewport.X, _gd.Viewport.Y);   // (the cut is counted from the window's corner)
            _gd.ScissorRectangle = Rectangle.Intersect(c, _gd.Viewport.Bounds);
        }
        Begin();
    }
    internal void End() => _sb.End();

    // ---- A drawing of the HUD the player moved, or has at another size (HudDrawing) ----

    private Point _by;
    private float _size = 1;
    private (int Width, int Height, Rectangle View) _whole;   // the window itself, while a drawing has it at another size
    private Matrix? _to;
    private Rectangle? _clip;

    private (int Width, int Height, Rectangle View) Whole => _size == 1 ? (Width, Height, GameView) : _whole;

    /// <summary>
    /// The player put this drawing at a place of their own (the options' Move the HUD): it shows there by itself. What it makes
    /// way for at its usual place is not in its way there.
    /// </summary>
    public bool Moved { get; internal set; }

    /// <summary>
    /// Where a box of this drawing shows in the window, moved by the player or not, at any size: for what is clicked or tapped on it.
    /// </summary>
    /// <param name="drawn">The box as the mod draws it, window pixels.</param>
    public Rectangle WhereShown(Rectangle drawn)
    {
        if (_size != 1)
        {
            int x = (int)MathF.Round(drawn.X * _size), y = (int)MathF.Round(drawn.Y * _size);
            drawn = new Rectangle(x, y, (int)MathF.Round(drawn.Right * _size) - x, (int)MathF.Round(drawn.Bottom * _size) - y);
        }
        drawn.Offset(_by);
        return drawn;
    }

    /// <summary>
    /// From now on everything is drawn <paramref name="size"/> times as big, then that far from where it is said to be. What draws has a
    /// window as many times smaller, the game's view in it too: what it keeps from a side, from a corner or on a point of the
    /// game stays there, only bigger.
    /// </summary>
    internal void DrawAt(float size, Point by)
    {
        if (by == _by && size == _size)
            return;
        End();
        if (size != _size)
        {
            int Less(int v) => (int)MathF.Round(v / size);
            var whole = Whole;
            Foot = Foot * _size / size;
            (_whole, _size) = (whole, size);
            var v = whole.View;
            (Width, Height, GameView) = size == 1 ? whole : (Less(whole.Width), Less(whole.Height), new Rectangle(Less(v.X), Less(v.Y), Less(v.Right) - Less(v.X), Less(v.Bottom) - Less(v.Y)));
        }
        _by = by;
        _to = size != 1 ? Matrix.CreateScale(size, size, 1) * Matrix.CreateTranslation(by.X, by.Y, 0) : by == Point.Zero ? null : Matrix.CreateTranslation(by.X, by.Y, 0);
        Begin();
    }

    /// <summary>The box of all that was drawn since it was emptied, where it is said to be.</summary>
    internal Rectangle Seen { get; set; }

    private void See(Rectangle r, Color c)
    {
        if (c.A == 0 || r.Width <= 0 || r.Height <= 0)
            return;
        if (_clip is { } clip)
            r = Rectangle.Intersect(r, clip);
        if (!r.IsEmpty)
            Seen = Seen.IsEmpty ? r : Rectangle.Union(Seen, r);
    }

    // a picture, all of it or a part
    private void Put(Texture2D tex, Rectangle to, Rectangle? part, Color c, SpriteEffects turned = SpriteEffects.None)
    {
        See(to, c);
        _sb.Draw(tex, to, part, c, 0, Vector2.Zero, turned, 0);
    }

    private float Write(SpriteFont f, string text, float x, float y, Color c, float scale)
    {
        var at = new Vector2(MathF.Round(x), MathF.Round(y));
        var size = f.MeasureString(text) * scale;
        See(new Rectangle((int)at.X, (int)at.Y, (int)MathF.Ceiling(size.X), (int)MathF.Ceiling(size.Y)), c);
        // (what lies in the world is mirrored with it: its words are to be read as ever)
        _sb.DrawString(f, text, at, c, 0, Vector2.Zero, scale, Under && Hd.Lens.IsMirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        return size.X;
    }

    /// <summary>
    /// From now on the window is only that part of it (all of it: the whole again): a mod's screen beside the touch
    /// screen's buttons. Everything drawn and measured is in that part.
    /// </summary>
    internal void Within(Rectangle part)
    {
        var now = _gd.Viewport.Bounds;
        if (now == part)
            return;
        _sb.End();
        GameView = GameView with { X = GameView.X + now.X - part.X, Y = GameView.Y + now.Y - part.Y };
        _gd.Viewport = new Viewport(part);
        (Width, Height, Foot) = (part.Width, part.Height, part.Height);
        S = Math.Min(Height / 720f, Width / 1280f);
        Begin();
    }

    /// <summary>The part of the window drawn in now (<see cref="Within"/>).</summary>
    internal Rectangle Window => _gd.Viewport.Bounds;

    // ---- Background ----

    private static readonly (float x, float y, float speed, float size, float phase, bool gold)[] s_sparkles = MakeSparkles();

    private static (float, float, float, float, float, bool)[] MakeSparkles()
    {
        var r = new Random(1);
        var a = new (float, float, float, float, float, bool)[60];
        for (int i = 0; i < a.Length; i++)
            a[i] = ((float)r.NextDouble(), (float)r.NextDouble(), 0.02f + (float)r.NextDouble() * 0.05f, 3 + (float)r.NextDouble() * 6,
                    (float)(r.NextDouble() * Math.PI * 2), r.Next(3) != 0);
        return a;
    }

    /// <summary>The theme's background over the whole window (opacity: over the game): the night sky, or one color in the Classic style.</summary>
    public void Background(float opacity = 1)
    {
        if (!UiStyle.Classic)
        {
            var all = new Rectangle(0, 0, Width, Height);
            Fill(all, UiTheme.Top * opacity);   // (and what Fill does over the whole window)
            Clouds(all, night: true, opacity);
            return;
        }
        Fill(new Rectangle(0, 0, Width, Height), UiTheme.Top * opacity);   // flat, the Triforge look
    }

    /// <summary>A soft glow (an ellipse fading out) centerd at c.</summary>
    public void Glow(Vector2 c, float rx, float ry, Color color) =>
        _sb.Draw(UiTheme.Dot, new Rectangle((int)(c.X - rx), (int)(c.Y - ry), (int)(2 * rx), (int)(2 * ry)), color * Alpha);

    /// <summary>The logo with its height <paramref name="height"/>, its top left at (x, y); returns its width.</summary>
    public float Logo(float x, float y, float height)
    {
        var l = UiTheme.Logo;
        if (l == null)
            return 0;
        float w = height * l.Width / l.Height;
        Put(l, new Rectangle((int)x, (int)y, (int)w, (int)height), null, Color.White * Alpha);
        return w;
    }

    // ---- Shapes ----

    /// <summary>A rectangle filled with a color.</summary>
    public void Fill(Rectangle r, Color c)
    {
        // (over the whole window: the help of the keys drawn before is covered, the mouse does not press it any more)
        if (KeyAreas is { Count: > 0 } && r.X <= 0 && r.Y <= 0 && r.Right >= Width && r.Bottom >= Height)
            KeyAreas.Clear();
        Put(UiTheme.Pixel, r, null, c * Alpha);
    }

    /// <summary>A panel: dark inside, a frame (of worked metal, a little outside the panel; a thin line in the Classic style).</summary>
    public void Panel(Rectangle r, Color? accent = null)
    {
        if (!UiStyle.Classic)
        {
            Panel(r, accent == UiTheme.Bad ? UiMetal.Red : accent == null ? UiMetal.Copper : UiMetal.Gold);
            return;
        }
        Fill(r, UiTheme.Panel);
        Frame(r, UiTheme.PanelLine, Math.Max(1, (int)MathF.Round(2 * S)));
    }

    /// <summary>A rounded rectangle filled with <paramref name="c"/> (corners of radius <paramref name="radius"/>).</summary>
    public void Round(Rectangle r, Color c, float radius) => Fill(r, c);   // square, the Triforge look

    /// <summary>A rounded rectangle's frame (about 1.5 pixels at the UI's scale).</summary>
    public void RoundFrame(Rectangle r, Color c, float radius) => Frame(r, c, Math.Max(1, (int)MathF.Round(2 * S)));   // square

    /// <summary>A test's: told of each ring drawn (TF_REACH), null: none.</summary>
    internal static Action<Rectangle> RingedAt;

    /// <summary>The chosen thing's ring: gold, and a light around it (white outside, dark inside in the Classic style).</summary>
    public void Ringed(Rectangle r)
    {
        RingedAt?.Invoke(r);
        int t = Math.Max(2, (int)MathF.Round(3 * S));
        if (!UiStyle.Classic)
        {
            t = Math.Max(2, (int)MathF.Round(2 * S));
            Halo(r);
            Frame(new Rectangle(r.X - t, r.Y - t, r.Width + 2 * t, r.Height + 2 * t), UiTheme.RingColor, t);
            return;
        }
        Frame(new Rectangle(r.X - t, r.Y - t, r.Width + 2 * t, r.Height + 2 * t), UiTheme.RingColor, t);
        Frame(r, UiTheme.RingGap, t);
    }

    // ---- The new style's own (UiStyle; Classic: as the screens drew them before) ----

    // One of the pictures' pixels on the screen, whole: the window's size over the design's.
    private int Px => Math.Max(1, (int)MathF.Round(1.8f * S));

    /// <summary>A panel framed in that metal (the Classic style has one frame for all).</summary>
    internal void Panel(Rectangle r, UiMetal metal, bool night = false)
    {
        if (UiStyle.Classic)
        {
            Panel(r);
            return;
        }
        int px = Px, line = UiStyle.FrameLine * px;
        var box = new Rectangle(r.X - line / 2, r.Y - line / 2, r.Width + line / 2 * 2, r.Height + line / 2 * 2);
        Fill(new Rectangle(box.X, box.Bottom, box.Width, 3 * px), Color.Black * 0.45f);
        Fill(r, UiTheme.Panel);
        Clouds(r, night);
        Border(UiStyle.Frame(metal, px), box, UiStyle.FrameEdge * px);
    }

    // The cloudy inside, over and over in a box.
    internal void Clouds(Rectangle r, bool night, float opacity = 1)
    {
        int px = Math.Max(2, 2 * Px - 1);
        if (UiStyle.Effects)
        {
            _sb.End();
            int dot = UiStyle.Style == Engine.Settings.MenuStyle.Forest ? Math.Max(1, px * 2 / 3) : px;   // (leaves need finer ones)
            var living = UiEffects.Picture(_gd, _sb, r, dot, Width, Height, Time);
            Begin(BlendState.AlphaBlend, SamplerState.PointClamp);
            if (living != null)
                Put(living, new Rectangle(r.X, r.Y, living.Width * dot, living.Height * dot), new Rectangle(0, 0, living.Width, living.Height), Color.White * (Alpha * opacity));
            _sb.End();
            Begin();
            if (living != null)
                return;
        }
        Tiled(UiStyle.Clouds(night, px), r, 0, opacity);
        // (it drifts by whole pixels of the screen, once around in half a minute)
        if (UiStyle.Drift(night, px) is { } drift)
            Tiled(drift, r, (int)(Time / 32 % 1 * drift.Width), opacity);
    }

    // A picture over and over in a box, that far to the left.
    private void Tiled(Texture2D tex, Rectangle r, int left, float opacity)
    {
        int side = tex.Width;
        for (int y = r.Y; y < r.Bottom; y += side)
            for (int x = r.X, from = left; x < r.Right; from = 0)
            {
                int w = Math.Min(side - from, r.Right - x), h = Math.Min(side, r.Bottom - y);
                Put(tex, new Rectangle(x, y, w, h), new Rectangle(from, 0, w, h), Color.White * (Alpha * opacity));
                x += w;
            }
    }

    // A square picture's edges and corners around a box, at their own size: the edges over and over, never stretched.
    private void Border(Texture2D tex, Rectangle r, int edge)
    {
        int n = tex.Width, run = n - 2 * edge;
        var c = Color.White * Alpha;
        if (r.Width < 2 * edge || r.Height < 2 * edge)
            return;
        for (int x = r.X + edge; x < r.Right - edge; x += run)
        {
            int w = Math.Min(run, r.Right - edge - x);
            Put(tex, new Rectangle(x, r.Y, w, edge), new Rectangle(edge, 0, w, edge), c);
            Put(tex, new Rectangle(x, r.Bottom - edge, w, edge), new Rectangle(edge, n - edge, w, edge), c);
        }
        for (int y = r.Y + edge; y < r.Bottom - edge; y += run)
        {
            int h = Math.Min(run, r.Bottom - edge - y);
            Put(tex, new Rectangle(r.X, y, edge, h), new Rectangle(0, edge, edge, h), c);
            Put(tex, new Rectangle(r.Right - edge, y, edge, h), new Rectangle(n - edge, edge, edge, h), c);
        }
        Put(tex, new Rectangle(r.X, r.Y, edge, edge), new Rectangle(0, 0, edge, edge), c);
        Put(tex, new Rectangle(r.Right - edge, r.Y, edge, edge), new Rectangle(n - edge, 0, edge, edge), c);
        Put(tex, new Rectangle(r.X, r.Bottom - edge, edge, edge), new Rectangle(0, n - edge, edge, edge), c);
        Put(tex, new Rectangle(r.Right - edge, r.Bottom - edge, edge, edge), new Rectangle(n - edge, n - edge, edge, edge), c);
    }

    // The light around a box: a soft round picture, its middle stretched.
    private void Halo(Rectangle r)
    {
        int out_ = (int)(12 * S);
        NineSlice(UiStyle.Halo, new Rectangle(r.X - out_, r.Y - out_, r.Width + 2 * out_, r.Height + 2 * out_), UiTheme.Glow * 0.55f, 2 * out_);
    }

    /// <summary>Where the chosen line is drawn: a little up and to the left, as it comes forward (the Classic style: where it is).</summary>
    internal Rectangle Raised(Rectangle r)
    {
        if (UiStyle.Classic)
            return r;
        float by = 3 * S * UiStyle.Risen(r, Time);
        return new Rectangle(r.X - (int)MathF.Round(by), r.Y - (int)MathF.Round(by), r.Width, r.Height);
    }

    /// <summary>The chosen line, button or value: filled and ringed; its text is then in <see cref="UiTheme.ChosenInk"/>.</summary>
    internal void Chosen(Rectangle r, bool ring = true)
    {
        if (UiStyle.Classic)
        {
            Fill(r, UiTheme.Gold);
            if (ring) Ringed(r);
            return;
        }
        if (ring)
        {
            Ringed(r);
            Fill(new Rectangle(r.X, r.Bottom + Math.Max(2, (int)MathF.Round(2 * S)), r.Width, (int)(4 * S)), Color.Black * 0.5f);
        }
        Put(UiStyle.Glowing, r, null, Color.White * Alpha);
        if (!ring)
            Frame(r, UiTheme.RingColor, Math.Max(1, (int)MathF.Round(2 * S)));
    }

    /// <summary>A line filled with that color, ringed when it is the chosen one.</summary>
    internal void RingedOver(Rectangle r, bool ring, Color fill)
    {
        Fill(r, fill);
        if (ring) Ringed(r);
    }

    /// <summary>Triforge's three triangles, its left at x and its middle at cy, about <paramref name="height"/> high; returns its width.</summary>
    internal float Triforce(float x, float cy, float height, bool draw = true, Color? tint = null)
    {
        bool small = height < 27;
        int px = Math.Max(1, (int)(height / (small ? 13 : 27)));
        var tex = UiStyle.Triangles(small, px);
        if (draw)
            Put(tex, new Rectangle((int)x, (int)MathF.Round(cy - tex.Height / 2f), tex.Width, tex.Height), null, (tint ?? Color.White) * Alpha);
        return tex.Width;
    }

    /// <summary>The room a panel's <see cref="Title"/> takes inside it: a line; in the new style little, its plate stands on the frame.</summary>
    internal float TitleHeight(UiTextSize size) => UiStyle.Classic ? LineHeight(size) : 6 * S;

    /// <summary>A panel's title: in a name plate on the frame's top edge; written at (x, y) in the Classic style.</summary>
    internal void Title(string text, Rectangle panel, float x, float y, float room, UiTextSize size, Color color, bool middle = false)
    {
        if (!UiStyle.Classic)
            Plate(text, panel, size, color, middle);
        else if (middle)
            TextCentered(Ellipsis(text, room, size), x, y, color, size);
        else
            Text(Ellipsis(text, room, size), x, y, color, size);
    }

    /// <summary>The ways a line of a list or a menu shows it is the chosen one: lit, a gold bar at its left (the Classic style).</summary>
    internal void Line(Rectangle r, bool chosen)
    {
        if (chosen && !UiStyle.Classic)
        {
            Chosen(r);
            return;
        }
        Fill(r, chosen ? UiTheme.RowSel : UiTheme.Row);
        if (chosen) Fill(new Rectangle(r.X, r.Y, Math.Max(2, (int)(4 * S)), r.Height), UiTheme.Gold);
    }

    /// <summary>The same, ringed in the Classic style.</summary>
    internal void RingedLine(Rectangle r, bool chosen)
    {
        if (chosen && !UiStyle.Classic)
        {
            Chosen(r);
            return;
        }
        Fill(r, chosen ? UiTheme.RowSel : UiTheme.Row);
        if (chosen) Ringed(r);
    }

    /// <summary>The Triforce at the left of a chosen line whose words are in its middle, where they leave it the room.</summary>
    internal void Mark(Rectangle r, string words)
    {
        if (!UiStyle.Classic && (r.Width - Measure(words, UiTextSize.Normal).X) / 2 > 56 * S)
            Triforce(r.X + 14 * S, r.Center.Y, Math.Min(27 * S, r.Height - 12 * S));
    }

    // A title in a name plate over the top edge of a panel, in its middle or at its left.
    private void Plate(string text, Rectangle panel, UiTextSize size, Color color, bool middle)
    {
        int px = Px;
        float room = panel.Width - 60 * S;
        while (size > UiTextSize.Normal && Measure(text, size).X > room - 36 * S)
            size--;   // (a long one: smaller, then in the text's letters, before it is cut)
        text = Ellipsis(text, room - 36 * S, size);
        float w = Measure(text, size).X + 36 * S, h = LineHeight(size) + 8 * S;
        var r = new Rectangle((int)(middle ? panel.Center.X - w / 2 : panel.X + 18 * S), (int)Math.Max(4 * S, panel.Y - h * 0.62f), (int)w, (int)h);
        Fill(new Rectangle(r.X, r.Bottom, r.Width, 2 * px), Color.Black * 0.45f);
        Fill(r, UiTheme.Panel);
        Border(UiStyle.PlateFrame(px), r, 3 * px);
        TextCentered(text, r.Center.X, r.Y + (h - LineHeight(size)) / 2, color, size);
    }

    /// <summary>The line beside a section's name.</summary>
    internal void Rule(float x, float y, float width)
    {
        int h = Math.Max(1, (int)(2 * S));
        if (UiStyle.Classic)
        {
            Fill(new Rectangle((int)x, (int)y, (int)width, h), UiTheme.SectionLine);
            return;
        }
        int on = Math.Max(3, (int)(8 * S)), off = Math.Max(2, (int)(4 * S)), to = (int)(x + width);
        for (int at = (int)x; at < to; at += on + off)
            Fill(new Rectangle(at, (int)y, Math.Min(on, to - at), h), UiTheme.GoldDark);
    }

    /// <summary>A small solid triangle pointing left (-1) or right (+1), centred at c (the values' arrows).</summary>
    public void Triangle(Vector2 c, int dir, float size, Color color)
    {
        int h = Math.Max(3, (int)size);
        for (int i = 0; i < h; i++)
        {
            int w = Math.Max(1, (int)((h / 2f - Math.Abs(i - (h - 1) / 2f)) * 1.0f));
            int x0 = dir > 0 ? (int)(c.X - h / 4f) : (int)(c.X + h / 4f) - w;
            Fill(new Rectangle(x0, (int)(c.Y - h / 2f) + i, w, 1), color);
        }
    }

    /// <summary>The same pointing down (a line whose list opens).</summary>
    internal void TriangleDown(Vector2 c, float size, Color color)
    {
        int w = Math.Max(3, (int)size);
        for (int i = 0; i < w; i++)
            Fill(new Rectangle((int)(c.X - w / 2f) + i, (int)(c.Y - w / 4f), 1, Math.Max(1, (int)(w / 2f - Math.Abs(i - (w - 1) / 2f)))), color);
    }

    /// <summary>A crisp disc.</summary>
    public void Circle(Vector2 c, float r, Color color) =>
        Put(UiTheme.Circle, new Rectangle((int)MathF.Round(c.X - r), (int)MathF.Round(c.Y - r), (int)MathF.Round(2 * r), (int)MathF.Round(2 * r)), null, color * Alpha);

    // A round texture (64 x 64) drawn as a rounded rectangle: its quarters at the corners, its middle lines along the
    // sides, its middle stretched inside.
    private void NineSlice(Texture2D t, Rectangle r, Color c, float radius)
    {
        int rad = (int)MathF.Round(Math.Min(radius, Math.Min(r.Width, r.Height) / 2f));
        if (rad < 1) { Fill(r, c); return; }
        c *= Alpha;
        int h = t.Width / 2;
        void D(Rectangle dst, Rectangle src) { if (dst.Width > 0 && dst.Height > 0) Put(t, dst, src, c); }
        int iw = r.Width - 2 * rad, ih = r.Height - 2 * rad;
        D(new Rectangle(r.X, r.Y, rad, rad), new Rectangle(0, 0, h, h));
        D(new Rectangle(r.Right - rad, r.Y, rad, rad), new Rectangle(h, 0, h, h));
        D(new Rectangle(r.X, r.Bottom - rad, rad, rad), new Rectangle(0, h, h, h));
        D(new Rectangle(r.Right - rad, r.Bottom - rad, rad, rad), new Rectangle(h, h, h, h));
        D(new Rectangle(r.X + rad, r.Y, iw, rad), new Rectangle(h, 0, 1, h));
        D(new Rectangle(r.X + rad, r.Bottom - rad, iw, rad), new Rectangle(h, h, 1, h));
        D(new Rectangle(r.X, r.Y + rad, rad, ih), new Rectangle(0, h, h, 1));
        D(new Rectangle(r.Right - rad, r.Y + rad, rad, ih), new Rectangle(h, h, h, 1));
        D(new Rectangle(r.X + rad, r.Y + rad, iw, ih), new Rectangle(h, h, 1, 1));
    }

    /// <summary>A rectangle's outline, drawn inside it.</summary>
    /// <param name="r">The rectangle, window pixels.</param>
    /// <param name="c">Its color.</param>
    /// <param name="thickness">The outline's width, pixels.</param>
    public void Frame(Rectangle r, Color c, int thickness)
    {
        Fill(new Rectangle(r.X, r.Y, r.Width, thickness), c);
        Fill(new Rectangle(r.X, r.Bottom - thickness, r.Width, thickness), c);
        Fill(new Rectangle(r.X, r.Y, thickness, r.Height), c);
        Fill(new Rectangle(r.Right - thickness, r.Y, thickness, r.Height), c);
    }

    /// <summary>A filled disc.</summary>
    /// <param name="c">Its center, window pixels.</param>
    /// <param name="r">Its radius, pixels.</param>
    /// <param name="color">Its color.</param>
    public void Disc(Vector2 c, float r, Color color) =>
        Put(UiTheme.Dot, new Rectangle((int)(c.X - r), (int)(c.Y - r), (int)(2 * r), (int)(2 * r)), null, color * Alpha);

    /// <summary>A straight line from <paramref name="a"/> to <paramref name="b"/>, <paramref name="width"/> pixels wide.</summary>
    public void Line(Vector2 a, Vector2 b, float width, Color c)
    {
        var d = b - a;
        See(new Rectangle((int)(Math.Min(a.X, b.X) - width / 2), (int)(Math.Min(a.Y, b.Y) - width / 2), (int)(Math.Abs(d.X) + width), (int)(Math.Abs(d.Y) + width)), c * Alpha);
        _sb.Draw(UiTheme.Pixel, a, null, c * Alpha, MathF.Atan2(d.Y, d.X), new Vector2(0, 0.5f), new Vector2(d.Length(), width), SpriteEffects.None, 0);
    }

    /// <summary>A small arrow head pointing left (-1) or right (+1), centerd at c.</summary>
    public void Arrow(Vector2 c, int dir, float size, Color color)
    {
        var tip = c + new Vector2(dir * size / 2, 0);
        Line(tip, c + new Vector2(-dir * size / 2, -size * 0.55f), size * 0.22f, color);
        Line(tip, c + new Vector2(-dir * size / 2, size * 0.55f), size * 0.22f, color);
    }

    /// <summary>A check mark in a disc (done), or a cross (failed).</summary>
    public void Check(Vector2 c, float r, Color disc, bool cross = false)
    {
        Disc(c, r, disc);
        var ink = UiTheme.Top;
        if (cross)
        {
            Line(c + new Vector2(-r * 0.45f, -r * 0.45f), c + new Vector2(r * 0.45f, r * 0.45f), r * 0.28f, ink);
            Line(c + new Vector2(-r * 0.45f, r * 0.45f), c + new Vector2(r * 0.45f, -r * 0.45f), r * 0.28f, ink);
        }
        else
        {
            Line(c + new Vector2(-r * 0.5f, 0), c + new Vector2(-r * 0.1f, r * 0.45f), r * 0.28f, ink);
            Line(c + new Vector2(-r * 0.1f, r * 0.45f), c + new Vector2(r * 0.55f, -r * 0.45f), r * 0.28f, ink);
        }
    }

    /// <summary>An on / off switch with its knob, its right edge at x, centerd on y.</summary>
    public Rectangle Toggle(float right, float y, bool on, bool focused)
    {
        float w = 52 * S, h = 28 * S;
        var r = new Rectangle((int)(right - w), (int)(y - h / 2), (int)w, (int)h);
        Round(r, on ? UiTheme.Switch : UiTheme.SwitchOff, h / 2);
        if (focused)
            RoundFrame(r, UiTheme.Gold * 0.9f, h / 2);
        float kx = on ? r.Right - h / 2 : r.X + h / 2;
        Circle(new Vector2(kx, r.Y + h / 2), h / 2 - 4 * S, on ? Color.White : new Color(142, 136, 168));
        return r;
    }

    // ---- Text ----

    /// <summary>The font a size of text is drawn with: the title font for Large and Title, the text font for Small and Normal.</summary>
    public SpriteFont Font(UiTextSize size) => UiStyle.Letters(size)?.Whole ?? PlainFont(size);

    // (the plain letters: also those of a text the chosen ones cannot write)
    private static SpriteFont PlainFont(UiTextSize size) => size >= UiTextSize.Large ? UiTheme.TitleFont : UiTheme.TextFont;

    /// <summary>How much a size's font is scaled when drawn (the design's scale times the size's own factor).</summary>
    public float Scale(UiTextSize size) => S * TextZoom * size switch
    {
        UiTextSize.Small => 0.82f, UiTextSize.Normal => 0.95f, UiTextSize.Large => 0.68f, _ => 0.9f,
    };

    /// <summary>
    /// How much bigger the text is drawn than the design's (the options' Menu text size: 1, 1.15 or 1.3 on the screens,
    /// 1 over the playing game). Lines and boxes sized from <see cref="LineHeight"/> grow with it.
    /// </summary>
    public float TextZoom { get; internal set; } = 1;

    /// <summary>The height of a line of text of that size, window pixels.</summary>
    public float LineHeight(UiTextSize size) => Font(size).LineSpacing * Scale(size);

    /// <summary>The width and height of a text of that size as drawn, window pixels (null: an empty text).</summary>
    public Vector2 Measure(string text, UiTextSize size)
    {
        var f = FontOf(text ??= "", size, out float scale);
        return f.MeasureString(UiLetters.Safe(f, text)) * scale;
    }

    /// <summary>Where each letter of a line begins once it is drawn whole, then where the last one ends: from its left, window pixels (a typed text's cursor).</summary>
    internal float[] Stops(string line, UiTextSize size)
    {
        var f = FontOf(line, size, out float scale);
        string shown = UiLetters.Safe(f, line);
        var at = new float[line.Length + 1];
        for (int i = 1; i < at.Length; i++)
            at[i] = f.MeasureString(shown[..i]).X * scale;
        return at;
    }

    // The font a text of that size is written with, and its scale: a title with letters its font lacks (a mod's name in another script) is
    // written whole in the text's font, as high.
    private SpriteFont FontOf(string text, UiTextSize size, out float scale)
    {
        scale = Scale(size);
        if (UiStyle.Letters(size) is { } own && own.Has(text))
            return own.At(ref scale);
        var f = PlainFont(size);
        if (f == UiTheme.TextFont || UiLetters.Has(f, text) || !UiLetters.Has(UiTheme.TextFont, text))
            return f;
        scale *= f.LineSpacing / (float)UiTheme.TextFont.LineSpacing;
        return UiTheme.TextFont;
    }

    /// <summary>Text with its top left at (x, y); returns its width.</summary>
    public float Text(string text, float x, float y, Color color, UiTextSize size = UiTextSize.Normal)
    {
        if (string.IsNullOrEmpty(text))
            return 0;
        var f = FontOf(text, size, out float scale);
        return Write(f, UiLetters.Safe(f, text), x, y, color * Alpha, scale);
    }

    /// <summary>Text with its top left at (x, y), <paramref name="zoom"/> times its size's letters (a line that must fit); returns its width.</summary>
    public float Text(string text, float x, float y, Color color, UiTextSize size, float zoom)
    {
        if (string.IsNullOrEmpty(text))
            return 0;
        var f = FontOf(text, size, out float scale);
        return Write(f, UiLetters.Safe(f, text), x, y, color * Alpha, scale * zoom);
    }

    /// <summary>Text with its top right at (right, y).</summary>
    public void TextRight(string text, float right, float y, Color color, UiTextSize size = UiTextSize.Normal) =>
        Text(text, right - Measure(text, size).X, y, color, size);

    /// <summary>Text centerd on x.</summary>
    public void TextCentered(string text, float cx, float y, Color color, UiTextSize size = UiTextSize.Normal) =>
        Text(text, cx - Measure(text, size).X / 2, y, color, size);

    /// <summary>Text centerd on x, <paramref name="zoom"/> times its size's letters (a big title); returns its height.</summary>
    public float TextCentered(string text, float cx, float y, Color color, UiTextSize size, float zoom)
    {
        if (string.IsNullOrEmpty(text))
            return 0;
        var f = FontOf(text, size, out float sc);
        string t = UiLetters.Safe(f, text);
        sc *= zoom;
        Write(f, t, cx - f.MeasureString(t).X * sc / 2, y, color * Alpha, sc);
        return f.LineSpacing * sc;
    }

    /// <summary>Wrapped text in a column of the given width, at most maxLines lines; returns the height used.</summary>
    public float Paragraph(string text, float x, float y, float width, Color color, UiTextSize size = UiTextSize.Normal, int maxLines = int.MaxValue)
    {
        var lines = Wrap(text, width, size, maxLines);
        float lh = LineHeight(size);
        for (int i = 0; i < lines.Count; i++)
            Text(lines[i], x, y + i * lh, color, size);
        return lines.Count * lh;
    }

    // A word wider than a line in pieces that fit, cut after a folder's bar where there is one.
    private IEnumerable<string> Pieces(string word, float width, UiTextSize size)
    {
        while (word.Length > 12 && Measure(word, size).X > width)   // (a short word is not measured: it stays whole)
        {
            int n = 1;
            while (n + 1 < word.Length && Measure(word[..(n + 1)], size).X <= width)
                n++;
            int bar = word.LastIndexOfAny(s_bars, n - 1);
            if (bar > 0)
                n = bar + 1;
            yield return word[..n];
            word = word[n..];
        }
        yield return word;
    }

    private static readonly char[] s_bars = { '\\', '/' };

    /// <summary>The text cut into lines no wider than <paramref name="width"/>, at spaces (a word wider than that, a folder's path, goes on over the next lines; between any two characters in Chinese); a line break in the text starts a new line. Past <paramref name="maxLines"/> the rest is dropped and the last line kept ends with "…".</summary>
    public List<string> Wrap(string text, float width, UiTextSize size, int maxLines = int.MaxValue)
    {
        // (a screen asks for the same lines at every picture)
        var asked = (text ?? "", width, Scale(size), size, maxLines);
        if (!s_wrapped.TryGetValue(asked, out var lines))
        {
            if (s_wrapped.Count >= 400)
                s_wrapped.Clear();
            s_wrapped[asked] = lines = Lines(text, width, size, maxLines);
        }
        return new(lines);
    }

    /// <summary>The letters changed: every text is cut into lines again.</summary>
    internal static void ForgetLines() => s_wrapped.Clear();

    private static readonly Dictionary<(string Text, float Width, float Scale, UiTextSize Size, int MaxLines), List<string>> s_wrapped = new();

    private List<string> Lines(string text, float width, UiTextSize size, int maxLines)
    {
        var lines = new List<string>();
        foreach (string para in (text ?? "").Split('\n'))
        {
            var cur = new StringBuilder();
            foreach (var (word, space) in UiLetters.Parts(para).SelectMany(w => Pieces(w.Text, width, size).Select((p, i) => (p, w.Space || i > 0))))
            {
                string next = cur.Length == 0 ? word : cur + (space ? " " : "") + word;
                if (cur.Length != 0 && Measure(next, size).X > width)
                {
                    lines.Add(cur.ToString());
                    cur.Clear().Append(word);
                }
                else
                    cur.Clear().Append(next);
            }
            lines.Add(cur.ToString());
        }
        if (lines.Count > maxLines)
        {
            lines.RemoveRange(maxLines, lines.Count - maxLines);
            lines[^1] = Ellipsis(lines[^1] + "…", width, size);
        }
        return lines;
    }

    /// <summary>The text cut with "…" to fit a width.</summary>
    public string Ellipsis(string text, float width, UiTextSize size)
    {
        text ??= "";
        if (Measure(text, size).X <= width)
            return text;
        while (text.Length > 1 && Measure(text + "…", size).X > width)
            text = text[..^1];
        return text + "…";
    }

    /// <summary>A key or button name in a little box (control hints); returns its width.</summary>
    public float Key(string key, float x, float y)
    {
        var m = Measure(key, UiTextSize.Small);
        var r = new Rectangle((int)x, (int)(y - 3 * S), (int)(m.X + 16 * S), (int)(m.Y + 5 * S));
        if (!UiStyle.Classic)
        {
            // a pale cap, its foot darker, as the keys of a keyboard
            int edge = Math.Max(1, (int)(1.5f * S)), foot = Math.Max(2, (int)(3 * S));
            Fill(r, new Color(5, 6, 12));
            r.Inflate(-edge, -edge);
            Fill(r, new Color(167, 156, 134));
            Fill(new Rectangle(r.X, r.Y, r.Width, r.Height - foot), new Color(233, 226, 210));
            Text(key, x + 8 * S, y - S, new Color(20, 22, 42), UiTextSize.Small);
            return r.Width + 2 * edge;
        }
        Round(r, UiTheme.KeyCap, 5 * S);
        RoundFrame(r, UiTheme.KeyCapLine, 5 * S);
        Text(key, x + 8 * S, y, UiTheme.Gold, UiTextSize.Small);
        return r.Width;
    }

    /// <summary>
    /// Control hints along a line: pairs of a key and what it does. The engine's keys (<c>EngineTexts.Keys...</c>:
    /// confirm, back, the directions, the tabs, the pages) are drawn as the device the player used last presses them:
    /// the keyboard's keys, or the controller's own buttons (Xbox, PlayStation or Nintendo, through the player's
    /// bindings); any other key as a key cap. Returns the width used.
    /// </summary>
    public float Hints(float x, float y, params (string key, string what)[] hints) => Touching ? 0 : Hints(x, y, true, hints);

    /// <summary>The width <c>Hints</c> takes.</summary>
    public float HintsWidth(params (string key, string what)[] hints) => Touching ? 0 : Hints(0, 0, false, hints);

    private float Hints(float x, float y, bool draw, (string key, string what)[] hints)
    {
        float x0 = x, cy = y + LineHeight(UiTextSize.Small) / 2;
        foreach (var (key, what) in hints)
        {
            float from = x, words = Measure(what, UiTextSize.Small).X;
            x += HintKey(key, x, y, cy, draw) + 6 * S;
            bool on = draw && ActionOf(key) is { Length: 1 } one && HintArea(one[0], from, y, x + words - from);
            if (draw)
                Text(what, x, y, on ? UiTheme.Text : UiTheme.Dim, UiTextSize.Small);
            x += words + 20 * S;
        }
        return x - x0;
    }

    /// <summary>Where the screens' help of the keys can be pressed with the mouse (null: this painter draws no screen).</summary>
    internal List<(Rectangle, string)> KeyAreas;

    /// <summary>
    /// A line of help of the screen's own (<see cref="Glyph"/>, then its words) that the mouse presses as the key itself, the
    /// screen seeing that key and no click: "Confirm", "Back", "PrevTab", "NextTab", "PageUp", "PageDown" or "Clear" (another
    /// is left alone). <c>Hints</c> does it for its own. Its left at x, its text's top at y.
    /// </summary>
    /// <returns>The mouse is on it: its words are drawn brighter.</returns>
    public bool HintArea(string action, float x, float y, float width)
    {
        if (KeyAreas == null || Touching || action is not ("Confirm" or "Back" or "PrevTab" or "NextTab" or "PageUp" or "PageDown" or "Clear"))
            return false;
        var r = new Rectangle((int)(x - 4 * S), (int)(y - 9 * S), (int)(width + 8 * S), (int)(LineHeight(UiTextSize.Small) + 18 * S));
        KeyAreas.Add((r, action));
        return Input.InputDevice.Style == Input.GlyphStyle.Keyboard && r.Contains(UiScreens.Pointer);
    }

    // One hint's key or buttons, its left at x; returns its width.
    private float HintKey(string key, float x, float y, float cy, bool draw)
    {
        var style = Input.InputDevice.Style;
        var action = ActionOf(key);
        if (action == null)
            return draw ? Key(key, x, y) : Measure(key, UiTextSize.Small).X + 16 * S;
        float w = 0;
        foreach (var part in action)
        {
            if (w > 0) w += 4 * S;
            float wide = style == Input.GlyphStyle.Keyboard ? KeyboardPart(part, x + w, y, draw) : ControllerPart(part, style, x + w, cy, draw);
            if (draw && action.Length > 1)
                HintArea(part, x + w, y, wide);
            w += wide;
        }
        return w;
    }

    /// <summary>
    /// One menu action's key or button as the player's device shows it ("Confirm", "Back", "PrevTab", "NextTab",
    /// "PageUp", "PageDown", "Clear", "UpDown", "LeftRight", "Cross"), its left at x and its text's top at y; returns its
    /// width (<paramref name="draw"/> false: only the width). 0 on a screen used with the fingers. For one button where the
    /// eye looks for it (L and R on each side of a title); a line of help is <c>Hints</c>. The mouse presses it as the key itself.
    /// </summary>
    public float Glyph(string action, float x, float y, bool draw = true)
    {
        if (Touching)
            return 0;
        float w = Input.InputDevice.Style == Input.GlyphStyle.Keyboard ? KeyboardPart(action, x, y, draw)
            : ControllerPart(action, Input.InputDevice.Style, x, y + LineHeight(UiTextSize.Small) / 2, draw);
        if (draw)
            HintArea(action, x, y, w);
        return w;
    }

    // The menu actions of an engine key text, in the player's language or in English as a mod writes it (null: not one of them).
    private static string[] ActionOf(string key)
    {
        bool Is(EngineText t) => key == t.Text || key == t.Original;
        if (Is(EngineTexts.KeysConfirm)) return new[] { "Confirm" };
        if (Is(EngineTexts.KeysBack)) return new[] { "Back" };
        if (Is(EngineTexts.KeysUpDown)) return new[] { "UpDown" };
        if (Is(EngineTexts.KeysLeftRight)) return new[] { "LeftRight" };
        if (Is(EngineTexts.KeysArrows)) return new[] { "Cross" };
        if (Is(EngineTexts.KeysTab)) return new[] { "PrevTab", "NextTab" };
        if (Is(EngineTexts.KeysPages)) return new[] { "PageUp", "PageDown" };
        if (Is(EngineTexts.KeysPageUp)) return new[] { "PageUp" };
        if (Is(EngineTexts.KeysPageDown)) return new[] { "PageDown" };
        if (Is(EngineTexts.KeysClear)) return new[] { "Clear" };
        return null;
    }

    // The keys that always do it in the menus, whatever the bindings. (A TV's remote: its own, OK, Back, Rewind, Fast-forward.)
    private float KeyboardPart(string part, float x, float y, bool draw)
    {
        string cap = part switch
        {
            "Confirm" when Input.TvRemote.InHand => "OK", "Back" when Input.TvRemote.InHand => EngineTexts.HintBack.Text,
            "PrevTab" when Input.TvRemote.InHand => "<<", "NextTab" when Input.TvRemote.InHand => ">>",
            "Confirm" => "Enter", "Back" => "Esc", "UpDown" => "↑ ↓", "LeftRight" => "← →", "Cross" => "← → ↑ ↓",
            "PrevTab" => "Q", "NextTab" => "E", "PageUp" => "PgUp", "PageDown" => "PgDn", "Clear" => "Del",
            "Select" => Input.InputBindings.Keyboard[(int)Input.SnesButton.Select].DisplayName, _ => part,
        };
        return draw ? Key(cap, x, y) : Measure(cap, UiTextSize.Small).X + 16 * S;
    }

    // The controller's button bound to the SNES button that does it (the cross for the directions).
    private float ControllerPart(string part, Input.GlyphStyle style, float x, float cy, bool draw)
    {
        Input.SnesButton? snes = part switch
        {
            "Confirm" => Input.SnesButton.A, "Back" => Input.SnesButton.B, "PrevTab" => Input.SnesButton.L,
            "NextTab" => Input.SnesButton.R, "PageUp" => Input.SnesButton.Y, "PageDown" => Input.SnesButton.X,
            "Clear" => Input.SnesButton.Y, "Select" => Input.SnesButton.Select, _ => null,
        };
        if (snes == null)
            return PadButton(part, x, cy, draw);   // the cross, its ways lit
        if (Input.TouchPad.Shown)
            return TouchGlyph(snes.Value, x, cy, draw);
        return ControllerGlyph(Input.InputBindings.InMenus(keyboard: false)[(int)snes], style, x, cy, draw);
    }

    /// <summary>
    /// What the player presses for a button of the game: the key or the controller's button bound to it, drawn as the
    /// device used last shows it, or the touch screen's own. Its left at x, centred on cy; returns its width.
    /// </summary>
    internal float GameButton(Input.SnesButton b, float x, float cy, bool draw = true)
    {
        Input.InputDevice.Poll(Input.InputBindings.WindowActive, 0);   // (no screen is open to follow the device)
        if (Input.TouchPad.Shown)
            return TouchGlyph(b, x, cy, draw);
        var style = Input.InputDevice.Style;
        if (style != Input.GlyphStyle.Keyboard)
            return ControllerGlyph(Input.InputBindings.Controller[(int)b], style, x, cy, draw);
        string name = Input.InputBindings.Keyboard[(int)b].DisplayName;
        return draw ? Key(name, x, cy - LineHeight(UiTextSize.Small) / 2) : Measure(name, UiTextSize.Small).X + 16 * S;
    }

    /// <summary>The player has something to press for a button of the game on the device used last (a mod may have it on another one).</summary>
    internal static bool HasGameButton(Input.SnesButton b) =>
        Input.TouchPad.Shown || !(Input.InputDevice.IsController ? Input.InputBindings.Controller : Input.InputBindings.Keyboard)[(int)b].IsNone;

    /// <summary>
    /// The four ways of the game as <see cref="GameButton"/> shows a button: the cross or the arrow keys as they come, or the
    /// player's own for each. Their left at x, centred on cy; returns their width.
    /// </summary>
    internal float GameWays(float x, float cy)
    {
        Input.InputDevice.Poll(Input.InputBindings.WindowActive, 0);
        bool keyboard = !Input.TouchPad.Shown && !Input.InputDevice.IsController;
        var (now, first) = keyboard ? (Input.InputBindings.Keyboard, Input.InputBindings.DefaultKeyboard) : (Input.InputBindings.Controller, Input.InputBindings.DefaultController);
        const int ways = 4;   // (Up, Down, Left, Right: the first of the SNES buttons)
        if (Input.TouchPad.Shown || now.AsSpan(0, ways).SequenceEqual(first.AsSpan(0, ways)))
            return keyboard ? KeyboardPart("Cross", x, cy - LineHeight(UiTextSize.Small) / 2, true) : PadButton("Cross", x, cy);
        float w = 0;
        for (int i = 0; i < ways; i++)
            w += GameButton((Input.SnesButton)i, x + w, cy) + 4 * S;
        return w - 4 * S;
    }

    // A button of the touch screen's pad (Input.TouchPad), in its color, by its own name: no controller's is meant.
    private float TouchGlyph(Input.SnesButton b, float x, float cy, bool draw)
    {
        string name = b.ToString();
        if (Input.TouchPad.ColorOf(b) is not { } color)
        {
            float kw = Measure(name, UiTextSize.Small).X + 16 * S;
            if (draw) Key(name, x, cy - LineHeight(UiTextSize.Small) / 2);
            return kw;
        }
        float d = 24 * S * TextZoom, r = d / 2;
        if (!draw) return d;
        var c = new Vector2(x + r, cy);
        Circle(c, r, new Color(14, 10, 6));
        Circle(c, r - 1.5f * S, color);
        var m = Measure(name, UiTextSize.Small);
        Text(name, c.X - m.X / 2, c.Y - m.Y / 2, Color.White, UiTextSize.Small);
        return d;
    }

    /// <summary>
    /// A controller input drawn as that controller shows it (its face buttons in their colors or shapes, its shoulders
    /// and triggers by their names, the cross); an input of another controller as a key cap with its name. Returns its width.
    /// </summary>
    internal float ControllerGlyph(Input.InputBinding b, Input.GlyphStyle style, float x, float cy, bool draw = true)
    {
        if (b.Kind != Input.BindingKind.Pad)
        {
            string name = b.DisplayName;
            float kw = Measure(name, UiTextSize.Small).X + 16 * S;
            if (draw) Key(name, x, cy - LineHeight(UiTextSize.Small) / 2);
            return kw;
        }
        var p = Input.InputBindings.OnPad((Input.PadInput)b.Code);
        float d = 24 * S * TextZoom, r = d / 2;
        switch (p)
        {
            case Input.PadInput.A or Input.PadInput.B or Input.PadInput.X or Input.PadInput.Y:
            {
                if (!draw) return d;
                var c = new Vector2(x + r, cy);
                Circle(c, r, new Color(14, 10, 6));
                if (style == Input.GlyphStyle.PlayStation)
                {
                    Circle(c, r - 1.5f * S, new Color(46, 42, 50));
                    FaceShape(p, c, r * 0.5f);
                    return d;
                }
                // Xbox: each its color; Nintendo: all alike, the letter as the system names the button
                var fill = style == Input.GlyphStyle.Nintendo ? new Color(64, 62, 70) : p switch
                {
                    Input.PadInput.A => new Color(80, 166, 58), Input.PadInput.B => new Color(214, 62, 52),
                    Input.PadInput.X => new Color(52, 112, 214), _ => new Color(236, 186, 34),
                };
                Circle(c, r - 1.5f * S, fill);
                string letter = p.ToString();
                var m = Measure(letter, UiTextSize.Small);
                Text(letter, c.X - m.X / 2, c.Y - m.Y / 2, style != Input.GlyphStyle.Nintendo && p == Input.PadInput.Y ? new Color(48, 34, 0) : Color.White, UiTextSize.Small);
                return d;
            }
            case Input.PadInput.DPadUp or Input.PadInput.DPadDown:
                return PadButton("UpDown", x, cy, draw);
            case Input.PadInput.DPadLeft or Input.PadInput.DPadRight:
                return PadButton("LeftRight", x, cy, draw);
            default:
            {
                string name = PadName(p, style);
                var m = Measure(name, UiTextSize.Small);
                float w = Math.Max(30 * S, m.X + 14 * S), h = Math.Max(20 * S, m.Y + 2 * S);
                if (!draw) return w;
                var rr = new Rectangle((int)x, (int)(cy - h / 2), (int)w, (int)h);
                Fill(rr, new Color(14, 10, 6));
                Fill(new Rectangle(rr.X + (int)(1.5f * S), rr.Y + (int)(1.5f * S), rr.Width - (int)(3 * S), rr.Height - (int)(3 * S)), new Color(186, 180, 170));
                Text(name, rr.Center.X - m.X / 2, cy - m.Y / 2, new Color(30, 24, 18), UiTextSize.Small);
                return w;
            }
        }
    }

    // A PlayStation face button's shape: cross, circle, square, triangle, in their colors.
    private void FaceShape(Input.PadInput p, Vector2 c, float h)
    {
        float t = Math.Max(2f, 2.8f * S * TextZoom);
        switch (p)
        {
            case Input.PadInput.A:
            {
                var col = new Color(124, 178, 232);
                Line(c + new Vector2(-h, -h), c + new Vector2(h, h), t, col);
                Line(c + new Vector2(-h, h), c + new Vector2(h, -h), t, col);
                break;
            }
            case Input.PadInput.B:
            {
                // a ring as thick as the other shapes' lines: the color, the disc's inside over it
                Circle(c, h + t / 2, new Color(255, 104, 104));
                Circle(c, Math.Max(1, h - t / 2), new Color(46, 42, 50));
                break;
            }
            case Input.PadInput.X:
                Frame(new Rectangle((int)(c.X - h * 0.85f), (int)(c.Y - h * 0.85f), (int)(1.7f * h), (int)(1.7f * h)), new Color(220, 146, 210), (int)MathF.Ceiling(t * 0.8f));
                break;
            default:
            {
                var col = new Color(70, 222, 164);
                var top = c + new Vector2(0, -h);
                var left = c + new Vector2(-h, h * 0.75f);
                var right = c + new Vector2(h, h * 0.75f);
                Line(top, left, t, col);
                Line(left, right, t, col);
                Line(right, top, t, col);
                break;
            }
        }
    }

    // A controller input's name as that kind of controller prints it.
    internal static string PadName(Input.PadInput p, Input.GlyphStyle style) => (style, p) switch
    {
        (Input.GlyphStyle.PlayStation, Input.PadInput.A) => "Cross",
        (Input.GlyphStyle.PlayStation, Input.PadInput.B) => "Circle",
        (Input.GlyphStyle.PlayStation, Input.PadInput.X) => "Square",
        (Input.GlyphStyle.PlayStation, Input.PadInput.Y) => "Triangle",
        (Input.GlyphStyle.PlayStation, Input.PadInput.LeftShoulder) => "L1",
        (Input.GlyphStyle.PlayStation, Input.PadInput.RightShoulder) => "R1",
        (Input.GlyphStyle.PlayStation, Input.PadInput.LeftTrigger) => "L2",
        (Input.GlyphStyle.PlayStation, Input.PadInput.RightTrigger) => "R2",
        (Input.GlyphStyle.PlayStation, Input.PadInput.Back) => "Create",
        (Input.GlyphStyle.PlayStation, Input.PadInput.Start) => "Options",
        (Input.GlyphStyle.PlayStation, Input.PadInput.LeftStick) => "L3",
        (Input.GlyphStyle.PlayStation, Input.PadInput.RightStick) => "R3",
        (Input.GlyphStyle.PlayStation, Input.PadInput.Guide) => "PS",
        (Input.GlyphStyle.Nintendo, Input.PadInput.LeftShoulder) => "L",
        (Input.GlyphStyle.Nintendo, Input.PadInput.RightShoulder) => "R",
        (Input.GlyphStyle.Nintendo, Input.PadInput.LeftTrigger) => "ZL",
        (Input.GlyphStyle.Nintendo, Input.PadInput.RightTrigger) => "ZR",
        (Input.GlyphStyle.Nintendo, Input.PadInput.Back) => "-",
        (Input.GlyphStyle.Nintendo, Input.PadInput.Start) => "+",
        (Input.GlyphStyle.Nintendo, Input.PadInput.Guide) => "Home",
        (Input.GlyphStyle.PlayStation, Input.PadInput.Share) => "Mute",
        (Input.GlyphStyle.Nintendo, Input.PadInput.Share) => "Capture",
        (_, Input.PadInput.Share) => "Share",
        (_, Input.PadInput.RightPaddle) => "R4",
        (_, Input.PadInput.LeftPaddle) => "L4",
        (_, Input.PadInput.RightPaddle2) => "R5",
        (_, Input.PadInput.LeftPaddle2) => "L5",
        (_, Input.PadInput.Touchpad) => "Touchpad",
        (_, Input.PadInput.LeftShoulder) => "LB",
        (_, Input.PadInput.RightShoulder) => "RB",
        (_, Input.PadInput.LeftTrigger) => "LT",
        (_, Input.PadInput.RightTrigger) => "RT",
        (_, Input.PadInput.Back) => "View",
        (_, Input.PadInput.Start) => "Menu",
        (_, Input.PadInput.Guide) => "Guide",
        (_, Input.PadInput.LeftStick) => "LS",
        (_, Input.PadInput.RightStick) => "RS",
        (_, Input.PadInput.LeftStickUp) => "LS ↑",
        (_, Input.PadInput.LeftStickDown) => "LS ↓",
        (_, Input.PadInput.LeftStickLeft) => "LS ←",
        (_, Input.PadInput.LeftStickRight) => "LS →",
        (_, Input.PadInput.RightStickUp) => "RS ↑",
        (_, Input.PadInput.RightStickDown) => "RS ↓",
        (_, Input.PadInput.RightStickLeft) => "RS ←",
        (_, Input.PadInput.RightStickRight) => "RS →",
        _ => p.ToString(),
    };

    /// <summary>
    /// One of the Super Nintendo pad's buttons, its left at x, centred on cy: A (red), B (yellow), X (blue), Y (green)
    /// as round buttons with their letter, L and R as grey shoulder buttons, the cross (Cross, UpDown, LeftRight: the
    /// ways lit in gold), Start and Select. Returns its width.
    /// </summary>
    public float PadButton(string b, float x, float cy, bool draw = true)
    {
        float d = 22 * S * TextZoom, r = d / 2;
        switch (b)
        {
            case "A" or "B" or "X" or "Y":
            {
                if (!draw) return d;
                var col = b switch { "A" => new Color(216, 48, 48), "B" => new Color(240, 192, 32), "X" => new Color(48, 96, 208), _ => new Color(64, 160, 64) };
                var c = new Vector2(x + r, cy);
                Circle(c, r, new Color(18, 14, 30));
                Circle(c, r - 1.5f * S, col);
                Circle(c + new Vector2(-r * 0.25f, -r * 0.3f), r * 0.35f, Color.White * 0.22f);
                var m = Measure(b, UiTextSize.Small);
                Text(b, c.X - m.X / 2, c.Y - m.Y / 2, b == "B" ? new Color(60, 40, 0) : Color.White, UiTextSize.Small);
                return d;
            }
            case "L" or "R":
            {
                float w = 30 * S, h = 18 * S;
                if (!draw) return w;
                var rr = new Rectangle((int)x, (int)(cy - h / 2), (int)w, (int)h);
                Round(rr, new Color(18, 14, 30), h / 2);
                Round(new Rectangle(rr.X + (int)(1.5f * S), rr.Y + (int)(1.5f * S), rr.Width - (int)(3 * S), rr.Height - (int)(3 * S)), new Color(178, 176, 192), h / 2);
                var m = Measure(b, UiTextSize.Small);
                Text(b, rr.Center.X - m.X / 2, cy - m.Y / 2, new Color(40, 36, 56), UiTextSize.Small);
                return w;
            }
            case "Start" or "Select":
            {
                float w = 26 * S, h = 10 * S;
                if (!draw) return w;
                var rr = new Rectangle((int)x, (int)(cy - h / 2), (int)w, (int)h);
                Round(rr, new Color(18, 14, 30), h / 2);
                Round(new Rectangle(rr.X + (int)S, rr.Y + (int)S, rr.Width - (int)(2 * S), rr.Height - (int)(2 * S)), new Color(120, 116, 136), h / 2);
                return w;
            }
            default:
            {
                // the cross: its arms, the ways asked lit
                if (!draw) return d;
                float t = d * 0.36f;
                var c = new Vector2(x + r, cy);
                var dark = new Color(18, 14, 30);
                Round(new Rectangle((int)(c.X - t / 2 - S), (int)(c.Y - r - S), (int)(t + 2 * S), (int)(d + 2 * S)), dark, 3 * S);
                Round(new Rectangle((int)(c.X - r - S), (int)(c.Y - t / 2 - S), (int)(d + 2 * S), (int)(t + 2 * S)), dark, 3 * S);
                var arm = new Color(92, 88, 108);
                Round(new Rectangle((int)(c.X - t / 2), (int)(c.Y - r), (int)t, (int)d), arm, 2 * S);
                Round(new Rectangle((int)(c.X - r), (int)(c.Y - t / 2), (int)d, (int)t), arm, 2 * S);
                bool ud = b is "UpDown" or "Cross", lr = b is "LeftRight" or "Cross";
                var lit = UiTheme.Gold;
                if (ud)
                {
                    Round(new Rectangle((int)(c.X - t / 2), (int)(c.Y - r), (int)t, (int)(r - t / 2)), lit, 2 * S);
                    Round(new Rectangle((int)(c.X - t / 2), (int)(c.Y + t / 2), (int)t, (int)(r - t / 2)), lit, 2 * S);
                }
                if (lr)
                {
                    Round(new Rectangle((int)(c.X - r), (int)(c.Y - t / 2), (int)(r - t / 2), (int)t), lit, 2 * S);
                    Round(new Rectangle((int)(c.X + t / 2), (int)(c.Y - t / 2), (int)(r - t / 2), (int)t), lit, 2 * S);
                }
                return d;
            }
        }
    }

    // ---- Pictures ----

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Snes.Ppu.ExtImage, Texture2D> s_images = new();

    /// <summary>The part <paramref name="source"/> of a picture drawn into a rectangle (sharp pixels when enlarged).</summary>
    internal void DrawPixels(Snes.Ppu.ExtImage ext, Rectangle source, Rectangle dest, bool flipX = false, bool fill = false)
    {
        if (ext == null)
            return;
        if (!s_images.TryGetValue(ext, out var tex))
        {
            tex = new Texture2D(_gd, ext.Width, ext.Height);
            var px = new Color[ext.Pixels.Length];
            for (int i = 0; i < px.Length; i++)
            {
                ushort c = ext.Pixels[i];
                px[i] = (c & 0x8000) == 0 ? Color.Transparent
                      : new Color((c & 31) * 255 / 31, (c >> 5 & 31) * 255 / 31, (c >> 10 & 31) * 255 / 31);
            }
            tex.SetData(px);
            s_images.Add(ext, tex);
        }
        _sb.End();
        Begin(BlendState.AlphaBlend, SamplerState.PointClamp);
        Put(tex, fill ? dest : Sharp(source.Width, source.Height, dest), source, Color.White * Alpha, flipX ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        _sb.End();
        Begin();
    }

    // A pixel picture of w x h made as big as it fits in dest by a whole number (every pixel the same size, not a
    // mush of pixels one wider than the next), centered in it.
    private static Rectangle Sharp(int w, int h, Rectangle dest)
    {
        int scale = Math.Min(dest.Width / Math.Max(w, 1), dest.Height / Math.Max(h, 1));
        if (scale < 1)
            return dest;
        int dw = w * scale, dh = h * scale;
        return new Rectangle(dest.X + (dest.Width - dw) / 2, dest.Y + (dest.Height - dh) / 2, dw, dh);
    }

    private static readonly Dictionary<string, Texture2D> s_photos = new();

    /// <summary>
    /// A picture file (PNG / JPG) drawn in its true colors and smoothed (an illustration, a photo), not
    /// as pixel art: <paramref name="source"/> is the part of the picture to show (null: all of it), stretched into
    /// <paramref name="dest"/>. Loaded once per path. Returns the picture's size (0 x 0: none at that path).
    /// </summary>
    public Point Photo(string path, Rectangle dest, Rectangle? source = null, float alpha = 1)
    {
        if (!s_photos.TryGetValue(path, out var tex))
        {
            try { tex = System.IO.File.Exists(path) ? Texture2D.FromFile(_gd, path) : null; }
            catch { tex = null; }
            s_photos[path] = tex;
        }
        if (tex == null)
            return Point.Zero;
        _sb.End();
        Begin();
        Put(tex, dest, source, Color.White * (Alpha * alpha));
        _sb.End();
        Begin();
        return new Point(tex.Width, tex.Height);
    }

    /// <summary>A picture made while the game runs (a live preview), smoothed, cut to fill <paramref name="dest"/>: its middle
    /// kept, or the part around (<paramref name="x"/>, <paramref name="y"/>), 0 to 1 across and down it, that much <paramref name="closer"/>.</summary>
    internal void Picture(Texture2D tex, Rectangle dest, float x = 0.5f, float y = 0.5f, float closer = 1f, bool mirrored = false)
    {
        float k = Math.Max(dest.Width / (float)tex.Width, dest.Height / (float)tex.Height) * Math.Max(1f, closer);
        int sw = Math.Clamp((int)(dest.Width / k), 1, tex.Width), sh = Math.Clamp((int)(dest.Height / k), 1, tex.Height);
        var src = new Rectangle(Math.Clamp((int)(tex.Width * x) - sw / 2, 0, tex.Width - sw), Math.Clamp((int)(tex.Height * y) - sh / 2, 0, tex.Height - sh), sw, sh);
        _sb.End();
        Begin(BlendState.Opaque, SamplerState.LinearClamp);
        Put(tex, dest, src, Color.White * Alpha, mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        _sb.End();
        Begin();
    }

    /// <summary>A picture the mod writes itself (<see cref="HdPicture"/>), or the part <paramref name="source"/> of it, in <paramref name="dest"/>: pixel for
    /// pixel when it has the same size, else smoothed.</summary>
    public void Picture(HdPicture picture, Rectangle dest, Rectangle? source = null, float alpha = 1)
    {
        if (picture?.On(_gd) is not { } tex || dest.Width <= 0 || dest.Height <= 0)
            return;
        var part = source ?? new Rectangle(0, 0, tex.Width, tex.Height);
        _sb.End();
        Begin(BlendState.AlphaBlend, part.Size == dest.Size ? SamplerState.PointClamp : SamplerState.LinearClamp);
        Put(tex, dest, part, Color.White * (Alpha * alpha));
        _sb.End();
        Begin();
    }

    private static readonly Dictionary<string, (DateTime At, Texture2D Tex)> s_fresh = new();

    /// <summary>
    /// A picture file that may change while the game runs (a preview taken during play): loaded again when its file is
    /// newer, smoothed, cut to fill <paramref name="dest"/> (its middle kept). False: no file there.
    /// </summary>
    public bool FreshPhoto(string path, Rectangle dest)
    {
        var at = System.IO.File.Exists(path) ? System.IO.File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
        if (at == DateTime.MinValue)
            return false;
        if (!s_fresh.TryGetValue(path, out var e) || e.At != at)
        {
            e.Tex?.Dispose();
            Texture2D tex;
            try
            {
                using var f = System.IO.File.OpenRead(path);
                tex = Texture2D.FromStream(_gd, f);
            }
            catch { return false; }
            s_fresh[path] = e = (at, tex);
        }
        // fill the box, the picture's middle kept
        float k = Math.Max(dest.Width / (float)e.Tex.Width, dest.Height / (float)e.Tex.Height);
        int sw = (int)(dest.Width / k), sh = (int)(dest.Height / k);
        var src = new Rectangle((e.Tex.Width - sw) / 2, (e.Tex.Height - sh) / 2, sw, sh);
        _sb.End();
        Begin();
        Put(e.Tex, dest, src, Color.White * Alpha);
        _sb.End();
        Begin();
        return true;
    }

    /// <summary>
    /// Pixels (RGBA 0xAABBGGRR, alpha under 128 not drawn) of w x h, drawn enlarged into a rectangle (sharp pixels:
    /// as big as fits by a whole number, centered; the whole rectangle when it is smaller than the picture).
    /// The textures are reused from frame to frame. For soft colors: <see cref="Veil"/>.
    /// </summary>
    public void Pixels(int w, int h, uint[] rgba, Rectangle dest)
    {
        var t = Pooled(w, h);
        var px = new Color[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            uint c = rgba[i];
            px[i] = (c >> 24) < 128 ? Color.Transparent : new Color(c | 0xff000000);
        }
        t.SetData(px);
        _sb.End();
        Begin(BlendState.AlphaBlend, SamplerState.PointClamp);
        Put(t, Sharp(w, h, dest), null, Color.White * Alpha);
        _sb.End();
        Begin();
    }

    /// <summary>
    /// A veil over a rectangle: <paramref name="w"/> x <paramref name="h"/> colors spread evenly over it, row after row, each going
    /// softly into the next: a darkness with holes of light, a fog, the light of a whole room, drawn at once whatever their
    /// number. The colors are those of every drawing here: <c>Color.Black * 0.6f</c> darkens what is under it, and one without
    /// opacity (<c>new Color(40, 25, 5, 0)</c>) adds its light to it.
    /// </summary>
    public void Veil(int w, int h, Color[] colors, Rectangle dest)
    {
        ArgumentNullException.ThrowIfNull(colors);
        if (w < 1 || h < 1 || colors.Length < w * h)
            throw new ArgumentException($"{w} x {h} colors are needed", nameof(colors));
        var t = Pooled(w, h);
        t.SetData(colors, 0, w * h);
        Put(t, dest, null, Color.White * Alpha);
    }

    // The next of the textures reused from picture to picture, of that size.
    private Texture2D Pooled(int w, int h)
    {
        Texture2D t = null;
        while (_poolUsed < _pool.Count)
        {
            var c = _pool[_poolUsed];
            if (c.Width == w && c.Height == h)
            {
                t = c;
                break;
            }
            c.Dispose();
            _pool.RemoveAt(_poolUsed);
        }
        if (t == null)
        {
            t = new Texture2D(_gd, w, h);
            _pool.Insert(_poolUsed, t);
        }
        _poolUsed++;
        return t;
    }
}
