using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

// The middle: the picture with its controls, what a minute of the fight would do, and what there is to warn about.
internal sealed partial class AttackPlanner
{
    private CheckBox _onlyBox;
    private readonly TextBlock _now = new() { Name = "AttackPlanNow", FontSize = 12.5, Foreground = Ui.Cream }, _minute = new() { Name = "AttackPlanMinute", FontSize = 12.5, Foreground = Ui.Cream, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _noteText = new() { Name = "AttackPlanNotes", FontSize = 12.5, TextWrapping = TextWrapping.Wrap, MaxLines = 2, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _fix = new() { Name = "AttackPlanFix", FontSize = 12.5, Padding = new Thickness(10, 3), CornerRadius = new CornerRadius(8), IsVisible = false }, _next = new() { Name = "AttackPlanNextNote", FontSize = 12.5, Padding = new Thickness(8, 3), CornerRadius = new CornerRadius(8), IsVisible = false };
    private readonly Border _noteBar = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 4, 6, 4), Background = Ui.Island, MinHeight = 32 };
    private readonly Border _noteMark = new() { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = Ui.Ok, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 9, 0) };
    private List<AttackNote> _notes = new(); private int _note;
    private int _asked; private DispatcherTimer _wait;
    private static readonly string[] s_ways = { "stands still", "walks around it", "runs to and fro", "zigzags", "gets out of the way" };

    private Control BuildMiddle()
    {
        Control Plate(TextBlock t, HorizontalAlignment side) => new Border { Background = Ui.Brush("#b0150d12"), CornerRadius = new CornerRadius(7), Padding = new Thickness(8, 4), Margin = new Thickness(8), Child = t, HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, MaxWidth = 330 };
        var zoom = new Slider { Name = "AttackPlanZoom", Minimum = .5, Maximum = 2, Value = 1, Width = 96, Margin = new Thickness(0, -10), Focusable = false }; ToolTip.SetTip(zoom, "Nearer or farther (the mouse wheel)");
        zoom.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) _preview.Zoom = zoom.Value; };
        _preview.Zoomed = by => zoom.Value = Math.Clamp(zoom.Value + by, zoom.Minimum, zoom.Maximum);
        var corner = new Border { Background = Ui.Brush("#b0150d12"), CornerRadius = new CornerRadius(7), Padding = new Thickness(8, 0), Margin = new Thickness(8), Child = zoom, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        var picture = new Border { CornerRadius = new CornerRadius(10), ClipToBounds = true, Child = new Panel { Children = { _preview, Plate(_now, HorizontalAlignment.Left), Plate(_minute, HorizontalAlignment.Right), corner } } };

        ComboBox Pick(string name, string tip, string[] words, Action<int> set) { var b = new ComboBox { Name = name, ItemsSource = words, SelectedIndex = 0, FontSize = 12.5, MinHeight = 30, VerticalAlignment = VerticalAlignment.Center }; ToolTip.SetTip(b, tip); b.SelectionChanged += (_, _) => { if (b.SelectedIndex >= 0) set(b.SelectedIndex); }; return b; }
        CheckBox Tick(string name, string text, string tip, Action<bool> set) { var c = new CheckBox { Name = name, Content = text, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, MinHeight = 28 }; ToolTip.SetTip(c, tip); c.IsCheckedChanged += (_, _) => set(c.IsChecked == true); return c; }
        var way = Pick("AttackLinkWay", "What Link does while you watch. Drag him to another place at any time.", s_ways.Select(w => "Link " + w).ToArray(), v => { _preview.Way = (LinkWay)v; Ask(); });
        var mail = Pick("AttackLinkMail", "The mail Link wears", new[] { "Green mail", "Blue mail", "Red mail" }, v => { _preview.Mail = v; Ask(); });
        _onlyBox = Tick("AttackSelectedPhaseOnly", "Only this attack", "Plays the chosen attack alone, over and over", v => { _only = v; ShowFight(true); _timeline.InvalidateVisual(); });
        var area = Tick("AttackShowArea", "Where it hurts", "The ground where Link would be hit by the chosen attack, aimed at where he is now. Everywhere else is safe.", v => _preview.ShowArea = v);
        var controls = new WrapPanel { ItemSpacing = 8, LineSpacing = 4, Children =
        {
            _play, Tool(s_restart, null, "AttackPlanRestart", "From the beginning", () => _preview.Restart()), Tool(s_step, null, "AttackPlanStep", "One frame on (60 are a second)", () => { _preview.Playing = false; _preview.Step(); Played(); }),
            way, mail, _onlyBox, area,
        } };
        _noteText.PointerPressed += (_, _) => GoToNote();
        ToolTip.SetTip(_noteText, "Found by trying the plan out. A click goes to the attack it is about.");
        _fix.Click += (_, _) => { if (_note < _notes.Count && _notes[_note].Fix is { } fix) Edit(null, () => fix(Plan)); };
        _next.Click += (_, _) => { _note = (_note + 1) % Math.Max(1, _notes.Count); ShowNote(); GoToNote(); };
        var line = new DockPanel(); DockPanel.SetDock(_noteMark, Dock.Left); DockPanel.SetDock(_next, Dock.Right); DockPanel.SetDock(_fix, Dock.Right); _fix.Margin = new Thickness(8, 0, 0, 0); _next.Margin = new Thickness(6, 0, 0, 0);
        line.Children.Add(_noteMark); line.Children.Add(_next); line.Children.Add(_fix); line.Children.Add(_noteText); _noteBar.Child = line;
        var g = new Grid { RowDefinitions = new RowDefinitions("*,Auto,Auto"), RowSpacing = 6 };
        g.Children.Add(picture); SetRow(controls, 1); g.Children.Add(controls); SetRow(_noteBar, 2); g.Children.Add(_noteBar);
        return g;
    }

    // the picture went on a frame
    private void Played()
    {
        var f = _preview.Fight; if (f == null) return;
        var s = f.Sim; string what = s.SequenceDone ? "The plan is over" : !f.InRange && s.Frame > 0 ? "Link is too far away: it waits" : s.Waiting ? "Nothing begins at this health: it waits"
            : s.Current.Name + (s.Frame == 0 ? "" : s.Current.Kind == AttackPhaseKind.Rest ? ": rests" : s.Telegraph ? ": warns" : s.Active ? s.Current.Kind == AttackPhaseKind.Maneuver ? ": moves" : ": now" : ": rests after it");
        _now.Text = $"{what}\n{AttackPlanCheck.Seconds(s.Frame)} · hit {(f.Hits == 1 ? "once" : f.Hits + " times")}{(f.Damage > 0 ? ", " + AttackPlanCheck.Hearts(f.Damage) + " gone" : "")}";
        _play.Content = Ui.WithText(_preview.Playing ? s_pause : Ui.Play, _preview.Playing ? "Pause" : "Play");
        _timeline.InvalidateVisual();
    }

    // ---------------------------------------------------------------- tried out in the background, a moment after the last change
    /// <summary>The trial that runs now (the self test waits for it).</summary>
    internal Task PendingCheck { get; private set; } = Task.CompletedTask;
    internal IReadOnlyList<AttackNote> Notes => _notes;
    internal AttackMinute Minute { get; private set; }

    private void Ask()
    {
        int asked = ++_asked;
        if (Plan.Problem() is { } wrong) { _notes = new() { new AttackNote(wrong) }; _note = 0; ShowNote(); return; }
        _wait ??= new DispatcherTimer(TimeSpan.FromMilliseconds(260), DispatcherPriority.Background, (_, _) => { _wait.Stop(); PendingCheck = CheckNow(_asked); });
        _wait.Stop(); _wait.Start();
    }
    internal Task CheckAtOnce() { _wait?.Stop(); return PendingCheck = CheckNow(_asked); }

    private async Task CheckNow(int asked)
    {
        var plan = Plan.Copy(); var (x, y) = _preview.LinkHome; var way = _preview.Way; int mail = _preview.Mail;
        var owner = new AttackOwner(_setup.Health, _setup.Type, _setup.EnemyName, _setup.Numbers is { } n && n[1] != 0);
        bool Stop() => asked != _asked;
        var (minute, notes) = await Task.Run(() =>
        {
            var m = plan.Phases.All(p => p.Off) ? null : AttackPlanCheck.Minute(plan, way, mail, x, y, Stop);
            var found = Stop() ? null : AttackPlanCheck.Notes(plan, owner, Stop);
            if (found != null && m is { MissingShots: > 0 }) found.Add(new AttackNote($"Too many shots at once: {m.MissingShots} of them were left out in a minute. {EnemyAttackSimulation.BulletLimit} can be in the air.", Serious: false));
            return (m, found);
        });
        if (Stop() || notes == null) return;
        bool OutOfReach() => way == LinkWay.Stands && plan.Phases.Where(p => !p.Off).All(p => p.Kind != AttackPhaseKind.Maneuver && AttackPlanCheck.Hurts(p) < Math.Sqrt(x * x + y * y));
        Minute = minute; _notes = notes.OrderByDescending(n => n.Serious).ToList(); _note = 0;
        _minute.Text = minute == null ? "" : $"A minute of it, Link {s_ways[(int)way]}:\n" + (minute.Hits == 0 ? (OutOfReach() ? "never hit, he is too far away. Pull him nearer." : "never hit") : $"hit {(minute.Hits == 1 ? "once" : minute.Hits + " times")}, {AttackPlanCheck.Hearts(minute.Damage)}. " + (minute.LastsSeconds > 0 ? $"Three hearts last {AttackPlanCheck.Seconds(Math.Round(minute.LastsSeconds) * 60)}." : "Three hearts are enough."));
        ShowNote();
    }

    private void ShowNote()
    {
        var n = _note < _notes.Count ? _notes[_note] : null;
        bool strikes = Plan.Phases.Any(p => !p.Off && p.Kind is AttackPhaseKind.Melee or AttackPhaseKind.Projectiles);
        _noteText.Text = n?.Text ?? (strikes ? "Tried out: every attack can be seen coming, reaches Link, and can be dodged." : "");
        _noteText.Foreground = n == null ? Ui.Muted : Ui.Cream; _noteMark.Background = n == null ? Ui.Ok : n.Serious ? Ui.Bad : Ui.Gold;
        _fix.IsVisible = n?.Fix != null; _fix.Content = n?.FixLabel; _next.IsVisible = _notes.Count > 1; _next.Content = $"{_note + 1} of {_notes.Count} ›";
    }
    private void GoToNote()
    {
        if (_note >= _notes.Count || _notes[_note].Phase is not (>= 0 and var at) || at >= Plan.Phases.Count) return;
        int s = Stages.FindIndex(x => x.Plays(Plan.Phases[at])); if (s >= 0) Choose(at, Stages[Stage].Plays(Plan.Phases[at]) ? Stage : s);
    }
}
