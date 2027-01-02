using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

// The database's tab "Attacks": how an enemy attacks and moves, and the plans the project shares.
public sealed partial class DatabaseWindow
{
    internal Action<EventWindow> TestAttackPlanner;
    /// <summary>Plays an enemy (type, variant) with these attacks in the game; null: the game is starting, else why not.</summary>
    internal Func<int, int, EnemyCombatSettings, Task<string>> TryEnemy;
    private string _combatLibrarySelection;
    private bool _sharedPlansOpen;

    private List<string> PatternUsers(string id)
    {
        var uses = _sprites.All.Concat(_sprites.Variants).Where(s => s.Combat?.PatternId == id).Select(s => s.Name).ToList();
        foreach (var ev in _book?.Events ?? new())
            for (int i = 0; i < ev.Pages.Count; i++)
                if (ev.Pages[i].Combat?.PatternId == id) uses.Add($"event {ev.Name}, page {i + 1}");
        return uses;
    }

    private Control EnemyAttacksPage(SpriteEntry sprite)
    {
        Action updateUsage = null;
        var inherited = _sprites.All.FirstOrDefault(s => s.Id == sprite.Id);
        List<(string, EnemyAttackPlan)> Others() => MainWindow.ProjectPlans(_sprites, _book, s => s == sprite);
        Func<EnemyCombatSettings, Task<string>> play = TryEnemy == null ? null : combat => TryEnemy(sprite.Id, sprite.Variant, combat);
        AttackPlannerSetup Planner(string id = null) => new()
        {
            Type = sprite.Id, Colors = sprite.Colors, Health = sprite.Health, EnemyName = sprite.Name, Others = Others,
            Try = play == null ? null : (plan, _) => { var c = (sprite.Combat ?? (sprite.Variant > 0 ? inherited?.Combat : null))?.Copy() ?? new(); c.Plan = plan; c.PatternId = ""; return play(c); },
        };
        void Done() { SprMark(); Checkpoint(); BuildDetail(); }
        async Task EditShared(string id)
        {
            if (id == null || !_sprites.AttackPatterns.TryGetValue(id, out var plan) || plan == null) return;
            int users = PatternUsers(id).Count;
            if (await EnemyAttackPlanDialog.Edit(this, plan, Planner(), TestAttackPlanner, $"A shared plan: OK changes it for {(users == 1 ? "the one enemy or event" : $"all {users} enemies and events")} that {(users == 1 ? "uses" : "use")} it.") is not { } made) return;
            _sprites.AttackPatterns[id] = made; Done();
        }
        var editor = new EnemyCombatSettingsEditor(new()
        {
            Owner = this, Model = _sprites, Get = () => sprite.Combat, Set = value => sprite.Combat = value, Inherited = () => sprite.Variant > 0 ? inherited?.Combat : null,
            InheritLabel = sprite.Variant > 0 ? $"As {inherited?.Name ?? "the enemy it is made from"} has them" : "As the game made it", OwnLabel = "A plan of its own",
            Changed = () => { SprMark(); Checkpoint(); updateUsage?.Invoke(); }, Test = TestAttackPlanner, Type = sprite.Id, Colors = sprite.Colors, Health = sprite.Health, EnemyName = sprite.Name,
            Try = play, Others = Others, EditShared = EditShared,
        });
        var page = new StackPanel { Spacing = 12 };
        var library = new StackPanel { Spacing = 8 };
        var keys = _sprites.AttackPatterns.Keys.OrderBy(id => _sprites.AttackPatterns[id]?.Name).ToList();
        if (!keys.Contains(_combatLibrarySelection ?? "")) _combatLibrarySelection = keys.Contains(sprite.Combat?.PatternId ?? "") ? sprite.Combat?.PatternId : keys.FirstOrDefault();
        var pick = new ComboBox { Name = "EnemyPatternLibrary", ItemsSource = keys.Select(id => _sprites.AttackPatterns[id]?.Name ?? "A plan that cannot be read").ToArray(),
            SelectedIndex = keys.IndexOf(_combatLibrarySelection ?? ""), HorizontalAlignment = HorizontalAlignment.Stretch, IsVisible = keys.Count > 0 };
        library.Children.Add(pick);
        var usage = EventWindow.Note(""); library.Children.Add(usage);
        var actions = new WrapPanel();
        Button Button(string name, string text, Action action) { var b = EnemyCombatSettingsEditor.Action(name, text, action); actions.Children.Add(b); return b; }
        async Task AddPattern(bool duplicate)
        {
            var plan = duplicate && _combatLibrarySelection != null && _sprites.AttackPatterns.TryGetValue(_combatLibrarySelection, out var found) ? found?.Copy() : AttackGallery.Beginning(sprite.Name, sprite.Id);
            if (plan == null) return;
            if (duplicate) plan.Name += " copy";
            if (await EnemyAttackPlanDialog.Edit(this, plan, Planner(), TestAttackPlanner, "OK makes a new shared plan and gives it to this enemy.") is not { } made) return;
            string id = Guid.NewGuid().ToString("N");
            _sprites.AttackPatterns[id] = made; _combatLibrarySelection = id;
            var next = (sprite.Combat ?? (sprite.Variant > 0 ? inherited?.Combat : null))?.Copy() ?? new();
            next.Plan = null; next.PatternId = id; sprite.Combat = next; Done();
        }
        Button("EnemyPatternNew", "New shared plan…", async () => await AddPattern(false));
        var edit = Button("EnemyPatternEdit", "Change it…", async () => await EditShared(_combatLibrarySelection));
        var duplicate = Button("EnemyPatternDuplicate", "Make a copy…", async () => await AddPattern(true));
        var assign = Button("EnemyPatternAssign", $"Give it to {sprite.Name}", () =>
        {
            if (_combatLibrarySelection == null) return;
            var next = (sprite.Combat ?? (sprite.Variant > 0 ? inherited?.Combat : null))?.Copy() ?? new();
            next.PatternId = _combatLibrarySelection; next.Plan = null; sprite.Combat = next; Done();
        });
        var delete = Button("EnemyPatternDelete", "Delete it", () =>
        {
            if (_combatLibrarySelection == null || PatternUsers(_combatLibrarySelection).Count > 0) return;
            _sprites.AttackPatterns.Remove(_combatLibrarySelection); _combatLibrarySelection = null; Done();
        });
        updateUsage = () =>
        {
            bool selected = _combatLibrarySelection != null && _sprites.AttackPatterns.ContainsKey(_combatLibrarySelection);
            var users = selected ? PatternUsers(_combatLibrarySelection) : new();
            edit.IsVisible = duplicate.IsVisible = assign.IsVisible = delete.IsVisible = selected;
            assign.IsEnabled = selected && sprite.Combat?.PatternId != _combatLibrarySelection;
            delete.IsEnabled = selected && users.Count == 0; ToolTip.SetTip(delete, users.Count == 0 ? null : "Somebody uses it.");
            usage.Text = !selected ? "A plan that several enemies share: change it once, and all of them fight that way." : users.Count == 0 ? "Nobody uses it yet."
                : $"Used by {string.Join(", ", users.Take(6))}" + (users.Count > 6 ? $" and {users.Count - 6} more" : "");
        };
        pick.SelectionChanged += (_, _) => { _combatLibrarySelection = pick.SelectedIndex >= 0 ? keys[pick.SelectedIndex] : null; updateUsage(); };
        updateUsage(); library.Children.Add(actions);
        page.Children.Add(DetailCard("Its attacks", sprite.Variant > 0 ? "wherever this enemy is put" : $"every {sprite.Name} on every map, unless an event says otherwise", editor));
        var shared = new Expander { Name = "EnemySharedPlans", Header = keys.Count == 0 ? "Shared plans" : $"Shared plans ({keys.Count})", Content = library, IsExpanded = _sharedPlansOpen, HorizontalAlignment = HorizontalAlignment.Stretch };
        shared.PropertyChanged += (_, e) => { if (e.Property == Expander.IsExpandedProperty) _sharedPlansOpen = shared.IsExpanded; };
        page.Children.Add(shared);
        if (sprite.Variant > 0) page.Children.Add(EnemyBehaviorDonor(sprite, () => { }));
        return page;
    }
}
