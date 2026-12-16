using System;
using Triforge.Modding;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// How an actor looks, drawn in the game's place each frame: the game still runs it (its behavior, its body, its
/// hurts), only its picture is the look's. Put on a type (<see cref="ActorType.Look"/>: every Octorok) or on one
/// actor (<see cref="Actor.Look"/>); sprites (the game's and the mods') and ancillas.
/// For a sprite the look shows while it is active, carried, stunned, and blinking while it dies; falling into a hole,
/// drowning, burning and the like stay the game's.
/// </summary>
public interface ILook
{
    /// <summary>Draws the actor this frame; <paramref name="priority"/> is the one the game drew it with (0-3).</summary>
    void Draw(Actor actor, int priority);
}

/// <summary>
/// A look from a picture: its frames played in turn (or the one asked by <see cref="FrameOf"/>), drawn at the
/// actor's place (the top left of its 16 x 16 body, raised by its height), mirrored when it faces left if asked.
/// <code>
/// var slime = ModImage.Load(ctx.PathOf("Content/slime.png"), 16, 16);
/// Game.Enemies[EnemyId.Octorok].Look = new Look(slime) { FrameTime = 10, MirrorWhenFacingLeft = true };
/// </code>
/// </summary>
public class Look : ILook
{
    /// <summary>A look drawing the picture, frame 0, on the actor's place.</summary>
    public Look(ModImage image) => Image = image ?? throw new ArgumentNullException(nameof(image));

    /// <summary>The picture, cut in frames (<see cref="ModImage.Load"/>'s frame size).</summary>
    public ModImage Image { get; set; }

    /// <summary>The frames played in turn (null: all of the picture's, in order).</summary>
    public int[] Frames { get; set; }

    /// <summary>Game frames each frame of the picture shows (60 a second).</summary>
    public int FrameTime { get; set; } = 8;

    /// <summary>The frame to show for an actor (instead of playing <see cref="Frames"/>): by its state, its facing...</summary>
    public Func<Actor, int> FrameOf { get; set; }

    /// <summary>Where the picture's top left is from the actor's place, in pixels.</summary>
    public int OffsetX { get; set; }
    /// <summary>Where the picture's top left is from the actor's place, y.</summary>
    public int OffsetY { get; set; }

    /// <summary>The picture faces right: mirrored when the actor faces left.</summary>
    public bool MirrorWhenFacingLeft { get; set; }

    /// <summary>A shadow under it (the game's small one) while it is above the ground.</summary>
    public bool Shadow { get; set; }

    /// <summary>Draws the picture's frame for this game frame at the actor's place (moved by the offsets, raised by its height), with the small shadow and the mirroring when asked. Nothing when <see cref="Image"/> is null.</summary>
    public virtual void Draw(Actor actor, int priority)
    {
        if (Image == null)
            return;
        int frame;
        if (FrameOf != null)
            frame = FrameOf(actor);
        else
        {
            int count = Frames?.Length ?? Image.FrameCount;
            int n = count == 0 ? 0 : frame_counter / Math.Max(1, FrameTime) % count;
            frame = Frames != null ? Frames[n] : n;
        }
        int x = actor.X + OffsetX, y = actor.Y + OffsetY;
        if (Shadow && actor.Z > 0)
            GraphicsRegistry.Instance.DrawWorld(Shadow_, 0, actor.X + 2, actor.Y + 10, priority);
        GraphicsRegistry.Instance.DrawWorld(Image, frame, x, y - actor.Z, priority, MirrorWhenFacingLeft && actor.Facing == Facing.Left);
    }

    // the game's small shadow, as the mods' sprites draw it
    private static ModImage s_shadow;
    private static ModImage Shadow_ => s_shadow ??= MakeShadow();

    private static ModImage MakeShadow()
    {
        const int w = 12, h = 6;
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double dx = (x + 0.5 - w / 2.0) / (w / 2.0), dy = (y + 0.5 - h / 2.0) / (h / 2.0);
                if (dx * dx + dy * dy <= 1)
                    px[y * w + x] = 0x80000000;
            }
        return new ModImage(w, h, px);
    }
}

/// <summary>
/// A look that keeps the game's own picture of the actor, its colors changed: each piece the game drew this frame
/// (its tiles and colors as the player's game has them, flips, size, place) drawn again with every color through
/// <see cref="Color"/>. For a kind of arrow, bomb or monster told apart by its colors only, with nothing of the
/// game's pictures in the mod.
/// <code>
/// // frost arrows: the fletching and the tip icy blue, the shaft as it is
/// Game.Ancillas[AncillaId.Arrow].Look = new Recolor(c => Recolor.Blue(c) > Recolor.Red(c) + 40 ? 0xfff8d8a8 : c);
/// </code>
/// </summary>
public sealed class Recolor : ILook
{
    /// <summary>A look changing each color (0xAABBGGRR, alpha 255) of the game's picture into the one returned.</summary>
    public Recolor(Func<uint, uint> color) => Color = color ?? throw new ArgumentNullException(nameof(color));

    /// <summary>The colors' change (0xAABBGGRR in, 0xAABBGGRR out; a color with alpha 0 is not drawn).</summary>
    public Func<uint, uint> Color { get; }

    /// <summary>A color's red, 0-255.</summary>
    public static int Red(uint c) => (int)(c & 0xff);
    /// <summary>A color's green, 0-255.</summary>
    public static int Green(uint c) => (int)(c >> 8 & 0xff);
    /// <summary>A color's blue, 0-255.</summary>
    public static int Blue(uint c) => (int)(c >> 16 & 0xff);
    /// <summary>A color (0xAABBGGRR, opaque) from its red, green and blue.</summary>
    public static uint Rgb(int r, int g, int b) => 0xff000000u | (uint)Math.Clamp(b, 0, 255) << 16 | (uint)Math.Clamp(g, 0, 255) << 8 | (uint)Math.Clamp(r, 0, 255);

    // the pieces already recolored: by char, size, palette row and the row's colors now
    private readonly System.Collections.Generic.Dictionary<(int ch, int size, int pal, ulong colors), ModImage> _cache = new();

    /// <summary>Draws the pieces the game drew for the actor this frame, each color passed through <see cref="Color"/>.</summary>
    public void Draw(Actor actor, int priority)
    {
        var cg = Triforge.ZeldaGame.ZeldaRtl.Env.ppu.cgram;
        GraphicsRegistry.Instance.DrawPieces(LookRunner.Pieces, p =>
        {
            int pal = p.Attr >> 1 & 7;
            ulong colors = 1469598103934665603UL;
            for (int c = 1; c < 16; c++)
                colors = (colors ^ cg[0x80 + pal * 16 + c]) * 1099511628211UL;
            var key = (p.Char, p.Size, pal, colors);
            if (!_cache.TryGetValue(key, out var img))
            {
                if (_cache.Count > 256)
                    _cache.Clear();
                img = GraphicsRegistry.Instance.SpriteChars(p.Char, p.Size, pal).Recolor(c => c >> 24 == 0 ? c : Color(c));
                _cache[key] = img;
            }
            return img;
        });
    }
}

/// <summary>Puts the looks in the game's place: what the game drew of the actor hidden, the look drawn.</summary>
internal static class LookRunner
{
    private static bool s_installed;
    private static readonly byte[] s_oam = new byte[0x220];
    private static int s_watching = -1;

    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        ModHost.Enemies.SpriteAfterDraw += SpriteDrawn;   // (the debug overlay listens too)
        ModHost.Items.AncillaBeforeDraw = AncillaDrawing;
        ModHost.Items.AncillaAfterDraw = AncillaDrawn;
        ModSpriteRunner.Instance.DrawOverride = DrawsModSprite;
        ModHost.Enemies.SpriteHitBoxScale = k => ActorTable.At(k) is { IsScaled: true } a ? (int)Math.Round(a.ActiveScale * 1000) : 1000;
    }

    // The game's picture of each piece, as it is (a sprite drawn again at another size).
    private static readonly Recolor s_asIs = new(c => c);

    private static void SpriteDrawn(int k, int oamStart, int oamBytes)
    {
        var a = ActorTable.At(k);
        if (a == null)
            return;
        var look = a.ActiveLook;
        bool scaled = a.IsScaled;
        if (look == null && !scaled)
            return;
        int st = (int)a.State;
        if (st is not (6 or 9 or 10 or 11) && look != null && !scaled)
            return;
        if (look != null && st is not (6 or 9 or 10 or 11))
            look = null;   // falling, drowning, burning: the game's picture (at its size)
        int priority = Hide(oamStart, oamStart + oamBytes, null);
        if (st == 6 && (frame_counter & 2) != 0 && look != null)
            return;   // dying: it blinks (the game's own picture blinks by itself)
        int mark = GraphicsRegistry.Instance.QueueMark;
        Draw(a, look ?? s_asIs, priority);
        if (scaled)
            ScaleDrawn(a, mark);
    }

    // A mod's sprite: its look (instead of its own Draw), or its own Draw at its size. True: drawn here.
    private static bool DrawsModSprite(int k)
    {
        if (ActorTable.At(k) is not { } a)
            return false;
        if (!a.IsScaled)
            return a.ActiveLook != null;
        int mark = GraphicsRegistry.Instance.QueueMark;
        if (a.ActiveLook is { } look)
            Draw(a, look, 2);
        else if (a is Sprite s && s.ModType is { } type)
        {
            try { type.Draw(s); }
            catch (Exception ex) { ModLog.Error(type.Mod, $"{type.FullId}.Draw", ex); }
        }
        ScaleDrawn(a, mark);
        return true;
    }

    // What was drawn of an actor since mark, at its size around its feet (the bottom middle of its 16 x 16 body).
    private static void ScaleDrawn(Actor a, int mark) =>
        GraphicsRegistry.Instance.ScaleSince(mark, a.ActiveScale, a.X + 8 - BG2HOFS_copy2, a.Y + 16 - BG2VOFS_copy2);

    private static void AncillaDrawing(int k)
    {
        s_watching = -1;
        if (AncillaTable.At(k) is not { } a || a.ActiveLook == null && !a.IsScaled)
            return;
        Array.Copy(g_ram, Triforge.ZeldaGame.Oam.oam_buf, s_oam, 0, s_oam.Length);
        s_watching = k;
    }

    private static void AncillaDrawn(int k)
    {
        if (s_watching != k)
            return;
        s_watching = -1;
        if (AncillaTable.At(k) is not { } a || a.ActiveLook == null && !a.IsScaled)
            return;
        int start = Triforge.ZeldaGame.Oam.oam_buf;
        int priority = Hide(start, start + 0x200, s_oam);
        int mark = GraphicsRegistry.Instance.QueueMark;
        Draw(a, a.ActiveLook ?? s_asIs, priority);
        if (a.IsScaled)
            ScaleDrawn(a, mark);
    }

    /// <summary>One OAM entry the game drew of the actor being drawn: its place on the screen, char, attributes, size.</summary>
    internal readonly record struct Piece(int X, int Y, int Char, int Attr, int Size);

    /// <summary>The pieces the game drew of the actor whose look is drawn now (for <see cref="Recolor"/>).</summary>
    internal static readonly System.Collections.Generic.List<Piece> Pieces = new();

    // The OAM entries of [from, to) hidden (those that changed from `before` when given); the priority of the first.
    private static int Hide(int from, int to, byte[] before)
    {
        Pieces.Clear();
        int priority = -1;
        int end = Math.Min(to, g_ram.Length - 3);
        for (int at = from; at < end; at += 4)
        {
            if (before != null)
            {
                int i = at - from;
                if (g_ram[at] == before[i] && g_ram[at + 1] == before[i + 1] && g_ram[at + 2] == before[i + 2] && g_ram[at + 3] == before[i + 3])
                    continue;
            }
            if (g_ram[at + 1] == 0xf0)
                continue;
            if (priority < 0)
                priority = g_ram[at + 3] >> 4 & 3;
            if (at >= Triforge.ZeldaGame.Oam.oam_buf && at < Triforge.ZeldaGame.Oam.oam_buf + 0x200)
            {
                int ext = g_ram[0xa20 + ((at - Triforge.ZeldaGame.Oam.oam_buf) >> 2)];
                int x = g_ram[at] | (ext & 1) << 8, y = g_ram[at + 1];
                Pieces.Add(new Piece(Triforge.ZeldaGame.Oam.ShownX((at - Triforge.ZeldaGame.Oam.oam_buf) >> 2, x), y >= 0xe0 ? y - 256 : y, g_ram[at + 2] | (g_ram[at + 3] & 1) << 8, g_ram[at + 3], (ext & 2) != 0 ? 16 : 8));
            }
            g_ram[at + 1] = 0xf0;
        }
        return priority < 0 ? 2 : priority;
    }

    private static void Draw(Actor a, ILook look, int priority)
    {
        try { look.Draw(a, priority); }
        catch (Exception ex)
        {
            ModLog.Error(null, $"api: look {look.GetType().Name} of {a}: taken away, the game's picture instead", ex);
            if (a.Look == look)
                a.Look = null;
            else if (a.Type?.Look == look)
                a.Type.Look = null;
        }
    }
}
