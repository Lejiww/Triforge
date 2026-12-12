using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A game played without a sword (the randomizers' "swordless" mode): what the original game only lets
/// the sword do, given to other means. Everything is off in the original game; a mod turns on what it wants (for every
/// game file, until it turns it off).
/// </summary>
public sealed partial class NoSwordRules
{
    /// <summary>The one NoSwordRules (<c>Game</c> gives it).</summary>
    internal static readonly NoSwordRules Instance = new();

    private NoSwordRules() { }

    /// <summary>Ether, Bombos and Quake cast with no sword (the game: a sword in Link's hand).</summary>
    public bool MedallionsWork { get => ModHost.Items.MedallionsWithoutSword; set => ModHost.Items.MedallionsWithoutSword = value; }

    /// <summary>The Ether and Bombos tablets give their medallion when read with the Book while Link has the hammer
    /// (the game: the Master Sword or better).</summary>
    public bool TabletsWithHammer { get => ModHost.Items.TabletsWithHammer; set => ModHost.Items.TabletsWithHammer = value; }

    /// <summary>The curtains the sword slashes (Agahnim's Tower, Skull Woods) are open from the start.</summary>
    public bool CurtainsOpen { get => ModHost.Items.CurtainsOpen; set => ModHost.Items.CurtainsOpen = value; }

    /// <summary>The hammer breaks the castle's magic barrier (the game: it shocks Link without the Master Sword).</summary>
    public bool HammerBreaksBarrier { get => ModHost.Items.HammerBreaksBarrier; set => ModHost.Items.HammerBreaksBarrier = value; }

    /// <summary>The hammer hurts Ganon (the game: never); his last form still wants the silver arrows.</summary>
    public bool HammerHurtsGanon { get => ModHost.Items.HammerHurtsGanon; set => ModHost.Items.HammerHurtsGanon = value; }

    /// <summary>All of the above at once.</summary>
    public void Set(bool on) => MedallionsWork = TabletsWithHammer = CurtainsOpen = HammerBreaksBarrier = HammerHurtsGanon = on;
}
