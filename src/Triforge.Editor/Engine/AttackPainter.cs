using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>
/// Draws a tried fight, a pixel for a pixel of the world: the ground in tiles of 16, the enemy, Link, the shots and the strikes as the game draws
/// them (<see cref="AttackPixelArt"/>). <see cref="Bgra"/> goes to the screen as it is.
/// </summary>
internal sealed class AttackPainter
{
    internal int Width { get; private set; }
    internal int Height { get; private set; }
    internal uint[] Bgra { get; private set; } = Array.Empty<uint>();
    /// <summary>The place of the world in the middle of the picture.</summary>
    internal double CenterX, CenterY;

    internal void Size(int width, int height)
    {
        if (width == Width && height == Height) return;
        (Width, Height) = (width, height); Bgra = new uint[width * height];
    }

    private static uint Swap(uint c) => 0xff000000u | (c & 255) << 16 | (c & 0xff00) | c >> 16 & 255;
    private int Left => (int)Math.Floor(CenterX) - Width / 2;
    private int Top => (int)Math.Floor(CenterY) - Height / 2;

    /// <summary>The ground: tiles in two greens, the grid of 16 pixels the distances are counted in.</summary>
    internal void Ground()
    {
        int left = Left, top = Top;
        for (int y = 0, i = 0; y < Height; y++)
            for (int x = 0; x < Width; x++, i++)
            {
                int wx = x + left + 8, wy = y + top + 8;   // (the enemy stands in the middle of a tile)
                bool odd = ((wx >> 4) + (wy >> 4) & 1) != 0;
                uint c = odd ? 0xff3d4a37u : 0xff414f3au;
                if (((wx * 7 + wy * 13) & 63) == 5 && (wx * wy >> 3 & 3) == 1) c = 0xff4b5b42u;
                Bgra[i] = c;
            }
    }

    /// <summary>Squares of the ground where Link would be hurt (<see cref="AttackArea"/>), tinted.</summary>
    internal void Tint(AttackArea area, uint color, double strength)
    {
        int left = Left, top = Top, k = (int)(strength * 256);
        for (int y = 0, i = 0; y < Height; y++)
            for (int x = 0; x < Width; x++, i++)
            {
                if (!area.At(x + left, y + top)) continue;
                int part = (x + left + y + top & 3) == 0 ? k + 40 : k;
                uint c = Bgra[i];
                uint Mix(int shift) => (uint)(((int)(c >> shift & 255) * (256 - part) + (int)(color >> shift & 255) * part) >> 8) << shift;
                Bgra[i] = 0xff000000u | Mix(16) | Mix(8) | Mix(0);
            }
    }

    internal void Shade(double x, double y, int rx, int ry)
    {
        int cx = (int)Math.Round(x) - Left, cy = (int)Math.Round(y) - Top;
        for (int dy = -ry; dy <= ry; dy++)
            for (int dx = -rx; dx <= rx; dx++)
            {
                int px = cx + dx, py = cy + dy;
                if ((double)dx * dx / (rx * rx) + (double)dy * dy / (ry * ry) > 1 || px < 0 || py < 0 || px >= Width || py >= Height) continue;
                uint c = Bgra[py * Width + px];
                Bgra[py * Width + px] = 0xff000000u | (c >> 1 & 0x7f7f7f);
            }
    }

    /// <summary>A picture with its middle there, mirrored, larger or turned.</summary>
    internal void Draw(uint[] pixels, int width, int height, double x, double y, double scale = 1, bool mirrored = false, double angle = 0)
    {
        double a = -angle * Math.PI / 180, cos = Math.Cos(a), sin = Math.Sin(a);
        double half = angle == 0 ? 0 : Math.Sqrt(width * width + height * height) * scale / 2 + 1;
        double hw = angle == 0 ? width * scale / 2 : half, hh = angle == 0 ? height * scale / 2 : half;
        double cx = Math.Round(x) - Left, cy = Math.Round(y) - Top;
        int x0 = Math.Max(0, (int)Math.Floor(cx - hw)), x1 = Math.Min(Width, (int)Math.Ceiling(cx + hw)), y0 = Math.Max(0, (int)Math.Floor(cy - hh)), y1 = Math.Min(Height, (int)Math.Ceiling(cy + hh));
        for (int py = y0; py < y1; py++)
            for (int px = x0; px < x1; px++)
            {
                double dx = (px + .5 - cx) / scale, dy = (py + .5 - cy) / scale;
                if (angle != 0) (dx, dy) = (dx * cos - dy * sin, dx * sin + dy * cos);
                int sx = (int)Math.Floor(dx + width / 2.0), sy = (int)Math.Floor(dy + height / 2.0);
                if (sx < 0 || sy < 0 || sx >= width || sy >= height) continue;
                uint p = pixels[sy * width + (mirrored ? width - 1 - sx : sx)];
                if (p != 0) Bgra[py * Width + px] = Swap(p);
            }
    }

    internal void Draw(AttackPicture p, double x, double y, double angle = 0) => Draw(p.Pixels, p.Width, p.Height, x, y, 1, p.Mirrored, angle);

    /// <summary>The whole fight as it stands.</summary>
    internal void Fight(AttackRehearsal r, AttackArtBook art)
    {
        var s = r.Sim;
        Shade(r.EnemyX, r.EnemyY + 8, 8, 3); Shade(r.LinkX, r.LinkY + 7, 7, 3);
        void Enemy()
        {
            if (art?.Enemy?.GetValueOrDefault(r.EnemyShown) is { Length: > 0 } frames) { var p = frames[r.EnemyWalks ? s.Frame / 6 % frames.Length : 0]; Draw(p, r.EnemyX + p.OffX, r.EnemyY + p.OffY); }
            else Body(r.EnemyX, r.EnemyY, 0xffe8786au);
        }
        void Link()
        {
            if (r.Safe > 0 && r.Safe < AttackRehearsal.SafeFrames - 4 && (s.Frame & 2) != 0) return;   // (he blinks once hurt, as in the game)
            if (AttackArtBook.Link?.GetValueOrDefault((r.LinkWalks ? "walking " : "standing ") + r.LinkFacing.ToString().ToLowerInvariant()) is { Length: > 0 } frames)
                Draw(frames[r.LinkWalks ? s.Frame / 5 % frames.Length : 0], r.LinkX, r.LinkY - 4);
            else Body(r.LinkX, r.LinkY, 0xff7fd18bu);
        }
        if (r.EnemyY <= r.LinkY) { Enemy(); Link(); } else { Link(); Enemy(); }
        foreach (var b in s.Bullets)
            if (b.Native && AttackArtBook.Shots.TryGetValue(b.Source.Shot, out var shot))
                Draw(shot, b.X, b.Y, b.Source.Shot == (int)ProjectileId.Arrow ? b.Angle - (shot.Direction switch { 1 => 180, 2 => 90, 3 => -90, _ => 0 }) : 0);
        foreach (var stamp in AttackPixelArt.Sprites(s, includeNative: true))
            if (stamp.Shot == -3 || !AttackArtBook.Shots.ContainsKey(stamp.Shot))
                Draw(AttackPixelArt.Pixels(stamp), AttackPixelArt.Size, AttackPixelArt.Size, stamp.X, stamp.Y, stamp.Scale);
    }

    private void Body(double x, double y, uint color)
    {
        int cx = (int)Math.Round(x) - Left, cy = (int)Math.Round(y) - Top;
        for (int dy = -7; dy <= 7; dy++)
            for (int dx = -7; dx <= 7; dx++)
                if (dx * dx + dy * dy <= 50 && cx + dx >= 0 && cy + dy >= 0 && cx + dx < Width && cy + dy < Height)
                    Bgra[(cy + dy) * Width + cx + dx] = dx * dx + dy * dy > 34 ? 0xff2a1820u : color;
    }
}

/// <summary>Where an attack hurts: the ground around the enemy in squares of 4 pixels, each asked whether Link, his middle there, would be touched.</summary>
internal sealed class AttackArea
{
    internal const int Square = 4, Half = 76;   // (19 tiles each way)
    private const int Side = Half * 2 + 1;
    private readonly bool[] _hit = new bool[Side * Side];
    internal int Count { get; private set; }

    internal bool At(double x, double y)
    {
        int cx = (int)Math.Floor(x / Square + .5) + Half, cy = (int)Math.Floor(y / Square + .5) + Half;
        return cx >= 0 && cy >= 0 && cx < Side && cy < Side && _hit[cy * Side + cx];
    }

    /// <summary>One attack of a plan, aimed at where Link is: everywhere it goes until it is over. Shots that follow him go where he stands now.</summary>
    internal static AttackArea Of(EnemyAttackPlan plan, EnemyAttackPhase phase, double linkX, double linkY, double enemyX = 0, double enemyY = 0)
    {
        var area = new AttackArea();
        if (phase.Kind is not (AttackPhaseKind.Melee or AttackPhaseKind.Projectiles)) return area;
        var sim = new EnemyAttackSimulation(AttackPlanCheck.Alone(plan, phase));
        double x = enemyX, y = enemyY;
        int frames = phase.Frames + (phase.Kind == AttackPhaseKind.Projectiles ? Math.Min(phase.Life, 400) : 0);
        void Swept(double ax, double ay, double bx, double by, double radius)
        {
            int x0 = (int)Math.Floor((Math.Min(ax, bx) - radius - 8) / Square), x1 = (int)Math.Ceiling((Math.Max(ax, bx) + radius + 8) / Square);
            int y0 = (int)Math.Floor((Math.Min(ay, by) - radius - 8) / Square), y1 = (int)Math.Ceiling((Math.Max(ay, by) + radius + 8) / Square);
            for (int cy = Math.Max(-Half, y0); cy <= Math.Min(Half, y1); cy++)
                for (int cx = Math.Max(-Half, x0); cx <= Math.Min(Half, x1); cx++)
                {
                    ref bool hit = ref area._hit[(cy + Half) * Side + cx + Half];
                    if (!hit && EnemyAttackSimulation.SegmentTouches(ax, ay, bx, by, radius, AttackRehearsal.Body(cx * Square, cy * Square))) { hit = true; area.Count++; }
                }
        }
        double facing = AttackRehearsal.Degrees(AttackRehearsal.Direction(linkX - x, linkY - y));
        for (int i = 0; i < frames && !(sim.SequenceDone && sim.Bullets.Count == 0); i++)
        {
            sim.Advance(x, y, linkX, linkY, facing);
            x += sim.MoveX; y += sim.MoveY; sim.AlignOrigin(x, y);
            foreach (var b in sim.Bullets) Swept(b.PreviousX, b.PreviousY, b.X, b.Y, b.Native ? AttackRehearsal.Known.GetValueOrDefault(phase.Shot)?.Radius ?? 4 : phase.Radius);
            if (!sim.Active || phase.Kind != AttackPhaseKind.Melee) continue;
            if (phase.Melee == MeleePattern.Slam) { if (sim.JustActivated) Swept(x, y, x, y, phase.Reach); }
            else foreach (var (tx, ty) in sim.BladeTips()) Swept(x, y, tx, ty, phase.Width / 2.0);
        }
        return area;
    }
}
