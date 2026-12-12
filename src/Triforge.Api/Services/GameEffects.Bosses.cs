using System;

namespace Triforge.Api;

// Game.Effects, the bosses: a mod's boss dies as the game's do.
public sealed partial class GameEffects
{
    /// <summary>One boss explosion over a sprite, with its sound, as the game's bosses make while they die.</summary>
    public void BossExplosion(Sprite boss)
    {
        ArgumentNullException.ThrowIfNull(boss);
        if (boss.Exists) Triforge.ZeldaGame.SpriteMain.ModBossExplosion(boss.Slot);
    }

    /// <summary>
    /// The heart container a boss leaves, dropped from the sprite: taking it ends the dungeon as the game's do (its
    /// prize falls in a room whose tag gives it: <see cref="RoomTag"/>'s prize tags; <see cref="ModDungeon.Prize"/>).
    /// The container, or null (no slot free).
    /// </summary>
    public Sprite BossHeartContainer(Sprite boss)
    {
        ArgumentNullException.ThrowIfNull(boss);
        if (!boss.Exists) return null;
        int j = Triforge.ZeldaGame.SpriteMain.ModBossHeartContainer(boss.Slot);
        return j >= 0 ? ActorTable.At(j) as Sprite : null;
    }

    /// <summary>
    /// A boss dies as the game's do: it stops hurting, explodes for a few seconds (an explosion every 12 frames), then is
    /// gone, leaves the boss's heart container (<paramref name="heartContainer"/>) and calls <paramref name="died"/>.
    /// For a mod's boss (<see cref="ModSpriteType"/>); the game's bosses die their own way.
    /// </summary>
    public void DefeatBoss(Sprite boss, bool heartContainer = true, Action died = null, int explosions = 12)
    {
        ArgumentNullException.ThrowIfNull(boss);
        if (!boss.Exists) return;
        boss.Harmless = true;
        boss.Invincible = true;
        int left = Math.Max(0, explosions), wait = 0;
        IDisposable sub = null;
        sub = EventHub.Instance.Frame.Ended.Subscribe(_ =>
        {
            if (!boss.Exists) { sub?.Dispose(); return; }
            if (wait-- > 0) return;
            wait = 12;
            if (left-- > 0) { BossExplosion(boss); return; }
            sub?.Dispose();
            if (heartContainer) BossHeartContainer(boss);
            boss.Remove();
            died?.Invoke();
        });
    }
}
