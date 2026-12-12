using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Where the game's characters and bosses move the main story on. With each, the game writes its story state (given
/// here); <see cref="GameStory.TakeOver"/> leaves that to a mod (the rest happens as in the game: the item given, the
/// follower, the cutscene, the warp).
/// </summary>
public enum StoryEvent
{
    /// <summary>The uncle leaves Link's house (the uncle-gone flag: no more intro).</summary>
    UncleLeftHouse = GameHost.kEvUncleLeftHouse,
    /// <summary>The uncle gives his sword in the secret passage (step 1, its flag, starting point 3).</summary>
    UncleGaveSword = GameHost.kEvUncleGaveSword,
    /// <summary>Zelda follows Link out of her cell (starting point 2).</summary>
    ZeldaFreed = GameHost.kEvZeldaFreed,
    /// <summary>Zelda reaches the sanctuary (step 2, starting point 1).</summary>
    ZeldaAtSanctuary = GameHost.kEvZeldaAtSanctuary,
    /// <summary>The priest has spoken his last (his flag: he is gone from the sanctuary).</summary>
    PriestDying = GameHost.kEvPriestDying,
    /// <summary>Link pushes the castle's mantle with Zelda (starting point 4).</summary>
    MantlePushed = GameHost.kEvMantlePushed,
    /// <summary>The lost old man follows Link (starting point 5).</summary>
    OldManFollows = GameHost.kEvOldManFollows,
    /// <summary>The old man is home and gives the mirror (starting point 1).</summary>
    OldManHome = GameHost.kEvOldManHome,
    /// <summary>Agahnim is beaten at the castle's top (step 3, his area event) - Link goes to the dark world.</summary>
    AgahnimBeaten = GameHost.kEvAgahnimBeaten,
    /// <summary>Link draws the Master Sword (map icon 5).</summary>
    MasterSwordDrawn = GameHost.kEvMasterSwordDrawn,
    /// <summary>Agahnim beaten in Ganon's Tower: the pyramid opens (its area event, map icon 6).</summary>
    PyramidOpened = GameHost.kEvPyramidOpened,
    /// <summary>Link gets a pendant (with the three: map icon 4). The pendant itself is an item (Game.Events.Player.ItemGiving).</summary>
    PendantGot = GameHost.kEvPendantGot,
    /// <summary>Link takes a dungeon's crystal (its bit in the crystals: taken over, Link does not get it).</summary>
    CrystalGot = GameHost.kEvCrystalGot,
    /// <summary>A crystal maiden has spoken (map icons 7, then 8 with the seven crystals).</summary>
    MaidenSpoke = GameHost.kEvMaidenSpoke,
    /// <summary>The priest sends Link for Zelda (map icon 1).</summary>
    PriestSentLink = GameHost.kEvPriestSentLink,
    /// <summary>The boy by the trough tells of Sahasrahla (map icon 2).</summary>
    TroughBoySpoke = GameHost.kEvTroughBoySpoke,
    /// <summary>Sahasrahla sends Link for the pendants, or gives the Pegasus boots (map icon 3).</summary>
    SahasrahlaSpoke = GameHost.kEvSahasrahlaSpoke,
    /// <summary>Side quest: the hobo under the bridge gives his bottle (0x3C9 bit 0x01).</summary>
    HoboGaveBottle = GameHost.kEvHoboGaveBottle,
    /// <summary>Side quest: the bottle vendor sold his bottle (0x3C9 bit 0x02).</summary>
    BottleVendorSold = GameHost.kEvBottleVendorSold,
    /// <summary>Side quest: the flute boy's song is over (0x3C9 bit 0x08).</summary>
    FluteKidDone = GameHost.kEvFluteKidDone,
    /// <summary>Side quest: the locksmith opened the chest and gave his reward (0x3C9 bit 0x10).</summary>
    LocksmithRewarded = GameHost.kEvLocksmithRewarded,
    /// <summary>Side quest: the lost smith is home (0x3C9 bit 0x20).</summary>
    SmithyPartnerHome = GameHost.kEvSmithyPartnerHome,
    /// <summary>Side quest: the smiths took Link's sword to temper it (0x3C9 bit 0x80 set).</summary>
    SmithyTookSword = GameHost.kEvSmithyTookSword,
    /// <summary>Side quest: the smiths gave the tempered sword back (0x3C9 bit 0x80 cleared).</summary>
    SmithyGaveSword = GameHost.kEvSmithyGaveSword,
}

/// <summary>The game's characters of the main story a mod may take away (or give to its own sprite).</summary>
public enum StoryNpc
{
    /// <summary>Link's uncle (sprite 0x73 outside the sanctuary): in the house's intro and the secret passage.</summary>
    Uncle,
    /// <summary>The sanctuary's priest (sprite 0x73 in room 0x12).</summary>
    Priest,
    /// <summary>Princess Zelda (sprite 0x76): in her cell and at the sanctuary.</summary>
    Zelda,
    /// <summary>The lost old man on Death Mountain (sprite 0xAD).</summary>
    OldMan,
    /// <summary>The sages Sahasrahla and Aginah (sprite 0x16).</summary>
    Sage,
}

/// <param name="Event">What happened.</param>
/// <param name="GameWrote">The game wrote its story state (else the mod that took it over must).</param>
public readonly record struct StoryEventArgs(StoryEvent Event, bool GameWrote);

public sealed partial class GameStory
{
    private readonly bool[] s_takenOver = new bool[GameHost.kStoryEvents];
    private readonly bool[] s_removed = new bool[Enum.GetValues<StoryNpc>().Length];
    private readonly List<StoryEventArgs> s_happened = new();
    private readonly int[] s_lastFrame = new int[GameHost.kStoryEvents];
    private int s_frame = 1;

    /// <summary>
    /// The mod writes the story state of this event itself (from <see cref="EventHub.StoryEvents.Happened"/>): the game no
    /// longer does (<see cref="GiveBack"/> gives it back to the game).
    /// </summary>
    public void TakeOver(StoryEvent e) => s_takenOver[(int)e] = true;

    /// <summary>The game writes this event's story state again (after <see cref="TakeOver"/>).</summary>
    public void GiveBack(StoryEvent e) => s_takenOver[(int)e] = false;

    /// <summary>True when the game no longer writes this event's story state.</summary>
    public bool IsTakenOver(StoryEvent e) => s_takenOver[(int)e];

    /// <summary>
    /// Hides one of the game's story characters: it no longer appears (its room or area loads without it). Give its
    /// role to a mod's sprite (<see cref="Game.Actors"/>) and story events. <see cref="ShowNpc"/> brings it back.
    /// </summary>
    public void HideNpc(StoryNpc npc) => SetHidden(npc, true);

    /// <summary>A story character hidden by <see cref="HideNpc"/> appears again.</summary>
    public void ShowNpc(StoryNpc npc) => SetHidden(npc, false);

    private void SetHidden(StoryNpc npc, bool hidden)
    {
        s_removed[(int)npc] = hidden;
        ModHost.Enemies.SpriteRemoved = Array.Exists(s_removed, r => r) ? IsRemoved : null;
    }

    /// <summary>True when a game story character is hidden (<see cref="HideNpc"/>).</summary>
    public bool IsNpcHidden(StoryNpc npc) => s_removed[(int)npc];

    /// <summary>ModHost.Story.StoryEvent while mods are loaded (ModHooks).</summary>
    internal bool OnEvent(int ev)
    {
        // Some happen over several frames (the mantle pushed): one event per run of frames.
        bool first = s_lastFrame[ev] < s_frame - 1;
        // a project's event writes this scene's story itself (GD Editor 2: the game's scenes as events), at once
        bool byEvent = !s_takenOver[ev] && SceneHandler != null && SceneHandler(ev, first);
        if (first)
            s_happened.Add(new StoryEventArgs((StoryEvent)ev, !s_takenOver[ev] && !byEvent));
        s_lastFrame[ev] = s_frame;
        return !s_takenOver[ev] && !byEvent;
    }

    /// <summary>
    /// What writes the story's scenes instead of the game (the events with commands, Game.Scripts): given the scene (a
    /// <see cref="StoryEvent"/>) and whether it is its first frame, true when it writes it (the game's own then does
    /// not). Null: the game writes them all.
    /// </summary>
    public Func<int, bool, bool> SceneHandler { get; set; }

    /// <summary>The self test's: a scene happening alone (its first frame), as the game's code asks; true: the game writes it.</summary>
    internal bool OnEventForTest(int ev) { s_frame += 2; bool w = OnEvent(ev); s_happened.Clear(); return w; }

    private Func<int, int?> s_fortune;

    /// <summary>
    /// The fortune teller's readings: given the game's message (its hint for Link's next step), the message to show
    /// (a game message or a <see cref="TextRegistry"/> id), null for the game's. Null gives the readings back.
    /// </summary>
    public Func<int, int?> FortuneTeller
    {
        get => s_fortune;
        set
        {
            s_fortune = value;
            ModHost.Story.FortuneReading = value == null ? null : m =>
            {
                try { return s_fortune(m) ?? m; }
                catch (Exception e) { ModLog.Error(null, "Story.FortuneTeller failed", e); return m; }
            };
        }
    }

    private bool IsRemoved(int k)
    {
        int type = sprite_type[k];
        StoryNpc? npc = type switch
        {
            0x73 => (byte)dungeon_room_index == 0x12 ? StoryNpc.Priest : StoryNpc.Uncle,
            0x76 => StoryNpc.Zelda,
            0xad => StoryNpc.OldMan,
            0x16 => StoryNpc.Sage,
            _ => null,
        };
        return npc is StoryNpc n && s_removed[(int)n];
    }

    /// <summary>At the end of a game frame (ModHooks): the story events of that frame.</summary>
    internal void RaiseEvents()
    {
        s_frame++;
        if (s_happened.Count == 0)
            return;
        var list = s_happened.ToArray();
        s_happened.Clear();
        foreach (var a in list)
            EventHub.Instance.Story.Happened.Raise(a);
    }

    private void ResetEvents()
    {
        Array.Clear(s_takenOver);
        Array.Clear(s_removed);
        s_happened.Clear();
        ModHost.Enemies.SpriteRemoved = null;
        FortuneTeller = null;
    }
}
