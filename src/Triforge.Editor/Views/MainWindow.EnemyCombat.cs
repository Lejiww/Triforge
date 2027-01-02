using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal Action<EventWindow> TestEnemyCombatWindow, TestEnemyPatternWindow;
    /// <summary>The attacks and plans the maker keeps: in a file beside the editor's settings.</summary>
    internal static void UseOwnAttacks() => OwnAttacks.File = Path.Combine(Path.GetDirectoryName(SettingsFile), "editor-attacks.json");
    private static bool LegacyEnemySetup(EventCommand c) => c.Op == "enemyai" && string.IsNullOrEmpty(c.T)
        && c.N?.SequenceEqual(new[] { EventCombat.ThisEvent, 0, 16, 96, 256 }) == true;
    private Task<GameSprites> _combatModelLoading;
    private string _combatModelPath;

    private async Task<GameSprites> CombatModel()
    {
        if (_sprites != null) return _sprites;
        string path = _data.DataPath;
        if (_combatModelLoading == null || _combatModelPath != path) { _combatModelPath = path; _combatModelLoading = GameSprites.Load(path); }
        var task = _combatModelLoading;
        var model = await task;
        if (_data.DataPath == path) _sprites ??= model;
        if (_combatModelLoading == task) _combatModelLoading = null;
        return model;
    }

    private Control EventEnemyCombatCard(EventWindow owner, EventPage page)
    {
        if (page.Sprite < 0 || page.Sprite >= SpriteCatalog.Types.Length || SpriteCatalog.Types[page.Sprite].Kind is not (ActorKind.Enemy or ActorKind.Boss)) return new Panel();
        var summary = EventWindow.Note(page.GameBehavior ? "…" : "It only stands there: this page does not let it fight.");
        summary.Name = "EventEnemyCombatSummary";
        var button = EventWindow.Action("How it fights here…", async () => await EditEventEnemyCombat(owner, page), "As this enemy always does, by a shared plan, or by attacks for this place alone.");
        button.Name = "EventEnemyCombat";
        var content = new StackPanel { Spacing = 8, Children = { summary, button } };
        if (page.Commands.Any(c => c.Op is "enemyai" or "enemybehavior" or "enemyplan" or "enemyplanstop" or "enemypattern" or "enemyshoot" or "enemyreset"))
            content.Children.Add(EventWindow.Note("Commands of this page change how it fights too, when they run."));
        async Task Describe()
        {
            try
            {
                var model = await CombatModel();
                string source = page.Combat == null ? "as in the database" : "its own here";
                var variant = model.Variants.FirstOrDefault(v => v.Variant == page.EnemyVariant && v.Id == page.Sprite);
                string enemy = variant?.Name ?? model.All.FirstOrDefault(s => s.Id == page.Sprite)?.Name ?? "Enemy";
                summary.Text = !page.GameBehavior ? "It only stands there: this page does not let it fight."
                    : $"{enemy}, {source}:\n{EnemyCombatSettingsEditor.Summary(page.Combat ?? model.CombatDefault(page.Sprite, page.EnemyVariant), model.AttackPatterns)}";
            }
            catch (Exception error) { summary.Text = "The enemy's settings could not be read: " + error.Message; }
        }
        _ = Describe();
        return Box("How it fights", content);
    }

    private async Task EditEventEnemyCombat(EventWindow owner, EventPage page)
    {
        var model = await CombatModel();
        var draft = page.Combat?.Copy();
        int variantId = page.EnemyVariant;
        bool enabled = page.GameBehavior;
        var options = new List<(int Id, string Name)> { (0, model.All.FirstOrDefault(s => s.Id == page.Sprite)?.Name ?? page.Sprite.ToString()) };
        options.AddRange(model.Variants.Where(v => v.Id == page.Sprite).Select(v => (v.Variant, v.Name)));
        if (!options.Any(v => v.Id == variantId)) options.Add((variantId, "An enemy that is gone"));
        var window = new EventWindow("How it fights here", "Only this event, while this page is on. The enemy in the database stays as it is.", win =>
        {
            var panel = new StackPanel { Spacing = 14, Margin = new Thickness(18, 4, 18, 12) };
            var active = new CheckBox { Name = "EventEnemyCombatEnabled", Content = "It lives and fights, as an enemy of the game", IsChecked = enabled };
            panel.Children.Add(active);
            var variant = win.Choice(options.Select(v => (v.Id, v.Name)), variantId, n => { variantId = n; win.Rebuild(); }); variant.Name = "EventEnemyDefinition";
            panel.Children.Add(EventWindow.Row("Which one", variant));
            var enemy = model.Variants.FirstOrDefault(v => v.Id == page.Sprite && v.Variant == variantId) ?? model.All.FirstOrDefault(v => v.Id == page.Sprite);
            var settings = new EnemyCombatSettingsEditor(new()
            {
                Owner = win, Model = model, Get = () => draft, Set = value => draft = value, Inherited = () => model.CombatDefault(page.Sprite, variantId),
                InheritLabel = "As this enemy has them in the database", OwnLabel = "A plan for this place alone", Test = TestEnemyPatternWindow,
                Type = page.Sprite, Colors = enemy?.Colors, Health = enemy?.Health ?? 0, EnemyName = enemy?.Name,
                Try = combat => TryEnemy(page.Sprite, variantId, combat), Others = () => ProjectPlans(model, _book),
            }) { IsEnabled = enabled };
            active.IsCheckedChanged += (_, _) => { enabled = active.IsChecked == true; settings.IsEnabled = enabled; };
            panel.Children.Add(settings);
            if (page.Commands.Any(LegacyEnemySetup)) panel.Children.Add(EventWindow.Note("OK puts these settings in place of the old command “Set enemy tactics” of this page. Its other commands stay."));
            win.OkCheck = () => !enabled ? null : variantId > 0 && !model.Variants.Any(v => v.Variant == variantId && v.Id == page.Sprite)
                ? "Choose an enemy that is there." : draft?.Problem(model.AttackPatterns);
            return new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        }) { Width = 900, Height = 800, MinWidth = 760 };
        if (TestEnemyCombatWindow != null) TestEnemyCombatWindow(window); else await window.ShowDialog(owner);
        if (!window.Ok) return;
        page.GameBehavior = enabled; page.EnemyVariant = variantId; page.Combat = draft?.Copy();
        if (enabled) page.Commands.RemoveAll(LegacyEnemySetup);
        owner.Rebuild();
    }
}
