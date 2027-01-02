using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Where each piece of the HUD shows, and how big (the options' HUD size): the game's place; the HUD spread over a wide picture
/// (HudPlaces.Spread.cs); or the player's own (Move the HUD). The player's are kept from the nearest side of the picture, so
/// that they hold in another shape and at another size ("Life:R16,T15;Rupees:C-20,T15"). What the mods add
/// (HudPlaces.Mods.cs) as the game's. All in the game's pixels: the wide sides are below 0 and past 256.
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

        /// <summary>The same place of something that many times as big, its distances too.</summary>
        public Place Times(float by) => by == 1 ? this : this with { X = (int)MathF.Round(X * by), Y = (int)MathF.Round(Y * by) };
    }

    /// <summary>
    /// Where the player has a piece; one found by itself (<see cref="Found"/>): the box it was taken from too, and at which size of the
    /// HUD, in percent (an HD drawing is made at that size).
    /// </summary>
    private readonly record struct Kept(Place To, Place From = default, Point Size = default, int At = 100);

    private static Point Times(Point size, float by) => by == 1 ? size : new Point((int)MathF.Ceiling(size.X * by - 0.01f), (int)MathF.Ceiling(size.Y * by - 0.01f));

    private static readonly List<Piece> s_pieces = new[]
    {
        (HudPiece.Magic, EngineTexts.HudMagic), (HudPiece.ItemBox, EngineTexts.HudItemBox), (HudPiece.Rupees, EngineTexts.HudRupees),
        (HudPiece.Bombs, EngineTexts.HudBombs), (HudPiece.Arrows, EngineTexts.HudArrows), (HudPiece.Keys, EngineTexts.HudKeys),
        (HudPiece.Life, EngineTexts.HudLife), (HudPiece.Floor, EngineTexts.HudFloor), (HudPiece.PlaceName, EngineTexts.HudPlaceName),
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
    internal static void Shown(Rectangle window, int width, int height, float turned = 0) => (View, Turned) = ((window, width, height), turned);

    /// <summary>That picture hangs crooked in the window, turned around its middle by so much (radians, as the hands of a clock go).</summary>
    internal static float Turned { get; private set; }

    /// <summary>Where a point of the window shows once the picture there is turned; <paramref name="back"/>: where it was before.</summary>
    internal static Vector2 AsTurned(Vector2 at, bool back = false)
    {
        if (Turned == 0)
            return at;
        var middle = new Vector2(View.Window.X + View.Window.Width / 2f, View.Window.Y + View.Window.Height / 2f);
        var (sin, cos) = MathF.SinCos(back ? -Turned : Turned);
        var d = at - middle;
        return middle + new Vector2(d.X * cos - d.Y * sin, d.X * sin + d.Y * cos);
    }

    private static int Side => ZeldaRtl.Env.ppu.ownLeftRight;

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
    internal static Vector2 InGame(Point p) => Straight(AsTurned(p.ToVector2(), back: true));

    /// <summary>The same, for what is drawn over the picture and not turned with it.</summary>
    internal static Vector2 Straight(Vector2 p)
    {
        var (v, w, h) = View;
        return new Vector2((p.X - v.X) * w / (float)Math.Max(1, v.Width) - (w - 256) / 2f, (p.Y - v.Y) * h / (float)Math.Max(1, v.Height));
    }

    /// <summary>A box of the window in the game's pixels, those it touches.</summary>
    internal static Rectangle InGame(Rectangle box)
    {
        if (box.IsEmpty)
            return Rectangle.Empty;
        Vector2 from = Straight(box.Location.ToVector2()), to = Straight(new Vector2(box.Right, box.Bottom));
        int x = (int)MathF.Floor(from.X + 0.01f), y = (int)MathF.Floor(from.Y + 0.01f);
        return new Rectangle(x, y, (int)MathF.Ceiling(to.X - 0.01f) - x, (int)MathF.Ceiling(to.Y - 0.01f) - y);
    }

    // ---------------------------------------------------------------- the places

    private static bool s_changed;

    /// <summary>The pieces moved while the game waits: its picture is to be drawn again.</summary>
    public static void Redraw() => s_changed = true;

    /// <summary>The host: whether the game's picture is to be drawn again (told once).</summary>
    internal static bool TakeRedraw() => s_changed && !(s_changed = false);

    /// <summary>A piece may be elsewhere than the game has it, at another size, or with larger numbers.</summary>
    public static bool Any => OneScreen || Set.HudSize != 100 || Set.LargeNumbers || IsStyled || Set.HudAtEdges && Side > 0 || Own.Count != 0
        || Hud.StatusIsHigh && (s_found.Exists(f => f is { InHd: false, Now: true }) || s_pieces.Exists(p => p.OfGame == null && OnHighMagic(p.Area())));   // (a mod's line goes under its magic)

    /// <summary>The counters' numbers are asked for larger.</summary>
    internal static bool LargeNumbers => Set.LargeNumbers;

    /// <summary>The color inside Link's hearts (BGR555), -1 for the game's own.</summary>
    internal static int HeartColor
    {
        get
        {
            string now = Set.HeartColor;
            if (now != s_heartsOf)
                (s_heartsOf, s_hearts) = (now, !string.IsNullOrWhiteSpace(now) && LinkColors.TryColor(now, out int c) ? c : -1);
            return s_hearts;
        }
    }

    private static string s_heartsOf;
    private static int s_hearts = -1;

    private const int kLeast = 5;   // from the picture's side to a HUD as big as it can be

    /// <summary>
    /// How big the HUD shows, 1 as the game has it: as the player asked, but not so big that what is at its usual place, side by
    /// side, goes past the picture's sides (what the player put elsewhere leaves its room to the rest).
    /// </summary>
    internal static float Size
    {
        get
        {
            float asked = Math.Clamp(Set.HudSize, 50, 175) / 100f;
            if (asked <= 1)
                return asked;
            if (IsStyled)
                return StyledSize(asked);
            int side = Math.Min(Side, (View.Width - 256) / 2);   // (an options' preview is wide: the HUD in it as in the game's own picture)
            int reach = 1;   // from the middle of the picture to the farthest end
            foreach (var p in s_pieces)
                if (p.OfGame != null && !Own.ContainsKey(p.Id) && p.Area() is { IsEmpty: false } box)
                    reach = Math.Max(reach, Math.Max(128 - box.X - (p.OfGame == HudPiece.Magic && !Hud.StatusIsHigh ? 5 : 0), box.Right - 1 - 128));   // (what is seen in its tiles)
            return Math.Clamp((128 + side - kLeast) / (float)reach, 1, asked);
        }
    }

    /// <summary>
    /// How low a height of the game's HUD is at the HUD's size: what is made to show just under a part of it (62: under the
    /// magic's bar) starts there.
    /// </summary>
    internal static float Under(float y) => Size is var size && size > 1 ? kTop + (y - kTop) * size : y * size;

    // What would not hold in the picture stays as big as it is, and a darkness. An HD drawing is drawn at the HUD's size (HudDrawing).
    private static float SizeOf(Piece p, Rectangle usual)
    {
        if (p is Found { InHd: true } or Found { Covers: true })
            return 1;
        float size = Size;
        return size > 1 && (usual.Width * size > Picture.Width || usual.Height * size > Picture.Height) ? 1 : size;
    }

    /// <summary>Where a piece of the game's HUD shows.</summary>
    public static HudSpot SpotOf(HudPiece piece) => SpotOf(s_pieces[(int)piece]);

    /// <summary>Where a piece shows, from where it is made.</summary>
    internal static HudSpot SpotOf(Piece p)
    {
        if (OneScreen && p.OfGame is { } piece)
            return SpotOf(0, piece);
        var usual = p.Area();
        float size = SizeOf(p, usual);
        if (!Own.TryGetValue(p.Id, out var own))
            return usual.IsEmpty ? new(size, 0, 0) : Spread(p, usual, size);
        var pic = Picture;
        if (p is Found found)
        {
            // as far as the player carried it, whatever it shows now; what it shows stays in the picture
            float since = found.InHd ? found.At * 100 / own.At : 1;
            Point kept = Times(own.Size, found.InHd ? since : size);
            Point was = own.From.Times(since).In(pic, Times(own.Size, since)), to = Inside(own.To.In(pic, kept), kept);
            float x = to.X - was.X * size, y = to.Y - was.Y * size;
            return usual.IsEmpty ? new(size, x, y) : new(size, Within(usual.X, usual.Right, size, x, pic.X, pic.Right), Within(usual.Y, usual.Bottom, size, y, pic.Y, pic.Bottom));
        }
        if (usual.IsEmpty)
            return new(size, 0, 0);
        var shown = Times(usual.Size, size);
        var at = Inside(own.To.In(pic, shown), shown);
        return new(size, at.X - usual.X * size, at.Y - usual.Y * size);
    }

    /// <summary>A box of the HUD, where something at that spot shows it.</summary>
    private static Rectangle On(HudSpot spot, Rectangle box) => spot.Of(box.X, box.Y, box.Width, box.Height) is var (x, y, w, h) ? new Rectangle(x, y, w, h) : box;

    /// <summary>
    /// How far a piece of the game's HUD shows from where the game puts it, its top left corner; (0, 0): it is there, as the game
    /// has it. While the HUD shows on the lower screen, as far as takes the piece out of the picture. (Open Dungeons asks it by its
    /// name, to know which pieces its darkness has not to leave out at their usual place.)
    /// </summary>
    public static (int X, int Y) Shift(HudPiece piece)
    {
        Rectangle usual = BoxOf(piece), now = On(SpotOf(piece), usual);
        if (!HudView.Editing && GameHost.Services.HudAway)
            return (0, -usual.Bottom);
        return (now.X - usual.X, now.Location == usual.Location && now.Size != usual.Size ? 1 : now.Y - usual.Y);
    }

    private static Point Inside(Point at, Point size)
    {
        var pic = Picture;
        return new Point(Math.Clamp(at.X, pic.X, Math.Max(pic.X, pic.Right - size.X)), Math.Clamp(at.Y, pic.Y, Math.Max(pic.Y, pic.Bottom - size.Y)));
    }

    // Moved by that much, it goes no further out of the picture than where it is made (a card that slides in from the side).
    private static float Within(int from, int to, float size, float by, int low, int high)
    {
        by = Math.Min(by, Math.Max(high, to) - to * size);
        return Math.Max(by, Math.Min(low, from) - from * size);
    }

    /// <summary>
    /// Where a picture drawn on the HUD shows: with the piece of its mod it was found in (<paramref name="of"/>); else with the piece it
    /// is on; else with its part of the HUD.
    /// </summary>
    public static HudSpot PictureSpot(int x, int y, int width, int height, string of)
    {
        bool rests = Rests && GameHost.Services.HudAway;   // (then what the mods put on it too)
        if (of != null && s_found.Find(f => f.Id == of) is { } found)
            return rests ? HudSpot.None : SpotOf(found);
        var middle = new Point(x + width / 2, y + height / 2);
        if (PieceAt(middle, ofMod: false) is { } on)
            return rests || on.OfGame != null && !HudView.Editing && GameHost.Services.HudAway ? HudSpot.None : SpotOf(on);   // (that piece is on the panel)
        // under the counters or the hearts; a picture lower down, or a wide one, is not of the HUD's (nor the item menu's, over it)
        return middle.Y is >= 0 and < kUnderHud && width <= kWidest ? rests ? HudSpot.None : IsStyled ? Styled(new Rectangle(x, y, width, height), Size) : Spread(PartAt(middle.X, middle.Y)) : HudSpot.Usual;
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
            else if (s_pieces[i].OfGame == HudPiece.Life && !ofMod && !Hud.StatusIsHigh)
                area.Height += 40;   // (more rows of hearts under the game's, the engine's own)
            else if (s_pieces[i].OfGame == HudPiece.Magic && Hud.StatusIsHigh)
                area.Height -= 8;   // (a mod's line made for under the game's counters begins on its lower edge: UnderHigh)
            if (area.Contains(middle))
                return s_pieces[i];
        }
        return null;
    }

    /// <summary>Where a piece shows now: its area, moved as the player did, at the HUD's size (empty: it is not there).</summary>
    public static Rectangle PlaceOf(Piece piece) => piece.Area() is { IsEmpty: false } usual ? On(SpotOf(piece), usual) : Rectangle.Empty;

    /// <summary>The same for a piece of the game's.</summary>
    public static Rectangle PlaceOf(HudPiece piece) => PlaceOf(s_pieces[(int)piece]);

    // ---------------------------------------------------------------- moved by the player

    /// <summary>Every piece there is now, with the box where it shows.</summary>
    public static List<(Piece Piece, Rectangle Box)> Pieces()
    {
        var list = new List<(Piece, Rectangle)>();
        foreach (var p in s_pieces.Concat(s_found.Where(IsListed)))
            if (PlaceOf(p) is { IsEmpty: false } shown)
                list.Add((p, shown));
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
        var shown = Times(usual.Size, SizeOf(piece, usual));
        var to = Place.Of(new Rectangle(Inside(new Point(x, y), shown), shown), Picture);
        if (piece is Found found)
        {
            found.JustMoved |= found.InHd && !Own.ContainsKey(piece.Id);
            Own[piece.Id] = Taken(found, usual, to);
        }
        else
            Own[piece.Id] = new Kept(to);
        Write();
    }

    // A piece found by itself, put there: with the box it is made in. (What is on the HUD's layer has its place there whatever the
    // picture's width is, as big as the game's.)
    private static Kept Taken(Found piece, Rectangle usual, Place to) => piece.InHd
        ? new Kept(to, Place.Of(usual, Picture), usual.Size, Percent(piece.At))
        : new Kept(to, new Place('C', usual.X - (128 - usual.Width / 2), 'T', usual.Y), usual.Size);

    private static int Percent(float size) => (int)MathF.Round(size * 100);

    /// <summary>
    /// A moved piece as it is made now: just moved, or the HUD at another size since, it is made elsewhere and stays where it was put.
    /// </summary>
    internal static void TakenFrom(Found piece)
    {
        if (!Own.TryGetValue(piece.Id, out var own) || !piece.JustMoved && own.At == Percent(piece.At))
            return;
        piece.JustMoved = false;
        Own[piece.Id] = Taken(piece, piece.Box, own.To);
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
        + (o.Value.Size == Point.Zero ? "" : string.Create(CultureInfo.InvariantCulture, $",{Text(o.Value.From)},{o.Value.Size.X},{o.Value.Size.Y}"))
        + (o.Value.At == 100 ? "" : string.Create(CultureInfo.InvariantCulture, $",{o.Value.At}"))));

    private static string Text(Place p) => string.Create(CultureInfo.InvariantCulture, $"{p.SideX}{p.X},{p.SideY}{p.Y}");

    private static void Read(string text)
    {
        s_own.Clear();
        foreach (string one in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] a = one.Split(':', ',');
            if (a.Length == 3 && Placed(a[1], a[2]) is { } to)
                s_own[a[0]] = new Kept(to);
            else if (a.Length is 7 or 8 && Placed(a[1], a[2]) is { } at && Placed(a[3], a[4]) is { } from && Above0(a[5]) is { } w && Above0(a[6]) is { } h
                     && (a.Length == 7 ? 100 : Above0(a[7])) is { } size)
                s_own[a[0]] = new Kept(at, from, new Point(w, h), size);
        }
    }

    private static int? Above0(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n > 0 ? n : null;

    private static Place? Placed(string x, string y) =>
        x.Length > 1 && y.Length > 1 && "LRC".Contains(x[0]) && "TB".Contains(y[0])
        && int.TryParse(x.AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int dx)
        && int.TryParse(y.AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int dy) ? new Place(x[0], dx, y[0], dy) : null;
}
