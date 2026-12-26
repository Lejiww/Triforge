using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Presentation.Ui;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// Drawing mods' pictures in the game's picture, next to the game's sprites (no limit of 128 sprites, of 32 per
// line or of video memory). What is drawn lasts one game frame: draw again every frame.
public sealed partial class GraphicsRegistry
{
    private Ppu Ppu => ZeldaRtl.Env.ppu;
    private ModImage s_shadow;
    private readonly System.Collections.Generic.List<(int depth, int seq, Ppu.ExtObj obj)> s_queue = new();

    /// <summary>
    /// Draws a frame of a picture with its top left corner at a world position. Priority 0-3 like the game's
    /// sprites (2: in front of most scenery, 3: in front of everything, 0-1: behind some walls and roofs).
    /// </summary>
    public void DrawWorld(ModImage image, int frame, int x, int y, int priority = 2, bool flipX = false,
                                 bool flipY = false, bool flash = false)
    {
        DrawScreen(image, frame, x - BG2HOFS_copy2, y - BG2VOFS_copy2, priority, flipX, flipY, flash);
    }

    /// <summary>
    /// The game's OAM pieces of one actor drawn again (a look: <see cref="Triforge.Api.LookRunner.Pieces"/>), in
    /// the game's order: all at the actor's depth (the lowest piece's bottom), the first OAM entry in front of the
    /// next ones, as the PPU shows them (each piece put in by its own bottom, a boss's overlapping rings would mix
    /// their halves).
    /// </summary>
    /// <summary>
    /// Inside a look's drawing (<see cref="ILook"/>): the game's own picture of the actor, as the game drew it this
    /// frame (its pieces, hidden for the look), drawn again (a look that adds to the game's picture instead of
    /// replacing it).
    /// </summary>
    public void DrawGamePicture() =>
        DrawPieces(LookRunner.Pieces, p => SpriteChars(p.Char, p.Size, p.Attr >> 1 & 7));

    internal void DrawPieces(System.Collections.Generic.IReadOnlyList<Triforge.Api.LookRunner.Piece> pieces, System.Func<Triforge.Api.LookRunner.Piece, ModImage> image)
    {
        int depth = int.MinValue;
        foreach (var p in pieces)
            depth = System.Math.Max(depth, p.Y + p.Size);
        for (int i = pieces.Count - 1; i >= 0; i--)   // queued last = in front among the same depth
        {
            var p = pieces[i];
            var img = image(p);
            if (img != null)
                Queue(img, 0, p.X, p.Y, p.Attr >> 4 & 3, (p.Attr & 0x40) != 0, (p.Attr & 0x80) != 0, false, depth);
        }
    }

    /// <summary>Same as <see cref="DrawWorld"/> with a position on the screen (0, 0 = top left of the game's view).</summary>
    public void DrawScreen(ModImage image, int frame, int x, int y, int priority = 2, bool flipX = false,
                                  bool flipY = false, bool flash = false)
    {
        if (image == null)
            return;
        Queue(image, frame, x, y, priority, flipX, flipY, flash, y + image.FrameHeight);
    }

    /// <summary>A picture on the screen in front of everything the game draws there but its HUD (an event's picture).</summary>
    public void DrawScreenInFront(ModImage image, int x, int y)
    {
        if (image == null)
            return;
        Queue(image, 0, x, y, 3, false, false, false, int.MaxValue - 1, front: true);
    }

    /// <summary>
    /// Same as <see cref="DrawWorld"/>, in front of the game's own sprites (Link included) where both
    /// overlap, as a post Link stands behind; among the mods' pictures the order by their foot stays.
    /// </summary>
    public void DrawWorldInFront(ModImage image, int frame, int x, int y, int priority = 2, bool flipX = false,
                                        bool flipY = false, bool flash = false)
    {
        if (image == null)
            return;
        int sy = y - BG2VOFS_copy2;
        Queue(image, frame, x - BG2HOFS_copy2, sy, priority, flipX, flipY, flash, sy + image.FrameHeight, front: true);
    }

    /// <summary>
    /// Same as <see cref="DrawWorld"/> for scenery standing on the ground with its foot at world
    /// <paramref name="footY"/> (default: the picture's bottom), a post, a statue, a sign: in front of the game's
    /// sprites (Link, people, enemies) whose feet are above its foot, behind those below; among the mods' pictures
    /// the order by their foot stays.
    /// </summary>
    public void DrawWorldStanding(ModImage image, int frame, int x, int y, int footY = int.MinValue, int priority = 2,
                                         bool flipX = false)
    {
        if (image == null)
            return;
        if (footY == int.MinValue)
            footY = y + image.FrameHeight;
        int sx = x - BG2HOFS_copy2, sy = y - BG2VOFS_copy2, w = image.FrameWidth, h = image.FrameHeight;
        var rects = new System.Collections.Generic.List<int>();
        // what of a game sprite at (wx, wy) (its 16 x 16 body's top left, z up) may be drawn: a generous box (its
        // head, shield, sword and feet go past its body)
        void Behind(int wx, int wy, int z)
        {
            int bx = wx - BG2HOFS_copy2 - 14, by = wy - z - BG2VOFS_copy2 - 30;
            if (bx + 44 > sx && bx < sx + w && by + 60 > sy && by < sy + h)
                rects.AddRange(new[] { bx, by, bx + 44, by + 60 });
        }
        if (link_y_coord + 16 < footY)
            Behind(link_x_coord, link_y_coord, (sbyte)link_z_coord);
        for (int k = 0; k < 16; k++)
            if (sprite_state[k] != 0 && Triforge.ZeldaGame.Sprite.Sprite_GetY(k) + 16 < footY)
                Behind(Triforge.ZeldaGame.Sprite.Sprite_GetX(k), Triforge.ZeldaGame.Sprite.Sprite_GetY(k), sprite_z[k]);
        Queue(image, frame, sx, sy, priority, flipX, false, false, footY - BG2VOFS_copy2, rects: rects.Count != 0 ? rects.ToArray() : null);
    }

    private void Queue(ModImage image, int frame, int x, int y, int priority, bool flipX, bool flipY, bool flash,
                              int depth, bool front = false, int[] rects = null, bool shadow = false)
    {
        image.FrameOrigin(frame, out int sx, out int sy);
        s_queue.Add((depth, s_queue.Count, new Ppu.ExtObj
        {
            Image = image.Pixels, SrcX = sx, SrcY = sy, Width = image.FrameWidth, Height = image.FrameHeight,
            X = x, Y = y, Priority = (byte)Math.Clamp(priority, 0, 3), HFlip = flipX, VFlip = flipY, Flash = flash,
            Front = front, FrontRects = rects, Shadow = shadow,
        }));
    }

    /// <summary>
    /// The game shows its HUD now (Link playing indoors or out, its menus and texts, the transitions, Link's death, the
    /// mirror's warp, a boss's prize; not behind the maps; the spotlight masks it as the game's own does): what a mod adds to the HUD with
    /// <see cref="DrawHud"/> is drawn while this is true, to show and hide with it.
    /// </summary>
    public bool IsHudShown => !(main_module_index == 0x0e && submodule_index is 3 or 7 or 10 && overworld_map_state is >= 1 and <= 6)   // (behind a map)
        && main_module_index is 0x06 or 0x07 or 0x08 or 0x09 or 0x0a or 0x0b or 0x0e or 0x0f or 0x10
        or 0x11 or 0x12 or 0x13 or 0x15 or 0x16;

    /// <summary>
    /// Same as <see cref="DrawScreen"/> on the HUD layer (the game's status bar and menus, which stay put when
    /// the wide camera moves the world), above everything (the HUD's tiles included). Draw it while
    /// <see cref="IsHudShown"/> for a part of the game's HUD. The player can move it (the options' Move the HUD): a picture on
    /// a part of the game's HUD goes with it, the others are a part of their own under the mod's name (or the one it gives:
    /// <see cref="HudDrawings.AddPart"/>).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]   // (whose code calls is asked)
    public void DrawHud(ModImage image, int frame, int x, int y)
    {
        if (image == null)
            return;
        image.FrameOrigin(frame, out int sx, out int sy);
        s_queue.Add((int.MaxValue, s_queue.Count, new Ppu.ExtObj
        {
            Image = image.Pixels, SrcX = sx, SrcY = sy, Width = image.FrameWidth, Height = image.FrameHeight,
            X = x, Y = y, Screen = true,   // drawn into the game's HUD layer (BG3): its effects, windows and fades
            Of = Modding.ModLoader.OwnerOf(Assembly.GetCallingAssembly())?.Id,
            Priority = 3,
        }));
    }

    // ---- Backdrop: behind every layer of the game ----

    private readonly System.Collections.Generic.List<Ppu.ExtObj> s_back = new();

    /// <summary>
    /// Draws a frame of a picture behind everything the game draws, at a position on the screen (0, 0 = top left
    /// of the game's view): it shows wherever the game shows its backdrop color (nothing of its layers there), e.g.
    /// a sky, or under a room or an area made without floor. Pictures drawn later this frame are in front.
    /// </summary>
    public void DrawBackdrop(ModImage image, int frame, int x, int y, bool flipX = false, bool flipY = false)
    {
        if (image == null)
            return;
        image.FrameOrigin(frame, out int sx, out int sy);
        s_back.Add(new Ppu.ExtObj
        {
            Image = image.Pixels, SrcX = sx, SrcY = sy, Width = image.FrameWidth, Height = image.FrameHeight,
            X = x, Y = y, HFlip = flipX, VFlip = flipY,
        });
    }

    private byte s_hidden;

    /// <summary>
    /// Hides some of the game's layers this frame (their tiles still make walls, water... as before): the game's
    /// background (BG2: the overworld's ground, a room's floor and walls) and foreground (BG1: roofs, trees' tops, a
    /// room's upper layer), to show the backdrop pictures or a picture of the mod's own instead.
    /// </summary>
    public void HideGameLayers(bool background, bool foreground) =>
        s_hidden |= (byte)((background ? 2 : 0) | (foreground ? 1 : 0));

    /// <summary>Same as <see cref="DrawBackdrop"/> at a world position (it scrolls with the view).</summary>
    public void DrawBackdropWorld(ModImage image, int frame, int x, int y) =>
        DrawBackdrop(image, frame, x - BG2HOFS_copy2, y - BG2VOFS_copy2);

    /// <summary>
    /// Fills the whole view's backdrop with a frame of a picture repeated, shifted by (offsetX, offsetY): e.g. a
    /// sky moving at half the camera's speed for depth (offsetX = -Game.Camera.X / 2).
    /// </summary>
    public void DrawBackdropTiled(ModImage image, int frame, int offsetX, int offsetY)
    {
        if (image == null)
            return;
        int w = image.FrameWidth, h = image.FrameHeight;
        int left = -Ppu.kPpuExtraLeftRight, right = 256 + Ppu.kPpuExtraLeftRight;
        int x0 = left + (((offsetX - left) % w) + w) % w - w, y0 = ((offsetY % h) + h) % h - h;
        for (int y = y0; y < 240; y += h)
            for (int x = x0; x < right; x += w)
                DrawBackdrop(image, frame, x, y);
    }

    /// <summary>A small round shadow centerd on a world position.</summary>
    public void DrawShadow(int x, int y)
    {
        s_shadow ??= MakeShadow();
        Queue(s_shadow, 0, x - 6 - BG2HOFS_copy2, y - 2 - BG2VOFS_copy2, 2, false, false, false, int.MinValue);   // behind all
    }

    // A sprite's shadow, the game's own, at a world position: behind every picture.
    internal void DrawGameShadow(ModImage image, int x, int y, int priority) =>
        Queue(image, 0, x - BG2HOFS_copy2, y - BG2VOFS_copy2, priority, false, false, false, int.MinValue, shadow: true);

    private ModImage MakeShadow()
    {
        var px = new uint[12 * 5];
        for (int y = 0; y < 5; y++)
            for (int x = 0; x < 12; x++)
            {
                double dx = (x - 5.5) / 6, dy = (y - 2) / 2.5;
                if (dx * dx + dy * dy <= 1)
                    px[y * 12 + x] = 0xff282828;
            }
        return new ModImage(12, 5, px);
    }

    /// <summary>Where the pictures drawn from now on start in this frame's queue (<see cref="ScaleSince"/>).</summary>
    internal int QueueMark => s_queue.Count;

    private readonly System.Collections.Generic.Dictionary<(Ppu.ExtImage, int, int, int, int, int, int), Ppu.ExtImage> s_scaled = new();

    /// <summary>
    /// The pictures queued since <paramref name="mark"/> drawn <paramref name="scale"/> times their size around a
    /// point of the screen (an actor's feet): each piece's place from that point and its size scaled, nearest pixels.
    /// </summary>
    internal void ScaleSince(int mark, double scale, int anchorX, int anchorY)
    {
        for (int i = mark; i < s_queue.Count; i++)
        {
            var (depth, seq, o) = s_queue[i];
            int x0 = anchorX + (int)Math.Floor((o.X - anchorX) * scale), y0 = anchorY + (int)Math.Floor((o.Y - anchorY) * scale);
            int x1 = anchorX + (int)Math.Floor((o.X + o.Width - anchorX) * scale), y1 = anchorY + (int)Math.Floor((o.Y + o.Height - anchorY) * scale);
            int w = Math.Max(1, x1 - x0), h = Math.Max(1, y1 - y0);
            var k = (o.Image, o.SrcX, o.SrcY, o.Width, o.Height, w, h);
            if (!s_scaled.TryGetValue(k, out var img))
            {
                if (s_scaled.Count > 1024)
                    s_scaled.Clear();
                var px = new ushort[w * h];
                for (int y = 0; y < h; y++)
                {
                    int sy = o.SrcY + Math.Min(o.Height - 1, y * o.Height / h);
                    for (int x = 0; x < w; x++)
                        px[y * w + x] = o.Image.Pixels[sy * o.Image.Width + o.SrcX + Math.Min(o.Width - 1, x * o.Width / w)];
                }
                s_scaled[k] = img = new Ppu.ExtImage(w, h, px);
            }
            o.Image = img;
            o.SrcX = o.SrcY = 0;
            o.Width = w;
            o.Height = h;
            o.X = x0;
            o.Y = y0;
            s_queue[i] = (depth == int.MaxValue || depth == int.MinValue ? depth : anchorY + (int)Math.Round((depth - anchorY) * scale), seq, o);
        }
    }

    // Front to back: what is lower on the screen is in front (drawn first wins in the sprite line buffer).
    // Shadows behind everything, then the lowest on the screen first, then the last drawn first.
    internal void SortForDrawing()
    {
        s_queue.Sort((a, b) => a.depth != b.depth ? b.depth.CompareTo(a.depth) : b.seq.CompareTo(a.seq));
        var list = Ppu.extObjs;
        list.Clear();
        var hud = Ppu.hudObjs;
        hud.Clear();
        foreach (var q in s_queue)
            (q.obj.Screen ? hud : list).Add(q.obj);   // the HUD's pictures go into the game's HUD layer (BG3)
        HudPlaces.See(CollectionsMarshal.AsSpan(hud), IsHudShown);
        // The backdrop's list is front to back too: the last drawn first.
        var back = Ppu.backObjs;
        back.Clear();
        for (int i = s_back.Count - 1; i >= 0; i--)
            back.Add(s_back[i]);
        Ppu.extHiddenLayers = s_hidden;
        TileRegistry.Instance.ForDrawing(Ppu);
        GameMap.Instance.ForDrawing(Ppu);
    }

    internal void BeginFrame()
    {
        s_queue.Clear();
        s_back.Clear();
        s_hidden = 0;
    }
}
