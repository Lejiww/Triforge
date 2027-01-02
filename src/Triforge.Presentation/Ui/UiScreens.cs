using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// What the player did this frame, from the keyboard, the controllers and the mouse: directions (repeating while
/// held), confirm / back, the previous / next tab, a page up / down, and the mouse (position, a click, the wheel).
/// Through the player's bindings (Input.InputBindings): the SNES directions, A (confirm), B (back) or the two buttons chosen
/// for the menus, L / R (tabs), Y / X (page up / down); and always the arrows, Enter / Space, Escape / Backspace, Q / E and Page up / down.
/// </summary>
public sealed class UiInput
{
    internal UiInput() { }

    /// <summary>Up pressed this frame, or repeating while held.</summary>
    public bool Up { get; internal set; }
    /// <summary>Down pressed this frame, or repeating while held.</summary>
    public bool Down { get; internal set; }
    /// <summary>Left pressed this frame, or repeating while held.</summary>
    public bool Left { get; internal set; }
    /// <summary>Right pressed this frame, or repeating while held.</summary>
    public bool Right { get; internal set; }
    /// <summary>The directions held now, however long (-1, 0 or 1 each way): something carried across the screen.</summary>
    internal Point Held { get; set; }
    /// <summary>Confirm pressed this frame (A, Enter, Space).</summary>
    public bool Confirm { get; internal set; }
    /// <summary>Back pressed this frame (B, Escape, Backspace, the right mouse button).</summary>
    public bool Back { get; internal set; }
    /// <summary>The previous tab asked for this frame (L, Q).</summary>
    public bool PrevTab { get; internal set; }
    /// <summary>The next tab asked for this frame (R, E).</summary>
    public bool NextTab { get; internal set; }
    /// <summary>A page up asked for this frame (Y, Page up).</summary>
    public bool PageUp { get; internal set; }
    /// <summary>A page down asked for this frame (X, Page down).</summary>
    public bool PageDown { get; internal set; }
    /// <summary>Y or Page up is down now, since this frame or before (for what shows only while it is held).</summary>
    public bool HoldsPageUp { get; internal set; }
    /// <summary>Confirm is down now, since this frame or before (a line drawn while it is held).</summary>
    internal bool HoldsConfirm { get; set; }
    /// <summary>Where the left mouse button or a finger is down now, in window pixels; null: nowhere. A finger that moves is
    /// where it is now.</summary>
    public Point? PressedAt { get; internal set; }
    /// <summary>Two fingers are on the screen, or were since the first came down: <see cref="PressedAt"/> is no drag of one then.</summary>
    public bool TwoFingers { get; internal set; }
    /// <summary>
    /// Two fingers pinch: this much nearer this frame (more than 1) or further (less), 1 when they don't. What was under
    /// <see cref="PinchFrom"/> goes to <see cref="PinchTo"/>, which may move without a pinch too. On a screen that is not made
    /// for touch it also turns the wheel.
    /// </summary>
    public float Pinch { get; internal set; } = 1;
    /// <summary>The middle between the two fingers as it was the frame before, in window pixels (see <see cref="Pinch"/>).</summary>
    public Vector2 PinchFrom { get; internal set; }
    /// <summary>The middle between the two fingers now, in window pixels (see <see cref="Pinch"/>).</summary>
    public Vector2 PinchTo { get; internal set; }
    /// <summary>
    /// Two fingers swept up (1) or down (-1) this frame, 0 none: a floor up or down on the map of a dungeon. On a screen that is
    /// not made for touch it also presses <see cref="Up"/> or <see cref="Down"/>.
    /// </summary>
    public int FloorSwipe { get; internal set; }
    /// <summary>Select pressed (as the player bound it, or a test script's).</summary>
    public bool Select { get; internal set; }
    /// <summary>The mouse's position, in window pixels.</summary>
    public Point Mouse { get; internal set; }
    /// <summary>The mouse moved this frame.</summary>
    public bool MouseMoved { get; internal set; }
    /// <summary>The left mouse button pressed this frame.</summary>
    public bool Click { get; internal set; }
    /// <summary>The wheel's steps this frame (+ up).</summary>
    public int Wheel { get; internal set; }
    /// <summary>The right mouse button pressed this frame (<see cref="Back"/> says it too: a right click goes back).</summary>
    public bool RightClick { get; internal set; }
    /// <summary>The left mouse button held down.</summary>
    public bool MouseDown { get; internal set; }
    /// <summary>What <see cref="Click"/> says came from a finger: it points at nothing between two touches.</summary>
    public bool Touch { get; internal set; }
    /// <summary>The finger on the screen, or let go this frame, in its pixels (null: none).</summary>
    internal Input.TouchPad.FingerState? Finger { get; set; }
    /// <summary>
    /// The pixels a finger dragged the page this frame (+ down), and those it runs on when let go: on a screen made for
    /// touch, take them from its scroll (<c>_scroll -= input.Drag</c>). 0 without a finger.
    /// </summary>
    public float Drag { get; internal set; }
    /// <summary>
    /// A finger swept the screen sideways and was let go this frame: -1 to the left (the next page comes from the right), 1 to
    /// the right, 0 none. The mouse and the keys have the tabs (<see cref="PrevTab"/>, <see cref="NextTab"/>).
    /// </summary>
    public int Swipe { get; internal set; }
    /// <summary>The characters typed this frame (the system's keyboard layout, accents included; no control character).</summary>
    public string Text { get; internal set; } = "";
    /// <summary>The keyboard's whole state, for screens that need more (a key to bind, a shortcut).</summary>
    public KeyboardState Keyboard { get; internal set; }
    /// <summary>The first controller's whole state, for screens that need more.</summary>
    public GamePadState Pad { get; internal set; }

    /// <summary>Anything pressed this frame (a direction, a button, a click, the wheel).</summary>
    public bool Any => Up || Down || Left || Right || Confirm || Back || PrevTab || NextTab || PageUp || PageDown || Click || Wheel != 0;
}

/// <summary>An HD screen of the engine: drawn at the window's size over the paused game.</summary>
public abstract class UiScreen
{
    /// <summary>The screen asked to close (<see cref="Close"/>); the engine takes it away.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>Closes the screen (at the end of this frame).</summary>
    public void Close() => IsClosed = true;

    /// <summary>Seconds since the screen opened.</summary>
    public double Age { get; internal set; }

    /// <summary>
    /// One picture of the screen: what the player did. Called as often as the player's screen shows a picture, 60 times a second or
    /// 144: what moves by itself is counted with <see cref="Age"/>, never by the calls.
    /// </summary>
    public abstract void Update(UiInput input);

    /// <summary>Draws the screen, at the window's size.</summary>
    public abstract void Draw(UiPainter p);

    /// <summary>Called once when the screen closes.</summary>
    public virtual void OnClose() { }

    /// <summary>Called once after the screen closed (after OnClose), by whoever opened it.</summary>
    public event Action Closed;

    internal void RaiseClosed() => Closed?.Invoke();

    /// <summary>The game shows through, dimmed (pause menus), or the theme's background covers it.</summary>
    public virtual bool ShowsGame => true;

    /// <summary>
    /// The sound goes on while this screen is open (the game's music, a preview), as under the game's own item menu;
    /// else the game is silent with its frames paused.
    /// </summary>
    public virtual bool KeepsSound => false;

    /// <summary>The game runs under it (the inspector's Run), its buttons still the screen's; else it is paused.</summary>
    public virtual bool RunsGame => false;

    /// <summary>
    /// The game's picture stays whole behind it: what is drawn in HD over the game (<see cref="UiScreens.AddHud"/>: a mod's shadows,
    /// its light, its HUD) is drawn while it is open, also under another screen opened over it.
    /// </summary>
    internal virtual bool KeepsHud => false;

    /// <summary>The game showing through is dimmed (pause menus); a screen over the playing game (a chat line) keeps it bright.</summary>
    public virtual bool DimsGame => true;

    /// <summary>Window pixels it keeps on the right (a side panel): the game's picture fits in the rest.</summary>
    public virtual int ReserveRight(int windowWidth, int windowHeight) => 0;

    /// <summary>
    /// It takes the whole keyboard (typed text, every key): the host's own keys (P, F1-F10, F12...) wait while it is
    /// on top. Ctrl+I still toggles the inspector.
    /// </summary>
    public virtual bool TakesKeyboard => false;

    /// <summary>
    /// An engine's screen, made for the fingers too: on a touch system everything on it is a little bigger, the pad drawn over
    /// the game leaves the screen, and a tap is a click. (A mod's screen that is not made for touch keeps the pad: its size is the design's.)
    /// </summary>
    internal virtual bool TouchSized => false;

    /// <summary>A <see cref="TouchSized"/> screen with no button of its own to leave it: one is drawn at its foot, in the keys' help's place.</summary>
    internal virtual bool TouchBack => false;

    /// <summary>The finger drags something of it (a color, a button): it is the mouse, held; else a drag scrolls.</summary>
    internal virtual bool TakesDrag => false;

    /// <summary>
    /// On a touch screen it is drawn beside the buttons: between two columns of them, or above them on a phone held upright (a
    /// mod's own screen: Input.TouchPad.Room).
    /// </summary>
    internal virtual bool TouchColumns => false;

    /// <summary>The screens under it are not drawn: the game alone behind it, not dimmed.</summary>
    internal virtual bool Alone => false;

    /// <summary>It covers only a part of the screen under it (a question, a list that opened): that one shows, also beside the game.</summary>
    internal virtual bool Over => false;

    /// <summary>The pixels of a drag that are one step of the wheel (0: the screen scrolls by the pixel, <see cref="UiInput.Drag"/>).</summary>
    internal virtual float DragStep => 0;
}

/// <summary>
/// The HD screens open, a stack (the options over the pause menu...): the top one gets the input, all are drawn
/// bottom up. The game is paused while one is open (the host). A screen that throws closes (it is logged).
/// </summary>
internal static partial class UiScreens
{
    private static readonly List<UiScreen> s_stack = new();
    private static readonly List<Texture2D> s_pool = new();
    private static KeyboardState s_prevKb;
    private static MouseState s_prevMouse;
    private static int s_held = -1;
    private static double s_heldFor;   // seconds the direction has been held

    // Held directions repeat in real time (the host runs one update per picture, 60 to several hundred a second).
    internal const double RepeatDelay = 0.40, RepeatEvery = 0.08;
    private static double s_time;

    public static bool IsOpen => s_stack.Count != 0;

    /// <summary>The window's size (pixels), as last drawn.</summary>
    public static Point WindowSize { get; private set; }

    /// <summary>The top screen's type name (diagnostics), or "".</summary>
    public static string TopName => s_stack.Count != 0 ? s_stack[^1].GetType().Name : "";

    /// <summary>An open screen keeps the sound going (<see cref="UiScreen.KeepsSound"/>).</summary>
    public static bool KeepsSound
    {
        get
        {
            foreach (var s in s_stack)
                if (s.KeepsSound)
                    return true;
            return false;
        }
    }

    /// <summary>Only the pause menu and the options are open: the game's own menus, that can be left at any time.</summary>
    public static bool OnlyMenus => s_stack.TrueForAll(s => s is PauseScreen or OptionsScreen or ChoiceListScreen);

    // The window takes another size or another place under a mouse that lies still: it is at another point of it, and has not moved.
    private static double s_windowStill;
    private static int s_windowUpdates;

    /// <summary>The window has just taken another size or place.</summary>
    internal static void WindowChanged() => (s_windowStill, s_windowUpdates) = (s_time + 0.5, 20);

    /// <summary>The window is still taking its new size or place: the mouse points at nothing by itself.</summary>
    internal static bool WindowMoving => s_windowUpdates > 0 || s_time < s_windowStill;

    /// <summary>How many screens are open, one over the other.</summary>
    public static int Count => s_stack.Count;

    public static UiScreen Top => s_stack.Count != 0 ? s_stack[^1] : null;

    /// <summary>The top screen lets the game run under it (<see cref="UiScreen.RunsGame"/>).</summary>
    public static bool RunsGame => Top != null && (Top.RunsGame || Input.NetParty.Running);   // (others play in it)

    /// <summary>The top screen takes the whole keyboard (<see cref="UiScreen.TakesKeyboard"/>).</summary>
    public static bool TakesKeyboard => Top?.TakesKeyboard == true;

    /// <summary>The window pixels the top screen keeps on the right (<see cref="UiScreen.ReserveRight"/>), at most half.</summary>
    public static int ReservedRight(int windowWidth, int windowHeight)
    {
        var top = Top;
        if (top == null)
            return 0;
        try { return Math.Clamp(top.ReserveRight(windowWidth, windowHeight), 0, windowWidth / 2); }
        catch (Exception) { return 0; }
    }

    private static int s_steps;

    /// <summary>One game frame wanted while a screen keeps the game paused (the inspector's Step).</summary>
    public static void StepGame() => s_steps++;

    /// <summary>The host: a game frame was asked for (taken).</summary>
    public static bool TakeStep()
    {
        if (s_steps == 0)
            return false;
        s_steps--;
        return true;
    }

    private static readonly System.Text.StringBuilder s_typed = new();

    /// <summary>The host: a character typed (the window's text input), given to the screens with the next frame.</summary>
    public static void Typed(char c)
    {
        if (!char.IsControl(c) && s_stack.Count != 0)   // typed while playing: no screen's
            lock (s_typed)
                if (s_typed.Length < 256)
                    s_typed.Append(c);
    }

    public static void Open(UiScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        if (TakesBeside(screen))
            return;
        s_stack.Add(screen);
        s_justOpened = true;
        lock (s_typed) s_typed.Clear();   // what was typed before is not the new screen's   // buttons already down (the one that opened it) do not count
    }

    private static bool s_justOpened;

    public static void CloseAll()
    {
        while (s_stack.Count != 0)
        {
            var s = s_stack[^1];
            s.Close();
            Pop(s);
        }
    }

    /// <summary>
    /// One picture of the top screen (host, as often as the player's screen shows one; the window having the focus or not). Scripted: the
    /// game's buttons held by a test script (TF_HOLD bits: B 1, Y 2, Start 8, Up 16, Down 32, Left 64, Right 128,
    /// A 256, X 512, L 1024, R 2048), as the controller's.
    /// </summary>
    public static void Update(double seconds, bool active, int scripted = 0)
    {
        s_time += seconds;
        foreach (var s in s_stack)
            s.Age += seconds;
        if (s_windowUpdates > 0)
            s_windowUpdates--;
        var top = Top;
        if (top == null)
            return;
        Input.InputDevice.Poll(active, scripted);
        var input = Read(active, scripted, seconds);
        try { top.Update(input); }
        catch (Exception ex)
        {
            Fail(top, "Update", ex);
            top.Close();
        }
        for (int i = s_stack.Count - 1; i >= 0; i--)
            if (s_stack[i].IsClosed)
                Pop(s_stack[i]);
    }

    /// <summary>Closes a screen that was not shown: who opened it is told, as of one that was.</summary>
    internal static void Dismiss(UiScreen s)
    {
        s.Close();
        Pop(s);
    }

    private static void Pop(UiScreen s)
    {
        s_stack.Remove(s);
        try { s.OnClose(); }
        catch (Exception ex) { Fail(s, "OnClose", ex); }
        try { s.RaiseClosed(); }
        catch (Exception ex) { Fail(s, "Closed", ex); }
    }

    /// <summary>
    /// Draws the screens over what the host drew: the game's picture in <paramref name="gameView"/> (window pixels),
    /// <paramref name="gameWidth"/> x <paramref name="gameHeight"/> game pixels (256 wide plus the wide sides).
    /// </summary>
    public static void Draw(SpriteBatch sb, GraphicsDevice gd, Rectangle gameView, int gameWidth, int gameHeight)
    {
        var size = new Point(gd.Viewport.Width, gd.Viewport.Height);
        if (size != WindowSize)
            WindowChanged();
        WindowSize = size;
        s_keyAreas.Clear();
        if (s_stack.Count == 0)
            return;
        var p = new UiPainter(sb, gd, s_pool, s_time) { GameView = gameView, GameWidth = gameWidth, GameHeight = gameHeight, TextZoom = TextZoom };
        p.Begin();
        float design = p.S;
        var whole = gd.Viewport.Bounds;
        var bottom = s_stack[0];
        bool alone = Top.Alone;
        if (bottom.ShowsGame && bottom.DimsGame && !alone)
            p.Fill(new Rectangle(0, 0, p.Width, p.Height), new Color(0, 0, 0, 160));
        foreach (var s in alone ? new[] { Top } : s_stack.ToArray())
        {
            p.Alpha = (float)Math.Min(1, s.Age / 0.18);   // a quick fade in
            var room = s.TouchColumns ? Input.TouchPad.Room : Rectangle.Empty;
            p.Within(whole);
            if (room.IsEmpty)
                p.S = s.TouchSized ? design * TouchZoom(design) : design;
            else
            {
                if (!s.ShowsGame)
                    p.Fill(whole, UiTheme.BarBack);
                p.Within(room);
            }
            Scale = p.S;
            p.Touching = s.TouchSized && Input.TouchPad.Touching;
            s_keyAreas.Clear();
            p.KeyAreas = s_keyAreas;
            try
            {
                s.Draw(p);
                if (s == Top)
                    s_touches.Back = DrawBack(p, s);
            }
            catch (Exception ex)
            {
                Fail(s, "Draw", ex);
                s.Close();
            }
        }
        p.Within(whole);
        p.End();
    }

    /// <summary>The scale (<see cref="UiPainter.S"/>) the top screen was last drawn with.</summary>
    internal static float Scale { get; private set; } = 1;

    // A finger is bigger than a pointer: the engine's screens on a phone, as big as its height allows.
    private static float TouchZoom(float design) =>
        Input.TouchPad.Exists ? Math.Clamp(0.7f * Input.TouchPad.Density / design, 1, 1.45f) : 1;

    /// <summary>What that button takes at the foot of the window, in the design's units.</summary>
    internal const int BackRoom = 55;

    // The way out of a full screen touched with the fingers, where the keys' help is with a controller.
    private static Rectangle DrawBack(UiPainter p, UiScreen s)
    {
        if (!p.Touching || !s.TouchBack)
            return Rectangle.Empty;
        float S = p.S, h = 46 * S, w = p.Measure(EngineTexts.HintBack, UiTextSize.Normal).X + 78 * S;
        var back = new Rectangle((int)(44 * S), (int)(p.Height - BackRoom * S), (int)w, (int)h);
        p.Fill(back, UiTheme.Row);
        p.Triangle(new Vector2(back.X + 24 * S, back.Center.Y), -1, 14 * S, UiTheme.Gold);
        p.Text(EngineTexts.HintBack, back.X + 44 * S, back.Y + (h - p.LineHeight(UiTextSize.Normal)) / 2, UiTheme.Text, UiTextSize.Normal);
        return back;
    }

    /// <summary>The screens' text size (the options' Menu text size): 1, 1.15 or 1.3.</summary>
    internal static float TextZoom => Math.Clamp(Engine.Settings.SettingsStore.General.Display.MenuTextSize, 100, 130) / 100f;

    private static readonly List<HudDrawing> s_hud = new();

    /// <summary>The pieces of the HUD are not drawn, the fixed drawings are (a mod's scene).</summary>
    internal static bool HudAway { get; set; }

    /// <summary>The layer running other screens beside these (the mods'), set at start.</summary>
    public static IUiHost Host { get; set; } = new StandaloneUiHost();

    /// <summary>
    /// A drawing over the game's picture while the game runs (Game.Ui.Hud): a mod's, the player can move it among the HUD's pieces,
    /// unless it is said fixed.
    /// </summary>
    public static HudDrawing AddHud(Action<UiPainter> draw, bool isFixed = false) => AddHud(new HudDrawing(draw, isFixed));

    /// <summary>The same with a name of its own.</summary>
    public static HudDrawing AddHud(HudDrawing drawing)
    {
        lock (s_hud) s_hud.Add(drawing);
        return drawing;
    }

    public static void RemoveHud(HudDrawing drawing)
    {
        HudPlaces.Remove(drawing.Piece);
        lock (s_hud) s_hud.Remove(drawing);
    }

    /// <summary>
    /// A player's view on a split screen: its part of the window, the game's picture in that part, its size in game pixels, the way to that player's camera,
    /// and which of the game's Links that player is (-1: not one of those here).
    /// </summary>
    internal readonly record struct PlayerView(Rectangle Part, Rectangle Picture, int Width, int Height, Action Look, int Player);

    /// <summary>The views shown now (null: one picture for all).</summary>
    internal static PlayerView[] Views { get; set; }

    /// <summary>They were drawn that far from where they show.</summary>
    internal static void MoveViews(Point by) => Views = Views == null ? null : Array.ConvertAll(Views, v => v with
    {
        Part = new Rectangle(v.Part.Location + by, v.Part.Size), Picture = new Rectangle(v.Picture.Location + by, v.Picture.Size),
    });

    // What is tied to the world is drawn in each view, by its own camera; what is a part of the HUD, once.
    private static void PaintViews(UiPainter p, HudDrawing d)
    {
        var (whole, view, width, height, scale) = (p.Window, p.GameView, p.GameWidth, p.GameHeight, p.S);
        try
        {
            foreach (var v in Views)
            {
                v.Look();
                p.Within(v.Part);
                (p.GameView, p.GameWidth, p.GameHeight) = (v.Picture, v.Width, v.Height);
                p.Clip(p.GameView);
                d.Paint(p);
                p.Clip(null);
                p.Alpha = 1f;
            }
        }
        finally
        {
            ZeldaGame.Partners.Viewing = -1;
            ZeldaGame.ZeldaRtl.Env.ppu?.ShowOwn(false);
            p.Within(whole);
            (p.GameView, p.GameWidth, p.GameHeight, p.S) = (view, width, height, scale);
        }
    }

    /// <summary>What <paramref name="at"/> finds in the view at (or nearest to) a point of the window, with that view's own camera; it is given where the point is on that view's picture (0 to 1).</summary>
    internal static T InViewAt<T>(Vector2 point, Func<PlayerView, Vector2, T> at)
    {
        static float Off(Rectangle r, Vector2 p) => Vector2.DistanceSquared(p, Vector2.Clamp(p, r.Location.ToVector2(), new Vector2(r.Right, r.Bottom)));
        var v = Views.MinBy(v => Off(v.Part, point));
        var ppu = ZeldaGame.ZeldaRtl.Env.ppu;
        var (shiftX, shiftY, lens) = (ppu.viewShiftX, ppu.viewShiftY, Hd.Lens.Now);
        try
        {
            v.Look();
            return at(v, (point - v.Part.Location.ToVector2() - v.Picture.Location.ToVector2()) / v.Picture.Size.ToVector2());
        }
        finally
        {
            ZeldaGame.Partners.Viewing = -1;
            ppu.ShowOwn(false);
            (ppu.viewShiftX, ppu.viewShiftY, Hd.Lens.Now) = (shiftX, shiftY, lens);
        }
    }

    /// <summary>A point of one of the views (0: the first of this device's players), as <paramref name="at"/> finds it with that view's own camera, in the window.</summary>
    internal static Vector2 InView(UiPainter p, int view, Func<UiPainter, Vector2> at)
    {
        if (Views is not { Length: > 0 } views)
            return at(p);
        var (whole, all, width, height, scale) = (p.Window, p.GameView, p.GameWidth, p.GameHeight, p.S);
        var v = views[Math.Min(view, views.Length - 1)];
        try
        {
            v.Look();
            p.Within(v.Part);
            (p.GameView, p.GameWidth, p.GameHeight) = (v.Picture, v.Width, v.Height);
            return at(p) + new Vector2(v.Part.X - whole.X, v.Part.Y - whole.Y);
        }
        finally
        {
            ZeldaGame.Partners.Viewing = -1;
            ZeldaGame.ZeldaRtl.Env.ppu?.ShowOwn(false);
            p.Within(whole);
            (p.GameView, p.GameWidth, p.GameHeight, p.S) = (all, width, height, scale);
        }
    }

    /// <summary>
    /// Draws the HD HUD drawings over the game's picture, under the screens; none while a screen is open (the game
    /// waits then), but the one where the player moves them and those that keep them (<see cref="UiScreen.KeepsHud"/>).
    /// </summary>
    public static void DrawHud(SpriteBatch sb, GraphicsDevice gd, Rectangle gameView, int gameWidth, int gameHeight)
    {
        HudDrawing[] draws;
        lock (s_hud) draws = s_hud.ToArray();
        if (draws.Length == 0 || s_stack.Count != 0 && Top is not HudLayoutScreen && !s_stack.Exists(s => s.KeepsHud) || Host.OtherScreenOpen)
            return;
        var p = new UiPainter(sb, gd, s_pool, s_time) { GameView = gameView, GameWidth = gameWidth, GameHeight = gameHeight };
        p.Begin();
        foreach (var d in draws)
        {
            if ((HudAway || HudPlaces.Rests) && d.Piece != null)
                continue;
            Apart(p, d.Draw);
            p.Alpha = 1f;
            Diagnostics.ModTimes.Enter(d.Draw);
            try
            {
                if (d.IsFixed && Views != null)
                    PaintViews(p, d);
                else
                    d.Paint(p);
            }
            catch (Exception ex)
            {
                Host.HudFailed(d.Draw, ex);
                RemoveHud(d);
            }
            Diagnostics.ModTimes.Leave();
        }
        p.End();
        Apart(null, null);
    }

    /// <summary>Told, while a benchmark measures, that what was drawn till now is that drawing's (null: the engine's own).</summary>
    internal static Action<Delegate> Drew { get; set; }
    private static Delegate s_drawing;

    // Each mod's drawings are given to the graphics card on their own then, to be timed: all in one go else.
    private static void Apart(UiPainter p, Delegate next)
    {
        if (Drew == null)
            return;
        if (s_drawing?.Method.Module != next?.Method.Module || p == null)
        {
            if (p != null)
            {
                p.End();
                p.Begin();
            }
            Drew(s_drawing);
        }
        s_drawing = next;
    }

    // ---- drawings that are part of the game's picture, under its HUD (Game.Ui.Hud.AddUnder) ----

    private static readonly List<Action<UiPainter>> s_under = new();
    private static readonly List<Texture2D> s_underPool = new();   // (its own: the screens' textures are not thrown away for it)

    public static void AddUnder(Action<UiPainter> draw)
    {
        lock (s_under) s_under.Add(draw);
    }

    /// <summary>There are such drawings, whether they draw something now or not.</summary>
    public static bool HasUnder => s_under.Count != 0;

    /// <summary>
    /// Draws them into the picture set as the target, as large as the game's on the screen; false: none drew anything. A screen open
    /// over the game changes nothing: they are the game's picture.
    /// </summary>
    public static bool DrawUnder(SpriteBatch sb, GraphicsDevice gd, int gameWidth, int gameHeight)
    {
        Action<UiPainter>[] draws;
        lock (s_under) draws = s_under.ToArray();
        if (draws.Length == 0 || !UiTheme.Ready)
            return false;
        long before = gd.Metrics.DrawCount;
        var p = new UiPainter(sb, gd, s_underPool, s_time) { Under = true, GameView = gd.Viewport.Bounds, GameWidth = gameWidth, GameHeight = gameHeight };
        p.Begin();
        foreach (var draw in draws)
        {
            Apart(p, draw);
            p.Alpha = 1f;
            Diagnostics.ModTimes.Enter(draw);
            try { draw(p); }
            catch (Exception ex)
            {
                Host.HudFailed(draw, ex);
                lock (s_under) s_under.Remove(draw);
            }
            Diagnostics.ModTimes.Leave();
        }
        p.End();
        Apart(null, null);
        return gd.Metrics.DrawCount != before;
    }

    /// <summary>Something drawn in the HD look over the game's picture by the engine itself (the HD map's control hints).</summary>
    internal static void Paint(SpriteBatch sb, GraphicsDevice gd, Rectangle gameView, int gameWidth, int gameHeight, Action<UiPainter> draw)
    {
        if (!UiTheme.Ready)
            return;
        Input.InputDevice.Poll(Input.InputBindings.WindowActive, 0);
        var p = new UiPainter(sb, gd, s_pool, s_time) { GameView = gameView, GameWidth = gameWidth, GameHeight = gameHeight };
        p.Begin();
        draw(p);
        p.End();
    }

    private static readonly List<Texture2D> s_partPool = new();   // (its own: the screens' textures are not thrown away for it)

    /// <summary>Something drawn in the HD look into the picture set as the target (the panel beside the game), measured by that picture.</summary>
    internal static void PaintPart(SpriteBatch sb, GraphicsDevice gd, Action<UiPainter> draw)
    {
        if (!UiTheme.Ready)
            return;
        var p = new UiPainter(sb, gd, s_partPool, s_time);
        p.Begin();
        try { draw(p); }
        finally { p.End(); }
    }

    /// <summary>The P key's pause: a dark band across the game's picture with "PAUSE".</summary>
    public static void DrawPaused(SpriteBatch sb, GraphicsDevice gd, Rectangle gameView, int gameWidth, int gameHeight)
    {
        if (!UiTheme.Ready)
            return;
        var p = new UiPainter(sb, gd, s_pool, s_time) { GameView = gameView, GameWidth = gameWidth, GameHeight = gameHeight };
        p.Begin();
        float lh = p.LineHeight(UiTextSize.Title);
        int bandH = (int)(lh * 1.8f), y = gameView.Y + (gameView.Height - bandH) / 2;
        p.Fill(new Rectangle(gameView.X, y, gameView.Width, bandH), Color.Black * 0.7f);
        p.Fill(new Rectangle(gameView.X, y, gameView.Width, Math.Max(1, (int)(2 * p.S))), UiTheme.Gold * 0.6f);
        p.Fill(new Rectangle(gameView.X, y + bandH - Math.Max(1, (int)(2 * p.S)), gameView.Width, Math.Max(1, (int)(2 * p.S))), UiTheme.Gold * 0.6f);
        p.TextCentered(EngineTexts.PauseBand, gameView.X + gameView.Width / 2f, y + (bandH - lh) / 2f, UiTheme.Gold, UiTextSize.Title);
        p.End();
    }

    // A screen that throws: reported, then closed.
    private static void Fail(UiScreen s, string where, Exception ex) => Host.ScreenFailed(s, where, ex);

    private static int s_prevBits, s_bindings;
    private static bool s_prevMenu;

    private static string TakeTyped(bool active)
    {
        lock (s_typed)
        {
            string t = active ? s_typed.ToString() : "";
            s_typed.Clear();
            return t;
        }
    }

    private static UiInput Read(bool active, int scripted, double seconds)
    {
        bool pads = active || Input.InputBindings.ControllersActive;   // (behind another window too, where the player wants it)
        var kb = active ? Input.PlayerKeys.State : default;
        var pad = pads ? GamePad.GetState(PlayerIndex.One) : default;
        // The SNES buttons as the player bound them (keyboard and every controller), plus a test script's (same bits).
        int bits = (pads ? Input.InputBindings.KeyboardBits(kb, menus: true) | Input.InputBindings.ControllerBits(menus: true) : 0)
            | Input.InputBindings.ScriptedInMenus(scripted);
        bool menu = (pads || scripted != 0) && Input.InputBindings.MenuHeld(kb);   // the pause menu's own inputs go back too
        if (s_justOpened)
        {
            // A screen just opened: what is held now is what opened it, not a press for the new screen.
            s_justOpened = false;
            s_prevKb = kb;
            s_prevBits = bits;
            s_prevMenu = menu;
            s_held = -2;
            s_touches.Stop();
        }
        else if (s_bindings != Input.InputBindings.Changes)
        {
            // The buttons were just changed: the one still down (it confirmed that) may do something else now.
            s_prevBits = bits;
            s_prevMenu = menu;
        }
        s_bindings = Input.InputBindings.Changes;
        var mouse = Input.InputDevice.ScriptedMouse?.Invoke() ?? (active ? WindowPicture.OnPicture(Mouse.GetState()) : s_prevMouse);
        bool K(Keys k) => kb.IsKeyDown(k) && !s_prevKb.IsKeyDown(k);
        bool Held(Input.SnesButton b) => (bits & 1 << Input.InputBindings.Bit[(int)b]) != 0;
        int Way(Keys k, Input.SnesButton b) => kb.IsKeyDown(k) || Held(b) ? 1 : 0;
        bool P(Input.SnesButton b) => Held(b) && (s_prevBits & 1 << Input.InputBindings.Bit[(int)b]) == 0;

        // Directions repeat while held: the first move at once, then after RepeatDelay every RepeatEvery seconds.
        // The arrows and Page up / down always work, whatever the bindings (a player can't lock themselves out).
        int dir = kb.IsKeyDown(Keys.Up) || Held(Input.SnesButton.Up) ? 0
                : kb.IsKeyDown(Keys.Down) || Held(Input.SnesButton.Down) ? 1
                : kb.IsKeyDown(Keys.Left) || Held(Input.SnesButton.Left) ? 2
                : kb.IsKeyDown(Keys.Right) || Held(Input.SnesButton.Right) ? 3
                : kb.IsKeyDown(Keys.PageUp) || Held(Input.SnesButton.Y) ? 4
                : kb.IsKeyDown(Keys.PageDown) || Held(Input.SnesButton.X) ? 5 : -1;
        bool fire = false;
        if (s_held == -2)
            s_held = dir;   // held through the opening: waits for a release
        else if (dir != s_held)
        {
            s_held = dir;
            s_heldFor = 0;
            fire = dir >= 0;
        }
        else if (dir >= 0)
        {
            double before = s_heldFor;
            s_heldFor += seconds;
            fire = s_heldFor >= RepeatDelay && Math.Floor((s_heldFor - RepeatDelay) / RepeatEvery) != Math.Floor((before - RepeatDelay) / RepeatEvery);
        }

        int tab = Input.TvRemote.TakeTab();
        var input = new UiInput
        {
            Up = fire && dir == 0, Down = fire && dir == 1, Left = fire && dir == 2, Right = fire && dir == 3,
            PageUp = fire && dir == 4, PageDown = fire && dir == 5,
            Held = new Point(Way(Keys.Right, Input.SnesButton.Right) - Way(Keys.Left, Input.SnesButton.Left), Way(Keys.Down, Input.SnesButton.Down) - Way(Keys.Up, Input.SnesButton.Up)),
            HoldsPageUp = kb.IsKeyDown(Keys.PageUp) || Held(Input.SnesButton.Y),
            HoldsConfirm = kb.IsKeyDown(Keys.Enter) || kb.IsKeyDown(Keys.Space) || Held(Input.SnesButton.A),
            PressedAt = mouse.LeftButton == ButtonState.Pressed ? mouse.Position : null,
            // SNES A confirms, B goes back, L / R switch tabs; Enter / Space, Escape / Backspace and Q / E always do.
            Confirm = K(Keys.Enter) || K(Keys.Space) || P(Input.SnesButton.A),
            Select = P(Input.SnesButton.Select),
            Back = K(Keys.Escape) || K(Keys.Back) || P(Input.SnesButton.B) || menu && !s_prevMenu
                || mouse.RightButton == ButtonState.Pressed && s_prevMouse.RightButton == ButtonState.Released,
            PrevTab = K(Keys.Q) || P(Input.SnesButton.L) || tab < 0,
            NextTab = K(Keys.E) || P(Input.SnesButton.R) || tab > 0,
            Mouse = mouse.Position,
            MouseMoved = mouse.Position != s_prevMouse.Position && !WindowMoving,
            Click = mouse.LeftButton == ButtonState.Pressed && s_prevMouse.LeftButton == ButtonState.Released,
            RightClick = mouse.RightButton == ButtonState.Pressed && s_prevMouse.RightButton == ButtonState.Released,
            MouseDown = mouse.LeftButton == ButtonState.Pressed,
            Text = TakeTyped(active),
            Wheel = (mouse.ScrollWheelValue - s_prevMouse.ScrollWheelValue) / 120,
            Keyboard = kb,
            Pad = pad,
        };
        s_prevKb = kb;
        s_prevBits = bits;
        s_prevMenu = menu;
        s_prevMouse = mouse;
        Pointed(input);
        if (Input.TouchPad.Exists && (active || Input.TouchPad.Scripted != null))
            s_touches.Read(input, Input.TouchPad.Finger, Top, Input.TouchPad.Room, Input.TouchPad.Density, seconds);
        return input;
    }

    /// <summary>Where the mouse is, window pixels.</summary>
    internal static Point Pointer => s_prevMouse.Position;

    private static string s_pointed;   // the action whose help the mouse button is down on

    // The help of the keys is pressed with the mouse as the key itself is: the screen sees the key, not the click.
    private static void Pointed(UiInput input)
    {
        if (input.Click)
            foreach (var (r, action) in s_keyAreas)
                if (r.Contains(input.Mouse))
                {
                    s_pointed = action;
                    Press(input, action);
                    break;
                }
        if (s_pointed == null)
            return;
        if (!input.MouseDown)
        {
            s_pointed = null;
            return;
        }
        input.HoldsPageUp |= s_pointed is "PageUp" or "Clear";
        input.MouseDown = false;
        input.PressedAt = null;
    }

    // The click was on that key's help: the key is pressed instead.
    private static void Press(UiInput input, string action)
    {
        input.Click = false;
        switch (action)
        {
            case "Confirm": input.Confirm = true; break;
            case "Back": input.Back = true; break;
            case "PrevTab": input.PrevTab = true; break;
            case "NextTab": input.NextTab = true; break;
            case "PageUp" or "Clear": input.PageUp = true; break;
            case "PageDown": input.PageDown = true; break;
            case "Select": input.Select = true; break;
        }
    }

    /// <summary>Where a page is scrolled to, kept between its start and <paramref name="most"/>. Past one of them it runs on no more: the
    /// next tap is a tap, not what stops a page that looks still.</summary>
    internal static float Within(float scroll, float most)
    {
        float at = Math.Clamp(scroll, 0, Math.Max(0, most));
        if (at != scroll)
        {
            s_touches.Stop();
            s_besideTouches.Stop();
        }
        return at;
    }

    // Where the top screen last drew the help of a key that can be pressed there.
    private static readonly List<(Rectangle At, string Action)> s_keyAreas = new();

    private static readonly Touches s_touches = new();

    /// <summary>What a finger does on a screen: a tap is a click where it began, a drag scrolls (the page runs on a little when let go).</summary>
    private sealed class Touches
    {
        /// <summary>Where the top screen's Back button is drawn (empty: it has none).</summary>
        public Rectangle Back;

        private readonly Input.Gestures _two = new();
        private float _lastY, _dragged, _speed, _pinched;
        private bool _stopped;      // this touch only stopped the page running on
        private UiScreen _touched;  // the screen this touch began on: what it closed or opened is not touched by it

        /// <summary>The page runs on no more.</summary>
        public void Stop() => _speed = 0;

        /// <summary>The page still runs on by itself.</summary>
        public bool Runs => _speed != 0;

        // (room: where a screen beside the touch screen's buttons is, TouchPad.Room; what it is told is counted from there)
        public void Read(UiInput input, Input.TouchPad.FingerState f, UiScreen top, Rectangle room, float density, double seconds)
        {
            bool beside = top.TouchColumns && !room.IsEmpty;
            if (f.Pressed)
                _touched = beside && f.Start.Y >= room.Bottom ? null : top;   // (among the buttons under it: not the screen's)
            if (beside)
                f = f with { At = f.At - room.Location.ToVector2(), Start = f.Start - room.Location.ToVector2(), Second = f.Second - room.Location.ToVector2() };
            if ((f.Down || f.Released) && _touched != top)
                return;
            if (f.Down || f.Released)
                input.Finger = f;
            if (f.Down)
                input.PressedAt = f.At.ToPoint();
            var two = _two.Read(f, density);
            if (top.TakesDrag)
            {
                if (f.Down || f.Released)
                {
                    input.Mouse = f.At.ToPoint();
                    input.MouseMoved = input.Touch = true;
                    input.MouseDown = f.Down;
                    input.Click = f.Pressed;
                }
                return;
            }
            if (two.Two)
            {
                (input.TwoFingers, input.Pinch, input.PinchFrom, input.PinchTo, input.FloorSwipe) = (true, two.By, two.From, two.To, two.Floor);
                (_lastY, _speed) = (f.At.Y, 0);
                if (top.DragStep > 0)
                {
                    // (a screen that knows nothing of fingers: the wheel and the keys)
                    _pinched += MathF.Log(two.By) / MathF.Log(1.25f);
                    int steps = (int)_pinched;
                    _pinched -= steps;
                    input.Wheel += steps;
                    input.Up |= two.Floor > 0;
                    input.Down |= two.Floor < 0;
                }
                return;
            }
            _pinched = 0;
            if (f.Released && f.Moved)
            {
                // sideways for good, not a scroll that leans
                var way = f.At - f.Start;
                if (Math.Abs(way.X) > 48 * density && Math.Abs(way.X) > 1.6f * Math.Abs(way.Y))
                {
                    input.Swipe = way.X < 0 ? -1 : 1;
                    _speed = 0;
                }
            }
            float moved = 0;
            if (f.Pressed)
            {
                _lastY = f.At.Y;
                _stopped = Math.Abs(_speed) > 200 * density;   // (slower, it is all but still: a tap)
                _speed = _dragged = 0;
            }
            else if (f.Down && f.Moved)
            {
                moved = f.At.Y - _lastY;
                _lastY = f.At.Y;
                if (seconds > 0)
                    _speed = MathHelper.Lerp(_speed, moved / (float)seconds, 0.35f);
            }
            else if (f.Released && !f.Moved && !_stopped)
            {
                input.Mouse = f.Start.ToPoint();
                input.Click = input.MouseMoved = input.Touch = true;
                if (Back.Contains(input.Mouse))
                {
                    input.Click = input.MouseMoved = false;
                    input.Back = true;
                }
            }
            else if (!f.Down && _speed != 0)
            {
                moved = _speed * (float)seconds;
                _speed *= MathF.Exp(-4 * (float)seconds);
                if (Math.Abs(_speed) < 60)
                    _speed = 0;
            }
            if (moved == 0)
                return;
            input.Drag = moved;
            if (top.DragStep > 0)
            {
                _dragged += moved;
                int steps = (int)(_dragged / top.DragStep);
                _dragged -= steps * top.DragStep;
                input.Wheel += steps;
            }
        }
    }
}
