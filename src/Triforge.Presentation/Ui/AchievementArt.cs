using System;
using Microsoft.Xna.Framework;
using Triforge.Engine.Achievements;

namespace Triforge.Presentation.Ui;

/// <summary>
/// How an achievement looks: its icon (a mod's picture, drawn by the layer that knows it, else the engine's
/// Triforce, gold once unlocked) and the name of the set it belongs to.
/// </summary>
internal static class AchievementArt
{
    /// <summary>Draws a mod's icon of an achievement in a box; false when it has none (the Triforce is drawn instead).</summary>
    public static Func<UiPainter, Rectangle, Achievement, bool> DrawIcon;

    /// <summary>The name of a set: the game's own, else the mod's name (set by the layer that loads the mods).</summary>
    public static Func<string, string> SourceName;

    public static string NameOf(string source) =>
        source == Achievement.GameSource ? EngineTexts.AchGameSet : SourceName?.Invoke(source) ?? source;

    /// <summary>An achievement's icon in a box: dimmed while it is locked.</summary>
    public static void Icon(UiPainter p, Rectangle box, Achievement a)
    {
        float keep = p.Alpha;
        if (!a.IsUnlocked)
            p.Alpha = keep * 0.35f;
        bool drawn = false;
        try { drawn = a.Icon != null && DrawIcon?.Invoke(p, box, a) == true; }
        catch (Exception) { drawn = false; }
        if (!drawn)
            Triforce(p, box, a.IsUnlocked ? UiTheme.Gold : UiTheme.Faint);
        p.Alpha = keep;
    }

    /// <summary>The three triangles of the Triforce filling a box (as wide as tall), in rows of whole pixels.</summary>
    public static void Triforce(UiPainter p, Rectangle box, Color color)
    {
        int size = Math.Min(box.Width, box.Height);
        int h = size * 7 / 8, x0 = box.X + (box.Width - size) / 2, y0 = box.Y + (box.Height - h) / 2;
        int half = h / 2;
        for (int y = 0; y < h; y++)
        {
            // a row of the big triangle, cut by the upside-down one in the middle of its lower half
            float t = (y + 0.5f) / h;
            int w = (int)Math.Round(size * t), left = x0 + (size - w) / 2;
            if (y < half)
            {
                p.Fill(new Rectangle(left, y0 + y, w, 1), color);
                continue;
            }
            float u = (h - y - 0.5f) / half;   // the hole: wide at the middle line, a point at the bottom
            int hole = (int)Math.Round(size / 2f * u);
            int side = (w - hole) / 2;
            p.Fill(new Rectangle(left, y0 + y, side, 1), color);
            p.Fill(new Rectangle(left + w - side, y0 + y, side, 1), color);
        }
    }
}
