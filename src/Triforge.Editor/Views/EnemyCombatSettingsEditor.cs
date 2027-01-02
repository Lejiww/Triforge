using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// How an enemy fights, for its type, its variant or one place of a map: its attacks first, as they look, with the way into the planner; then how it
/// moves. Each says where it comes from and can be its own.
/// </summary>
internal sealed class EnemyCombatSettingsEditor : StackPanel
{
    /// <summary>What it is made for, and the ways out of it.</summary>
    internal sealed class Setup
    {
        internal Window Owner;
        internal GameSprites Model;
        internal Func<EnemyCombatSettings> Get, Inherited;
        internal Action<EnemyCombatSettings> Set;
        /// <summary>The choice "nothing of its own", and "a plan of its own", in this place's words.</summary>
        internal string InheritLabel, OwnLabel;
        internal Action Changed;
        internal Action<EventWindow> Test;
        internal int Type = (int)SpriteId.GreenSwordSoldier, Health;
        internal int[] Colors;
        internal string EnemyName;
        internal Func<EnemyCombatSettings, Task<string>> Try;
        internal Func<List<(string, EnemyAttackPlan)>> Others;
        /// <summary>Opens the shared plan itself; null: not from here.</summary>
        internal Func<string, Task> EditShared;
    }

    private readonly Setup _for;
    private readonly StackPanel _patterns = new() { Spacing = 10 };
    private readonly AttackArtBook _art;
    private readonly TextBlock _told = new() { Name = "EnemyCombatNote", FontSize = 12.5, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, IsVisible = false };

    internal EnemyCombatSettingsEditor(Setup setup)
    {
        _for = setup; _art = new AttackArtBook(setup.Type, setup.Colors);
        Name = "EnemyCombatSettings"; Spacing = 10; Refresh();
    }

    /// <summary>A plan in a few words: "3 attacks in 2 stages, a round lasts 4 s".</summary>
    internal static string InWords(EnemyAttackPlan plan)
    {
        int on = plan.Phases.Count(p => !p.Off && p.Kind is AttackPhaseKind.Melee or AttackPhaseKind.Projectiles && !p.Off), stages = AttackStages.Of(plan).Count;
        var first = AttackStages.In(plan, AttackStages.Of(plan)[0]).Where(i => !plan.Phases[i].Off).Sum(i => plan.Phases[i].Frames);
        return (on == 0 ? "no attack that hurts" : on == 1 ? "1 attack" : $"{on} attacks") + (stages > 1 ? $" in {stages} stages" : "") + $", a round lasts {AttackPlanCheck.Seconds(first)}";
    }

    internal static string Summary(EnemyCombatSettings value, IReadOnlyDictionary<string, EnemyAttackPlan> patterns)
    {
        if (value == null) return "As the game made it";
        if (value.Problem(patterns) is { } error) return error;
        var plan = value.Resolve(patterns);
        string moves = plan?.ControlsActor == true ? "stands still but for its plan" : value.Tactic == 0 ? "moves as the game made it" : "moves: " + Tactics[Math.Clamp(value.Tactic, 0, Tactics.Length - 1)].ToLowerInvariant();
        return (plan == null ? "No attack plan" : $"{plan.Name} ({(value.Plan != null ? "its own plan" : "a shared plan")}): {InWords(plan)}") + " · " + moves;
    }

    private EnemyCombatSettings Effective() => (_for.Get() ?? _for.Inherited())?.Copy() ?? new();
    private void Change(EnemyCombatSettings value, bool refresh = true)
    {
        _for.Set(value);
        if (refresh) Refresh(); else RefreshPatterns();
        _for.Changed?.Invoke();
    }
    private static Control Field(string text, Control control) => new StackPanel { Spacing = 4, MaxWidth = 620, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 420, Children = { EventWindow.Note(text), control } };
    internal static Button Action(string name, string text, Action action, bool gold = false)
    {
        var button = new Button { Name = name, Content = text, Margin = new Thickness(0, 0, 6, 4) };
        if (gold) button.Classes.Add("gold");
        if (action != null) button.Click += (_, _) => action(); return button;
    }

    private void RefreshPatterns()
    {
        _patterns.Children.Clear();
        var value = _for.Get(); var plans = _for.Model.AttackPatterns;
        int mode = value == null ? 0 : value.Plan != null ? 3 : !string.IsNullOrEmpty(value.PatternId) ? 2 : 1;
        var plan = Effective().Resolve(plans);

        // what it does now, as it looks
        var now = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        now.Children.Add(new TextBlock { Name = "EnemyCombatPlanName", Text = plan?.Name ?? "No attack plan yet", Classes = { "title" }, FontSize = 16, TextWrapping = TextWrapping.Wrap });
        now.Children.Add(new TextBlock { Name = "EnemyCombatSummary", FontSize = 13, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, Text = plan == null ? "It fights as the game made it. With a plan it can slash, shoot, rush and change as its health falls." : InWords(plan) + (mode == 0 ? ". It comes with this enemy." : mode == 2 ? ". Shared with others." : ".") });
        var buttons = new WrapPanel();
        buttons.Children.Add(Action("EnemyCombatCustomize", plan == null ? "Give it attacks…" : mode == 3 ? "Change its attacks…" : "Change them for this one only…", async () =>
        {
            var draft = Effective();
            if (await EnemyAttackPlanDialog.Edit(_for.Owner, draft.Resolve(plans), Planner(), _for.Test,
                mode is 0 or 2 && plan != null ? "OK makes a plan of its own from it. The one it comes from stays as it is." : null) is not { } edited) return;
            draft.Plan = edited; draft.PatternId = ""; Change(draft);
        }, gold: true));
        if (mode == 2 && plan != null && _for.EditShared != null) buttons.Children.Add(Action("EnemyCombatEditShared", "Change the shared plan…", async () => await _for.EditShared(value.PatternId)));
        if (_for.Try != null)
        {
            var go = Action("EnemyCombatTry", "Try it in the game", null); 
            go.Click += async (_, _) => await (PendingTry = Try(go));
            ToolTip.SetTip(go, "Starts the game with this enemy alone in front of Link. Nothing is saved."); buttons.Children.Add(go);
        }
        now.Children.Add(buttons); now.Children.Add(Detached(_told));
        var top = new DockPanel();
        if (plan != null && plan.Problem() == null)
        {
            var shown = plan.Copy(); shown.Range = 0; shown.Loops = 0;
            var picture = new Border { CornerRadius = new CornerRadius(10), ClipToBounds = true, Width = 196, Height = 140, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Top, Child = new AttackThumb(shown, _art) { Name = "EnemyCombatPicture", Width = 196, Height = 140 } };
            DockPanel.SetDock(picture, Dock.Left); top.Children.Add(picture);
        }
        top.Children.Add(now); _patterns.Children.Add(top);

        // where it comes from
        var modes = new ComboBox
        {
            Name = "EnemyCombatSource", HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new[] { new ComboBoxItem { Content = _for.InheritLabel }, new ComboBoxItem { Content = "No plan: it attacks only as the game made it" },
                new ComboBoxItem { Content = "A shared plan of this project", IsEnabled = plans.Count > 0 }, new ComboBoxItem { Content = _for.OwnLabel } }, SelectedIndex = mode
        };
        modes.SelectionChanged += (_, _) =>
        {
            if (modes.SelectedIndex < 0) return;
            var next = Effective();
            switch (modes.SelectedIndex)
            {
                case 0: Change(null); return;
                case 1: next.PatternId = ""; next.Plan = null; break;
                case 2:
                    next.PatternId = plans.ContainsKey(next.PatternId ?? "") ? next.PatternId : plans.Keys.FirstOrDefault() ?? "";
                    next.Plan = null; break;
                case 3: next.Plan = (next.Resolve(plans) ?? AttackGallery.Beginning(_for.EnemyName, _for.Type)).Copy(); next.PatternId = ""; break;
            }
            Change(next);
        };
        _patterns.Children.Add(Field("Where its attacks come from", modes));
        if (mode == 2)
        {
            var keys = plans.Keys.OrderBy(id => plans[id]?.Name).ToList();
            if (!keys.Contains(value.PatternId)) keys.Insert(0, value.PatternId);
            var pick = new ComboBox { Name = "EnemySharedPattern", HorizontalAlignment = HorizontalAlignment.Stretch,
                ItemsSource = keys.Select(id => plans.TryGetValue(id, out var p) ? p?.Name ?? "A plan that cannot be read" : "A plan that is gone").ToArray(), SelectedIndex = keys.IndexOf(value.PatternId) };
            pick.SelectionChanged += (_, _) => { if (pick.SelectedIndex >= 0) { var next = Effective(); next.PatternId = keys[pick.SelectedIndex]; next.Plan = null; Change(next); } };
            _patterns.Children.Add(Field("Which shared plan", pick));
        }
    }
    private static Control Detached(Control c) { (c.Parent as Panel)?.Children.Remove(c); return c; }

    private AttackPlannerSetup Planner() => new()
    {
        Type = _for.Type, Colors = _for.Colors, Health = _for.Health, EnemyName = _for.EnemyName, Others = _for.Others,
        Try = _for.Try == null ? null : (plan, _) => { var c = Effective(); c.Plan = plan; c.PatternId = ""; return _for.Try(c); },
    };
    internal Task PendingTry { get; private set; }
    private async Task Try(Button go)
    {
        go.IsEnabled = false; _told.IsVisible = true; _told.Text = "Starting the game…";
        try { _told.Text = await _for.Try(Effective()) ?? "The game is on: this enemy, alone in front of Link."; }
        catch (Exception e) { _told.Text = "The game could not be started. " + e.Message; }
        finally { go.IsEnabled = true; }
    }

    // (the ids are the API's: EventCombat.Tactics)
    internal static readonly string[] Tactics = { "As the game made it", "Runs straight at Link", "Comes from his side", "Circles around him", "Keeps its distance", "Keeps its distance, in line with him", "Runs away", "Hides behind something", "Stands still", "Stands and looks around", "Wanders about its place", "Finds a way around walls to him" };
    private static readonly string[] s_tacticWords =
    {
        "Its own steps, pictures and attacks.", "The quickest way to him.", "Goes around to his side or his back.", "Stays at the distance set below and goes around him.",
        "Steps back when he is nearer than the distance, comes when he is farther.", "As above, and lines up with him: for enemies that shoot only up, down, left and right.", "Until it is as far away as set below.",
        "Looks for a place near it from which he cannot see it.", "It can still attack.", "It can still attack.", "Not farther from where it began than set below.", "Around walls, pits and water, as far as set below.",
    };

    internal void Refresh()
    {
        Children.Clear();
        RefreshPatterns();
        Children.Add(_patterns);
        var value = _for.Get(); var effective = Effective(); var plans = _for.Model.AttackPatterns; var plan = effective.Resolve(plans);
        Children.Add(EventWindow.Head("How it moves"));
        var ai = new ComboBox { Name = "EnemyCombatTactic", ItemsSource = Tactics, SelectedIndex = effective.Tactic, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 420 };
        ai.SelectionChanged += (_, _) => { if (ai.SelectedIndex >= 0) { var next = Effective(); next.Tactic = ai.SelectedIndex; Change(next); } };
        Children.Add(ai);
        Children.Add(EventWindow.Note(s_tacticWords[Math.Clamp(effective.Tactic, 0, s_tacticWords.Length - 1)]));
        if (effective.Tactic != 0)
        {
            void Number(string name, string label, string tip, int number, int min, int max, int usual, AttackUnit unit, Action<EnemyCombatSettings, int> set) =>
                Children.Add(new AttackNumber(label, name, tip, number, min, max, usual, unit, n => { var next = Effective(); set(next, n); Change(next, false); }) { Width = 420, HorizontalAlignment = HorizontalAlignment.Left });
            Number("EnemyCombatSpeed", "Speed", "Link walks 5.6 tiles in a second", effective.Speed, 1, 127, 64, AttackUnit.Speed, (p, n) => p.Speed = n);
            Number("EnemyCombatDistance", "Distance", "What it is for stands above", effective.Distance, 16, 2048, 320, AttackUnit.Length, (p, n) => p.Distance = n);
            if (effective.Tactic < 8) Number("EnemyCombatSight", "Sees Link", "From how far it notices him; any: from everywhere", effective.Sight, 0, 4096, 480, AttackUnit.Distance, (p, n) => p.Sight = n);
        }
        if (plan?.ControlsActor == true)
        {
            bool lunges = plan.Phases.Any(p => p.Kind == AttackPhaseKind.Melee && p.Melee == MeleePattern.Lunge);
            Children.Add(EventWindow.Note($"“{plan.Name}” holds the enemy in place: while it is played, it moves only as the plan says."));
            var native = Action("EnemyCombatKeepNativeMovement", "Let it walk while it attacks", () =>
            {
                var next = Effective();
                if (next.Resolve(plans) is { ControlsActor: true } held) { next.Plan = held.Copy(); next.Plan.ControlsActor = false; next.PatternId = ""; }
                Change(next);
            });
            native.IsEnabled = !lunges;
            ToolTip.SetTip(native, lunges ? "Its plan has a lunge, and for that the plan must move it." : "As “The enemy stops its own moves” in the planner, switched off. A shared plan becomes this enemy's own; the others keep theirs.");
            Children.Add(native);
        }
        if (value?.Problem(plans) is { } error) Children.Add(new TextBlock { Text = error, Foreground = Ui.Bad, TextWrapping = TextWrapping.Wrap });
    }
}
