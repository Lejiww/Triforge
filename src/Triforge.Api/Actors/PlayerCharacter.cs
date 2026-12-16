using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// Link, the player's character (<see cref="Game.Link"/>): where he is (world pixels, on the game's view, the world -
/// a mod's one too -, area or room, dungeon), what he is doing, health and counters, items (the game's and the
/// mods'), the Y item, equipment and progress. Health is in eighths of a heart (8 = one heart); positions are world
/// pixels (the top left of his 16 x 16 body, like the game's sprites).
/// </summary>
public sealed partial class PlayerCharacter : Creature
{
    /// <summary>The one PlayerCharacter (<c>Game</c> gives it).</summary>
    internal static readonly PlayerCharacter Instance = new();

    private PlayerCharacter() { }

    /// <summary>Always "Link".</summary>
    public override string Name => "Link";
    /// <summary>Always true: Link is never removed.</summary>
    public override bool Exists => true;
    /// <summary>Always <see cref="ActorKind.Player"/>.</summary>
    public override ActorKind Kind => ActorKind.Player;
    /// <summary>Always null: Link has no type.</summary>
    public override ActorType Type => null;

    /// <inheritdoc/>
    public override int VelocityX { get => (sbyte)link_actual_vel_x; set => link_actual_vel_x = (byte)Math.Clamp(value, -128, 127); }
    /// <inheritdoc/>
    public override int VelocityY { get => (sbyte)link_actual_vel_y; set => link_actual_vel_y = (byte)Math.Clamp(value, -128, 127); }
    /// <inheritdoc/>
    public override int VelocityZ { get => (sbyte)link_actual_vel_z; set => link_actual_vel_z = (byte)Math.Clamp(value, -128, 127); }

    /// <summary>The way Link faces. Set: he turns at once.</summary>
    public override Facing Facing
    {
        get => (Facing)(link_direction_facing >> 1 & 3);
        set => link_direction_facing = (byte)((int)value << 1);
    }

    /// <summary>His health is above 0.</summary>
    public override bool IsAlive => Health > 0;

    /// <summary>Moves him by his speed (whole pixels: 16 = one pixel); the game's own moves keep him out of walls.</summary>
    public override void Move()
    {
        X += VelocityX / 16;
        Y += VelocityY / 16;
    }

    /// <summary>His body, 16 x 16 at his feet.</summary>
    public override Box HitBox => new(X, Y + 8, 16, 16);

    /// <summary>
    /// Hurt as a sprite's touch hurts him, on the game's next frame (blinking, the sound, the game over at 0); his
    /// mail does not lessen it.
    /// </summary>
    public override void Damage(int amount)
    {
        int hp = Health;
        if (amount <= 0 || hp <= 0)
            return;
        int total = link_give_damage + amount;
        if (total >= hp)
        {
            // his last heart: the game falls him when the damage is his whole health (it counts in a byte, so more
            // could wrap round); with a mod's limits past 255, the rest off his health now
            if (hp > 255)
                Health = hp = 255;
            total = hp;
        }
        else if (total > 255)
        {
            Health = hp - (total - 255);
            total = 255;
        }
        link_give_damage = (byte)total;
    }

    /// <summary>Falls as when hurt past his last heart: the game over.</summary>
    public override void Kill() => Damage(Math.Max(1, Health));

    internal void RaiseDamaged(int amount) => OnDamaged?.Raise(new ActorEventArgs(this, amount));   // (none until a mod listens)
    internal void RaiseDied() => OnDied?.Raise(new ActorEventArgs(this));
}
