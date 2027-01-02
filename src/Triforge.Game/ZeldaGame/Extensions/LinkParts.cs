using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): Link's picture in its parts. The game computes all of him each frame as always (his sword's reach, his blinking
/// after a blow); then the parts a mod hides are taken out of the OAM, and a picture of a mod's goes where his body was among them.
/// </summary>
internal static class LinkParts
{
    public const int Body = 1, Held = 2, Shield = 4, Ground = 8, All = 15;

    // Which part wrote each entry this frame (0: none of his).
    private static readonly byte[] s_of = new byte[128];
    private static int s_hidden;
    private static bool s_on;
    internal static IReadOnlyDictionary<int, int> HookPalette;
    private static bool s_hookPose;

    /// <summary>The pose he was drawn in last: its row and step (as yt, rt in LinkOam_Main), where he faced.</summary>
    public static byte Pose, Step, Facing;
    /// <summary>His place as drawn (on stairs a little beside his own).</summary>
    public static int X, Y;
    /// <summary>He was seen: not blinking, not under the cape...</summary>
    public static bool Seen;

    /// <summary>All of him is hidden now: a mod draws him, or the camera is away from him.</summary>
    internal static bool HidesAll => GameHost.Player.LinkHidden || ExtCamera.Active && ExtCamera.LinkOffView;
    /// <summary>He is drawn all the same, for his picture (<see cref="Partners.DrawOthers"/>).</summary>
    internal static bool Shows;

    // His entries of the last frame that hid all of him, for who asks for his picture: where each would have been (0xf0: not his).
    private static readonly byte[] s_hiddenY = new byte[128];
    private static int s_hiddenIn = -1;
    /// <summary>Entry e is a piece of Link, hidden in this frame: its y; -1: it is not.</summary>
    public static int HiddenY(int e) => s_hiddenIn == OamOwners.Stamp && s_hiddenY[e] < 0xf0 ? s_hiddenY[e] : -1;

    public static void Begin()
    {
        s_hidden = HidesAll && !Shows ? All : GameHost.Player.HiddenLinkParts & All;
        s_hookPose = false;
        s_on = s_hidden != 0 || GameHost.Player.DrawsLinkBody || HookPalette != null;
        if (!s_on)
            return;
        for (int e = 0; e < 128; e++)
            s_of[e] = (byte)(g_ram[0x801 + e * 4] != 0xf0 ? 0x80 : 0);   // (written before him: not his)
    }

    public static void Posed(byte pose, byte step) => (Pose, Step, Facing) = (pose, step, link_direction_facing);

    /// <summary>What was written since the last call is that part.</summary>
    public static void Drawn(int part)
    {
        if (!s_on)
            return;
        for (int e = 0; e < 128; e++)
            if (s_of[e] == 0 && g_ram[0x801 + e * 4] != 0xf0)
                s_of[e] = (byte)part;
    }

    public static void End(int bodyAt, byte priority, bool seen)
    {
        (X, Y, Seen) = (link_x_coord, link_y_coord, seen);
        if (!s_on)
            return;
        int hidden = s_hidden;
        s_on = false;
        s_hookPose = seen && Pose == 32 && HookPalette != null;
        if ((hidden & Body) == 0)
            hidden |= GameHost.Player.DrawLinkBody(bodyAt, priority);
        if (hidden == All)
            s_hiddenIn = OamOwners.Stamp;
        for (int e = 0; e < 128; e++)
        {
            bool his = (s_of[e] & hidden) != 0;
            if (hidden == All)
                s_hiddenY[e] = his ? g_ram[0x801 + e * 4] : (byte)0xf0;
            if (his)
                g_ram[0x801 + e * 4] = 0xf0;
        }
    }

    // The hook and chain belong to an ancilla. The matching grip is drawn separately with Link.
    internal static void ColorHookGrip()
    {
        if (!s_hookPose || HookPalette == null) return;
        s_hookPose = false;
        var ppu = ZeldaRtl.Env.ppu;
        for (int e = 0; e < s_of.Length; e++)
        {
            if (s_of[e] is not (Held or Shield) || g_ram[0x801 + e * 4] == 0xf0) continue;
            int flags = g_ram[0x803 + e * 4], tile = g_ram[0x802 + e * 4] | (flags & 1) << 8;
            if (tile is not (0x09 or 0x0a or 0x19 or 0x1a)) continue;
            int start = 128 + (flags >> 1 & 7) * 16;
            var existing = ppu.oamColorsStamp[e] == ppu.oamStamp ? ppu.oamColors[e] : null;
            var row = new ushort[16];
            for (int i = 1; i < row.Length; i++)
            {
                ushort original = ppu.cgram[start + i];
                row[i] = HookPalette.TryGetValue(original & 0x7fff, out int color) ? (ushort)(0x8000 | color)
                    : existing?[i] ?? (ushort)(0x8000 | original);
            }
            (ppu.oamColors[e], ppu.oamColorsStamp[e]) = (row, ppu.oamStamp);
        }
    }
}
