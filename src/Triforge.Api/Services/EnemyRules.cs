using System;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The damage the game's sprites deal Link by touch (<see cref="Game.Rules"/>): each damage group's (0-9: a sprite
/// type's <see cref="SpriteType.ContactDamage"/>) for each mail (0 green, 1 blue, 2 red), in eighths of a heart. A
/// type's own health and group are on the type (<c>Game.Sprites[SpriteId.X]</c>). The randomizers' Enemizer: damage.
/// <code>Game.Rules.Enemies[3, MailColor.Green] = 16;   // group 3 takes two hearts from the green mail</code>
/// </summary>
public sealed partial class EnemyRules
{
    /// <summary>The one EnemyRules (<c>Game</c> gives it).</summary>
    internal static readonly EnemyRules Instance = new();

    private EnemyRules() { }

    internal const int TypeCount = 243;

    /// <summary>How many damage groups there are (0-9).</summary>
    public int GroupCount => 10;

    /// <summary>A group's damage to Link in a mail, in eighths of a heart.</summary>
    public int this[int group, MailColor mail]
    {
        get => ModHost.Enemies.PlayerDamages?[Index(group, (int)mail)] ?? OriginalDamage(group, mail);
        set
        {
            var t = ModHost.Enemies.PlayerDamages ?? Original();
            t[Index(group, (int)mail)] = (byte)Math.Clamp(value, 0, 127);
            ModHost.Enemies.PlayerDamages = t;
        }
    }

    /// <summary>The game's own damage of a group for a mail.</summary>
    public int OriginalDamage(int group, MailColor mail) => Triforge.ZeldaGame.Sprite.GamePlayerDamage(group, Index(group, (int)mail) % 3);

    /// <summary>The game's own damages back (the types' numbers: <see cref="SpriteType.Reset"/>).</summary>
    public void Reset() => ModHost.Enemies.PlayerDamages = null;

    private int Index(int group, int mail) =>
        group is >= 0 and < 10 && mail is >= 0 and <= 2 ? group * 3 + mail : throw new ArgumentOutOfRangeException(nameof(group), "group 0-9, mail 0-2");

    private byte[] Original()
    {
        var t = new byte[GroupCount * 3];
        for (int i = 0; i < t.Length; i++)
            t[i] = (byte)OriginalDamage(i / 3, (MailColor)(i % 3));
        return t;
    }

    // the types' tables (SpriteType's numbers): the game's own of a type
    internal static int OriginalHealth(int type) => Triforge.ZeldaGame.ParallelWorlds.Health(type, Triforge.ZeldaGame.Sprite.kSpriteInit_Health[type]);
    internal static int OriginalBump(int type) => Triforge.ZeldaGame.Sprite.kSpriteInit_BumpDamage[type];
    internal static byte[] Health { get => ModHost.Enemies.SpriteHealth; set => ModHost.Enemies.SpriteHealth = value; }
    internal static byte[] Bump { get => ModHost.Enemies.SpriteBumpDamage; set => ModHost.Enemies.SpriteBumpDamage = value; }
}
