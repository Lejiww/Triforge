using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// What an overworld secret is: one of the specials named here (the game's codes 0x80 on), or an item drop (the game's
/// codes 0x01-0x7F, as <c>(SecretKind)code</c>).
/// </summary>
public enum SecretKind
{
    /// <summary>A hole opens (a bush or rock over a way down).</summary>
    Hole = 0x80,
    /// <summary>A warp tile to the other world (as under the dark world's rocks).</summary>
    Warp = 0x82,
    /// <summary>A staircase down.</summary>
    Staircase = 0x84,
    /// <summary>A cave mouth a bomb opens.</summary>
    Bombable = 0x86,
    /// <summary>A switch.</summary>
    Switch = 0x88,
}

/// <summary>An overworld secret: what lies under a bush, rock or patch of ground at a tile of an area (16-pixel tiles
/// from the area's top left, 0-63) — an item drop (the game's codes 0x01-0x7F) or a <see cref="SecretKind"/>.</summary>
/// <param name="X">Its place, x (16-pixel tiles from the area's top left).</param>
/// <param name="Y">Its place, y.</param>
/// <param name="What">What it is.</param>
/// <param name="TopBit">The game data's top bit of its place, kept as written (the game reads the place without it).</param>
public sealed record OverworldSecret(int X, int Y, SecretKind What, bool TopBit = false);

/// <summary>
/// The overworld's secrets (kOverworldSecrets), area by area: read them, add, take away or replace them.
/// Areas: the game's 0x00-0x7F (plus 0x40 in the Dark World; a large area's top left one). Changes count from the next
/// lift, cut or bomb; <see cref="Reset"/> gives an area its own back.
/// <para>The game's secrets a bomb opens, read only (nothing revealed): in a room its breakable walls not yet
/// blown (the doors of type 0x28 / 0x2A / 0x2E, as Bomb_CheckForDestructibles finds them), outdoors the area's bombable
/// cave mouths not yet opened (its secrets 0x84, as Overworld_RevealSecret reads them).</para>
/// </summary>
public sealed partial class SecretRegistry
{
    private List<OverworldSecret>[] s_game;   // the game's, read once
    private readonly Dictionary<int, List<OverworldSecret>> s_changed = new();

    private void ReadGame()
    {
        if (s_game != null)
            return;
        var places = new OverworldPlaces(GameData.Instance.Assets);
        s_game = new List<OverworldSecret>[128];
        for (int a = 0; a < 128; a++)
            s_game[a] = places.Secrets(a).ToList();
    }

    private void Check(int area)
    {
        if (area < 0 || area >= 128)
            throw new ArgumentOutOfRangeException(nameof(area));
    }

    /// <summary>An area's secrets now.</summary>
    public IReadOnlyList<OverworldSecret> Get(AreaId area)
    {
        Check((int)area);
        ReadGame();
        return s_changed.TryGetValue((int)area, out var l) ? l.ToList() : s_game[(int)area].ToList();
    }

    /// <summary>The game's own secrets of an area.</summary>
    public IReadOnlyList<OverworldSecret> Original(AreaId area)
    {
        Check((int)area);
        ReadGame();
        return s_game[(int)area].ToList();
    }

    /// <summary>Gives an area these secrets (in place of all its own).</summary>
    public void Set(AreaId area, IEnumerable<OverworldSecret> secrets)
    {
        Check((int)area);
        ReadGame();
        s_changed[(int)area] = secrets.Select(s => s with { X = s.X & 63, Y = s.Y & 63, What = (SecretKind)((int)s.What & 0xff) }).ToList();
        Write();
    }

    /// <summary>Puts a secret at a tile (the one already there replaced).</summary>
    public void Add(AreaId area, int x, int y, SecretKind what)
    {
        var l = Get(area).Where(s => s.X != x || s.Y != y).ToList();
        l.Add(new OverworldSecret(x, y, what));
        Set(area, l);
    }

    /// <summary>Takes away the secret at a tile.</summary>
    public void Remove(AreaId area, int x, int y) => Set(area, Get(area).Where(s => s.X != x || s.Y != y));

    /// <summary>Gives an area its own secrets back.</summary>
    public void Reset(AreaId area)
    {
        Check((int)area);
        if (s_changed.Remove((int)area))
            Write();
    }

    // the tables rebuilt: each area's list, [pos lo, pos hi, what] until 0xFFFF; an area without any points at an end
    private void Write()
    {
        var offs = new byte[256];
        var data = new List<byte>();
        var empty = new List<int>();
        for (int a = 0; a < 128; a++)
        {
            var l = s_changed.TryGetValue(a, out var c) ? c : s_game[a];
            if (l.Count == 0)
            {
                empty.Add(a);
                continue;
            }
            offs[a * 2] = (byte)data.Count;
            offs[a * 2 + 1] = (byte)(data.Count >> 8);
            foreach (var s in l)
            {
                int pos = (s.Y * 64 + s.X) * 2;
                data.AddRange(new[] { (byte)pos, (byte)(pos >> 8), (byte)s.What });
            }
            data.Add(0xff);
            data.Add(0xff);
        }
        int end = data.Count;
        data.Add(0xff);
        data.Add(0xff);
        foreach (int a in empty)
        {
            offs[a * 2] = (byte)end;
            offs[a * 2 + 1] = (byte)(end >> 8);
        }
        GameData.Instance.Assets.Replace("kOverworldSecrets_Offs", offs);
        GameData.Instance.Assets.Replace("kOverworldSecrets", data.ToArray());
    }
}
