using Triforge.Api;

namespace SmallQuest;

/// <summary>
/// The Hollow's boss: it floats toward Link and hurts on touch; weapons go through it unless the Bell stunned it.
/// Its own hit points: the game's health is kept full, each hit taken off its own, so that it dies as a boss
/// (<see cref="GameEffects.DefeatBoss"/>: the explosions, then the heart container).
/// </summary>
internal sealed class Warden : ModSpriteType
{
    private const int HitPoints = 24, Full = 200, StunFrames = 180;

    private sealed class State { public int Hits = HitPoints, Stunned, Back, Step; public bool Beaten; }

    private static readonly List<Sprite> s_live = new();
    private readonly ModImage _calm = SmallQuestMod.Square(32, 32, 0xff8030a0), _stunned = SmallQuestMod.Square(32, 32, 0xffc0c0c0);

    public override string Id => "Warden";
    public override int Health => Full;
    public override int ContactDamage => 2;
    public override HitBoxShape? HitBoxShape => Triforge.Api.HitBoxShape.Box32x28;
    public override bool StaysOffScreen => true;

    /// <summary>The Warden beaten (its explosions over).</summary>
    public event Action Beaten;

    /// <summary>Whether it was beaten already in this game file: it does not come back then.</summary>
    public Func<bool> IsBeaten { get; set; } = () => false;

    /// <summary>The Bell rung at (x, y): a Warden within six tiles is stunned.</summary>
    public static void Ring(int x, int y)
    {
        foreach (var s in s_live)
            if (s.Exists && Math.Abs(s.X - x) < 96 && Math.Abs(s.Y - y) < 96)
                s.Data<State>().Stunned = StunFrames;
    }

    public override void OnSpawn(Sprite sprite)
    {
        if (IsBeaten()) { sprite.Remove(); return; }
        s_live.RemoveAll(s => !s.Exists);
        s_live.Add(sprite);
        sprite.Invincible = true;
    }

    public override void Update(Sprite s)
    {
        var st = s.Data<State>();
        if (st.Beaten) return;
        if (st.Stunned > 0) st.Stunned--;
        s.Invincible = st.Stunned == 0;   // weapons go through it unless it is stunned
        // the game's rules of contact: Link's weapons hurt it, its touch hurts him (then it draws back a while)
        if (s.CheckContactWithLink()) st.Back = 60;
        // hits taken this frame
        if (s.Health < Full)
        {
            st.Hits -= Full - s.Health;
            s.Health = Full;
            if (st.Hits <= 0)
            {
                st.Beaten = true;
                Game.Effects.DefeatBoss(s, heartContainer: true, died: () => Beaten?.Invoke());
                return;
            }
        }
        // stunned it waits; else a step every other frame, toward Link or away from him after a touch
        if (st.Stunned > 0 || ++st.Step % 2 != 0) return;
        int way = st.Back > 0 ? -1 : 1;
        if (st.Back > 0) st.Back--;
        s.X += way * Math.Sign(Game.Link.X - s.X);
        s.Y += way * Math.Sign(Game.Link.Y - s.Y);
    }

    public override void Draw(Sprite s) =>
        Game.Graphics.DrawWorld(s.Data<State>().Stunned > 0 ? _stunned : _calm, 0, s.X - 8, s.Y - 16);
}
