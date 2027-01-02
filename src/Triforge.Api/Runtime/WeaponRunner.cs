using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>The mods' weapons in Link's hands: the buttons, the strokes (each weapon's is a <see cref="LinkMove"/>), what they hit.</summary>
internal static class WeaponRunner
{
    private const string kFile = "Weapons", kGiven = "WeaponsGiven";
    private const int kSettles = 24;   // (at this step of its hit timer a sprite has taken its blow: Sprite_MiniMoldorm_Recoil)

    private static readonly SortedDictionary<int, string> s_on = new();   // by button: full ids, those of mods not here too
    private static readonly SortedDictionary<int, string> s_first = new();   // the same, put there as the mods loaded: every game file begins with them
    private static readonly HashSet<string> s_given = new();   // (those this game file began with already: what was put away stays away)

    // what one Link does with them (several players: each his own)
    private sealed class Hands
    {
        public ModWeapon Asked, Last;
        public WeaponStroke AskedStroke;
        public bool AskedByButton;
        public int Next, Left, Charge, Button;
        public Buttons Held;
        public WeaponSwing Swing;
    }

    private static readonly Hands[] s_hands = Enumerable.Range(0, Partners.Most).Select(_ => new Hands()).ToArray();
    private static Hands Mine => s_hands[Engine.Play.Worlds.PlayerHere];
    private static ModWeapon s_asked { get => Mine.Asked; set => Mine.Asked = value; }
    private static ModWeapon s_last { get => Mine.Last; set => Mine.Last = value; }
    private static WeaponStroke s_askedStroke { get => Mine.AskedStroke; set => Mine.AskedStroke = value; }
    private static bool s_askedByButton { get => Mine.AskedByButton; set => Mine.AskedByButton = value; }
    private static int s_next { get => Mine.Next; set => Mine.Next = value; }
    private static int s_left { get => Mine.Left; set => Mine.Left = value; }
    private static int s_charge { get => Mine.Charge; set => Mine.Charge = value; }
    private static int s_button { get => Mine.Button; set => Mine.Button = value; }
    private static Buttons s_held { get => Mine.Held; set => Mine.Held = value; }
    private static readonly Dictionary<int, WeaponSwing> s_blows = new();   // by slot: whose blow it is about to take

    public static WeaponSwing Swing { get => Mine.Swing; private set => Mine.Swing = value; }

    public static void Install(ModWeapon w)
    {
        w.Move = LinkMoves.Add(new LinkMove(w.Mod, "weapon:" + w.Id)
        {
            WhileDashing = true, EndsOnLanding = false,
            Started = Begin, Moving = Run, Ended = (_, how) => Over(how == LinkMoveEnd.Done),
        });
    }

    // ---- in his hands

    public static void Equip(ModWeapon w, Buttons button)
    {
        if (button == 0 || ((int)button & (int)button - 1) != 0)
            throw new ArgumentException("one button", nameof(button));
        PutAway(w);
        s_on[(int)button] = w.FullId;
        if (ModLoader.IsBeforeFiles)
            s_first[(int)button] = w.FullId;
    }

    public static void PutAway(ModWeapon w)
    {
        foreach (var b in s_on.Where(p => p.Value == w.FullId).Select(p => p.Key).ToArray())
            s_on.Remove(b);
        if (ModLoader.IsBeforeFiles)
            foreach (var b in s_first.Where(p => p.Value == w.FullId).Select(p => p.Key).ToArray())
                s_first.Remove(b);
        LinkMoves.Each(() =>
        {
            if (s_last == w && Swing == null)
                Rest();
        });
    }

    public static Buttons? ButtonOf(ModWeapon w)
    {
        foreach (var (b, id) in s_on)
            if (id == w.FullId)
                return (Buttons)b;
        return null;
    }

    public static ModWeapon On(Buttons button) => s_on.TryGetValue((int)button, out string id) ? WeaponRegistry.Instance.Find(id) : null;

    public static WeaponSwing SwingOf(ModWeapon w) => Swing?.Weapon == w ? Swing : null;
    public static double ChargeOf(ModWeapon w) => s_last == w && w.Charged != null ? Math.Clamp(s_charge / (double)Math.Max(1, w.ChargeFrames), 0, 1) : 0;

    // ---- the buttons

    /// <summary>The buttons of the coming frame, without those a weapon is on: those of a Link of this game (0: the first).</summary>
    public static int Inputs(int inputs, int link)
    {
        if (!Partners.On)
            return Inputs(inputs);
        int home = Partners.Turn(link);
        try { return Inputs(inputs); }
        finally { Partners.Turn(home); }
    }

    private static int Inputs(int inputs)
    {
        var now = (Buttons)(inputs & 0xfff);
        var pressed = now & ~s_held;
        s_held = now;
        if (s_on.Count == 0 || !WorldRegistry.Instance.IsPlaying || (link_state_bits & 0x80) != 0 || link_is_bunny_mirror != 0)
            return inputs;
        foreach (var (b, id) in s_on)
        {
            if (WeaponRegistry.Instance.Find(id) is not { } w)
                continue;
            if ((pressed & (Buttons)b) != 0)
                Press(w, (Buttons)b);
            inputs &= ~b;
        }
        return inputs;
    }

    public static void Press(ModWeapon w, Buttons button)
    {
        if (Swing != null)
        {
            if (Swing.Weapon == w)
                (Swing.Next, s_button) = (true, (int)button);
            return;
        }
        if (Ask(w, null))
            (s_askedByButton, s_button) = (true, (int)button);
    }

    public static bool Ask(ModWeapon w, WeaponStroke stroke)
    {
        if (Swing != null || stroke == null && w.Strokes.Count == 0 && w.Choose == null || !May(w))
            return false;
        (s_asked, s_askedStroke, s_askedByButton) = (w, stroke, false);
        if (w.Move.Start())
            return true;
        s_asked = null;
        return false;
    }

    private static bool May(ModWeapon w)
    {
        try { return w.CanStrike?.Invoke() != false; }
        catch (Exception ex) { ModLog.Error(w.Mod, $"api: weapon {w} CanStrike", ex); return false; }
    }

    private static void Call(ModWeapon w, string what, Action call)
    {
        try { call(); }
        catch (Exception ex) { ModLog.Error(w.Mod, $"api: weapon {w} {what}", ex); }
    }

    // ---- a stroke

    private static void Begin(LinkMove move)
    {
        var w = s_asked;
        if (w == null || w.Move != move)   // (started by nobody)
        {
            move.End();
            return;
        }
        var stroke = s_askedStroke;
        bool byButton = s_askedByButton;
        (s_asked, s_askedStroke, s_askedByButton) = (null, null, false);
        Take(w, stroke, move.FromDash, byButton);
    }

    private static bool Take(ModWeapon w, WeaponStroke stroke, bool dashing, bool byButton)
    {
        int index = -1;
        if (stroke == null)
        {
            if (dashing && w.Dash != null)
                stroke = w.Dash;
            else if (w.Strokes.Count != 0)
            {
                index = s_last == w && s_left > 0 && s_next < w.Strokes.Count ? s_next : 0;
                stroke = w.Strokes[index];
            }
            if (w.Choose is { } choose)
            {
                var ready = stroke;
                Call(w, "Choose", () => stroke = choose(ready));
                index = stroke == null ? -1 : w.Strokes.IndexOf(stroke);
            }
        }
        (s_last, s_charge, s_left) = (w, 0, 0);
        w.Move.Frame = 0;
        if (stroke == null)
        {
            Swing = null;
            w.Move.End();
            return false;
        }
        Swing = new WeaponSwing(w, stroke, index) { Facing = Game.Link.Facing, WithButton = byButton };
        if (stroke.Sound is { } sound)
            GameSound.Instance.PlayEffect(sound);
        ScoreRunner.Attacked(w.Name);
        PerkRunner.Swung();
        var s = Swing;
        Call(w, "Started", () => { stroke.Started?.Invoke(s); w.Started?.Invoke(s); });
        return true;
    }

    private static void Run(LinkMove move)
    {
        if (Swing is not { } s || s.Weapon.Move != move)
        {
            move.End();
            return;
        }
        if (s.Frame >= Math.Max(1, s.Stroke.Frames) || s.Next && s.Stroke.NextFrom is { } from && s.Frame >= from)
        {
            if (!s.Next || !May(s.Weapon) || s.Weapon.Strokes.Count == 0 && s.Weapon.Choose == null)
            {
                move.End();
                Stand(move);
                return;
            }
            Tell(s, true);
            Await(s);
            if (s.Weapon.Strokes.Count != 0 && s_next >= s.Weapon.Strokes.Count)
                s_next = 0;
            Turn();
            if (!Take(s.Weapon, null, false, true))
                return;
            s = Swing;
        }
        var stroke = s.Stroke;
        double part = s.Part;
        Game.Link.Facing = s.Facing;
        double ahead = 0;
        Call(s.Weapon, "Step", () => ahead = stroke.Step?.Invoke(part) ?? 0);
        var (fx, fy) = Ahead(s.Facing);
        double walk = stroke.Walk * (move.HeldX != 0 && move.HeldY != 0 ? Math.Sqrt(0.5) : 1);
        (move.SpeedX, move.SpeedY) = (fx * ahead + move.HeldX * walk, fy * ahead + move.HeldY * walk);
        move.Untouchable = stroke.Untouchable;
        move.Pose = stroke.Pose;
        if (stroke.Pose is { } pose)
        {
            int steps = PlayerCharacter.StepsOf(pose), step = Math.Min(steps - 1, (int)(part * steps));
            Call(s.Weapon, "PoseStep", () => step = stroke.PoseStep?.Invoke(part) ?? step);
            move.PoseStep = step;
        }
        Call(s.Weapon, "Moving", () => stroke.Moving?.Invoke(s));
        if (Swing == s && s.IsHitting)
            Strike(s);
        s.Frame++;
    }

    private static void Stand(LinkMove move) => (move.SpeedX, move.SpeedY, move.Untouchable) = (0, 0, false);

    // The next stroke goes the way the player holds.
    private static void Turn()
    {
        int x = Swing.Weapon.Move.HeldX, y = Swing.Weapon.Move.HeldY;
        if ((x == 0) != (y == 0))
            Game.Link.Facing = x < 0 ? Facing.Left : x > 0 ? Facing.Right : y < 0 ? Facing.Up : Facing.Down;
    }

    private static void Await(WeaponSwing s)
    {
        (s_next, s_left) = s.Index >= 0 ? (s.Index + 1, Math.Max(1, s.Weapon.ComboFrames)) : (0, 0);
        s_last = s.Weapon;
    }

    private static void Tell(WeaponSwing s, bool whole) =>
        Call(s.Weapon, "Ended", () => { s.Stroke.Ended?.Invoke(s, whole); s.Weapon.Ended?.Invoke(s, whole); });

    private static void Over(bool whole)
    {
        if (Swing is not { } s)
            return;
        Swing = null;
        s_charge = 0;
        if (whole && s.Index >= 0) Await(s);
        else (s_next, s_left) = (0, 0);
        if (!whole || !s.WithButton)
            s_button = 0;
        Tell(s, whole);
    }

    /// <summary>A player left the game: the others have new numbers, and every stroke stops there.</summary>
    public static void Left()
    {
        var swings = s_hands.Select(h => h.Swing).Where(s => s != null).ToArray();
        Forget();
        foreach (var s in swings)
            Tell(s, false);
    }

    private static void Forget()
    {
        for (int i = 0; i < s_hands.Length; i++)
            s_hands[i] = new();
    }

    private static void Rest() => (s_last, s_next, s_left, s_charge, s_button) = (null, 0, 0, 0, 0);

    // ---- where it is

    private static (int X, int Y) Ahead(Facing f) => f switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };

    private static (double X, double Y) HandAt(Facing f)
    {
        var link = Game.Link;
        return HandAt(f, link.X, link.Y - link.Z);
    }

    /// <summary>The hand of somebody of Link's size, from his top left.</summary>
    public static (double X, double Y) HandAt(Facing f, double left, double top)
    {
        double x = left + 8, y = top + 14;
        return f switch { Facing.Up => (x + 2, y - 4), Facing.Down => (x - 2, y + 2), Facing.Left => (x - 4, y + 1), _ => (x + 4, y + 1) };
    }

    public static (double X, double Y) HandOf(WeaponSwing s) => HandAt(s.Facing);

    // Points ahead and to his right as they lie in the world: to the left, a picture of what is done to the right.
    private static (double X, double Y) Place(Facing f, (double X, double Y) hand, double ahead, double right) => f switch
    {
        Facing.Up => (hand.X + right, hand.Y - ahead),
        Facing.Down => (hand.X - right, hand.Y + ahead),
        Facing.Left => (hand.X - ahead, hand.Y + right),
        _ => (hand.X + ahead, hand.Y + right),
    };

    public static IReadOnlyList<(double X, double Y)> PathOf(WeaponSwing s, double part) => PathOf(s.Weapon, s.Stroke, s.Facing, HandOf(s), part);

    public static IReadOnlyList<(double X, double Y)> PathOf(ModWeapon w, WeaponStroke stroke, Facing facing, (double X, double Y) hand, double part)
    {
        IReadOnlyList<(double X, double Y)> own = null;
        double angle = 0, reach = Length(w);
        Call(w, "stroke", () =>
        {
            own = stroke.Shape?.Invoke(part);
            angle = stroke.Angle?.Invoke(part) ?? 0;
            reach = stroke.Reach?.Invoke(part) ?? reach;
        });
        if (own is { Count: > 0 })
            return own.Select(p => Place(facing, hand, p.X, p.Y)).ToArray();
        double a = angle * Math.PI / 180;
        return new[] { hand, Place(facing, hand, Math.Cos(a) * reach, Math.Sin(a) * reach) };
    }

    private static double Length(ModWeapon w) => (w.Image ?? WeaponPictures.Blade).FrameWidth - w.GripX;

    // ---- what it hits

    private static double SwordPower => link_sword_type switch { 2 => 4, 3 => 8, 4 => 16, _ => 2 };

    // From where it was a frame before to where it is, in steps so small that nothing is passed over.
    private static List<(double X, double Y)[]> Swept(WeaponSwing s) => Swept(s.Weapon, s.Stroke, s.Facing, HandOf(s), s.Frame);

    public static List<(double X, double Y)[]> Swept(ModWeapon w, WeaponStroke stroke, Facing facing, (double X, double Y) hand, int frame)
    {
        double whole = Math.Max(1, stroke.Frames - 1), now = Math.Clamp(frame / whole, 0, 1), before = Math.Clamp((frame - 1) / whole, 0, now);
        if (frame <= stroke.HitsFrom)
            before = now;
        const int kSteps = 4;
        var all = new List<(double, double)[]>();
        for (int i = before == now ? kSteps : 1; i <= kSteps; i++)
            all.Add(PathOf(w, stroke, facing, hand, before + (now - before) * i / kSteps).ToArray());
        return all;
    }

    public static Box BoundsOf(List<(double X, double Y)[]> paths, double width)
    {
        var all = paths.SelectMany(p => p).ToArray();
        if (all.Length == 0)
            return default;
        double half = width / 2;
        int x = (int)(all.Min(p => p.X) - half), y = (int)(all.Min(p => p.Y) - half);
        return new Box(x, y, (int)(all.Max(p => p.X) + half) - x + 1, (int)(all.Max(p => p.Y) + half) - y + 1);
    }

    public static bool Touches(List<(double X, double Y)[]> paths, double width, Box box)
    {
        double half = width / 2;
        foreach (var path in paths)
            for (int i = 0; i < path.Length; i++)
            {
                var (ax, ay) = path[Math.Max(0, i - 1)];
                var (bx, by) = path[i];
                int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay)) / 4));
                for (int n = 0; n <= steps; n++)
                {
                    double x = ax + (bx - ax) * n / steps, y = ay + (by - ay) * n / steps;
                    double dx = x - Math.Clamp(x, box.X, box.Right), dy = y - Math.Clamp(y, box.Y, box.Bottom);
                    if (dx * dx + dy * dy <= half * half)
                        return true;
                }
            }
        return false;
    }

    private static void Strike(WeaponSwing s)
    {
        var (w, stroke) = (s.Weapon, s.Stroke);
        var paths = Swept(s);
        var link = Game.Link;
        foreach (var foe in Game.Actors.OfType<Sprite>().Where(x => x.Exists && x.Floor == link.Floor).ToArray())
        {
            int k = foe.Slot;
            if (s.Struck.TryGetValue(k, out int at) && !(stroke.Every is { } every && s.Frame - at >= Math.Max(9, every)))
                continue;
            bool turns = w.Breaks && foe.GameType == SpriteId.CrystalSwitch;
            bool shot = stroke.Deflects && foe.IsShot;
            // (the castle's barrier falls by the Master Sword he has, whatever is in his hand)
            bool barrier = (stroke.Breaks ?? w.Breaks) && foe.GameType == SpriteId.AgahnimBarrier && Triforge.ZeldaGame.GearStory.StorySword is >= 2 and <= 4;
            if (!turns && !shot && !barrier && (!foe.IsAlive || !PerkRunner.IsFoe(foe) || stroke.Most is { } most && s.Struck.Count >= most && !s.Struck.ContainsKey(k)))
                continue;
            if (!Touches(paths, stroke.Width, PerkRunner.BodyOf(foe)))
                continue;
            if (turns)
            {
                s.Struck[k] = s.Frame;
                if (sprite_F[k] == 0)
                    sprite_F[k] = 15;   // (as a blow of the sword leaves it)
                continue;
            }
            if (shot)
            {
                s.Struck[k] = s.Frame;
                GameSound.Instance.PlayEffect(SoundEffect.Clank);
                foe.Remove();
                continue;
            }
            bool may = true;
            Call(w, "CanHit", () => may = w.CanHit?.Invoke(foe) != false);
            if (!may)
                continue;
            // (one stroke right after another: the blow before it is settled, so it does not shield the sprite)
            byte timer = sprite_hit_timer[k];
            if (timer is > 0 and < kSettles && sprite_give_damage[k] == 0)
                sprite_hit_timer[k] = 0;
            double much = stroke.Cuts * w.Power * s.Power * SwordPower;
            if (much <= 0 || !foe.HurtBy(Math.Clamp((int)Math.Round(much), 1, 127), stroke.Push > 0 ? link : null, stroke.Push))
            {
                sprite_hit_timer[k] = timer;
                if (much > 0)
                    continue;
            }
            else
                s_blows[k] = s;
            s.Struck[k] = s.Frame;
            s.Count++;
            ScoreRunner.HitBy(k, w.Name);
            FightDrawing.Attacked(k);
            if ((stroke.Gives ?? w.Gives) is { } gives)
                foe.Statuses.Give(gives, w.GivesFrames, link);
            Call(w, "Hit", () => { stroke.Hit?.Invoke(s, foe); w.Hit?.Invoke(s, foe); });
        }
        var reach = BoundsOf(paths, stroke.Width);
        if (reach.Width > 0)
            BlowRunner.Tell(s, BlowKind.OwnWeapon, reach, link.Floor, link, null, w, box => Touches(paths, stroke.Width, box));
        if ((stroke.Tool ?? w.Tool) is { } tool)
            ToolRunner.Along(ref s.ToolUse, tool, paths, stroke.Width, link.Floor, link);
        if (stroke.Breaks ?? w.Breaks)
            foreach (var path in paths)
                for (int i = 0; i < path.Length; i++)
                {
                    var (ax, ay) = path[Math.Max(0, i - 1)];
                    var (bx, by) = path[i];
                    int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay)) / 8));
                    for (int n = 0; n <= steps; n++)
                    {
                        int x = (int)(ax + (bx - ax) * n / steps), y = (int)(ay + (by - ay) * n / steps);
                        WorldRegistry.Instance.Break(x, y, link.Floor);
                        // a room's curtains, the doors a sword cuts (in the room he is in)
                        if (player_is_indoors != 0 && x >> 9 == link_x_coord >> 9 && y >> 9 == link_y_coord >> 9)
                            ZeldaGame.Dungeon.Slash((y - 4 & 0x1f8) << 3 | (x - 4 & 0x1f8) >> 3);
                    }
                }
    }

    /// <summary>A sprite is about to lose health: whose blow it is, and by what it is made of.</summary>
    public static void Striking(DamageArgs a)
    {
        if (a.Sprite == null || !s_blows.Remove(a.Sprite.Slot, out var s) || a.DamageClass >= 0 || a.Status != null)
            return;
        a.OwnWeapon = s.Weapon;
        a.Swing = s;
        if (s.Weapon.Element is { } element)
        {
            double times = TraitRunner.TimesAgainst(a.Sprite.Slot, element);
            a.Amount = times <= 0 ? 0 : Math.Max(1, (int)Math.Round(a.Amount * times));
        }
        Call(s.Weapon, "Striking", () => s.Weapon.Striking?.Invoke(s, a));
    }

    public static bool Any => s_blows.Count != 0;

    // ---- each frame

    public static void AfterFrame()
    {
        if (main_module_index is 0 or 1)
        {
            Forget();
            s_blows.Clear();
            return;
        }
        if (Array.Exists(s_hands, h => h.Last != null || h.Swing != null))
            LinkMoves.Each(AfterFrameOfOne);
    }

    private static void AfterFrameOfOne()
    {
        if (Swing is { } s)
        {
            if (s.Stroke.Draw is { } draw) Call(s.Weapon, "Draw", () => draw(s));
            else DrawReady(s);
            return;
        }
        if (s_last == null || !WorldRegistry.Instance.IsPlaying || ModHost.Enemies.AllHeld)
            return;
        if (s_left > 0 && --s_left == 0)
            s_next = 0;
        bool held = s_button != 0 && ((int)s_held & s_button) != 0;
        if (held && s_last.Charged != null)
        {
            if (Game.Link.CurrentMove != null)
                return;
            if (++s_charge == Math.Max(1, s_last.ChargeFrames) && s_last.ChargedSound is { } sound)
                GameSound.Instance.PlayEffect(sound);
            if (s_last.ShowsCharging && s_charge > 4)
                DrawHeld(s_last);
        }
        else
        {
            if (s_charge > 0 && s_charge >= s_last.ChargeFrames && s_last.Charged is { } charged)
                Ask(s_last, charged);
            s_charge = 0;
            if (!held)
                s_button = 0;
        }
    }

    // ---- how it looks

    public static void DrawReady(WeaponSwing s) => DrawStroke(s.Weapon, s.Stroke, s.Facing, HandOf(s), s.Part, Game.Link.Y + 24, Game.Link.Floor);

    public static void DrawStroke(ModWeapon w, WeaponStroke stroke, Facing facing, (double X, double Y) hand, double now, double feet, int floor)
    {
        double step = 1.0 / Math.Max(1, stroke.Frames - 1);
        double part = Math.Max(0, now - step);   // (the frame has been counted on already)
        for (int i = Math.Max(0, stroke.Trail); i >= 0; i--)
        {
            double at = part - i * step * 0.7;
            if (at < 0 && i > 0)
                continue;
            Draw(w, facing, PathOf(w, stroke, facing, hand, Math.Max(0, at)), now, stroke.Shape != null, i == 0 ? 1 : 0.45 / (i + 0.5), feet, floor);
        }
    }

    private static void DrawHeld(ModWeapon w)
    {
        var f = Game.Link.Facing;
        var hand = HandAt(f);
        double shake = s_charge >= w.ChargeFrames ? Math.Sin(s_charge) * 0.8 : 0;
        bool bends = w.Image == null && w.Link != null;
        Draw(w, f, new[] { hand, Place(f, hand, bends ? 14 : Length(w) + shake, 0) }, 0, bends, 1, Game.Link.Y + 24, Game.Link.Floor, s_charge >= w.ChargeFrames && (s_charge & 8) != 0);
    }

    private static void Draw(ModWeapon w, Facing facing, IReadOnlyList<(double X, double Y)> path, double part, bool bends, double opacity, double feet, int floor, bool flash = false)
    {
        var ready = w.Style ?? new PictureStyle();
        void Put(ModImage image, int frame, double gx, double gy, double x, double y, double angle, double longer = 1)
        {
            // above his hand it is behind him, below in front
            double foot = Math.Sin(angle) < -0.5 || facing == Facing.Up && Math.Sin(angle) < 0.2 ? feet - 6 : feet + 2;
            GraphicsRegistry.Instance.DrawWorld(image, frame, x - gx, y - gy, ready with
            {
                Angle = ready.Angle + angle * 180 / Math.PI, ScaleX = ready.ScaleX * longer, PivotX = gx, PivotY = gy, Opacity = ready.Opacity * opacity,
                FootY = foot - (y - gy), Stands = true, Flash = ready.Flash || flash, Priority = floor == 0 ? 2 : ready.Priority,
            });
        }
        if (!bends)
        {
            var image = w.Image ?? WeaponPictures.Blade;
            var (hx, hy) = path[0];
            var (tx, ty) = path[^1];
            double angle = Math.Atan2(ty - hy, tx - hx), far = Math.Sqrt((tx - hx) * (tx - hx) + (ty - hy) * (ty - hy)), length = Math.Max(1, image.FrameWidth - w.GripX);
            // Keep the tip at the hit point. A separate handle takes up the extra reach for fixed-size pixel art.
            double back = Math.Min(0, far - length);
            double scale = Math.Max(1, far / length);
            if (w.DrawAtGrip) { back = 0; scale = 1; }
            else if (w.Handle is { } shaft && far > length)
            {
                back = far - length;
                Put(shaft, 0, 0, shaft.FrameHeight / 2.0, hx, hy, angle, back / shaft.FrameWidth);
                scale = 1;
            }
            Put(image, Math.Min(image.FrameCount - 1, (int)(part * image.FrameCount)), w.GripX, w.GripY ?? image.FrameHeight / 2.0,
                hx + Math.Cos(angle) * back, hy + Math.Sin(angle) * back, angle, scale);
            return;
        }
        var piece = w.Link ?? WeaponPictures.Cord;
        double left = 0, each = Math.Max(1, piece.FrameWidth - 1);
        for (int i = 1; i < path.Count; i++)
        {
            var (ax, ay) = path[i - 1];
            var (bx, by) = path[i];
            double far = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            if (far < 0.01)
                continue;
            double angle = Math.Atan2(by - ay, bx - ax);
            for (; left < far; left += each)
                Put(piece, 0, piece.FrameWidth / 2.0, piece.FrameHeight / 2.0, ax + (bx - ax) * left / far, ay + (by - ay) * left / far, angle);
            left -= far;
        }
        if (w.Image is { } end && path.Count > 1)   // (a whip's tip, a flail's ball)
        {
            var (ax, ay) = path[^2];
            var (bx, by) = path[^1];
            Put(end, 0, w.GripX, w.GripY ?? end.FrameHeight / 2.0, bx, by, Math.Atan2(by - ay, bx - ax));
        }
    }

    // ---- kept

    // (what is on which button is in the game file's part of the state)
    internal sealed record Kept(string Last, int Next, int Left, int Charge, int Button, int Held,
                                int Stroke, int Index, int Frame, int Facing, double Power, int Count, int[] Struck, bool Again, bool WithButton, Kept[] Others = null);

    public static Kept Keep()
    {
        if (s_on.Count == 0 && !Array.Exists(s_hands, h => h.Last != null))
            return null;
        var others = s_hands[1..].Select(h => h.Last == null && h.Swing == null && h.Held == 0 ? null : KeepOne(h)).ToArray();
        return KeepOne(s_hands[0]) with { Others = Array.TrueForAll(others, o => o == null) ? null : others };
    }

    private static Kept KeepOne(Hands h)
    {
        var s = h.Swing;
        return new(h.Last?.FullId, h.Next, h.Left, h.Charge, h.Button, (int)h.Held, s == null ? -1 : NumberOf(s),
            s?.Index ?? -1, s?.Frame ?? 0, (int)(s?.Facing ?? 0), s?.Power ?? 1, s?.Count ?? 0, s?.Struck.SelectMany(p => new[] { p.Key, p.Value }).ToArray(), s?.Next == true, s?.WithButton == true);
    }

    // (one from elsewhere cannot be found again: the state stops it)
    private static int NumberOf(WeaponSwing s) => s.Index >= 0 ? s.Index : s.Stroke == s.Weapon.Charged ? 1000 : s.Stroke == s.Weapon.Dash ? 1001 : -1;

    public static void PutBack(Kept kept)
    {
        Forget();
        s_blows.Clear();
        FromFileData();
        for (int i = 0; i < s_hands.Length; i++)
            if ((i == 0 ? kept : kept?.Others?.ElementAtOrDefault(i - 1)) is { } one)
                PutBackOne(s_hands[i], one);
    }

    private static void PutBackOne(Hands h, Kept kept)
    {
        h.Held = (Buttons)kept.Held;
        if (WeaponRegistry.Instance.Find(kept.Last) is not { } w)
            return;
        (h.Last, h.Next, h.Left, h.Charge, h.Button) = (w, kept.Next, kept.Left, kept.Charge, kept.Button);
        var stroke = kept.Stroke switch { 1000 => w.Charged, 1001 => w.Dash, >= 0 when kept.Stroke < w.Strokes.Count => w.Strokes[kept.Stroke], _ => null };
        if (stroke == null)
            return;
        h.Swing = new WeaponSwing(w, stroke, kept.Index) { Frame = kept.Frame, Facing = (Facing)kept.Facing, Power = kept.Power, Count = kept.Count, Next = kept.Again, WithButton = kept.WithButton };
        for (int i = 0; i + 1 < (kept.Struck?.Length ?? 0); i += 2)
            h.Swing.Struck[kept.Struck[i]] = kept.Struck[i + 1];
    }

    public static void ToFileData()
    {
        if (s_on.Count == 0) ModLoader.CoreFileData.Remove(kFile);
        else ModLoader.CoreFileData.Set(kFile, s_on.ToDictionary(p => p.Key.ToString(), p => p.Value));
        if (s_given.Count == 0) ModLoader.CoreFileData.Remove(kGiven);
        else ModLoader.CoreFileData.Set(kGiven, s_given.Order(StringComparer.Ordinal).ToArray());
    }

    /// <summary>A game file starts: what is on which button.</summary>
    public static void FromFileData()
    {
        s_on.Clear();
        s_given.Clear();
        foreach (var (b, id) in ModLoader.CoreFileData.Get<Dictionary<string, string>>(kFile, null) ?? new())
            if (int.TryParse(b, out int button))
                s_on[button] = id;
        s_given.UnionWith(ModLoader.CoreFileData.Get<string[]>(kGiven, null) ?? Array.Empty<string>());
        foreach (var (b, id) in s_first)
            if (!s_given.Contains(id) && (s_on.ContainsValue(id) || s_on.TryAdd(b, id)))
                s_given.Add(id);
    }
}

/// <summary>Pictures for weapons without their own, made here.</summary>
internal static class WeaponPictures
{
    public static ModImage Blade { get; } = Of(
        ".##......................",
        ".#y#####################.",
        "#byyoooooooooooooooooooo#",
        "#byy--------------------#",
        ".#y#####################.",
        ".##......................");
    public static ModImage Cord { get; } = Of("####", "#bb#", "####");

    private static ModImage Of(params string[] rows)
    {
        int w = rows[0].Length;
        var px = new uint[w * rows.Length];
        for (int i = 0; i < px.Length; i++)
            px[i] = rows[i / w][i % w] switch { '#' => 0xff302028, 'o' => 0xfff8f0e8, '-' => 0xffc8b0a0, 'y' => 0xff40b0e0, 'b' => 0xff305890, _ => 0u };
        return new ModImage(w, rows.Length, px);
    }
}
