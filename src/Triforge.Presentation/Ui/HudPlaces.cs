using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Where each piece of the HUD shows: the game's place; the HUD spread over a wide picture (HudPlaces.Spread.cs); or the
/// player's own (the options' Move the HUD). The player's are kept from the nearest side of the picture, so that they hold in
/// another shape ("Life:R16,T15;Rupees:C-20,T15"). What the mods add (HudPlaces.Mods.cs) as the game's. All in the game's
/// pixels: the wide sides are below 0 and past 256.
/// </summary>
internal static partial class HudPlaces
{
    /// <summary>A piece the player can move: one of the game's, or a mod's.</summary>
    internal class Piece
    {
        public string Id;                 // in the settings: a word
        public Func<string> Name;         // as the player reads it
        public HudPiece? OfGame;
        public Func<Rectangle> Area;      // where it is made (empty: not there now)
    }

    /// <summary>A place counted from the nearest side of the picture (L, R; T, B) or from its middle (C).</summary>
    private readonly record struct Place(char SideX, int X, char SideY, int Y)
    {
        public static Place Of(Rectangle box, Rectangle picture)
        {
            int left = box.X - picture.X, right = picture.Right - box.Right, middle = box.X + box.Width / 2 - 128;
            var (sideX, x) = Math.Abs(middle) < picture.Width / 6 ? ('C', box.X - (128 - box.Width / 2)) : left <= right ? ('L', left) : ('R', right);
            int below = picture.Bottom - box.Bottom;
            var (sideY, y) = box.Y <= below ? ('T', box.Y) : ('B', below);
            return new(sideX, x, sideY, y);
        }

        public Point In(Rectangle picture, Point size) => new(
            SideX switch { 'L' => picture.X + X, 'R' => picture.Right - size.X - X, _ => 128 - size.X / 2 + X },
            SideY == 'B' ? picture.Bottom - size.Y - Y : Y);
    }

    /// <summary>Where the player has a piece; one found by itself (<see cref="Found"/>): the box it was taken from too.</summary>
    private readonly record struct Kept(Place To, Place From, Point Size);

    private static readonly List<Piece> s_pieces = new[]
    {
        (HudPiece.Magic, EngineTexts.HudMagic), (HudPiece.ItemBox, EngineTexts.HudItemBox), (HudPiece.Rupees, EngineTexts.HudRupees),
        (HudPiece.Bombs, EngineTexts.HudBombs), (HudPiece.Arrows, EngineTexts.HudArrows), (HudPiece.Keys, EngineTexts.HudKeys),
        (HudPiece.Life, EngineTexts.HudLife), (HudPiece.Floor, EngineTexts.HudFloor),
    }.Select(p => new Piece { Id = p.Item1.ToString(), Name = () => p.Item2.Text, OfGame = p.Item1, Area = () => BoxOf(p.Item1) }).ToList();

    private static Rectangle BoxOf(HudPiece piece) => HudView.Box(piece) is var (x, y, w, h) ? new Rectangle(x, y, w, h) : Rectangle.Empty;

    private static readonly Dictionary<string, Kept> s_own = new(StringComparer.Ordinal);
    private static string s_read = "";

    private static DisplaySettings Set => SettingsStore.General.Display;

    private static Dictionary<string, Kept> Own
    {
        get
        {
            string text = Set.HudLayout ?? "";
            if (!ReferenceEquals(text, s_read) && text != s_read)
                Read(text);
            s_read = text;
            return s_own;
        }
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>The game's picture in the window as last drawn, and its size in the game's pixels.</summary>
    internal static (Rectangle Window, int Width, int Height) View { get; private set; } = (new Rectangle(0, 0, 768, 672), 256, 224);

    /// <summary>The host, before each picture: where the game's picture is in the window.</summary>
    internal static void Shown(Rectangle window, int width, int height) => View = (window, width, height);

    private static int Side => ZeldaRtl.Env.ppu.extraLeftRight;

    private static Rectangle Picture => new(-Side, 0, 256 + 2 * Side, View.Height);

    /// <summary>A box of the HUD in the window.</summary>
    internal static Rectangle InWindow(Rectangle box)
    {
        var (v, w, h) = View;
        float kx = v.Width / (float)w, ky = v.Height / (float)h;
        int x0 = (int)MathF.Round(v.X + (box.X + (w - 256) / 2f) * kx), x1 = (int)MathF.Round(v.X + (box.Right + (w - 256) / 2f) * kx);
        int y0 = (int)MathF.Round(v.Y + box.Y * ky), y1 = (int)MathF.Round(v.Y + box.Bottom * ky);
        return new Rectangle(x0, y0, x1 - x0, y1 - y0);
    }

    /// <summary>A point of the window in the game's pixels.</summary>
    internal static Vector2 InGame(Point p)
    {
        var (v, w, h) = View;
        return new Vector2((p.X - v.X) * w / (float)Math.Max(1, v.Width) - (w - 256) / 2f, (p.Y - v.Y) * h / (float)Math.Max(1, v.Height));
    }

    /// <summary>A box of the window in the game's pixels, those it touches.</summary>
    internal static Rectangle InGame(Rectangle box)
    {
        if (box.IsEmpty)
            return Rectangle.Empty;
        Vector2 from = InGame(box.Location), to = InGame(new Point(box.Right, box.Bottom));
        int x = (int)MathF.Floor(from.X + 0.01f), y = (int)MathF.Floor(from.Y + 0.01f);
        return new Rectangle(x, y, (int)MathF.Ceiling(to.X - 0.01f) - x, (int)MathF.Ceiling(to.Y - 0.01f) - y);
    }

    // ---------------------------------------------------------------- the places

    private static bool s_changed;

    /// <summary>The pieces moved while the game waits: its picture is to be drawn again.</summary>
    public static void Redraw() => s_changed = true;

    /// <summary>The host: whether the game's picture is to be drawn again (told once).</summary>
    internal static bool TakeRedraw() => s_changed && !(s_changed = false);

    /// <summary>A piece may be elsewhere than the game has it.</summary>
    public static bool Any => Set.HudAtEdges && Side > 0 || Own.Count != 0;

    /// <summary>How far a piece of the game's HUD shows from where the game puts it.</summary>
    public static (int X, int Y) Shift(HudPiece piece) => Shift(s_pieces[(int)piece]);

    /// <summary>How far a piece shows from where it is made.</summary>
    internal static (int X, int Y) Shift(Piece p)
    {
        var usual = p.Area();
        if (Own.TryGetValue(p.Id, out var own))
        {
            var pic = Picture;
            if (p is Found)
            {
                // as far as the player carried it, whatever it shows now; what it shows stays in the picture
                Point was = own.From.In(pic, own.Size), to = Inside(own.To.In(pic, own.Size), own.Size);
                int dx = to.X - was.X, dy = to.Y - was.Y;
                return usual.IsEmpty ? (dx, dy) : (Within(usual.X, usual.Right, dx, pic.X, pic.Right), Within(usual.Y, usual.Bottom, dy, pic.Y, pic.Bottom));
            }
            if (usual.IsEmpty)
                return (0, 0);
            var at = Inside(own.To.In(pic, usual.Size), usual.Size);
            return (at.X - usual.X, at.Y - usual.Y);
        }
        return usual.IsEmpty ? (0, 0) : Spread(p, usual);
    }

    private static Point Inside(Point at, Point size)
    {
        var pic = Picture;
        return new Point(Math.Clamp(at.X, pic.X, Math.Max(pic.X, pic.Right - size.X)), Math.Clamp(at.Y, pic.Y, Math.Max(pic.Y, pic.Bottom - size.Y)));
    }

    // Moved by that much, it goes no further out of the picture than where it is made (a card that slides in from the side).
    private static int Within(int from, int to, int by, int low, int high)
    {
        by = Math.Min(by, Math.Max(high, to) - to);
        return Math.Max(by, Math.Min(low, from) - from);
    }

    /// <summary>
    /// How far a picture drawn on the HUD shows from there: with the piece of its mod it was found in (<paramref name="of"/>);
    /// else with the piece it is on; else with its part of the HUD spread.
    /// </summary>
    public static (int X, int Y) PictureShift(int x, int y, int width, int height, string of)
    {
        if (of != null && s_found.Find(f => f.Id == of) is { } found)
            return Shift(found);
        var middle = new Point(x + width / 2, y + height / 2);
        if (PieceAt(middle, ofMod: false) is { } on)
            return Shift(on);
        // under the counters or the hearts; a picture lower down, or a wide one, is not of the HUD's (nor the item menu's, over it)
        return middle.Y is >= 0 and < kUnderHud && width <= kWidest ? (Spread(PartAt(middle.X)), 0) : (0, 0);
    }

    // The game's piece at that point, or the one a mod declared there (before the game's it may lie on).
    private static Piece PieceAt(Point middle, bool ofMod)
    {
        for (int i = s_pieces.Count - 1; i >= 0; i--)
        {
            var area = s_pieces[i].Area();
            if (area.IsEmpty)
                continue;
            // (a mod's picture is on what shows: not on the floor's sign that comes and goes, nor on the keys where none is counted)
            if (ofMod && (s_pieces[i].OfGame == HudPiece.Floor || s_pieces[i].OfGame == HudPiece.Keys && Ram.link_num_keys == 0xff))
                continue;
            if (s_pieces[i].OfGame == HudPiece.Keys)
                area.Width += 8;   // (the free column beside the keys: another kind of key)
            else if (s_pieces[i].OfGame == HudPiece.Life && !ofMod)
                area.Height += 40;   // (more rows of hearts under the game's, the engine's own)
            if (area.Contains(middle))
                return s_pieces[i];
        }
        return null;
    }

    /// <summary>Where a piece shows now, its area moved as the player did.</summary>
    public static Point PlaceOf(Piece piece)
    {
        var usual = piece.Area();
        if (usual.IsEmpty)
            return usual.Location;
        var (dx, dy) = Shift(piece);
        return new Point(usual.X + dx, usual.Y + dy);
    }

    // ---------------------------------------------------------------- moved by the player

    /// <summary>Every piece there is now, with the box where it shows.</summary>
    public static List<(Piece Piece, Rectangle Box)> Pieces()
    {
        var list = new List<(Piece, Rectangle)>();
        foreach (var p in s_pieces.Concat(s_found.Where(IsListed)))
        {
            var area = p.Area();
            if (area.IsEmpty)
                continue;
            var (dx, dy) = Shift(p);
            area.Offset(dx, dy);
            list.Add((p, area));
        }
        return list;
    }

    /// <summary>The player has a piece at a place of his own.</summary>
    public static bool IsMoved(Piece piece) => Own.ContainsKey(piece.Id);

    /// <summary>Whether any piece is at a place of the player's own.</summary>
    public static bool AnyMoved => Own.Count != 0;

    /// <summary>A piece put with its top left corner there (kept inside the picture).</summary>
    public static void Put(Piece piece, int x, int y)
    {
        var usual = piece.Area();
        if (usual.IsEmpty)
            return;
        var pic = Picture;
        var to = Place.Of(new Rectangle(Inside(new Point(x, y), usual.Size), usual.Size), pic);
        if (piece is Found found)
        {
            found.JustMoved |= found.InHd && !Own.ContainsKey(piece.Id);
            Own[piece.Id] = new Kept(to, From(found, usual), usual.Size);
        }
        else
            Own[piece.Id] = new Kept(to, default, Point.Zero);
        Write();
    }

    // (what is on the HUD's layer has its place there whatever the picture's width is)
    private static Place From(Found piece, Rectangle usual) => piece.InHd ? Place.Of(usual, Picture) : new Place('C', usual.X - (128 - usual.Width / 2), 'T', usual.Y);

    /// <summary>A piece the player has just moved is made elsewhere since: it stays where it was put.</summary>
    internal static void TakenFrom(Found piece)
    {
        piece.JustMoved = false;
        if (!Own.TryGetValue(piece.Id, out var own))
            return;
        Own[piece.Id] = new Kept(own.To, From(piece, piece.Box), piece.Box.Size);
        Write();
    }

    /// <summary>A piece back to its usual place (null: every one).</summary>
    public static void PutBack(Piece piece)
    {
        if (piece == null) Own.Clear(); else Own.Remove(piece.Id);
        Write();
    }

    /// <summary>The places as they are kept, to put them back.</summary>
    public static string Layout
    {
        get => Set.HudLayout ?? "";
        set => Set.HudLayout = value;
    }

    private static void Write() => s_read = Set.HudLayout = string.Join(";", s_own.Select(o => o.Key + ":" + Text(o.Value.To)
        + (o.Value.Size == Point.Zero ? "" : string.Create(CultureInfo.InvariantCulture, $",{Text(o.Value.From)},{o.Value.Size.X},{o.Value.Size.Y}"))));

    private static string Text(Place p) => string.Create(CultureInfo.InvariantCulture, $"{p.SideX}{p.X},{p.SideY}{p.Y}");

    private static void Read(string text)
    {
        s_own.Clear();
        foreach (string one in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] a = one.Split(':', ',');
            if (a.Length == 3 && Placed(a[1], a[2]) is { } to)
                s_own[a[0]] = new Kept(to, default, Point.Zero);
            else if (a.Length == 7 && Placed(a[1], a[2]) is { } at && Placed(a[3], a[4]) is { } from
                && int.TryParse(a[5], NumberStyles.None, CultureInfo.InvariantCulture, out int w) && int.TryParse(a[6], NumberStyles.None, CultureInfo.InvariantCulture, out int h) && w > 0 && h > 0)
                s_own[a[0]] = new Kept(at, from, new Point(w, h));
        }
    }

    private static Place? Placed(string x, string y) =>
        x.Length > 1 && y.Length > 1 && "LRC".Contains(x[0]) && "TB".Contains(y[0])
        && int.TryParse(x.AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int dx)
        && int.TryParse(y.AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int dy) ? new Place(x[0], dx, y[0], dy) : null;
}
