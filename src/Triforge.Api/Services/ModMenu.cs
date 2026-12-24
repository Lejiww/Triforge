using System;
using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>
/// A menu a mod describes and the engine draws and runs, in its HD look (the options'): a title, then lines one
/// under the other: headers, texts, pictures, and the lines the player changes or uses (switches, choices, sliders,
/// buttons, submenus), each with an optional help shown beside the list. The mod only says what is there and what
/// to do (read and write its values, act on a press); keyboard, controller and mouse, scrolling, the help and the
/// look are the engine's. Give it to <see cref="ModContext.AddMenu(string, Func{ModMenu})"/> or open it with
/// <see cref="ModScreens.Open(ModMenu)"/>. For a screen drawn freely, see <see cref="ModHdScreen"/>.
/// <code>
/// ctx.AddMenu("Settings", () => new ModMenu("My mod")
///     .Header("Gameplay")
///     .Toggle("Hard mode", () => ctx.Settings.Get("Hard", false), v => ctx.Settings.Set("Hard", v), "Enemies hit twice as hard.")
///     .Slider("Extra hearts", 0, 20, () => ctx.Settings.Get("Hearts", 0), v => ctx.Settings.Set("Hearts", v))
///     .Choice("Weather", new[] { "Sun", "Rain", "Snow" }, () => ctx.Settings.Get("Weather", 0), v => ctx.Settings.Set("Weather", v))
///     .Button("Heal Link", () => Game.Link.Heal(160))
///     .Submenu("About", () => new ModMenu("About").Text("Made with love.")));
/// </code>
/// </summary>
public sealed class ModMenu
{
    /// <summary>The kinds of lines.</summary>
    internal enum Kind { Header, Text, Image, Toggle, Choice, Slider, Button, Submenu, Entry }

    /// <summary>A line of the menu (the engine reads them; mods build them with the methods of ModMenu).</summary>
    internal sealed class Line
    {
        public Kind Kind { get; internal init; }
        public string Label { get; internal init; }
        public string Help { get; internal init; }
        public Func<string> Value { get; internal init; }        // text lines: the text, read each time
        public Func<bool> GetBool { get; internal init; }
        public Action<bool> SetBool { get; internal init; }
        public string[] Choices { get; internal init; }
        public Func<int> GetInt { get; internal init; }
        public Action<int> SetInt { get; internal init; }
        public int Min { get; internal init; }
        public int Max { get; internal init; }
        public int Step { get; internal init; } = 1;
        public Func<int, string> Format { get; internal init; }
        public Action Press { get; internal init; }
        public Func<ModMenu> Open { get; internal init; }
        public bool Leads { get; internal init; }                // a button that opens a screen: the arrow of a submenu
        public ModImage Image { get; internal init; }
        public int Frame { get; internal init; }
        public Func<bool> Enabled { get; internal init; }

        /// <summary>The player can select it (not a header, a text or a picture).</summary>
        public bool Selectable => Kind >= Kind.Toggle;
    }

    private readonly List<Line> _lines = new();

    /// <summary>A menu with its title and, under it, a subtitle.</summary>
    public ModMenu(string title, string subtitle = "")
    {
        Title = title ?? "";
        Subtitle = subtitle ?? "";
    }

    /// <summary>The menu's title.</summary>
    public string Title { get; }

    /// <summary>The line under the title.</summary>
    public string Subtitle { get; }

    internal IReadOnlyList<Line> Lines => _lines;

    /// <summary>Called when the menu closes (to save, apply...).</summary>
    public Action OnClose { get; set; }

    /// <summary>The sound goes on while this menu is open (the game's music, a track to hear); else it is silent.</summary>
    public bool KeepsSound { get; set; }

    /// <summary>A section title.</summary>
    public ModMenu Header(string text) => Add(new Line { Kind = Kind.Header, Label = text });

    /// <summary>A paragraph (wrapped); the function form is read each time it is drawn (a value that changes).</summary>
    public ModMenu Text(string text) => Text(() => text);
    /// <summary>A line of text made each time it is drawn.</summary>
    public ModMenu Text(Func<string> text) => Add(new Line { Kind = Kind.Text, Value = text ?? (() => "") });

    /// <summary>A frame of a picture of the mod, enlarged to fit (sharp pixels), up to <paramref name="height"/> design pixels high.</summary>
    public ModMenu Image(ModImage image, int frame = 0, int height = 128) =>
        Add(new Line { Kind = Kind.Image, Image = image, Frame = frame, Min = height });

    /// <summary>An on / off switch.</summary>
    public ModMenu Toggle(string label, Func<bool> get, Action<bool> set, string help = null, Func<bool> enabled = null) =>
        Add(new Line { Kind = Kind.Toggle, Label = label, GetBool = Need(get), SetBool = Need(set), Help = help, Enabled = enabled });

    /// <summary>One of several choices (left / right go through them).</summary>
    public ModMenu Choice(string label, string[] choices, Func<int> get, Action<int> set, string help = null, Func<bool> enabled = null)
    {
        if (choices == null || choices.Length == 0)
            throw new ArgumentException("A choice needs at least one value", nameof(choices));
        return Add(new Line { Kind = Kind.Choice, Label = label, Choices = choices, GetInt = Need(get), SetInt = Need(set), Help = help, Enabled = enabled });
    }

    /// <summary>
    /// A line to read, chosen like the others to show its <paramref name="help"/> beside it, that does nothing (a list of
    /// things: a journal's pages, a collection): its label, and at its right <paramref name="value"/> when given (read
    /// each time: "x3", "Day 4").
    /// </summary>
    public ModMenu Entry(string label, Func<string> value = null, string help = null, Func<bool> enabled = null) =>
        Add(new Line { Kind = Kind.Entry, Label = label, Value = value, Help = help, Enabled = enabled });

    /// <summary>
    /// One of several values, each shown by its name (an enum's members, a season or none...): left / right go through
    /// them; a value that is none of them shows as the first.
    /// As <c>.Choice("Clock", new[] { (ClockKind.H24, "24 hours"), (ClockKind.H12, "12 hours") }, () => Clock, v => Clock = v)</c>.
    /// </summary>
    public ModMenu Choice<T>(string label, (T Value, string Name)[] choices, Func<T> get, Action<T> set, string help = null, Func<bool> enabled = null)
    {
        if (choices == null || choices.Length == 0)
            throw new ArgumentException("A choice needs at least one value", nameof(choices));
        Need(get);
        Need(set);
        var names = Array.ConvertAll(choices, c => c.Name);
        return Choice(label, names,
            () => Math.Max(0, Array.FindIndex(choices, c => System.Collections.Generic.EqualityComparer<T>.Default.Equals(c.Value, get()))),
            i => set(choices[Math.Clamp(i, 0, choices.Length - 1)].Value), help, enabled);
    }

    /// <summary>A number from min to max (left / right: step; a bar shows where it is). Format: how the value reads ("50 %").</summary>
    public ModMenu Slider(string label, int min, int max, Func<int> get, Action<int> set, int step = 1, string help = null,
                          Func<int, string> format = null, Func<bool> enabled = null)
    {
        if (max <= min || step <= 0)
            throw new ArgumentException("A slider needs min < max and a step above 0");
        return Add(new Line { Kind = Kind.Slider, Label = label, Min = min, Max = max, Step = step, GetInt = Need(get), SetInt = Need(set),
                              Format = format, Help = help, Enabled = enabled });
    }

    /// <summary>A button: A / Enter / a click runs the action.</summary>
    public ModMenu Button(string label, Action press, string help = null, Func<bool> enabled = null) =>
        Add(new Line { Kind = Kind.Button, Label = label, Press = Need(press), Help = help, Enabled = enabled });

    /// <summary>
    /// A line that opens one of the mod's own screens (<c>Game.Ui.Screens.Open</c>), closing it comes back here: a button
    /// with the arrow of a <see cref="Submenu"/>.
    /// </summary>
    public ModMenu Screen(string label, Action open, string help = null, Func<bool> enabled = null) =>
        Add(new Line { Kind = Kind.Button, Leads = true, Label = label, Press = Need(open), Help = help, Enabled = enabled });

    /// <summary>Opens another menu over this one (built when chosen); closing it comes back here.</summary>
    public ModMenu Submenu(string label, Func<ModMenu> open, string help = null, Func<bool> enabled = null) =>
        Add(new Line { Kind = Kind.Submenu, Label = label, Open = Need(open), Help = help, Enabled = enabled });

    private ModMenu Add(Line l)
    {
        _lines.Add(l);
        return this;
    }

    private static T Need<T>(T value) where T : class => value ?? throw new ArgumentNullException(typeof(T).Name);
}
