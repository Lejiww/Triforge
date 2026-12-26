using System;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A game sprite lying there that gives an item when Link touches it (a heart piece, a boss's heart
/// container, a key, the library's book, the mushroom, the witch's powder, what the catfish and King Zora throw) shown as the
/// item it will give (the randomizers': the item a mod gives instead, Game.Events.Player.ItemGiving).
/// </summary>
public sealed partial class ItemLooks
{
    /// <summary>The one ItemLooks (<c>Game</c> gives it).</summary>
    internal static readonly ItemLooks Instance = new();

    private ItemLooks() { }

    /// <summary>
    /// The item one of the game's lying there shows instead of its own look (a heart piece, a boss's heart container, a key, on
    /// the ground or up a torch, the library's book, the mushroom, the powder in the witch's shop, what the catfish and King
    /// Zora throw), from where it lies (an ItemSource as Game.Events.Player.ItemGiving's) and the item the game gives there;
    /// null or that item: its own look. The item's picture is drawn in its place (Game.Items.ReceiptIcon), its shadow kept.
    /// Null: the game's looks.
    /// </summary>
    public Func<ItemSource, ReceiptId, ReceiptId?> Standing
    {
        get => s_standing;
        set { s_standing = value; Hook(); }
    }
    private Func<ItemSource, ReceiptId, ReceiptId?> s_standing;

    /// <summary>
    /// The same with a picture of the mod's own (16 x 16 at most), for what the game has no item for: asked first, null
    /// leaves the look to <see cref="Standing"/>.
    /// </summary>
    public Func<ItemSource, ReceiptId, ModImage> StandingPicture
    {
        get => s_picture;
        set { s_picture = value; Hook(); }
    }
    private Func<ItemSource, ReceiptId, ModImage> s_picture;

    private void Hook() => ModHost.ItemFlow.ItemLook = s_standing == null && s_picture == null ? null : Look;

    private bool Look(int k)
    {
        int type = sprite_type[k];
        bool key = type == 0xe4 || type == 0x3b && sprite_graphics[k] == 1;
        var original = (ReceiptId)(type switch
        {
            0xea => sprite_A[k] != 0 ? 0x3e : 0x26, 0xe4 => 0x24, 0xe5 => 0x32, 0x3b => key ? 0x24 : 0x1d, 0xe7 => 0x29, 0xe9 => 0x0d, 0xc0 => sprite_A[k], _ => 0x17,
        });
        var source = ItemSource.Here(ItemSourceKind.Sprite, -1, k);
        ModImage icon;
        try
        {
            icon = s_picture?.Invoke(source, original)
                ?? (s_standing?.Invoke(source, original) is { } shown && shown != original ? ItemRegistry.Instance.ReceiptIcon(shown) : null);
        }
        catch (Exception ex)
        {
            ModLog.Write("ui", ModLogLevel.Error, $"ItemLooks.Standing: {ex.Message}", ex.ToString());
            Standing = null;
            StandingPicture = null;
            return false;
        }
        if (icon == null)
            return false;
        // on the sprite's 16 x 16 square (a small key's 8 x 16, but on a torch: the torch's square), its middle and
        // bottom, lifted as it falls or bounces, before or behind the scenery as the game's own item is
        int middle = key && type != 0x3b ? 4 : 8, priority = (sprite_oam_flags[k] ^ sprite_obj_prio[k]) >> 4 & 3;
        GraphicsRegistry.Instance.DrawWorld(icon, 0, ZeldaGame.Sprite.Sprite_GetX(k) + middle - icon.FrameWidth / 2,
                              ZeldaGame.Sprite.Sprite_GetY(k) + 16 - icon.FrameHeight - sprite_z[k], priority);
        ShadowUnder(k);
        return true;
    }

    // The game's own shadow of the sprite, drawn as a picture under the item's: the game's sprites are all in front of the
    // mods' pictures, its shadow would hide the item's foot. (A key up a torch has none until it falls, then the item's is
    // in the torch's middle.)
    private static void ShadowUnder(int k)
    {
        if ((sprite_flags3[k] & 0x10) == 0)
            return;
        int entry = oam_cur_ptr + (sprite_flags2[k] & 0x1f) * 4;
        bool small = g_ram[entry + 2] == 0x38;
        if (g_ram[entry + 1] == 0xf0 || !small && g_ram[entry + 2] != 0x6c)
            return;   // (none drawn this frame)
        g_ram[entry + 1] = 0xf0;
        bool bonk = sprite_type[k] == 0x3b && sprite_graphics[k] == 1;
        if (bonk && sprite_ai_state[k] == 0)
            return;
        byte flags = g_ram[entry + 3];
        GraphicsRegistry.Instance.DrawGameShadow(GraphicsRegistry.Instance.SpriteChars(g_ram[entry + 2], small ? 8 : 16, flags >> 1 & 7),
            ZeldaGame.Sprite.Sprite_GetX(k) + (bonk ? 4 : 0), ZeldaGame.Sprite.Sprite_GetY(k) + (small ? 11 : 10), flags >> 4 & 3);
    }
}
