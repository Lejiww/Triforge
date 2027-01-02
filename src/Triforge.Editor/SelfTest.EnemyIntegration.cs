using Avalonia;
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
    private static void EnemyIntegrationTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException("Enemy integration: " + name); log($"PASS Enemy integration {++count:00}: {name}"); }
        void Settle() { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(120)); }
        if (w.SpritesModel == null) { w.TestDatabaseWindow = win => win.Accept(); Pump(w.EditDatabase()); w.TestDatabaseWindow = null; }
        var model = w.SpritesModel; var snapshot = model.Snapshot();
        string fixture = Path.Combine(folder, "enemy-integration", "zelda3_assets.dat"); Directory.CreateDirectory(Path.GetDirectoryName(fixture));
        int journal = w.JournalAt, map = 0;
        try
        {
            var variant = model.Duplicate(model.All.Single(s => s.Id == (int)EnemyId.Buzzblob));
            variant.Name = "Lightning Buzzblob test"; variant.Size = 270; variant.Speed = 150; variant.Health = 8;
            variant.Colors = Enumerable.Repeat(0x7c1f, 15).ToArray(); variant.Traits = new[] { "bursting" };
            variant.Combat = new() { Plan = new() { Name = "Native wandering with lightning", ControlsActor = false, Range = 0,
                Phases = new() { new() { Formation = AttackFormation.Stream, Shot = (int)ProjectileId.VitreousLightning, Windup = 90, Duration = 1, Recovery = 90, Damage = 0 } } } };
            map = w.MakeField("Enemy integration test", 0, 30, 30, 0x2c); Settle();
            Pump(w.Open(Find(w.Maps, MapKind.Field, map))); Settle();
            Pump(w.Put(new(MainWindow.PlaceKind.Sprite, 0x1000 + variant.Variant, variant.Name), new PixelPoint(12, 12))); Settle();
            var placed = w.BookModel.Events.Last(e => e.Map == "map:" + map);
            Check(placed.Pages[0].EnemyVariant == variant.Variant && placed.Pages[0].Sprite == variant.Id, "placing a custom enemy on a custom map keeps its database identity");
            int eventId = placed.Id;
            Pump(w.UndoStep(true)); Settle();
            Check(!w.BookModel.Events.Any(e => e.Id == eventId), "Undo removes the placed custom enemy");
            Pump(w.UndoStep(false)); Settle();
            Check(w.BookModel.Events.Single(e => e.Id == eventId).Pages[0].EnemyVariant == variant.Variant, "Redo restores the same custom enemy definition");
            placed = EventBook.FromJson(w.BookModel.ToJson()).Events.Single(e => e.Id == eventId);
            Check(placed.Pages[0].EnemyVariant == variant.Variant && placed.Pages[0].Combat == null, "save/reopen retains the variant and inherits its database behavior");
            model.WriteTo(fixture, copy: true);

            var held = EnemyAttackPlan.Preset(0); held.ControlsActor = true;
            model.AttackPatterns["integration-held"] = held;
            EnemyCombatSettings value = null;
            var inherited = new EnemyCombatSettings { PatternId = "integration-held", Tactic = 1 };
            var panel = new EnemyCombatSettingsEditor(new() { Owner = w, Model = model, Get = () => value, Set = v => value = v, Inherited = () => inherited, InheritLabel = "Inherit", OwnLabel = "Local" });
            var win = new Window { Width = 600, Height = 750, Content = new ScrollViewer { Content = panel } };
            try
            {
                win.Show(); Settle();
                Check(EnemyCombatSettingsEditor.Summary(inherited, model.AttackPatterns).Contains("stands still but for its plan"), "a plan that holds the enemy in place says so");
                panel.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "EnemyCombatKeepNativeMovement").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
                Check(value is { Tactic: 1, Plan.ControlsActor: false, PatternId: "" }, "Let it walk while it attacks makes its own plan that no longer holds it, its way of moving kept");
                Check(held.ControlsActor && inherited.Tactic == 1 && inherited.PatternId == "integration-held", "restoring native movement leaves shared patterns and inherited defaults unchanged");
                Snap(win, Path.Combine(folder, "enemy-native-movement.png"));
                value = new() { Plan = EnemyAttackPlan.Preset(2) }; panel.Refresh(); Settle();
                Check(!panel.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "EnemyCombatKeepNativeMovement").IsEnabled, "a lunge cannot silently lose its required movement ownership");
                value = new() { Tactic = 11 }; panel.Refresh(); Settle();
                Check(panel.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "EnemyCombatTactic").ItemCount == EventCombat.Tactics.Length
                    && !panel.GetVisualDescendants().OfType<NumericUpDown>().Any(c => c.Name == "EnemyCombatSight"),
                    "every way of moving is there, and how far it sees only where it counts");
                Check(value.Problem(model.AttackPatterns) == null && EventCombat.Problem(new("enemyai", "", -1, 11, 16, 96, 0)) == null
                    && EventCombat.Describe(new("enemyai", "", -1, 11, 16, 96, 0), new EventBook()).Contains("Find a path"), "pathfinding is valid in both database settings and event commands");
            }
            finally { win.Close(); }

            var phase = new EnemyAttackPhase { Aim = AttackAim.LeadPlayer, Formation = AttackFormation.Stream, Windup = 10, Duration = 1, Recovery = 0, Speed = 64, Damage = 0 };
            var plan = new EnemyAttackPlan { Loops = 1, ControlsActor = false, Phases = new() { phase } };
            var sim = new EnemyAttackSimulation(plan);
            for (int i = 0; i <= 10; i++) sim.Advance(0, 0, 100, i);
            Check(sim.Emitted.Count == 1 && sim.Angle > Math.Atan2(10, 100) * 180 / Math.PI + 10, "Lead Link aims ahead of a moving target using the existing API predictor");
            sim = new(plan); for (int i = 0; i <= 10; i++) sim.Advance(0, 0, 100, 20);
            Check(Math.Abs(sim.Angle - Math.Atan2(20, 100) * 180 / Math.PI) < 0.001, "a stationary target needs no lead");
            sim = new(plan); for (int i = 0; i < 10; i++) sim.Advance(0, 0, 100, i); sim.Advance(0, 0, -100, 0);
            Check(Math.Abs(sim.Angle - 180) < 0.001, "teleporting Link clears stale movement prediction");
            Check(EnemyAttackPlan.Read(plan.ToJson(), out var reloaded, out _) && reloaded.Phases[0].Aim == AttackAim.LeadPlayer && (int)AttackAim.Fixed == 3, "predictive aim persists without changing existing aim values");
            var command = new EventCommand("enemyplan", EnemyAttackPlan.Preset(0).ToJson(), EventCombat.ThisEvent, 0);
            w.TestCommandWindow = dialog =>
            {
                dialog.Show(); Settle();
                dialog.GetVisualDescendants().OfType<Expander>().Single(c => c.Name == "AttackMore").IsExpanded = true; Settle();
                dialog.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "AttackAim").SelectedIndex = (int)AttackAim.LeadPlayer;
                Settle(); Snap(dialog, Path.Combine(folder, "lead-link-planner.png"));
                Check(dialog.TestOk() == null, "Lead Link is selectable and saves in the visual planner");
            };
            Pump(w.TestEditEnemyCommand(command)); w.TestCommandWindow = null;
            Check(EnemyAttackPlan.Read(command.T, out reloaded, out _) && reloaded.Phases[0].Aim == AttackAim.LeadPlayer, "visual predictive aim reaches the saved runtime plan");

            var play = GameEngine.Run(() => PlayEnemyIntegration(folder, fixture, assets, placed)); Pump(play);
            foreach (var (ok, name) in play.Result) Check(ok, name);
        }
        finally
        {
            w.TestDatabaseWindow = null; w.TestCommandWindow = null;
            while (w.JournalAt > journal) Pump(w.UndoStep(true));
            model.Restore(snapshot);
        }
        log($"Enemy integration: {count} passed");
    }

    private static List<(bool, string)> PlayEnemyIntegration(string folder, string fixture, string assets, ScriptEvent placed)
    {
        var results = new List<(bool, string)>();
        void Check(bool ok, string name) { results.Add((ok, name)); File.AppendAllText(Path.Combine(folder, "enemy-runtime-checks.txt"), (ok ? "PASS " : "FAIL ") + name + Environment.NewLine); }
        var runner = MapEventRunner.Instance; var snapshot = ZeldaRtl.CaptureState();
        void Frame(int count = 1) { for (int i = 0; i < count; i++) { GraphicsRegistry.Instance.BeginFrame(); ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None, Buttons.None)); runner.AfterFrame(); TextRegistry.Instance.AfterFrame(); GraphicsRegistry.Instance.SortForDrawing(); } }
        uint[] Capture(string name)
        {
            int side = ZeldaRtl.Env.ppu.extraLeftRight, width = 256 + side * 2; var buffer = new byte[width * 240 * 4];
            ZeldaRtl.DrawPpuFrame(buffer, width * 4, Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
            var pixels = new uint[256 * 224];
            for (int y = 0; y < 224; y++) for (int x = 0; x < 256; x++) { int at = (y * width + x + side) * 4; pixels[y * 256 + x] = 0xff000000u | (uint)buffer[at + 2] | (uint)buffer[at + 1] << 8 | (uint)buffer[at] << 16; }
            Controls.Png.Write(Path.Combine(folder, name + ".png"), pixels, 256, 224); return pixels;
        }
        int Pink(uint[] pixels) => pixels.Count(p => (p & 255) > 230 && (p >> 16 & 255) > 230 && (p >> 8 & 255) < 20);
        try
        {
            runner.Use(new()); sram_progress_indicator = 2;
            Game.World.ModWorlds.Warp(null, 0x2c, 18, 12);
            for (int i = 0; i < 400 && !(main_module_index == 9 && submodule_index == 0 && i > 30); i++) Frame();
            link_player_handler_state = 0;
            // Health is clamped to capacity: establish capacity first, including in a fresh blank campaign.
            Game.Link.MaxHealth = 160; Game.Link.Health = 160;
            foreach (var a in Game.Actors.Sprites.ToArray()) a.Remove(); Frame(2);
            Game.Graphics.FitSprites(assets); // Edited campaigns enable this on load; the isolated database fixture has no rom.json.
            GameDatabase.Apply(fixture);
            // The real placed page is reused in a controlled native test area, away from existing project events.
            placed.Map = "area:2C"; placed.X = 20; placed.Y = 12;
            runner.Use(new() { Events = new() { placed } }); Frame(12);
            var actor = runner.LookOf(placed.Id);
            File.WriteAllText(Path.Combine(folder, "enemy-runtime-position.txt"), $"actor {actor?.X},{actor?.Y} scale {actor?.Scale} slot {actor?.Slot}; Link {Game.Link.X},{Game.Link.Y}; camera {BG2HOFS_copy2},{BG2VOFS_copy2}; paused {sprite_pause[actor.Slot]} hold {flag_unk1}; ext {ZeldaRtl.Env.ppu.extObjs.Count}; bank {Triforge.ZeldaGame.Sprite.BankOf(actor.Slot) != null}");
            Check(actor?.GameType == SpriteId.Buzzblob && actor.Health == 8 && Math.Abs((actor.Scale ?? 1) - 2.7) < .001, "the placed variant reaches the native actor with its health and 270% size");
            Check(actor != null && SpritePalettes.Instance.ColorsSet(actor)?.All(c => c == 0x7c1f) == true && actor.Traits.Has("bursting"), "the placed variant applies its private palette and traits in game");
            Check(actor != null && ModHost.Enemies.SpriteSlotSpeeds[actor.Slot] == 150, "variant speed remains a percentage of the enemy's native speed");
            int large = Pink(Capture("custom-enemy-large-palette"));
            actor.Scale = 1; Frame(); int small = Pink(Capture("custom-enemy-normal-size"));
            Check(small > 20 && large > small * 3, $"actual game pixels show the custom palette and enlargement ({small} normal, {large} enlarged)");
            actor.Scale = 2.7; var poses = new HashSet<int>(); var positions = new HashSet<(int, int)>();
            // Begin one of the Buzzblob's native walking phases; its random idle phase can last 64 frames.
            actor.VelocityX = 3; actor.VelocityY = 0; actor.Timer = 48;
            for (int i = 0; i < 40; i++) { Frame(); poses.Add(sprite_graphics[actor.Slot]); positions.Add((actor.X, actor.Y)); }
            Check(actor.Exists && positions.Count > 3 && poses.Count > 1 && runner.TestAttackPlan(actor) != null, $"native Buzzblob walking and animation continue beside its authored attack plan ({positions.Count} positions, {poses.Count} poses)");
            var ordinary = Game.Sprites[SpriteId.Buzzblob].Spawn(Game.Link.X - 40, Game.Link.Y); Frame(2);
            Check((ordinary.Scale ?? 1) == 1 && SpritePalettes.Instance.ColorsSet(ordinary) == null, "the ordinary base enemy keeps its own size and colors"); ordinary.Remove();
            runner.Use(new()); Frame(2);
            foreach (var a in Game.Actors.Sprites.ToArray()) a.Remove();
            var maker = Game.Sprites[SpriteId.Buzzblob].Spawn(Game.Link.X + 48, Game.Link.Y - 48); Frame(2);
            OwnGraphics.Give(SpriteId.Buzzblob);
            var shot = new Shot(Game.Projectiles[ProjectileId.VitreousLightning]);
            var bolt = shot.Type.Spawn(maker.X, maker.Y, p => shot.MakeReady(p)); Frame(3);
            var bank = Triforge.ZeldaGame.Sprite.BankOf(bolt.Slot);
            var original = Game.Sprites[SpriteId.Vitreous].Pictures.Frame(0);
            Check(bank != null && original?.SpriteVram != null && bank.ObjChars.SequenceEqual(original.SpriteVram.Skip(Triforge.Snes.Ppu.AreaBank.ObjFirst - Triforge.Snes.Ppu.AreaBank.LowFirst).Take(bank.ObjChars.Length)), "lightning fired by an unrelated enemy uses its original boss's graphics");
            Check(bank != null && !ReferenceEquals(bank, Triforge.ZeldaGame.Sprite.BankOf(maker.Slot)), "the projectile does not borrow its shooter's unrelated sheet");
            var trails = Enumerable.Range(0, 30).Where(k => garnish_type[k] == 9 && GarnishGraphics.Of(k) != null).ToArray();
            Check(trails.Length > 0 && trails.All(k => ReferenceEquals(GarnishGraphics.Of(k), bank)), "native lightning trails carry their projectile's graphics bank");
            Capture("lightning-correct-graphics"); bolt.Remove(); Frame();
            Check(trails.Any(k => garnish_type[k] == 9 && ReferenceEquals(GarnishGraphics.Of(k), bank)), "lightning trails keep their art after the projectile is removed");
            var state = ZeldaRtl.CaptureState(); GarnishGraphics.Reset(); ZeldaRtl.RestoreState(state);
            Check(trails.Any(k => GarnishGraphics.Of(k) != null), "trail graphics survive native state capture and restore");
            int slot = trails.FirstOrDefault(-1), reused = -1;
            if (slot >= 0) { garnish_type[slot] = 0; reused = Triforge.ZeldaGame.Sprite.GarnishAllocLimit(slot); }
            Check(slot >= 0 && reused == slot && GarnishGraphics.Of(reused) == null, "reused effect slots cannot retain an old projectile's graphics");
            foreach (var a in Game.Actors.Sprites.ToArray()) a.Remove(); Frame(2);
            var archer = Game.Sprites[SpriteId.BlueArcher].Spawn(Game.Link.X - 48, Game.Link.Y); Frame(2);
            archer.Behavior = Behaviors.All(Behaviors.Original, Behaviors.ShootAhead(Game.Projectiles[ProjectileId.Arrow], every: 12, speed: 64));
            for (int i = 0; i < 14; i++) { Game.Link.Y++; Frame(); }
            var arrow = Game.Actors.Sprites.FirstOrDefault(a => a.GameType == SpriteId.Arrow);
            Check(arrow != null && arrow.VelocityX > 0 && arrow.VelocityY > 0 && OwnGraphics.IsAuthored(arrow), "the existing ShootAhead API emits a correctly bound diagonal arrow while retaining original AI");
            foreach (int tactic in new[] { 8, 9, 10, 11 })
            {
                foreach (var a in Game.Actors.Sprites.ToArray()) a.Remove();
                placed.Pages[0].Combat = new() { Tactic = tactic, Sight = 0 };
                runner.Use(new() { Events = new() { placed } }); Frame(12);
                var controlled = runner.LookOf(placed.Id);
                Check(controlled?.Behavior is MoveBehavior && runner.TestAttackPlan(controlled) == null,
                    $"{EventCombat.Tactics[tactic]} runs through its existing API behavior from an event-page override");
            }
        }
        finally { runner.Use(new()); GameDatabase.Apply(assets); ZeldaRtl.RestoreState(snapshot); }
        return results;
    }
}
