using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (option "Big gifts to the pond", Features.kFeatures0_PondBigGifts): the fairy of the pond of happiness
/// (SpriteMain.Sprite_HappinessPond) takes 100 rupees at once, or as many as all the upgrades left cost. An upgrade
/// stays at 100 rupees: the first is paid as the rupees are thrown, the others as she gives them. The pond's sprite
/// keeps the gift: sprite_graphics <see cref="kOffer"/> (the game's: 0 or 2), sprite_G the upgrades it pays.
/// </summary>
public static class PondGifts
{
    private const byte kOffer = 4;
    private const int kPond = 0x72, kOfferMsg = 0x14e, kMaxLevel = 7;

    // the most upgrades one wish can still give (of the bombs or of the arrows)
    private static int Missing() => Math.Max(0, kMaxLevel - Math.Min(link_bomb_upgrades, link_arrow_upgrades));

    // 100 or all of them; the last one: 50 or 100
    private static int Cost(int choice) => choice != 0 ? Missing() * 100 : Missing() > 1 ? 100 : 50;

    /// <summary>The fairy asks how many rupees: the big gifts instead of the game's (which stay with nothing left to give).</summary>
    public static void Offer(int k)
    {
        if (sprite_G[k] != 0)
            sprite_G[k] = 0;
        if ((Features.enhanced_features0 & Features.kFeatures0_PondBigGifts) == 0 || Missing() == 0)
            return;
        sprite_graphics[k] = kOffer;
        for (int i = 0; i < 2; i++)
            Set_dialogue_number(i, (byte)(Cost(i) % 100 == 50 ? 0x50 : 0));
    }

    public static bool Offered(int k) => sprite_graphics[k] == kOffer;

    /// <summary>The gift chosen, about to be thrown; false: not enough rupees.</summary>
    public static bool Take(int k, int choice)
    {
        int cost = Cost(choice);
        if (link_rupees_goal < cost)
            return false;
        sprite_D[k] = (byte)Math.Min(cost, 100);
        sprite_G[k] = (byte)(cost / 100);
        sprite_head_dir[k] = 3;   // as many rupees in the air as for the game's 50
        sprite_ai_state[k] = 3;
        return true;
    }

    /// <summary>The upgrades the gift pays, 0 for the game's gifts (and the 50 rupees of the last upgrade).</summary>
    public static int Wishes(int k) => sprite_G[k];

    /// <summary>The upgrades given with the one that brings the bombs or the arrows to <paramref name="level"/>, paid here.</summary>
    public static int MoreUpgrades(int k, int level)
    {
        int more = Math.Min(Math.Min(Wishes(k) - 1, kMaxLevel - level), link_rupees_goal / 100);
        if (more <= 0)
            return 0;
        link_rupees_goal -= (ushort)(more * 100);
        return more;
    }

    /// <summary>The hundreds of the fairy's first or second price (the game's number has two digits), 0 in any other text.</summary>
    public static int Hundreds(int number)
    {
        if (dialogue_message_index != kOfferMsg || number > 1)
            return 0;
        for (int k = 0; k < 16; k++)
            if (sprite_state[k] != 0 && sprite_type[k] == kPond && Offered(k))
                return Cost(number) / 100;
        return 0;
    }
}
