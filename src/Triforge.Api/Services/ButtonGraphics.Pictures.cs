using System;
using System.Collections.Generic;

namespace Triforge.Api;

// The controller's buttons as pictures, in the game's pixels, to show which one does what: A B X Y round
// in the Super Famicom's colors (A red, B yellow, X blue, Y green) with their letter, the shoulder buttons L and R
// (16 x 9, as the inventory's pages), the cross with the ways pressed lit (Up | Down: one cross), Start and Select. Drawn sharp at any size
// (UiPainter.Image); UiPainter.PadHints lays them out with what they do.
public sealed partial class ButtonGraphics
{
    private readonly Dictionary<Buttons, ModImage> s_pictures = new();
    private readonly Dictionary<Buttons, ModImage> s_replaced = new();

    /// <summary>A button's picture given by a mod (Triforge.Api's Game.Graphics.Buttons); null gives the engine's back.</summary>
    internal void Replace(Buttons b, ModImage image)
    {
        if (image == null)
            s_replaced.Remove(b);
        else
            s_replaced[b] = image;
    }

    internal bool IsReplaced(Buttons b) => s_replaced.ContainsKey(b);

    /// <summary>The engine's own picture of a button (a mod's left out).</summary>
    internal ModImage Original(Buttons b)
    {
        if (!s_replaced.Remove(b, out var mine))
            return Of(b);
        try { return Of(b); }
        finally { s_replaced[b] = mine; }
    }

    internal ModImage Of(Buttons b)
    {
        if (s_replaced.TryGetValue(b, out var mine))
            return mine;
        if (s_pictures.TryGetValue(b, out var img))
            return img;
        img = b switch
        {
            Buttons.L or Buttons.R => Inventory.Instance.ShoulderButton(b),
            Buttons.A => Face(0xff3030d8, 'A'), Buttons.B => Face(0xff20c0f0, 'B'),
            Buttons.X => Face(0xffd06030, 'X'), Buttons.Y => Face(0xff40a040, 'Y'),
            Buttons.Start or Buttons.Select => Pill(b == Buttons.Start),
            _ when (b & ~(Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right)) == 0 && b != 0 => Cross(b),
            _ => throw new ArgumentException("one button", nameof(b)),
        };
        return s_pictures[b] = img;
    }

    private const uint Line = 0xff202028, Letter = 0xfff8f8f8;

    // 11 x 11: a disc with a dark outline, lighter on top, the letter (5 x 5) in white
    private ModImage Face(uint color, char letter)
    {
        const int N = 11;
        var px = new uint[N * N];
        uint light = Mix(color, 0xffffffff, 0.35f), shade = Mix(color, 0xff000000, 0.3f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x - 5, dy = y - 5, d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > 5.6f) continue;
                px[y * N + x] = d > 4.6f ? Line : y <= 3 ? light : y >= 8 ? shade : color;
            }
        string[] glyph = letter switch
        {
            'A' => new[] { ".###.", "#...#", "#####", "#...#", "#...#" },
            'B' => new[] { "####.", "#...#", "####.", "#...#", "####." },
            'X' => new[] { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" },
            _ => new[] { "#...#", ".#.#.", "..#..", "..#..", "..#.." },
        };
        for (int y = 0; y < 5; y++)
            for (int x = 0; x < 5; x++)
                if (glyph[y][x] == '#')
                    px[(y + 3) * N + x + 3] = Letter;
        return new ModImage(N, N, px);
    }

    // 11 x 11: the cross, grey, the ways pressed lit (several: Up | Down)
    private ModImage Cross(Buttons ways)
    {
        const int N = 11;
        const uint Face = 0xff787070, Lit = 0xfff8f8f8;
        var px = new uint[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                bool inArm = x >= 3 && x <= 7 || y >= 3 && y <= 7;
                if (!inArm) continue;
                bool edge = (x == 3 || x == 7) && (y < 3 || y > 7) || (y == 3 || y == 7) && (x < 3 || x > 7)
                            || x == 0 || x == N - 1 || y == 0 || y == N - 1;
                px[y * N + x] = edge ? Line : Face;
            }
        // each arm pressed lit inside its outline
        void Arm(int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    px[y * N + x] = Lit;
        }
        if ((ways & Buttons.Up) != 0) Arm(4, 1, 6, 3);
        if ((ways & Buttons.Down) != 0) Arm(4, 7, 6, 9);
        if ((ways & Buttons.Left) != 0) Arm(1, 4, 3, 6);
        if ((ways & Buttons.Right) != 0) Arm(7, 4, 9, 6);
        return new ModImage(N, N, px);
    }

    // 14 x 7: Start / Select, a dark pill with its first letter
    private ModImage Pill(bool start)
    {
        const int W = 14, H = 7;
        const uint Face = 0xff505058;
        var px = new uint[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool cut = (y == 0 || y == H - 1) && (x < 2 || x > W - 3);
                if (cut) continue;
                bool edge = y == 0 || y == H - 1 || x == 0 || x == W - 1 || (y == 1 || y == H - 2) && (x < 2 || x > W - 3);
                px[y * W + x] = edge ? Line : Face;
            }
        string[] glyph = start ? new[] { ".##", "#..", ".#.", "..#", "##." } : new[] { ".##", "#..", ".#.", "..#", "##." };
        for (int y = 0; y < 5; y++)
            for (int x = 0; x < 3; x++)
                if (glyph[y][x] == '#')
                    px[(y + 1) * W + x + 3] = Letter;
        // Start: an arrow after the S; Select: a small square
        if (start) { px[2 * W + 8] = px[3 * W + 8] = px[4 * W + 8] = px[3 * W + 9] = Letter; }
        else { px[2 * W + 8] = px[2 * W + 9] = px[4 * W + 8] = px[4 * W + 9] = px[3 * W + 8] = px[3 * W + 9] = Letter; }
        return new ModImage(W, H, px);
    }

    private uint Mix(uint a, uint b, float t)
    {
        uint C(int s) => (uint)Math.Round((a >> s & 0xff) * (1 - t) + (b >> s & 0xff) * t);
        return 0xff000000u | C(16) << 16 | C(8) << 8 | C(0);
    }
}
