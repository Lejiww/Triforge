using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The mods' chance (<c>Game.Random</c>): a seeded generator of its own, apart from the game's (the game's rolls are
/// never used up by a mod, so the original game plays the same). Its state is part of the game: kept in the game file
/// when the game saves and with save states, so the same moment with the same buttons gives the same rolls on any PC.
/// A new game file seeds it from the game's own state at that moment; a mod may seed it itself (a race, a netplay
/// session: <c>Game.Random.Seed = 1234</c>). Use it, never <c>new System.Random()</c> nor the clock, for anything
/// that changes the game.
/// <code>
/// if (Game.Random.Chance(25)) Game.Link.Rupees += 5;
/// var way = Game.Random.Pick(new[] { Facing.Up, Facing.Down, Facing.Left, Facing.Right });
/// </code>
/// </summary>
public sealed class GameRandom
{
    /// <summary>The one GameRandom (<c>Game</c> gives it).</summary>
    internal static readonly GameRandom Instance = new();

    private GameRandom() => Seed = 0;

    private ulong _state;
    private long _seed;

    /// <summary>The seed it last started from (set: starts again from that seed, the same rolls follow).</summary>
    public long Seed
    {
        get => _seed;
        set { _seed = value; _state = (ulong)value; }
    }

    /// <summary>Where it is now, to save and put back (<see cref="Seed"/> starts a sequence, this resumes one).</summary>
    public ulong State { get => _state; set => _state = value; }

    // SplitMix64: integer arithmetic only, the same on every PC and every .NET.
    private ulong NextBits()
    {
        ulong z = _state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>A number from 0 to <paramref name="max"/> - 1 (0 when max is 0 or less).</summary>
    public int Next(int max) => max <= 0 ? 0 : (int)(NextBits() % (ulong)max);

    /// <summary>A number from <paramref name="min"/> to <paramref name="max"/> - 1 (min when max is not above it).</summary>
    public int Next(int min, int max) => max <= min ? min : min + (int)(NextBits() % (ulong)((long)max - min));

    /// <summary>A number from 0 (included) to 1 (excluded).</summary>
    public double NextDouble() => (NextBits() >> 11) * (1.0 / (1UL << 53));

    /// <summary>True <paramref name="percent"/> times in 100.</summary>
    public bool Chance(int percent) => Next(100) < percent;

    /// <summary>One of the items, each as likely (default when there are none).</summary>
    public T Pick<T>(IReadOnlyList<T> items) => items == null || items.Count == 0 ? default : items[Next(items.Count)];

    /// <summary>The items put in a random order, in place.</summary>
    public void Shuffle<T>(IList<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    // ---- kept with the game file (its save, save states): the engine's file data

    private sealed class Saved { public long Seed { get; set; } public ulong State { get; set; } }
    private const string kKey = "Random";

    /// <summary>A game file started (new, or loaded from its save, or a save state without the mods' part).</summary>
    internal void FileStarted()
    {
        var s = ModLoader.CoreFileData.Get<Saved>(kKey, null);
        if (s != null)
        {
            _seed = s.Seed;
            _state = s.State;
            return;
        }
        // a new file: seeded from the game's own state at that moment (its chance byte, its frame counter, the
        // file's name), so every game differs and the same moment gives the same seed
        ulong h = 0xCBF29CE484222325UL;
        void Mix(byte b) { h ^= b; h *= 0x100000001B3UL; }
        Mix(g_ram[0xFA1]);
        Mix(frame_counter);
        for (int i = 0; i < 12; i++)
            Mix(g_ram[0xF3D9 + i]);   // the file's name (the save block in WRAM, kSrmOffs_Name)
        Seed = (long)(h & 0x7FFFFFFFFFFFFFFFUL);
    }

    internal void ToFileData() => ModLoader.CoreFileData.Set(kKey, new Saved { Seed = _seed, State = _state });
}
