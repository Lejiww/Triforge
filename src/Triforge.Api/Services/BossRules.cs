using System;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The game's boss fights as a mod moves the bosses (the randomizers' boss shuffle, after the Enemizer):
/// Blind fighting at once in a room (the game: only where the maiden he hid as was brought), and a boss's heart
/// container dropped in the middle of the screen (the game: where the boss died, a pit maybe), Arrghus on the ground,
/// Trinexx's ice breath leaving the floor.
/// </summary>
public sealed partial class BossRules
{
    /// <summary>The one BossRules (<c>Game</c> gives it).</summary>
    internal static readonly BossRules Instance = new();

    private BossRules() { }

    /// <summary>The rooms where Blind fights as soon as Link comes in (null: the game's, the maiden first).</summary>
    public Func<RoomId, bool> BlindAtOnce
    {
        get => s_blind;
        set { s_blind = value; ModHost.Enemies.BlindAtOnce = value == null ? null : () => value((RoomId)Ram.dungeon_room_index); }
    }
    private Func<RoomId, bool> s_blind;

    /// <summary>A boss's heart container falls in the middle of the screen Link is in (false: the game's place).</summary>
    public bool HeartInMiddle
    {
        get => ModHost.Enemies.HeartContainerMiddle;
        set => ModHost.Enemies.HeartContainerMiddle = value;
    }

    /// <summary>With <see cref="HeartInMiddle"/>: the room where it falls in Link's place instead (a room whose middle may be a pit); null: none.</summary>
    public RoomId? HeartAtLinkRoom
    {
        get => ModHost.Enemies.HeartContainerOnLinkRoom < 0 ? null : (RoomId)ModHost.Enemies.HeartContainerOnLinkRoom;
        set => ModHost.Enemies.HeartContainerOnLinkRoom = value is RoomId id ? (int)id : -1;
    }

    /// <summary>Arrghus stands on the ground (the game: he needs his room's water, else he dies at once).</summary>
    public bool ArrghusOnGround { get => ModHost.Enemies.ArrghusOnGround; set => ModHost.Enemies.ArrghusOnGround = value; }

    /// <summary>Trinexx's ice breath leaves the floor as it was (the game: ice tiles of Turtle Rock's tile set; the
    /// Enemizer takes them away, wrong elsewhere).</summary>
    public bool TrinexxNoIceFloor { get => ModHost.Enemies.TrinexxNoIceFloor; set => ModHost.Enemies.TrinexxNoIceFloor = value; }

    /// <summary>The rooms where Mothula sends no spikes (they run round the edge of Skull Woods' arena, in a room's
    /// bottom right quarter: elsewhere over a pit maybe); null: the game's.</summary>
    public Func<RoomId, bool> MothulaNoSpikes
    {
        get => s_mothula;
        set { s_mothula = value; ModHost.Enemies.MothulaNoSpikes = value == null ? null : () => value((RoomId)Ram.dungeon_room_index); }
    }
    private Func<RoomId, bool> s_mothula;

    /// <summary>How many eyes Moldorm has (1-8; the game's 2).</summary>
    public int MoldormEyes { get => ModHost.Enemies.MoldormEyes; set => ModHost.Enemies.MoldormEyes = Math.Clamp(value, 1, 8); }

    /// <summary>Vitreous's small eyes hold nothing when beaten (the game: what the room Link comes from left there, a
    /// guard's key maybe; the Enemizer empties them).</summary>
    public bool VitreousEyesEmpty { get => ModHost.Enemies.VitreousEyesEmpty; set => ModHost.Enemies.VitreousEyesEmpty = value; }

    /// <summary>The rooms where the bosses (and the parts they send: Moldorm's tail, Lanmolas' rocks...) go through
    /// water as on the floor (the game: water stops them, Arrghus aside; the Swamp Palace's arena is all water); null:
    /// the game's.</summary>
    public Func<RoomId, bool> BossesWade
    {
        get => s_wade;
        set { s_wade = value; ModHost.Enemies.SpriteWades = value == null ? null : k => kBossSprites.Contains(Ram.sprite_type[k]) && value((RoomId)Ram.dungeon_room_index); }
    }
    private Func<RoomId, bool> s_wade;

    // the bosses' sprites: Moldorm, Armos Knights, Lanmolas (and rocks), Mothula, Helmasaur King, Kholdstare (shell, ice
    // balls), Vitreous, Blind (head, fireballs), Trinexx (heads, body)
    private readonly System.Collections.Generic.HashSet<byte> kBossSprites = new()
    {
        0x09, 0x53, 0x54, 0x88, 0x92, 0xa2, 0xa3, 0xa4, 0xbd, 0xbe, 0xce, 0xcb, 0xcc, 0xcd,
    };

    /// <summary>
    /// The game room whose sprite colors a room takes (its palette's three sprite palettes: a boss moved there drawn in
    /// its own room's colors), null its own.
    /// </summary>
    public Func<RoomId, RoomId?> SpriteColorsOf
    {
        get => s_colors;
        set
        {
            s_colors = value;
            ModHost.Enemies.SpritePalettesFrom = value == null ? null : r => value((RoomId)r) is RoomId from && (int)from is >= 0 and < 0x128 ? RoomRegistry.Instance.Original((int)from).Palette : -1;
        }
    }
    private Func<RoomId, RoomId?> s_colors;

    /// <summary>The game's own boss fights back (every rule off).</summary>
    public void Reset()
    {
        BlindAtOnce = null;
        HeartInMiddle = false;
        HeartAtLinkRoom = null;
        ArrghusOnGround = false;
        TrinexxNoIceFloor = false;
        MothulaNoSpikes = null;
        BossesWade = null;
        MoldormEyes = 2;
        VitreousEyesEmpty = false;
        SpriteColorsOf = null;
    }
}
