using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The game's story as RPG Maker's named switches and variables (GD Editor 2, phase 3): switches and variables from
/// <see cref="First"/> on are not the events' own but the game file's own bytes (the story's marks, the side quests, the
/// pendants and crystals, the story's step, who follows Link). The events read and write them like their own; the game
/// answers them as it answers its own story (the uncle gone, Zelda at the sanctuary...). Their names are fixed.
/// </summary>
internal static class GameState
{
    /// <summary>The first number of the game's switches and variables (the events' own stop well before: 5000 at most).</summary>
    public const int First = 9001;

    internal sealed record Entry(string Name, string Words, Func<int> Get, Action<int> Set)
    {
        public bool ReadOnly => Set == null;
    }

    private static Entry Bit(string name, string words, int addr, int mask) =>
        new(name, words, () => (Game.Memory.g_ram[addr] & mask) != 0 ? 1 : 0, v => Game.Memory.g_ram[addr] = (byte)(v != 0 ? Game.Memory.g_ram[addr] | mask : Game.Memory.g_ram[addr] & ~mask));

    private static Entry Prize(PrizeKind kind, int n) =>
        new(kind == PrizeKind.Pendant ? EventCommands.Prize(0, n) : $"Crystal {n}", $"Link has {(kind == PrizeKind.Pendant ? "the " + EventCommands.Prize(0, n) : "crystal " + n)}",
            () => EventWorld.HasPrize(kind == PrizeKind.Pendant ? 0 : 1, n) ? 1 : 0, v => EventWorld.SetPrize(kind == PrizeKind.Pendant ? 0 : 1, n, v != 0));

    private const int kFlags = 0xF3C6, kQuests = 0xF3C9;

    /// <summary>The game's switches (switch <see cref="First"/> + i is Switches[i]).</summary>
    public static readonly Entry[] Switches =
    {
        Bit("Uncle left the house", "The uncle has left Link's house (the intro's call is over)", kFlags, 0x10),
        Bit("Uncle gave the sword", "Link took his uncle's sword and shield in the castle's passage", kFlags, 0x01),
        Bit("Zelda at the sanctuary", "Zelda was brought to the sanctuary", kFlags, 0x04),
        Bit("Priest is dead", "The sanctuary's priest spoke his last words", kFlags, 0x02),
        Bit("Aginah spoke", "Aginah told Link of the Book of Mudora", kFlags, 0x20),
        Bit("Hobo gave the bottle", "The man under the bridge gave his bottle", kQuests, 0x01),
        Bit("Bottle bought", "The bottle seller's bottle was bought", kQuests, 0x02),
        Bit("Flute boy gave the shovel", "The flute boy's quest is done", kQuests, 0x08),
        Bit("Purple chest opened", "The purple chest was opened (its bottle given)", kQuests, 0x10),
        Bit("Smith's partner home", "The smith's partner was brought home: the smiths temper swords", kQuests, 0x20),
        Bit("Smiths have the sword", "The smiths were paid to temper the sword (it is with them until it is ready)", kQuests, 0x80),
        Prize(PrizeKind.Pendant, 1), Prize(PrizeKind.Pendant, 2), Prize(PrizeKind.Pendant, 3),
        Prize(PrizeKind.Crystal, 1), Prize(PrizeKind.Crystal, 2), Prize(PrizeKind.Crystal, 3), Prize(PrizeKind.Crystal, 4),
        Prize(PrizeKind.Crystal, 5), Prize(PrizeKind.Crystal, 6), Prize(PrizeKind.Crystal, 7),
        Bit("Agahnim's mark", "The world's mark of Agahnim beaten at the castle (area 02's event, as the game writes it then)", Game.Memory.save_ow_event_info_offset + 0x02, 0x20),
        Bit("Castle's hole open", "Agahnim beaten again: the castle area's event (0x1B, 0x20), as the game writes it when the pyramid opens", Game.Memory.save_ow_event_info_offset + 0x1b, 0x20),
    };

    /// <summary>The game's variables (variable <see cref="First"/> + i is Variables[i]).</summary>
    public static readonly Entry[] Variables =
    {
        new("Chapter", "The story's step: 0 the start, 1 the uncle's sword, 2 Zelda rescued, 3 Agahnim beaten", () => Game.Memory.sram_progress_indicator, v => Game.Memory.sram_progress_indicator = (byte)Math.Clamp(v, 0, 3)),
        new("Pendants", "How many pendants Link has (0-3)", () => EventWorld.PrizeCount(0), null),
        new("Crystals", "How many crystals Link has (0-7)", () => EventWorld.PrizeCount(1), null),
        new("Follower", "Who follows Link: 0 no one, 1 Zelda, 4 the old man, 6 the blind maiden, 7 the frog, 8 the smith, 9 the locksmith's man, 10 Kiki, 12 the purple chest, 13 the super bomb", () => Game.Memory.follower_indicator, v => Game.Memory.follower_indicator = (byte)Math.Clamp(v, 0, 14)),
        new("Map marker", "What the world map marks (the story's next place, 0-8: the sanctuary, the elder, the pendants, the Master Sword, the castle, the crystals, Ganon's Tower)", () => Game.Memory.savegame_map_icons_indicator, v => Game.Memory.savegame_map_icons_indicator = (byte)Math.Clamp(v, 0, 8)),
        new("Starting point", "Where a game file loaded starts: 0 Link's house, 1 the sanctuary, 2 Zelda's cell, 3 the secret passage, 4 behind the castle's mantle, 5 the old man's cave, 6 the Dark World's mountain", () => Game.Memory.which_starting_point, v => Game.Memory.which_starting_point = (byte)Math.Clamp(v, 0, 255)),
        new("Dungeon", "The dungeon Link is in (0 the sewers, 1 the castle, 2 the Eastern Palace... 13 Ganon's Tower; -1 outside)", () => (Game.Memory.cur_palace_index_x2 & 0xff) == 0xff ? -1 : (Game.Memory.cur_palace_index_x2 & 0xff) >> 1, null),
    };

    public static bool IsGame(int n) => n >= First;
    public static Entry Switch(int n) => n >= First && n - First < Switches.Length ? Switches[n - First] : null;
    public static Entry Variable(int n) => n >= First && n - First < Variables.Length ? Variables[n - First] : null;

    // ---------------------------------------------------------------- the story's gates

    /// <summary>The story's gates a project sets: the game's rule each answers (StoryRule), its name, the game's own condition in words.</summary>
    public static readonly (StoryRule Rule, string Name, string Game)[] Gates =
    {
        (StoryRule.MasterSword, "The Master Sword", "Link has the three pendants"),
        (StoryRule.CastleBarrier, "The castle's barrier", "Link has the Master Sword (he cuts it)"),
        (StoryRule.GanonsTower, "Ganon's Tower", "Link has the seven crystals"),
        (StoryRule.MoonPearl, "Link's form in the Dark World", "Link has the Moon Pearl"),
    };

    private static readonly HashSet<StoryRule> s_set = new();

    /// <summary>The book's gates given to the game's story rules (the ones not set: the game's own again).</summary>
    public static void ApplyGates(EventBook book, MapEventRunner runner)
    {
        foreach (var r in s_set) Game.Story.SetRule(r, null);
        s_set.Clear();
        if (book?.Gates == null) return;
        foreach (var g in book.Gates)
        {
            if (g.Kind == GateKind.Game || !Enum.TryParse<StoryRule>(g.Rule, out var rule) || !Gates.Any(x => x.Rule == rule)) continue;
            var gate = g;
            Game.Story.SetRule(rule, () => Holds(gate, runner));
            s_set.Add(rule);
        }
    }

    public static bool Holds(StoryGate g, MapEventRunner runner) => g.Kind switch
    {
        GateKind.Always => true,
        GateKind.Never => false,
        GateKind.Switch => runner.Switch(g.A),
        GateKind.Variable => runner.Variable(g.A) >= g.B,
        GateKind.Item => g.A >= 0 && Game.Items[(ItemId)g.A].Has,
        _ => false,
    };
}

