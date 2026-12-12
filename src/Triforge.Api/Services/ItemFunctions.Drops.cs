using System;

using Triforge.Modding;

namespace Triforge.Api;

public sealed partial class ItemFunctions
{
    /// <summary>
    /// The chance an enemy of each prize pack (7, by <see cref="PrizePacks"/>' order) drops something when beaten: the
    /// mask of a random number (1: one chance in two, the game's; 0: always; 3: one in four; 255: never). Null: the game's.
    /// </summary>
    public byte[] DropChances
    {
        get => ModHost.Items.PrizeMasks;
        set => ModHost.Items.PrizeMasks = value == null ? null : value.Length == 7 ? (byte[])value.Clone() : throw new ArgumentException("7 chances");
    }

    /// <summary>The game's own <see cref="DropChances"/> of a pack (0-6).</summary>
    public byte OriginalDropChance(int pack) => Triforge.ZeldaGame.Sprite.GamePrizeMask(pack);

    /// <summary>
    /// What each secret code of a pot, a bush or a rock gives (22: <see cref="RoomSecretKind"/> 1-21 and 22 nothing; the
    /// sprite type: 0xD8 heart, 0xD9 green rupee, 0x79 a bee...; 0: nothing). Null: the game's.
    /// </summary>
    public byte[] SecretItems
    {
        get => ModHost.Items.SecretItems;
        set => ModHost.Items.SecretItems = value == null ? null : value.Length == 22 ? (byte[])value.Clone() : throw new ArgumentException("22 items");
    }

    /// <summary>The game's own <see cref="SecretItems"/> of a code (1-22).</summary>
    public byte OriginalSecretItem(int code) => Triforge.ZeldaGame.Sprite.GameSecretItem(code - 1);

    /// <summary>
    /// The chance a bush or a rock outdoors gives its secret: the mask of a random number (8, the game's: seven times in
    /// eight it gives nothing... 0: always; -1: never).
    /// </summary>
    public int OutdoorSecretChance { get => ModHost.Items.SecretOutdoorMask; set => ModHost.Items.SecretOutdoorMask = value; }

    /// <summary>What the digging game's man has Link find (4 prizes, sprite types). Null: the game's.</summary>
    public byte[] DigPrizes
    {
        get => ModHost.Items.DigPrizes;
        set => ModHost.Items.DigPrizes = value == null ? null : value.Length == 4 ? (byte[])value.Clone() : throw new ArgumentException("4 prizes");
    }

    /// <summary>The game's own <see cref="DigPrizes"/> (0-3).</summary>
    public byte OriginalDigPrize(int i) => Triforge.ZeldaGame.Player.kDiggingGameGuy_Items[i];

    private void ResetDrops()
    {
        DropChances = SecretItems = DigPrizes = null;
        OutdoorSecretChance = 8;
    }
}
