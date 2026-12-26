using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: an item given always reaches Link, and no chest stays shut after it. In the game an item's receipt needs one of
/// the five slots of what Link throws and leaves (bombs, the boomerang, the rods' fire...): with none free, a chest opened,
/// its item was never given and the receipt stayed on (item_receipt_method): every chest after it, solid under his
/// hand, did nothing until another item was picked up or the game started again.
/// </summary>
internal static class ItemReceipts
{
    private const byte kReceipt = 0x22, kBoomerang = 5, kBomb = 7, kHookshot = 0x1f, kSomariaBlock = 0x2c;

    /// <summary>A slot for the receipt when the game found none: what matters the least there gives way (-1: the original game).</summary>
    public static int MakeRoom(byte type, byte limit)
    {
        if (!GameHost.PortAdditions)
            return -1;
        int slot = -1;
        for (int k = 4; k >= 0 && slot < 0; k--)
            if (ancilla_type[k] is not (kReceipt or kBoomerang or kBomb or kHookshot or kSomariaBlock))
                slot = k;
        for (int k = 4; k >= 0 && slot < 0; k--)
            if (ancilla_type[k] is not (kReceipt or kHookshot))
                slot = k;
        if (slot < 0)
            return -1;
        if (ancilla_type[slot] == kBoomerang)
            flag_for_boomerang_in_place = 0;
        if (ancilla_type[slot] == kSomariaBlock)
            dung_flag_somaria_block_switch = 0;
        if (flag_is_ancilla_to_pick_up == slot + 1)
            flag_is_ancilla_to_pick_up = 0;
        ancilla_type[slot] = 0;
        return Ancilla.Ancilla_AddAncilla(type, limit);
    }

    /// <summary>A receipt still on with nothing being received: Link walks freely and holds no item up.</summary>
    public static bool LeftOn()
    {
        if (!GameHost.PortAdditions || item_receipt_method == 0 || flag_is_link_immobilized != 0 || link_player_handler_state != 0)
            return false;
        for (int k = 0; k < ExtAncillaSlots.MaxAncillae; k++)
            if (ancilla_type[k] == kReceipt)
                return false;
        return true;
    }
}
