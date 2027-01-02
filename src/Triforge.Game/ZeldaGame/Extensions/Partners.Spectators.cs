using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (several players in one file): one who does not get up once his last heart is gone (<see cref="IPlayerHost.GetsUp"/>, a mod's rule)
/// watches the others until the end of the game. His Link is nowhere to be seen: he touches nothing, nothing touches him, and he holds nobody
/// back. His view goes with one of those who stand (L and R: another one), or where he looks (the cross; A or B: back with them); what he
/// points at (Y or X) is seen by all.
/// </summary>
public static partial class Partners
{
    private const int kNever = int.MaxValue;   // (of s_down: he never gets up)
    private const int kPointsFor = 180, kLooksBy = 3;   // frames; pixels a frame
    private const int kB = 1, kY = 2, kUp = 0x10, kDown = 0x20, kLeft = 0x40, kRight = 0x80, kA = 0x100, kX = 0x200, kL = 0x400, kR = 0x800;

    private struct Spectator
    {
        public int Follows;      // the one his view goes with
        public bool Looks;       // it is where he looks instead
        public int Held;         // his buttons at the last frame
        public int Points, PointX, PointY;   // he shows a place to the others: for how many frames still, and where
    }
    private static readonly Spectator[] s_spectators = new Spectator[Most];

    /// <summary>That Link is out until the end of the game: his player watches the others.</summary>
    public static bool IsSpectator(int player) => s_down[player] == kNever;

    /// <summary>A mod has the spectators' buttons for something of its own: nothing of what they do here (another one's view, a look around, a place shown).</summary>
    public static bool SpectatorsLeftAlone;

    /// <summary>In one picture for all, that player has a corner for hearts, magic and item: not the computer's, nor a spectator who is something else now (<see cref="SpectatorsLeftAlone"/>).</summary>
    internal static bool HasCorner(int player) => !IsComputer(player) && !(SpectatorsLeftAlone && IsSpectator(player));

    /// <summary>The one a spectator's view goes with; anybody else: himself.</summary>
    public static int Watched(int player) => IsSpectator(player) && s_spectators[player].Follows is var f && f < s_count ? f : player;

    /// <summary>A spectator's view is where he looks, with nobody.</summary>
    public static bool LooksAround(int player) => IsSpectator(player) && s_spectators[player].Looks;

    private static bool Stands(int player) => player >= 0 && player < s_count && !IsDown(player);

    private static bool AnyStands(int but = -1)
    {
        for (int i = 0; i < s_count; i++)
            if (i != but && !IsDown(i))
                return true;
        return false;
    }

    // The one who stands after that one (by: 1), or before him (-1); nobody else does: the same.
    private static int NextStanding(int from, int by)
    {
        for (int n = 1; n <= s_count; n++)
            if (((from + by * n) % s_count + s_count) % s_count is var i && !IsDown(i))
                return i;
        return from;
    }

    /// <summary>That Link is out from now on. Nothing happens when nobody else stands: that is the game's own end.</summary>
    public static void Watch(int player)
    {
        if (!On || player >= s_count || IsSpectator(player) || !AnyStands(but: player))
            return;
        s_down[player] = kNever;
        s_falls[player] = default;
        s_spectators[player] = new Spectator { Follows = NextStanding(player, 1), Held = s_buttons[player] };
        int home = Turn(player);
        link_health_current = link_hearts_filler = 0;
        if (ExtStats.On)
            ExtStats.GetsUpWith(0);
        Player.Link_ResetProperties_C();
        Watches();
        Turn(home);
    }

    /// <summary>One who lies there or watches stands again, beside the nearest of the others, with so many hearts (in eighths).</summary>
    public static void GetUp(int player, int hearts = kBackWith)
    {
        if (player >= s_count || !IsDown(player))
            return;
        int home = Turn(player);
        (s_down[player], s_falls[player]) = (0, default);
        StandsAgain(hearts);
        Turn(home);
    }

    // The Link of this turn is up, where the nearest of the others is.
    private static void StandsAgain(int hearts)
    {
        int me = Here, by = -1, least = int.MaxValue;
        for (int i = 0; i < s_count; i++)
            if (i != me && !IsDown(i) && Math.Abs(X(i) - link_x_coord) + Math.Abs(Y(i) - link_y_coord) is var far && far < least)
                (by, least) = (i, far);
        if (by >= 0)
            ComeTo(by);
        player_unk1 = some_animation_timer_steps = 0;
        link_disable_sprite_damage = link_visibility_status = 0;
        countdown_for_blink = 0x90;
        SetHearts(hearts);
        TakeCamera();
    }

    // The hearts of the Link of this turn, in eighths.
    private static void SetHearts(int hearts)
    {
        link_health_current = (byte)Math.Min(hearts, link_health_capacity);
        if (ExtStats.On)
            ExtStats.GetsUpWith(Math.Min(hearts, ExtStats.MaxHealth));
    }

    // The turn of a spectator: nothing of the game's for him, only what he sees.
    private static void Watches()
    {
        ref var s = ref s_spectators[Here];
        int held = s_buttons[Here], pressed = held & ~s.Held;
        s.Held = held;
        if (s.Points > 0)
            s.Points--;
        if (SpectatorsLeftAlone)
            s.Looks = false;
        else if (submodule_index == 0)
        {
            int dx = ((held & kRight) != 0 ? kLooksBy : 0) - ((held & kLeft) != 0 ? kLooksBy : 0), dy = ((held & kDown) != 0 ? kLooksBy : 0) - ((held & kUp) != 0 ? kLooksBy : 0);
            if ((pressed & (kL | kR)) != 0)
                (s.Follows, s.Looks) = (NextStanding(s.Follows, (pressed & kR) != 0 ? 1 : -1), false);
            else if ((pressed & (kA | kB)) != 0)
                s.Looks = false;
            else if ((dx | dy) != 0)
            {
                if (!s.Looks)
                    Follow(s.Follows);
                s.Looks = true;
                Look(dx, dy);
            }
            if ((pressed & (kY | kX)) != 0 && s.Points < kPointsFor - 30)
            {
                (s.Points, s.PointX, s.PointY) = (kPointsFor, link_x_coord, link_y_coord);
                if (sound_effect_2 == 0)
                    sound_effect_2 = 0x20;
            }
        }
        if (!Stands(s.Follows))
            s.Follows = NextStanding(s.Follows, 1);   // (the one he watched is down)
        if (!s.Looks)
            Follow(s.Follows);
        Hide();
    }

    private static void Follow(int other)
    {
        if (other == Here || other >= s_count)
            return;
        ComeTo(other);
        (link_direction_facing, s_part[Here], s_glide[Here]) = (Of(other, 0x2F), s_part[other], s_glide[other]);
    }

    private static void Hide()
    {
        link_visibility_status = 12;       // (as in a pipe: he is not drawn)
        link_disable_sprite_damage = 1;
        link_give_damage = link_auxiliary_state = link_incapacitated_timer = draw_water_ripples_or_grass = countdown_for_blink = 0;
        link_x_vel = link_y_vel = link_direction = link_is_running = 0;
        link_health_current = link_hearts_filler = 0;
    }

    // His view goes over the place, walls or not: the whole room, or the land that may be seen from there. All in one picture: inside it.
    private static void Look(int dx, int dy)
    {
        int x = link_x_coord + dx, y = link_y_coord + dy;
        if (Together && _shown is { } all)
            (x, y) = (Math.Clamp(x, all.Left + 8, Math.Max(all.Left + 8, all.Right - 24)), Math.Clamp(y, all.Top + 24, Math.Max(all.Top + 24, all.Bottom - 32)));
        else if (player_is_indoors != 0)
        {
            var (left, right, top, bottom) = Room();
            (x, y) = (Math.Clamp(x, left + 0x78, right + 0x78), Math.Clamp(y, top + 0x6c, bottom + 0x6c));
        }
        else
        {
            var (left, right, top, bottom) = OpenWorld.Active ? OpenWorld.RangeFor(x - 0x7c, y - 0x60, x, x, y, y) : OpenWorld.CameraRange;
            (x, y) = (Math.Clamp(x, left + 0x7c, Math.Max(left, right) + 0x7c), Math.Clamp(y, top + 0x60, Math.Max(top, bottom) + 0x60));
            if (OpenWorld.Active && !OpenWorld.MayStay(x, y))
                return;
        }
        (link_x_coord, link_y_coord) = ((ushort)x, (ushort)y);
        (link_x_coord_prev, link_y_coord_prev) = (link_x_coord, link_y_coord);
    }

    // Where the camera of one who looks around a room may go: all of it, not only the part of it he would walk in. (A mod's big room: the part he was in.)
    private static (int Left, int Right, int Top, int Bottom) Room()
    {
        int qx = quadrant_fullsize_x >> 1, qy = quadrant_fullsize_y >> 1;
        if (DungBigRoom.Active)
            return (room_bounds_x[qx], Math.Max(room_bounds_x[qx], room_bounds_x[qx + 2]), room_bounds_y[qy], Math.Max(room_bounds_y[qy], room_bounds_y[qy + 2]));
        int left = link_x_coord & ~0x1ff, top = link_y_coord & ~0x1ff;
        return (left, left + 0x100, top, top + 0x110);
    }

    private static bool s_shared;

    // The game never follows a spectator: the one he watches from now on. Nor one of the computer's, who led the way through a door, once all are in. (A frame begins.)
    private static void FollowOneWhoStands()
    {
        if (s_shared && !SharesPicture && EachPlays && !ExtCamera.Active)
            TakeCamera();   // (a mod's picture for all is over, wherever it put the camera: it is on the one the game follows again)
        s_shared = SharesPicture;
        if (submodule_index != 0 || main_module_index is not (7 or 9 or 0x0b))
            return;
        int next;
        if (IsSpectator(Here))
            next = Stands(s_spectators[Here].Follows) ? s_spectators[Here].Follows : NextStanding(Here, 1);
        else if (IsComputer(Here) && Place() == s_place && !s_passes && s_made == DungBigRoom.Made)
            next = FirstPerson;
        else
            return;
        if (next == Here || !Stands(next) && (!IsComputer(Here) || IsSpectator(next)))
            return;
        Turn(next);
        if (EachPlays)
            FollowHere();
        Hud.Hud_Rebuild();
    }

    // One of them leaves and nobody stands any more: the first of those who are left takes his place, with the hearts he had.
    private static void TakesPlaceOf(int leaver)
    {
        if (IsDown(leaver) || AnyStands(but: leaver))
            return;
        int next = leaver == 0 ? 1 : 0, hearts = Math.Max(Health(leaver), 8);
        int home = Turn(next);
        bool watched = IsSpectator(next);
        (s_down[next], s_falls[next]) = (0, default);
        if (watched)
            ComeTo(leaver);
        StandsAgain(hearts);
        Turn(home);
    }

    // The marks of those who look around or point, in the world: on everybody's view.
    private static void DrawSpectators()
    {
        for (int i = 0; i < s_count; i++)
            if (IsSpectator(i) && s_spectators[i] is var s && (s.Looks || s.Points > 0))
                GameHost.Player.DrawSpectator(i, s.Points > 0 ? s.PointX : X(i), s.Points > 0 ? s.PointY : Y(i), s.Points);
    }
}
