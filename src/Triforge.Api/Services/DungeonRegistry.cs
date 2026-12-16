using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The dungeons (<see cref="WorldRegistry.Dungeons"/>): the game's 14 by the game's number (0 the sewers, 1 Hyrule
/// Castle, 2 Eastern Palace, 3 Desert Palace, 4 Agahnim's Tower, 5 Swamp Palace, 6 Palace of Darkness, 7 Misery Mire,
/// 8 Skull Woods, 9 Ice Palace, 10 Tower of Hera, 11 Thieves' Town, 12 Turtle Rock, 13 Ganon's Tower), with their
/// prizes (<see cref="Dungeon.Prize"/>: any dungeon may give any pendant or crystal; the boss drops it, the dungeon
/// counts as done once Link has it, a crystal where no maiden waits takes Link out like a pendant) and small keys
/// (one count for all with <see cref="UseUniversalKeys"/>), and the mods' dungeons (<see cref="Mods"/>; one is made
/// with ModContext.CreateDungeon).
/// <code>Game.World.Dungeons[DungeonId.EasternPalace].Prize = DungeonPrize.Crystal(7);</code>
/// </summary>
public sealed partial class DungeonRegistry : IReadOnlyList<Dungeon>
{
    /// <summary>The one DungeonRegistry (<c>Game</c> gives it).</summary>
    internal static readonly DungeonRegistry Instance = new();

    private DungeonRegistry() { }

    private readonly Dungeon[] _game = Enumerable.Range(0, 14).Select(i => new Dungeon((DungeonId)i)).ToArray();

    /// <summary>A dungeon of the game: <c>Game.World.Dungeons[DungeonId.EasternPalace]</c>.</summary>
    public Dungeon this[DungeonId dungeon] => (int)dungeon is >= 0 and < 14 ? _game[(int)dungeon]
        : throw new ArgumentOutOfRangeException(nameof(dungeon), dungeon, "a game's dungeon (a mod's: Mods)");

    Dungeon IReadOnlyList<Dungeon>.this[int index] => _game[index];

    /// <summary>The game's dungeons: 14.</summary>
    public int Count => _game.Length;

    /// <summary>The game's dungeons, by number.</summary>
    public IEnumerator<Dungeon> GetEnumerator() => ((IEnumerable<Dungeon>)_game).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    private readonly List<ModDungeon> s_all = new();

    /// <summary>The mods' dungeons.</summary>
    public IReadOnlyList<ModDungeon> Mods => s_all;

    /// <summary>The mod's dungeon Link is in, or null.</summary>
    public ModDungeon CurrentMod => s_all.FirstOrDefault(d => d.IsCurrent);

    internal ModDungeon Create(Mod mod, string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"Invalid dungeon id '{id}'");
        if (s_all.Any(d => d.Mod == mod && d.Id == id))
            throw new ArgumentException($"Dungeon '{id}' already exists");
        int n = DungeonStore.FirstModDungeon + s_all.Count;
        if (n > DungeonStore.LastModDungeon)
            throw new InvalidOperationException("No dungeon number left");
        var d = new ModDungeon(mod, id, n) { Name = id };
        s_all.Add(d);
        ModHost.Menus.ModDungeonMap = DungeonMapScreen.Open;
        return d;
    }

    /// <summary>
    /// A dungeon of the game data's own, of no mod (a GD Editor project's; a mod makes its own with
    /// ModContext.CreateDungeon): the one of that id again when it exists, null when no number is left.
    /// </summary>
    public ModDungeon CreateForData(string id, string name)
    {
        if (s_all.Any(d => d.Mod == null && d.Id == id)) return s_all.First(d => d.Mod == null && d.Id == id);
        int n = DungeonStore.FirstModDungeon + s_all.Count;
        if (n > DungeonStore.LastModDungeon) return null;
        var d = new ModDungeon(null, id, n) { Name = name };
        s_all.Add(d);
        ModHost.Menus.ModDungeonMap = DungeonMapScreen.Open;
        return d;
    }

    // Kept with the game file by their full ids (the numbers depend on the mods' load order).
    internal void ToFileData()
    {
        if (s_all.Count == 0)
            return;
        ModLoader.CoreFileData.Set("Dungeons", s_all.ToDictionary(d => d.FullId,
            d => new[] { (int)DungeonStore.GetKeys(d.EntranceValue), DungeonStore.Items.TryGetValue(d.Number, out byte b) ? b : 0 }));
        ModLoader.CoreFileData.Set("Dungeons.Visited", s_all.ToDictionary(d => d.FullId,
            d => d.Visited.SelectMany(kv => new[] { kv.Key, kv.Value }).ToArray()));
    }

    // The rooms Link enters in a mod's dungeon, with the floor he is on, for its map.
    internal void RoomEntered(int room)
    {
        if (CurrentMod is { } d)
            d.Visited[room] = (sbyte)dung_cur_floor;
    }

    internal void FromFileData()
    {
        DungeonStore.Keys.Clear();
        DungeonStore.Items.Clear();
        foreach (var d in s_all)
            d.Visited.Clear();
        if (s_all.Count == 0)
            return;
        if (ModLoader.CoreFileData.Get<Dictionary<string, int[]>>("Dungeons.Visited") is { } visited)
            foreach (var d in s_all)
                if (visited.TryGetValue(d.FullId, out var v))
                    for (int i = 0; i + 1 < v.Length; i += 2)
                        d.Visited[v[i]] = v[i + 1];
        var f = ModLoader.CoreFileData.Get<Dictionary<string, int[]>>("Dungeons");
        if (f == null)
            return;
        foreach (var d in s_all)
            if (f.TryGetValue(d.FullId, out var v) && v.Length == 2)
            {
                DungeonStore.Keys[d.Number] = (byte)v[0];
                DungeonStore.Items[d.Number] = (byte)v[1];
            }
    }
}
