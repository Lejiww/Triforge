using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The events with commands (RPG Maker's events, as the GD Editor makes them), from code: an <see cref="EventBook"/>
/// of one's own (built with <see cref="ScriptEvent"/>, <see cref="EventPage"/>, <see cref="EventCommand"/>, or read from
/// a zelda3_events.json) run by the game, its switches and variables (kept in the game file), common events called,
/// commands run at once. Every command there is: <see cref="Commands"/>.
/// <para>
/// One book runs at a time: it is the game's project (the game data's, or the one of a mod that is a whole game). Its
/// switches, variables and common events are numbered within it, as in the GD Editor. A mod that adds to any game,
/// beside other mods, keeps its state in its own saved data (<see cref="Mod.OnSaving"/>, <see cref="ModFileData"/>)
/// and listens to the game's events (<see cref="Game.Events"/>) instead of giving a book: a book given while
/// another runs takes its place.
/// </para>
/// <code>
/// var book = new EventBook();
/// var sign = new ScriptEvent { Id = book.NewEventId(), Map = EventBook.MapKey(AreaId.LinksHouse), X = 20, Y = 18 };
/// sign.Pages[0].Commands.Add(EventCommand.Say("Welcome home."));
/// book.Events.Add(sign);
/// Game.Scripts.Use(book);
/// </code>
/// </summary>
public sealed class GameScripts
{
    internal static readonly GameScripts Instance = new();

    private GameScripts() { }

    private static MapEventRunner R => MapEventRunner.Instance;

    /// <summary>The book running (the game data's, a mod's given by <see cref="Use"/>, or an empty one).</summary>
    public EventBook Book => R.Book;

    /// <summary>Some events run (a book with events was given or read beside the game data).</summary>
    public bool IsRunning => R.Active;

    /// <summary>Every kind of command, with its name, its group, what its numbers and text are.</summary>
    public IReadOnlyList<CommandKind> Commands => EventCommands.All;

    /// <summary>
    /// Runs a book from now on (its events on their maps, its common events, its story gates), in place of the one
    /// that ran: for a mod that is a whole game.
    /// </summary>
    public void Use(EventBook book) => R.Use(book);

    /// <summary>Reads a book written as JSON (a zelda3_events.json) and runs it; the book.</summary>
    public EventBook UseFile(string path)
    {
        var book = EventBook.FromJson(File.ReadAllText(path));
        Use(book);
        return book;
    }

    /// <summary>The events' values kept in the game file (switches, variables, own switches, what the events changed).</summary>
    public ModFileData SavedValues => ModLoader.EventsFileData;

    /// <summary>A switch of the book running, by its number there (the game's own state past the book's: <see cref="EventBook.SwitchName"/>).</summary>
    public bool Switch(int n) => R.Switch(n);

    /// <summary>Turns a switch on or off.</summary>
    public void SetSwitch(int n, bool on) => R.SetSwitch(n, on);

    /// <summary>The value of a variable of the book running, by its number there.</summary>
    public int Variable(int n) => R.Variable(n);

    /// <summary>Sets a variable.</summary>
    public void SetVariable(int n, int value) => R.SetVariable(n, value);

    /// <summary>An event's own switch (A, B, C or D).</summary>
    public bool SelfSwitch(ScriptEvent e, char letter)
    {
        ArgumentNullException.ThrowIfNull(e);
        return R.SelfSwitch(e.Map, e.Id, Letter(letter));
    }

    /// <summary>Turns an event's own switch (A, B, C or D) on or off.</summary>
    public void SetSelfSwitch(ScriptEvent e, char letter, bool on)
    {
        ArgumentNullException.ThrowIfNull(e);
        R.SetSelfSwitch(e.Map, e.Id, Letter(letter), on);
    }

    private static int Letter(char c) => "ABCD".IndexOf(char.ToUpperInvariant(c)) is var i and >= 0 ? i : throw new ArgumentOutOfRangeException(nameof(c), "A, B, C or D");

    /// <summary>Runs a common event of the book (after the commands at work); false when it is not the book's.</summary>
    public bool CallCommon(CommonEvent common)
    {
        ArgumentNullException.ThrowIfNull(common);
        return R.RunCommon(common.Id);
    }

    /// <summary>Runs the common event named <paramref name="name"/> (after the commands at work); false when the book
    /// has none of that name.</summary>
    public bool CallCommon(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var common = Book?.Common.Find(c => c.Name == name);
        return common != null && R.RunCommon(common.Id);
    }

    /// <summary>Runs commands now, after those at work, as a common event called (a book must be running: <see cref="Use"/>).</summary>
    public void Run(IEnumerable<EventCommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        if (!R.Active) R.Use(new EventBook());
        R.RunCommands(commands.ToList());
    }

    /// <summary>A command in words, as the GD Editor's list shows it.</summary>
    public string Describe(EventCommand command) => EventCommands.Describe(command, Book);
}
