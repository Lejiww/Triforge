using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>What an attack planner is opened for.</summary>
internal sealed class AttackPlannerSetup
{
    /// <summary>An event's command: the enemy it is for and whether the event waits (0, 1). Null: an enemy's own plan.</summary>
    internal List<int> Numbers;
    internal List<(int, string)> Targets;
    /// <summary>The enemy shown, its own colors, its health and its name.</summary>
    internal int Type = (int)SpriteId.GreenSwordSoldier;
    internal int[] Colors;
    internal int Health;
    internal string EnemyName;
    /// <summary>Plays the plan in the game; what it answers is shown. Null: not offered here.</summary>
    internal Func<EnemyAttackPlan, Window, Task<string>> Try;
    /// <summary>The plans of the project to take from: the shared ones and other enemies' own.</summary>
    internal Func<List<(string From, EnemyAttackPlan Plan)>> Others;
}

/// <summary>
/// The planner of an enemy's attacks: a gallery to take them from, the fight as it looks, the settings of the attack chosen, and the timeline with
/// the stages of the fight. Everything it does goes through <see cref="Edit"/>, which keeps what was before for Undo.
/// </summary>
internal sealed partial class AttackPlanner : Grid
{
    internal EnemyAttackPlan Plan { get; private set; }
    internal int Selected { get; private set; }
    internal int Stage { get; private set; }
    internal double Health => _preview.Health;
    private readonly EventWindow _window; private readonly AttackPlannerSetup _setup;
    private readonly AttackArtBook _art;
    private readonly AttackPlanPreview _preview;
    private readonly AttackTimeline _timeline;
    private readonly TextBox _name;
    private readonly Button _undo, _redo, _play, _removeStage;
    private readonly TextBlock _told = new() { Name = "AttackPlannerNote", FontSize = 12.5, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly string _start;
    private bool _only, _filling;
    private static EnemyAttackPhase s_attack;   // (Ctrl+C on a block)
    private static EnemyAttackPlan s_plan;

    internal EnemyAttackPhase Attack => Plan.Phases[Math.Clamp(Selected, 0, Plan.Phases.Count - 1)];
    private List<AttackStage> Stages => AttackStages.Of(Plan);

    internal AttackPlanner(EventWindow window, EnemyAttackPlan plan, AttackPlannerSetup setup)
    {
        _window = window; Plan = plan; _setup = setup; Name = "AttackPlanner";
        _art = new AttackArtBook(setup.Type, setup.Colors);
        _preview = new AttackPlanPreview(_art) { Name = "AttackPlanPreview", MinHeight = 120 };
        _timeline = new AttackTimeline(this);
        _start = State();
        Margin = new Thickness(14, 8, 14, 0); RowSpacing = 8; ColumnSpacing = 10;
        ColumnDefinitions = new ColumnDefinitions("238,*,330");
        RowDefinitions = new RowDefinitions("Auto,*,Auto");

        // ---- the line on top: its name, back and forth, copy, try
        _name = new TextBox { Name = "AttackPlanName", Text = plan.Name, Width = 216, FontSize = 13.5, FontWeight = FontWeight.SemiBold, MaxLength = 100, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(_name, "The plan's name");
        _name.TextChanged += (_, _) => { if (!_filling && Plan.Name != (_name.Text ?? "")) Edit("name", () => Plan.Name = _name.Text ?? "", Redo.Nothing); };
        _undo = Tool(Ui.Undo, null, "AttackPlanUndo", "Undo (Ctrl+Z)", Undo); _redo = Tool(Ui.Redo, null, "AttackPlanRedo", "Redo (Ctrl+Y)", RedoAgain);
        var copy = Tool(s_copy, "Copy plan", "AttackPlanCopy", "Copies the whole plan, to paste it at another enemy", async () => await CopyPlan());
        var paste = Tool(s_paste, "Paste plan", "AttackPlanPaste", "Puts the copied plan here, in place of this one", async () => await PastePlan());
        var top = new DockPanel { LastChildFill = true };
        var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { _name, _undo, _redo, copy, paste } };
        DockPanel.SetDock(left, Dock.Left); top.Children.Add(left);
        if (setup.Try != null)
        {
            var go = Tool(Ui.Play, "Try it in the game", "AttackTryInGame", "Starts the game with this enemy alone in front of Link, with the plan as it is now. Nothing is saved.", null, "gold");
            go.Margin = new Thickness(8, 0, 0, 0);
            go.Click += async (_, _) => await (PendingTry = TryNow(go));
            DockPanel.SetDock(go, Dock.Right); top.Children.Add(go);
        }
        _told.Margin = new Thickness(14, 0, 0, 0); top.Children.Add(_told);
        SetColumnSpan(top, 3); Children.Add(top);

        // ---- the gallery, the picture, the settings
        var gallery = BuildGallery(); SetRow(gallery, 1); Children.Add(gallery);
        _play = Tool(Ui.Play, "Play", "AttackPlanPlay", "Play or pause (Space, in the timeline)", PlayOrPause);
        var middle = BuildMiddle(); SetRow(middle, 1); SetColumn(middle, 1); Children.Add(middle);
        var right = BuildRight(); SetRow(right, 1); SetColumn(right, 2); Children.Add(right);

        // ---- the timeline
        _removeStage = Small("Remove this stage", "AttackStageRemove", "Takes the chosen stage and its own attacks out; the one before it goes on instead", RemoveStage);
        var add = Small("Add a stage", "AttackStageAdd", "From some point on the enemy fights differently: cuts the chosen stage in two", null);
        add.Click += (_, _) => StageMenu(add);
        var line = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var acts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { add, _removeStage } };
        DockPanel.SetDock(acts, Dock.Right); line.Children.Add(acts);
        var legend = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
        legend.Children.Add(new TextBlock { Text = "What comes when", Classes = { "title" }, FontSize = 14.5, VerticalAlignment = VerticalAlignment.Center });
        foreach (var (brush, word) in new[] { (AttackTimeline.s_strike, "strike"), (AttackTimeline.s_shots, "shots"), (AttackTimeline.s_move, "move"), (AttackTimeline.s_rest, "rest") })
            legend.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Children = { new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(3), Background = brush, VerticalAlignment = VerticalAlignment.Center }, new TextBlock { Text = word, FontSize = 12, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center } } });
        legend.Children.Add(new TextBlock { Text = "striped: the warning · pale: the rest after it", FontSize = 12, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(legend);
        var scroll = new ScrollViewer { Content = _timeline, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxHeight = 244 };
        var bottom = new Border { Background = Ui.Island, CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 7, 10, 4), Child = new StackPanel { Children = { line, scroll } } };
        SetRow(bottom, 2); SetColumnSpan(bottom, 3); Children.Add(bottom);

        _preview.Updated = Played;
        _preview.Shaped = (key, change) => Edit("pull " + key + Selected, () => change(Plan, Attack), key == "range" ? Redo.Nothing : Redo.Numbers);
        AddHandler(KeyDownEvent, Keys, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, (_, e) => { if (e.Key == Key.Enter) e.Handled = true; }, RoutingStrategies.Bubble);   // (Enter ends a number, not the window)
        window.Changed = () => State() != _start;
        DetachedFromVisualTree += (_, _) => { _asked++; _preview.Playing = false; };
        Fresh(Redo.Everything);
    }

    // ---------------------------------------------------------------- small makers
    internal static readonly (string Data, bool Stroked) s_copy = ("M9 9h11v11H9z M5 15H4V4h11v1", true), s_paste = ("M8 4h8v4H8z M8 6H5v15h14V6h-3", true), s_bin = ("M5 7h14 M9 7V4h6v3 M7 7l1 14h8l1-14", true),
        s_restart = ("M5 12a7 7 0 1 0 2.5-5.4 M8 3v4.5H3.5", true), s_step = ("M6 5l9 7-9 7z M16 5h3v14h-3z", false), s_pause = ("M7 5h3.5v14H7z M13.5 5H17v14h-3.5z", false), s_twice = ("M4 4h11v11H4z M19 9v10H9", true), s_power = ("M12 3v9 M7 6.5a7.5 7.5 0 1 0 10 0", true);
    private static Button Tool((string, bool) icon, string text, string name, string tip, Action click, params string[] classes)
    {
        var b = Ui.IconButton(icon, text, tip, click ?? (() => { }), classes); b.Name = name; b.FontSize = 13; b.MinHeight = 32; b.Padding = text == null ? new Thickness(7) : new Thickness(10, 6); return b;
    }
    private static Button Small(string text, string name, string tip, Action click)
    {
        var b = new Button { Content = text, Name = name, FontSize = 12.5, Padding = new Thickness(10, 4), CornerRadius = new CornerRadius(8) };
        if (tip != null) ToolTip.SetTip(b, tip);
        if (click != null) b.Click += (_, _) => click();
        return b;
    }
    private void Tell(string text, bool bad = false) { _told.Text = text ?? ""; _told.Foreground = bad ? Ui.Bad : Ui.Muted; ToolTip.SetTip(_told, string.IsNullOrEmpty(text) ? null : text); }

    // ---------------------------------------------------------------- changes, and the way back
    private enum Redo { Nothing, Numbers, Everything }   // (what is to be shown again: the picture only; the numbers too; all of it)
    private readonly List<(string State, int Selected, int Stage)> _before = new(), _after = new();
    private string _key; private DateTime _keyAt;

    private string State() => Plan.ToJson() + "\n" + string.Join(",", _setup.Numbers ?? new());

    /// <summary>A change. One that goes on (the same slider pulled, a name typed) is one step for Undo.</summary>
    private void Edit(string key, Action change, Redo show = Redo.Everything)
    {
        string was = State(); int selected = Selected, stage = Stage;
        change();
        if (State() == was) { if (show == Redo.Everything) Fresh(show); return; }
        if (key == null || key != _key || (DateTime.UtcNow - _keyAt).TotalSeconds > 1.5) { _before.Add((was, selected, stage)); if (_before.Count > 300) _before.RemoveAt(0); }
        _after.Clear(); (_key, _keyAt) = (key, DateTime.UtcNow);
        Fresh(show);
    }
    private void Put((string State, int Selected, int Stage) s)
    {
        int cut = s.State.LastIndexOf('\n');
        Plan = System.Text.Json.JsonSerializer.Deserialize<EnemyAttackPlan>(s.State[..cut], new System.Text.Json.JsonSerializerOptions { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } });
        if (_setup.Numbers != null) { var n = s.State[(cut + 1)..].Split(',').Select(int.Parse).ToList(); _setup.Numbers.Clear(); _setup.Numbers.AddRange(n); }
        (Selected, Stage) = (s.Selected, s.Stage); _key = null;
        Fresh(Redo.Everything);
    }
    internal void Undo() { if (_before.Count == 0) return; _after.Add((State(), Selected, Stage)); var s = _before[^1]; _before.RemoveAt(_before.Count - 1); Put(s); }
    internal void RedoAgain() { if (_after.Count == 0) return; _before.Add((State(), Selected, Stage)); var s = _after[^1]; _after.RemoveAt(_after.Count - 1); Put(s); }

    private void Keys(object sender, KeyEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control)) return;
        if (e.Key == Key.Z && !e.KeyModifiers.HasFlag(KeyModifiers.Shift)) { Undo(); e.Handled = true; }
        else if (e.Key == Key.Y || e.Key == Key.Z) { RedoAgain(); e.Handled = true; }
    }

    private void Fresh(Redo show)
    {
        var stages = Stages;
        Stage = Math.Clamp(Stage, 0, stages.Count - 1); Selected = Math.Clamp(Selected, 0, Plan.Phases.Count - 1);
        if (!stages[Stage].Plays(Attack)) { var row = AttackStages.In(Plan, stages[Stage]); if (row.Count > 0) Selected = row[0]; }
        if (_preview.Health > stages[Stage].To || _preview.Health <= stages[Stage].Above) _preview.Health = stages[Stage].To;
        _filling = true; if (_name.Text != Plan.Name) _name.Text = Plan.Name; _filling = false;
        _undo.IsEnabled = _before.Count > 0; _redo.IsEnabled = _after.Count > 0; _removeStage.IsEnabled = stages.Count > 1;
        if (show == Redo.Everything) BuildSettings(); else if (show == Redo.Numbers) foreach (var n in _numbers) n();
        string wrong = Plan.Problem();
        if (wrong == null) ShowFight(show == Redo.Everything);
        Ask();
        _timeline.InvalidateMeasure(); _timeline.InvalidateVisual();
    }

    private void ShowFight(bool restart)
    {
        var plan = Plan.Copy(); bool empty = AttackStages.In(Plan, Stages[Stage]).Count == 0;
        if (_only && !empty) plan = AttackPlanCheck.Alone(Plan, Attack);
        _preview.SetPlan(plan, empty ? null : Attack.Copy(), restart);
    }

    // ---------------------------------------------------------------- the picture's time
    /// <summary>What the picture plays now: the attack, its frame, the stage it is shown in.</summary>
    internal (int Phase, int Frame, int Stage)? PlayedAt
    {
        get
        {
            var sim = _preview.Simulation;
            if (sim == null || sim.SequenceDone || sim.Waiting || sim.Frame == 0) return null;
            int i = _only ? Selected : sim.PhaseIndex;
            if (i >= Plan.Phases.Count) return null;
            var stages = Stages;
            int s = stages.FindIndex(x => x.To >= Health && x.Above < Health);
            if (s < 0 || !stages[s].Plays(Plan.Phases[i])) s = stages.FindIndex(x => x.Plays(Plan.Phases[i]));
            return s < 0 ? null : (i, sim.PhaseFrame, s);
        }
    }
    internal void PlayOrPause() { _preview.Playing = !_preview.Playing; _preview.InvalidateVisual(); Played(); }
    internal void PlayOnly() { _onlyBox.IsChecked = true; _preview.Playing = true; Played(); }
    internal void TryHealth(double percent)
    {
        int s = Stages.FindIndex(x => x.To >= percent && x.Above < percent);
        _preview.Health = percent;
        if (s >= 0 && s != Stage) { Stage = s; Fresh(Redo.Everything); } else { _preview.InvalidateVisual(); _timeline.InvalidateVisual(); Played(); }
    }
    internal void SeekTo(int stage, int frame)
    {
        if (stage != Stage) ChooseStage(stage);
        _preview.Playing = false;
        if (_only) frame -= AttackStages.In(Plan, Stages[Stage]).TakeWhile(i => i != Selected).Where(i => !Plan.Phases[i].Off).Sum(i => Plan.Phases[i].Frames);
        _preview.Seek(Math.Max(0, frame));
    }

    // ---------------------------------------------------------------- what is chosen
    internal void Choose(int attack, int stage)
    {
        if (attack == Selected && stage == Stage) return;
        bool other = stage != Stage; (Selected, Stage) = (attack, stage); _key = null;
        if (other) _preview.Health = Stages[Stage].To;
        BuildSettings();
        if (_only || other) ShowFight(true); else _preview.Show(Attack.Copy());
        _removeStage.IsEnabled = Stages.Count > 1; _timeline.InvalidateVisual();
    }
    internal void ChooseStage(int stage)
    {
        var stages = Stages; stage = Math.Clamp(stage, 0, stages.Count - 1);
        if (stage == Stage) return;
        var row = AttackStages.In(Plan, stages[stage]);
        Choose(row.Contains(Selected) || row.Count == 0 ? Selected : row[0], stage);
    }
    internal void ChooseNext(int by)
    {
        var row = AttackStages.In(Plan, Stages[Stage]); int at = row.IndexOf(Selected);
        if (row.Count > 0) Choose(row[Math.Clamp(at + by, 0, row.Count - 1)], Stage);
    }

    // ---------------------------------------------------------------- what is done to a block
    private bool Room(int more = 1) { if (Plan.Phases.Count + more <= 32) return true; Tell("A plan holds 32 attacks: take one out first.", true); return false; }

    /// <summary>An attack put after the chosen one, in the chosen stage.</summary>
    internal void Add(EnemyAttackPhase attack)
    {
        if (!Room()) return;
        var stage = Stages[Stage]; var row = AttackStages.In(Plan, stage); int at = row.Count == 0 ? Plan.Phases.Count : (row.Contains(Selected) ? Selected : row[^1]) + 1;
        Edit(null, () => { var p = attack.Copy(); p.Off = false; AttackStages.Put(p, stage); Plan.Phases.Insert(at, p); Selected = at; });
        Tell($"“{attack.Name}” was added{(Stages.Count > 1 ? $" to stage {Stage + 1}" : "")}.");
    }
    internal void DuplicateChosen() { if (!Room()) return; Edit(null, () => { Plan.Phases.Insert(Selected + 1, Attack.Copy()); Selected++; }); }
    internal void RemoveChosen()
    {
        if (Plan.Phases.Count == 1) { Tell("A plan needs one attack. Put another one in first.", true); return; }
        string name = Attack.Name; var stage = Stages[Stage]; int of = Stages.Count;
        Edit(null, () =>
        {
            var row = AttackStages.In(Plan, stage); int at = row.IndexOf(Selected), next = at + 1 < row.Count ? row[at + 1] - 1 : at > 0 ? row[at - 1] : 0;
            Plan.Phases.RemoveAt(Selected); Selected = Math.Clamp(next, 0, Plan.Phases.Count - 1);
        });
        Tell(Stages.Count < of ? $"“{name}” was the last attack that began at that health: the stage is gone with it. Ctrl+Z brings both back." : $"“{name}” was taken out. Ctrl+Z brings it back.");
    }
    internal void SwitchChosen() => Edit(null, () => Attack.Off = !Attack.Off);
    internal void MoveChosen(int by)
    {
        var row = AttackStages.In(Plan, Stages[Stage]).Where(i => !Plan.Phases[i].Off).ToList(); int at = row.IndexOf(Selected);
        if (at < 0 || at + by < 0 || at + by >= row.Count) return;
        MoveBlock(Selected, Stage, at + by, false);
    }
    internal void MoveBlock(int attack, int stage, int place, bool copy)
    {
        if (copy && !Room()) return;
        var to = Stages[stage]; int of = Stages.Count;
        Edit(null, () =>
        {
            if (copy) { var p = Plan.Phases[attack].Copy(); AttackStages.Put(p, to); Plan.Phases.Add(p); attack = Plan.Phases.Count - 1; }
            Selected = AttackStages.Move(Plan, attack, to, place);
            Stage = Math.Max(0, AttackStages.Of(Plan).FindIndex(s => s.To >= to.To && s.Above < to.To));
        });
        if (Stages.Count < of) Tell("The stage it came from has no attack of its own left, so it is gone. Ctrl+Z brings it back.");
    }
    internal void SetLength(int attack, int part, int frames) => Edit($"length {attack} {part}", () =>
    {
        var p = Plan.Phases[attack];
        if (part == 0) p.Windup = Math.Clamp(frames, 0, 600); else if (part == 1 || p.Kind == AttackPhaseKind.Rest) p.Duration = Math.Clamp(frames, 1, 1800); else p.Recovery = Math.Clamp(frames, 0, 600);
    }, Redo.Numbers);
    internal void Lengthen(int by) { var p = Attack; SetLength(Selected, p.Kind == AttackPhaseKind.Rest ? 2 : 1, p.Duration + by); }
    internal void CopyChosen() { s_attack = Attack.Copy(); Tell($"“{s_attack.Name}” is copied. Ctrl+V puts it after the chosen attack, here or at another enemy."); }
    internal void PasteAttack() { if (s_attack != null) Add(s_attack); else Tell("No attack is copied yet.", true); }
    internal void MakeOwn()
    {
        var stage = Stages[Stage];
        Edit(null, () => { int at = AttackStages.MakeOwn(Plan, Selected, stage); if (at < 0) Tell("A plan holds 32 attacks: there is no room to part it.", true); else Selected = at; });
    }
    internal void BlockMenu(Control at)
    {
        var menu = new ContextMenu(); var p = Attack; bool any = AttackStages.In(Plan, Stages[Stage]).Count > 0;
        void Item(string text, string key, Action click, bool on = true) { var m = new MenuItem { Header = text, IsEnabled = on, InputGesture = key == null ? null : KeyGesture.Parse(key) }; m.Click += (_, _) => click(); menu.Items.Add(m); }
        if (any)
        {
            Item("Play only this attack", null, PlayOnly); Item(p.Off ? "Switch it on" : "Switch it off", "O", SwitchChosen);
            Item("Duplicate", "Ctrl+D", DuplicateChosen, Plan.Phases.Count < 32); Item("Copy", "Ctrl+C", CopyChosen);
        }
        Item("Paste", "Ctrl+V", PasteAttack, s_attack != null && Plan.Phases.Count < 32);
        if (!any) { menu.Open(at); return; }
        if (AttackStages.Shared(Plan, p) > 1) Item("Only in this stage from now on", null, MakeOwn);
        Item("Keep it in My attacks", null, KeepAttack);
        menu.Items.Add(new Separator()); Item("Take it out", "Delete", RemoveChosen, Plan.Phases.Count > 1);
        menu.Open(at);
    }

    // ---------------------------------------------------------------- stages
    internal int MoveBorder(int border, int to) { int now = border; Edit("border", () => now = AttackStages.MoveBorder(Plan, border, to), Redo.Numbers); return now; }
    private void StageMenu(Control at)
    {
        var s = Stages[Stage]; int middle = Math.Clamp((int)Math.Round((s.To + s.Above) / 10.0) * 5, s.Above + 1, Math.Max(s.Above + 1, s.To - 1));
        var menu = new MenuFlyout();
        void Item(string text, string name, bool same) { var m = new MenuItem { Header = text, Name = name }; m.Click += (_, _) => AddStage(middle, same); menu.Items.Add(m); }
        Item($"From {middle} % on, beginning with the same attacks", "AttackStageAddSame", true);
        Item($"From {middle} % on, beginning with none", "AttackStageAddEmpty", false);
        menu.ShowAt(at);
    }
    internal void AddStage(int at, bool same)
    {
        var s = Stages[Stage]; string why = null;
        Edit(null, () => { why = AttackStages.Cut(Plan, s, at, same); if (why != null) return; Stage++; var row = AttackStages.In(Plan, AttackStages.Of(Plan)[Stage]); if (row.Count > 0) Selected = row[0]; });
        Tell(why ?? $"Stage {Stage + 1} begins at {at} %. Drag the border in the health bar to move it, and change its attacks: the others stay as they are.", why != null);
    }
    private void RemoveStage()
    {
        var s = Stages[Stage]; string why = null;
        Edit(null, () => why = AttackStages.Remove(Plan, s));
        Tell(why ?? "The stage was taken out. Ctrl+Z brings it back.", why != null);
    }

    // ---------------------------------------------------------------- a plan from one enemy to another
    private async Task CopyPlan()
    {
        s_plan = Plan.Copy();
        try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } board) await board.SetTextAsync(Plan.ToJson()); } catch (Exception) { }   // (the editor keeps it anyway)
        Tell($"“{Plan.Name}” is copied. Open another enemy's plan and choose Paste plan.");
    }
    private async Task PastePlan()
    {
        EnemyAttackPlan plan = null;
        try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } board && await board.TryGetTextAsync() is { } text && text.TrimStart().StartsWith('{') && EnemyAttackPlan.Read(text, out var read, out _)) plan = read; } catch (Exception) { }
        plan ??= s_plan?.Copy();
        if (plan == null) { Tell("No plan is copied yet.", true); return; }
        UsePlan(plan);
    }
    /// <summary>Another plan in place of this one; its name too.</summary>
    internal void UsePlan(EnemyAttackPlan plan)
    {
        Edit(null, () => { Plan = plan.Copy(); Selected = Stage = 0; });
        Tell($"“{plan.Name}” is here now. Ctrl+Z brings the one before it back.");
    }
    /// <summary>The attacks of a plan put behind this one's, in the chosen stage.</summary>
    internal void AddPlan(EnemyAttackPlan plan)
    {
        if (!Room(plan.Phases.Count)) return;
        var stage = Stages[Stage];
        Edit(null, () =>
        {
            int first = Plan.Phases.Count;
            bool ownStages = Stages.Count == 1 && AttackStages.Of(plan).Count > 1;   // (a plan with stages brings them along into one that has none)
            foreach (var p in plan.Phases.Select(p => p.Copy())) { if (!ownStages) AttackStages.Put(p, stage); Plan.Phases.Add(p); }
            Selected = first;
        });
        Tell($"The attacks of “{plan.Name}” were put behind the others.");
    }

    // ---------------------------------------------------------------- the game itself
    internal Task PendingTry { get; private set; }
    private async Task TryNow(Button go)
    {
        if (Plan.Problem() is { } wrong) { Tell(wrong, true); return; }
        go.IsEnabled = false; Tell("Starting the game…");
        try { Tell(await _setup.Try(Plan.Copy(), _window) ?? "The game is on: this enemy, this plan. Beaten, it comes back."); }
        catch (Exception e) { Tell("The game could not be started. " + e.Message, true); }
        finally { go.IsEnabled = true; }
    }
}
