using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Engine.Achievements;

/// <summary>
/// The game's own achievements (the original A Link to the Past), each one read from the game's memory and never
/// changing it: the game file's saved part (items, pendants and crystals, the story's progress) and where Link is.
/// In the spirit of the community's sets: the story, each dungeon, each boss beaten without being hurt, every item,
/// the collections, a few places and surprises.
/// </summary>
internal static class GameAchievements
{
    // The dungeons with a prize: the game's palace index (cur_palace_index_x2 / 2), the prize's bit (the game's
    // kDungeonCrystalPendantBit: pendants in link_which_pendants, crystals in link_has_crystals), the boss's room.
    private readonly record struct Dungeon(string Id, string Name, int Palace, bool Crystal, int BossRoom, string Boss);

    private static readonly Dungeon[] kDungeons =
    {
        new("eastern", "the Eastern Palace", 2, false, 0xc8, "the Armos Knights"),
        new("desert", "the Desert Palace", 3, false, 0x33, "the Lanmolas"),
        new("hera", "the Tower of Hera", 10, false, 0x07, "Moldorm"),
        new("darkness", "the Palace of Darkness", 6, true, 0x5a, "the Helmasaur King"),
        new("swamp", "the Swamp Palace", 5, true, 0x06, "Arrghus"),
        new("skull", "the Skull Woods", 8, true, 0x29, "Mothula"),
        new("thieves", "Thieves' Town", 11, true, 0xac, "Blind"),
        new("ice", "the Ice Palace", 9, true, 0xde, "Kholdstare"),
        new("mire", "Misery Mire", 7, true, 0x90, "Vitreous"),
        new("turtle", "Turtle Rock", 12, true, 0xa4, "Trinexx"),
    };

    private static bool HasPrize(Dungeon d) =>
        ((d.Crystal ? link_has_crystals : link_which_pendants) & ZeldaRtl.kDungeonCrystalPendantBit[d.Palace]) != 0;

    private static Achievement A(string id, string name, string description, Func<bool> condition, bool hidden = false) =>
        new(Achievement.GameSource, id, name, description) { Condition = condition, Hidden = hidden };

    private static Achievement M(string id, string name, string description, int goal, Func<int> measure, bool hidden = false) =>
        new(Achievement.GameSource, id, name, description) { Goal = goal, Measure = measure, Hidden = hidden };

    public static IEnumerable<Achievement> Make()
    {
        // ---- the story
        yield return A("sword", "Armed and Ready", "Get a sword.", () => link_sword_type is >= 1 and <= 4);
        yield return A("princess", "Out of the Dungeon", "Bring Princess Zelda safely to the Sanctuary.", () => sram_progress_indicator >= 2);
        yield return A("master_sword", "The Blade of Evil's Bane", "Draw the Master Sword from its pedestal.", () => link_sword_type is >= 2 and <= 4);
        yield return A("agahnim", "The Wizard Falls", "Defeat Agahnim at the top of Hyrule Castle.", () => sram_progress_indicator >= 3);
        yield return A("dark_world", "The Other Side", "Set foot in the Dark World.", () => savegame_is_darkworld != 0, hidden: true);
        yield return A("tempered", "Forged Anew", "Have the smiths temper your sword.", () => link_sword_type is >= 3 and <= 4);
        yield return A("golden_sword", "Gleaming Gold", "Get the Golden Sword.", () => link_sword_type == 4);
        yield return A("face_ganon", "The Final Battle", "Face Ganon at the bottom of the Pyramid.", () => InRoom(0x00));
        yield return A("triforce", "The Triforce", "Defeat Ganon and touch the Triforce.", () => main_module_index == 0x19);

        // ---- the dungeons (their prize won), and all of them
        foreach (var d in kDungeons)
            yield return A(d.Id, d.Crystal ? $"Crystal of {Short(d)}" : $"Pendant of {Short(d)}",
                $"Win the {(d.Crystal ? "crystal" : "pendant")} of {d.Name}.", () => HasPrize(d));
        yield return M("pendants", "Three Virtues", "Win all three pendants.", 3, () => Bits(link_which_pendants & 7));
        yield return M("crystals", "Seven Maidens", "Free all seven maidens from their crystals.", 7, () => Bits(link_has_crystals & 0x7f));

        // ---- the bosses, beaten without being hurt
        foreach (var d in kDungeons)
        {
            var f = new Flawless(d.BossRoom, () => HasPrize(d));
            yield return A($"{d.Id}_flawless", $"Untouched: {Capital(d.Boss)}", $"Beat {d.Boss} in {d.Name} without being hurt.", f.Check);
        }
        var aga = new Flawless(0x20, () => sram_progress_indicator >= 3);
        yield return A("agahnim_flawless", "Untouched: Agahnim", "Defeat Agahnim in Hyrule Castle without being hurt.", aga.Check);
        var ganon = new Flawless(0x00, () => main_module_index == 0x19);
        yield return A("ganon_flawless", "Untouched: Ganon", "Defeat Ganon without being hurt.", ganon.Check);

        // ---- the items
        yield return A("bow", "Bow and Arrow", "Get the bow.", () => link_item_bow != 0);
        yield return A("silver_arrows", "Silver Lining", "Get the silver arrows.", () => link_item_bow >= 3);
        yield return A("boomerang", "It Comes Back", "Get the boomerang.", () => link_item_boomerang != 0);
        yield return A("red_boomerang", "Faster Than Before", "Get the magical boomerang.", () => link_item_boomerang == 2);
        yield return A("hookshot", "Hooked", "Get the hookshot.", () => link_item_hookshot != 0);
        yield return A("mushroom", "Fungus Among Us", "Find the mushroom.", () => link_item_mushroom != 0);
        yield return A("powder", "A Pinch of Magic", "Get the magic powder.", () => link_item_mushroom == 2);
        yield return A("fire_rod", "Playing with Fire", "Get the fire rod.", () => link_item_fire_rod != 0);
        yield return A("ice_rod", "Cold Hands", "Get the ice rod.", () => link_item_ice_rod != 0);
        yield return A("bombos", "Ring of Flames", "Get the Bombos medallion.", () => link_item_bombos_medallion != 0);
        yield return A("ether", "Storm Caller", "Get the Ether medallion.", () => link_item_ether_medallion != 0);
        yield return A("quake", "Earth Shaker", "Get the Quake medallion.", () => link_item_quake_medallion != 0);
        yield return A("lamp", "Let There Be Light", "Get the lamp.", () => link_item_torch != 0);
        yield return A("hammer", "Heavy Hitter", "Get the magic hammer.", () => link_item_hammer != 0);
        yield return A("shovel", "Dig It", "Get the shovel.", () => link_item_flute != 0);
        yield return A("flute", "A Song for the Bird", "Get the flute.", () => link_item_flute >= 2);
        yield return A("bird", "Taking Flight", "Wake the bird so the flute can call it.", () => link_item_flute == 3);
        yield return A("bug_net", "Bug Catcher", "Get the bug net.", () => link_item_bug_net != 0);
        yield return A("book", "Lost in Translation", "Get the Book of Mudora.", () => link_item_book_of_mudora != 0);
        yield return A("somaria", "Block Builder", "Get the Cane of Somaria.", () => link_item_cane_somaria != 0);
        yield return A("byrna", "Shielded by Magic", "Get the Cane of Byrna.", () => link_item_cane_byrna != 0);
        yield return A("cape", "Now You See Me", "Get the magic cape.", () => link_item_cape != 0);
        yield return A("mirror", "Mirror, Mirror", "Get the magic mirror.", () => link_item_mirror >= 2);
        yield return A("power_glove", "Strong Grip", "Get the power glove.", () => link_item_gloves != 0);
        yield return A("titans_mitt", "Titan's Strength", "Get the titan's mitt.", () => link_item_gloves >= 2);
        yield return A("boots", "Gotta Go Fast", "Get the Pegasus boots.", () => link_item_boots != 0);
        yield return A("flippers", "Just Keep Swimming", "Get the Zora's flippers.", () => link_item_flippers != 0);
        yield return A("moon_pearl", "True Self", "Get the Moon Pearl.", () => link_item_moon_pearl != 0);
        yield return A("fire_shield", "Fireproof", "Get the red shield.", () => link_shield_type >= 2);
        yield return A("mirror_shield", "Reflective", "Get the mirror shield.", () => link_shield_type >= 3);
        yield return A("blue_mail", "Dressed in Blue", "Get the blue mail.", () => link_armor >= 1);
        yield return A("red_mail", "Seeing Red", "Get the red mail.", () => link_armor >= 2);

        // ---- the collections
        yield return A("bottle", "Bottled Up", "Find a bottle.", () => Bottles() >= 1);
        yield return M("four_bottles", "Bottle Collector", "Own all four bottles.", 4, Bottles);
        yield return A("fairy_bottle", "Fairy in a Jar", "Catch a fairy in a bottle.", () => InBottle(6));
        yield return A("good_bee", "The Good Bee", "Catch the golden bee in a bottle.", () => InBottle(8), hidden: true);
        yield return A("alchemist", "Alchemist", "Carry a red, a green and a blue potion at the same time.", () => InBottle(3) && InBottle(4) && InBottle(5));
        yield return M("ten_hearts", "Big-Hearted", "Reach ten hearts.", 10, () => link_health_capacity / 8);
        yield return M("twenty_hearts", "Heart of a Hero", "Reach twenty hearts.", 20, () => link_health_capacity / 8);
        yield return A("half_magic", "Half the Cost", "Halve the magic your items use.", () => link_magic_consumption >= 1);
        yield return A("quarter_magic", "A Quarter of It", "Cut the magic your items use to a quarter.", () => link_magic_consumption >= 2);
        yield return A("upgrade", "Wishes Granted", "Throw enough rupees to a great fairy to carry more bombs or arrows.", () => link_bomb_upgrades != 0 || link_arrow_upgrades != 0);
        yield return M("max_bombs", "Demolition Expert", "Carry as many bombs as the fairies allow.", 7, () => link_bomb_upgrades);
        yield return M("max_arrows", "Full Quiver", "Carry as many arrows as the fairies allow.", 7, () => link_arrow_upgrades);
        yield return A("rich", "Filthy Rich", "Hold 999 rupees.", () => link_rupees_goal >= 999);
        yield return M("inventory", "Fully Equipped", "Fill every place of the item menu with its best item.", kInventory.Length,
            () => { int n = 0; foreach (var has in kInventory) if (has()) n++; return n; });

        // ---- places and surprises
        yield return A("lost_woods", "Lost in the Woods", "Walk into the Lost Woods.", () => InArea(0x00));
        yield return A("death_mountain", "The Mountain Path", "Climb Death Mountain.", () => InArea(0x03));
        yield return A("desert", "Desert Wanderer", "Cross the Desert of Mystery.", () => InArea(0x30));
        yield return A("lake_hylia", "By the Lake", "Reach Lake Hylia.", () => InArea(0x35));
        yield return A("zora", "Zora's Domain", "Find the waterfall where the Zora king lives.", () => InArea(0x81));
        yield return A("pyramid", "The Pyramid of Power", "Stand on the Pyramid of the Dark World.", () => InArea(0x5b));
        yield return A("bunny", "All Ears", "Turn into a bunny in the Dark World.", () => link_is_bunny != 0, hidden: true);
        yield return A("game_over", "Not Quite Dead", "See the Game Over screen.", () => main_module_index == 0x12, hidden: true);

        // ---- challenges
        var net = new NetOnly();
        yield return A("net_gain", "Net Gain", "Defeat Agahnim in Hyrule Castle without swinging your sword: send his magic back with the bug net.", net.Check);
        var fowl = new ChickenRevenge();
        yield return A("fowl_play", "Fowl Play", "Anger the chickens and survive their revenge for 30 seconds.", fowl.Check);
        int pond = -1;
        yield return new Achievement(Achievement.GameSource, "make_a_wish", "Make a Wish", "Throw 100 rupees into the Pond of Happiness.")
        {
            Goal = 100,
            Tally = () =>
            {
                int now = link_rupees_in_pond, last = pond;
                pond = now;
                return last < 0 ? 0 : now >= last ? now - last : now + 100 - last;   // (a wish granted takes 100 off: Sprite_HappinessPond)
            },
        };
        var east = new Spotless(d => d == 2);
        yield return A("spotless_courage", "Spotless Courage", "Clear the Eastern Palace without taking a single hit.", east.Check);
        var dark = new Spotless(d => Array.Exists(kDungeons, x => x.Palace == d && x.Crystal));
        yield return A("spotless_crystal", "Spotless Crystal", "Clear a dungeon of the Dark World without taking a single hit.", dark.Check);

        // ---- the clock and the whole game (a game file begun with the achievements on: its time and Game Overs are known)
        yield return A("quick_rescue", "Quick Rescue", "Bring Princess Zelda to the Sanctuary in under 20 minutes of play.",
            () => sram_progress_indicator >= 2 && Timed(20 * 60));
        yield return A("in_a_flash", "In a Flash", "Draw the Master Sword in under an hour of play.",
            () => link_sword_type is >= 2 and <= 4 && Timed(60 * 60));
        yield return A("speed_hero", "Speed Hero", "Defeat Ganon in under three hours of play.",
            () => main_module_index == 0x19 && Timed(3 * 60 * 60));
        yield return A("never_say_die", "Never Say Die", "Defeat Ganon without a single Game Over in this game file.",
            () => main_module_index == 0x19 && AchievementBook.Stats.FromStart && AchievementBook.Stats.GameOvers == 0);
        yield return A("three_hearts", "Three-Heart Hero", "Defeat Ganon with no more than three hearts.",
            () => main_module_index == 0x19 && link_health_capacity <= 24);
        yield return A("purist", "Purist", "Defeat Ganon with the Master Sword, never tempered.",
            () => main_module_index == 0x19 && link_sword_type == 2);
        yield return A("green_tunic", "Green Tunic", "Defeat Ganon in the green mail.",
            () => main_module_index == 0x19 && link_armor == 0);

        // ---- secrets
        yield return A("purple_chest", "The Purple Chest", "Have the locksmith open the purple chest.",
            () => (sram_progress_indicator_3 & 0x10) != 0, hidden: true);
    }

    // Under that many seconds of play, counted from the game file's start (60 game frames a second).
    private static bool Timed(int seconds) => AchievementBook.Stats.FromStart && AchievementBook.Stats.Frames < seconds * 60L;

    // Every place of the item menu with its best item (a bottle: one at least).
    private static readonly Func<bool>[] kInventory =
    {
        () => link_item_bow >= 3, () => link_item_boomerang == 2, () => link_item_hookshot != 0, () => link_item_mushroom == 2,
        () => link_item_fire_rod != 0, () => link_item_ice_rod != 0, () => link_item_bombos_medallion != 0,
        () => link_item_ether_medallion != 0, () => link_item_quake_medallion != 0, () => link_item_torch != 0,
        () => link_item_hammer != 0, () => link_item_flute >= 2, () => link_item_bug_net != 0, () => link_item_book_of_mudora != 0,
        () => Bottles() >= 1, () => link_item_cane_somaria != 0, () => link_item_cane_byrna != 0, () => link_item_cape != 0,
        () => link_item_mirror >= 2,
    };

    private static string Short(Dungeon d) => d.Id switch
    {
        "eastern" => "Courage", "desert" => "Power", "hera" => "Wisdom", "darkness" => "Darkness", "swamp" => "the Swamp",
        "skull" => "the Woods", "thieves" => "the Thieves", "ice" => "Ice", "mire" => "the Mire", _ => "the Turtle",
    };

    private static string Capital(string s) => s.StartsWith("the ") ? "The " + s[4..] : s;

    private static int Bits(int v)
    {
        int n = 0;
        for (; v != 0; v &= v - 1)
            n++;
        return n;
    }

    // A bottle holds: 0 none, 1 the unused mushroom, 2 empty, 3 red, 4 green, 5 blue potion, 6 a fairy, 7 a bee, 8 the good bee.
    private static int Bottles()
    {
        int n = 0;
        for (int i = 0; i < 4; i++)
            if (Get_link_bottle_info(i) >= 2)
                n++;
        return n;
    }

    private static bool InBottle(int what)
    {
        for (int i = 0; i < 4; i++)
            if (Get_link_bottle_info(i) == what)
                return true;
        return false;
    }

    private static bool InRoom(int room) => main_module_index == 0x07 && player_is_indoors != 0 && dungeon_room_index == room;

    private static bool InArea(int area) => player_is_indoors == 0 && main_module_index is 0x09 or 0x0b && (overworld_area_index & 0xff) == area;

    /// <summary>
    /// Agahnim in Hyrule Castle beaten without the sword: in his room (0x20) the sword never swung (button_b_frames,
    /// the swing's frames), then the story's step set by his defeat. His magic can only be sent back by the sword or the
    /// bug net (the hammer is not to be had before him): without the sword, the net it was.
    /// </summary>
    private sealed class NetOnly
    {
        private bool _inside, _sword;

        public bool Check()
        {
            bool here = player_is_indoors != 0 && dungeon_room_index == 0x20 && main_module_index is 0x07 or 0x0e
                     || _inside && main_module_index is not (0x07 or 0x0e or 0x12);   // his fall and what follows
            if (!here)
            {
                _inside = false;
                return false;
            }
            if (!_inside)
            {
                _inside = true;
                _sword = sram_progress_indicator >= 3;   // already beaten: nothing to prove
            }
            if (button_b_frames != 0)
                _sword = true;
            return !_sword && sram_progress_indicator >= 3;
        }
    }

    /// <summary>
    /// The chickens' revenge survived for 30 seconds: the avengers (a cucco with sprite_C set, called by one hit too
    /// often: Cucco_SummonAvenger) on the screen that long, a gap of a second at most, Link never falling.
    /// </summary>
    private sealed class ChickenRevenge
    {
        private int _frames, _gap;

        public bool Check()
        {
            bool avengers = false;
            if (player_is_indoors == 0 && main_module_index is 0x09 or 0x0e)
                for (int k = 0; k < 16; k++)
                    if (sprite_state[k] != 0 && sprite_type[k] == 0x0b && sprite_C[k] != 0)
                    {
                        avengers = true;
                        break;
                    }
            if (main_module_index == 0x12 || link_health_current == 0)
                _frames = 0;   // fallen: start over
            else if (avengers)
            {
                _frames++;
                _gap = 0;
            }
            else if (_frames > 0 && ++_gap > 60)
                _frames = 0;
            return _frames >= 30 * 60;
        }
    }

    /// <summary>
    /// A whole dungeon cleared without being hurt: Link seen walking into it with its prize not won (a dungeon the
    /// filter takes: the game's palace index), his life never going down until the prize is won; leaving the dungeon or
    /// a Game Over starts it over.
    /// </summary>
    private sealed class Spotless
    {
        private readonly Func<int, bool> _which;
        private int _palace = -1;
        private bool _hurt;
        private int _life;

        public Spotless(Func<int, bool> which) => _which = which;

        public bool Check()
        {
            int d = cur_palace_index_x2 == 0xff ? -1 : cur_palace_index_x2 >> 1;
            bool inside = player_is_indoors != 0 && d >= 0 && _which(d) && main_module_index is 0x07 or 0x0e or 0x13 or 0x16;
            if (!inside || main_module_index == 0x12)
            {
                _palace = -1;
                return false;
            }
            if (d != _palace)
            {
                _palace = d;   // just walked in
                _hurt = Won(d);   // its prize already won: nothing to prove
                _life = link_health_current;
                return false;
            }
            if (link_health_current < _life)
                _hurt = true;
            _life = link_health_current;
            return !_hurt && Won(d);
        }

        private static bool Won(int palace)
        {
            int i = Array.FindIndex(kDungeons, x => x.Palace == palace);
            return i >= 0 && HasPrize(kDungeons[i]);
        }
    }

    /// <summary>
    /// A boss beaten without being hurt: Link seen walking into its room with its prize not won, his life never going
    /// down there, then the prize won (in the room or in the scene that follows). Leaving the room before starts it over.
    /// </summary>
    private sealed class Flawless
    {
        private readonly int _room;
        private readonly Func<bool> _won;
        private bool _inside, _hurt;
        private int _life;

        public Flawless(int room, Func<bool> won)
        {
            _room = room;
            _won = won;
        }

        public bool Check()
        {
            // in the room (a text box, the game's menu too), or what follows the boss there: the pendant's or the
            // crystal's scene, the Triforce's room after Ganon
            bool here = player_is_indoors != 0 && dungeon_room_index == _room && main_module_index is 0x07 or 0x0e
                     || _inside && main_module_index is 0x13 or 0x16 or 0x19;
            if (!here)
            {
                _inside = false;
                return false;
            }
            if (!_inside)
            {
                _inside = true;
                _hurt = _won();   // its prize already won: nothing to prove here
                _life = link_health_current;
                return false;
            }
            if (link_health_current < _life)
                _hurt = true;
            _life = link_health_current;
            return !_hurt && _won();
        }
    }
}
