using System;
using System.Linq;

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
    /// What a secret gives, each time one comes out of a pot, a bush or a rock: the sprites it may give, one drawn by
    /// chance (a null among them: nothing); null: the game's (<see cref="SecretItems"/>).
    /// <code>Game.Items.Functions.SecretGives = kind => kind == RoomSecretKind.Stal ? new SpriteId?[] { SpriteId.Octorok } : null;</code>
    /// </summary>
    public Func<RoomSecretKind, SpriteId?[]> SecretGives
    {
        get => _gives;
        set
        {
            _gives = value;
            ModHost.Items.SecretGives = value == null ? null : code => value((RoomSecretKind)code) is { Length: > 0 } any
                ? (int)(any[any.Length == 1 ? 0 : Triforge.ZeldaGame.Misc.GetRandomNumber() % any.Length] ?? 0) : -1;
        }
    }
    private Func<RoomSecretKind, SpriteId?[]> _gives;

    /// <summary>
    /// What a bush that hides nothing may hide all the same (16, taken in turn: eight in the light world, then eight in
    /// the dark one; half the time, where the area allows it). Null: the game's (rupees mostly, few enemies).
    /// </summary>
    public RoomSecretKind[] BushSecrets
    {
        get => ModHost.Items.BushSecrets?.Select(b => (RoomSecretKind)b).ToArray();
        set => ModHost.Items.BushSecrets = value == null ? null : value.Length == 16 ? value.Select(k => (byte)k).ToArray() : throw new ArgumentException("16 secrets");
    }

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
        SecretGives = null;
        BushSecrets = null;
        OutdoorSecretChance = 8;
    }
}
