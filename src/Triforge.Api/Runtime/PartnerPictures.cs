using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Modding;

/// <summary>
/// The other Links of a game with several players on one computer (<see cref="Partners"/>), drawn in the world: each one's pieces, as the
/// game's own code just laid them, put together in his player's color.
/// </summary>
internal static class PartnerPictures
{
    /// <summary>A player's color, the first one's too.</summary>
    public static PlayerColor ColorOf(int player) => (PlayerColor)Presentation.Input.Party.ColorOf(player >= Partners.Most ? player - Partners.Most : Triforge.Engine.Play.Worlds.PlayerOf(player));

    private static readonly Dictionary<ulong, ActorPicture> s_pictures = new();

    // ---------------------------------------------------------------- on the maps

    private static readonly Dictionary<PlayerColor, ModImage> s_heads = new(), s_spots = new();
    private static (byte[] Of, int Hair) s_headsOf;

    /// <summary>Link's head, 16 x 16, in a player's color: their mark on a map.</summary>
    public static ModImage Head(PlayerColor color)
    {
        var of = (Assets.kLinkGraphics, Config.Instance.LinkHairColor);
        if (!ReferenceEquals(of.kLinkGraphics, s_headsOf.Of) || of.LinkHairColor != s_headsOf.Hair)
        {
            s_heads.Clear();
            s_headsOf = of;
        }
        if (!s_heads.TryGetValue(color, out var head))
            s_heads[color] = head = new ModImage(16, 16, Array.ConvertAll(Presentation.Ui.LinkHeads.Head(Presentation.Ui.LinkHeads.Shown[0], 0, of.LinkHairColor), c => LinkPictures.Tint(c, color)));
        return head;
    }

    /// <summary>A round spot of a player's color, 8 x 8, dark around: their mark in a room of a dungeon's map.</summary>
    public static ModImage Spot(PlayerColor color)
    {
        if (s_spots.TryGetValue(color, out var spot))
            return spot;
        uint of = Presentation.Ui.PlayerColors.Of((int)color).PackedValue;
        var px = new uint[64];
        for (int i = 0; i < 64; i++)
        {
            double far = Math.Sqrt(Math.Pow(i % 8 - 3.5, 2) + Math.Pow(i / 8 - 3.5, 2));
            px[i] = far < 2.6 ? of : far < 4 ? 0xff101010 : 0;
        }
        return s_spots[color] = new ModImage(8, 8, px);
    }

    // The one the game draws itself (Partners.Here), in his color too, whatever mail he wears; null: a single player.
    private static readonly Func<ushort, ushort>[] s_tints = Array.ConvertAll(Enum.GetValues<PlayerColor>(), color => (Func<ushort, ushort>)(c =>
    {
        c = LinkColors.InGreenMail(c);
        uint whole = 0xff000000u | (uint)(c >> 10 & 31) << 19 | (uint)(c >> 5 & 31) << 11 | (uint)(c & 31) << 3;
        uint now = LinkPictures.Tint(whole, color);
        return (ushort)((now >> 19 & 31) << 10 | (now >> 11 & 31) << 5 | now >> 3 & 31);
    }));
    public static Func<ushort, ushort> TintOfFirst => TintOf(Partners.Here);
    private static Func<ushort, ushort> TintOf(int link) => !Partners.On && Partners.Disguise(0) < 0 && !Triforge.Engine.Play.Worlds.Several && Triforge.Engine.Play.Worlds.Away == 0
        || ColorOf(link) == PlayerColor.Green && Ram.link_armor == 0 ? null : s_tints[(int)ColorOf(link)];

    // One who watches: his head where he looks, swaying a little. He points at a place: it hops there, and rings of his color go out from it.
    public static void DrawSpectator(int player, int x, int y, int points)
    {
        int time = Ram.frame_counter;
        var g = GraphicsRegistry.Instance;
        if (points > 0)
        {
            int step = (180 - points) % 36 / 6;
            g.DrawWorld(Head(ColorOf(player)), 0, x, y - 6 - Math.Abs(12 - time % 24) / 2, 3);   // (the first drawn is in front)
            if (step < kRings)
                g.DrawWorld(Ring(ColorOf(player), step), 0, x + 8 - kRing / 2, y + 16 - kRing / 2, 3);
            return;
        }
        g.DrawWorld(Head(ColorOf(player)), 0, x, y + (time / 16 % 4 is var t && t < 3 ? t : 1) + 3, 3);
    }

    // ---------------------------------------------------------------- for the mods

    private static readonly (long Frame, ActorPicture Picture)[] s_drawn = new (long, ActorPicture)[Partners.Most];
    private static (ulong Key, ActorPicture Picture) s_followed;

    /// <summary>That Link as he was drawn in this frame (before it is drawn: in the last one), from his place; null: he was not.</summary>
    public static ActorPicture Of(int player)
    {
        Partners.KeepsPictures = true;
        if (player != Partners.Followed)
            return s_drawn[player] is var (frame, drawn) && drawn != null && ModHooks.Frame - frame is 0 or 1 ? drawn : null;
        var picture = GraphicsRegistry.Instance.OwnedPicture(0, Partners.X(player) - Ram.BG2HOFS_copy2, Partners.Y(player) - Ram.BG2VOFS_copy2, hiddenToo: true);
        if (picture == null || TintOf(player) is not { } tint)
            return picture;
        ulong key = LinkPictures.Hash(picture) * 31 + (ulong)ColorOf(player);
        if (s_followed.Key != key || s_followed.Picture == null)
            s_followed = (key, picture with { Image = picture.Image.Recolor(c => c >> 24 < 128 ? c : Colors.FromSnes(tint((ushort)((c >> 19 & 31) << 10 | (c >> 11 & 31) << 5 | c >> 3 & 31)))) });
        return s_followed.Picture;
    }

    private const int kRing = 40, kRings = 4;
    private static readonly Dictionary<(PlayerColor, int), ModImage> s_rings = new();
    private static ModImage Ring(PlayerColor color, int step)
    {
        if (s_rings.TryGetValue((color, step), out var ring))
            return ring;
        uint of = Presentation.Ui.PlayerColors.Of((int)color).PackedValue;
        double size = 7 + 4 * step;
        var px = new uint[kRing * kRing];
        for (int i = 0; i < px.Length; i++)
        {
            double far = Math.Sqrt(Math.Pow(i % kRing - (kRing - 1) / 2.0, 2) + Math.Pow(i / kRing - (kRing - 1) / 2.0, 2)) - size;
            px[i] = Math.Abs(far) < 1 ? of : Math.Abs(far) < 2 ? 0xff101010 : 0;
        }
        return s_rings[(color, step)] = new ModImage(kRing, kRing, px);
    }

    public static void Draw(int player, int x, int y, ushort[] tiles)
    {
        var g = Ram.g_ram;
        var cgram = (ushort[])ZeldaRtl.Env.ppu.cgram.Clone();
        for (int c = 0xf0; c < 0x100; c++)
            cgram[c] = LinkColors.InGreenMail(cgram[c]);
        var pieces = new List<(int X, int Y, int Char, int Size, int Flags)>();
        ulong key = 14695981039346656037ul + (ulong)ColorOf(player);
        void Add(ulong v) => key = (key ^ v) * 1099511628211ul;
        int priority = 2;
        for (int e = 127; e >= 0; e--)   // back to front
        {
            int o = 0x800 + e * 4, ey = g[o + 1];
            if (ey >= 0xf0)
                continue;
            int ch = g[o + 2] | (g[o + 3] & 1) << 8, fl = g[o + 3], size = (g[0xa20 + e] & 2) != 0 ? 16 : 8;
            pieces.Add((g[o], ey, ch, size, fl));
            Add((ulong)(g[o] | ey << 8 | ch << 16) | (ulong)(fl | size << 8) << 32);
            if ((fl >> 1 & 7) == 7)
                priority = fl >> 4 & 3;
        }
        if (pieces.Count == 0)
            return;
        foreach (int row in new[] { 0, 0x100 })
            for (int i = 0; i < 0xb0; i++)
                Add(tiles[row + i]);
        for (int c = 0xd0; c < 0x100; c++)
            Add(cgram[c]);
        if (!s_pictures.TryGetValue(key, out var pic))
        {
            if (s_pictures.Count > 2048)
                s_pictures.Clear();
            var images = pieces.Select(p => (p.X, p.Y, FlipY: (p.Flags & 0x80) != 0,
                Image: Image(tiles, cgram, p.Char, p.Size, p.Flags >> 1 & 7, (p.Flags & 0x40) != 0))).ToArray();
            int x0 = images.Min(p => p.X), y0 = images.Min(p => p.Y), w = images.Max(p => p.X + p.Image.Width) - x0, h = images.Max(p => p.Y + p.Image.Height) - y0;
            var whole = ModImage.Compose(w, h, images.Select(p => (p.Image, 0, 0, p.Image.Width, p.Image.Height, p.X - x0, p.Y - y0, false, p.FlipY)).ToArray());
            pic = new ActorPicture(whole, x0, y0);
            s_pictures[key] = pic = pic with { Image = LinkPictures.Tinted(pic, ColorOf(player), key) };
        }
        if (Partners.KeepsPictures)
            s_drawn[player] = (ModHooks.Frame, pic with { OffsetX = x + pic.OffsetX - Partners.X(player), OffsetY = y + pic.OffsetY - Partners.Y(player) });
        if (!Partners.OnlyKept)
            GraphicsRegistry.Instance.DrawWorld(pic.Image, 0, x + pic.OffsetX, y + pic.OffsetY, priority);
    }

    // His own tiles where they are his, the video memory's for the others (a shadow, the grass at his feet).
    private static ModImage Image(ushort[] tiles, ushort[] cgram, int ch, int size, int palette, bool flipX) =>
        ch < 0x200 && (ch & 0xff) < 0x20 && ch < 0x100
            ? GraphicsRegistry.SpriteChars(tiles, 0, cgram, 0x80, ch, size, palette, flipX)
            : GraphicsRegistry.Instance.SpriteChars(ch, size, palette, flipX);
}
