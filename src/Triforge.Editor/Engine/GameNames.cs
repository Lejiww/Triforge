namespace Triforge.Editor.Engine;

/// <summary>
/// The names of the game's overworld areas (0x00-0x7F) and entrances (0x00-0x84), from zelda3's assets/tables.py
/// (the same words as the in-game map editor's).
/// </summary>
internal static class GameNames
{
    public static readonly string[] Areas =
    {
        "Lost Woods NW", "Lost Woods NE", "Lumberjacks' House", "Tower of Hera NW", "Tower of Hera NE", "Death Mountain Bridge NW",
        "Death Mountain Bridge NE", "Turtle Rock", "Lost Woods SW", "Lost Woods SE", "Death Mountain Gateway", "Tower of Hera SW",
        "Tower of Hera SE", "Mountain Bridge NW", "Mountain Bridge NE", "Zora Falls Outskirts", "Lost Woods Outskirts",
        "Fortune Teller's", "Northern Pond", "Sanctuary Grounds", "Graveyard", "South Bend", "Witch's Hut", "Zora Ridge",
        "Kakariko NW", "Kakariko NE", "West Woods", "Hyrule Castle NW", "Hyrule Castle NE", "Castle East Bridge",
        "Eastern Ruins NW", "Eastern Ruins NE", "Kakariko SW", "Kakariko SE", "Smithy Estate", "Hyrule Castle SW",
        "Hyrule Castle SE", "Moundlands", "Eastern Ruins SW", "Eastern Ruins SE", "Kakariko Maze", "Kakariko South Annex",
        "Haunted Grove", "Uncle's Estate West", "Link's House", "Eastern Ruins Bridge", "Eastern Ruins Ridge",
        "Eastern Cul-de-sac", "Desert of Mystery NW", "Desert of Mystery NE", "Haunted Terrace", "Hyrule Wetlands NW",
        "Hyrule Wetlands NE", "Lake Hylia NW", "Lake Hylia NE", "Frosty Caves", "Desert of Mystery SW", "Desert of Mystery SE",
        "Via of Mystery", "Watergate Grounds", "Hyrule Wetlands Terrace", "Lake Hylia SW", "Lake Hylia SE", "Octorok Nesting Grounds",
        "Skull Woods NW", "Skull Woods NE", "Eastern Skull Clearing", "Ganon's Tower NW", "Ganon's Tower NE",
        "Dark Mountain Bridge NW", "Dark Mountain Bridge NE", "Dark Turtle Rock", "Skull Woods SW", "Skull Woods SE",
        "Dark Mountain Gateway", "Ganon's Tower SW", "Ganon's Tower SE", "Dark Mountain Bridge SW", "Dark Mountain Bridge SE",
        "Falls of Ill Omen", "Skull Woods Outskirts", "Outcasts' Fortune Teller", "Northern Pond (Dark)", "Unctuary Grounds",
        "Garden of Very Bad Things", "South Bend (Dark)", "Riverside Shop", "Ridge of Ill Omen", "Village of Outcasts NW",
        "Village of Outcasts NE", "West Woods (Dark)", "Pyramid of Power NW", "Pyramid of Power NE", "Pyramid East",
        "Maze of Darkness NW", "Maze of Darkness NE", "Village of Outcasts SW", "Village of Outcasts SE", "Gossip Shop",
        "Pyramid of Power SW", "Pyramid of Power SE", "Moundlands (Dark)", "Maze of Darkness SW", "Maze of Darkness SE",
        "Digging Game Field", "Archery Shop Grounds", "Depressing Grove", "Bomb Shop Grounds West", "Bomb Shop Grounds",
        "Hammer Bridge", "Terrace of Darkness", "Cul-de-sac of Darkness", "Swamp of Evil NW", "Swamp of Evil NE",
        "Depressing Terrace", "Wilted Wetlands NW", "Wilted Wetlands NE", "Lake of Ill Omen NW", "Lake of Ill Omen NE",
        "Dark Frosty Caves", "Swamp of Evil SW", "Swamp of Evil SE", "Via to Nowhere", "Swamp Palace Grounds",
        "Wilted Terrace", "Lake of Ill Omen SW", "Lake of Ill Omen SE", "A Terrible Vacation Spot",
    };

    public static readonly string[] Entrances =
    {
        "Link's House (intro)", "Link's House", "Sanctuary", "Hyrule Castle West", "Hyrule Castle Central", "Hyrule Castle East",
        "Death Mountain Express (lower)", "Death Mountain Express (upper)", "Eastern Palace", "Desert Palace Central",
        "Desert Palace East", "Desert Palace West", "Desert Palace Boss Lair", "Kakariko Elder's House West",
        "Kakariko Elder's House East", "Kakariko Angry Bros West", "Kakariko Angry Bros East", "Mad Batter Lair",
        "Under Lumberjacks' Weird Tree", "Death Mountain Maze 1", "Death Mountain Maze 2", "Turtle Rock Mountainface 1",
        "Death Mountain Cape Heart Piece Cave (lower)", "Death Mountain Cape Heart Piece Cave (upper)", "Turtle Rock Mountainface 2",
        "Turtle Rock Mountainface 3", "Death Mountain Maze 3", "Death Mountain Maze 4", "Death Mountain Maze 5",
        "Death Mountain Maze 6", "Death Mountain Maze 7", "Death Mountain Maze 8", "Death Mountain Maze 9",
        "Spectacle Rock Maze 1", "Spectacle Rock Maze 2", "Spectacle Rock Maze 3", "Hyrule Castle Tower", "Swamp Palace",
        "Palace of Darkness", "Misery Mire", "Skull Woods 1", "Skull Woods 2", "Skull Woods Big Chest", "Skull Woods Boss Lair",
        "Lost Woods Thieves' Lair", "Ice Palace", "Death Mountain Escape West", "Death Mountain Escape East",
        "Death Mountain Elder's Cave (lower)", "Death Mountain Elder's Cave (upper)", "Hyrule Castle Secret Cellar", "Tower of Hera",
        "Thieves' Town", "Turtle Rock Main", "Ganon's Pyramid Sanctum (lower)", "Ganon's Tower", "Fairy Cave 1",
        "Kakariko Western Well", "Death Mountain Maze 10", "Death Mountain Maze 11", "Treasure Shell Game 1", "Storyteller Cave 1",
        "Snitch House 1", "Snitch House 2", "Sick Boy's House", "Byrna Gauntlet", "Kakariko Pub South", "Kakariko Pub North",
        "Kakariko Inn", "Sahasrahla's House", "Kakariko Shop", "Village of Outcasts Chest Game", "Village of Outcasts Orphanage",
        "Kakariko Library", "Kakariko Storage Shed", "Kakariko Sweeper Lady's House", "Potion Shop", "Aginah's Desert Cottage",
        "Watergate", "Death Mountain Maze 12", "Fairy Cave 2", "Refill Cave 1", "Refill Cave 2", "The Bomb Shop",
        "Village of Outcasts Retirement Center", "Fairy Cave 3", "Good Bee Cave", "General Store 1", "General Store 2",
        "Archery Game", "Storyteller Cave 2", "Hall of the Invisibility Cape", "Pond of Wishing", "Pond of Happiness",
        "Fairy Cave 4", "Swamp of Evil Heart Piece Hall", "General Store 3", "Blind's Old Hideout", "Storyteller Cave 3",
        "Warped Pond of Wishing", "The Smiths' House", "Fortune Teller 1", "Fortune Teller 2", "Chest Shell Game 2",
        "Storyteller Cave 4", "Storyteller Cave 5", "Storyteller Cave 6", "Village House 1", "Thief Hideout 1", "Thief Hideout 2",
        "Heart Piece Cave 1", "Thief Hideout 3", "Refill Cave 3", "Fairy Cave 5", "Heart Piece Cave 2", "Hyrule Castle Prison",
        "Hyrule Castle Throne Room", "Agahnim's Sanctum", "Skull Woods 3 (hole)", "Skull Woods 4 (hole)", "Skull Woods 5 (hole)",
        "Skull Woods 6 (hole)", "Lost Woods Thieves' Hideout (hole)", "Ganon's Pyramid Sanctum (upper)", "Fairy Cave 6 (hole)",
        "Hyrule Castle Secret Cellar (hole)", "Mad Batter Lair (hole)", "Under Lumberjacks' Weird Tree (hole)",
        "Kakariko Western Well (hole)", "Hyrule Sewers Goodies Room (hole)", "Chris Houlihan Room (hole)", "Heart Piece Cave 3 (hole)",
        "Ice Rod Cave",
    };

}
