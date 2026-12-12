using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>What a gravestone does when Link moves it.</summary>
public enum GraveKind
{
    /// <summary>Pushed aside.</summary>
    Pushed = 0,
    /// <summary>Moved by dashing into it with the boots: it opens its area's event (a hole under it).</summary>
    Dashed = 1,
    /// <summary>Pushed aside with the secret's sound.</summary>
    PushedWithSecret = 2,
}

/// <summary>A gravestone Link can move: its top left in the world (pixels) and what it does.</summary>
/// <param name="X">Its top left, x (world pixels).</param>
/// <param name="Y">Its top left, y (world pixels).</param>
/// <param name="Kind">What it does when moved.</param>
public readonly record struct Grave(int X, int Y, GraveKind Kind);

/// <summary>
/// The gravestones Link can move (Game.World.Graves): the game's fifteen, or a list of one's own (any number, in any
/// area: each stone's 2 x 2 tiles must be a gravestone's on the map).
/// </summary>
public sealed class GraveRegistry
{
    internal static readonly GraveRegistry Instance = new();

    private GraveRegistry() { }

    /// <summary>The stones Link can move now.</summary>
    public IReadOnlyList<Grave> All => From(Triforge.ZeldaGame.Ancilla.Gravestones ?? Triforge.ZeldaGame.Ancilla.GameGravestones());

    /// <summary>The game's own stones.</summary>
    public IReadOnlyList<Grave> Original => From(Triforge.ZeldaGame.Ancilla.GameGravestones());

    /// <summary>The stones Link can move, instead of the game's.</summary>
    public void Set(IEnumerable<Grave> graves) =>
        Triforge.ZeldaGame.Ancilla.Gravestones = graves.Select(g => new[] { g.X, g.Y, (int)g.Kind }).ToArray();

    /// <summary>One stone more.</summary>
    public void Add(Grave grave) => Set(All.Append(grave));

    /// <summary>The stone whose top left is at (x, y) taken away.</summary>
    public void Remove(int x, int y) => Set(All.Where(g => g.X != x || g.Y != y));

    /// <summary>The game's stones back.</summary>
    public void Reset() => Triforge.ZeldaGame.Ancilla.Gravestones = null;

    private static IReadOnlyList<Grave> From(int[][] g) =>
        g.Where(s => s is { Length: 3 }).Select(s => new Grave(s[0], s[1], (GraveKind)Math.Clamp(s[2], 0, 2))).ToList();
}
