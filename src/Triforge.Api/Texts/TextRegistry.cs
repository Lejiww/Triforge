using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Every text of the text box (<see cref="Game.Texts"/>): the game's own messages by number, the mods' added ones,
/// a one-off text, the events of all of them.
/// <code>
/// Game.Texts[MessageId.GotMushroom].Text = "A mushroom!";
/// var hello = Game.Texts.Add("Hello [Name]!");   // a mod's own
/// hello.Show();
/// Game.Texts.Show("A one-off line.");
/// Game.Events.Text.Showing.Subscribe(e => { if (e.Message.Id == MessageId.GotMushroom) e.Text += " [2]Today only."; });
/// </code>
/// </summary>
public sealed partial class TextRegistry : IEnumerable<Message>
{
    private readonly Dictionary<int, Message> _all = new();
    private readonly List<Message> _oneOffs = new();
    private Message _showing;
    private bool _started;

    /// <summary>The one TextRegistry (<c>Game</c> gives it).</summary>
    internal static readonly TextRegistry Instance = new();

    private TextRegistry() => s_next = FirstId;

    /// <summary>Every text of the engine's own screens, by key (<see cref="EngineTextRegistry"/>).</summary>
    public EngineTextRegistry Engine { get; } = new();

    /// <summary>Every text there is: the game's messages, the mods' texts, then the engine's (each an <see cref="Triforge.Presentation.Ui.IText"/>).</summary>
    public IEnumerable<Triforge.Presentation.Ui.IText> All => this.Cast<Triforge.Presentation.Ui.IText>().Concat(Engine);

    /// <summary>How many messages the game has (its files' language): numbers 0 to GameCount - 1.</summary>
    public int GameCount => _gameCount ??= GameMessageCount;
    private int? _gameCount;

    /// <summary>A message of the game's.</summary>
    public Message this[MessageId id] => Find((int)id) ?? throw new KeyNotFoundException($"no message {id}");
    internal Message this[int id] => Find(id) ?? throw new KeyNotFoundException($"no message {id}");

    /// <summary>A message of the game's, or null (a version of the game without it).</summary>
    public Message Find(MessageId id) => Find((int)id);
    internal Message Find(int id)
    {
        if (_all.TryGetValue(id, out var m))
            return m;
        if (id < 0 || id >= GameCount)
            return null;
        Start();
        return _all[id] = new Message(id, true, null);
    }

    /// <summary>The messages whose text (as shown now) holds these words, any case.</summary>
    public IEnumerable<Message> Search(string words) =>
        this.Where(m => m.Current().Contains(words, StringComparison.OrdinalIgnoreCase));

    /// <summary>A mod's new text (its number from 0x1000).</summary>
    public Message Add(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Start();
        int id = Register(text);   // checks its commands, gives it its number
        var m = new Message(id, false, text);
        _all[id] = m;
        return m;
    }

    /// <summary>A mod's new text made each time it shows.</summary>
    public Message Add(Func<string> make)
    {
        var m = Add(" ");
        m.SetText(make);
        return m;
    }

    /// <summary>Opens the text box with a text, once (as soon as Link walks around).</summary>
    public void Show(string text)
    {
        // one of its own for each text still waiting or being read: two asked for at once are read one after the other
        var m = _oneOffs.Find(o => !s_pending.Contains((int)o.Id) && Triforge.ZeldaGame.Ram.dialogue_message_index != (int)o.Id);
        if (m == null) _oneOffs.Add(m = Add(" "));
        m.Text = text;
        m.Show();
    }

    /// <summary>The game's messages, then the mods'.</summary>
    public IEnumerator<Message> GetEnumerator()
    {
        for (int i = 0; i < GameCount; i++)
            yield return Find(i);
        foreach (var m in _all.Values.Where(m => !m.IsGame).OrderBy(m => m.Id).ToList())
            yield return m;
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    internal void Start()
    {
        if (_started)
            return;
        _started = true;
        TextOf = id => _all.TryGetValue(id, out var m) ? m.Replacement() : null;
        StartMessages();
    }

    // A text box about to open (in play): this showing's text and a skip (the answer given, else -1). Nothing done while
    // no text was touched and nobody listens.
    internal int Opening(int message)
    {
        if (MapEventRunner.Instance.SkipsWords(message))   // (a scene's words the project's event took away)
            return 0;
        if (!_started && !EventHub.Instance.Text.Showing.HasHandlers)
            return -1;
        if (_showing != null)
            _showing.ShowingText = null;
        _showing = null;
        if (Find(message) is not { } m)
            return -1;
        string before = m.Current();
        var a = new MessageShowingArgs(m, before);
        m.RaiseShowing(a);
        EventHub.Instance.Text.Showing.Raise(a);
        if (a.Text != null && a.Text != before)
        {
            m.ShowingText = a.Text;
            _showing = m;
        }
        return a.Skip ? Math.Max(0, a.Answer) : -1;
    }

    // A text box opened.
    internal void Opened(int message)
    {
        if (!_started && !EventHub.Instance.Text.Shown.HasHandlers)
            return;
        if (Find(message) is not { } m)
            return;
        var a = new MessageShowingArgs(m, m.Current());
        m.RaiseShown(a);
        EventHub.Instance.Text.Shown.Raise(a);
    }
}
