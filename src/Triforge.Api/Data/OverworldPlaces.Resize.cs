using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

// An area made large or small in a game data: the layout, the places on it, the ways out onto it.
public sealed partial class OverworldPlaces
{
    private static int[] Cells(int head) => new[] { head, head + 1, head + 8, head + 9 };

    /// <summary>The top left cell of the area a cell (0-63) belongs to, in a game data's layout (kOverworldMapIsSmall).</summary>
    public static int AreaHead(IGameTables data, int cell)
    {
        var small = data.Get("kOverworldMapIsSmall");
        return Triforge.ZeldaGame.OwLayout.Make(c => small[c])[cell & 0x3f];
    }

    /// <summary>Why the area at that cell cannot be made large (or small), in words; null: it can.</summary>
    public static string ResizeProblem(IGameTables data, int head, bool large)
    {
        var small = data.Get("kOverworldMapIsSmall");
        head &= 0x3f;
        if (!large) return AreaHead(data, head) == head && small[head] == 0 ? null : "This area is not a large one.";
        if ((head & 7) == 7 || head >= 56) return "A large area takes the screen at its right and the one under it: this one is on the world's edge.";
        foreach (int c in Cells(head))
            if (AreaHead(data, c) != c || small[c] == 0)
                return $"The cell {c} is part of a large area: make it small first.";
        return null;
    }

    /// <summary>
    /// An area made large (the screens at its right, under it and under its right made part of it) or small (its four
    /// screens made four areas), in both worlds: the layout (kOverworldMapIsSmall); its sprites (the story's three steps),
    /// secrets, doors and holes moved to the area they are in now (their places from its top left); the ways out onto
    /// these screens keep Link's place with a view made for the area's new size. The maps' tiles stay (they are kept by
    /// screen). Written into the game data at once.
    /// </summary>
    public static void Resize(IGameTables data, int head, bool large)
    {
        head &= 0x3f;
        if (ResizeProblem(data, head, large) is { } why) throw new InvalidOperationException(why);
        var places = new OverworldPlaces(data);
        places.MovePlaces(head, large);
        places.WriteTo(data);
        var small = data.Get("kOverworldMapIsSmall");
        foreach (int world in new[] { 0, 0x40 })
            foreach (int c in Cells(head))
                if ((c | world) < small.Length) small[c | world] = (byte)(large ? 0 : 1);
        data.Set("kOverworldMapIsSmall", small);
        KeepExits(data, head, large);
    }

    /// <summary>
    /// The sprites, secrets, doors and holes of an area's four screens moved to the area they are in once it is made
    /// large (or small), in both worlds (<see cref="Resize"/> does it with the layout and the ways out).
    /// </summary>
    public void MovePlaces(int head, bool large)
    {
        head &= 0x3f;
        int[] cells = Cells(head);
        (int Dx, int Dy)[] offs = { (0, 0), (32, 0), (0, 32), (32, 32) };
        foreach (int world in new[] { 0, 0x40 })
        {
            int top = head | world;
            if (large)
            {
                var doors = new List<OverworldDoor>(); var holes = new List<OverworldDoor>(); var secrets = new List<OverworldSecret>();
                var sprites = new[] { new List<OverworldSprite>(), new List<OverworldSprite>(), new List<OverworldSprite>() };
                for (int k = 0; k < 4; k++)
                {
                    int c = cells[k] | world;
                    var (dx, dy) = offs[k];
                    doors.AddRange(Entrances.Where(d => d.Area == c).Select(d => d with { Area = top, X = d.X + dx, Y = d.Y + dy }));
                    holes.AddRange(Holes.Where(d => d.Area == c).Select(d => d with { Area = top, X = d.X + dx, Y = d.Y + dy }));
                    secrets.AddRange(Secrets(c).Select(s => s with { X = s.X + dx, Y = s.Y + dy }));
                    for (int st = 0; st < Steps; st++) sprites[st].AddRange(Sprites(c, st).Select(s => s with { X = s.X + dx, Y = s.Y + dy }));
                    if (k > 0)
                    {
                        SetDoors(false, c, Array.Empty<OverworldDoor>());
                        SetDoors(true, c, Array.Empty<OverworldDoor>());
                        SetSecrets(c, Array.Empty<OverworldSecret>());
                        for (int st = 0; st < Steps; st++) SetSprites(c, st, Array.Empty<OverworldSprite>());
                    }
                }
                SetDoors(false, top, doors);
                SetDoors(true, top, holes);
                SetSecrets(top, secrets);
                for (int st = 0; st < Steps; st++) SetSprites(top, st, sprites[st]);
            }
            else
            {
                static int Quarter(int x, int y) => (x >= 32 ? 1 : 0) + (y >= 32 ? 2 : 0);
                var doors = Entrances.Where(d => d.Area == top).ToList();
                var holes = Holes.Where(d => d.Area == top).ToList();
                var secrets = Secrets(top).ToList();
                var sprites = Enumerable.Range(0, Steps).Select(st => Sprites(top, st).ToList()).ToArray();
                for (int k = 0; k < 4; k++)
                {
                    int c = cells[k] | world;
                    var (dx, dy) = offs[k];
                    SetDoors(false, c, doors.Where(d => Quarter(d.X + 1, d.Y + 1) == k).Select(d => d with { Area = c, X = d.X - dx, Y = d.Y - dy }));
                    SetDoors(true, c, holes.Where(d => Quarter(d.X + 1, d.Y + 1) == k).Select(d => d with { Area = c, X = d.X - dx, Y = d.Y - dy }));
                    SetSecrets(c, secrets.Where(s => Quarter(s.X, s.Y) == k).Select(s => s with { X = s.X - dx, Y = s.Y - dy }));
                    for (int st = 0; st < Steps; st++) SetSprites(c, st, sprites[st].Where(s => Quarter(s.X, s.Y) == k).Select(s => s with { X = s.X - dx, Y = s.Y - dy }));
                }
            }
        }
    }

    // the ways out of rooms onto these screens: Link's place kept, the view kept inside the area's new size
    private static void KeepExits(IGameTables data, int head, bool large)
    {
        const string X = "kExitData_";
        int[] cells = Cells(head);
        var screen = data.Get(X + "ScreenIndex");
        var src = data.Get(X + "Map16LoadSrcOff");
        var scrollX = data.Get(X + "ScrollX");
        var scrollY = data.Get(X + "ScrollY");
        var camX = data.Get(X + "CameraXScroll");
        var camY = data.Get(X + "CameraYScroll");
        static int W(byte[] b, int i) => b[i * 2] | b[i * 2 + 1] << 8;
        static void P(byte[] b, int i, int v) { b[i * 2] = (byte)v; b[i * 2 + 1] = (byte)(v >> 8); }
        // brought inside by whole tiles: the fine offset is the one the row's other values count with
        static int Inside(int v, int low, int high) => v < low ? v + (low - v + 15 & ~15) : v > high ? v - (v - high + 15 & ~15) : v;
        for (int row = 0; row < screen.Length; row++)
        {
            int s = screen[row];
            if (s >= 0x80 || !cells.Contains(s & 0x3f)) continue;
            int world = s & 0x40;
            int oldHead = (large ? s & 0x3f : head) | world, newHead = (large ? head : s & 0x3f) | world;
            int oa = oldHead & 0x3f, na = newHead & 0x3f;
            int ox = (na & 7) * 512, oy = (na >> 3) * 512, size = large ? 1024 : 512;
            int at = W(src, row) + ((oa >> 3) - (na >> 3)) * 32 * 0x80 + ((oa & 7) - (na & 7)) * 32 * 2;
            int sx = W(scrollX, row), sy = W(scrollY, row);
            int nx = Inside(sx, ox, ox + size - 0x100), ny = Inside(sy, oy, oy + size - 0xe2);   // (0xe2: the lowest view the game knows)
            if (nx != sx || ny != sy)
            {
                P(scrollX, row, nx); P(scrollY, row, ny);
                P(camX, row, W(camX, row) + nx - sx); P(camY, row, W(camY, row) + ny - sy);
                at += (ny - sy) / 16 * 0x80 + (nx - sx) / 16 * 2;
            }
            P(src, row, at);
        }
        data.Set(X + "Map16LoadSrcOff", src);
        data.Set(X + "ScrollX", scrollX); data.Set(X + "ScrollY", scrollY);
        data.Set(X + "CameraXScroll", camX); data.Set(X + "CameraYScroll", camY);
    }
}
