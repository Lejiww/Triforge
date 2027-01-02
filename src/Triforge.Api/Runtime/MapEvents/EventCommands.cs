using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// What a command's number is: how the editor offers it, how a line shows it. Most name a thing of the game by its
/// number (Item, Sprite, Sound, Area, Room, Message...). The others: Number, a plain number; SwitchValue, off, on or
/// the other way (0-2); SelfSwitch, A to D (0-3); Receipt, an item as Link receives it; Common, a common event's id;
/// Frames, a time in frames (60 a second); Target, whom it is about (below 0 this event, 0 Link, else an event's id);
/// YesNo, 0 or 1; Event, an event's id; Field, a map of the game data's own; OwnItem, an item of the project's own.
/// </summary>
public enum ParamKind { Number, Switch, Variable, SwitchValue, SelfSwitch, Receipt, Item, Sprite, Sound, Music, Area, Entrance, Message, Common, Frames, Target, YesNo, Button, Weather, Balloon, Room, Event, Field, Follower, Equipment, OwnItem, EnemyTarget, EnemyType, EnemyTemplate, EnemyBehavior, EnemyShot, EnemyAim, EnemyTrait, TraitChange, EnemyTactic, EnemyAppearance, PaletteChange, EnemyPattern, CueTarget }

/// <summary>A command's number: its name, its kind, its range (numbers).</summary>
public sealed record CommandParam(string Label, ParamKind Kind, int Min = 0, int Max = 9999, int Default = 0);

/// <summary>A kind of command: its name, the group it is shown in, its numbers, its text (a label for it, or none).</summary>
public sealed record CommandKind(string Op, string Name, string Group, string Help, CommandParam[] Params, string TextLabel = null, int TextLines = 1)
{
    /// <summary>A block: its commands go until its "end" (an if, the answers, a loop).</summary>
    public bool OpensBlock => Op is "if" or "choices" or "loop";
    /// <summary>A line only the game's scenes have (the conversion's, Back to the game's): not offered by Insert.</summary>
    public bool SceneOnly => Op is "gamewords" or "gamegift";
}

/// <summary>
/// Every command an event can run (RPG Maker's event commands, in the game's terms), and how each reads its numbers
/// (N) and text (T). Blocks: "if" (then "else") ... "end"; "choices" then "when" n ... "end"; "loop" ... "end".
/// </summary>
public static class EventCommands
{
    /// <summary>The project's own items' names by number (the editor's database fills them).</summary>
    internal static Dictionary<int, string> OwnItemNames { get; } = new();

    /// <summary>The groups the commands are shown in, in the editor's order (each <see cref="CommandKind"/>'s Group is one of them).</summary>
    public static readonly string[] Groups = { "Messages", "Flow", "Game progress", "Link", "The world", "Places & sprites", "Movement", "Enemy actions", EventCues.Group, "Sound & screen" };

    /// <summary>Every kind of command: its op, its name and help in words, its group, what each of its numbers is, and its text's label when it has one.</summary>
    public static readonly CommandKind[] All = new CommandKind[]
    {
        new("text", "Show text", "Messages", "The text box with a text (the game's notation: [Name], [2], [3], [Scroll], [Waitkey]...)", Array.Empty<CommandParam>(), "Text", 6),
        new("message", "Show a game message", "Messages", "One of the game's own messages", new[] { new CommandParam("Message", ParamKind.Message) }),
        new("gamewords", "The game's words", "Messages", "A person of this scene says one of the game's own messages, as the game shows it (its text: Database › Texts); the line taken away, the person no longer says it", new[] { new CommandParam("Message", ParamKind.Message) }),
        new("gamegift", "The game's gift", "Link", "What a person of this scene gives, as the game gives it (changed in Database › People, the person's gifts)", new[] { new CommandParam("Person", ParamKind.Sprite), new CommandParam("The game's item", ParamKind.Receipt, 0, 0x4b) }),
        new("shop", "Shop", "Messages", "A shop: the question, then one or two wares and their prices; Link pays and holds up what he buys (not enough rupees: the shopkeeper says so)", new[]
            { new CommandParam("Ware", ParamKind.Receipt, 0, 0x4b, 0x31), new CommandParam("Price", ParamKind.Number, 0, 9999, 50), new CommandParam("Second ware", ParamKind.Receipt, 0, 0x4b, 0x16), new CommandParam("Its price (-1: no second ware)", ParamKind.Number, -1, 9999, -1) },
            "What the shopkeeper asks (empty: \"What will you buy?\")"),
        new("inn", "Inn", "Messages", "A rest for rupees: asked, then the screen goes dark, Link's hearts and magic come back, the screen comes back", new[] { new CommandParam("Price", ParamKind.Number, 0, 9999, 20) },
            "What is asked (empty: \"Rest here for ... rupees?\")"),
        new("choices", "Show choices", "Messages", "A question with two or three answers; each answer's commands follow (When...)", Array.Empty<CommandParam>(), "Question, then one answer a line (2 or 3)", 4),
        new("if", "Conditional branch", "Flow", "Commands done only when a condition holds (Else: when it does not)", new[] { new CommandParam("Kind", ParamKind.Number), new CommandParam("A", ParamKind.Number), new CommandParam("B", ParamKind.Number), new CommandParam("C", ParamKind.Number) }),
        new("loop", "Loop", "Flow", "Its commands over and over, until Break loop", Array.Empty<CommandParam>()),
        new("break", "Break loop", "Flow", "Out of the loop it is in", Array.Empty<CommandParam>()),
        new("label", "Label", "Flow", "A place Jump to label goes to", Array.Empty<CommandParam>(), "Label"),
        new("jump", "Jump to label", "Flow", "Goes on from a label of the same commands", Array.Empty<CommandParam>(), "Label"),
        new("wait", "Wait", "Flow", "Waits a while (60 frames: a second)", new[] { new CommandParam("Frames", ParamKind.Frames, 1, 6000, 60) }),
        new("callevent", "Call event", "Flow", "Runs the commands of a page of another event (or this one), then goes on", new[] { new CommandParam("Event", ParamKind.Event, 0, 99999, 0), new CommandParam("Page (0: the one at work)", ParamKind.Number, 0, 99, 0) }),
        new("common", "Call common event", "Flow", "Runs a common event's commands, then goes on", new[] { new CommandParam("Common event", ParamKind.Common, 1) }),
        new("exit", "Exit event", "Flow", "Stops the event's commands here", Array.Empty<CommandParam>()),
        new("gameover", "Game over", "Flow", "Link falls as when his last heart is lost: the game's game over (continue, save and quit)", Array.Empty<CommandParam>()),
        new("endgame", "End the game", "Flow", "The game's ending: the Triforce room and the credits (the database's), then the title", Array.Empty<CommandParam>()),
        new("savemenu", "Open the save menu", "Flow", "The game's own menu: Continue, or Save and quit", Array.Empty<CommandParam>()),
        new("title", "Save and go back to the title", "Flow", "The game file saved, then the title screen, as the game's Save and quit", Array.Empty<CommandParam>()),
        new("comment", "Comment", "Flow", "A note for the maker (does nothing)", Array.Empty<CommandParam>(), "Comment", 3),
        new("switch", "Control switches", "Game progress", "Switches on, off or the other way (saved with the game file)", new[]
            { new CommandParam("First switch", ParamKind.Switch, 1, 9999, 1), new CommandParam("Last switch", ParamKind.Switch, 1, 9999, 1), new CommandParam("Set", ParamKind.SwitchValue, 0, 2, 1) }),
        new("variable", "Control variables", "Game progress", "Sets, adds, takes away... a number to variables (saved with the game file)", new[]
            { new CommandParam("First variable", ParamKind.Variable, 1, 9999, 1), new CommandParam("Last variable", ParamKind.Variable, 1, 9999, 1), new CommandParam("Operation", ParamKind.Number, 0, 5),
              new CommandParam("Operand", ParamKind.Number, 0, 8), new CommandParam("Value", ParamKind.Number, -99999, 99999), new CommandParam("Up to", ParamKind.Number, -99999, 99999) }),
        new("selfswitch", "Control self switch", "Game progress", "The event's own switch A, B, C or D (saved with the game file)", new[] { new CommandParam("Self switch", ParamKind.SelfSwitch, 0, 3), new CommandParam("Set", ParamKind.SwitchValue, 0, 2, 1) }),
        new("item", "Give an item", "Link", "Link receives an item, holding it up as the game does", new[] { new CommandParam("Item", ParamKind.Receipt, 0, 0x4b, 0x35) }),
        new("itemlevel", "Change an item's level", "Link", "Sets one of Link's items at once, without holding it up: its level (0: taken away; sword 1-4, shield 1-3, armor 0-2, gloves 1-2, bow 1-4, boomerang 1-2...)", new[]
            { new CommandParam("Item", ParamKind.Item, 0, 999, 0), new CommandParam("Level (0: taken away)", ParamKind.Number, 0, 99, 1) }),
        new("equip", "Change equipment", "Link", "Link's sword (1-4), shield (1-3), armor (0-2: green, blue, red), gloves (1-2), boots, flippers or Moon Pearl (1: has it), at once (0: taken away; armor 0: the green mail)", new[]
            { new CommandParam("Equipment", ParamKind.Equipment, 0, 6, 0), new CommandParam("Level", ParamKind.Number, 0, 4, 1) }),
        new("ownitem", "Give an own item", "Link", "Gives Link (or takes away) one of the project's own items (the database's Items page): it shows on the item menu's pages after the game's, used on Y", new[]
            { new CommandParam("Item", ParamKind.OwnItem, 1, 999, 1), new CommandParam("Give (No: take away)", ParamKind.YesNo, 0, 1, 1) }),
        new("follower", "Change the follower", "Link", "Who follows Link (Zelda, the old man, the frog, the purple chest...; nobody); kept with the game file, it comes as the next place loads", new[] { new CommandParam("Follower", ParamKind.Follower, 0, 13, 0) }),
        new("rupees", "Change rupees", "Link", "Adds (or takes away, below 0) rupees", new[] { new CommandParam("Rupees", ParamKind.Number, -999, 999, 10) }),
        new("hearts", "Change health", "Link", "Heals (or hurts, below 0) Link, in eighths of a heart (8: a heart)", new[] { new CommandParam("Eighths of a heart", ParamKind.Number, -160, 160, 8) }),
        new("fullheal", "Recover all", "Link", "Link's hearts and magic full", Array.Empty<CommandParam>()),
        new("maxhearts", "Change heart containers", "Link", "Adds (or takes away) heart containers", new[] { new CommandParam("Hearts", ParamKind.Number, -19, 19, 1) }),
        new("magic", "Change magic", "Link", "Adds (or takes away) magic (128: full)", new[] { new CommandParam("Magic", ParamKind.Number, -128, 128, 32) }),
        new("bombs", "Change bombs", "Link", "Adds (or takes away) bombs", new[] { new CommandParam("Bombs", ParamKind.Number, -99, 99, 5) }),
        new("arrows", "Change arrows", "Link", "Adds (or takes away) arrows", new[] { new CommandParam("Arrows", ParamKind.Number, -99, 99, 5) }),
        new("keys", "Change keys", "Link", "Adds (or takes away) the dungeon's small keys (in a dungeon)", new[] { new CommandParam("Keys", ParamKind.Number, -9, 9, 1) }),
        new("doors", "Open or close the doors", "The world", "The room's shutter doors open (or close) as when its enemies are beaten: their animation, their sound", new[] { new CommandParam("Doors", ParamKind.Number, 0, 1) }),
        new("tile", "Change a tile", "The world", "A tile of this map made like another one of it (its look and what Link meets there), now and each time Link comes in again", new[]
            { new CommandParam("X", ParamKind.Number, 0, 255), new CommandParam("Y", ParamKind.Number, 0, 255), new CommandParam("Like the tile at x", ParamKind.Number, 0, 255), new CommandParam("Like the tile at y", ParamKind.Number, 0, 255) }),
        new("stamp", "Change map area with object", "The world", "Puts tiles you kept under a name in the place of the ground out here, for good: it stays so in the player's save. Empty tiles change nothing.", new[]
            { new CommandParam("Left X", ParamKind.Number, 0, 63), new CommandParam("Top Y", ParamKind.Number, 0, 63) }),
        new("chest", "Chest opened or closed", "The world", "A room's chest marked opened (empty) or closed (full again) in the game file", new[] { new CommandParam("Chest", ParamKind.Number, 0, 5), new CommandParam("Opened", ParamKind.Number, 0, 1, 1) }),
        new("boss", "Boss beaten or not", "The world", "A room's boss marked beaten (it does not come back) or not, in the game file", new[] { new CommandParam("Beaten", ParamKind.Number, 0, 1, 1) }),
        new("story", "Change the story's step", "The world", "The story's step in the game file: the start, the uncle's sword, Zelda rescued, Agahnim beaten", new[] { new CommandParam("Step", ParamKind.Number, 0, 3, 1) }),
        new("dungeonitem", "Give a dungeon's map, compass or big key", "The world", "A dungeon's map, compass or big key given (or taken)", new[] { new CommandParam("Dungeon", ParamKind.Number, -1, 13, -1), new CommandParam("What", ParamKind.Number, 0, 2), new CommandParam("Give", ParamKind.Number, 0, 1, 1) }),
        new("prize", "Give a pendant or a crystal", "The world", "A pendant or a crystal given (or taken), as when a dungeon's boss is beaten", new[] { new CommandParam("Kind", ParamKind.Number, 0, 1), new CommandParam("Number (0: the dungeon's own)", ParamKind.Number, 0, 7, 1), new CommandParam("Give", ParamKind.Number, 0, 1, 1) }),
        new("transfer", "Transfer Link", "Places & sprites", "Choose where Link arrives on another map or through a game entrance", new[]
            { new CommandParam("Kind", ParamKind.Number, 0, 3), new CommandParam("Area, entrance, room or map", ParamKind.Number, 0, 0xffff), new CommandParam("X", ParamKind.Number, 0, 255, 16), new CommandParam("Y", ParamKind.Number, 0, 255, 16),
              new CommandParam("Facing", ParamKind.Number, 0, 4), new CommandParam("Fade", ParamKind.Number, 0, 1) }),
        new("memorize", "Memorize a place", "Places & sprites", "Link's map and tile kept in three variables (the map as a number: an area, 2000 + a room, 3000 + a map of the game data's own), to go back there later", new[]
            { new CommandParam("Variable: the map", ParamKind.Variable, 1, 9999, 1), new CommandParam("Variable: X", ParamKind.Variable, 1, 9999, 2), new CommandParam("Variable: Y", ParamKind.Variable, 1, 9999, 3) }),
        new("recall", "Go to a memorized place", "Places & sprites", "Link taken to the place three variables hold (Memorize a place), the screen faded", new[]
            { new CommandParam("Variable: the map", ParamKind.Variable, 1, 9999, 1), new CommandParam("Variable: X", ParamKind.Variable, 1, 9999, 2), new CommandParam("Variable: Y", ParamKind.Variable, 1, 9999, 3) }),
        new("sprite", "Show a sprite", "Places & sprites", "A game sprite appears (at the event's place, or a tile of the map)", new[]
            { new CommandParam("Sprite", ParamKind.Sprite), new CommandParam("X (-1: the event's)", ParamKind.Number, -1, 255, -1), new CommandParam("Y (-1: the event's)", ParamKind.Number, -1, 255, -1), new CommandParam("Wait until it is beaten", ParamKind.YesNo) }),
        new("timer", "Timer", "Flow", "Starts the timer (counted down while Link plays, shown at the top of the screen) or stops it", new[] { new CommandParam("Timer", ParamKind.Number, 0, 1), new CommandParam("Seconds", ParamKind.Number, 0, 5999, 60) }),
        new("waitkey", "Wait for a button", "Flow", "Waits until the player presses a button (any, or one), its number kept in a variable", new[] { new CommandParam("Into the variable", ParamKind.Variable), new CommandParam("The button", ParamKind.Button) }),
        new("inputnumber", "Input a number", "Flow", "The player chooses a number digit by digit (up / down, left / right, A), kept in a variable", new[] { new CommandParam("Into the variable", ParamKind.Variable), new CommandParam("Digits", ParamKind.Number, 1, 8, 1) }),
        new("waitenemies", "Wait until the enemies are beaten", "Places & sprites", "Waits until no enemy is left in the map (the game's own and those shown)", Array.Empty<CommandParam>()),
        new("erase", "Erase event", "Places & sprites", "The event stops (and its sprite goes) until Link comes into the map again", Array.Empty<CommandParam>()),
        new("route", "Set a move route", "Movement", "Moves Link or an event step by step: tiles walked, turns, jumps, waits, speed, through walls...", new[]
            { new CommandParam("Who", ParamKind.Target, -1, 99999, -1), new CommandParam("Over and over", ParamKind.Number, 0, 1, 0), new CommandParam("Skip a blocked step", ParamKind.Number, 0, 1, 1), new CommandParam("Wait until done", ParamKind.Number, 0, 1, 1) }, "Steps", 6),
        new("waitroutes", "Wait for all movement", "Movement", "Waits until every move route given (Link's, the events') is done", Array.Empty<CommandParam>()),
        new("sound", "Play a sound", "Sound & screen", "One of the game's sound effects", new[] { new CommandParam("Sound", ParamKind.Sound, 0, 255, 0x0b) }),
        new("music", "Change music", "Sound & screen", "Play music by name. Choose a game track, project file, or playback action for the background music (BGM).", new[] { new CommandParam("Music", ParamKind.Music, -1, 255, 2) }),
        new("flash", "Flash the screen", "Sound & screen", "A flash of light", Array.Empty<CommandParam>()),
        new("musicvolume", "Music volume", "Sound & screen", "The music at full volume, or at half as in the game's houses", new[] { new CommandParam("Volume", ParamKind.Number, 0, 1) }),
        new("memorizemusic", "Memorize the music", "Sound & screen", "The music playing now kept (in the game file), to play again with Resume the music", Array.Empty<CommandParam>()),
        new("resumemusic", "Resume the music", "Sound & screen", "The music kept by Memorize the music plays again", Array.Empty<CommandParam>()),
        new("musicfile", "Play a music file", "Sound & screen", "A music of the game data (.ogg, .mp3, .wav) instead of the game's, looping; or the game's music back", new[] { new CommandParam("Music", ParamKind.Number, 0, 1) }),
        new("soundfile", "Play a sound file", "Sound & screen", "A sound of the game data (.ogg, .mp3, .wav) played once, its volume and side", new[] { new CommandParam("Volume %", ParamKind.Number, 0, 100, 100), new CommandParam("Side (-100 left, 100 right)", ParamKind.Number, -100, 100, 0) }),
        new("tint", "Tint the screen", "Sound & screen", "The picture's colors changed little by little (100: as it is): a dusk, a dream, a red alarm", new[] {
            new CommandParam("Red %", ParamKind.Number, 0, 200, 100), new CommandParam("Green %", ParamKind.Number, 0, 200, 100), new CommandParam("Blue %", ParamKind.Number, 0, 200, 100),
            new CommandParam("Saturation % (0: grey)", ParamKind.Number, 0, 200, 100), new CommandParam("Frames", ParamKind.Frames, 1, 600, 30), new CommandParam("Wait until done", ParamKind.YesNo, 0, 1, 1) }),
        new("shake", "Shake the screen", "Sound & screen", "The screen shakes as the game shakes it (the boots' dash into a wall)", new[] { new CommandParam("Frames", ParamKind.Frames, 1, 600, 30), new CommandParam("Wait until done", ParamKind.YesNo, 0, 1, 1) }),
        new("weather", "Set the weather", "Sound & screen", "Rain or snow falling over the picture (until changed, or the game file left)", new[] { new CommandParam("Weather", ParamKind.Weather), new CommandParam("Strength (1-10)", ParamKind.Number, 1, 10, 5) }),
        new("picture", "Show a picture", "Sound & screen", "A picture of the game data (PNG) over the game, by number (a higher number over a lower), until erased", new[] {
            new CommandParam("Number", ParamKind.Number, 1, 50, 1), new CommandParam("X", ParamKind.Number, -512, 768, 128), new CommandParam("Y", ParamKind.Number, -512, 768, 112),
            new CommandParam("Its place is", ParamKind.Number, 0, 1, 1), new CommandParam("Opacity %", ParamKind.Number, 0, 100, 100), new CommandParam("Zoom %", ParamKind.Number, 10, 400, 100) }),
        new("movepicture", "Move a picture", "Sound & screen", "A picture shown moved, faded or zoomed little by little", new[] {
            new CommandParam("Number", ParamKind.Number, 1, 50, 1), new CommandParam("X", ParamKind.Number, -512, 768, 128), new CommandParam("Y", ParamKind.Number, -512, 768, 112),
            new CommandParam("Opacity %", ParamKind.Number, 0, 100, 100), new CommandParam("Zoom %", ParamKind.Number, 10, 400, 100), new CommandParam("Frames", ParamKind.Frames, 1, 600, 30), new CommandParam("Wait until done", ParamKind.YesNo, 0, 1, 1) }),
        new("erasepicture", "Erase a picture", "Sound & screen", "A picture shown taken away", new[] { new CommandParam("Number", ParamKind.Number, 1, 50, 1) }),
        new("balloon", "Show a balloon icon", "Places & sprites", "A small bubble over Link or an event: !, ?, a note, a heart, anger, sweat, ..., Zz", new[] {
            new CommandParam("Over", ParamKind.Target, -1, 9999, -1), new CommandParam("Icon", ParamKind.Balloon), new CommandParam("Wait until done", ParamKind.YesNo, 0, 1, 1) }),
        new("look", "Change a look", "Places & sprites", "An event drawn as another sprite of the game (until its page changes or Link comes back), or Link's look (a .zspr of the game data, kept in the game file)", new[] {
            new CommandParam("Whose", ParamKind.Target, -1, 9999, -1), new CommandParam("Sprite", ParamKind.Sprite) }),
        new("camera", "Scroll the camera", "Sound & screen", "The camera goes to a tile of this map (or back to Link), and the commands wait until it is there", new[]
            { new CommandParam("To (0: a tile, 1: back to Link)", ParamKind.Number, 0, 1), new CommandParam("X", ParamKind.Number, 0, 255, 8), new CommandParam("Y", ParamKind.Number, 0, 255, 7), new CommandParam("Speed (pixels a frame)", ParamKind.Number, 1, 8, 2) }),
        new("fade", "Fade the screen", "Sound & screen", "The screen goes dark, or comes back (the engine's grading)", new[] { new CommandParam("To", ParamKind.Number, 0, 1), new CommandParam("Frames", ParamKind.Frames, 1, 600, 30) }),
    }.Concat(EventCombat.Commands).Concat(EventCues.Commands).ToArray();

    // the parts of blocks: shown in the list, made with their block
    /// <summary>The ops that are parts of a block and not kinds of their own (not in <see cref="All"/>): "else" of an "if", "when" of "choices", and the "end" closing any block.</summary>
    public static readonly string[] BlockParts = { "else", "when", "end" };

    /// <summary>The kind of command with that op, or null (an unknown op, or a block's part: "else", "when", "end").</summary>
    public static CommandKind Kind(string op) => All.FirstOrDefault(k => k.Op == op);

    /// <summary>The comparisons of an "if" on a variable, by their number in the command (0 "=" ... 5 "!=").</summary>
    public static readonly string[] Compare = { "=", ">=", "<=", ">", "<", "!=" };
    /// <summary>What the "variable" command does to a variable, by its number in the command (0 Set ... 5 Remainder).</summary>
    public static readonly string[] VarOps = { "Set", "Add", "Subtract", "Multiply", "Divide", "Remainder" };
    /// <summary>Where the "variable" command takes its value from, in words, by its number in the command.</summary>
    public static readonly string[] Operands = { "A number", "A variable", "A random number", "Rupees", "Health (eighths)", "Link's tile x", "Link's tile y", "The last answer chosen", "Magic" };
    /// <summary>What an "if" command can test, in words, by its first number (N[0]).</summary>
    public static readonly string[] IfKinds = { "Switch", "Variable", "Self switch", "Link has an item", "Rupees at least", "Health at least (eighths)", "The answer chosen", "Link faces", "Link is in the map",
        "A chest is opened", "A room's boss is beaten", "The story's step is at least", "Link has a dungeon's map, compass or big key", "Link has a pendant or a crystal", "Pendants or crystals counted, at least", "Enemies left in the map, at least",
        "A button is held", "The timer", "Link's equipment at least", "Link has at least", "An event faces", "An enemy's health at most (%)" };
    /// <summary>The buttons a command can name, by their number in the command (0: any button).</summary>
    public static readonly string[] ButtonNames = { "Any", "Down", "Left", "Right", "Up", "A", "B", "X", "Y", "L", "R", "Start", "Select" };
    /// <summary>The equipment the "Link's equipment at least" test of an "if" names, by its number (0 sword, 1 shield, 2 mail).</summary>
    public static readonly string[] Equipment = { "Sword", "Shield", "Mail" };
    /// <summary>What the "Link has at least" test of an "if" counts, by its number.</summary>
    public static readonly string[] Counts = { "Bombs", "Arrows", "Keys (this dungeon)", "Magic", "Hearts", "Heart containers" };
    /// <summary>The four ways a command's number can name, in <see cref="Facing"/>'s order (0 up, 1 down, 2 left, 3 right).</summary>
    public static readonly string[] Ways = { "Up", "Down", "Left", "Right" };
    /// <summary>The story's steps a command can name, by number: 0 the start, 1 the uncle's sword, 2 Zelda rescued, 3 Agahnim beaten.</summary>
    public static readonly string[] StorySteps = { "The start", "The uncle's sword", "Zelda rescued", "Agahnim beaten" };
    /// <summary>A dungeon's own items, by their number in a command (0 map, 1 compass, 2 big key).</summary>
    public static readonly string[] DungeonItems = { "Map", "Compass", "Big key" };
    /// <summary>The three pendants' names by number (1 to 3; 0 is empty).</summary>
    public static readonly string[] Pendants = { "", "Pendant of Courage", "Pendant of Power", "Pendant of Wisdom" };
    /// <summary>A pendant's or a crystal's name in words, as a command's line shows it.</summary>
    /// <param name="kind">0: a pendant; anything else: a crystal.</param>
    /// <param name="n">Its number (pendants 1-3, crystals from 1); 0: the prize of the dungeon in question.</param>
    public static string Prize(int kind, int n) => n == 0 ? (kind == 0 ? "the dungeon's pendant" : "the dungeon's crystal") : kind == 0 ? (n >= 1 && n <= 3 ? Pendants[n] : $"pendant {n}") : $"Crystal {n}";
    /// <summary>A dungeon's name by its number, as a command's line shows it. Below 0: "the dungeon Link is in"; a number the game has no dungeon for: "dungeon" and the number.</summary>
    public static string DungeonName(int d) => d < 0 ? "the dungeon Link is in" : Triforge.Api.DungeonRegistry.Instance.Count > d ? Triforge.Api.DungeonRegistry.Instance[(Triforge.Api.DungeonId)d].Name : $"dungeon {d}";
    /// <summary>The four ways Link or an event can face, in <see cref="Facing"/>'s order (0 up, 1 down, 2 left, 3 right).</summary>
    public static readonly string[] Facings = { "Up", "Down", "Left", "Right" };
    /// <summary>What the "switch" command sets, by its number in the command: 0 off, 1 on, 2 the other way.</summary>
    public static readonly string[] SwitchValues = { "Off", "On", "The other way" };

    /// <summary>How deep in blocks the command at <paramref name="upTo"/> is: 0 outside any block, one more inside each "if", "choices" or "loop". An "else", "when" or "end" stands at its block's own depth.</summary>
    /// <param name="list">An event page's or a common event's commands.</param>
    /// <param name="upTo">The command's place in the list (0 the first).</param>
    public static int Indent(IReadOnlyList<EventCommand> list, int upTo)
    {
        int d = 0;
        for (int i = 0; i < upTo && i < list.Count; i++)
        {
            if (Kind(list[i].Op)?.OpensBlock == true) d++;
            if (list[i].Op == "end") d--;
        }
        if (upTo < list.Count && list[upTo].Op is "else" or "when" or "end") d--;
        return Math.Max(0, d);
    }

    /// <summary>A name in words ("OldMan": "Old Man").</summary>
    public static string Spaced(string s) => System.Text.RegularExpressions.Regex.Replace(s, "(?<=[a-z])(?=[A-Z0-9])", " ");

    /// <summary>A command in words, one line (the list's).</summary>
    public static string Describe(EventCommand c, EventBook book, Func<int, string> words = null)
    {
        if (EventCombat.Describe(c, book, words) is { } combat) return combat;
        if (EventCues.Describe(c, book) is { } cue) return cue;
        string Sw(int n) => $"[{n:D4}{(book.SwitchName(n) is { Length: > 0 } s ? ": " + s : "")}]";
        string Var(int n) => $"[{n:D4}{(book.VariableName(n) is { Length: > 0 } s ? ": " + s : "")}]";
        string W(ParamKind k, int v) => words?.Invoke(((int)k << 16) | (v & 0xffff)) ?? v.ToString();
        string Who(int w) => w switch { < 0 => "this event", 0 => "Link", var id => book.Events.FirstOrDefault(e => e.Id == id) is { } e ? (string.IsNullOrEmpty(e.Name) ? $"event {id}" : e.Name) : $"event {id} (deleted)" };
        string First(string t) => (t ?? "").Replace("\r", "").Split('\n')[0];
        switch (c.Op)
        {
            case "text": return "Text: " + First(c.T) + ((c.T ?? "").Contains('\n') ? " ..." : "");
            case "message": return $"Game message: {W(ParamKind.Message, c.Arg(0))}";
            case "choices": var lines = (c.T ?? "").Replace("\r", "").Split('\n'); return $"Choices: {lines[0]} [{string.Join(", ", lines.Skip(1))}]";
            case "when": var ans = ""; return $"When answer {c.Arg(0) + 1}{ans}";
            case "if":
                return "If " + c.Arg(0) switch
                {
                    0 => $"switch {Sw(c.Arg(1))} is {(c.Arg(2) != 0 ? "on" : "off")}",
                    1 => $"variable {Var(c.Arg(1))} {Compare[Math.Clamp(c.Arg(2), 0, 5)]} {(c.Arg(4) != 0 ? "variable " + Var(c.Arg(3)) : c.Arg(3).ToString())}",
                    2 => $"self switch {"ABCD"[Math.Clamp(c.Arg(1), 0, 3)]} is {(c.Arg(2) != 0 ? "on" : "off")}",
                    3 => $"Link has {W(ParamKind.Item, c.Arg(1))}",
                    4 => $"rupees >= {c.Arg(1)}",
                    5 => $"health >= {c.Arg(1)}",
                    6 => $"answer {c.Arg(1) + 1} was chosen",
                    7 => $"Link faces {Facings[Math.Clamp(c.Arg(1), 0, 3)].ToLowerInvariant()}",
                    8 => $"Link is in {c.T}",
                    9 => $"chest {c.Arg(1) + 1} of {Where(c)} is opened",
                    10 => $"the boss of {Where(c)} is beaten",
                    11 => $"the story's step is at least \"{StorySteps[Math.Clamp(c.Arg(1), 0, 3)]}\"",
                    12 => $"Link has the {DungeonItems[Math.Clamp(c.Arg(2), 0, 2)].ToLowerInvariant()} of {DungeonName(c.Arg(1))}",
                    13 => $"Link has the {Prize(c.Arg(1), c.Arg(2))}",
                    14 => $"{(c.Arg(1) == 0 ? "pendants" : "crystals")} >= {c.Arg(2)}",
                    15 => c.Arg(1) <= 1 ? "an enemy is left in the map" : $"enemies left in the map >= {c.Arg(1)}",
                    16 => $"the button {ButtonNames[Math.Clamp(c.Arg(1), 0, 12)]} is held",
                    17 => $"the timer {(c.Arg(1) == 0 ? "<=" : ">=")} {c.Arg(2) / 60}:{c.Arg(2) % 60:D2}",
                    18 => $"Link's {Equipment[Math.Clamp(c.Arg(1), 0, 2)].ToLowerInvariant()} >= {c.Arg(2)}",
                    19 => $"{Counts[Math.Clamp(c.Arg(1), 0, 5)].ToLowerInvariant()} >= {c.Arg(2)}",
                    20 => $"{(c.Arg(1) < 0 ? "this event" : (book?.Events.FirstOrDefault(e => e.Id == c.Arg(1))?.Name is { Length: > 0 } nm ? nm : $"event {c.Arg(1)}"))} faces {Ways[Math.Clamp(c.Arg(2), 0, 3)].ToLowerInvariant()}",
                    21 => $"the health of {(c.Arg(1) == EventCombat.Selected ? "the selected enemy" : c.Arg(1) < 0 ? "this event's enemy" : book?.Events.FirstOrDefault(e => e.Id == c.Arg(1))?.Name is { Length: > 0 } en ? en : $"event {c.Arg(1)}")} <= {c.Arg(2)} %",
                    _ => "?",
                };
            case "else": return "Else";
            case "end": return "End";
            case "loop": return "Loop";
            case "break": return "Break loop";
            case "label": return "Label: " + c.T;
            case "jump": return "Jump to label: " + c.T;
            case "wait": return $"Wait {c.Arg(0)} frames";
            case "callevent": return $"Call event {(c.Arg(0) == 0 ? "(this event)" : W(ParamKind.Event, c.Arg(0)))}, " + (c.Arg(1) == 0 ? "the page at work" : $"page {c.Arg(1)}");
            case "common": return $"Call common event {W(ParamKind.Common, c.Arg(0))}";
            case "exit": return "Exit event";
            case "comment": return "Comment: " + First(c.T);
            case "shop": return $"Shop: {W(ParamKind.Receipt, c.Arg(0))} for {c.Arg(1)}" + (c.Arg(3) >= 0 ? $", {W(ParamKind.Receipt, c.Arg(2))} for {c.Arg(3)}" : "");
            case "inn": return $"Inn: {c.Arg(0)} rupees";
            case "gameover": return "Game over";
            case "endgame": return "End the game";
            case "savemenu": return "Open the save menu";
            case "title": return "Save and go back to the title";
            case "itemlevel": return c.Arg(1) == 0 ? $"Item: {W(ParamKind.Item, c.Arg(0))} taken away" : $"Item: {W(ParamKind.Item, c.Arg(0))} at level {c.Arg(1)}";
            case "equip": return $"Equipment: {Spaced(((Equipment)c.Arg(0)).ToString())} at level {c.Arg(1)}";
            case "follower": return $"Follower: {Spaced(((Follower)c.Arg(0)).ToString())}";
            case "ownitem": return $"Own item: {(OwnItemNames.TryGetValue(c.Arg(0), out var oi) ? oi : "item " + c.Arg(0))} {(c.Arg(1) != 0 ? "given" : "taken away")}";
            case "memorize": return $"Memorize the place: {Var(c.Arg(0))}, {Var(c.Arg(1))}, {Var(c.Arg(2))}";
            case "recall": return $"Go to the place in {Var(c.Arg(0))}, {Var(c.Arg(1))}, {Var(c.Arg(2))}";
            case "camera": return c.Arg(0) == 1 ? "Camera: back to Link" : $"Camera: to ({c.Arg(1)}, {c.Arg(2)})";
            case "gamewords": return $"The game's words: {W(ParamKind.Message, c.Arg(0))}";
            case "gamegift": return $"The game's gift: {W(ParamKind.Sprite, c.Arg(0))} gives {W(ParamKind.Receipt, c.Arg(1))}";
            case "switch": return $"Switch {Sw(c.Arg(0))}{(c.Arg(1) > c.Arg(0) ? $"..{Sw(c.Arg(1))}" : "")} = {SwitchValues[Math.Clamp(c.Arg(2), 0, 2)]}";
            case "variable":
                string operand = c.Arg(3) switch
                {
                    0 => c.Arg(4).ToString(),
                    1 => "variable " + Var(c.Arg(4)),
                    2 => $"random {c.Arg(4)}..{c.Arg(5)}",
                    var k => Operands[Math.Clamp(k, 0, Operands.Length - 1)].ToLowerInvariant(),
                };
                return $"Variable {Var(c.Arg(0))}{(c.Arg(1) > c.Arg(0) ? $"..{Var(c.Arg(1))}" : "")} {VarOps[Math.Clamp(c.Arg(2), 0, 5)].ToLowerInvariant()} {operand}";
            case "selfswitch": return $"Self switch {"ABCD"[Math.Clamp(c.Arg(0), 0, 3)]} = {SwitchValues[Math.Clamp(c.Arg(1), 0, 2)]}";
            case "item": return $"Give {W(ParamKind.Receipt, c.Arg(0))}";
            case "rupees": return $"Rupees {c.Arg(0):+0;-0}";
            case "hearts": return $"Health {c.Arg(0):+0;-0} eighths";
            case "fullheal": return "Recover all";
            case "maxhearts": return $"Heart containers {c.Arg(0):+0;-0}";
            case "magic": return $"Magic {c.Arg(0):+0;-0}";
            case "bombs": return $"Bombs {c.Arg(0):+0;-0}";
            case "arrows": return $"Arrows {c.Arg(0):+0;-0}";
            case "keys": return $"Small keys {c.Arg(0):+0;-0}";
            case "transfer":
            {
                string to = c.Arg(0) switch
                {
                    0 => $"Transfer to {W(ParamKind.Area, c.Arg(1))} ({c.Arg(2)}, {c.Arg(3)})",
                    1 => $"Transfer through {W(ParamKind.Entrance, c.Arg(1))}",
                    3 => $"Transfer to {W(ParamKind.Field, c.Arg(1))} ({c.Arg(2)}, {c.Arg(3)})",
                    _ => $"Transfer into {W(ParamKind.Room, c.Arg(1))} ({c.Arg(2)}, {c.Arg(3)})",
                };
                return to + (c.Arg(4) is >= 1 and <= 4 ? $", facing {Ways[c.Arg(4) - 1].ToLowerInvariant()}" : "") + (c.Arg(5) == 1 ? ", faded" : "");
            }
            case "sprite": return $"Show {W(ParamKind.Sprite, c.Arg(0))}" + (c.Arg(1) < 0 ? " at the event" : $" at ({c.Arg(1)}, {c.Arg(2)})") + (c.Arg(3) != 0 ? ", wait until it is beaten" : "");
            case "waitenemies": return "Wait until the enemies are beaten";
            case "musicvolume": return c.Arg(0) == 0 ? "Music volume: full" : "Music volume: half";
            case "memorizemusic": return "Memorize the music";
            case "resumemusic": return "Resume the music";
            case "musicfile": return c.Arg(0) == 0 ? $"Play the music {(string.IsNullOrEmpty(c.T) ? "(none)" : c.T)}" : "The game's music back";
            case "soundfile": return $"Play the sound {(string.IsNullOrEmpty(c.T) ? "(none)" : c.T)}" + (c.Arg(0, 100) != 100 ? $", {c.Arg(0, 100)} %" : "") + (c.Arg(1) != 0 ? $", side {c.Arg(1)}" : "");
            case "tint": return $"Tint the screen: red {c.Arg(0, 100)}, green {c.Arg(1, 100)}, blue {c.Arg(2, 100)}, saturation {c.Arg(3, 100)}, {c.Arg(4, 30)} frames" + (c.Arg(5) != 0 ? ", wait" : "");
            case "shake": return $"Shake the screen, {c.Arg(0, 30)} frames" + (c.Arg(1) != 0 ? ", wait" : "");
            case "picture": return $"Picture {c.Arg(0, 1)}: {(string.IsNullOrEmpty(c.T) ? "(none)" : c.T)} at ({c.Arg(1)}, {c.Arg(2)}){(c.Arg(3) == 1 ? " (its middle)" : "")}" + (c.Arg(4, 100) != 100 ? $", {c.Arg(4, 100)} %" : "") + (c.Arg(5, 100) != 100 ? $", zoom {c.Arg(5, 100)} %" : "");
            case "movepicture": return $"Move picture {c.Arg(0, 1)} to ({c.Arg(1)}, {c.Arg(2)}), {c.Arg(3, 100)} %, zoom {c.Arg(4, 100)} %, {c.Arg(5, 30)} frames" + (c.Arg(6) != 0 ? ", wait" : "");
            case "erasepicture": return $"Erase picture {c.Arg(0, 1)}";
            case "balloon": return $"Balloon over {Who(c.Arg(0, -1))}: {EventBalloon.Names[Math.Clamp(c.Arg(1), 0, 7)]}" + (c.Arg(2) != 0 ? ", wait" : "");
            case "look": return c.Arg(0, -1) == 0 ? $"Link's look: {(string.IsNullOrEmpty(c.T) ? "the game's" : c.T)}" : $"Look of {Who(c.Arg(0, -1))}: {W(ParamKind.Sprite, c.Arg(1))}";
            case "weather": return c.Arg(0) == 0 ? "Weather: none" : $"Weather: {(c.Arg(0) == 1 ? "rain" : "snow")}, strength {c.Arg(1, 5)}";
            case "timer": return c.Arg(0) == 0 ? $"Timer: start, {c.Arg(1) / 60}:{c.Arg(1) % 60:D2}" : "Timer: stop";
            case "waitkey": return $"Wait for {(c.Arg(1) == 0 ? "a button" : "the button " + ButtonNames[Math.Clamp(c.Arg(1), 0, 12)])} into {Var(c.Arg(0))}";
            case "inputnumber": return $"Input a number of {c.Arg(1, 1)} digit{(c.Arg(1, 1) > 1 ? "s" : "")} into {Var(c.Arg(0))}";
            case "erase": return "Erase event";
            case "route":
            {
                return $"Move route: {Who(c.Arg(0, -1))}: {EventRoute.Short(EventRoute.Lines(c.T))}{(c.Arg(1) != 0 ? " (over and over)" : c.Arg(3) != 0 ? " (wait)" : "")}";
            }
            case "waitroutes": return "Wait for all movement";
            case "doors": return c.Arg(0) == 0 ? "Open the room's doors" : "Close the room's doors";
            case "stamp": return EventTileStamp.Decode(c.T) is { } stamp ? $"Stamp {stamp.Name} ({stamp.Width} x {stamp.Height}) at ({c.Arg(0)}, {c.Arg(1)})" : "Stamp object (not chosen)";
            case "tile": return $"Tile ({c.Arg(0)}, {c.Arg(1)}) made like ({c.Arg(2)}, {c.Arg(3)})";
            case "chest": return $"Chest {c.Arg(0) + 1} of {Where(c)}: {(c.Arg(1) != 0 ? "opened" : "closed")}";
            case "boss": return $"The boss of {Where(c)}: {(c.Arg(0) != 0 ? "beaten" : "not beaten")}";
            case "story": return $"Story's step: {StorySteps[Math.Clamp(c.Arg(0), 0, 3)]}";
            case "dungeonitem": return $"{(c.Arg(2) != 0 ? "Give" : "Take")} the {DungeonItems[Math.Clamp(c.Arg(1), 0, 2)].ToLowerInvariant()} of {DungeonName(c.Arg(0))}";
            case "prize": return $"{(c.Arg(2) != 0 ? "Give" : "Take")} the {Prize(c.Arg(0), c.Arg(1))}";
            case "sound": return $"Sound: {W(ParamKind.Sound, c.Arg(0))}";
            case "music": return c.Arg(0) < 0 ? "Music: fade out" : $"Music: {W(ParamKind.Music, c.Arg(0))}";
            case "flash": return "Flash the screen";
            case "fade": return $"Fade {(c.Arg(0) == 0 ? "out" : "in")} ({c.Arg(1)} frames)";
        }
        return c.Op;
    }

    // the map a command names (its text), or the one Link is in
    private static string Where(EventCommand c) => string.IsNullOrEmpty(c.T) ? "the room Link is in" : c.T;

    /// <summary>A new command of a kind, with its numbers' defaults; a block with its parts.</summary>
    public static List<EventCommand> Make(string op)
    {
        var k = Kind(op);
        var c = new EventCommand { Op = op, N = k?.Params.Select(p => p.Default).ToArray() ?? Array.Empty<int>() };
        if (op == "if") c.N = new[] { 0, 1, 1, 0 };
        if (op == "choices") c.T = "Will you help me?\nYes\nNo";
        var l = new List<EventCommand> { c };
        if (op == "if") { l.Add(new EventCommand { Op = "else" }); l.Add(new EventCommand { Op = "end" }); }
        if (op == "choices") { l.Add(new EventCommand { Op = "when", N = new[] { 0 } }); l.Add(new EventCommand { Op = "when", N = new[] { 1 } }); l.Add(new EventCommand { Op = "end" }); }
        if (op == "loop") l.Add(new EventCommand { Op = "end" });
        return l;
    }

    /// <summary>The commands of a block starting at <paramref name="i"/> (its end included): how many.</summary>
    public static int BlockLength(IReadOnlyList<EventCommand> list, int i)
    {
        if (Kind(list[i].Op)?.OpensBlock != true) return 1;
        int depth = 0;
        for (int j = i; j < list.Count; j++)
        {
            if (Kind(list[j].Op)?.OpensBlock == true) depth++;
            if (list[j].Op == "end" && --depth == 0) return j - i + 1;
        }
        return list.Count - i;
    }
}
