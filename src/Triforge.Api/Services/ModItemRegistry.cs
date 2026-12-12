using Triforge.Presentation.Ui;
using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// An item added by a mod, used with the Y button, or with X, L or R (<see cref="ModItemRegistry.Bind"/>). Once Link has it
/// (<see cref="ModItemRegistry.Give"/>), it shows on the mods' pages of Link's item menu (move right past the game's last
/// item; 20 per page, as many pages as needed); equipped, its icon shows in the HUD's item box and Y calls
/// <see cref="Use"/>, then <see cref="Hold"/> every frame the button stays down and <see cref="Release"/> once.
/// </summary>
public abstract class ModItemType
{
    /// <summary>Name of the item inside its mod (letters, digits, '_'); full id "ModId.Id".</summary>
    public abstract string Id { get; }

    /// <summary>Name in the item menu: letters A-Z and spaces, two lines of 8 (e.g. "MAGIC   WAND    ").</summary>
    public abstract string Name { get; }

    /// <summary>Its 16x16 icon (the first frame of the picture is used).</summary>
    public abstract ModImage Icon { get; }

    /// <summary>Magic used each time (the full meter is 128, or Game.Link.Limits.MaxMagic; the game's rods use 8). 0: none.</summary>
    public virtual int MagicCost => 0;

    /// <summary>Frames before it can be used again.</summary>
    public virtual int Cooldown => 20;

    /// <summary>Y was pressed with the item equipped (or its bound button), Link free to act, the magic already paid.</summary>
    public abstract void Use(ItemUse use);

    /// <summary>Every frame the button stays held after <see cref="Use"/> (a charge, a beam...).</summary>
    public virtual void Hold(ItemUse use) { }

    /// <summary>The button was let go after <see cref="Use"/> (or Link can no longer act).</summary>
    public virtual void Release(ItemUse use) { }

    /// <summary>The mod it is of.</summary>
    public Mod Mod { get; internal set; }
    /// <summary>Its full id: "Mod.Id".</summary>
    public string FullId => Mod == null ? Id : $"{Mod.Id}.{Id}";
}

/// <summary>Where Link uses an item from.</summary>
public sealed class ItemUse
{
    internal ItemUse() { }

    /// <summary>The item used.</summary>
    public ModItemType Item { get; internal set; }
    /// <summary>Link's position (top left of his 16x16 body).</summary>
    public int X { get; internal set; }
    /// <summary>Link's place, y (the top of his 16 x 16 body).</summary>
    public int Y { get; internal set; }
    /// <summary>The way Link faces.</summary>
    public Facing Facing { get; internal set; }
    /// <summary>The button it was used with (Y, or the one it is bound to).</summary>
    public Buttons Button { get; internal set; }
    /// <summary>Frames the button has been held (0 on Use).</summary>
    public int HeldFrames { get; internal set; }
    /// <summary>One step the way Link faces, along x (-1, 0 or 1).</summary>
    public int StepX => Facing == Facing.Left ? -1 : Facing == Facing.Right ? 1 : 0;
    /// <summary>One step the way Link faces, along y (-1, 0 or 1).</summary>
    public int StepY => Facing == Facing.Up ? -1 : Facing == Facing.Down ? 1 : 0;
}

/// <summary>The mods' items: which Link has (per game file) and which is on Y.</summary>
public sealed partial class ModItemRegistry
{
    /// <summary>The one ModItemRegistry (<c>Game</c> gives it).</summary>
    internal static readonly ModItemRegistry Instance = new();

    private ModItemRegistry() { }

    private readonly List<ModItemType> s_types = new();   // registration order = menu order
    private readonly Dictionary<string, ModItemType> s_byId = new();
    private readonly Host s_host = new();
    private int s_cooldown;
    private readonly Dictionary<Buttons, ModItemType> s_bound = new();
    private ItemUse s_holding;   // the use whose button is still down

    /// <summary>
    /// Puts an item on X, L or R: pressed while Link walks around, it is used like on Y (if Link has it), without
    /// being equipped; the game's own use of that button (X: the map) is then off while Link walks around. When the
    /// player switches items with L / R (the ItemSwitchLR setting), L and R stay theirs: items bound there wait.
    /// Null takes the button back.
    /// </summary>
    public void Bind(Buttons button, ModItemType type)
    {
        if (button != Buttons.X && button != Buttons.L && button != Buttons.R)
            throw new ArgumentException("Items can be bound to X, L or R (Y is the equipped item)");
        if (type == null) s_bound.Remove(button); else s_bound[button] = type;
        if (!s_inputHooked)
        {
            s_inputHooked = true;
            EventHub.Instance.Input.Read.Subscribe(BoundButtons);
        }
    }

    private bool s_inputHooked;
    private Buttons s_boundDown;   // bound buttons down this frame (as the handlers before ours left them)

    // X / L / R bound to items: used on a new press, held, released; the game does not see them meanwhile.
    private void BoundButtons(InputArgs e)
    {
        Buttons was = s_boundDown;
        s_boundDown = 0;
        foreach (var (b, _) in s_bound)
            s_boundDown |= e.Held & b;
        if (!WorldRegistry.Instance.IsPlaying)
            return;
        bool lrSwitch = (enhanced_features0 & Features.kFeatures0_SwitchLR) != 0;
        foreach (var (b, type) in s_bound)
        {
            if ((e.Held & b) == 0 || lrSwitch && b != Buttons.X)
                continue;
            if ((was & b) == 0 && Has(type) && s_holding == null)
                TryUse(type, b);
            e.Held &= ~b;
        }
    }

    // Use with its magic and cooldown; the use stays "held" until its button goes up.
    private void TryUse(ModItemType item, Buttons button)
    {
        if (s_cooldown > 0)
            return;
        int cost = Math.Max(0, item.MagicCost);
        if (cost > 0)
        {
            if (PlayerCharacter.Instance.Magic < cost)
            {
                // As the game does when the magic runs out: a sound and its "not enough magic" text.
                Misc.Ancilla_Sfx2_Near(60);
                dialogue_message_index = 123;
                Misc.Main_ShowTextMessage();
                return;
            }
            PlayerCharacter.Instance.Magic -= cost;
        }
        s_cooldown = Math.Max(0, item.Cooldown);
        var use = new ItemUse { Item = item, X = link_x_coord, Y = link_y_coord, Facing = (Facing)(link_direction_facing >> 1 & 3), Button = button };
        try { item.Use(use); }
        catch (Exception ex) { ModLog.Error(item.Mod, $"{item.FullId}.Use", ex); }
        s_holding = use;
    }

    // After each frame: Hold while the button is down and Link can act, then Release.
    private void HoldOrRelease()
    {
        var use = s_holding;
        if (use == null)
            return;
        bool down = (joypad1H_last & 0x40) != 0 && use.Button == Buttons.Y   // the game's Y bit
                 || use.Button != Buttons.Y && (s_boundDown & use.Button) != 0;
        use.X = link_x_coord;
        use.Y = link_y_coord;
        use.Facing = (Facing)(link_direction_facing >> 1 & 3);
        if (down && WorldRegistry.Instance.IsPlaying)
        {
            use.HeldFrames++;
            try { use.Item.Hold(use); }
            catch (Exception ex) { ModLog.Error(use.Item.Mod, $"{use.Item.FullId}.Hold", ex); }
            return;
        }
        s_holding = null;
        try { use.Item.Release(use); }
        catch (Exception ex) { ModLog.Error(use.Item.Mod, $"{use.Item.FullId}.Release", ex); }
    }

    /// <summary>Every registered item type, by full id.</summary>
    public IReadOnlyDictionary<string, ModItemType> Types => s_byId;

    /// <summary>
    /// Registers an item type owned by <paramref name="mod"/> (a mod's own goes through ModContext.RegisterItem; an
    /// owner of one's own: a game data's items, of no loaded mod).
    /// </summary>
    public void Register(Mod mod, ModItemType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (!Mod.IsValidId(type.Id))
            throw new ArgumentException($"Invalid item id '{type.Id}' (letters, digits and '_' only)");
        type.Mod = mod;
        if (!s_byId.TryAdd(type.FullId, type))
            throw new ArgumentException($"Item '{type.FullId}' is already registered");
        s_types.Add(type);
        ModHost.Menus.ModItems = s_host;
    }

    // Owned items and the one on Y live with the game file (the layer's own file data).
    private ModFileData Data => ModLoader.CoreFileData;
    private List<string> OwnedIds => Data.Get("ModItems.Owned", new List<string>());

    /// <summary>The items Link has, in menu order.</summary>
    public IReadOnlyList<ModItemType> Owned
    {
        get
        {
            var ids = OwnedIds;
            return s_types.Where(t => ids.Contains(t.FullId)).ToList();
        }
    }

    /// <summary>Link has the mod's item (the game file played).</summary>
    public bool Has(ModItemType type) => type != null && OwnedIds.Contains(type.FullId);

    /// <summary>Gives Link the item (it appears in the menu; nothing else happens: show a text or play a sound yourself).</summary>
    public void Give(ModItemType type)
    {
        if (type?.Mod == null)
            throw new InvalidOperationException("Register the item before giving it");
        var ids = OwnedIds;
        if (ids.Contains(type.FullId))
            return;
        ids.Add(type.FullId);
        Data.Set("ModItems.Owned", ids);
        if (Equipped == null && !Hud_HasGameItem())
            Equip(type);
        RefreshHud();
    }

    /// <summary>Takes the item away (unequipped if it was on Y).</summary>
    public void Take(ModItemType type)
    {
        var ids = OwnedIds;
        if (type == null || !ids.Remove(type.FullId))
            return;
        if (Equipped == type)
            Data.Remove("ModItems.Equipped");
        Data.Set("ModItems.Owned", ids);
        RefreshHud();
    }

    /// <summary>The mod's item on Y, null when the game's item is.</summary>
    public ModItemType Equipped
    {
        get
        {
            string id = Data.Get<string>("ModItems.Equipped");
            return id != null && s_byId.TryGetValue(id, out var t) && Has(t) ? t : null;
        }
    }

    /// <summary>Puts an owned item on Y (null: back to the game's item).</summary>
    public void Equip(ModItemType type)
    {
        if (type == null) Data.Remove("ModItems.Equipped");
        else if (Has(type)) Data.Set("ModItems.Equipped", type.FullId);
        RefreshHud();
    }

    // The HUD redrawn as the game does after giving an item; inside the menus only the Y item is updated (the
    // menu redraws itself, and a rebuild would close it).
    private void RefreshHud()
    {
        if (main_module_index == 0x0e)
            Hud.Hud_UpdateEquippedItem();
        else
            Hud.Hud_RefreshIcon();
    }

    private bool Hud_HasGameItem()
    {
        for (int i = 0; i < 20; i++)
            if (g_ram[0xF340 + i] != 0)
                return true;
        return false;
    }

    // The equipped item's icon in the HUD's item box, whenever the HUD shows.
    internal void AfterFrame()
    {
        if (s_cooldown > 0)
            s_cooldown--;
        HoldOrRelease();
        Hud.ModItems_DrawOverlay();   // the item menu: the mods' icons, the pages
        var item = Equipped;
        if (item == null || !HudShown())
            return;
        // The HUD buffer goes to the BG3 tilemap from its third row (word_7E0219 = 0x6040): the item box (row 1
        // of the buffer) is on row 3.
        int y = (3 * 8 - (short)BG3VOFS_copy2) & 0xff;
        GraphicsRegistry.Instance.DrawHud(item.Icon, 0, 5 * 8, y);
    }

    internal bool HudShown()
    {
        int m = main_module_index;
        if (m == 0x07 || m == 0x09 || m == 0x0b)
            return true;
        // Text boxes over the game keep the HUD (the item menu and the options screen replace it).
        return m == 0x0e && submodule_index == 2;
    }

    private sealed class Host : IModItemHost
    {
        public int OwnedCount => Instance.OwnedIds.Count(id => Instance.s_byId.ContainsKey(id));
        public string Name(int i) => Instance.Owned.ElementAtOrDefault(i)?.Name ?? "";

        public int Equipped
        {
            get
            {
                var e = Instance.Equipped;
                return e == null ? -1 : Instance.Owned.ToList().IndexOf(e);
            }
            set
            {
                var owned = Instance.Owned;
                if (value >= 0 && value < owned.Count) Instance.Data.Set("ModItems.Equipped", owned[value].FullId);
                else Instance.Data.Remove("ModItems.Equipped");
            }
        }

        public void DrawIcon(int i, int x, int y)
        {
            var t = Instance.Owned.ElementAtOrDefault(i);
            if (t?.Icon != null)
                GraphicsRegistry.Instance.DrawHud(t.Icon, 0, x, y);
        }

        public void Use()
        {
            if (Instance.Equipped is { } item && Instance.s_holding == null)
                Instance.TryUse(item, Buttons.Y);
        }

        private static ModImage s_markOn, s_markOff, s_l, s_r;

        public void DrawPages(int page, int pages, bool lr, int x, int y)
        {
            if (s_markOn == null)
            {
                s_markOn = Mark(0xff30c8f8);    // gold
                s_markOff = Mark(0xff686868);   // grey
                s_l = ModImage.Text(EngineTexts.ItemPagesL, 0xfff8f8f8, false);
                s_r = ModImage.Text(EngineTexts.ItemPagesR, 0xfff8f8f8, false);
            }
            const int step = 10;
            int w = pages * step - 3 + (lr ? 2 * (s_l.Width + 4) : 0), left = x - w / 2;
            if (lr)
            {
                GraphicsRegistry.Instance.DrawHud(s_l, 0, left, y - s_l.Height / 2);
                left += s_l.Width + 4;
            }
            for (int i = 0; i < pages; i++)
                GraphicsRegistry.Instance.DrawHud(i == page ? s_markOn : s_markOff, 0, left + i * step, y - 3);
            if (lr)
                GraphicsRegistry.Instance.DrawHud(s_r, 0, left + pages * step - 3 + 4, y - s_r.Height / 2);
        }

        // A page's mark: a 7 x 7 diamond outlined in black.
        private static ModImage Mark(uint color)
        {
            var px = new uint[49];
            for (int j = 0; j < 7; j++)
                for (int i = 0; i < 7; i++)
                {
                    int d = Math.Abs(i - 3) + Math.Abs(j - 3);
                    px[j * 7 + i] = d <= 2 ? color : d == 3 ? 0xff000000 : 0;
                }
            return new ModImage(7, 7, px);
        }
    }
}
