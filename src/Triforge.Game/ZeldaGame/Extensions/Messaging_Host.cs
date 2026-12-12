namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding, Game.Events.Text.Opening): what a message holds, for a mod deciding to skip it. Nothing here runs unless
/// a mod asks.
/// </summary>
public static partial class Messaging
{
    /// <summary>
    /// The message asks something: a [Choose], [Choose2], [Choose3] question or an [Item] choice (the game then reads
    /// choice_in_multiselect_box). A mod's text (IStoryRules.CustomMessageText) or the game's.
    /// </summary>
    internal static bool MessageHasChoice(int message)
    {
        byte[] custom = GameHost.Story.CustomMessageText(message);
        MemBlk text = custom != null
            ? new MemBlk(custom, 0, custom.Length - 1)
            : TypeHelpers.FindIndexInMemblk(TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 1), message);
        int i = text.offset, end = text.offset + text.size;
        while (i < end)
        {
            byte c = text.ptr[i++];
            if (c == 0x7f)
                break;   // end
            if (custom != null && c == 0x80)
            {
                i++;     // a mod's extra letter
                continue;
            }
            if (c < 0x67 || c >= kTextDictBase)
                continue;   // a letter, or a dictionary word (letters only)
            int cmd = c - 0x67;
            if (cmd is 1 or 2 or 10 or 11)
                return true;   // Choose, Item, Choose3, Choose2
            if (cmd is >= 4 and <= 7 or >= 16 and <= 19)
                i++;     // a command with a parameter
        }
        return false;
    }
}
