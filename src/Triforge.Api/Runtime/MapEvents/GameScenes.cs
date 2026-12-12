using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The game's story scenes as events (GD Editor 2, phase 4): the 24 places where the C writes the story (the uncle
/// leaving the house, giving his sword, Zelda freed, at the sanctuary, Agahnim beaten, the pendants, the crystals, the
/// side quests...). A project made from the real game holds an event for each, its page started by the scene
/// (<see cref="EventTrigger.Scene"/>) with the commands that write what the C writes there (the game's switches and
/// variables: GameState); the C no longer writes it (<see cref="GameStory"/>'s scene handler), the event does - at
/// the very moment the C would (its commands that do not wait run at once, inside the game's frame). Changed, the
/// story follows the event; the scene's characters still play the game's own scene (their walk, their words, their gifts).
/// </summary>
internal static class GameScenes
{
    internal sealed record Scene(StoryEvent Event, string Name, string Words, int Sprite, string Map, Func<List<EventCommand>> Story)
    {
        /// <summary>The game's messages its people say in it (the C's Sprite_ShowMessage... calls), in order.</summary>
        public int[] Said { get; init; } = Array.Empty<int>();
        /// <summary>What its people give: (sprite type, the game's item).</summary>
        public (int Sprite, int Item)[] Gifts { get; init; } = Array.Empty<(int, int)>();

        /// <summary>The scene's commands as the game plays it: its words, its gifts, then what it writes of the story.</summary>
        public List<EventCommand> Commands()
        {
            var l = Said.Select(m => new EventCommand { Op = "gamewords", N = new[] { m } }).ToList();
            l.AddRange(Gifts.Select(g => new EventCommand { Op = "gamegift", N = new[] { g.Sprite, g.Item } }));
            l.AddRange(Story());
            return l;
        }
    }

    // the game's switches and variables (GameState)
    private const int SwUncleLeft = 9001, SwUncleGave = 9002, SwPriestDead = 9004, SwHobo = 9006, SwBottle = 9007, SwFlute = 9008,
        SwLocksmith = 9009, SwSmithHome = 9010, SwSmithsSword = 9011, SwAgahnimMark = 9022, SwCastleHole = 9023;
    private const int VarChapter = 9001, VarPendants = 9002, VarCrystals = 9003, VarMarker = 9005, VarStart = 9006, VarDungeon = 9007;

    private static EventCommand Sw(int n, bool on) => new() { Op = "switch", N = new[] { n, n, on ? 1 : 0 } };
    private static EventCommand Set(int v, int value) => new() { Op = "variable", N = new[] { v, v, 0, 0, value, 0 } };
    // if variable v (compare: 0 =, 1 >=, 2 <=, 3 >, 4 <, 5 !=) value
    private static EventCommand If(int v, int compare, int value) => new() { Op = "if", N = new[] { 1, v, compare, value, 0 } };
    private static EventCommand End() => new() { Op = "end" };
    private static List<EventCommand> L(params EventCommand[] c) => c.ToList();

    public static readonly Scene[] All =
    {
        new(StoryEvent.UncleLeftHouse, "The uncle leaves the house", "The uncle walks out of Link's house (no more intro)", 0x73, "room:104", () => L(Sw(SwUncleLeft, true))) { Said = new[] { 0x1f, 0x0d } },
        new(StoryEvent.UncleGaveSword, "The uncle gives his sword", "In the castle's secret passage, the dying uncle gives Link his sword and shield", 0x73, "room:055",
            () => L(Set(VarStart, 3), Sw(SwUncleGave, true), Set(VarChapter, 1))) { Said = new[] { 0x0e }, Gifts = new[] { (0x73, 0x00) } },
        new(StoryEvent.ZeldaFreed, "Zelda freed", "Zelda follows Link out of her cell", 0x76, "room:080", () => L(Set(VarStart, 2))) { Said = new[] { 0x1c, 0x25, 0x24 } },
        new(StoryEvent.ZeldaAtSanctuary, "Zelda at the sanctuary", "Zelda reaches the sanctuary: the story's second chapter", 0x76, "room:012", () => L(Set(VarStart, 1), Set(VarChapter, 2))) { Said = new[] { 0x1d, 0x1e } },
        new(StoryEvent.PriestSentLink, "The priest sends Link", "The priest tells Link to seek the elder (the map marks the sanctuary)", 0x73, "room:012", () => L(Set(VarMarker, 1))) { Said = new[] { 0x17, 0x18, 0x16 } },
        new(StoryEvent.PriestDying, "The priest's last words", "The priest, struck down, speaks his last", 0x73, "room:012", () => L(Sw(SwPriestDead, true))) { Said = new[] { 0x1b } },
        new(StoryEvent.MantlePushed, "The mantle pushed", "With Zelda, Link pushes the castle's mantle aside", 0xEE, "room:051", () => L(Set(VarStart, 4))),
        new(StoryEvent.OldManFollows, "The old man follows", "The lost old man follows Link on the mountain", 0xAD, "", () => L(Set(VarStart, 5))),
        new(StoryEvent.OldManHome, "The old man is home", "The old man, home, gives the mirror", 0xAD, "", () => L(Set(VarStart, 1))) { Said = new[] { 0x9c }, Gifts = new[] { (0xAD, 0x1a) } },
        new(StoryEvent.AgahnimBeaten, "Agahnim beaten", "Agahnim beaten at the castle's top: the story's third chapter, Link sent to the Dark World", 0x7A, "room:020",
            () => L(Set(VarChapter, 3), Sw(SwAgahnimMark, true))),
        new(StoryEvent.MasterSwordDrawn, "The Master Sword drawn", "Link draws the Master Sword (the map marks the castle)", 0x62, "area:80", () => L(Set(VarMarker, 5))) { Gifts = new[] { (0x62, 0x01) } },
        new(StoryEvent.PyramidOpened, "The pyramid opened", "Agahnim beaten again: Ganon flies to the pyramid", 0x7A, "room:00D", () => L(Sw(SwCastleHole, true))),
        new(StoryEvent.PendantGot, "A pendant", "Link holds up a pendant (with the three: the map marks the Master Sword)", -1, "",
            () => L(If(VarPendants, 1, 3), Set(VarMarker, 4), End())),
        new(StoryEvent.CrystalGot, "A crystal", "Link takes the dungeon's crystal", -1, "", () => L(new EventCommand { Op = "prize", N = new[] { 1, 0, 1 } })),
        new(StoryEvent.MaidenSpoke, "A maiden speaks", "A crystal maiden speaks (the map marks the next crystals, then Ganon's Tower)", -1, "",
            () => L(If(VarDungeon, 0, 6), If(VarMarker, 4, 7), Set(VarMarker, 7), End(), End(), If(VarCrystals, 1, 7), Set(VarMarker, 8), End())),
        new(StoryEvent.TroughBoySpoke, "The boy by the trough", "The boy tells of the elder (the map marks him)", 0x3C, "", () => L(Set(VarMarker, 2))) { Said = new[] { 0x147, 0x148 } },
        new(StoryEvent.SahasrahlaSpoke, "The elder speaks", "Sahasrahla sends Link for the pendants (the map marks them)", 0x16, "", () => L(Set(VarMarker, 3))) { Said = new[] { 0x33, 0x37 }, Gifts = new[] { (0x16, 0x4b) } },
        new(StoryEvent.HoboGaveBottle, "The hobo's bottle", "The man under the bridge gives his bottle", 0x2B, "", () => L(Sw(SwHobo, true))) { Said = new[] { 0xd7 }, Gifts = new[] { (0x2B, 0x16) } },
        new(StoryEvent.BottleVendorSold, "The bottle sold", "The bottle vendor sells his bottle", 0x75, "", () => L(Sw(SwBottle, true))) { Said = new[] { 0xd2, 0xd3, 0xd4, 0xd5, 0xd6, 0xd1 }, Gifts = new[] { (0x75, 0x16) } },
        new(StoryEvent.FluteKidDone, "The flute boy's song", "The flute boy hears his flute once more", 0x2E, "", () => L(Sw(SwFlute, true))) { Said = new[] { 0xe5, 0xe6, 0xe7, 0xe8, 0xe9 }, Gifts = new[] { (0x2E, 0x13) } },
        new(StoryEvent.LocksmithRewarded, "The purple chest opened", "The locksmith opens the purple chest and gives its bottle", 0x39, "", () => L(Sw(SwLocksmith, true))) { Said = new[] { 0x107, 0x109, 0x10a, 0x10b, 0x10c }, Gifts = new[] { (0x39, 0x16) } },
        new(StoryEvent.SmithyPartnerHome, "The smith's partner home", "The frog brought home is a smith again: the smiths temper swords", 0x1A, "", () => L(Sw(SwSmithHome, true))) { Said = new[] { 0xe1, 0xe2, 0xe3 } },
        new(StoryEvent.SmithyTookSword, "The smiths take the sword", "The smiths, paid, take Link's sword to temper it", 0x1A, "", () => L(Sw(SwSmithsSword, true))) { Said = new[] { 0xd8, 0xe0, 0xd9, 0xda, 0xdb, 0xdc, 0xdd, 0xde } },
        new(StoryEvent.SmithyGaveSword, "The smiths give the sword back", "The smiths give the tempered sword back", 0x1A, "", () => L(Sw(SwSmithsSword, false))) { Said = new[] { 0xdf, 0xe4 }, Gifts = new[] { (0x1A, 0x02) } },
    };

    /// <summary>A person's words in a scene: the scene (the first that says it).</summary>
    public static readonly Dictionary<int, Scene> ByWords = All.SelectMany(sc => sc.Said.Select(m => (m, sc))).GroupBy(x => x.m).ToDictionary(g => g.Key, g => g.First().sc);

    public static Scene Of(StoryEvent e) => All.FirstOrDefault(s => s.Event == e);
    public static Scene Of(string name) => Enum.TryParse<StoryEvent>(name, out var e) ? Of(e) : null;

    // the commands that run at once, inside the game's frame, as the C writes (they do not wait, nor show anything)
    private static readonly HashSet<string> kAtOnce = new() { "switch", "variable", "selfswitch", "if", "else", "end", "comment", "label", "jump", "loop", "break", "exit", "gamewords", "gamegift", "prize", "dungeonitem", "story", "rupees", "bombs", "arrows", "keys", "hearts", "maxhearts", "magic", "fullheal", "chest", "boss" };

    /// <summary>True when every command runs at once (nothing waits, nothing is shown).</summary>
    public static bool AtOnce(IEnumerable<EventCommand> cmds) => cmds.All(c => kAtOnce.Contains(c.Op));
}
