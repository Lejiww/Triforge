using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (several players on one computer), all in one picture: its camera stands in the middle of them all and goes back as they spread
/// out (up to twice as far, <see cref="Far"/>), and nobody walks out of it: at the edge of the largest they stop, until the others come nearer. The game's own camera follows one Link as ever; the picture is shown from the
/// common one (as another player's view is, <see cref="View"/>).
/// <list type="bullet">
/// <item>It never trembles: it stands still while they move about its middle by a few pixels, and slides to a new place (somebody comes
/// back, a door) instead of jumping there.</item>
/// <item>One whom the game carries further (a jump off a ledge, the hookshot, a moving platform) is not stopped: the picture goes with
/// them, and the others come beside them once they stand.</item>
/// <item>One who pushes against the edge for a moment while the one who holds them back does nothing: that one comes.</item>
/// </list>
/// </summary>
public static partial class Partners
{
    /// <summary>The players chose one picture for all.</summary>
    public static bool OneScreen;

    /// <summary>All of them are in one picture.</summary>
    public static bool Together => OneScreen && On;

    private const int kSide = 8, kTop = 22, kFoot = 10;   // between a Link at the edge and the picture's side; its top (the HUD), its foot
    private const int kSteady = 3;                    // pixels: how far their middle moves before the camera does
    private const int kJump = 10, kSlide = 24;        // pixels in a frame: more is a jump, made a slide of so many frames
    private const int kPushFor = 90, kIdleFor = 60;        // frames against the edge, and of the other one doing nothing

    private const int kFree = 0x10000;

    // Where a Link may stand for one picture to show him with those of that box. The picture does not go past the land nor the room: a side
    // where it is at their end already holds nobody back (the doors of a room as large as the screen are never out of reach).
    private static (int Left, int Right, int Top, int Bottom) Limits(int left, int right, int top, int bottom)
    {
        var range = RangeOfAll((left + right >> 1) - 0x78, (top + bottom >> 1) - 0x60);
        var (l, r, t, b) = range;
        double far = Farthest(range);   // (the picture as large as it can be: its size, its edges)
        int Of(int own) => (int)Math.Round(own / far);
        int wide = Of(OwnWide), high = Of(OwnHigh), side = Of(kSide), head = Of(kTop), foot = Of(kFoot);
        var (x0, x1) = Along(l, r + 256 - wide, left - side, right + 16 + side - wide, wide - 16 - side, side);
        var (y0, y1) = Along(t, b + 224 - high, top - head, bottom + 24 + foot - high, high - 24 - foot, head);
        return (x0, x1, y0, y1);

        // from..to: where the picture may begin; last, first: the furthest and the nearest it may, to show them; then the places in it, at its end and its beginning
        static (int, int) Along(int from, int to, int last, int first, int end, int begin)
        {
            (first, last) = (Math.Min(first, to), Math.Max(last, from));
            return (first <= from ? -kFree : first + begin, last >= to ? kFree : last + end);
        }
    }

    // ---- How far ----

    private const int kNear = 28, kAway = 56;          // pixels left around them: less, the picture goes back; more, it comes nearer again
    private const double kFarthest = 0.52;             // (a little less than the largest picture there is: what shows stands higher in it than its middle, LooksDown)
    private static double s_far = 1;
    private static bool s_leaves;                      // one of them is about to leave a mod's big room: nearer, for its part alone to show

    /// <summary>How far the common picture stands back for all of them to be in it (1: as near as ever; 0.52, the furthest: about twice as far).</summary>
    public static double Far => Together ? s_far : 1;
    /// <summary>The same a frame ago.</summary>
    public static double FarBefore { get; private set; } = 1;
    private static bool s_sharedFar;                   // a mod's picture for all was shown a frame ago (SharesPicture)

    private static int OwnWide => 256 + 2 * (ZeldaRtl.Env.ppu?.ownLeftRight ?? 0);
    private static int OwnHigh => 224 + (ZeldaRtl.Env.ppu?.ownBottomMax ?? 0);

    // How far it may stand where they are (as ExtZoom.FarthestHere, for the part of the place all of them are in).
    private static double Farthest((int Left, int Right, int Top, int Bottom) range, double least = kFarthest)
    {
        double x = OwnWide / (double)Math.Max(range.Right - range.Left + 256, 1), y = OwnHigh / (double)Math.Max(range.Bottom - range.Top + 224, 1);
        return Math.Clamp(player_is_indoors != 0 ? Math.Min(x, y) : Math.Max(x, y), least, 1);
    }
    internal static double FarthestForAll => Farthest(RangeOfAll(s_camX, s_camY));

    /// <summary>A frame ran: the picture stands back, or comes nearer, as they are.</summary>
    internal static void StandBack()
    {
        FarBefore = Far;
        if (!Together || !ExtZoom.ShowsWorld && main_module_index != 0x0e || main_module_index is 0x08 or 0x0a || SharesPicture && !s_sharedFar && ExtZoom.Before > 1)
            s_far = FarBefore = 1;   // (the last: a mod had its camera nearer already, the picture did not stand back)
        if (s_sharedFar && !SharesPicture)
            s_far = Math.Min(s_far, ExtZoom.Before);   // (from where the mod had its camera)
        s_sharedFar = SharesPicture;
        if (Together && SharesPicture && ExtZoom.AtOnce)
            s_far = FarBefore = Math.Min(1, Math.Max(ExtZoom.Goal, ExtZoom.FarthestHere));   // (a mod puts its camera there without a way)
        else if (Together && SharesPicture && ExtZoom.Zooms && Math.Max(ExtZoom.Goal, ExtZoom.FarthestHere) is var goal and < 1)
            s_far = Math.Max(s_far, Math.Min(goal, s_far * 1.04));   // (a mod has its camera go far away itself: no nearer than that on the way)
        else if (Together && !Apart)
            s_far = Math.Min(1, s_far * 1.04);   // (a door, the next area: all of them go through it, near again; a mod's picture for all: to the game's own camera)
        if (!Together || !Apart || !Others(-1, out int left, out int right, out int top, out int bottom))
            return;
        double least = Farthest(RangeOfAll((left + right >> 1) - 0x78, (top + bottom >> 1) - 0x60));
        double With(int around) => s_ahead >= 0 ? 1 : Math.Clamp(Math.Min(OwnWide / (right - left + 16.0 + 2 * around),
            (OwnHigh - kTop - kFoot) / (bottom - top + 24.0 + 2 * (around - kSide))), least, 1);
        double back = With(kNear), near = With(kAway);
        if (s_leaves)
            s_far = Math.Min(1, s_far * 1.03);
        else if (back < s_far)
            s_far = Math.Max(Math.Min(s_far + (back - s_far) * 0.12, With(kSide)), s_far * 0.96);   // (nobody is ever out of it)
        else if (near > s_far)
            s_far = near - s_far < 0.002 ? near : s_far + (near - s_far) * 0.035;
        s_leaves = false;
    }

    // ---- The edge ----

    private static readonly bool[] s_stopped = new bool[Most];
    private static readonly int[] s_pushed = new int[Most], s_idle = new int[Most], s_lastX = new int[Most], s_lastY = new int[Most];
    private static int s_ahead = -1;   // the one carried out of the others' reach

    // The game moves him, he does not walk: a jump off a ledge, the hookshot, a fall, a platform, a pipe (he is out of sight in it).
    private static bool Carried(int player) =>
        Of(player, 0x5D) is not (Player.kPlayerState_Ground or Player.kPlayerState_RecoilWall or Player.kPlayerState_SpinAttacking or Player.kPlayerState_Swimming
            or Player.kPlayerState_RecoilOther or Player.kPlayerState_StartDash or Player.kPlayerState_StopDash or Player.kPlayerState_PermaBunny
            or Player.kPlayerState_TempBunny or Player.kPlayerState_SpinAttackMotion) || Of(player, 0x2F5) != 0 || Of(player, 0x4B) == 12;

    /// <summary>The Link of this turn is about to move from there to where he is now: no further than the picture's edge.</summary>
    public static void KeepInPicture(int fromX, int fromY)
    {
        if (submodule_index != 0 || !Counts(Here) || Carried(Here) || !Others(Here, out int left, out int right, out int top, out int bottom))
            return;
        var may = Limits(left, right, top, bottom);
        static int Keep(int from, int to, int low, int high) => to > from ? Math.Max(from, Math.Min(to, high)) : to < from ? Math.Min(from, Math.Max(to, low)) : to;
        int x = Keep(fromX, link_x_coord, may.Left, may.Right), y = Keep(fromY, link_y_coord, may.Top, may.Bottom);
        if (x == link_x_coord && y == link_y_coord)
            return;
        (link_x_coord, link_y_coord) = ((ushort)x, (ushort)y);
        s_stopped[Here] = true;
        if (link_is_running != 0)
            Player.Link_CancelDash();
    }

    // The box around the others who stand; false: there are none.
    private static bool Others(int player, out int left, out int right, out int top, out int bottom)
    {
        (left, right, top, bottom) = (int.MaxValue, int.MinValue, int.MaxValue, int.MinValue);
        for (int i = 0; i < s_count; i++)
        {
            if (i == player || !Counts(i))
                continue;
            (left, right) = (Math.Min(left, X(i)), Math.Max(right, X(i)));
            (top, bottom) = (Math.Min(top, Y(i)), Math.Max(bottom, Y(i)));
        }
        return left <= right;
    }

    private static bool TooFar(int a, int b)
    {
        var may = Limits(X(a), X(a), Y(a), Y(a));
        return X(b) < may.Left || X(b) > may.Right || Y(b) < may.Top || Y(b) > may.Bottom;
    }

    // All their turns are over: those left behind come.
    private static void StayTogether()
    {
        for (int i = 0; i < s_count; i++)
        {
            int x = X(i), y = Y(i);
            bool acts = ((Of(i, 0xF0) & 0xC0) | (Of(i, 0xF2) & 0xF0)) != 0;   // (a button held: a sword, an item)
            s_idle[i] = x != s_lastX[i] || y != s_lastY[i] || s_stopped[i] || acts ? 0 : s_idle[i] + 1;
            s_pushed[i] = s_stopped[i] ? s_pushed[i] + 1 : 0;
            (s_lastX[i], s_lastY[i], s_stopped[i]) = (x, y, false);
        }
        bool apart = false;
        int carried = -1;
        for (int i = 0; i < s_count; i++)
        {
            if (!Counts(i))
                continue;
            if (Carried(i))
                carried = i;
            for (int j = 0; j < i; j++)
                apart |= Counts(j) && TooFar(i, j);
        }
        if (!apart)
            s_ahead = -1;
        else
        {
            if (s_ahead < 0 || s_ahead >= s_count || !Counts(s_ahead))
                s_ahead = carried >= 0 ? carried : !Counts(Here) ? -1 : Here;
            if (s_ahead < 0 || Carried(s_ahead))
                return;   // (once he stands)
            for (int i = 0; i < s_count; i++)
                if (i != s_ahead && Counts(i) && !Carried(i) && TooFar(i, s_ahead))
                    Join(i, s_ahead);
            for (int i = 0; i < s_count; i++)   // (two of them on either side of him)
                for (int j = 0; j < i; j++)
                    if (Counts(i) && Counts(j) && TooFar(i, j) && !Carried(i == s_ahead ? j : i))
                        Join(i == s_ahead ? j : i, s_ahead);
            return;
        }
        for (int i = 0; i < s_count; i++)
        {
            if (s_pushed[i] < kPushFor || !Counts(i))
                continue;
            bool Holds(int j) => j != i && Counts(j) && Limits(X(j), X(j), Y(j), Y(j)) is var may
                && (X(i) <= may.Left + 1 || X(i) >= may.Right - 1 || Y(i) <= may.Top + 1 || Y(i) >= may.Bottom - 1);
            bool all = true;
            for (int j = 0; j < s_count; j++)
                all &= !Holds(j) || s_idle[j] >= kIdleFor && !Carried(j);
            for (int j = 0; all && j < s_count; j++)
                if (Holds(j))
                    Join(j, i);
            s_pushed[i] = 0;
        }
    }

    // That one comes beside the other, as one who had fallen does.
    private static void Join(int player, int to)
    {
        int home = Turn(player);
        Player.Link_ResetProperties_C();
        ComeTo(to);
        link_direction_facing = Of(to, 0x2F);
        if (Of(to, 0x345) != 0)   // (he swims)
        {
            link_player_handler_state = Player.kPlayerState_Swimming;
            Player.Link_SetToDeepWater();
        }
        countdown_for_blink = 0x30;
        if (player == home)
            TakeCamera();
        Turn(home);
        s_idle[player] = 0;
        (s_lastX[player], s_lastY[player]) = (X(player), Y(player));
    }

    // ---- The common camera ----

    private static bool s_shows, s_wasApart;            // the last frame had the common picture; each played then
    private static int s_camX, s_camY;                  // where the camera stands, before the wide picture's own shift
    private static int s_baseX, s_baseY;                // where the picture would be without its slide
    private static int s_fromX, s_fromY, s_slide;       // what is left of a slide
    private static int s_offX, s_offY;                  // of it, in this frame's picture

    private static int WordOf(int player, int address) => Of(player, address) | Of(player, address + 1) << 8;

    // Where the camera may go for all of them: each one's part of the place together.
    private static (int Left, int Right, int Top, int Bottom) RangeOfAll(int atX, int atY)
    {
        if (OpenWorld.Active)
        {
            if (!Others(-1, out int left, out int right, out int top, out int bottom) || s_ahead >= 0)
                (left, right, top, bottom) = s_ahead >= 0 && s_ahead < s_count ? (X(s_ahead), X(s_ahead), Y(s_ahead), Y(s_ahead)) : (link_x_coord, link_x_coord, link_y_coord, link_y_coord);
            return OpenWorld.RangeFor(atX, atY, left, right, top, bottom);
        }
        bool room = player_is_indoors != 0;
        var (l, r, t, b) = (int.MaxValue, int.MinValue, int.MaxValue, int.MinValue);
        for (int i = 0; i < s_count; i++)
        {
            if (!IsShown(i))
                continue;
            int x = room ? 0x608 + (Of(i, 0xA6) >> 1) * 2 : 0x604, y = room ? 0x600 + (Of(i, 0xA7) >> 1) * 2 : 0x600, end = room ? 4 : 2;
            (l, r) = (Math.Min(l, WordOf(i, x)), Math.Max(r, WordOf(i, x + end)));
            (t, b) = (Math.Min(t, WordOf(i, y)), Math.Max(b, WordOf(i, y + end)));
        }
        return (l, Math.Max(l, r), t, Math.Max(t, b));
    }

    // The middle of those who stand; of the one carried away, while the others are not with him.
    private static (int X, int Y) Middle()
    {
        if (!Others(-1, out int left, out int right, out int top, out int bottom))
            (left, right, top, bottom) = (link_x_coord, link_x_coord, link_y_coord, link_y_coord);
        if (s_ahead >= 0 && s_ahead < s_count)
            (left, right, top, bottom) = (X(s_ahead), X(s_ahead), Y(s_ahead), Y(s_ahead));
        int x = (left + right >> 1) - 0x78, y = (top + bottom - (224 + (ZeldaRtl.Env.ppu?.ownBottomMax ?? 0) - 24) - kTop + kFoot) >> 1;
        var (l, r, t, b) = RangeOfAll(x, y);
        return (Math.Clamp(x, l, Math.Max(l, r)), Math.Clamp(y, t, Math.Max(t, b)));
    }

    // Where the picture is in the world without its slide, and its sides: the common camera's while they play, else the game's own.
    private static (int X, int Y) OwnBase(out int left, out int right, out int bottom)
    {
        // (the picture as large as the player's own: a larger one is drawn when it stands back)
        int l = 0, r = 0, b = 0;
        var at = ZeldaRtl.AsOwn(() => Base(out l, out r, out b));
        (left, right, bottom) = (l, r, b);
        return at;
    }

    private static (int X, int Y) Base(out int left, out int right, out int bottom)
    {
        if (!Apart)
        {
            ZeldaRtl.ComputeSideSpace(false, out left, out right, out bottom, out int ownX, out int ownY);
            return (BG2HOFS_copy2 + ownX, BG2VOFS_copy2 - ownY);
        }
        return BaseAt(s_camX, s_camY, out left, out right, out bottom);
    }

    // The same for a camera there, which may go wherever one of them is.
    private static (int X, int Y) BaseAt(int camX, int camY, out int left, out int right, out int bottom)
    {
        var bounds = g_ram[0x600..0x610];
        var (h, v) = (BG2HOFS_copy2, BG2VOFS_copy2);
        var all = RangeOfAll(camX, camY);
        bool room = player_is_indoors != 0;
        int x = room ? 0x608 + (quadrant_fullsize_x >> 1) * 2 : 0x604, y = room ? 0x600 + (quadrant_fullsize_y >> 1) * 2 : 0x600, end = room ? 4 : 2;
        WriteWord(x, all.Left); WriteWord(x + end, all.Right); WriteWord(y, all.Top); WriteWord(y + end, all.Bottom);
        (BG2HOFS_copy2, BG2VOFS_copy2) = ((ushort)camX, (ushort)camY);
        try
        {
            ZeldaRtl.ComputeSideSpace(false, out left, out right, out bottom, out int shiftX, out int shiftY);
            return (camX + shiftX, camY - shiftY);
        }
        finally
        {
            bounds.CopyTo(g_ram, 0x600);
            (BG2HOFS_copy2, BG2VOFS_copy2) = (h, v);
        }
    }

    // A frame ran: the camera goes on.
    private static void FollowAll()
    {
        if (!ExtZoom.ShowsWorld)
            return;   // (a map: the picture will be where it was)
        bool apart = Apart, starts = !s_shows || main_module_index is 0x08 or 0x0a;
        if (apart)
        {
            var (x, y) = Middle();
            if (s_goesInside > 0 && !starts && s_wasApart)
            {
                (s_camX, s_camY) = (s_camX + s_stepX, s_camY + s_stepY);
                (s_goesInside, s_stepX, s_stepY) = (s_goesInside - 1, 0, 0);
            }
            else
                (s_camX, s_camY) = starts || !s_wasApart && !s_held ? (x, y) : (Math.Clamp(s_camX, x - kSteady, x + kSteady), Math.Clamp(s_camY, y - kSteady, y + kSteady));
        }
        var now = OwnBase(out _, out _, out _);
        var (atX, atY) = (s_baseX + s_offX, s_baseY + s_offY);   // where the last picture was
        if (starts)
            (s_slide, s_held) = (0, false);
        else if (!apart && SharesPicture)
        {
            // A mod's picture for all: to the game's own camera, wherever the mod has it, and with it from then on.
            if (s_wasApart || s_held)
                (s_fromX, s_fromY, s_slide) = (atX - now.X, atY - now.Y, IsPastPicture(atX - now.X, atY - now.Y) ? 0 : kSlide);
            s_held = false;
        }
        else if (!apart)
        {
            // The game does something for all (a door, a lock that opens, the world after a map): the picture goes with its camera only once that one moves.
            if (s_wasApart)
            {
                // (put somewhere else at once, all of them, as a mod does it: there is no way there from the last picture)
                bool isElsewhere = IsPastPicture(atX - now.X, atY - now.Y) || Math.Abs(link_x_coord - s_lastX[Here]) > kFar || Math.Abs(link_y_coord - s_lastY[Here]) > kFar;
                (s_held, s_heldX, s_heldY) = (!isElsewhere, BG2HOFS_copy2, BG2VOFS_copy2);
                if (isElsewhere)
                    s_slide = 0;
            }
            int dx = Math.Abs((short)(BG2HOFS_copy2 - s_heldX)), dy = Math.Abs((short)(BG2VOFS_copy2 - s_heldY));
            if (s_held && (dx | dy) != 0)
            {
                s_held = false;
                Slide(dx > kFar || dy > kFar ? 0 : atX - now.X, dx > kFar || dy > kFar ? 0 : atY - now.Y);   // (far: another place, come to in the dark)
            }
        }
        else if (!s_wasApart && !s_held || Math.Abs(now.X - s_baseX) > kJump && !s_held || Math.Abs(now.Y - s_baseY) > kJump && !s_held)
            Slide(atX - now.X, atY - now.Y);
        (s_shows, s_wasApart, s_baseX, s_baseY) = (true, apart, now.X, now.Y);
        if (s_held)
        {
            (s_offX, s_offY) = (atX - now.X, atY - now.Y);
            if (!apart)
                return;
            s_held = false;
            Slide(s_offX, s_offY);
        }
        int w = s_slide * s_slide * (3 * kSlide - 2 * s_slide);   // (slow at both ends)
        (s_offX, s_offY) = (s_fromX * w / (kSlide * kSlide * kSlide), s_fromY * w / (kSlide * kSlide * kSlide));
        if (s_slide > 0)
            s_slide--;
    }

    private static int s_goesInside;                   // frames: the picture goes inside the part of a mod's big room one of them leaves from
    private static int s_stepX, s_stepY;
    private const int kStep = 6;                       // pixels in a frame

    /// <summary>
    /// One of them is about to leave a mod's big room from its part at that place: the common picture goes inside it first, a few pixels each time this is
    /// asked (the other parts are no more once he has left). True: it is, or it is larger than the part.
    /// </summary>
    internal static bool PictureInside(int partX, int partY)
    {
        if (!ShowsAll || SharesPicture)
            return true;
        var (x, y) = OwnBase(out int left, out int right, out int bottom);
        if (s_far < 1 && (OwnWide / s_far > 0x200 + 4 || OwnHigh / s_far > 0x200 + 4) && s_far < OwnWide / 512.0)
        {
            s_leaves = true;   // (nearer first)
            return false;
        }
        static int Way(int from, int to, int part) => to - from >= 0x200 ? 0 : from < part ? part - from : to > part + 0x200 ? part + 0x200 - to : 0;
        int dx = Way(x + s_offX - left, x + s_offX + 256 + right, partX), dy = Way(y + s_offY, y + s_offY + 224 + bottom, partY);
        (s_goesInside, s_stepX, s_stepY) = (8, Math.Clamp(dx, -kStep, kStep), Math.Clamp(dy, -kStep, kStep));
        return (dx, dy) == (0, 0);
    }

    private static bool s_held;                        // the picture stands still while the game does something for all
    private static int s_heldX, s_heldY;               // where the game's camera was then
    private const int kFar = 64;                       // pixels in a frame: no scroll

    // Further than the common picture was large (it shows more as it stands back).
    private static bool IsPastPicture(int x, int y) => Math.Abs(x) > Math.Max(0x180, OwnWide / FarBefore) || Math.Abs(y) > Math.Max(0x120, OwnHigh / FarBefore);

    private static void Slide(int x, int y)
    {
        // (further than a picture: another place altogether)
        (s_fromX, s_fromY, s_slide) = Math.Abs(x) > 0x180 || Math.Abs(y) > 0x120 || (x, y) == (0, 0) ? (0, 0, 0) : (x, y, kSlide);
    }

    /// <summary>The picture is all the players' now.</summary>
    public static bool ShowsAll => Together && s_shows && ExtZoom.ShowsWorld;

    /// <summary>Where that picture is in the world: a point's place in it, in the picture's own pixels.</summary>
    internal static (int X, int Y) InPicture(int x, int y)
    {
        double far = ExtZoom.Zoom < 1 ? ExtZoom.Zoom : 1, midX = s_baseX + s_offX + 128, midY = s_baseY + s_offY + OwnHigh / 2.0 + LooksDown(far);
        return ((int)((x - midX) * far) + 128, (int)((y - midY) * far + OwnHigh / 2.0));
    }

    /// <summary>What is in the middle of that picture, from the middle of the player's own: the HUD at its top keeps its size as the world gets smaller.</summary>
    internal static double LooksDown(double far) => far < 1 ? (kTop - kFoot) / 2.0 * (1 - 1 / far) : 0;

    /// <summary>Their picture: its side space, and its shift from the game's camera.</summary>
    public static void ViewAll(out int left, out int right, out int bottom, out int shiftX, out int shiftY)
    {
        bool shared = SharesPicture && EachPlays;
        if ((Apart || shared) && (s_offX, s_offY) != (0, 0) && ZeldaRtl.Env.ppu.Grown)
        {
            // (a larger picture that slides: about where it is seen from, inside the place all the way)
            var (camX, camY) = shared ? (s_baseX, s_baseY) : (s_camX, s_camY);
            var (atX, atY) = BaseAt(camX + s_offX, camY + s_offY, out left, out right, out bottom);
            (shiftX, shiftY) = (atX - BG2HOFS_copy2, BG2VOFS_copy2 - atY);
            return;
        }
        var (x, y) = Base(out left, out right, out bottom);
        (shiftX, shiftY) = (x + s_offX - BG2HOFS_copy2, BG2VOFS_copy2 - y - s_offY);
        if (shared)
        {
            // (a mod's picture for all: what there is for any of them still shows in it)
            var all = RangeOfAll(BG2HOFS_copy2, BG2VOFS_copy2);
            (x, y) = (x + s_offX, y + s_offY);
            (left, right, bottom) = (Math.Max(0, Math.Max(left + s_offX, x - all.Left)), Math.Max(0, Math.Max(right - s_offX, all.Right - x)), Math.Max(0, Math.Max(bottom - s_offY, all.Bottom - y)));
        }
    }

    /// <summary>The same for the player's own picture, while a larger one is drawn.</summary>
    internal static void ViewOwn(out int shiftX, out int shiftY)
    {
        var (x, y) = OwnBase(out _, out _, out _);
        (shiftX, shiftY) = (x + s_offX - BG2HOFS_copy2, BG2VOFS_copy2 - y - s_offY);
    }
}
