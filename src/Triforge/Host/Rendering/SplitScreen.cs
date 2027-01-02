using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Presentation.Hd;
using Triforge.Engine.Play;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// Several players on one computer (<see cref="Partners"/>): the window in as many parts, each with one's own view of the same world. A
/// view is the game's whole picture drawn once more from that player's camera, with its filter and its HD effects, into a texture of
/// its part's size. While the game shows one thing to all (a map, a door they go through), the picture is one again.
/// </summary>
internal sealed class SplitScreen
{
    private sealed class View
    {
        public HdLayers Hd;
        public FrameRenderer Renderer;
        public ShaderPipeline Shaders;
        public RenderTarget2D Target;
        public (int X, int Y) Shift;   // its camera, from the game's
        public (Vector4?, float) Lens;   // what shows of its picture
        public bool IsOwn;   // it is of its own size, though another one stands back
    }

    private const int kGap = 2;   // the line between two views, for 720 lines
    private const double kTooSlow = 9, kFastAgain = 6;   // (milliseconds for all the views: motion smoothing given up, taken up again)

    private readonly GraphicsDevice _gd;
    private readonly ContentManager _content;
    private readonly SpriteBatch _batch;
    private readonly View[] _views = new View[Partners.Most];
    private int _sides = -1;   // the views' extra columns, while the picture is in parts
    private bool _asked = true;   // the views are to be drawn again
    private (int Players, Rectangle Window, int Width, int Height, int Flags) _last;
    private double _takes;   // what drawing them all takes, in milliseconds, of late
    private bool _keepsUp = true;

    public SplitScreen(GraphicsDevice gd, ContentManager content, SpriteBatch batch)
    {
        (_gd, _content, _batch) = (gd, content, batch);
        Presentation.Ui.UiScreens.AddHud(EmptyPart);
    }

    // Three players: the fourth part says how to come in.
    private static void EmptyPart(Presentation.Ui.UiPainter p)
    {
        if (Worlds.Several || !Partners.On || Partners.Count != 3 || Partners.Persons != 3 || !Shown || !Presentation.Input.Party.On || Presentation.Input.Party.Far)
            return;
        var r = Parts(p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height), 4)[3];
        float S = p.S, line = p.LineHeight(Presentation.Ui.UiTextSize.Normal);
        var lines = p.Wrap(Presentation.Ui.EngineTexts.PlayersEnter.Text, r.Width - 60 * S, Presentation.Ui.UiTextSize.Normal);
        float y = r.Center.Y - (lines.Count + 1) * line / 2;
        p.TextCentered(Presentation.Ui.EngineTexts.PlayersPlayer.Format(4), r.Center.X, y, Presentation.Ui.UiTheme.Section);
        foreach (var l in lines)
            p.TextCentered(l, r.Center.X, y += line, Presentation.Ui.UiTheme.Dim);
    }

    /// <summary>The window is in parts now (one alone, when the others play on their own device).</summary>
    public static bool Shown => Partners.Split || Worlds.Several;

    private static (int[] Seen, int Links) s_mine;

    /// <summary>The players this screen is for: all of them, but for those who play on another device. (One who joins is not in yet: the first one's view.)</summary>
    private static int[] Seen()
    {
        if (Worlds.Several)
            return s_mine.Seen is { Length: > 0 } ? s_mine.Seen : Enumerable.Range(0, Worlds.Players).ToArray();
        var here = Presentation.Input.Party.Here.Select(p => Enumerable.Range(0, Partners.Count).FirstOrDefault(l => Worlds.PlayerOf(l) == p, -1)).Where(i => i >= 0).DefaultIfEmpty(0).ToArray();
        if (Presentation.Input.Party.Far)
            s_mine = (here, Partners.Count);
        else if (s_mine.Links != Partners.Count || s_mine.Seen.Length != here.Length)   // (they left while the game waits: their Link goes with its next frame)
            return Enumerable.Range(0, Partners.Count).Where(l => !Partners.IsComputer(l)).ToArray();
        return s_mine.Seen;
    }

    /// <summary>The parts of the window, a player each: two one above the other or side by side (the option), three or four by quarters.</summary>
    public static Rectangle[] Parts(Rectangle window, int players)
    {
        int gap = Math.Max(1, kGap * window.Height / 720);
        int across = players > 2 || players == 2 && Beside ? 2 : 1, down = players > across ? 2 : 1;
        int w = (window.Width - gap * (across - 1)) / across, h = (window.Height - gap * (down - 1)) / down;
        var parts = new Rectangle[players];
        for (int i = 0; i < players; i++)
            parts[i] = new Rectangle(window.X + i % across * (w + gap), window.Y + i / across * (h + gap), w, h);
        return parts;
    }

    private static bool Beside => Engine.Settings.SettingsStore.General.Display.PlayersBeside;

    // The whole picture in a part: one narrower than the SNES's picture (two side by side) has a band above and below.
    private static Rectangle Fit(Point part, int width, int height)
    {
        float scale = Math.Min(part.X / (float)width, part.Y / (float)height);
        int w = (int)MathF.Round(width * scale), h = (int)MathF.Round(height * scale);
        return part.X - w <= 2 && part.Y - h <= 2 ? new Rectangle(Point.Zero, part) : new Rectangle((part.X - w) / 2, (part.Y - h) / 2, w, h);
    }

    /// <summary>A frame of the game ran.</summary>
    public void NewGameFrame()
    {
        _asked = true;
        foreach (var v in _views)
        {
            v?.Renderer.NewGameFrame();
            v?.Renderer.Invalidate();
        }
    }

    public void Invalidate() => _asked = true;

    /// <summary>The picture's width before a frame runs: what a player sees decides who is awake.</summary>
    public void SetSides(Rectangle window, int ownSides, int height)
    {
        int sides = ownSides;
        if (!Partners.On && !Worlds.Several)
            s_mine = default;
        if ((Partners.On || Worlds.Several) && Shown)
        {
            var who = Seen();
            var part = Parts(window, who.Length)[0];
            if (who.Length > 1)
                sides = Math.Clamp((int)Math.Round((part.Width * (double)height / part.Height - 256) / 2), 0, Snes.Ppu.kPpuMostLeftRight);
        }
        else if (_sides < 0)
            return;
        if (sides != _sides || ZeldaRtl.Env.ppu.ownLeftRight != sides)
            ZeldaRtl.Env.ppu.SetOwnSides(sides);
        _sides = Partners.On || Worlds.Several ? sides : -1;
    }

    /// <summary>
    /// Draws every view in its part of the window: made again when the game went on, or between two of its frames with motion smoothing,
    /// as long as this computer makes them fast enough (four views are four pictures of the game: else one for each frame, as without it).
    /// </summary>
    public void Draw(Rectangle window, int renderFlags, uint frame, double gameFrames, int height)
    {
        int[] who = Seen();
        int players = who.Length, width = 256 + 2 * ZeldaRtl.Env.ppu.ownLeftRight;
        var parts = Parts(window, players);
        var now = (players, window, width, height, renderFlags);
        bool smooth = _keepsUp && MotionSmoothing.Active, again = _asked || smooth || now != _last || Presentation.Ui.UiScreens.IsOpen;
        (_asked, _last) = (false, now);
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        var targets = _gd.GetRenderTargets();
        try
        {
            for (int i = 0; again && i < players; i++)
            {
                var v = _views[i] ??= Make(width, height, renderFlags);
                var size = parts[i].Size;
                if (v.Target == null || v.Target.Width != size.X || v.Target.Height != size.Y)
                {
                    v.Target?.Dispose();
                    v.Target = new RenderTarget2D(_gd, size.X, size.Y, false, SurfaceFormat.Color, DepthFormat.None);
                }
                int at = i;
                Worlds.In(who[i], link =>
                {
                    Partners.Viewing = Partners.On ? link : -1;
                    if (ZeldaRtl.Env.ppu.ownLeftRight != _sides && _sides >= 0)
                        ZeldaRtl.Env.ppu.SetOwnSides(_sides);
                    v.IsOwn = Partners.Viewing >= 0 && ZeldaRtl.Env.ppu.Grown && Lens.Wanted && Partners.IsNear(link);
                    if (v.IsOwn)
                    {
                        ZeldaRtl.MoveView();   // (for all the views: as large as they are)
                        ZeldaRtl.Env.ppu.ShowOwn(true);
                    }
                    try
                    {
                        // (what the HD effects keep of a picture is the last one's drawn: each view's is made again)
                        v.Renderer.Invalidate();
                        v.Renderer.Render(width, height, renderFlags, frame, smooth ? gameFrames : 1);
                        v.Shift = (ZeldaRtl.Env.ppu.viewShiftX, ZeldaRtl.Env.ppu.viewShiftY);
                        v.Lens = Lens.Now;
                        v.Shaders.Output = v.Target;
                        v.Shaders.Draw(v.Renderer.Picture, Fit(size, width, height), frame, width, height, v.Renderer.Hud);
                    }
                    finally
                    {
                        ZeldaRtl.Env.ppu.ShowOwn(false);
                        Partners.Viewing = -1;
                    }
                });
            }
        }
        finally
        {
            Partners.Viewing = -1;
            _gd.SetRenderTargets(targets.Length == 0 ? null : targets);
        }
        if (again)
        {
            _takes += (Math.Min(System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds, 40) - _takes) / 30;
            _keepsUp = _takes < (_keepsUp ? kTooSlow : kFastAgain);
        }
        var seen = new Presentation.Ui.UiScreens.PlayerView[players];
        for (int i = 0; i < players; i++)
        {
            var (player, shift, lens, isOwn) = (who[i], _views[i].Shift, _views[i].Lens, _views[i].IsOwn);
            seen[i] = new(parts[i], Fit(parts[i].Size, width, height), width, height, () =>
            {
                Partners.Viewing = Worlds.Several ? -1 : player;
                (ZeldaRtl.Env.ppu.viewShiftX, ZeldaRtl.Env.ppu.viewShiftY) = shift;
                Lens.Now = lens;
                ZeldaRtl.Env.ppu.ShowOwn(isOwn);
            }, Worlds.Several ? -1 : player);
        }
        Presentation.Ui.UiScreens.Views = seen;
        _gd.Clear(Color.Black);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        for (int i = 0; i < players; i++)
            _batch.Draw(_views[i].Target, parts[i], Color.White);
        _batch.End();
    }

    private View Make(int width, int height, int renderFlags)
    {
        var hd = new HdLayers(_gd, _content);
        var view = new View { Hd = hd, Renderer = new FrameRenderer(_gd, hd), Shaders = new ShaderPipeline(_gd, _content, _batch, hd) };
        view.Renderer.Create(width, height, renderFlags);
        return view;
    }
}
