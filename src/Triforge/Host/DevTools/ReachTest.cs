using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Presentation.Ui;

namespace Triforge.Host.DevTools;

/// <summary>
/// TF_REACH="FROM,MOVES[,DRAW[,HELD]]" (with TF_SHOT): from that frame the arrows (and now and then L / R) walk about the screen open,
/// drawn at random from DRAW, pressing nothing else; up or down is sometimes held for HELD seconds (4), to the end of a list.
/// The run ends with the walk. What the cursor's ring went on is compared with what the mouse can click: the log then says, for that
/// screen, what is clicked and was never reached with the arrows, and what the ring went on that no click takes. Both are
/// drawn on a picture (reach_SCREEN.png: red, never reached; blue, not clicked).
/// </summary>
internal sealed class ReachTest
{
    private static readonly int[] kWays = { 16, 32, 64, 128 };   // up, down, left, right (the joypad's bits)

    /// <summary>Seconds between two moves: a hand's, not an arrow held.</summary>
    private const double Each = 0.16;

    private readonly uint _from;
    private readonly int _moves;
    private readonly Random _random;
    private readonly string _folder;
    private readonly HashSet<Rectangle> _rings = new(), _places = new();
    private readonly List<string> _walk = new();
    private Rectangle _last;
    private UiScreen _screen;
    private int _done, _way, _more;
    private readonly double _long;
    private double _next;
    private bool _over, _held;

    private ReachTest(uint from, int moves, int draw, double held, string folder)
    {
        (_from, _moves, _random, _long, _folder) = (from, moves, new Random(draw), held, folder);
        UiPainter.RingedAt = r =>
        {
            if (_screen == null)
                return;
            _rings.Add(r);
            if (r != _last)
                _walk.Add($"{(_done > 0 ? _held ? "held " : "" : "")}{_way switch { 16 => "up", 32 => "down", 64 => "left", 128 => "right", 1024 => "L", 2048 => "R", _ => "" }} {_done}: {r.X},{r.Y} {r.Width}x{r.Height}");
            _last = r;
        };
    }

    public static ReachTest Asked(string folder)
    {
        if (LaunchArgs.Get("TF_REACH") is not { Length: > 0 } asked)
            return null;
        var a = asked.Split(',');
        return new ReachTest(uint.Parse(a[0]), int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1, a.Length > 3 ? int.Parse(a[3]) : 4, folder);
    }

    /// <summary>The buttons held at this frame.</summary>
    public int Buttons(uint frame)
    {
        if (_over || frame < _from || UiScreens.Top is not { } top)
            return 0;
        _screen ??= top;
        double now = _screen.Age;
        if (_held && now < _next + _long)
            return _way;
        if (_held)   // (let go)
            (_held, _next, _more, _way) = (false, now, 0, 0);
        if (now >= _next + Each)
        {
            _next = now;
            _done++;
            if (_done % 50 == 25)
            {
                (_held, _way) = (true, _done % 100 == 25 ? 32 : 16);
                return _way;
            }
            if (_more-- <= 0)
            {
                _way = _random.Next(14) == 0 ? _random.Next(2) == 0 ? 1024 : 2048 : kWays[_random.Next(4)];
                _more = _way >= 1024 ? 0 : new[] { 0, 0, 1, 2, 5, 14 }[_random.Next(6)];
            }
        }
        return now < _next + Each / 3 ? _way : 0;
    }

    /// <summary>After each picture: what can be clicked in it; at the end, what came of it. True: it is over.</summary>
    public bool Drawn(GraphicsDevice gd)
    {
        if (_over || _screen == null)
            return _over;
        if (UiScreens.Top == _screen)
            foreach (var r in Clicked(_screen))
                _places.Add(Rectangle.Intersect(r, gd.Viewport.Bounds));
        if (UiScreens.Top == _screen && _done < _moves)
            return false;
        _over = true;
        // (a veil, a panel that only keeps the clicks, a row whose edge alone shows: not things to press)
        float most = gd.Viewport.Width * gd.Viewport.Height * 0.4f;
        var places = _places.Where(r => r.Width > 26 && r.Height > 26 && r.Width * r.Height < most).ToList();
        var never = places.Where(c => !_rings.Any(r => Same(r, c))).ToList();
        var dead = _rings.Where(r => !_places.Any(c => Same(r, c))).ToList();
        string Said(List<Rectangle> all) => all.Count == 0 ? "" : ": " + string.Join("; ", all.Take(40).Select(r => $"{r.X},{r.Y} {r.Width}x{r.Height}"));
        string name = _screen.GetType().Name;
        GameLog.Log($"TF_REACH {name}: {_done} moves, {places.Count} places to click, {_rings.Count} reached with the arrows");
        GameLog.Log($"TF_REACH {name}: {never.Count} never reached{Said(never)}");
        GameLog.Log($"TF_REACH {name}: {dead.Count} not clicked{Said(dead)}");
        System.IO.File.WriteAllLines($"{_folder}/reach_{name}.txt", _walk);
        Picture(gd, $"{_folder}/reach_{name}.png", never, dead);
        return true;
    }

    // The same thing: one covers half of the other at least (a row and its value, a picture and its ring).
    private static bool Same(Rectangle a, Rectangle b)
    {
        var both = Rectangle.Intersect(a, b);
        return both.Width * (long)both.Height * 2 >= Math.Min(a.Width * (long)a.Height, b.Width * (long)b.Height);
    }

    // The places a screen keeps to be clicked: its lists whose elements begin with a rectangle, those of what is asked over it alone when something is.
    private static IEnumerable<Rectangle> Clicked(object screen)
    {
        const BindingFlags all = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;
        IEnumerable<Rectangle> own = Array.Empty<Rectangle>();
        for (var type = screen.GetType(); type != null && type != typeof(UiScreen); type = type.BaseType)
            foreach (var field in type.GetFields(all))
            {
                var value = field.GetValue(screen);
                if (value == null)
                    continue;
                if (Places(value) is { } places)
                    own = own.Concat(places);
                else if (field.Name is "_picker" or "_question" or "_making" or "_asked" && value.GetType().IsClass && Clicked(value).ToList() is { Count: > 0 } over)
                    return over;
            }
        return own;
    }

    private static List<Rectangle> Places(object value)
    {
        var element = value.GetType() is { IsGenericType: true } t && value is IList ? t.GetGenericArguments()[0] : null;
        if (element == typeof(Rectangle))
            return ((IList)value).Cast<Rectangle>().ToList();
        if (element == null || !typeof(ITuple).IsAssignableFrom(element) || element.GetGenericArguments()[0] != typeof(Rectangle))
            return null;
        return ((IList)value).Cast<ITuple>().Select(e => (Rectangle)e[0]).ToList();
    }

    private static void Picture(GraphicsDevice gd, string path, List<Rectangle> never, List<Rectangle> dead)
    {
        int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
        var data = new Color[w * h];
        gd.GetBackBufferData(data);
        void Frame(Rectangle r, Color c)
        {
            for (int y = Math.Max(0, r.Top); y < Math.Min(h, r.Bottom); y++)
                for (int x = Math.Max(0, r.Left); x < Math.Min(w, r.Right); x++)
                    if (x < r.Left + 3 || x >= r.Right - 3 || y < r.Top + 3 || y >= r.Bottom - 3)
                        data[y * w + x] = c;
        }
        foreach (var r in never) Frame(r, Color.Red);
        foreach (var r in dead) Frame(r, Color.DodgerBlue);
        using var picture = new Texture2D(gd, w, h);
        picture.SetData(data);
        using var file = System.IO.File.Create(path);
        picture.SaveAsPng(file, w, h);
    }
}
