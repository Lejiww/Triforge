using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EnemyCombatLibraryTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException("Enemy combat library: " + name); log($"PASS Enemy combat library {++count:00}: {name}"); }
        void Settle() { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(80)); }
        T FindControl<T>(Control root, string name) where T : Control => root.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.IsEffectivelyVisible);
        void Press(Control root, string name) { FindControl<Button>(root, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        if (w.SpritesModel == null)
        {
            w.TestDatabaseWindow = win => win.Accept(); Pump(w.EditDatabase()); w.TestDatabaseWindow = null;
        }
        var model = w.SpritesModel; var snapshot = model.Snapshot();
        string pattern = null; int variant = 0, eventId = 0;
        var original = model.All.Single(s => s.Id == (int)EnemyId.Octorok);
        int health = original.Health; var colors = original.Colors?.ToArray();
        void Planner(EventWindow win, string name, bool accept = true)
        {
            win.Show(); Settle();
            FindControl<TextBox>(win, "AttackPlanName").Text = name; Settle();
            Check(!win.GetVisualDescendants().OfType<CheckBox>().Any(c => c.Name == "AttackPlanWait"), "definition planner omits event-target and wait controls");
            if (accept) Check(win.TestOk() == null, "pattern saves from the visual editor"); else win.TestCancel();
        }
        try
        {
            w.TestDatabaseWindow = win =>
            {
                win.Show(); Settle(); win.ShowCategory("Enemies"); Pump(win.ChooseSprite(original)); Settle();
                Check(FindControl<Avalonia.Controls.Primitives.ToggleButton>(win, "EnemyAttacksTab") != null, "base enemy has a visible Attacks tab");
                win.TestDetailTab("Attacks"); Settle();
                FindControl<Expander>(win, "EnemySharedPlans").IsExpanded = true; Settle();   // (the reusable plans lie folded under the enemy's own)
                win.TestAttackPlanner = dialog => Planner(dialog, "Shared spiral");
                Press(win, "EnemyPatternNew");
                pattern = original.Combat?.PatternId;
                Check(pattern != null && model.AttackPatterns[pattern].Name == "Shared spiral", "database creates a reusable pattern and assigns the enemy default");
                Check(original.Health == health && (colors == null ? original.Colors == null : colors.SequenceEqual(original.Colors)), "attack authoring preserves stats and palette");
                FindControl<ComboBox>(win, "EnemyCombatTactic").SelectedIndex = 4; Settle();
                Check(original.Combat.Tactic == 4, "AI tactics are directly editable beside the assigned pattern");
                var copy = model.Duplicate(original); variant = copy.Variant; win.Checkpoint();
                Pump(win.ChooseSprite(copy)); win.TestDetailTab("Attacks"); Settle();
                Check(FindControl<Avalonia.Controls.Primitives.ToggleButton>(win, "EnemyAttacksTab") != null, "Enemy Studio variants have the same Attacks tab");
                FindControl<ComboBox>(win, "EnemyCombatSource").SelectedIndex = 0; Settle();
                Check(copy.Combat == null && model.CombatDefault(copy.Id, variant)?.PatternId == pattern, "variant inherits the base enemy default explicitly");
                var speed = FindControl<NumericUpDown>(win, "EnemyCombatSpeed");
                speed.Value = 24; Settle();
                Check(copy.Combat?.Speed == 24 && original.Combat.Speed == 16 && FindControl<ComboBox>(win, "EnemyCombatSource").SelectedIndex == 2,
                    "editing inherited AI values immediately shows the new local assignment");
                Check(ReferenceEquals(speed, FindControl<NumericUpDown>(win, "EnemyCombatSpeed")) && FindControl<ComboBox>(win, "EnemySharedPattern") != null,
                    "numeric edits keep the active input intact while revealing its pattern assignment");
                FindControl<ComboBox>(win, "EnemyCombatSource").SelectedIndex = 0; Settle();
                win.TestAttackPlanner = dialog => Planner(dialog, "Shared spiral renamed");
                Press(win, "EnemyPatternEdit");
                Check(original.Combat.PatternId == pattern && model.CombatDefault(copy.Id, variant).Resolve(model.AttackPatterns).Name == "Shared spiral renamed", "renaming a shared pattern keeps stable references and updates inherited users");
                Check(!FindControl<Button>(win, "EnemyPatternDelete").IsEnabled, "a referenced pattern cannot be deleted");
                win.TestAttackPlanner = dialog => Planner(dialog, "Discard this edit", false);
                Press(win, "EnemyPatternEdit");
                Check(model.AttackPatterns[pattern].Name == "Shared spiral renamed", "Cancel leaves a shared pattern unchanged");
                win.TestAttackPlanner = dialog => Planner(dialog, "Variant only");
                // Rebuild to pass the new test hook to the shared settings control.
                win.TestDetailTab("Attacks"); Settle();
                Press(win, "EnemyCombatCustomize");
                Check(model.Variants.Single(v => v.Variant == variant).Combat?.Plan?.Name == "Variant only" && model.AttackPatterns[pattern].Name == "Shared spiral renamed", "a local variant pattern does not change the reusable source");
                Pump(win.Undo()); Settle();
                Check(model.Variants.Single(v => v.Variant == variant).Combat == null, "Undo restores inheritance");
                Pump(win.Redo()); Settle();
                Check(model.Variants.Single(v => v.Variant == variant).Combat?.Plan?.Name == "Variant only", "Redo restores the isolated local pattern");
                Pump(win.ChooseSprite(original)); win.TestDetailTab("Attacks"); Settle();
                Snap(win, Path.Combine(folder, "database-attacks-ai.png"));
                win.Accept();
            };
            Pump(w.EditDatabase()); w.TestDatabaseWindow = null;
            var map = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
            Pump(w.Open(map)); Pump(w.EnterMapEvents());
            w.TestBook(book =>
            {
                eventId = book.NewEventId();
                book.Events.Add(new ScriptEvent { Id = eventId, Name = "Library encounter", Map = w.EmptyProject ? EventBook.FieldKey(1) : EventBook.MapKey(false, 0x2c), X = 17, Y = 24,
                    Pages = new() { new() { Sprite = (int)EnemyId.Octorok, GameBehavior = true, Trigger = EventTrigger.Enter,
                        Commands = new() { new("enemyai", "", EventCombat.ThisEvent, 0, 16, 96, 256), EventCommand.SetSwitch(800, true) } } } });
            });
            Pump(w.Open(map)); Settle();
            EventPage Page() => w.BookModel.Events.Single(e => e.Id == eventId).Pages[0];
            w.TestEventWindow = win =>
            {
                win.Show(); Settle();
                Check(FindControl<Button>(win, "EventEnemyCombat") != null && FindControl<TextBlock>(win, "EventEnemyCombatSummary").Text.Contains("Shared spiral renamed"), "event page immediately exposes the inherited attack pattern");
                w.TestEnemyPatternWindow = dialog => Planner(dialog, "Encounter only");
                w.TestEnemyCombatWindow = settings =>
                {
                    settings.Show(); Settle();
                    Press(settings, "EnemyCombatCustomize");
                    Snap(settings, Path.Combine(folder, "encounter-attacks-ai.png"));
                    Check(settings.TestOk() == null, "encounter override accepts an edited local pattern");
                };
                Press(win, "EventEnemyCombat");
                Check(Page().Combat?.Plan?.Name == "Encounter only" && model.AttackPatterns[pattern].Name == "Shared spiral renamed", "event override is local to its page");
                Check(Page().Commands.Count == 1 && Page().Commands[0].Op == "switch", "saving page settings replaces only the exact legacy no-op AI setup");
                Snap(win, Path.Combine(folder, "event-attacks-ai.png"));
                Check(win.TestOk() == null, "event saves with direct combat settings");
            };
            Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef r && r.Id == eventId)));
            string pageSaved = w.BookModel.ToJson();
            w.TestEventWindow = win =>
            {
                win.Show(); Settle();
                w.TestEnemyCombatWindow = settings => { settings.Show(); Settle(); FindControl<ComboBox>(settings, "EnemyCombatSource").SelectedIndex = 0; settings.TestCancel(); };
                Press(win, "EventEnemyCombat");
                Check(w.BookModel.ToJson() == pageSaved, "Cancel in How it fights here preserves the event override");
                w.TestEnemyCombatWindow = settings => { settings.Show(); Settle(); FindControl<ComboBox>(settings, "EnemyCombatSource").SelectedIndex = 0; Check(settings.TestOk() == null, "encounter can return to its database default"); };
                Press(win, "EventEnemyCombat");
                Check(Page().Combat == null, "Use database default removes the local override");
                win.AskClose = () => Task.FromResult(1); win.TestCancel(); Settle();
            };
            Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef r && r.Id == eventId)));
            Check(w.BookModel.ToJson() == pageSaved, "Cancel on the outer event page restores combat settings and commands together");
            var roundtrip = EventBook.FromJson(w.BookModel.ToJson()).Events.Single(e => e.Id == eventId).Pages[0];
            Check(roundtrip.Combat.Plan.ToJson() == Page().Combat.Plan.ToJson(), "event-page combat survives save and reopen without changing phase timings");
            var zeroPlan = new EnemyAttackPlan { ControlsActor = false, Range = 0, Phases = new() { new() {
                Formation = AttackFormation.Stream, Windup = 0, Recovery = 0, Arc = 0, Damage = 0, Travel = 0 } } };
            var zeroBook = new EventBook { Events = new() { new() { Pages = new() { new() { Combat = new() { Plan = zeroPlan, Sight = 0 } } } } } };
            var zeros = EventBook.FromJson(zeroBook.ToJson()).Events[0].Pages[0].Combat;
            Check(zeros.Plan.ToJson() == zeroPlan.ToJson() && zeros.Sight == 0, "zero timings, harmless damage, stream formation and movement ownership survive event serialization");
            string store = Path.Combine(folder, "library-fixture", "zelda3_assets.dat"); Directory.CreateDirectory(Path.GetDirectoryName(store));
            model.WriteTo(store, copy: true);
            var saved = GameDatabase.Read(store);
            Check(saved.AttackPatterns[pattern].Name == "Shared spiral renamed" && saved.Sprites[GameDatabase.Key(original.Id)].Combat.PatternId == pattern
                && saved.Variants[variant.ToString()].Combat.Plan.Name == "Variant only", "database persists the library, enemy defaults and variant overrides together");
            var load = GameSprites.Load(store); Pump(load);
            Check(load.Result.CombatDefault(original.Id).PatternId == pattern && load.Result.Variants.Single(v => v.Variant == variant).Combat.Plan.Name == "Variant only", "editor reloads assignments without detaching shared patterns");
            var onlyPatterns = new GameDatabase { AttackPatterns = new() { ["unused"] = EnemyAttackPlan.Preset(0) } };
            Check(!onlyPatterns.Empty && GameDatabase.FromJson(onlyPatterns.ToJson()).AttackPatterns.Count == 1, "an unassigned reusable library is still saved");
            Check(new EnemyCombatSettings { PatternId = "missing" }.Problem(model.AttackPatterns) != null, "missing shared references are reported instead of running a fallback attack");
            w.TestBook(book => book.Events.Single(e => e.Id == eventId).Pages.Add(new() { Switch1 = 777, Combat = new() { PatternId = pattern } }));
            w.TestDatabaseWindow = win =>
            {
                win.Show(); Settle(); Pump(win.ChooseSprite(original)); win.TestDetailTab("Attacks"); Settle();
                FindControl<ComboBox>(win, "EnemyCombatSource").SelectedIndex = 0; Settle();
                FindControl<Expander>(win, "EnemySharedPlans").IsExpanded = true; Settle();
                Check(!FindControl<Button>(win, "EnemyPatternDelete").IsEnabled, "an inactive event-page reference protects a shared pattern even without enemy defaults");
                win.TestAttackPlanner = dialog => Planner(dialog, "Discard database changes"); Press(win, "EnemyPatternEdit"); win.Close();
            };
            Pump(w.EditDatabase()); w.TestDatabaseWindow = null;
            Check(model.AttackPatterns[pattern].Name == "Shared spiral renamed", "Cancel on the database restores shared pattern edits");
            var play = GameEngine.Run(() => PlayEnemyCombatLibrary(folder, assets)); Pump(play);
            foreach (var (ok, name) in play.Result) Check(ok, name);
        }
        finally
        {
            w.TestDatabaseWindow = null; w.TestEventWindow = null; w.TestEnemyCombatWindow = null; w.TestEnemyPatternWindow = null;
            model.Restore(snapshot);
            if (eventId != 0) w.TestBook(book => book.Events.RemoveAll(e => e.Id == eventId));
        }
        log($"Enemy combat library: {count} passed");
    }

    private static List<(bool, string)> PlayEnemyCombatLibrary(string folder, string originalAssets)
    {
        var results = new List<(bool, string)>();
        void Check(bool ok, string name) => results.Add((ok, name));
        var runner = MapEventRunner.Instance; var native = ZeldaRtl.CaptureState();
        void Frame(int frames = 1) { for (int i = 0; i < frames; i++) { GraphicsRegistry.Instance.BeginFrame(); ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None, Buttons.None)); runner.AfterFrame(); TextRegistry.Instance.AfterFrame(); GraphicsRegistry.Instance.SortForDrawing(); } }
        EnemyAttackPlan Plan(string name, int count) => new() { Name = name, Loops = 1, Range = 0,
            Phases = new() { new() { Name = name, Windup = 2, Duration = 1, Recovery = 30, Count = count, Life = 180, Damage = 0 } } };
        var db = new GameDatabase { AttackPatterns = new() { ["a"] = Plan("Shared A", 3), ["b"] = Plan("Shared B", 5) },
            Sprites = new() { [GameDatabase.Key((int)EnemyId.Octorok)] = new() { Combat = new() { PatternId = "a" } } },
            Variants = new() { ["998"] = new() { Base = (int)EnemyId.Octorok, Health = 20, Combat = new() { PatternId = "b" } } } };
        string fixture = Path.Combine(folder, "runtime-library", "zelda3_assets.dat"); Directory.CreateDirectory(Path.GetDirectoryName(fixture)); db.Write(fixture);
        try
        {
            runner.Use(new()); Game.World.ModWorlds.Warp(null, 0x2c, 13, 24);
            for (int i = 0; i < 400 && !(main_module_index == 9 && submodule_index == 0 && i > 30); i++) Frame();
            foreach (var actor in Game.Actors.Sprites.ToArray()) actor.Remove(); Frame(2);
            GameDatabase.Apply(fixture); runner.Load(fixture); runner.Reset();
            Check(runner.Active && runner.Book.IsEmpty, "database defaults activate without requiring any event script");
            var placed = Game.Sprites[SpriteId.Octorok].Spawn(Game.Link.X + 48, Game.Link.Y);
            Frame(16);
            Check(runner.TestAttackPlan(placed)?.Emitted == 3, "a native enemy automatically runs its database pattern");
            placed.Remove(); Frame(2);
            var local = Plan("Local only", 7);
            var book = new EventBook();
            for (int i = 1; i <= 6; i++) book.Events.Add(new() { Id = i, Name = "Encounter " + i, Map = "area:2C", X = 14 + (i - 1) % 3 * 3, Y = i > 3 ? 22 : 24,
                Pages = new() { new() { Sprite = (int)EnemyId.Octorok, GameBehavior = true, Trigger = EventTrigger.Call, EnemyVariant = i == 5 ? 998 : 0,
                    Combat = i switch { 2 => new() { PatternId = "b" }, 3 => new() { Plan = local }, 4 => new(), 6 => new() { Tactic = 4 }, _ => null } } } });
            book.Events.Add(new() { Id = 7, Map = "area:2C", X = 20, Y = 20, Pages = new() { new() {
                Sprite = (int)EnemyId.Octorok, GameBehavior = true, EnemyVariant = 998, Trigger = EventTrigger.Enter,
                Commands = new() { new("enemyai", "", EventCombat.ThisEvent, 0, 16, 96, 256) } } } });
            book.Events.Add(new() { Id = 8, Map = "area:2C", X = 17, Y = 20, Pages = new() { new() {
                Sprite = (int)EnemyId.Octorok, GameBehavior = false, Combat = new() { PatternId = "a" }, Trigger = EventTrigger.Call } } });
            book.Events.Add(new() { Id = 99, Map = "area:2C", Pages = new() { new() { Trigger = EventTrigger.Call, Commands = new() { new("enemyplanstop", "", 1) } } } });
            runner.Use(book); Frame(20);
            Check(runner.TestAttackPlan(runner.LookOf(1))?.Emitted == 3, "event enemies inherit database patterns without setup commands");
            Check(runner.TestAttackPlan(runner.LookOf(2))?.Emitted == 5, "an encounter can select another reusable pattern");
            Check(runner.TestAttackPlan(runner.LookOf(3))?.Emitted == 7 && db.AttackPatterns["b"].Phases[0].Count == 5, "local encounter patterns run independently of shared patterns");
            Check(runner.TestAttackPlan(runner.LookOf(4)) == null, "no planned pattern explicitly overrides an inherited default");
            Check(runner.TestAttackPlan(runner.LookOf(5))?.Emitted == 5, "event-page variant selection uses the variant's combat default");
            Check(runner.LookOf(6)?.Behavior is Squad && runner.TestAttackPlan(runner.LookOf(6)) == null, "page AI tactics run even without a planned attack");
            Check(runner.LookOf(7)?.Health == 20 && runner.TestAttackPlan(runner.LookOf(7)) == null, "explicit setup commands override attacks while retaining the selected variant's stats");
            Check(runner.LookOf(8)?.ModType != null && runner.TestAttackPlan(runner.LookOf(8)) == null, "disabled combat leaves an event actor peaceful even with stored attack settings");
            runner.StartEvent(99); Frame(12);
            Check(runner.TestAttackPlan(runner.LookOf(1)) == null, "an explicit stop command is not undone by automatic defaults");
            var old = runner.LookOf(2);
            book.Events[1].Pages.Add(new() { Switch1 = 777, Sprite = (int)EnemyId.Octorok, GameBehavior = true, Trigger = EventTrigger.Call });
            runner.SetSwitch(777, true); Frame(20);
            Check(runner.TestAttackPlan(old) == null && runner.TestAttackPlan(runner.LookOf(2))?.Emitted == 3, "changing event state clears the old override and applies the new page default");
            Frame(200);
            Check(runner.TestAttackPlan(runner.LookOf(2)) == null, "a finite default does not restart after its final bullets expire");
            var oldVariant = runner.LookOf(5); int x = oldVariant.X, y = oldVariant.Y; oldVariant.Remove(); Frame(2);
            var fresh = Game.Sprites[SpriteId.Octorok].Spawn(x, y); Frame(15);
            Check(runner.TestAttackPlan(fresh)?.Emitted == 3, "a replacement native enemy does not inherit the removed variant's override");
        }
        finally { runner.Use(new()); GameDatabase.Apply(originalAssets); ZeldaRtl.RestoreState(native); }
        return results;
    }
}
