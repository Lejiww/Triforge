using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>
/// The players the computer plays, each with a Link of his own (mods bring them in, Game.Players.AddComputer). Who there is, is the game's: a state has
/// them, and every device of a game on the network has the same. What they hold comes with each frame as the other players' buttons do
/// (<see cref="Replay.Others"/>): a replay and the network's other devices have it from there, whatever their mods say.
/// </summary>
public static class ComputerPlayers
{
    /// <summary>One of them.</summary>
    public sealed class One
    {
        public long Id { get; init; }        // (never the same twice: a mod keeps hold of him by it)
        public int Slot { get; init; }       // 0-2: how a frame's word names him
        public int Color { get; init; }
        public string Name { get; init; }
        public string Owner { get; init; }   // the mod that brought him in
        public int Held { get; set; }        // what the mod wants him to hold, on the device that has the game
    }

    public const int Most = Partners.Most - 1;

    private static readonly List<One> s_all = new();
    private static long s_last = DateTime.UtcNow.Ticks;

    /// <summary>Those there are, in the order they came: in the game already, or about to come in.</summary>
    public static IReadOnlyList<One> All => s_all;

    /// <summary>One more; null: there is no place, or no file is played.</summary>
    public static One Add(int color, string name, string owner)
    {
        if (!Partners.FilePlayed && !Partners.StartsAgain || LocalPlayers.Persons + s_all.Count >= Partners.Most)
            return null;
        // (not the place of one who has just left, as long as his Link is there)
        var one = new One { Id = ++s_last, Slot = Enumerable.Range(0, Most).Where(n => !s_all.Exists(o => o.Slot == n)).MinBy(n => Partners.LinkOfComputer(n) >= 0), Color = color, Name = name, Owner = owner };
        s_all.Add(one);
        return one;
    }

    public static One Of(long id) => s_all.Find(o => o.Id == id);
    public static One InSlot(int slot) => slot < 0 ? null : s_all.Find(o => o.Slot == slot);

    public static void Remove(long id) => s_all.RemoveAll(o => o.Id == id);

    /// <summary>Those of a mod go with it; null: all of them (the title, another game).</summary>
    public static void Clear(string owner = null) => s_all.RemoveAll(o => owner == null || o.Owner == owner);

    /// <summary>For a state.</summary>
    public static One[] Keep() => s_all.Count == 0 ? null : s_all.Select(o => new One { Id = o.Id, Slot = o.Slot, Color = o.Color, Name = o.Name, Owner = o.Owner, Held = o.Held }).ToArray();

    /// <summary>A state was put back: those it has, as far as their mods are here.</summary>
    public static void PutBack(One[] kept, Func<string, bool> isHere)
    {
        s_all.Clear();
        foreach (var o in kept ?? Array.Empty<One>())
            if (o.Slot is >= 0 and < Most && s_all.Count < Most && InSlot(o.Slot) == null && isHere(o.Owner))
            {
                s_all.Add(o);
                s_last = Math.Max(s_last, o.Id);
            }
    }
}
