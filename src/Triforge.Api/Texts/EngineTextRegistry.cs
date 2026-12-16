using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

/// <summary>
/// Every text of the engine's own screens (<see cref="TextRegistry.Engine"/>), by key: the pause menu, the options
/// (each setting's label, help, choices; the tabs), the keys' help, the mods' pages and menus, the loading screen,
/// a game file saved with other mods, the pictures the engine draws (a dungeon map's words...).
/// <code>
/// Game.Texts.Engine["pause.continue"].Text = "Back to the adventure";
/// Game.Texts.Engine["options.VIDEO.Filter.label"].Text = "Picture filter";
/// foreach (var t in Game.Texts.Engine.Search("save")) Log($"{t.Key}: {t.Text} ({t.Where})");
/// </code>
/// A text with {0}, {1}... has parts filled in when shown (a count, a name: keep them in a changed text).
/// </summary>
public sealed class EngineTextRegistry : IEnumerable<EngineText>
{
    internal EngineTextRegistry() { }

    /// <summary>A text by key.</summary>
    public EngineText this[string key] => EngineTexts.Find(key) ?? throw new KeyNotFoundException($"no engine text \"{key}\"");

    /// <summary>A text by key, or null.</summary>
    public EngineText Find(string key) => EngineTexts.Find(key);

    /// <summary>How many engine texts there are.</summary>
    public int Count => EngineTexts.All.Count;

    /// <summary>The texts whose shown text, original or key holds these words, any case.</summary>
    public IEnumerable<EngineText> Search(string words) => this.Where(t =>
        t.Text.Contains(words, StringComparison.OrdinalIgnoreCase) || t.Original.Contains(words, StringComparison.OrdinalIgnoreCase)
        || t.Key.Contains(words, StringComparison.OrdinalIgnoreCase));

    /// <summary>Every change of every text away.</summary>
    public void ResetAll()
    {
        foreach (var t in this)
            t.Reset();
    }

    /// <summary>Walks every engine text.</summary>
    public IEnumerator<EngineText> GetEnumerator() => EngineTexts.All.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
