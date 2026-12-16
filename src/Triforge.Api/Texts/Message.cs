using System;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A text of the game's text box: one of the game's own messages (a person's words, a sign, an item's text, a
/// question...) or a mod's. Written in the notation of the game's texts (zelda3 assets/dialogue.txt): letters,
/// [commands] - [Name], [Choose], [2] / [3] (lines 2 and 3), [Scroll], [Waitkey], [Speed 02], [Color 07]... - and
/// symbols ([A], [Up], [Ankh]...); a text with no line command is cut into the box's lines by itself. Accented letters
/// are drawn from the game's own (Game.Texts).
/// <code>
/// var m = Game.Texts[MessageId.GotMushroom];   // one of the game's messages
/// m.Text = "Ah, [Name]! Take this.";   // shown instead of the game's, everywhere it shows
/// m.SetText(() => $"You have {Game.Link.Rupees} rupees."); // made each time it shows
/// m.Reset();                           // the game's own back
/// </code>
/// What shows is, from the first: this showing's text (<see cref="Showing"/>), a text made when shown
/// (<see cref="SetText(Func{string})"/>), a mod's text (<see cref="Text"/>), the original.
/// </summary>
public sealed class Message : IGameObject, Triforge.Presentation.Ui.IText
{
    private string _original;
    private string _set;
    private Func<string> _make;

    internal Message(int id, bool isGame, string original)
    {
        Number = id;
        IsGame = isGame;
        _original = original;
    }

    /// <summary>Which message of the game it is (a mod's own message has none of these names: keep the <see cref="Message"/> itself).</summary>
    public MessageId Id => (MessageId)Number;
    internal int Number { get; }

    /// <summary>One of the game's own messages (else a mod's).</summary>
    public bool IsGame { get; }

    /// <summary>Its <see cref="MessageId"/>'s name for one of the game's that has one; else "message" (the game's) or "text" (a mod's) and its number.</summary>
    public string Name => IsGame && Enum.IsDefined(Id) ? Id.ToString() : IsGame ? $"message 0x{Number:X3}" : $"text 0x{Number:X4}";
    /// <summary>Always true: a message is never removed.</summary>
    public bool Exists => true;
    /// <inheritdoc/>
    public PropertyBag Properties { get; } = new();

    /// <summary>The text as made: the game's in its files (its language), a mod's as first given.</summary>
    public string Original => _original ??= IsGame ? TextRegistry.Instance.GameMessage(Number) ?? "" : "";

    /// <summary>
    /// The text shown now (made now when one is made each time). Set: a mod's own, everywhere it shows; null gives
    /// the original back.
    /// </summary>
    public string Text
    {
        get => Current();
        set
        {
            if (value != null)
                TextRegistry.Instance.EncodeText(value);   // an unknown [command] is told here, not when it shows
            _set = value;
            _make = null;
        }
    }

    /// <summary>A text made each time it shows (a count, a name...).</summary>
    public void SetText(Func<string> make)
    {
        _make = make ?? throw new ArgumentNullException(nameof(make));
        _set = null;
    }

    /// <summary>A mod's changes away: the original back.</summary>
    public void Reset()
    {
        _set = null;
        _make = null;
    }

    /// <summary>A mod changed it (<see cref="Text"/> or <see cref="SetText(Func{string})"/>).</summary>
    public bool IsChanged => _set != null || _make != null;

    /// <summary>It asks something: [Choose], [Choose2], [Choose3], an [Item] choice.</summary>
    public bool HasChoice
    {
        get
        {
            string t = Current();
            return t.Contains("[Choose") || t.Contains("[Item]");
        }
    }

    /// <summary>Opens the text box with it as the game's people do (as soon as Link walks around).</summary>
    public void Show() => TextRegistry.Instance.Show(Number);

    /// <summary>
    /// It is about to show (in play): change <see cref="MessageShowingArgs.Text"/> for this showing only, or skip it.
    /// </summary>
    public GameEvent<MessageShowingArgs> Showing => _showingEvent ??= new($"{Name}.Showing");

    /// <summary>Its box opened.</summary>
    public GameEvent<MessageShowingArgs> Shown => _shownEvent ??= new($"{Name}.Shown");

    private GameEvent<MessageShowingArgs> _showingEvent, _shownEvent;

    // This showing's text (Showing), until the next box opens.
    internal string ShowingText;

    internal string Current()
    {
        if (ShowingText != null)
            return ShowingText;
        if (_make != null)
        {
            try { return _make() ?? ""; }
            catch (Exception ex)
            {
                ModLog.Error(null, $"api: text of {Name}", ex);
                _make = null;
            }
        }
        return _set ?? Original;
    }

    // What the game shows instead of its own bytes; null: its own (nothing changed, the game's message exactly).
    internal string Replacement() =>
        IsGame && ShowingText == null && _make == null && _set == null ? null : Current();

    internal void RaiseShowing(MessageShowingArgs a) => _showingEvent?.Raise(a);
    internal void RaiseShown(MessageShowingArgs a) => _shownEvent?.Raise(a);

    /// <summary>Its name and the text it shows now, for logs.</summary>
    public override string ToString() => $"{Name}: {Current()}";
}

/// <summary>A text box about to open, or opened: the message, its text for this showing, a skip.</summary>
public sealed class MessageShowingArgs
{
    internal MessageShowingArgs(Message message, string text) => (Message, Text) = (message, text);

    /// <summary>The text's message.</summary>
    public Message Message { get; }

    /// <summary>It asks something (<see cref="Message.HasChoice"/>): skipping it needs <see cref="Answer"/>.</summary>
    public bool HasChoice => Message.HasChoice;

    /// <summary>The text shown this time (change it before it shows: in Showing).</summary>
    public string Text { get; set; }

    /// <summary>In Showing: go on as if it had closed at once (a question then gets <see cref="Answer"/>).</summary>
    public bool Skip { get; set; }

    /// <summary>The answer of a skipped question (0 = the first choice).</summary>
    public int Answer { get; set; }
}
