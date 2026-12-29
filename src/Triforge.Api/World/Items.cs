using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;
using LG = Triforge.ZeldaGame.LoadGfx;

namespace Triforge.Api;

/// <summary>
/// One of Link's items (a Y item: bow, boomerang, rods, medallions, bottles...) or a piece of his equipment (sword,
/// shield, armor, gloves, boots, flippers, pearl), as the game file holds it: its level, given and taken at once (the
/// equipment's look and colors with it).
/// <code>
/// Game.Items[ItemId.Hookshot].Give();
/// Game.Items[Equipment.Sword].Level = 3;   // the tempered sword, seen at once
/// </code>
/// </summary>
public sealed class Item : IGameObject
{
    private readonly ItemId _y;
    private readonly Equipment _gear;

    internal Item(ItemId y) { _y = y; IsEquipment = false; }
    internal Item(Equipment gear) { _gear = gear; IsEquipment = true; }

    /// <summary>A piece of equipment (else a Y item).</summary>
    public bool IsEquipment { get; }

    /// <summary>The Y item it is (None for equipment).</summary>
    public ItemId YItem => IsEquipment ? ItemId.None : _y;

    /// <summary>The equipment it is (when <see cref="IsEquipment"/>).</summary>
    public Equipment Equipment => _gear;

    /// <summary>Its name at its level now ("Fighter's Sword", "Silver Arrows"...), or its kind's name when not owned.</summary>
    public string Name => IsEquipment ? ItemRegistry.Instance.Name(_gear) : ItemRegistry.Instance.Name(_y);

    /// <summary>Always true: the game's items are always there (owned or not).</summary>
    public bool Exists => true;

    /// <summary>A mod's own values on it.</summary>
    public PropertyBag Properties { get; } = new();

    /// <summary>
    /// Its level: 0 not owned; bow 1-4, boomerang 1-2, mushroom 1 / powder 2, shovel 1 / flute 2-3, mirror 1-2, bombs:
    /// how many, bottle: how many; sword 1-4, shield 1-3, armor 0-2 (green, blue, red), gloves 1-2, the others 1.
    /// </summary>
    public int Level
    {
        get => IsEquipment ? ItemRegistry.Instance.Level(_gear) : _y == ItemId.Bottle ? Enumerable.Range(1, 4).Count(b => ItemRegistry.Instance.Bottle(b) != 0) : ItemRegistry.Instance.Level(_y);
        set => SetLevel(Math.Clamp(value, 0, MaxLevel));
    }

    /// <summary>Its highest level.</summary>
    public int MaxLevel => IsEquipment
        ? _gear switch { Equipment.Sword => 4, Equipment.Shield => 3, Equipment.Armor => 2, Equipment.Gloves => 2, _ => 1 }
        : _y switch
        {
            ItemId.Bow => 4, ItemId.Boomerang => 2, ItemId.Mushroom => 2, ItemId.Flute => 3, ItemId.Mirror => 2,
            ItemId.Bombs => 99, ItemId.Bottle => 4, _ => 1,
        };

    /// <summary>The sword is with the smiths, being tempered (Link has none meanwhile; the sword only).</summary>
    public bool IsAtSmiths => IsEquipment && _gear == Equipment.Sword && link_sword_type == 0xff;

    /// <summary>Link has it (<see cref="Level"/> above 0).</summary>
    public bool Has => Level != 0;

    /// <summary>
    /// The best level owned: the sword, shield and armor Link has (what the story and the save see), when he wears a
    /// lesser one by choice (Game.Link.Wear); <see cref="Level"/> for the others.
    /// </summary>
    public int OwnedLevel => IsEquipment && _gear is Equipment.Sword or Equipment.Shield or Equipment.Armor ? ItemRegistry.Instance.BestOwned(_gear) : Level;

    /// <summary>Link gets it (at that level: the next one by default), at once.</summary>
    public void Give(int level = -1) => Level = level < 0 ? Math.Min(MaxLevel, Level + 1) : level;

    /// <summary>Link loses it.</summary>
    public void Take() => Level = 0;

    /// <summary>Its picture of the item menu (16 x 16) at its level now.</summary>
    public ModImage Icon => IsEquipment ? ItemRegistry.Instance.Icon(_gear) : ItemRegistry.Instance.Icon(_y);

    /// <summary>
    /// Its picture at a level, whether Link has it or not (the Book of Mudora on a table, a shop's wares...), 16 x 16.
    /// <paramref name="fromGameData"/>: drawn from the game's own data (its HUD graphics and colors as the game loads
    /// them) whatever the screen shows now, for a screen where the HUD's graphics are not loaded (the file select, a
    /// mod's screen before play).
    /// </summary>
    public ModImage IconAt(int level, bool fromGameData = false) => fromGameData
        ? IsEquipment ? ItemRegistry.Instance.IconFromData(_gear, level) : ItemRegistry.Instance.IconFromData(_y, level)
        : IsEquipment ? ItemRegistry.Instance.Icon(_gear, level) : ItemRegistry.Instance.IconAt(_y, level);

    /// <summary>
    /// Puts it on Y (a Y item Link has; the bottles: <see cref="Bottle.Equip"/>) as the item menu does when it closes
    /// on it, the HUD redrawn; a mod's item on Y goes back to the game's. False (nothing changes) when it cannot be.
    /// Call it while Link walks around (Game.World.IsPlaying) or from a screen over the paused game.
    /// </summary>
    public bool Equip() => !IsEquipment && _y != ItemId.Bottle && ItemRegistry.Instance.Equip(_y);

    private void SetLevel(int v)
    {
        if (!IsEquipment)
        {
            if (_y == ItemId.Bottle)
            {
                for (int b = 1; b <= 4; b++)
                {
                    int now = ItemRegistry.Instance.Bottle(b);
                    if (b <= v && now == 0) GameFile.Instance.SetByte(0x35C + b - 1, 2);   // an empty bottle
                    else if (b > v) GameFile.Instance.SetByte(0x35C + b - 1, 0);
                }
                link_item_bottle_index = (byte)(v != 0 ? 1 : 0);   // (0x34F of the game file; Parallel Worlds has its shovel there)
            }
            else if (_y == ItemRegistry.kShovel)
                GameFile.Instance.SetByte(0x34F, v);
            else
                GameFile.Instance.SetByte(0x340 + (int)_y - 1, v);
            return;
        }
        switch (_gear)
        {
            case Equipment.Sword:
                link_sword_type = (byte)v;
                LG.DecompressSwordGraphics();
                LG.Palette_Load_Sword();
                break;
            case Equipment.Shield:
                link_shield_type = (byte)v;
                LG.DecompressShieldGraphics();
                LG.Palette_Load_Shield();
                break;
            case Equipment.Armor:
                link_armor = (byte)v;
                LG.Palette_Load_LinkArmorAndGloves();
                break;
            case Equipment.Gloves:
                link_item_gloves = (byte)v;
                LG.Palette_Load_LinkArmorAndGloves();
                break;
            case Equipment.Boots: link_item_boots = (byte)v; break;
            case Equipment.Flippers: link_item_flippers = (byte)v; break;
            default: link_item_moon_pearl = (byte)v; break;
        }
        flag_update_cgram_in_nmi++;
    }

    /// <summary>The item's or the equipment's name and its level, for logs.</summary>
    public override string ToString() => $"{(IsEquipment ? _gear.ToString() : _y.ToString())} level {Level}";
}

/// <summary>A bottle (1-4): what it holds.</summary>
public sealed class Bottle
{
    internal Bottle(int number) => Number = number;

    /// <summary>Which bottle, 1-4.</summary>
    public int Number { get; }

    /// <summary>What it holds (<see cref="BottleContent.None"/>: Link has no such bottle).</summary>
    public BottleContent Content
    {
        get => (BottleContent)ItemRegistry.Instance.Bottle(Number);
        set
        {
            if (value == BottleContent.Held) return;   // (by Hold only: which mod, and what, would be unknown)
            GameFile.Instance.SetByte(0x35C + Number - 1, Math.Clamp((int)value, 0, 8));
            Shown();
        }
    }

    // On Y, its picture follows at once (in the item menu, the menu redraws it).
    private void Shown()
    {
        if (WorldRegistry.Instance.IsPlaying && hud_cur_item == (byte)ItemId.Bottle && link_item_bottle_index == Number)
            Triforge.ZeldaGame.Hud.Hud_RefreshIcon();
    }

    /// <summary>
    /// Puts something of the mod's in this empty bottle: the game leaves it alone (nothing else goes in), shows it
    /// taken in the item menu under <paramref name="name"/> (two words of eight letters at most), and using it on Y
    /// raises <see cref="EventHub.PlayerEvents.BottleUsing"/>. Kept with the game file; without the mod the bottle is
    /// empty again. False when the bottle is not empty (or Link has no such bottle).
    /// </summary>
    /// <param name="mod">The mod.</param>
    /// <param name="what">What it is, the mod's own word for it (<see cref="Holds"/>).</param>
    /// <param name="name">Its name on the item menu.</param>
    public bool Hold(ModContext mod, string what, string name)
    {
        if (!BottleHolds.Instance.Put(Number - 1, mod, what, name)) return false;
        Shown();
        return true;
    }

    /// <summary>What <paramref name="mod"/> put in it (<see cref="Hold"/>), or null.</summary>
    public string Holds(ModContext mod) => BottleHolds.Instance.Of(Number - 1, mod);

    /// <summary>What it holds, as a name ("Red potion"...; "" with no bottle).</summary>
    public string Name => Content == BottleContent.Held ? BottleHolds.Instance.NameOf(Number - 1) : ItemRegistry.BottleName(Content);

    /// <summary>Its picture of the item menu (16 x 16), as it holds now.</summary>
    public ModImage Icon => ItemRegistry.Instance.Icon(ItemId.Bottle, Number);

    /// <summary>Puts it on Y (it must hold something), as <see cref="Item.Equip"/>; false when it cannot be.</summary>
    public bool Equip() => ItemRegistry.Instance.Equip(ItemId.Bottle, Number);

    /// <summary>The bottle's number and what it holds, for logs.</summary>
    public override string ToString() => $"bottle {Number}: {Name}";
}

/// <summary>Link's items and equipment (<see cref="Game.Items"/>), by kind or by name.</summary>
public sealed partial class ItemRegistry : IEnumerable<Item>
{
    private readonly Dictionary<ItemId, Item> _y;
    private readonly Dictionary<Equipment, Item> _gear;

    /// <summary>The one ItemRegistry (<c>Game</c> gives it).</summary>
    internal static readonly ItemRegistry Instance = new();

    /// <summary>The inventory's pages: the game's item menu and the mods'.</summary>
    public Inventory Inventory => Inventory.Instance;

    /// <summary>Game sprites lying there that give an item, and the item they show.</summary>
    public ItemLooks Looks => ItemLooks.Instance;

    /// <summary>How strong the items are (the randomizers' "item functionality").</summary>
    public ItemFunctions Functions => ItemFunctions.Instance;

    /// <summary>The mods' items: their types, which Link has, which is on Y.</summary>
    public ModItemRegistry Mods => ModItemRegistry.Instance;

    /// <summary>The places where there is something to find, as the mod that moves the items about (the Randomizer) tells them.</summary>
    public ItemPlaces Places => ItemPlaces.Instance;

    private ItemRegistry()
    {
        _y = kYItems.Append(kShovel).ToDictionary(i => i, i => new Item(i));
        _yItems = kYItems.Select(i => _y[i]).ToList();
        _yItemsAndShovel = _yItems.Append(_y[kShovel]).ToList();
        _gear = Enum.GetValues<Equipment>().ToDictionary(e => e, e => new Item(e));
        Bottles = Enumerable.Range(1, 4).Select(i => new Bottle(i)).ToList();
    }

    /// <summary>A Y item.</summary>
    public Item this[ItemId item] => _y[item];

    /// <summary>A piece of equipment.</summary>
    public Item this[Equipment e] => _gear[e];

    /// <summary>
    /// The Y items in the item menu's order (the Bottle stands for the four <see cref="Bottles"/>); last the <see cref="Shovel"/>
    /// where it is an item of its own.
    /// </summary>
    public IReadOnlyList<Item> YItems => Shovel == null ? _yItems : _yItemsAndShovel;

    private readonly List<Item> _yItems, _yItemsAndShovel;

    /// <summary>
    /// The shovel where it has a place of its own, beside the flute's (Parallel Worlds); null in the game, whose shovel is
    /// level 1 of <see cref="ItemId.Flute"/>.
    /// </summary>
    public Item Shovel => ZeldaGame.GameCode.Has(ZeldaGame.CodeDifference.ShovelHasItsPlace) ? _y[kShovel] : null;

    /// <summary>By the kind's name ("Hookshot", "Sword", any case).</summary>
    public Item this[string name] =>
        Enum.TryParse<ItemId>(name, true, out var y) && y != ItemId.None ? _y[y]
        : Enum.TryParse<Equipment>(name, true, out var e) ? _gear[e]
        : throw new KeyNotFoundException($"no item \"{name}\"");

    /// <summary>The four bottles.</summary>
    public IReadOnlyList<Bottle> Bottles { get; }

    /// <summary>The game's Y item on Y now, or null (none, or a mod's: <see cref="ModItemRegistry.Equipped"/>).</summary>
    public Item Equipped => EquippedSlot.Item is var i && i != ItemId.None ? _y[i] : null;

    /// <summary>The bottle on Y now, or null.</summary>
    public Bottle EquippedBottle => EquippedSlot is (ItemId.Bottle, >= 1 and <= 4) slot ? Bottles[slot.Bottle - 1] : null;

    /// <summary>The Y items, then the equipment.</summary>
    public IEnumerator<Item> GetEnumerator() => YItems.Concat(_gear.Values).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// The game file played (<see cref="Game.File"/>): which one, and its bytes for what the objects do not cover (Link's
/// counters are <see cref="Game.Link"/>'s, his items <see cref="Game.Items"/>', the story's step <see cref="Game.Story"/>'s,
/// a room's or an area's flags and a room's chests <see cref="Room"/>'s and <see cref="Area"/>'s).
/// </summary>
public sealed partial class GameFile
{
    /// <summary>The one GameFile (<c>Game</c> gives it).</summary>
    internal static readonly GameFile Instance = new();

    private GameFile() { }

    /// <summary>The file (1-3) played, 0 for none.</summary>
    public int Number => Triforge.Engine.Settings.SettingsStore.CurrentFile;


}
