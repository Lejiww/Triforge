using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>A player who is in another place, in a game of his own: what the others are told of him.</summary>
/// <param name="Player">which of all the players (0: the first)</param>
/// <param name="Place">the game's: a room, or 0x10000 and an area; -1: on his way</param>
/// <param name="MapX">where he is on the world's map, by the door he went in by when he is indoors</param>
/// <param name="Palace">the dungeon he is in (0xff: none)</param>
public readonly record struct FarLink(int Player, int Place, int X, int Y, int MapX, int MapY, bool Dark, int Palace, int Health, int Magic);

public static partial class Partners
{
    /// <summary>Those who are elsewhere, for the maps of this place's game.</summary>
    public static System.Collections.Generic.IReadOnlyList<FarLink> Elsewhere = Array.Empty<FarLink>();

    /// <summary>What the others are told of a Link of this game.</summary>
    internal static FarLink Told(int link, int player)
    {
        bool inside = player_is_indoors != 0, special = !inside && (byte)overworld_screen_index >= 0x80;
        int x = X(link), y = Y(link);
        return new(player, CanCome ? Place() : -1, x, y, inside ? link_x_coord_exit : special ? link_x_coord_spexit : x, inside ? link_y_coord_exit : special ? link_y_coord_spexit : y,
            (savegame_is_darkworld & 0x40) != 0, inside ? (byte)cur_palace_index_x2 : 0xff, Health(link), Magic(link));
    }

    /// <summary>Only those stay, in that order; the first one is the one the game follows. (The others are in another world.)</summary>
    internal static void KeepOnly(int[] who)
    {
        Turn(who[0]);
        s_own[Here] ??= new byte[kSize];
        Copy(s_own[Here], toGame: false);
        var own = Array.ConvertAll(who, i => (s_own[i], s_buttons[i], s_down[i], s_stats[i], s_spectators[i]));
        var more = Array.ConvertAll(who, i => (s_computer[i], s_disguise[i], s_falls[i]));
        for (int k = 0; k < kWeapons; k++)
        {
            int at = Array.IndexOf(who, s_owner[k]);
            if (at < 0 && ancilla_type[k] != 0)
                ancilla_type[k] = 0;   // (his weapon goes with him)
            s_owner[k] = (byte)Math.Max(at, 0);
        }
        for (int i = 0; i < Most; i++)
        {
            (s_own[i], s_buttons[i], s_down[i], s_stats[i], s_spectators[i]) = i < own.Length ? own[i] : (null, 0, 0, default, default);
            (s_computer[i], s_disguise[i], s_falls[i]) = i < more.Length ? more[i] : default;
            s_spectators[i].Follows = Math.Max(Array.IndexOf(who, s_spectators[i].Follows), 0);
        }
        (s_count, Here, s_passes) = (who.Length, 0, false);
        s_place = Place();
        TakeCamera();
        Counted();
    }

    /// <summary>That Link's own memory, to be let into another world.</summary>
    internal static byte[] OwnOf(int player)
    {
        var own = new byte[kSize];
        if (player == Here) Copy(own, toGame: false);
        else s_own[player].CopyTo(own, 0);
        return own;
    }

    /// <summary>One more Link comes in, where he stands in his own memory.</summary>
    internal static void LetIn(byte[] own)
    {
        Play(s_count + 1, asks: false);
        own.CopyTo(s_own[s_count - 1], 0);
        if (Of(s_count - 1, 0xF36D) == 0 && Of(s_count - 1, 0x4B) == 12)   // (he was a spectator there)
            Watch(s_count - 1);
        s_place = Place();
    }

    /// <summary>He stands or walks, and does nothing else: another may come to him, or he may go.</summary>
    internal static bool IsReady(int link) => link >= 0 && link < Count && CanCome && !IsDown(link) && Health(link) != 0
        && Of(link, 0x5D) is 0 or 0x17 && Of(link, 0x4D) == 0 && Of(link, 0x46) == 0 && Of(link, 0x6C) == 0 && Of(link, 0x3A) == 0 && Of(link, 0x308) == 0;

    /// <summary>He may go to another one: he stands free, or he only watches.</summary>
    internal static bool MayGo(int link) => link >= 0 && link < Count && IsSpectator(link) ? CanCome : IsReady(link);

    /// <summary>That Link beside another one of this game, as if he had come in with him: his hearts, his magic and his item stay his own.</summary>
    internal static void Beside(int link, int other)
    {
        if (link == other)
            return;
        int home = Turn(other);
        var his = new byte[kSize];
        Copy(his, toGame: false);
        Turn(link);
        var kept = Array.ConvertAll(kKept, k => g_ram[k.From..k.To]);
        Copy(his, toGame: true);
        for (int k = 0; k < kKept.Length; k++)
            kept[k].CopyTo(g_ram, kKept[k].From);
        countdown_for_blink = 0x90;
        if (IsSpectator(link))
        {
            (s_spectators[link].Follows, s_spectators[link].Looks) = (other, false);
            Hide();
        }
        if (link == home || !EachPlays)
            TakeCamera();
        Turn(home);
    }

    internal static int PlaceNow => Place();
}
