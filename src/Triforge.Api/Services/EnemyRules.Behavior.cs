using System;
using System.Collections.Generic;
using System.Linq;

using Triforge.Modding;

namespace Triforge.Api;

public sealed partial class EnemyRules
{
    /// <summary>
    /// <see cref="SpriteId.DialogueTester"/>, which the game never shows, is a green eyegore of those that copy Link's
    /// steps, wherever it is put; the eyegores themselves never do any more (the game: every eyegore of four rooms copies
    /// him, none elsewhere). The Enemizer's mimics.
    /// </summary>
    public bool CopyingEyegores { get => ModHost.Enemies.CopyingEyegores; set => ModHost.Enemies.CopyingEyegores = value; }

    /// <summary>The terrorpins walk at random, as their code meant (the game's: they always turn to Link).</summary>
    public bool TerrorpinsWander { get => ModHost.Enemies.TerrorpinsWander; set => ModHost.Enemies.TerrorpinsWander = value; }

    /// <summary>A kodongo stopped by 32 walls is gone (the game's looks for a way for ever: the game stops if it has none,
    /// where a mod puts it).</summary>
    public bool KodongosGiveUp { get => ModHost.Enemies.KodongosGiveUp; set => ModHost.Enemies.KodongosGiveUp = value; }

    /// <summary>
    /// What the rabbit of the haunted grove says: it waits for Link to touch it, says it, then runs away; null: the
    /// game's, silent, which runs away once Link comes near the flute boy.
    /// </summary>
    public Message GroveRabbitSays
    {
        get => ModHost.Enemies.GroveRabbitSays is > 0 and var n ? TextRegistry.Instance.Find((MessageId)n) : null;
        set => ModHost.Enemies.GroveRabbitSays = value?.Number ?? 0;
    }

    /// <summary>
    /// The types the game gives numbers of their own as they appear (by world: the octorok, the rat, the rope, the keese,
    /// the raven; by place: the hardhat beetle...) keep them, whatever their type's <see cref="SpriteType.Health"/> and
    /// <see cref="SpriteType.ContactDamage"/> say. False: a number given to a type is the number of all its sprites. The
    /// randomizers' ROMs: they write over the types' table only.
    /// </summary>
    public bool SetUpNumbersStay { get => ModHost.Enemies.SetUpNumbersStay; set => ModHost.Enemies.SetUpNumbersStay = value; }

    /// <summary>
    /// Where the flying tiles of the tile rooms rise from, in their order, in pixels in the room's quarter (a tile's
    /// middle: 16 apart); null: the game's 22.
    /// </summary>
    public IReadOnlyList<(int X, int Y)> FlyingTiles
    {
        get => ModHost.Enemies.FlyingTiles is { } t ? Enumerable.Range(0, t.Length / 2).Select(i => ((int)t[i], (int)t[t.Length / 2 + i])).ToArray() : null;
        set => ModHost.Enemies.FlyingTiles = value == null ? null
            : value.Count is < 1 or > 64 || value.Any(p => p.X is < 0 or > 255 || p.Y is < 0 or > 255) ? throw new ArgumentException("1-64 tiles, x and y 0-255")
            : value.Select(p => (byte)p.X).Concat(value.Select(p => (byte)p.Y)).ToArray();
    }

    /// <summary>The game's own behaviours of enemies back (<see cref="CopyingEyegores"/>, <see cref="TerrorpinsWander"/>,
    /// <see cref="KodongosGiveUp"/>, <see cref="GroveRabbitSays"/>, <see cref="FlyingTiles"/>).</summary>
    public void ResetBehavior()
    {
        CopyingEyegores = TerrorpinsWander = KodongosGiveUp = false;
        FlyingTiles = null;
        GroveRabbitSays = null;
    }
}
