using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Input;

/// <summary>
/// The SNES controller drawn over the game on a touch screen (Android): the cross on the left, A B X Y on the right,
/// L and R above them, Select, Start and the menu at the top corners (nothing over the middle of the picture). Its
/// buttons count as a controller's (<see cref="InputBindings.ControllerBits"/>). When it shows, how clear, how big and
/// where: the player's choices (<see cref="TouchSettings"/>). The engine's own screens are touched directly: it leaves
/// the screen under them, and the fingers are theirs (<see cref="Finger"/>). So does a mod's own screen that says it is
/// made for touch; another, made for keys and a pointer, keeps it, but beside the screen and not over it
/// (<see cref="Column"/>). On a computer it does nothing.
/// </summary>
internal static class TouchPad
{
    /// <summary>What the player can move, each as one.</summary>
    public enum Part { Cross, Buttons, L, R, Select, Start, Menu, Fast }

    private readonly record struct Button(string Text, int Bit, Vector2 Center, float Radius, Color Color, Part Part);

    /// <summary>The finger that is not on the pad: where it is and where it began, for the screens.</summary>
    public readonly record struct FingerState(bool Down, bool Pressed, bool Released, Vector2 At, Vector2 Start, bool Moved);

    private static readonly List<Button> s_buttons = new();
    private static Vector2 s_dpad, s_dpadHome;
    private static float s_dpadRadius;
    private static Rectangle s_menu;
    private static Vector2 s_fast;
    private static float s_fastRadius;
    private static (int W, int H, int Size, bool Fast, string Layout, int Column) s_for;
    private static readonly Dictionary<Part, Vector2> s_moved = new();   // the player's own places: from the usual one, in hundredths of the height
    private static Texture2D s_disc;
    private static bool s_menuDown;

    private static float s_unit = 1;   // what the pad is measured in, pixels: a hundredth of its height
    private static float s_top;        // held upright: where its part of the screen begins (0: it is over the picture)

    private static TouchSettings Set => SettingsStore.General.Touch;

    /// <summary>The player's own places, for the way the screen is held.</summary>
    private static string Layout
    {
        get => (Upright.Is(s_for.W, s_for.H) ? Set.LayoutUpright : Set.Layout) ?? "";
        set
        {
            if (Upright.Is(s_for.W, s_for.H)) Set.LayoutUpright = value; else Set.Layout = value;
        }
    }

    /// <summary>Every part back to its usual place.</summary>
    public static void PutBack() => Layout = "";

    /// <summary>This system plays by touch (--TF_TOUCH=density: a computer's test run does as if it did, fingers from --TF_FINGER).</summary>
    public static bool Exists { get; } = OperatingSystem.IsAndroid() || Triforge.LaunchArgs.Has("TF_TOUCH");

    /// <summary>The screen's pixels per point (a point: about a sixth of a millimetre), given by the system's side.</summary>
    public static float Density { get; set; } =
        float.TryParse(Triforge.LaunchArgs.Get("TF_TOUCH"), NumberStyles.Float, CultureInfo.InvariantCulture, out float d) ? d : 1;

    /// <summary>A test run's fingers, instead of the screen's (null: the screen's).</summary>
    public static Func<TouchCollection> Scripted { get; set; }

    /// <summary>The holes in the screen (a camera), window pixels: no button under one.</summary>
    public static Rectangle[] Holes
    {
        get => s_holes;
        set { s_holes = value; s_newHoles = true; }
    }

    private static Rectangle[] s_holes = Array.Empty<Rectangle>();
    private static volatile bool s_newHoles;   // (told on the system's thread, taken by the next update)

    /// <summary>The menus are used by touch: a touch system, and no controller connected.</summary>
    public static bool Touching { get; private set; }

    /// <summary>The pad is on the screen.</summary>
    public static bool Shown { get; private set; }

    /// <summary>
    /// The pad stands in two columns, one on each side of the screen drawn between them (a mod's own screen): how wide
    /// each is, pixels; 0 when it is over the picture, at the foot of a screen held upright, or not shown.
    /// </summary>
    public static int Column { get; private set; }

    /// <summary>
    /// The part of the window a mod's own screen has beside the pad: between its two columns, or above it on a screen held
    /// upright, where it stays as it is in the game. Empty: no such screen, or no pad beside it, and it has the whole window.
    /// </summary>
    public static Rectangle Room { get; private set; }

    /// <summary>The player has it over the game as he plays.</summary>
    public static bool ShownInGame => Set.Buttons switch { TouchButtons.Always => true, TouchButtons.Never => false, _ => Touching };

    /// <summary>The player is moving its buttons (Ui.TouchLayoutScreen), or the HUD beside them: it shows and does nothing.</summary>
    public static bool Editing { get; set; }

    /// <summary>The game's joypad bits held on it.</summary>
    public static int Bits { get; private set; }

    /// <summary>Its menu button is held, or the system's Back was pressed (<see cref="PressMenu"/>).</summary>
    public static bool MenuHeld { get; private set; }

    /// <summary>Its fast-forward button is on (a press turns it on, another off).</summary>
    public static bool FastForward { get; private set; }

    /// <summary>The finger beside the pad (or on a screen that covers it).</summary>
    public static FingerState Finger { get; private set; }

    /// <summary>A button of it was just pressed (the system's side: the vibration).</summary>
    public static event Action Pressed;

    /// <summary>Its buttons are somewhere else, or it came or went (the system's side: the edges a thumb slides on).</summary>
    public static event Action Placed;

    /// <summary>The system's Back button: the menu's, for one update.</summary>
    public static void PressMenu() => s_menuDown = true;

    /// <summary>A face button's color on the pad (the other buttons: null).</summary>
    public static Color? ColorOf(SnesButton b) => b switch
    {
        SnesButton.A => new Color(206, 60, 60), SnesButton.B => new Color(190, 146, 30),
        SnesButton.X => new Color(70, 110, 210), SnesButton.Y => new Color(60, 160, 90), _ => null,
    };

    private static int BitOf(SnesButton b) => 1 << InputBindings.Bit[(int)b];

    // ---------------------------------------------------------------- the places

    // The buttons' places for that window: sizes from its height, so that a thumb covers them alike on every screen.
    private static void Place(int w, int h)
    {
        var set = Set;
        bool first = s_for.H == 0;
        (s_for.W, s_for.H, bool turned) = (w, h, s_for.W != w || s_for.H != h);
        var now = (w, h, Math.Clamp(set.Size, 50, 150), set.FastForward, Layout, Column);
        if (s_for == now && !s_newHoles && !turned)
            return;
        s_newHoles = false;
        if (s_for.Layout != now.Item5 || first)
            ReadLayout(now.Item5);
        s_for = now;
        s_unit = h / 100f;
        s_top = 0;
        if (Column > 0)
        {
            PlaceColumns(w, h);
            Placed?.Invoke();
            return;
        }
        if (Upright.Is(w, h))
        {
            PlaceUpright(w, h);
            Placed?.Invoke();
            return;
        }
        float u = h / 100f, k = s_for.Size / 100f, r = 8.5f * u * k;
        s_buttons.Clear();
        s_dpadRadius = 21 * u * k;
        s_dpadHome = At(Part.Cross, 5 * u + s_dpadRadius, h - 9 * u - s_dpadRadius, s_dpadRadius);
        s_dpad = s_dpadHome;
        float d = 13.5f * u * k;
        var c = At(Part.Buttons, w - 4 * u - d - r, h - 8 * u - d - r, d + r);
        void Add(string text, SnesButton b, Vector2 at, float radius, Color color, Part part) => s_buttons.Add(new Button(text, BitOf(b), at, radius, color, part));
        Add("A", SnesButton.A, c + new Vector2(d, 0), r, ColorOf(SnesButton.A)!.Value, Part.Buttons);
        Add("B", SnesButton.B, c + new Vector2(0, d), r, ColorOf(SnesButton.B)!.Value, Part.Buttons);
        Add("X", SnesButton.X, c - new Vector2(0, d), r, ColorOf(SnesButton.X)!.Value, Part.Buttons);
        Add("Y", SnesButton.Y, c - new Vector2(d, 0), r, ColorOf(SnesButton.Y)!.Value, Part.Buttons);
        var grey = new Color(150, 150, 165);
        var dark = new Color(120, 120, 135);
        float small = 6 * u * k;
        Add("L", SnesButton.L, At(Part.L, 14 * u, 27 * u, r), r, grey, Part.L);
        Add("R", SnesButton.R, At(Part.R, w - 14 * u, 27 * u, r), r, grey, Part.R);
        Add("Select", SnesButton.Select, At(Part.Select, 11 * u, 8.5f * u, small), small, dark, Part.Select);
        Add("Start", SnesButton.Start, At(Part.Start, w - 27 * u, 8.5f * u, small), small, dark, Part.Start);
        float half = 5 * u * k;
        var m = At(Part.Menu, w - 9 * u, 8.5f * u, half);
        s_menu = new Rectangle((int)(m.X - half), (int)(m.Y - half), (int)(2 * half), (int)(2 * half));
        s_fastRadius = s_for.Fast ? small : 0;
        s_fast = At(Part.Fast, 26 * u, 8.5f * u, small);
        Placed?.Invoke();
    }

    // Held upright, the pad has the foot of the screen to itself: measured by its width there, or the thumbs would not reach.
    private const float kUprightWide = 112, kUprightTop = 20;   // the screen's width in units; the row of L, R and the small buttons
    private static float UprightUnit(int w) => w / kUprightWide;
    private static float UprightSize => Math.Clamp(Set.Size, 50, 115) / 100f;   // (more: the cross and the buttons would touch)

    /// <summary>How high the pad is on a screen that wide held upright.</summary>
    internal static int UprightHeight(int w) => (int)MathF.Ceiling(UprightUnit(w) * (kUprightTop + 4 + 44 * UprightSize + 8));

    private static void PlaceUpright(int w, int h)
    {
        float u = s_unit = UprightUnit(w), k = UprightSize, r = 8.5f * u * k, d = 13.5f * u * k, small = 6 * u * k;
        float top = s_top = h - UprightHeight(w), row = top + 10 * u, middle = h - 8 * u - d - r;
        var grey = new Color(150, 150, 165);
        var dark = new Color(120, 120, 135);
        s_buttons.Clear();
        s_dpadRadius = 21 * u * k;
        s_dpad = s_dpadHome = At(Part.Cross, 5 * u + s_dpadRadius, middle, s_dpadRadius);
        var c = At(Part.Buttons, w - 4 * u - d - r, middle, d + r);
        void Add(string text, SnesButton b, Vector2 at, float radius, Color color, Part part) => s_buttons.Add(new Button(text, BitOf(b), at, radius, color, part));
        Add("A", SnesButton.A, c + new Vector2(d, 0), r, ColorOf(SnesButton.A)!.Value, Part.Buttons);
        Add("B", SnesButton.B, c + new Vector2(0, d), r, ColorOf(SnesButton.B)!.Value, Part.Buttons);
        Add("X", SnesButton.X, c - new Vector2(0, d), r, ColorOf(SnesButton.X)!.Value, Part.Buttons);
        Add("Y", SnesButton.Y, c - new Vector2(d, 0), r, ColorOf(SnesButton.Y)!.Value, Part.Buttons);
        Add("L", SnesButton.L, At(Part.L, 12 * u, row, r), r, grey, Part.L);
        Add("R", SnesButton.R, At(Part.R, w - 12 * u, row, r), r, grey, Part.R);
        Add("Select", SnesButton.Select, At(Part.Select, 33 * u, row, small), small, dark, Part.Select);
        Add("Start", SnesButton.Start, At(Part.Start, w - 33 * u, row, small), small, dark, Part.Start);
        float half = 5 * u * k;
        var m = At(Part.Menu, s_for.Fast ? w / 2f + 8 * u : w / 2f, row, half);
        s_menu = new Rectangle((int)(m.X - half), (int)(m.Y - half), (int)(2 * half), (int)(2 * half));
        s_fastRadius = s_for.Fast ? small : 0;
        s_fast = At(Part.Fast, w / 2f - 8 * u, row, small);
    }

    // Beside a mod's screen: Select, L and the cross on the left; the menu (the way back), R and the four buttons on the right.
    private static void PlaceColumns(int w, int h)
    {
        float u = h / 100f, half = Column / 2f, r = Math.Min(half * 0.8f, 7 * u), small = r * 0.8f;
        var grey = new Color(150, 150, 165);
        s_buttons.Clear();
        s_dpadRadius = half * 0.94f;
        s_dpad = s_dpadHome = At(Part.Cross, half, 73 * u, s_dpadRadius, own: false);
        void Add(string text, SnesButton b, float x, float y, float radius, Part part) =>
            s_buttons.Add(new Button(text, BitOf(b), At(part, x, y * u, radius, own: false), radius, ColorOf(b) ?? grey, part));
        Add("Select", SnesButton.Select, half, 10, small, Part.Select);
        Add("L", SnesButton.L, half, 28, r, Part.L);
        Add("R", SnesButton.R, w - half, 28, r, Part.R);
        Add("X", SnesButton.X, w - half, 44.5f, r, Part.Buttons);
        Add("Y", SnesButton.Y, w - half, 60, r, Part.Buttons);
        Add("A", SnesButton.A, w - half, 75.5f, r, Part.Buttons);
        Add("B", SnesButton.B, w - half, 91, r, Part.Buttons);
        float m = 5 * u;
        var c = At(Part.Menu, w - half, 10 * u, m, own: false);
        s_menu = new Rectangle((int)(c.X - m), (int)(c.Y - m), (int)(2 * m), (int)(2 * m));
        s_fastRadius = 0;
    }

    // A part's middle: its usual place moved as the player did, whole on the screen, beside a hole in it.
    private static Vector2 At(Part part, float x, float y, float radius, bool own = true)
    {
        float w = s_for.W, h = s_for.H, u = s_unit;
        if (own && s_moved.TryGetValue(part, out var by))
            (x, y) = (x + by.X * u, y + by.Y * u);
        foreach (var hole in Holes)
        {
            float nx = Math.Clamp(x, hole.X, hole.Right), ny = Math.Clamp(y, hole.Y, hole.Bottom);
            if ((nx - x) * (nx - x) + (ny - y) * (ny - y) < radius * radius)
                x = hole.Center.X < w / 2 ? hole.Right + radius : hole.X - radius;
        }
        return new Vector2(Math.Clamp(x, radius, Math.Max(radius, w - radius)), Math.Clamp(y, radius, Math.Max(radius, h - radius)));
    }

    // "Cross 3,-10; Menu 0,5": each part moved, in hundredths of the screen's height
    private static void ReadLayout(string text)
    {
        s_moved.Clear();
        foreach (string one in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] a = one.Split(' ', ',');
            if (a.Length == 3 && Enum.TryParse(a[0], out Part part) && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                s_moved[part] = new Vector2(x, y);
        }
    }

    /// <summary>The parts on the screen, each with the box around it.</summary>
    public static IEnumerable<(Part Part, Rectangle Box)> Parts()
    {
        static Rectangle Around(Vector2 c, float r) => new((int)(c.X - r), (int)(c.Y - r), (int)(2 * r), (int)(2 * r));
        if (s_for.H == 0)
            yield break;
        yield return (Part.Cross, Around(s_dpad, s_dpadRadius));
        foreach (var g in s_buttons.GroupBy(b => b.Part))
            yield return (g.Key, g.Select(b => Around(b.Center, b.Radius)).Aggregate(Rectangle.Union));
        yield return (Part.Menu, s_menu);
        if (s_fastRadius > 0)
            yield return (Part.Fast, Around(s_fast, s_fastRadius));
    }

    /// <summary>
    /// The room left at the top right of the picture for signs of that size (window pixels): the picture itself, or the
    /// picture moved left past the buttons that stand there.
    /// </summary>
    public static Rectangle ClearCorner(Rectangle picture, int width, int height)
    {
        if (!Shown)
            return picture;
        int right = picture.Right;
        for (bool again = true; again;)
        {
            again = false;
            foreach (var (_, box) in Parts())
                if (box.Intersects(new Rectangle(right - width, picture.Y, width, height)))
                    (right, again) = (box.X, true);
        }
        return right - width > picture.Center.X ? new Rectangle(picture.X - (picture.Right - right), picture.Y, picture.Width, picture.Height) : picture;
    }

    /// <summary>Moves a part (the player's finger, window pixels) and keeps it so.</summary>
    public static void Move(Part part, Vector2 by)
    {
        // from where it is really shown: a part held at the screen's edge does not go on past it
        var before = Parts().First(p => p.Part == part).Box.Center;
        float u = s_unit;
        var was = s_moved.GetValueOrDefault(part);
        s_moved[part] = was + by / u;
        Rewrite();
        var after = Parts().First(p => p.Part == part).Box.Center;
        s_moved[part] = was + new Vector2(after.X - before.X, after.Y - before.Y) / u;
        Rewrite();
    }

    private static void Rewrite()
    {
        Layout = string.Join("; ", s_moved.Where(m => m.Value.Length() > 0.05f)
            .Select(m => string.Create(CultureInfo.InvariantCulture, $"{m.Key} {m.Value.X:0.##},{m.Value.Y:0.##}")));
        (int w, int h) = (s_for.W, s_for.H);
        s_for.Size = 0;
        s_for.Layout = Layout;   // (what was just written: not read again, its hundredths would add up)
        Place(w, h);
    }

    // ---------------------------------------------------------------- the fingers

    private enum Role { Pad, Cross, Free }

    private static readonly Dictionary<int, Role> s_fingers = new();
    private static int s_free = -1;
    private static bool s_wasShown;

    // A finger down and up between two updates is gone before the fingers are read: the system tells of each one ended
    // (Ended), and those never seen here count as a touch of one update.
    private static readonly ConcurrentQueue<(Vector2 At, long Down)> s_ended = new();
    private static readonly List<(Vector2 At, long When)> s_seen = new();
    private static bool s_letGo;   // (the free finger was one of them: let go at the next update)

    /// <summary>A finger just lifted: where it came down (0 to 1 across the window and down it), when it did (Environment.TickCount64).</summary>
    public static void Ended(Vector2 at, long down)
    {
        if (Environment.TickCount64 - down < 1000)
            s_ended.Enqueue((at, down));
    }

    /// <summary>The fingers on the screen and on nothing of the pad: number, place (window pixels), in the order they came.
    /// A tap shorter than a frame of the game stays as long as one.</summary>
    public static IReadOnlyList<(int Id, Vector2 At)> Free => s_freeNow;
    private static (int Id, Vector2 At)[] s_freeNow = Array.Empty<(int, Vector2)>();
    private static readonly List<(int Id, Vector2 At, long From)> s_freeSeen = new();
    private static int s_tapId = -1;   // (a tap over before an update saw it has no number: its own, below 0)

    private static void SeeFree(int id, Vector2 at)
    {
        int i = s_freeSeen.FindIndex(f => f.Id == id);
        if (i >= 0) s_freeSeen[i] = s_freeSeen[i] with { At = at };
        else s_freeSeen.Add((id, at, Environment.TickCount64));
    }

    private static void EndFree(HashSet<int> down)
    {
        long now = Environment.TickCount64;
        s_freeSeen.RemoveAll(f => !down.Contains(f.Id) && now - f.From >= kBriefMs);
        if (s_freeSeen.Count != 0 || s_freeNow.Length != 0)
            s_freeNow = s_freeSeen.Select(f => (f.Id, f.At)).ToArray();
    }

    // What was pressed stays held until the game has read it: its frames follow its own clock, not each update has one.
    private const int kBriefMs = 34;
    private static int s_brief, s_briefUpdates;
    private static long s_briefFrom;

    /// <summary>Reads the fingers (once an update); the window's size in pixels. Needed: the pad shows whatever the player chose (the mods' loading asks something).</summary>
    public static void Update(int width, int height, bool needed = false)
    {
        if (!Exists)
            return;
        bool controller = AnyController();
        Touching = !controller;
        bool covered = Ui.UiScreens.Top is { TouchSized: true };
        Shown = width > 0 && height > 0 && (Editing || !covered && (needed && !controller || Set.Buttons switch
        {
            TouchButtons.Always => true, TouchButtons.Never => false, _ => !controller,
        }));
        bool beside = Shown && Ui.UiScreens.Top is { TouchColumns: true }, upright = Upright.Is(width, height);
        // (a phone's picture leaves room beside a 16:9 screen: all of it, for the thumbs; upright, the pad has its own at the foot)
        Column = beside && !upright ? (int)Math.Clamp((width - height * 16f / 9) / 2, 56 * Density, 84 * Density) : 0;
        Room = !beside ? Rectangle.Empty : upright ? Upright.AbovePad(width, height) : new Rectangle(Column, 0, width - 2 * Column, height);
        int bits = 0;
        bool menu = s_menuDown;
        s_menuDown = false;
        if (width > 0 && height > 0)
            Place(width, height);
        if (!Set.FastForward)
            FastForward = false;
        if (Shown != s_wasShown)
        {
            s_wasShown = Shown;
            Placed?.Invoke();
        }

        bool pad = Shown && !Editing;
        var finger = Finger with { Pressed = false, Released = false };
        bool sawFree = false, sawCross = false;
        if (s_letGo)
            finger = finger with { Down = false, Released = true };
        s_letGo = false;
        var ended = new List<(Vector2 At, long Down)>();
        while (s_ended.TryDequeue(out var e))
            ended.Add((e.At * new Vector2(width, height), e.Down));

        void Tapped(Vector2 p)   // (a button's own doing when a finger comes down on it)
        {
            if (s_fastRadius > 0 && Vector2.Distance(p, s_fast) < s_fastRadius * 1.35f)
            {
                FastForward = !FastForward;
                Pressed?.Invoke();
            }
        }
        void Hold(Vector2 p)
        {
            menu |= Grown(s_menu, 1.2f).Contains(p);
            // the nearest button: a finger between two presses only one
            int best = 0;
            float bestFar = float.MaxValue;
            foreach (var b in s_buttons)
            {
                float f = Vector2.Distance(p, b.Center) / b.Radius;
                if (f < 1.35f && f < bestFar)
                    (best, bestFar) = (b.Bit, f);
            }
            bits |= best;
        }

        var freeDown = new HashSet<int>();
        var touches = Scripted?.Invoke() ?? TouchPanel.GetState();
        foreach (var t in touches)
        {
            var p = t.Position;
            bool up = t.State is not (TouchLocationState.Pressed or TouchLocationState.Moved);
            if (!s_fingers.TryGetValue(t.Id, out var role))
            {
                if (up)
                    continue;
                s_seen.Add((p, Environment.TickCount64));
                if (s_seen.Count > 32)
                    s_seen.RemoveAt(0);
                role = !pad ? Role.Free : OnCross(p) ? Role.Cross : OnPad(p) ? Role.Pad : Role.Free;
                if (role == Role.Cross && s_fingers.ContainsValue(Role.Cross))
                    role = Role.Pad;
                if (role == Role.Cross && Set.FollowThumb && Column == 0)
                    s_dpad = Vector2.Clamp(p, new Vector2(s_dpadRadius * 0.6f), new Vector2(width, height) - new Vector2(s_dpadRadius * 0.6f));
                if (role == Role.Pad)
                    Tapped(p);
                if (role == Role.Free && s_free < 0)
                {
                    s_free = t.Id;
                    finger = new FingerState(true, true, false, p, p, false);
                }
                s_fingers[t.Id] = role;
            }
            if (role == Role.Free && !up)
            {
                SeeFree(t.Id, p);
                freeDown.Add(t.Id);
            }
            if (up)
                s_fingers.Remove(t.Id);
            if (t.Id == s_free)
            {
                sawFree = !up;
                finger = finger with { At = p, Down = !up, Released = up, Moved = finger.Moved || Vector2.Distance(p, finger.Start) > 10 * Density };
                continue;
            }
            if (up || !pad)
                continue;
            if (role == Role.Cross)
            {
                sawCross = true;
                bits |= Ways(p);
            }
            else if (role == Role.Pad)
                Hold(p);
        }
        foreach (var (p, down) in ended)
        {
            int seen = s_seen.FindIndex(s => s.When >= down && Vector2.Distance(s.At, p) < 60 * Density);
            if (seen >= 0)
                s_seen.RemoveAt(seen);
            else if (pad && OnCross(p))
                bits |= Ways(p);
            else if (pad && OnPad(p))
            {
                Tapped(p);
                Hold(p);
            }
            else
            {
                SeeFree(--s_tapId, p);
                if (s_free < 0)
                {
                    finger = new FingerState(true, true, false, p, p, false);
                    s_letGo = true;
                }
            }
        }
        EndFree(freeDown);
        if (touches.Count == 0)
            s_fingers.Clear();
        if (s_free >= 0 && !sawFree)
        {
            s_free = -1;
            if (finger.Down)   // (gone without a word: no tap)
                finger = finger with { Down = false };
        }
        if (!sawCross)
            s_dpad = s_dpadHome;
        Finger = finger;
        int fresh = bits & ~Bits;
        if (fresh != 0 || menu && !MenuHeld && pad)
            Pressed?.Invoke();
        if (!pad || ++s_briefUpdates >= 2 && Environment.TickCount64 - s_briefFrom >= kBriefMs)
            s_brief = 0;
        if (sawCross)
            s_brief &= bits | ~kCross;   // (a thumb sliding on the cross: only where it is now)
        if (fresh != 0)
            (s_brief, s_briefUpdates, s_briefFrom) = (s_brief | fresh, 0, Environment.TickCount64);
        Bits = bits | s_brief;
        MenuHeld = menu;
    }

    private static readonly int kCross = BitOf(SnesButton.Up) | BitOf(SnesButton.Down) | BitOf(SnesButton.Left) | BitOf(SnesButton.Right);

    // The cross: eight ways, from its centre. A finger that began on it goes on, however far it slides; under the thumb,
    // the cross comes along.
    private static int Ways(Vector2 p)
    {
        var v = p - s_dpad;
        float far = v.Length();
        if (Set.FollowThumb && Column == 0 && far > s_dpadRadius)
            s_dpad += v * (1 - s_dpadRadius / far);
        if (far <= s_dpadRadius * 0.2f)
            return 0;
        v /= far;
        int bits = 0;
        if (v.Y < -0.39f) bits |= BitOf(SnesButton.Up);
        if (v.Y > 0.39f) bits |= BitOf(SnesButton.Down);
        if (v.X < -0.39f) bits |= BitOf(SnesButton.Left);
        if (v.X > 0.39f) bits |= BitOf(SnesButton.Right);
        return bits;
    }

    private static bool OnCross(Vector2 p) =>
        Vector2.Distance(p, s_dpadHome) < s_dpadRadius * 1.3f
        || Set.FollowThumb && Column == 0 && p.X < s_for.W * 0.4f && p.Y > (s_top > 0 ? s_top : s_for.H * 0.35f) && !OnPad(p);

    private static bool OnPad(Vector2 p) =>
        Grown(s_menu, 1.2f).Contains(p) || s_fastRadius > 0 && Vector2.Distance(p, s_fast) < s_fastRadius * 1.35f
        || s_buttons.Any(b => Vector2.Distance(p, b.Center) < b.Radius * 1.35f);

    private static Rectangle Grown(Rectangle r, float by)
    {
        r.Inflate(r.Width * (by - 1) / 2, r.Height * (by - 1) / 2);
        return r;
    }

    /// <summary>What is held as a controller's state, for the loading screen.</summary>
    public static GamePadState AsController()
    {
        Buttons b = 0;
        void On(SnesButton s, Buttons x) { if ((Bits & BitOf(s)) != 0) b |= x; }
        On(SnesButton.A, Buttons.B);
        On(SnesButton.B, Buttons.A);
        On(SnesButton.X, Buttons.Y);
        On(SnesButton.Y, Buttons.X);
        On(SnesButton.Start, Buttons.Start);
        On(SnesButton.Select, Buttons.Back);
        On(SnesButton.Up, Buttons.DPadUp);
        On(SnesButton.Down, Buttons.DPadDown);
        On(SnesButton.Left, Buttons.DPadLeft);
        On(SnesButton.Right, Buttons.DPadRight);
        return new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, b);
    }

    private static bool AnyController()
    {
        if (Triforge.LaunchArgs.Has("TF_TOUCH"))   // (a test run: the controller it says)
            return InputDevice.ForcedController;
        for (int i = 0; i < 4; i++)
            if (GamePad.GetState(i).IsConnected)
                return true;
        return false;
    }

    // ---------------------------------------------------------------- the picture

    // How clear a part is drawn: the player's choice, some parts a little less or more than it.
    private static int Alpha(float times, bool held = false)
    {
        float o = Column > 0 ? 0.75f : Math.Clamp(Set.Opacity, 10, 100) / 100f;   // (beside a screen it hides nothing)
        return (int)(255 * Math.Clamp(held ? Math.Max(o * 1.9f, 0.45f) : o * times, 0, 1));
    }

    /// <summary>How clear the buttons' letters are, 0 to 1.</summary>
    public static float LetterAlpha => Column > 0 ? 1 : Math.Clamp(Set.Opacity / 100f + 0.4f, 0, 1);

    /// <summary>Draws it over everything, see-through.</summary>
    public static void Draw(SpriteBatch sb, Texture2D pixel)
    {
        if (!Shown || s_for.H == 0)
            return;
        s_disc ??= Disc(sb.GraphicsDevice, 128);
        sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp);
        float k = Column > 0 ? 1 : s_top > 0 ? UprightSize : s_for.Size / 100f, u = s_unit * k;
        Round(sb, s_dpad, s_dpadRadius, new Color(20, 20, 30, Alpha(0.66f)));
        int arm = (int)(s_dpadRadius * 0.62f), reach = (int)(s_dpadRadius * 0.92f);
        int up = BitOf(SnesButton.Up), down = BitOf(SnesButton.Down), left = BitOf(SnesButton.Left), right = BitOf(SnesButton.Right);
        var plain = new Color(235, 235, 245, Alpha(0.78f));
        Color Way(int bit) => (Bits & bit) != 0 ? new Color(255, 226, 140, Alpha(1, held: true)) : plain;
        int x = (int)s_dpad.X, y = (int)s_dpad.Y, half = arm / 2;
        sb.Draw(pixel, new Rectangle(x - half, y - reach, arm, reach - half), Way(up));
        sb.Draw(pixel, new Rectangle(x - half, y + half, arm, reach - half), Way(down));
        sb.Draw(pixel, new Rectangle(x - reach, y - half, reach - half, arm), Way(left));
        sb.Draw(pixel, new Rectangle(x + half, y - half, reach - half, arm), Way(right));
        sb.Draw(pixel, new Rectangle(x - half, y - half, 2 * half, 2 * half), plain);
        foreach (var b in s_buttons)
        {
            bool held = (Bits & b.Bit) != 0;
            var col = held ? Color.Lerp(b.Color, Color.White, 0.25f) : b.Color;
            Round(sb, b.Center, b.Radius, new Color(col.R, col.G, col.B, Alpha(1, held)));
        }
        var ink = new Color(235, 235, 245, Alpha(1.4f));
        for (int i = 0; i < 3; i++)
            sb.Draw(pixel, new Rectangle(s_menu.X + (int)(2 * u), s_menu.Y + (int)((2 + i * 2.6f) * u), (int)(6 * u), (int)Math.Max(2, u)), ink);
        if (s_fastRadius > 0)
        {
            Round(sb, s_fast, s_fastRadius, FastForward ? new Color(255, 196, 70, Alpha(1, held: true)) : new Color(120, 120, 135, Alpha(1)));
            // two triangles pointing right, line by line
            float th = s_fastRadius * 0.5f;
            var white = new Color(255, 255, 255, (int)(255 * LetterAlpha));
            for (int one = 0; one < 2; one++)
                for (int row = (int)-th; row <= th; row++)
                    sb.Draw(pixel, new Rectangle((int)(s_fast.X - th + one * th), (int)s_fast.Y + row, (int)Math.Max(1, th * (1 - Math.Abs(row) / th)), 1), white);
        }
        sb.End();
    }

    /// <summary>The buttons' names and places, for whoever writes the letters (the UI's font): text, centre, height.</summary>
    public static IEnumerable<(string Text, Vector2 Center, float Height)> Labels()
    {
        if (!Shown)
            yield break;
        foreach (var b in s_buttons)
            yield return (b.Text, b.Center, b.Text.Length > 1 ? b.Radius * 0.55f : b.Radius);
    }

    private static void Round(SpriteBatch sb, Vector2 center, float radius, Color color) =>
        sb.Draw(s_disc, new Rectangle((int)(center.X - radius), (int)(center.Y - radius), (int)(radius * 2), (int)(radius * 2)), color);

    // A white disc with a soft edge.
    private static Texture2D Disc(GraphicsDevice gd, int size)
    {
        var px = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float far = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                px[y * size + x] = new Color(255, 255, 255, (int)(255 * Math.Clamp(r - far, 0, 1)));
            }
        var t = new Texture2D(gd, size, size);
        t.SetData(px);
        return t;
    }
}
