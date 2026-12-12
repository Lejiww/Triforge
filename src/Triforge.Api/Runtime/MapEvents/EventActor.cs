using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// An event with a look, in the world (RPG Maker's event graphic): a sprite of the engine's own that is the event — it
/// stays, walks about at random or comes toward Link (its page's movement), stops at walls (the game's tile collision),
/// stands in Link's way, never hurts nor is hurt, and is drawn with the game sprite's own pictures (its graphics and
/// colours wherever it is), facing the way it goes, its steps shown while it walks. Its commands start where it is now
/// (<see cref="MapEventRunner"/>: A facing it, or Link touching it). It holds still while an event's commands hold Link.
/// </summary>
internal sealed class EventActorType : ModSpriteType
{
    internal static readonly EventActorType Instance = new();
    private static bool s_registered;

    public override string Id => "MapEvent";
    public override int Health => 255;
    public override int ContactDamage => 0;
    public override bool StaysOffScreen => true;
    public override bool Untouchable => true;
    public override void OnSpawn(Sprite s) => s.Health = 255;

    /// <summary>An event's state (kept with save states).</summary>
    public sealed class State
    {
        public int Look = -1, Move, Speed = 2, Facing = (int)Api.Facing.Down, HomeX, HomeY, ToX, ToY, Timer, Step;
        public float Fx, Fy;
        public bool Walking;
        // its page's options (RPG Maker's): through walls and Link, under / like / over Link, stepping, fixed facing, hidden
        public bool Through, Stepping = true, FixedFacing, Hidden;
        public int Priority = (int)EventPriority.Same;
        // a move route: its steps, the one at work, over and over, a blocked step skipped; a step's walk, jump or wait
        public List<string> Route;
        public int RouteAt, RouteWait, Blocked, JumpT, JumpLen, JumpFromX, JumpFromY, JumpToX, JumpToY, Z;
        public bool RouteRepeat, RouteSkip, RouteDone = true, StepMoving;
    }

    /// <summary>One in the world at a place (the top left of its 16 x 16 body) with its page's options, or null (no slot free).</summary>
    internal static Sprite Put(int look, EventPage page, int x, int y)
    {
        if (!s_registered) { Game.Actors.Register(GameDataMod.Instance, Instance); s_registered = true; }
        if (Instance.Spawn(x, y) is not { } s) return null;
        var st = s.Data<State>();
        (st.Look, st.Move, st.Speed, st.HomeX, st.HomeY, st.Timer) = (look, (int)page.Move, Math.Clamp(page.Speed, 1, 4), x, y, 30);
        (st.Through, st.Priority, st.Stepping, st.FixedFacing) = (page.Through, (int)page.Priority, page.Stepping, page.FixedFacing);
        if (page.Move == EventMove.Route && page.Route is { Count: > 0 } r) SetRoute(st, r, repeat: true, skip: true);
        return s;
    }

    /// <summary>A move route given to an event (its page's, or a command's).</summary>
    internal static void SetRoute(State st, List<string> steps, bool repeat, bool skip)
    {
        st.Route = steps.ToList();
        (st.RouteAt, st.RouteWait, st.Blocked, st.RouteRepeat, st.RouteSkip, st.RouteDone) = (0, 0, 0, repeat, skip, steps.Count == 0);
        if (st.StepMoving) { st.Walking = st.StepMoving = false; st.Fx = st.Fy = 0; }
    }

    private static float Pace(State st) => st.Speed switch { 1 => 0.5f, 3 => 1.25f, 4 => 2f, _ => 0.85f };

    private static void Face(State st, int way) { if (!st.FixedFacing) st.Facing = way; }

    // Link is in the way of a body at (x, y) (it is not through him, and meets him)
    private static bool LinkIn(State st, int x, int y)
    {
        if (st.Through || st.Priority != (int)EventPriority.Same || st.Hidden) return false;
        var link = Game.Link;
        return Math.Abs(link.X - x) < 14 && Math.Abs(link.Y + 8 - y) < 14;   // (Link's body: his lower half, 8 pixels under his top)
    }

    // the step of its route at work: a tile walked, a jump, a turn, a wait...
    private static void RouteStep(Sprite s, State st)
    {
        if (st.Walking && st.StepMoving) return;   // (the walk below goes on)
        if (st.JumpT > 0)
        {
            st.JumpT--;
            float t = 1f - st.JumpT / (float)st.JumpLen;
            s.X = st.JumpFromX + (int)Math.Round((st.JumpToX - st.JumpFromX) * t);
            s.Y = st.JumpFromY + (int)Math.Round((st.JumpToY - st.JumpFromY) * t);
            st.Z = (int)Math.Round(Math.Sin(t * Math.PI) * (10 + 2 * Math.Max(Math.Abs(st.JumpToX - st.JumpFromX), Math.Abs(st.JumpToY - st.JumpFromY)) / 16));
            if (st.JumpT == 0) { st.Z = 0; st.RouteAt++; }
            return;
        }
        if (st.RouteWait > 0) { if (--st.RouteWait == 0) st.RouteAt++; return; }
        var link = Game.Link;
        for (int n = 0; n < 32; n++)   // (the steps that take no time, at once; never forever)
        {
            if (st.RouteAt >= st.Route.Count)
            {
                if (!st.RouteRepeat || st.Route.Count == 0) { st.RouteDone = true; return; }
                st.RouteAt = 0;
                if (n > 0) return;
            }
            var step = EventRoute.Read(st.Route[st.RouteAt]);
            if (step is not { } k) { st.RouteAt++; continue; }
            int way = -1;
            switch (k.Kind.Words)
            {
                case "Up": way = 0; break;
                case "Down": way = 1; break;
                case "Left": way = 2; break;
                case "Right": way = 3; break;
                case "Forward": way = st.Facing; break;
                case "Random step": way = Game.Random.Next(4); break;
                case "Toward Link": way = EventRoute.Toward(link.X - s.X, link.Y - s.Y); break;
                case "Away from Link": way = EventRoute.Back(EventRoute.Toward(link.X - s.X, link.Y - s.Y)); break;
                case "Jump {0} {1}":
                {
                    int tx = s.X + k.A * 16, ty = s.Y + k.B * 16, ox = s.X, oy = s.Y;
                    s.X = tx; s.Y = ty;
                    bool wall = !st.Through && (s.TouchesWall() || LinkIn(st, tx, ty) && (k.A != 0 || k.B != 0));
                    s.X = ox; s.Y = oy;
                    if (wall) { if (st.RouteSkip || ++st.Blocked > 600) { st.Blocked = 0; st.RouteAt++; continue; } return; }
                    if (k.A != 0 || k.B != 0) Face(st, EventRoute.Toward(k.A, k.B));
                    st.Blocked = 0;
                    (st.JumpFromX, st.JumpFromY, st.JumpToX, st.JumpToY) = (ox, oy, tx, ty);
                    st.JumpLen = st.JumpT = 18 + 3 * Math.Max(Math.Abs(k.A), Math.Abs(k.B));
                    return;
                }
                case "Face up": Face(st, 0); break;
                case "Face down": Face(st, 1); break;
                case "Face left": Face(st, 2); break;
                case "Face right": Face(st, 3); break;
                case "Face Link": Face(st, EventRoute.Toward(link.X - s.X, link.Y - s.Y)); break;
                case "Face away from Link": Face(st, EventRoute.Back(EventRoute.Toward(link.X - s.X, link.Y - s.Y))); break;
                case "Turn left": Face(st, EventRoute.TurnLeft(st.Facing)); break;
                case "Turn right": Face(st, EventRoute.TurnRight(st.Facing)); break;
                case "Turn around": Face(st, EventRoute.Back(st.Facing)); break;
                case "Wait {0}": st.RouteWait = Math.Max(1, k.A); return;
                case "Speed {0}": st.Speed = Math.Clamp(k.A, 1, 4); break;
                case "Through on": st.Through = true; break;
                case "Through off": st.Through = false; break;
                case "Stepping on": st.Stepping = true; break;
                case "Stepping off": st.Stepping = false; break;
                case "Fixed facing on": st.FixedFacing = true; break;
                case "Fixed facing off": st.FixedFacing = false; break;
                case "Hide": st.Hidden = true; break;
                case "Show": st.Hidden = false; break;
            }
            if (way < 0) { st.RouteAt++; continue; }
            // a tile walked: to the next tile that way (the walk below; a wall or Link: blocked)
            var (dx, dy) = EventRoute.Delta(way);
            Face(st, way);
            (st.ToX, st.ToY, st.Walking, st.StepMoving) = (s.X + dx * 16, s.Y + dy * 16, true, true);
            st.Fx = st.Fy = 0;
            return;
        }
    }

    public override void Update(Sprite s)
    {
        var st = s.Data<State>();
        st.Step++;
        var link = Game.Link;
        bool holding = MapEventRunner.Instance.Holding;
        if (st.Route != null && !st.RouteDone) RouteStep(s, st);   // (a route goes on while an event holds Link: a cutscene)
        else if (!holding && !st.Walking && --st.Timer <= 0)
        {
            if (st.Move == (int)EventMove.Random)
            {
                int dir = Game.Random.Next(4), len = Game.Random.Next(16, 40);
                (int dx, int dy) = dir switch { 0 => (0, -len), 1 => (0, len), 2 => (-len, 0), _ => (len, 0) };
                (st.ToX, st.ToY, st.Walking) = (Math.Clamp(s.X + dx, st.HomeX - 48, st.HomeX + 48), Math.Clamp(s.Y + dy, st.HomeY - 48, st.HomeY + 48), true);
                st.Timer = Game.Random.Next(60, 180);
            }
            else if (st.Move == (int)EventMove.TowardLink && Math.Abs(link.X - s.X) < 160 && Math.Abs(link.Y - s.Y) < 128)
            {
                (st.ToX, st.ToY, st.Walking) = (link.X, link.Y, true);
                st.Timer = 20;
            }
        }
        if (st.Walking && (!holding || st.StepMoving))
        {
            int dx = st.ToX - s.X, dy = st.ToY - s.Y;
            bool near = !st.StepMoving && st.Move == (int)EventMove.TowardLink && Math.Abs(link.X - s.X) < 18 && Math.Abs(link.Y - s.Y) < 18;
            if (near || Math.Abs(dx) <= 0 && Math.Abs(dy) <= 0 || !st.StepMoving && Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1)
            {
                st.Walking = false; st.Fx = st.Fy = 0;
                if (st.StepMoving) { st.StepMoving = false; st.Blocked = 0; st.RouteAt++; }
            }
            else
            {
                // one axis at a time, as the game's people walk; a wall ends the walk (a route's step: waits, or is skipped)
                bool alongX = Math.Abs(dx) >= Math.Abs(dy);
                Face(st, (int)(alongX ? (dx < 0 ? Facing.Left : Facing.Right) : (dy < 0 ? Facing.Up : Facing.Down)));
                int ox = s.X, oy = s.Y;
                float pace = Pace(st);
                if (alongX) { st.Fx += Math.Sign(dx) * pace; int m = (int)st.Fx; st.Fx -= m; s.X += Math.Clamp(m, -Math.Abs(dx), Math.Abs(dx)); }
                else { st.Fy += Math.Sign(dy) * pace; int m = (int)st.Fy; st.Fy -= m; s.Y += Math.Clamp(m, -Math.Abs(dy), Math.Abs(dy)); }
                bool blocked = !st.Through && (s.TouchesWall() || st.StepMoving && (s.X != ox || s.Y != oy) && LinkIn(st, s.X, s.Y) && !LinkIn(st, ox, oy));
                if (blocked)
                {
                    s.X = ox; s.Y = oy;
                    if (!st.StepMoving) { st.Walking = false; st.Timer = 20; }
                    else if (st.RouteSkip || ++st.Blocked > 600)
                    {
                        // a blocked step skipped: back on the tile it left
                        (st.Walking, st.StepMoving, st.Blocked) = (false, false, 0);
                        var (bx, by) = EventRoute.Delta(EventRoute.Toward(st.ToX - s.X, st.ToY - s.Y));
                        s.X = st.ToX - bx * 16; s.Y = st.ToY - by * 16;
                        st.Fx = st.Fy = 0;
                        st.RouteAt++;
                    }
                }
            }
        }
        // it stands in Link's way, as the game's people do (not through him, nor under or over him)
        int lx = link.X - s.X, ly = link.Y + 8 - s.Y;   // (Link's body: his lower half, 8 pixels under his top)
        if (!st.Through && st.Priority == (int)EventPriority.Same && !st.Hidden && Math.Abs(lx) < 14 && Math.Abs(ly) < 14)
        {
            // out along the side he went in least (a step into its side: back along x; never slid round it)
            if (14 - Math.Abs(lx) <= 14 - Math.Abs(ly)) link.X = s.X + (lx < 0 ? -14 : 14);
            else link.Y = s.Y - 8 + (ly < 0 ? -14 : 14);
        }
    }

    /// <summary>It is on a route that ends and not done yet (what "Wait for all movement" waits for).</summary>
    internal static bool RouteBusy(Sprite s) => s != null && s.IsAlive && s.ModType == Instance && s.Data<State>() is { Route: not null, RouteDone: false, RouteRepeat: false };

    /// <summary>Its route is done (none given, or every step taken).</summary>
    /// <summary>The figure drawn as another of the game's sprites (until its page changes or Link comes back).</summary>
    internal static bool SetLook(Sprite s, int look)
    {
        if (s == null || !s.IsAlive || s.ModType != Instance || s.Data<State>() is not { } st || look < 0 || look > 0xF2) return false;
        st.Look = look;
        return true;
    }

    internal static int LookOf(Sprite s) => s != null && s.IsAlive && s.ModType == Instance && s.Data<State>() is { } st ? st.Look : -1;

    internal static int FacingOf(Sprite s) => s != null && s.IsAlive && s.ModType == Instance && s.Data<State>() is { } st ? st.Facing : -1;

    internal static bool RouteDone(Sprite s) => s == null || !s.IsAlive || s.ModType != Instance || s.Data<State>() is not { } st || st.Route == null || st.RouteDone;

    public override void Draw(Sprite s)
    {
        var st = s.Data<State>();
        if (st.Look < 0 || st.Hidden) return;
        var pictures = Game.Sprites[(SpriteId)st.Look].Pictures;
        List<SpriteFrame> frames;
        try { frames = pictures.Walking((Facing)st.Facing); }
        catch { return; }
        if (frames.Count == 0) return;
        var f = frames[st.Walking || st.JumpT > 0 ? st.Step / 8 % frames.Count : st.Stepping ? st.Step / 16 % frames.Count : 0];   // its steps, slower standing (RPG Maker's stepping)
        // a text box open: drawn as the game's sprites are, under the box (in front of Link it would cover the box)
        if (Game.Memory.main_module_index == 0x0e) f.Draw(s.X, s.Y, s.Z + st.Z, f.Mirrored);
        else f.DrawStanding(s.X, s.Y, foot: st.Priority switch { (int)EventPriority.Below => -64, (int)EventPriority.Above => 96, _ => 16 }, z: st.Z, flipX: f.Mirrored);
    }
}

/// <summary>The game data's own things in the engine (its events' people): what the engine's sprite types need as their owner.</summary>
internal sealed class GameDataMod : Mod
{
    internal static readonly GameDataMod Instance = new();
    public override string Id => "GameData";
    public override string Name => "The game data";
    public override Version Version => new(1, 0, 0);
    public override void Load(ModContext context) { }
    public override void LoadServer(ModServer server) { }   // the game data's events: each game's own
}
