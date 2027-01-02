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
        DrawScreen(image, frame, x - Triforge.ZeldaGame.FarObjects.ViewX, y - Triforge.ZeldaGame.FarObjects.ViewY, priority, flipX, flipY, flash);
    }

    /// <summary>
    /// Inside a look's drawing (<see cref="ILook"/>): the game's own picture of the actor, as the game drew it this
    /// frame (its pieces, hidden for the look), drawn again (a look that adds to the game's picture instead of
    /// replacing it).
    /// </summary>
    public void DrawGamePicture() => DrawPieces(LookRunner.Pieces, PieceImage);

    // Capture the actor's own decoded pixels, never the camera/background, and maintain OAM order.
    // Compose only if all body pieces have the same priority and blend mode. Other actors and
    // differently layered pieces retain the original rendering path.
    internal void DrawCapturedGamePicture()
    {
        var pieces=LookRunner.Pieces;
        static bool Shadow(LookRunner.Piece p)=>p.Char is 0x6c or 0x38 && (p.Attr&0x0e)==0x08;
        var body=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(pieces,p=>!Shadow(p)));
        if(body.Length<2 || System.Linq.Enumerable.Any(body,p=>(p.Attr&0x38)!=(body[0].Attr&0x38)))
        { DrawGamePicture(); return; }
        int left=System.Linq.Enumerable.Min(body,p=>p.X),top=System.Linq.Enumerable.Min(body,p=>p.Y);
        int right=System.Linq.Enumerable.Max(body,p=>p.X+p.Size),bottom=System.Linq.Enumerable.Max(body,p=>p.Y+p.Size);
        if(right-left>256||bottom-top>256){DrawGamePicture();return;}
        var recipe=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Reverse(body),p=>
            (PieceImage(p),0,0,p.Size,p.Size,p.X-left,p.Y-top,(p.Attr&0x40)!=0,(p.Attr&0x80)!=0)));
        // Cache the surface by its actual decoded graphics and relative arrangement, not map coordinates.
        string key=string.Join(";",System.Linq.Enumerable.Select(System.Linq.Enumerable.Reverse(body),p=>
            $"{CharsKey(p.Char,p.Size,p.Attr>>1&7)}:{p.X-left}:{p.Y-top}:{p.Attr&0xc0}"));
        if(!_captured.TryGetValue(key,out var image))
        {
            if(_captured.Count>=256)_captured.Clear();
            _captured[key]=image=ModImage.Compose(right-left,bottom-top,recipe);
        }
        DrawPieces(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(pieces,Shadow)),PieceImage);
        Queue(image,0,left,top,body[0].Attr>>4&3,false,false,false,bottom,blended:(body[0].Attr&8)!=0);
    }
    private readonly System.Collections.Generic.Dictionary<string,ModImage> _captured=new();

    // One pivot for the entire native projectile, so its two tiles cannot separate as it turns.
    internal void DrawGamePictureTurned(double angle)
    {
        var pieces = LookRunner.Pieces;
        if (pieces.Count == 0) return;
        if (Math.Abs(Math.IEEERemainder(angle, 360)) < 0.001) { DrawGamePicture(); return; }
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        foreach (var p in pieces)
        {
            left = Math.Min(left, p.X); top = Math.Min(top, p.Y);
            right = Math.Max(right, p.X + p.Size); bottom = Math.Max(bottom, p.Y + p.Size);
        }
        double cx = (left + right) / 2.0, cy = (top + bottom) / 2.0;
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            var p = pieces[i];
            DrawScreen(PieceImage(p), 0, p.X, p.Y, new PictureStyle
            {
                Angle = angle, PivotX = cx - p.X, PivotY = cy - p.Y, FootY = bottom - p.Y,
                Priority = p.Attr >> 4 & 3, FlipX = (p.Attr & 0x40) != 0, FlipY = (p.Attr & 0x80) != 0,
                Blended = (p.Attr & 8) != 0,
            });
        }
    }

    // a piece's picture, made once for the same graphics in the same colors
    private readonly System.Collections.Generic.Dictionary<ulong, ModImage> _pieces = new();
    private ModImage PieceImage(LookRunner.Piece p)
    {
        ulong key = CharsKey(p.Char, p.Size, p.Attr >> 1 & 7);
        if (_pieces.TryGetValue(key, out var img))
            return img;
        if (_pieces.Count > 512)
            _pieces.Clear();
        return _pieces[key] = SpriteChars(p.Char, p.Size, p.Attr >> 1 & 7);
    }

    /// <summary>
    /// Inside a look's drawing: the squares the game made its picture of the actor with this frame, the first in front of the next ones.
    /// Empty anywhere else.
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<GamePiece> GamePieces =>
        System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(LookRunner.Pieces, p => new GamePiece(p)));

    /// <summary>
    /// Inside a look's drawing: the game's picture of the actor with its pieces changed: each goes through <paramref name="change"/>, which gives
    /// it back as it is, moved, turned, in other colors (<c>piece with { X = piece.X + 8 }</c>), or null to leave it out (a shadow, a weapon).
    /// </summary>
    public void DrawGamePicture(System.Func<GamePiece, GamePiece?> change) =>
        DrawPieces(LookRunner.Changed(change), PieceImage);

    // OAM pieces drawn in the game's order: all at the actor's depth (the lowest piece's bottom), the first OAM entry in front of the
    // next ones, as the PPU shows them (each piece put in by its own bottom, a boss's overlapping rings would mix their halves).
    internal void DrawPieces(System.Collections.Generic.IReadOnlyList<Triforge.Api.LookRunner.Piece> pieces, System.Func<Triforge.Api.LookRunner.Piece, ModImage> image)
    {
        int depth = int.MinValue;
        foreach (var p in pieces)
            depth = System.Math.Max(depth, p.Y + p.Size);
        for (int i = pieces.Count - 1; i >= 0; i--)   // queued last = in front among the same depth
        {
            var p = pieces[i];
            var img = image(p);
            if (img != null)   // (the common shadow stays one for the HD shadows: none is added under it)
                Queue(img, 0, p.X, p.Y, p.Attr >> 4 & 3, (p.Attr & 0x40) != 0, (p.Attr & 0x80) != 0, false, depth, shadow: p.Char is 0x6c or 0x38 && (p.Attr & 0x0e) == 0x08, blended: (p.Attr & 8) != 0);
        }
    }

    /// <summary>Same as <see cref="DrawWorld(ModImage, int, int, int, int, bool, bool, bool)"/> with a position on the screen (0, 0 = top left of the game's view).</summary>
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
    /// A window in front of everything, as <see cref="DrawScreenInFront"/>: a part of a picture (width x height pixels from srcX,
    /// srcY) at a position on the screen. In the pictures the game's motion smoothing adds between two frames the window goes with
    /// the ground, and what is seen in it stays still as a <see cref="DrawBackdropStill"/> does: give the picture some 48 pixels
    /// more on each side of the part, for that.
    /// </summary>
    public void DrawWindowInFront(ModImage image, int srcX, int srcY, int width, int height, int x, int y)
    {
        if (image == null)
            return;
        if (width < 1 || height < 1 || srcX < 0 || srcY < 0 || srcX + width > image.Width || srcY + height > image.Height)
            throw new ArgumentOutOfRangeException(nameof(width), "the part of the picture is not inside of it");
        s_queue.Add((int.MaxValue - 1, s_queue.Count, new Ppu.ExtObj
        {
            Image = image.Pixels, SrcX = srcX, SrcY = srcY, Width = width, Height = height, X = x, Y = y, Priority = 3, Front = true, Window = true,
        }));
    }

    /// <summary>
    /// Same as <see cref="DrawWorld(ModImage, int, int, int, int, bool, bool, bool)"/>, in front of the game's own sprites (Link included) where both
    /// overlap, as a post Link stands behind; among the mods' pictures the order by their foot stays.
    /// </summary>
    public void DrawWorldInFront(ModImage image, int frame, int x, int y, int priority = 2, bool flipX = false,
                                        bool flipY = false, bool flash = false)
    {
        if (image == null)
            return;
        int sy = y - Triforge.ZeldaGame.FarObjects.ViewY;
        Queue(image, frame, x - Triforge.ZeldaGame.FarObjects.ViewX, sy, priority, flipX, flipY, flash, sy + image.FrameHeight, front: true);
    }

    /// <summary>
    /// Same as <see cref="DrawWorld(ModImage, int, int, int, int, bool, bool, bool)"/> for scenery standing on the ground with its foot at world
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
        int sx = x - Triforge.ZeldaGame.FarObjects.ViewX, sy = y - Triforge.ZeldaGame.FarObjects.ViewY;
        Queue(image, frame, sx, sy, priority, flipX, false, false, footY - Triforge.ZeldaGame.FarObjects.ViewY,
            rects: SpritesBehind(sx, sy, image.FrameWidth, image.FrameHeight, footY));
    }

    // Where a picture at that place of the screen, standing at world `footY`, is in front of the game's sprites: those whose feet are above it. Null: none.
    private static int[] SpritesBehind(int sx, int sy, int w, int h, int footY)
    {
        var rects = new System.Collections.Generic.List<int>();
        // what of a game sprite at (wx, wy) (its 16 x 16 body's top left, z up) may be drawn: a generous box (its
        // head, shield, sword and feet go past its body)
        void Behind(int wx, int wy, int z)
        {
            int bx = wx - Triforge.ZeldaGame.FarObjects.ViewX - 14, by = wy - z - Triforge.ZeldaGame.FarObjects.ViewY - 30;
            if (bx + 44 > sx && bx < sx + w && by + 60 > sy && by < sy + h)
                rects.AddRange(new[] { bx, by, bx + 44, by + 60 });
        }
        // (Link's place is his head's top, 8 above that of a sprite: his feet are 24 below it, as the game counts them, Sprite_IsBelowLink)
        if (link_y_coord + ZeldaRtl.WalkOffsetY + 24 < footY)
            Behind(link_x_coord + ZeldaRtl.WalkOffsetX, link_y_coord + ZeldaRtl.WalkOffsetY, (sbyte)link_z_coord);
        if (FollowerPlace.Now is { } follower && follower.Y + 24 < footY)
            Behind(follower.X, follower.Y, 0);
        for (int k = 0; k < 16; k++)
            if (sprite_state[k] != 0 && Triforge.ZeldaGame.Sprite.Sprite_GetY(k) + 16 < footY)
                Behind(Triforge.ZeldaGame.Sprite.Sprite_GetX(k), Triforge.ZeldaGame.Sprite.Sprite_GetY(k), sprite_z[k]);
        if (rects.Count == 0) return null;
        // Link in front of it, somebody else behind it: those boxes are wide, his body (and what he holds up) is left out of them
        int lx = link_x_coord + ZeldaRtl.WalkOffsetX - Triforge.ZeldaGame.FarObjects.ViewX - 4;
        int ly = link_y_coord + ZeldaRtl.WalkOffsetY - (sbyte)link_z_coord - Triforge.ZeldaGame.FarObjects.ViewY - 2;
        if (link_y_coord + ZeldaRtl.WalkOffsetY + 24 < footY) return rects.ToArray();
        int top = ly;
        for (int k = 0; k < 10; k++) if (ancilla_type[k] == 0x22) top = ly - 16;   // (a gift over his head)
        var cut = new System.Collections.Generic.List<int>();
        void Keep(int x0, int y0, int x1, int y1) { if (x1 > x0 && y1 > y0) cut.AddRange(new[] { x0, y0, x1, y1 }); }
        for (int i = 0; i < rects.Count; i += 4)
        {
            int x0 = rects[i], y0 = rects[i + 1], x1 = rects[i + 2], y1 = rects[i + 3];
            int a = Math.Max(y0, top), b = Math.Min(y1, ly + 28);
            if (a >= b || lx >= x1 || lx + 24 <= x0) { Keep(x0, y0, x1, y1); continue; }
            Keep(x0, y0, x1, a);
            Keep(x0, b, x1, y1);
            Keep(x0, a, lx, b);
            Keep(lx + 24, a, x1, b);
        }
        return cut.Count != 0 ? cut.ToArray() : null;
    }

    private void Queue(ModImage image, int frame, int x, int y, int priority, bool flipX, bool flipY, bool flash,
                              int depth, bool front = false, int[] rects = null, bool shadow = false, bool? blended = null)
    {
        image.FrameOrigin(frame, out int sx, out int sy);
        s_queue.Add((depth, s_queue.Count, new Ppu.ExtObj
        {
            Image = image.Pixels, SrcX = sx, SrcY = sy, Width = image.FrameWidth, Height = image.FrameHeight,
            X = x, Y = y, Priority = (byte)Math.Clamp(priority, 0, 3), HFlip = flipX, VFlip = flipY, Flash = flash,
            Front = front, FrontRects = rects, Shadow = shadow, Blended = blended ?? LookRunner.Blended, PassageSlotPlusOne = ItemOrigin.RunningSprite+1,
        }));
    }

    // Link's body in a mod's picture: among the game's sprites, where his body's entry is.
    internal void DrawAtEntry(ModImage image, int x, int y, int entry, byte priority, bool blended)
    {
        x -= Triforge.ZeldaGame.FarObjects.ViewX;
        y -= Triforge.ZeldaGame.FarObjects.ViewY;
        s_queue.Add((y + image.FrameHeight, s_queue.Count, new Ppu.ExtObj
        {
            Image = image.Pixels, Width = image.FrameWidth, Height = image.FrameHeight, X = x, Y = y, Priority = priority, EntryPlusOne = entry + 1, Blended = blended,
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
    /// Same as <see cref="DrawScreen(ModImage, int, int, int, int, bool, bool, bool)"/> on the HUD layer (the game's status bar and menus, which stay put when
    /// the wide camera moves the world), above everything (the HUD's tiles included). Draw it while
    /// <see cref="IsHudShown"/> for a part of the game's HUD. The player can move it (the options' Move the HUD): a picture on
    /// a part of the game's HUD goes with it (out of the picture too, when that HUD is on a panel beside the game), the others
    /// are a part of their own under the mod's name (or the one it gives: <see cref="HudDrawings.AddPart"/>).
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

    /// <summary>
    /// Same as <see cref="DrawHud"/>, over the whole width of the picture: beside the HUD too, where a wide screen shows more than the
    /// game's 256 pixels. (0, 0) is the HUD's top left, so the left side is below 0 and the right one from 256 on; how much there is
    /// tells <see cref="HudSide"/>. Above everything, the HUD included, in the game's colors whatever the time of day. The player's
    /// Move the HUD leaves it where it is.
    /// <code>
    /// Game.Graphics.DrawBesideHud(ModImage.Load("clock.png"), 0, -Game.Graphics.HudSide + 8, 16);   // the picture's left edge
    /// </code>
    /// </summary>
    public void DrawBesideHud(ModImage image, int frame, int x, int y)
    {
        if (image == null)
            return;
        image.FrameOrigin(frame, out int sx, out int sy);
        s_queue.Add((int.MaxValue, s_queue.Count, new Ppu.ExtObj
        {
            Image = image.Pixels, SrcX = sx, SrcY = sy, Width = image.FrameWidth, Height = image.FrameHeight,
            X = x, Y = y, Screen = true, Top = true, Priority = 3,
        }));
    }

    /// <summary>
    /// All the pictures <paramref name="draw"/> draws are for one player: they show in that player's own picture, their part of a split screen or their own device's,
    /// and not in another one's. For <see cref="DrawHud"/>, <see cref="DrawBesideHud"/> and every drawing in the world or on the screen of these here, not for the backdrop and the
    /// tiles. In one picture for everybody (<see cref="GamePlayers.InOnePicture"/>, <see cref="GamePlayers.ShareOnePicture"/>, a map) all see them: leave out there what is not for all.
    /// What a mod draws at the window's size asks <see cref="GamePlayers.Viewer"/>.
    /// <code>
    /// var sign = ModImage.Load("sign.png");
    /// Game.Events.Frame.Ended.Subscribe(_ =&gt;
    /// {
    ///     foreach (var player in Game.Players.Links)
    ///         if (player.IsSpectator)
    ///             Game.Graphics.DrawFor(player, () =&gt; Game.Graphics.DrawHud(sign, 0, 128 - sign.Width / 2, 190));   // who watches has it, the others not
    /// });
    /// </code>
    /// </summary>
    public void DrawFor(LinkPlayer player, Action draw)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(draw);
        int from = s_queue.Count;
        try { draw(); }
        finally
        {
            for (int i = from; i < s_queue.Count; i++)
                if (s_queue[i] is var (depth, seq, o) && o.Viewer == 0)   // (one inside another: the inner one's)
                {
                    o.Viewer = (byte)(player.Index + 1);
                    s_queue[i] = (depth, seq, o);
                }
        }
    }

    /// <summary>The pixels the picture has on each side of the HUD's 256 (0: the console's own picture).</summary>
    public int HudSide => Ppu.extraLeftRight;

    /// <summary>
    /// The game's picture as last drawn, before the night, the HD effects and what mods draw at the window's size are put on it: its
    /// colors, pixel by pixel, to match a drawing to them. Null before the first one. It is a copy: ask for it when needed, not each frame.
    /// </summary>
    public ScreenCopy ReadGamePicture()
    {
        if (Ppu.LastPicture(out int width, out int height, out int scale) is not { } pixels)
            return null;
        return new ScreenCopy(width, height, scale, pixels);
    }

    /// <summary>
    /// The next picture of the window, finished: with the night, the HD effects, the HUD and all the mods draw. <paramref name="then"/>
    /// gets it once it is drawn, outside of the game's frames: keep it, save it, draw with it, and leave the game itself as it is.
    /// </summary>
    public void ReadWindow(Action<ScreenCopy> then)
    {
        ArgumentNullException.ThrowIfNull(then);
        Triforge.Presentation.WindowPicture.Wanted += (width, height, pixels) =>
        {
            try { then(new ScreenCopy(width, height, 1, pixels)); }
            catch (Exception ex) { Game.Log.Error("Game.Graphics.ReadWindow", ex.Message, ex.ToString()); }
        };
    }

    // ---- Backdrop: behind every layer of the game ----

    private readonly System.Collections.Generic.List<Ppu.ExtObj> s_back = new();

    /// <summary>
    /// Draws a frame of a picture behind everything the game draws, at a position on the screen (0, 0 = top left
    /// of the game's view): it shows wherever the game shows its backdrop color (nothing of its layers there), e.g.
    /// a sky, or under a room or an area made without floor. Pictures drawn later this frame are in front.
    /// </summary>
    public void DrawBackdrop(ModImage image, int frame, int x, int y, bool flipX = false, bool flipY = false) =>
        Behind(image, frame, x, y, flipX, flipY, world: false);

    /// <summary>
    /// Same as <see cref="DrawBackdrop"/>, and it stays at its place on the screen in the pictures the game's motion smoothing adds
    /// between two frames too, while the room and the wide camera move over it: what is very far away (the land under a tower,
    /// a sky). <see cref="DrawBackdrop"/> moves with the wide camera in them and trembles by a pixel or two.
    /// </summary>
    public void DrawBackdropStill(ModImage image, int frame, int x, int y, bool flipX = false, bool flipY = false) =>
        Behind(image, frame, x, y, flipX, flipY, world: false, still: true);

    private void Behind(ModImage image, int frame, int x, int y, bool flipX, bool flipY, bool world, bool still = false)
    {
        if (image == null)
            return;
        image.FrameOrigin(frame, out int sx, out int sy);
        s_back.Add(new Ppu.ExtObj
        {
            Image = image.Pixels, SrcX = sx, SrcY = sy, Width = image.FrameWidth, Height = image.FrameHeight,
            X = x, Y = y, HFlip = flipX, VFlip = flipY, World = world, Still = still,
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

    /// <summary>
    /// Same as <see cref="DrawBackdrop"/> at a world position: it goes with the ground, in the pictures the game's motion smoothing
    /// adds between two frames too (a floor, a pit's bottom, the sea under a bridge).
    /// </summary>
    public void DrawBackdropWorld(ModImage image, int frame, int x, int y, bool flipX = false, bool flipY = false) =>
        Behind(image, frame, x - Triforge.ZeldaGame.FarObjects.ViewX, y - Triforge.ZeldaGame.FarObjects.ViewY, flipX, flipY, world: true);

    /// <summary>
    /// Fills the whole view's backdrop with a frame of a picture repeated, shifted by (offsetX, offsetY): e.g. a
    /// sky moving at half the camera's speed for depth (offsetX = -Game.Camera.X / 2).
    /// </summary>
    public void DrawBackdropTiled(ModImage image, int frame, int offsetX, int offsetY)
    {
        if (image == null)
            return;
        int w = image.FrameWidth, h = image.FrameHeight;
        var ppu = ZeldaRtl.Env.ppu;
        int left = -ppu.roomSide, right = 256 + ppu.roomSide, bottom = ppu.roomLines, top = -ppu.moreRows;
        int x0 = left + (((offsetX - left) % w) + w) % w - w, y0 = top + (((offsetY - top) % h) + h) % h - h;
        for (int y = y0; y < bottom; y += h)
            for (int x = x0; x < right; x += w)
                DrawBackdrop(image, frame, x, y);
    }

    /// <summary>A small round shadow centerd on a world position.</summary>
    public void DrawShadow(int x, int y)
    {
        s_shadow ??= MakeShadow();
        Queue(s_shadow, 0, x - 6 - Triforge.ZeldaGame.FarObjects.ViewX, y - 2 - Triforge.ZeldaGame.FarObjects.ViewY, 2, false, false, false, int.MinValue);   // behind all
    }

    // A sprite's shadow, the game's own, at a world position: behind every picture.
    internal void DrawGameShadow(ModImage image, int x, int y, int priority) =>
        Queue(image, 0, x - Triforge.ZeldaGame.FarObjects.ViewX, y - Triforge.ZeldaGame.FarObjects.ViewY, priority, false, false, false, int.MinValue, shadow: true);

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
    internal void DiscardSince(int mark){if(mark>=0&&mark<s_queue.Count)s_queue.RemoveRange(mark,s_queue.Count-mark);}

    private readonly System.Collections.Generic.Dictionary<(Ppu.ExtImage, int, int, int, int, int, int), Ppu.ExtImage> s_scaled = new();
    private readonly System.Collections.Generic.Dictionary<(Ppu.ExtImage, Func<uint, uint>), Ppu.ExtImage> _painted = new();
    private readonly System.Collections.Generic.Dictionary<(EntityMaterial,int),Func<uint,uint>> _materialColors = new();

    // The queue mark isolates the actor from the rest of the frame. Native OAM, a custom PNG,
    // a borrowed look and authored effects use the same material; no shared palette is mutated.
    internal void MaterialSince(int mark,EntityMaterial material,int tick)
    {
        if(material==null||material.IsNeutral)return;
        var m=material.Clean();int phase=m.Phase(tick);
        if(!_materialColors.TryGetValue((m,phase),out var color))
        {
            if(_materialColors.Count>=256)_materialColors.Clear();
            _materialColors[(m,phase)]=color=c=>m.Color(c,phase);
        }
        RecolorSince(mark,color);
        for(int i=s_queue.Count-1;i>=mark;i--)
        {
            var (depth,seq,o)=s_queue[i];
            if(o.Shadow)continue;
            if(m.Opacity==0)
            {
                o.Style=new Ppu.ExtStyle(o.Width,o.Height,0,false,System.Numerics.Vector3.One,0,0,0,1,1);
                s_queue[i]=(depth,seq,o);continue;
            }
            if(m.Opacity<100||o.Image.Alpha!=null)
                o.Style=o.Style is {} existing ? existing.WithOpacity(m.Opacity/100f)
                    : new Ppu.ExtStyle(o.Width,o.Height,m.Opacity/100f,false,System.Numerics.Vector3.One,0,0,0,1,1);
            s_queue[i]=(depth,seq,o);
        }
    }

    /// <summary>The pictures queued since <paramref name="mark"/>, each of their colors through a function (0xAABBGGRR); the game's shadows as they are.</summary>
    internal void RecolorSince(int mark, Func<uint, uint> color)
    {
        for (int i = mark; i < s_queue.Count; i++)
        {
            var (depth, seq, o) = s_queue[i];
            if (o.Shadow)
                continue;
            if (!_painted.TryGetValue((o.Image, color), out var img))
            {
                if (_painted.Count > 1024)
                    _painted.Clear();
                var made = new System.Collections.Generic.Dictionary<ushort, ushort>();
                ushort[] Paint(ushort[] from) => from == null ? null : Array.ConvertAll(from, c =>
                {
                    if ((c & 0x8000) == 0)
                        return c;
                    if (!made.TryGetValue(c, out ushort to))
                    {
                        static uint Wide(int five) => (uint)(five << 3 | five >> 2);
                        uint rgb = color(0xff000000u | Wide(c >> 10 & 31) << 16 | Wide(c >> 5 & 31) << 8 | Wide(c & 31));
                        to = rgb >> 24 == 0 ? (ushort)0 : (ushort)(0x8000 | rgb >> 3 & 31 | (rgb >> 11 & 31) << 5 | (rgb >> 19 & 31) << 10);
                        made[c] = to;
                    }
                    return to;
                });
                _painted[(o.Image, color)] = img = new Ppu.ExtImage(o.Image.Width, o.Image.Height, Paint(o.Image.Pixels), Paint(o.Image.Soft), o.Image.Alpha);
            }
            o.Image = img;
            s_queue[i] = (depth, seq, o);
        }
    }

    /// <summary>
    /// The pictures queued since <paramref name="mark"/> drawn <paramref name="scale"/> times their size around a
    /// point of the screen (an actor's feet): each piece's place from that point and its size scaled, nearest pixels.
    /// </summary>
    internal void ScaleSince(int mark, double scale, int anchorX, int anchorY)
    {
        for (int i = mark; i < s_queue.Count; i++)
        {
            var (depth, seq, o) = s_queue[i];
            if (o.Style is { } style)
            {
                // (turned or see-through: its pivot moved from the point, itself resized)
                o.Style = style.Resized(o.Width, o.Height, (float)scale);
                o.X = (int)Math.Floor(anchorX + (o.X + style.PivotX - anchorX) * scale - style.PivotX);
                o.Y = (int)Math.Floor(anchorY + (o.Y + style.PivotY - anchorY) * scale - style.PivotY);
                s_queue[i] = (anchorY + (int)Math.Round((depth - anchorY) * scale), seq, o);
                continue;
            }
            int x0 = anchorX + (int)Math.Floor((o.X - anchorX) * scale), y0 = anchorY + (int)Math.Floor((o.Y - anchorY) * scale);
            int x1 = anchorX + (int)Math.Floor((o.X + o.Width - anchorX) * scale), y1 = anchorY + (int)Math.Floor((o.Y + o.Height - anchorY) * scale);
            int w = Math.Max(1, x1 - x0), h = Math.Max(1, y1 - y0);
            var k = (o.Image, o.SrcX, o.SrcY, o.Width, o.Height, w, h);
            if (!s_scaled.TryGetValue(k, out var img))
            {
                if (s_scaled.Count > 1024)
                    s_scaled.Clear();
                var px = new ushort[w * h];
                var soft=o.Image.Soft==null?null:new ushort[w*h];
                var alpha=o.Image.Alpha==null?null:new byte[w*h];
                for (int y = 0; y < h; y++)
                {
                    int sy = o.SrcY + Math.Min(o.Height - 1, y * o.Height / h);
                    for (int x = 0; x < w; x++)
                    {
                        int src=sy*o.Image.Width+o.SrcX+Math.Min(o.Width-1,x*o.Width/w);
                        int dst=y*w+x;px[dst]=o.Image.Pixels[src];
                        if(soft!=null)soft[dst]=o.Image.Soft[src];
                        if(alpha!=null)alpha[dst]=o.Image.Alpha[src];
                    }
                }
                s_scaled[k] = img = new Ppu.ExtImage(w, h, px,soft,alpha);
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
            (q.obj.Screen && !q.obj.Top ? hud : list).Add(q.obj);   // the HUD's pictures go into the game's HUD layer (BG3)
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

    // ---- Players in different places (Engine.Play.Worlds): each place's pictures, for its own view ----

    private int _shared = -1, _sharedBack;
    private readonly System.Collections.Generic.Dictionary<Ppu, ((int depth, int seq, Ppu.ExtObj obj)[] Queue, Ppu.ExtObj[] Back)> _places = new();

    internal void PlaceBegins()
    {
        if (_shared < 0)
            (_shared, _sharedBack) = (s_queue.Count, s_back.Count);   // (what was drawn before any of them ran is everywhere)
        s_queue.RemoveRange(_shared, s_queue.Count - _shared);
        s_back.RemoveRange(_sharedBack, s_back.Count - _sharedBack);
    }

    internal void PlaceEnded(Ppu ppu) => _places[ppu] = (s_queue.ToArray(), s_back.ToArray());

    internal void PlacesEnded(Ppu here, Ppu[] others)
    {
        foreach (var ppu in others)
        {
            if (!_places.TryGetValue(ppu, out var of))
                continue;
            Array.Sort(of.Queue, (a, b) => a.depth != b.depth ? b.depth.CompareTo(a.depth) : b.seq.CompareTo(a.seq));
            ppu.extObjs.Clear();
            ppu.hudObjs.Clear();
            foreach (var q in of.Queue)
                (q.obj.Screen && !q.obj.Top ? ppu.hudObjs : ppu.extObjs).Add(q.obj);
            ppu.backObjs.Clear();
            for (int i = of.Back.Length - 1; i >= 0; i--)
                ppu.backObjs.Add(of.Back[i]);
        }
        if (_places.TryGetValue(here, out var own))
        {
            s_queue.Clear(); s_queue.AddRange(own.Queue);
            s_back.Clear(); s_back.AddRange(own.Back);
        }
        _places.Clear();
        _shared = -1;
    }

    internal void BeginFrame()
    {
        _shared = -1;
        s_queue.Clear();
        s_back.Clear();
        s_hidden = 0;
    }
}
