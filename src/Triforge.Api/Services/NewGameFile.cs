using System;
using System.Collections.Generic;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// What a new game file begins with (<c>Game.Story.NewFile</c>): its hearts, magic, rupees, bombs, arrows, Link's items
/// and equipment, his bottles, the story's step, written into the file as the name screen makes it (the game's own new file otherwise: three hearts,
/// nothing else). Each value left null keeps the game's.
/// </summary>
public sealed class NewGameFile
{
    internal static readonly NewGameFile Instance = new();
    private NewGameFile() { }

    private int? _hearts, _magic, _rupees, _bombs, _arrows;
    private readonly Dictionary<ItemId, int> _items = new();
    private readonly Dictionary<Equipment, int> _equipment = new();
    private readonly BottleContent[] _bottles = new BottleContent[4];
    private StoryProgress? _progress;

    /// <summary>
    /// The game's files begin outdoors, at tile (x, y) of an area of a world (null: the game's overworld; a mod's
    /// world: any of its areas), Link facing down and free at once, instead of the game's own start (the house, the
    /// sanctuary...). Every load of a file starts there (a game of one's own: its first map).
    /// </summary>
    public void StartOutdoors(ModWorld world, WorldCell area, int tileX, int tileY)
    {
        _outdoors = (world, area, tileX, tileY);
        Triforge.Modding.ModHost.Story.OutdoorStart = () =>
        {
            if (_outdoors is not { } o) return false;
            ModWorldRegistry.Instance.Pend(o.World, o.Area, o.X, o.Y);
            return true;
        };
    }

    /// <summary>The game's own start again (<see cref="StartOutdoors"/> undone).</summary>
    public void ClearOutdoorStart()
    {
        _outdoors = null;
        Triforge.Modding.ModHost.Story.OutdoorStart = null;
    }

    /// <summary>Where the files begin outdoors (<see cref="StartOutdoors"/>), or null: the game's start.</summary>
    public (ModWorld World, int Area, int X, int Y)? OutdoorStart => _outdoors;

    private (ModWorld World, int Area, int X, int Y)? _outdoors;

    /// <summary>A bottle at the start (0-3) and what it holds (<see cref="BottleContent.None"/>: no such bottle).</summary>
    public void SetBottle(int bottle, BottleContent content) { if (bottle is >= 0 and < 4) { _bottles[bottle] = content; Refresh(); } }
    /// <summary>The four bottles set.</summary>
    public IReadOnlyList<BottleContent> Bottles => _bottles;

    /// <summary>
    /// The starting point a file begun past the start (<see cref="Progress"/>) is at (the game's: 0, the house); a
    /// file at the story's start begins where <see cref="GameStory.FirstStart"/> says.
    /// </summary>
    public int? StartingPoint { get => _start; set { _start = value is int v && v > 0 ? v : null; Refresh(); } }
    private int? _start;

    /// <summary>
    /// The story's step the file begins at (null: the start). With it, the marks the game has made by then: the uncle's
    /// sword taken and his house left (step 1 and on), the priest's last words and Zelda at the sanctuary (2 and on).
    /// The items the step needs (the sword...) are given with <see cref="SetEquipment"/>.
    /// </summary>
    public StoryProgress? Progress { get => _progress; set { _progress = value is StoryProgress p && p > StoryProgress.Start ? (StoryProgress)Math.Clamp((int)p, 1, 3) : null; Refresh(); } }

    /// <summary>Heart containers (1-20; null: the game's three).</summary>
    public int? Hearts { get => _hearts; set { _hearts = value is int v ? Math.Clamp(v, 1, 20) : null; Refresh(); } }
    /// <summary>Magic (0-128, 128 the full meter; null: the game's none).</summary>
    public int? Magic { get => _magic; set { _magic = value is int v ? Math.Clamp(v, 0, 128) : null; Refresh(); } }
    /// <summary>Rupees (0-999).</summary>
    public int? Rupees { get => _rupees; set { _rupees = value is int v ? Math.Clamp(v, 0, 999) : null; Refresh(); } }
    /// <summary>Bombs (0-50).</summary>
    public int? Bombs { get => _bombs; set { _bombs = value is int v ? Math.Clamp(v, 0, 50) : null; Refresh(); } }
    /// <summary>Arrows (0-70).</summary>
    public int? Arrows { get => _arrows; set { _arrows = value is int v ? Math.Clamp(v, 0, 70) : null; Refresh(); } }

    /// <summary>An item of the Y button's at the start: its level (0: not owned; the bow 1-4, the boomerang 1-2...; the mushroom 1, the powder 2...).</summary>
    public void SetItem(ItemId item, int level) { if (item != ItemId.None) { _items[item] = Math.Clamp(level, 0, 4); Refresh(); } }
    /// <summary>A piece of equipment at the start: its level (the sword 0-4, the shield 0-3, the mail 0-2, the gloves 0-2; boots, flippers, moon pearl 0-1).</summary>
    public void SetEquipment(Equipment e, int level) { _equipment[e] = Math.Clamp(level, 0, 4); Refresh(); }
    /// <summary>The items and equipment set (to read them back).</summary>
    public IReadOnlyDictionary<ItemId, int> Items => _items;
    /// <summary>The equipment set with <see cref="SetEquipment"/> and its levels (to read them back); a piece never set is not in it.</summary>
    public IReadOnlyDictionary<Equipment, int> EquipmentLevels => _equipment;

    /// <summary>Everything back to the game's new file.</summary>
    public void Reset()
    {
        _hearts = _magic = _rupees = _bombs = _arrows = null;
        _items.Clear();
        _equipment.Clear();
        Array.Clear(_bottles);
        _progress = null;
        _start = null;
        Refresh();
    }

    private bool Any => _hearts != null || _magic != null || _rupees != null || _bombs != null || _arrows != null || _items.Count > 0 || _equipment.Count > 0
        || Array.Exists(_bottles, b => b != BottleContent.None) || _progress != null || _start != null;

    private void Refresh() => ModHost.Story.NewFile = Any ? Write : null;

    // a file's equipment bytes (from the file's start: the game's save layout, $7EF3xx)
    private static int Offset(Equipment e) => e switch
    {
        Equipment.Gloves => 0x354, Equipment.Boots => 0x355, Equipment.Flippers => 0x356, Equipment.MoonPearl => 0x357,
        Equipment.Sword => 0x359, Equipment.Shield => 0x35a, _ => 0x35b,
    };

    private void Write(byte[] s, int o)
    {
        if (_hearts is int h) s[o + 0x36c] = s[o + 0x36d] = (byte)(h * 8);
        if (_magic is int m) s[o + 0x36e] = (byte)m;
        if (_rupees is int r) { BitConverter.GetBytes((ushort)r).CopyTo(s, o + 0x360); BitConverter.GetBytes((ushort)r).CopyTo(s, o + 0x362); }
        if (_bombs is int b) s[o + 0x343] = (byte)b;
        if (_arrows is int a) s[o + 0x377] = (byte)a;
        foreach (var (item, level) in _items)
            if (item != ItemId.Bombs) s[o + 0x340 + (int)item - 1] = (byte)level;
        foreach (var (e, level) in _equipment) s[o + Offset(e)] = (byte)level;
        // the abilities the game gives with them when Link gets them (ItemReceipt: the boots' dash, the flippers' swim)
        if (_equipment.TryGetValue(Equipment.Boots, out int boots)) s[o + 0x379] = (byte)(boots > 0 ? s[o + 0x379] | 4 : s[o + 0x379] & ~4);
        if (_equipment.TryGetValue(Equipment.Flippers, out int flippers)) s[o + 0x379] = (byte)(flippers > 0 ? s[o + 0x379] | 2 : s[o + 0x379] & ~2);
        // the bottles ($7EF35C-F) and the one on Y ($7EF34F: 1-4, the first held)
        for (int i = 0; i < 4; i++)
            if (_bottles[i] != BottleContent.None) s[o + 0x35c + i] = (byte)_bottles[i];
        if (s[o + 0x34f] == 0 && !ZeldaGame.GameCode.Has(ZeldaGame.CodeDifference.ShovelHasItsPlace))   // (Parallel Worlds has its shovel there)
            for (int i = 0; i < 4; i++)
                if (s[o + 0x35c + i] != 0) { s[o + 0x34f] = (byte)(i + 1); break; }
        // the story's step ($7EF3C5) and the marks made by then ($7EF3C6)
        if (_progress is StoryProgress p)
        {
            s[o + 0x3c5] = (byte)p;
            int marks = (int)(StoryFlags.UncleGiftTaken | StoryFlags.UncleLeftHouse);
            if (p >= StoryProgress.ZeldaRescued) marks |= (int)(StoryFlags.PriestDied | StoryFlags.ZeldaAtSanctuary);
            s[o + 0x3c6] |= (byte)marks;
            if (_start is int sp) s[o + 0x3c8] = (byte)sp;
        }
    }
}
