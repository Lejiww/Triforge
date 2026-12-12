using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>
/// A room's shape: the room (512 x 512, 64 x 64 tiles) is four quarters of the screen's size, and its layout (the
/// layout byte's bits 2-4) says which of them scroll together - the game draws each layout's frame of walls itself
/// (kDungeonRoomDefault) and keeps the camera in a part (kLayoutQuadrantFlags). And the templates: a ready part of a
/// room (walls, corners, ceilings, a pit, columns) made of the same pieces the game's frames use, so in every style.
/// </summary>
public static class RoomTemplates
{
    /// <summary>Each layout's parts, in quarters (x, y, width, height): what kLayoutQuadrantFlags lets the camera cross.</summary>
    public static readonly (int X, int Y, int W, int H)[][] Parts =
    {
        new[] { (0, 0, 1, 1), (1, 0, 1, 1), (0, 1, 1, 1), (1, 1, 1, 1) },
        new[] { (0, 0, 1, 2), (1, 0, 1, 2) },
        new[] { (0, 0, 1, 1), (0, 1, 1, 1), (1, 0, 1, 2) },
        new[] { (0, 0, 1, 2), (1, 0, 1, 1), (1, 1, 1, 1) },
        new[] { (0, 0, 2, 1), (0, 1, 2, 1) },
        new[] { (0, 0, 1, 1), (1, 0, 1, 1), (0, 1, 2, 1) },
        new[] { (0, 0, 2, 1), (0, 1, 1, 1), (1, 1, 1, 1) },
        new[] { (0, 0, 2, 2) },
    };

    /// <summary>The layouts in words (the order of the game's numbers).</summary>
    public static readonly string[] LayoutNames =
    {
        "Four small rooms",
        "Two halves, side by side",
        "Left quarters, right half",
        "Left half, right quarters",
        "Two halves, one over the other",
        "Top quarters, bottom half",
        "Top half, bottom quarters",
        "One big room",
    };

    /// <summary>The order the shape pictures are shown in (the simplest first).</summary>
    public static readonly int[] LayoutOrder = { 7, 1, 4, 0, 2, 3, 5, 6 };

    public static int LayoutOf(byte layoutByte) => layoutByte >> 2 & 7;

    /// <summary>A part in tiles (x, y, width, height).</summary>
    public static (int X, int Y, int W, int H) Tiles((int X, int Y, int W, int H) q) => (q.X * 32, q.Y * 32, q.W * 32, q.H * 32);

    /// <summary>The part of a layout a tile is in.</summary>
    public static int PartAt(int layout, int tx, int ty)
    {
        var parts = Parts[layout & 7];
        for (int i = 0; i < parts.Length; i++)
        {
            var (x, y, w, h) = Tiles(parts[i]);
            if (tx >= x && tx < x + w && ty >= y && ty < y + h) return i;
        }
        return 0;
    }

    /// <summary>A part named by where it is ("the top left quarter", "the left half", "the whole room").</summary>
    public static string PartName((int X, int Y, int W, int H) q) => (q.W, q.H) switch
    {
        (2, 2) => "the whole room",
        (1, 2) => q.X == 0 ? "the left half" : "the right half",
        (2, 1) => q.Y == 0 ? "the top half" : "the bottom half",
        _ => $"the {(q.Y == 0 ? "top" : "bottom")} {(q.X == 0 ? "left" : "right")} quarter",
    };

    public enum Template { Empty, CorridorDown, CorridorAcross, Pit, Columns }

    /// <summary>The templates: their sign, name and what they make.</summary>
    public static readonly (Template T, string Sign, string Name, string Words)[] Templates =
    {
        (Template.Empty, "▢", "Empty room", "only its walls: the pieces in it taken away (chests and pots kept)"),
        (Template.CorridorDown, "▯", "Corridor (up-down)", "a corridor 4 floor tiles wide, from its top wall to its bottom wall"),
        (Template.CorridorAcross, "▭", "Corridor (across)", "a corridor 4 floor tiles high, from its left wall to its right wall"),
        (Template.Pit, "◼", "Pit in the middle", "an empty room with a pit at its centre"),
        (Template.Columns, "⁘", "Four columns", "an empty room with four columns"),
    };

    /// <summary>Whether a template keeps a piece already in the part (the things with a content: chests, pots).</summary>
    public static bool Kept(RoomObject o) => RoomObjectBytes.IsChest(o) || RoomObjectBytes.IsPot(o);

    /// <summary>Whether a piece (its place) is in a part (tiles).</summary>
    public static bool In(RoomObject o, (int X, int Y, int W, int H) t) => o.X >= t.X && o.X < t.X + t.W && o.Y >= t.Y && o.Y < t.Y + t.H;

    /// <summary>
    /// A template's pieces for a part (tiles), in the order they are drawn: ceilings first, then the walls and their
    /// corners. The part's own frame is the game's (its layout): the pieces only change what is inside it.
    /// </summary>
    public static List<RoomObject> Build(Template t, (int X, int Y, int W, int H) p)
    {
        var l = new List<RoomObject>();
        int x0 = p.X, y0 = p.Y, w = p.W, h = p.H;
        switch (t)
        {
            case Template.CorridorDown:
            {
                int a = x0 + w / 2 - 4;                         // the corridor's floor: a .. a+7
                Ceiling(l, x0, y0, w / 2 - 8, h);
                Ceiling(l, a + 12, y0, w / 2 - 8, h);
                Box(l, a - 4, y0 + 4, a + 8, y0 + h - 6);
                break;
            }
            case Template.CorridorAcross:
            {
                int b = y0 + h / 2 - 4;                         // the corridor's floor: b .. b+7
                Ceiling(l, x0, y0, w, h / 2 - 8);
                Ceiling(l, x0, b + 12, w, h / 2 - 8);
                Box(l, x0 + 2, b - 4, x0 + w - 6, b + 8);
                break;
            }
            case Template.Pit:
            {
                // the floor inside the frame: x0+6 .. x0+w-7, y0+8 .. y0+h-7
                int iw = w - 12, ih = h - 14;
                int s = Math.Clamp(Math.Min(iw, ih) / 2 & ~1, 6, 18);
                l.Add(RoomObjectBytes.Make(1, 0xa4, x0 + 6 + (iw - s) / 2, y0 + 8 + (ih - s) / 2, (s - 4) >> 2, (s - 4) & 3));
                break;
            }
            case Template.Columns:
            {
                int iw = w - 12, ih = h - 14;
                foreach (int cx in new[] { x0 + 6 + iw / 4 - 1, x0 + 6 + iw * 3 / 4 - 1 })
                    foreach (int cy in new[] { y0 + 8 + ih / 4 - 2, y0 + 8 + ih * 3 / 4 - 2 })
                        l.Add(RoomObjectBytes.Make(1, 0x39, cx, cy));
                break;
            }
        }
        return l;
    }

    // dark ceiling over a rectangle (its width and height multiples of 4): the big pieces, 16 x 16 at most each
    private static void Ceiling(List<RoomObject> l, int x, int y, int w, int h)
    {
        for (int cy = 0; cy < h; cy += 16)
            for (int cx = 0; cx < w; cx += 16)
            {
                int pw = Math.Min(16, w - cx), ph = Math.Min(16, h - cy);
                if (pw >= 4 && ph >= 4) l.Add(RoomObjectBytes.Make(1, 0xc0, x + cx, y + cy, pw / 4 - 1, ph / 4 - 1));
            }
    }

    // a walled rectangle: its corners' places (left, top, right, bottom), the walls between them (as the game's frames)
    private static void Box(List<RoomObject> l, int left, int top, int right, int bottom)
    {
        Wall(l, 0x01, left + 4, top, right - left - 4, true);
        Wall(l, 0x02, left + 4, bottom, right - left - 4, true);
        Wall(l, 0x61, left, top + 4, bottom - top - 4, false);
        Wall(l, 0x62, right, top + 4, bottom - top - 4, false);
        l.Add(RoomObjectBytes.Make(2, 0x00, left, top));
        l.Add(RoomObjectBytes.Make(2, 0x02, right, top));
        l.Add(RoomObjectBytes.Make(2, 0x01, left, bottom));
        l.Add(RoomObjectBytes.Make(2, 0x03, right, bottom));
    }

    // a wall of a length (tiles, even): pieces of 30 at most (the size n draws 2n tiles)
    private static void Wall(List<RoomObject> l, int id, int x, int y, int len, bool across)
    {
        while (len >= 2)
        {
            int n = Math.Min(len, 30) / 2;
            l.Add(RoomObjectBytes.Make(1, id, x, y, n >> 2, n & 3));
            if (across) x += n * 2; else y += n * 2;
            len -= n * 2;
        }
    }
}
