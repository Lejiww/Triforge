using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's one Undo (Ctrl+Z / Ctrl+Y, every page alike): the editor's journal takes the database and the texts
/// as they are after each change (a stroke, an import, a number, a colour, the Pixel Studio's Done...), and Undo puts
/// back the one before, whatever page made it and whatever page is shown. Cancel puts back everything from the
/// window's opening (the editor's journal again, after the window's own putting back).
/// </summary>
public sealed partial class DatabaseWindow
{
    private Func<object> _jCapture;
    private Func<object, Task> _jPut;
    private Func<object, object, bool> _jSame;
    private readonly Stack<object> _jUndo = new(), _jRedo = new();
    private object _jLast;
    private bool _jBusy;

    /// <summary>How the editor's journal takes the database as it is, puts it back, and compares two.</summary>
    internal void UseJournal(Func<object> capture, Func<object, Task> put, Func<object, object, bool> same)
    {
        _jCapture = capture;
        _jPut = put;
        _jSame = same;
        _jLast = capture();
        // a change ends with the pointer let go, a key let go out of a text box, a box left: kept as one step
        AddHandler(PointerReleasedEvent, (_, _) => Dispatcher.UIThread.Post(Checkpoint, DispatcherPriority.Background), RoutingStrategies.Tunnel | RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(KeyUpEvent, (_, _) => { if (FocusManager?.GetFocusedElement() is not TextBox) Dispatcher.UIThread.Post(Checkpoint, DispatcherPriority.Background); }, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(LostFocusEvent, (_, _) => Dispatcher.UIThread.Post(Checkpoint, DispatcherPriority.Background), RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>The database as it is now kept as a step, when it changed since the last one.</summary>
    internal void Checkpoint()
    {
        if (_jCapture == null || _jBusy || _studio != null) return;
        var now = _jCapture();
        if (_jSame(now, _jLast)) return;
        _jUndo.Push(_jLast);
        _jRedo.Clear();
        _jLast = now;
    }

    /// <summary>A question before a change that takes much away (the self test answers it).</summary>
    private async Task<bool> Confirm(string title, string text, string yes)
    {
        if (TestConfirm != null) return TestConfirm(text);
        return await Dialogs.Ask(this, title, text, yes, "Cancel") == 0;
    }

    internal Func<string, bool> TestConfirm;

    public Task Undo() => Step(_jUndo, _jRedo);
    public Task Redo() => Step(_jRedo, _jUndo);
    internal int UndoSteps => _jUndo.Count;

    private async Task Step(Stack<object> from, Stack<object> to)
    {
        if (_jCapture == null || _jBusy) return;
        _textsEditor?.Flush();
        Checkpoint();   // (a change not kept yet: its own step first)
        if (from.Count == 0) return;
        var v = from.Pop();
        to.Push(_jLast);
        _jBusy = true;
        try { await _jPut(v); }
        finally { _jBusy = false; }
        _jLast = _jCapture();
        Refreshed();
    }

    // what the pages show taken again from the database as it is now
    private void Refreshed()
    {
        _frameWork.Clear();
        if (_sheet != null) _work = _sheet.Indexes.ToArray();
        for (int i = 0; i < _rows.Count; i++)
            if (_rows[i] is { } s && _list.Items[i] is ListBoxItem li) li.Content = (s.Changed ? "● " : "") + s.Name;
        _sprPictures.Clear();
        _textsEditor?.Reshow();
        if (_anOwner != null) AnBuild();
        if (_cat.Length > 0) ShowCategory(_cat); else SearchChanged();
    }

    // ---- the self test's hands (--db7)
    internal bool OwnLooksHome => _anCenter.Parent == _anCenterHost && _anRight.Parent == _anRightHost;
    internal byte[] TestWork(int sheet) => Work(sheet);
    internal Task TestFrameEnd() => FrameEndStroke();
    internal bool FrameWorkKept(int sheet) => _frameWork.ContainsKey(sheet);
    internal Task<bool> TestMailColour(int k, string hex) { _lkPaletteColour = k; return LkSetMailColour(hex); }
    internal uint MailColour(int k) => Mails.Colors[_lkMail * 15 + k - 1];
    internal int CardPictures => _sprPictures.Count;
    internal bool TimersRunning => _previewTimer.IsEnabled || _lkTimer?.IsEnabled == true || _anTimer.IsEnabled;
    internal void TestTypeLive(string t) => _textsEditor?.TestLive(t);
    internal string TestTextError => _textsEditor?.TestError;
    internal int TestTextAdd() => _textsEditor?.TestAdd() ?? -1;
    internal string TestTextWide => _textsEditor?.TestWide;
    internal Engine.GameTexts TextsModel => _texts;
    internal void TestSheet(SheetPicture s) => Open(s);

    /// <summary>The self test's "as in the original game": a sheet painted, a palette's colour, a set's slot changed, then each put back so.</summary>
    internal async Task<(bool Sheet, bool Palette, bool Set, string Detail)> TestToOriginal()
    {
        var sheet = _sheets.Sprites[0x5E];
        Open(sheet);
        var saved = sheet.Raw.ToArray();
        _work = sheet.Indexes.Select(b => (byte)(b == 0 ? 0 : 1)).ToArray();
        await EndStroke();
        bool painted = !sheet.Raw.AsSpan().SequenceEqual(saved) && sheet.Changed;
        await SheetToOriginal();
        bool sheetBack = painted && sheet.Raw.AsSpan().SequenceEqual(saved) && !sheet.Changed;

        _pal = _sheets.Palettes[0];
        var colours = _pal.Colors.ToArray();
        await _sheets.SetColours(_pal, new[] { (1, 0xFF0000FFu) });
        bool coloured = _pal.Changed;
        await PaletteToOriginal();
        bool palBack = coloured && _pal.Colors.SequenceEqual(colours) && !_pal.Changed;

        _set = 0x0B;
        var set = _sets.Sets[_set].ToArray();
        await SetSlot(0, set[0] == 70 ? 71 : 70);
        bool slotted = !_sets.Sets[_set].SequenceEqual(set);
        await SetToOriginal();
        bool setBack = slotted && _sets.Sets[_set].SequenceEqual(set);
        return (sheetBack, palBack, setBack, $"sheet painted {painted}, palette {_pal.Name} changed {coloured}, set slotted {slotted}; original {System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(OriginalData))}");
    }
}
