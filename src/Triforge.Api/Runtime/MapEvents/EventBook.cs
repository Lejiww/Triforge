using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The game data's events with commands (RPG Maker's events), kept beside its zelda3_assets.dat in
/// <see cref="FileName"/>: each map's events (a place, pages: conditions, a look, what starts it, the commands), the
/// common events (called by a command, or run on their own while a switch is on), the switches' and the variables'
/// names. The GD Editor writes it; the game runs it (<see cref="GameScripts"/>: Game.Scripts.Use). A mod can build one
/// in code (new ScriptEvent, EventPage, EventCommand...) or read one (<see cref="FromJson"/>). A game data without it
/// plays the original game.
/// </summary>
public sealed class EventBook
{
    /// <summary>The file beside the game data.</summary>
    public const string FileName = "zelda3_events.json";

    public int Version { get; set; } = 1;
    /// <summary>The switches' names (switch n is Switches[n - 1]).</summary>
    public List<string> Switches { get; set; } = new();
    /// <summary>The variables' names (variable n is Variables[n - 1]).</summary>
    public List<string> Variables { get; set; } = new();
    /// <summary>The story's gates the project sets (null or none: the game's own); <see cref="GameState.Gates"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<StoryGate> Gates { get; set; }
    public List<ScriptEvent> Events { get; set; } = new();
    public List<CommonEvent> Common { get; set; } = new();
    /// <summary>The next event's id: ids are never given twice (a deleted event's self switches, a call to a deleted common event, stay theirs).</summary>
    public int NextEventId { get; set; }
    public int NextCommonId { get; set; }

    /// <summary>A new event's id, never given before.</summary>
    public int NewEventId()
    {
        int id = Math.Max(NextEventId, System.Linq.Enumerable.Max(System.Linq.Enumerable.DefaultIfEmpty(System.Linq.Enumerable.Select(Events, e => e.Id), 0)) + 1);
        NextEventId = id + 1;
        return id;
    }

    /// <summary>A new common event's id, never given before.</summary>
    public int NewCommonId()
    {
        int id = Math.Max(NextCommonId, System.Linq.Enumerable.Max(System.Linq.Enumerable.DefaultIfEmpty(System.Linq.Enumerable.Select(Common, e => e.Id), 0)) + 1);
        NextCommonId = id + 1;
        return id;
    }

    public bool IsEmpty => Events.Count == 0 && Common.Count == 0 && (Gates == null || Gates.Count == 0) && System.Linq.Enumerable.All(Switches, string.IsNullOrWhiteSpace) && System.Linq.Enumerable.All(Variables, string.IsNullOrWhiteSpace);

    private static readonly JsonSerializerOptions kJson = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
        Converters = { new JsonStringEnumConverter() },
    };

    public string ToJson() => JsonSerializer.Serialize(this, kJson);
    public static EventBook FromJson(string json)
    {
        var b = JsonSerializer.Deserialize<EventBook>(json, kJson) ?? new EventBook();
        // an event always has a page (a file written by hand may have none)
        foreach (var e in b.Events) if (e.Pages == null || e.Pages.Count == 0) e.Pages = new() { new EventPage() };
        foreach (var c in b.Common) c.Commands ??= new();
        return b;
    }

    /// <summary>The book beside a game data (an empty one when it has none).</summary>
    public static EventBook Beside(string assetsFile)
    {
        string path = PathBeside(assetsFile);
        return path != null && File.Exists(path) ? FromJson(File.ReadAllText(path)) : new EventBook();
    }

    public static string PathBeside(string assetsFile) =>
        string.IsNullOrEmpty(assetsFile) ? null : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "", FileName);

    /// <summary>Written beside a game data (an empty book: the file taken away).</summary>
    public void WriteBeside(string assetsFile)
    {
        string path = PathBeside(assetsFile);
        if (IsEmpty) { if (File.Exists(path)) File.Delete(path); return; }
        File.WriteAllText(path + ".new", ToJson());
        File.Move(path + ".new", path, true);
    }

    public EventBook Clone() => FromJson(ToJson());

    public string SwitchName(int n) => GameState.IsGame(n) ? GameState.Switch(n)?.Name ?? "" : n >= 1 && n <= Switches.Count && !string.IsNullOrWhiteSpace(Switches[n - 1]) ? Switches[n - 1] : "";
    public string VariableName(int n) => GameState.IsGame(n) ? GameState.Variable(n)?.Name ?? "" : n >= 1 && n <= Variables.Count && !string.IsNullOrWhiteSpace(Variables[n - 1]) ? Variables[n - 1] : "";

    /// <summary>The key of an overworld area's map (its top left screen), for <see cref="ScriptEvent.Map"/>.</summary>
    public static string MapKey(AreaId area) => MapKey(false, (int)area);

    /// <summary>The key of a room's map, for <see cref="ScriptEvent.Map"/>.</summary>
    public static string MapKey(RoomId room) => MapKey(true, (int)room);

    // "area:2C" or "room:104", as the game data files keep them
    internal static string MapKey(bool room, int id) => room ? $"room:{id:X3}" : $"area:{id:X2}";

    /// <summary>The key of a map of the game data's own (<see cref="WorldBook"/>): "map:1A".</summary>
    public static string FieldKey(int id) => $"map:{id:X}";
}

/// <summary>An event of a map: its place (16-pixel tiles from the map's top left), its pages (the last one whose conditions hold is the one at work).</summary>
public sealed class ScriptEvent
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Map { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public List<EventPage> Pages { get; set; } = new() { new EventPage() };
}

/// <summary>A common event: called by a command, or run on its own (autorun, parallel) while its switch is on.</summary>
public sealed class CommonEvent
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Call: only when a command calls it; Autorun / Parallel: while <see cref="Switch"/> is on.</summary>
    public EventTrigger Trigger { get; set; } = EventTrigger.Call;
    public int Switch { get; set; }
    /// <summary>The game's scene that starts it (<see cref="EventTrigger.Scene"/>: a StoryEvent's name).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Scene { get; set; }
    public List<EventCommand> Commands { get; set; } = new();
}

/// <summary>What starts a page's commands.</summary>
public enum EventTrigger
{
    /// <summary>Link facing it (or on it) presses A.</summary>
    Action,
    /// <summary>Link walks onto it.</summary>
    Touch,
    /// <summary>At once, Link held still, over and over while the page is at work.</summary>
    Autorun,
    /// <summary>Over and over, the game going on meanwhile.</summary>
    Parallel,
    /// <summary>Once each time Link comes into the map.</summary>
    Enter,
    /// <summary>A common event only a command calls.</summary>
    Call,
    /// <summary>One of the game's story scenes happens (<see cref="EventPage.Scene"/>: a StoryEvent's name): the page writes the story instead of the game.</summary>
    Scene,
}

/// <summary>How an event's look moves.</summary>
public enum EventMove
{
    /// <summary>It stays where it was put.</summary>
    Fixed,
    /// <summary>It walks about at random near where it was put.</summary>
    Random,
    /// <summary>It comes toward Link when he is near.</summary>
    TowardLink,
    /// <summary>It follows its page's own route (<see cref="EventPage.Route"/>), over and over.</summary>
    Route,
}

/// <summary>Where an event's look is drawn and met, from Link: under him (a rug: never in his way), like him (in his way), over him (a bird).</summary>
public enum EventPriority { Same, Below, Above }

/// <summary>A page: when it is at work (its conditions), its look, what starts it, its commands.</summary>
public sealed class EventPage
{
    /// <summary>Switch on (0: no condition).</summary>
    public int Switch1 { get; set; }
    public int Switch2 { get; set; }
    /// <summary>Variable at least <see cref="VariableAtLeast"/> (0: no condition).</summary>
    public int Variable { get; set; }
    public int VariableAtLeast { get; set; }
    /// <summary>The event's own switch on: A, B, C or D (empty: no condition).</summary>
    public string SelfSwitch { get; set; } = "";
    /// <summary>Link has this item (an ItemId; -1: no condition).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]   // (its default is not C#'s: always written, or false / 0 would read back as the default)
    public int Item { get; set; } = -1;
    /// <summary>A game sprite shown at the event's place while the page is at work (a SpriteId; -1: nothing shown).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]   // (its default is not C#'s: always written, or false / 0 would read back as the default)
    public int Sprite { get; set; } = -1;
    /// <summary>
    /// Its look plays the game's own behavior (the sprite's AI: it moves, animates, fights as in the game), or is the
    /// event's own figure moved by <see cref="Move"/> (false, the default: a person, as in RPG Maker - a soldier chosen
    /// does not attack). Drawn with its own pictures where it is not loaded.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]   // (always written: files from before, where true was the default, read back as they were)
    public bool GameBehavior { get; set; }
    /// <summary>How its look moves without the game's behavior (RPG Maker's movement type): it stays, walks about at random, or comes toward Link.</summary>
    public EventMove Move { get; set; } = EventMove.Fixed;
    /// <summary>How fast it walks: 1 slow, 2 normal, 3 fast, 4 very fast.</summary>
    public int Speed { get; set; } = 2;
    /// <summary>Its own route's steps (<see cref="EventMove.Route"/>; <see cref="EventRoute"/>'s words), over and over, a blocked step skipped (null: none, not written).</summary>
    public List<string> Route { get; set; }
    /// <summary>It goes through walls and Link (RPG Maker's "Through").</summary>
    public bool Through { get; set; }
    /// <summary>Under Link, like him (in his way: the default), or over him.</summary>
    public EventPriority Priority { get; set; } = EventPriority.Same;
    /// <summary>Its steps shown even while it stands (RPG Maker's stepping animation; true by default).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]   // (its default is not C#'s: always written, or false would read back as the default)
    public bool Stepping { get; set; } = true;
    /// <summary>It keeps facing the same way as it moves (RPG Maker's "Direction fix").</summary>
    public bool FixedFacing { get; set; }
    public EventTrigger Trigger { get; set; } = EventTrigger.Action;
    /// <summary>The game's scene that starts it (<see cref="EventTrigger.Scene"/>: a StoryEvent's name; GameScenes).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Scene { get; set; }
    public List<EventCommand> Commands { get; set; } = new();
}

/// <summary>
/// A command: its kind (<see cref="Op"/>), its numbers (<see cref="N"/>) and its text (<see cref="T"/>), as each kind
/// reads them (<see cref="EventCommands"/>). Blocks (if, choices, loop) end with "end".
/// </summary>
public sealed class EventCommand
{
    /// <summary>An empty command (filled by its properties, or read from JSON).</summary>
    public EventCommand() { }

    /// <summary>A command of a kind (<see cref="EventCommands.All"/>: its op and what its numbers and text are), e.g.
    /// <c>new EventCommand("text", "Hello!")</c>, <c>new EventCommand("item", null, (int)ReceiptId.Bow)</c>.</summary>
    public EventCommand(string op, string text = null, params int[] numbers)
    {
        Op = op ?? throw new ArgumentNullException(nameof(op));
        T = text ?? "";
        N = numbers ?? Array.Empty<int>();
    }

    /// <summary>Its kind (<see cref="CommandKind.Op"/>: "text", "if", "item", "transfer"...).</summary>
    public string Op { get; set; } = "";
    /// <summary>Its numbers, as its kind reads them (<see cref="CommandKind.Params"/>).</summary>
    public int[] N { get; set; } = Array.Empty<int>();
    /// <summary>Its text (a message, a name; empty when its kind has none).</summary>
    public string T { get; set; } = "";

    /// <summary>Its i-th number, or <paramref name="fallback"/> when it has fewer.</summary>
    public int Arg(int i, int fallback = 0) => i < N.Length ? N[i] : fallback;
    /// <summary>A copy of it.</summary>
    public EventCommand Copy() => new() { Op = Op, N = (int[])N.Clone(), T = T };
}

/// <summary>How a story gate opens (<see cref="StoryGate"/>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<GateKind>))]
public enum GateKind { Game, Always, Never, Switch, Variable, Item }

/// <summary>
/// One of the story's gates set by a project (the Master Sword's pedestal, the castle's barrier, Ganon's Tower, Link's
/// form in the Dark World): open when its condition holds, instead of the game's own.
/// </summary>
public sealed class StoryGate
{
    /// <summary>The gate: a StoryRule's name (MasterSword, CastleBarrier, GanonsTower, MoonPearl).</summary>
    public string Rule { get; set; } = "";
    public GateKind Kind { get; set; }
    /// <summary>The switch, the variable or the item (an ItemId).</summary>
    public int A { get; set; }
    /// <summary>The variable's value at least.</summary>
    public int B { get; set; }
}
