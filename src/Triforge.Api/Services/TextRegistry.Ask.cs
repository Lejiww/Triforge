using System;
using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// Game.Texts.Ask: a question in the game's text box with two or three answers, the answer given back.
public sealed partial class TextRegistry
{
    /// <summary>
    /// Asks a question in the game's text box, with two or three answers (the game's arrow to choose); once the box is
    /// closed, <paramref name="answered"/> gets the answer picked (0 = the first). With three answers the question shows
    /// first, then the answers in a box of their own, as the game's questions of three. Only while Link walks around:
    /// false otherwise (ask again later).
    /// </summary>
    public bool Ask(string question, IReadOnlyList<string> answers, Action<int> answered)
    {
        ArgumentNullException.ThrowIfNull(answers);
        if (answers.Count is < 2 or > 3) throw new ArgumentException("two or three answers", nameof(answers));
        if (!WorldRegistry.Instance.IsPlaying) return false;
        question = (question ?? "").Replace("\r", "").Replace("\n", " ");
        var a = answers.Select(s => (s ?? "").Replace("\r", "").Replace("\n", " ")).ToList();
        int col = AnswerColumn();
        int boxes = 1;
        if (a.Count == 3)
        {
            if (question.Length > 0) { Show(question); boxes = 2; }
            Show($"[1]> {a[0]}[2]  {a[1]}[3]  {a[2]}[Choose3]");
        }
        else Show($"{question}[2]{new string(' ', col)}> {a[0]}[3]{new string(' ', col + 3)}{a[1]}[Choose]");
        bool open = false;
        int closed = 0, guard = 0;
        IDisposable sub = null;
        sub = EventHub.Instance.Frame.Ended.Subscribe(_ =>
        {
            if (main_module_index == 0x0e) { open = true; return; }
            if (!open) { if (++guard > 240) sub?.Dispose(); return; }
            if (!WorldRegistry.Instance.IsPlaying) return;
            if (++closed < boxes) { open = false; guard = 0; return; }
            sub?.Dispose();
            answered?.Invoke(LastChoice);
        });
        return true;
    }

    // The column of the answers' arrow, where the game data's own message 1 puts it (a version's own: the French
    // one's is not the USA's).
    internal int AnswerColumn()
    {
        string m = GameMessage(1) ?? "";
        int arrow = m.IndexOf('>');
        if (arrow <= 0) return 0;
        int n = 0, i = arrow - 1;
        for (; i >= 0 && m[i] == ' '; i--) n++;
        return i >= 0 && m[i] == ']' ? n : 0;
    }
}
