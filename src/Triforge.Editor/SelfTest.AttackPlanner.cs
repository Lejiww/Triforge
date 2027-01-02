using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>The attack planner as somebody uses it: every way of changing a plan (--attackplanner), and pictures of it in both sizes (--plannershots).</summary>
internal static partial class SelfTest
{
    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name) ?? throw new InvalidOperationException($"no {typeof(T).Name} {name}");
    private static void PressPart(Control root, string name) { Part<Button>(root, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
    private static AttackPlanner PlannerOf(Window w) => w.GetVisualDescendants().OfType<AttackPlanner>().Single();

    private static void PlannerTab(AttackPlanner p, string tab) { Part<Avalonia.Controls.Primitives.ToggleButton>(p, tab).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
    private static void PlannerDrag(Window win, Control on, Point from, Point to, RawInputModifiers keys = RawInputModifiers.None)
    {
        Point a = on.TranslatePoint(from, win).Value, b = on.TranslatePoint(to, win).Value;
        win.MouseMove(a, keys); win.MouseDown(a, MouseButton.Left, keys);
        for (int i = 1; i <= 6; i++) win.MouseMove(new Point(a.X + (b.X - a.X) * i / 6, a.Y + (b.Y - a.Y) * i / 6), keys | RawInputModifiers.LeftMouseButton);
        win.MouseUp(b, MouseButton.Left, keys); Dispatcher.UIThread.RunJobs();
    }

    private static void AttackPlannerTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException(name); count++; log("PASS " + name); }
        void Settle(int n = 3) { for (int i = 0; i < n; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(40)); } }
        string keptBefore = OwnAttacks.File, gameBefore = MainWindow.GameFolderOverride, rootBefore = MainWindow.TestRootOverride;
        var model = w.SpritesModel; var snapshot = model.Snapshot();
        OwnAttacks.File = Path.Combine(folder, "own-attacks.json");
        string stub = Path.Combine(folder, "trial-host"); Directory.CreateDirectory(stub);
        File.WriteAllText(Path.Combine(stub, OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge"), "");
        MainWindow.GameFolderOverride = stub; MainWindow.TestRootOverride = Path.Combine(folder, "trial");
        System.Diagnostics.ProcessStartInfo launched = null; w.TestStart = psi => launched = psi;
        try
        {
            w.TestDatabaseWindow = win =>
            {
                win.Show(); Settle(); win.ShowCategory("Enemies");
                var soldier = win.SpritesModel.All.Single(s => s.Id == (int)EnemyId.GreenSwordSoldier); var raven = win.SpritesModel.All.Single(s => s.Id == (int)EnemyId.Raven);
                void Plan(SpriteEntry s, Action<EventWindow, AttackPlanner> use, bool keep = true)
                {
                    Pump(win.ChooseSprite(s)); Exception wrong = null; bool used = false;
                    win.TestAttackPlanner = d => { d.Width = 1400; d.Height = 900; d.Show(); Settle(); used = true; try { use(d, PlannerOf(d)); if (keep) Check(d.TestOk() == null, "the plan is kept with OK"); else d.TestCancel(); } catch (Exception e) { wrong = e; d.AskClose = null; d.TestCancel(); } };
                    win.TestDetailTab("Attacks"); Settle(); PressPart(win, "EnemyCombatCustomize"); Settle();
                    if (wrong != null) throw new InvalidOperationException(wrong.Message, wrong);
                    if (!used) throw new InvalidOperationException("the planner did not open");
                }
                Plan(soldier, (d, p) => PlannerByHand(d, p, Check, Settle));
                Check(soldier.Combat?.Plan is { } made && made.Phases.Any(a => a.Off) && made.Phases.Any(a => a.MailHelps) && made.ReachesGround && AttackStages.Of(made).Count == 2, "the enemy has the plan as it was left");
                string plan = soldier.Combat.Plan.ToJson();
                Plan(raven, (d, p) =>
                {
                    Check(p.Plan.ReachesGround, "the first plan of an enemy that flies reaches the ground");
                    PressPart(d, "AttackPlanPaste"); for (int i = 0; i < 20 && p.Plan.ToJson() != plan; i++) Settle(1);
                    Check(p.Plan.ToJson() == plan, "a plan copied at one enemy is pasted at another");
                    p.Undo(); Check(p.Plan.ToJson() != plan, "and Undo takes the pasted plan back");
                    PlannerTab(p, "AttackPagePlan"); Part<CheckBox>(d, "AttackPlanReachesGround").IsChecked = false; Settle(1); Pump(p.CheckAtOnce());
                    Check(p.Notes.Any(n => n.Text.Contains("flies") && n.Fix != null), "a plan that passes over Link because its enemy flies is told");
                    PlannerTab(p, "AttackGalleryMine");
                    Check(d.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "AttackAddMyslash"), "an attack kept at the soldier is under Mine at the raven");
                    Check(d.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "AttackOtherPlan0"), "the soldier's plan is among those of the project");
                    PressPart(d, "AttackOtherPlan0"); Check(p.Plan.ToJson() == plan, "and is taken over with a click");
                    PressPart(d, "AttackForget"); Check(OwnAttacks.Read().Attacks.Count == 0, "what is no longer kept is gone from the file");
                    launched = null; PressPart(d, "AttackTryInGame"); Pump(p.PendingTry);
                    Check(launched != null && launched.ArgumentList.Contains("--TF_TESTHERE=" + MainWindow.EnemyTrialPlace) && launched.ArgumentList.Contains("--TF_TESTENEMY=0:0:100"), "Try it in the game starts the game with this enemy");
                    var copy = GameDatabase.Read(Path.Combine(MainWindow.TestRootOverride, "data", Path.GetFileName(w.DataPath)));
                    Check(copy.Sprites[GameDatabase.Key(raven.Id)].Combat.Plan.ToJson() == plan && raven.Combat == null, "with the plan as it is in the planner, in the test's copy alone");
                }, keep: false);
                Check(raven.Combat == null, "Cancel leaves the enemy as it was");
                launched = null; Pump(win.ChooseSprite(soldier)); win.TestDetailTab("Attacks"); Settle();
                PressPart(win, "EnemyCombatTry"); Pump(win.GetVisualDescendants().OfType<EnemyCombatSettingsEditor>().Single().PendingTry);
                Check(launched?.ArgumentList.Contains("--TF_TESTENEMY=" + soldier.Id + ":0:100") == true, "the enemy can be tried from its page too");
                // saved and read again
                string store = Path.Combine(folder, "planner-fixture", "zelda3_assets.dat"); Directory.CreateDirectory(Path.GetDirectoryName(store)); win.SpritesModel.WriteTo(store, copy: true);
                var load = GameSprites.Load(store); Pump(load);
                Check(load.Result.All.Single(s => s.Id == soldier.Id).Combat.Plan.ToJson() == plan, "saved and opened again, nothing of the plan is lost");
                win.Close();
            };
            Pump(w.EditDatabase());
            var trial = GameEngine.Run(() => PlayEnemyTrial()); Pump(trial); foreach (var (ok, name) in trial.Result) Check(ok, name);
        }
        finally
        {
            w.TestDatabaseWindow = null; w.TestStart = null; w.StopTest(); model.Restore(snapshot);
            OwnAttacks.File = keptBefore; MainWindow.GameFolderOverride = gameBefore; MainWindow.TestRootOverride = rootBefore;
        }
        log($"Attack planner: {count} passed");
    }

    // the soldier's plan, made with the mouse and the keys alone
    private static void PlannerByHand(EventWindow d, AttackPlanner p, Action<bool, string> check, Action<int> settle)
    {
        var line = Part<AttackTimeline>(d, "AttackTimeline"); var view = Part<AttackPlanPreview>(d, "AttackPlanPreview");
        string start = p.Plan.ToJson(); double k = line.TestScale;
        void Key(Key key, RawInputModifiers m = RawInputModifiers.None) { d.KeyPress(key, m, PhysicalKey.None, null); d.KeyRelease(key, m, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs(); }
        NumericUpDown Box(string name) => Part<NumericUpDown>(d, name);
        check(p.Plan.Phases.Count == 1 && p.Plan.Phases[0].Melee == MeleePattern.Sweep && p.Plan.Name.Contains("Soldier"), "a new plan begins with one slash and the enemy's name");

        // lengths, pulled in the timeline
        var at = line.TestPlace(0, 2); PlannerDrag(d, line, at, at + new Point(30 * k, 0));
        check(p.Plan.Phases[0].Recovery is >= 54 and <= 57, $"the rest is pulled longer at the block's end ({p.Plan.Phases[0].Recovery})");
        at = line.TestPlace(0, 0); PlannerDrag(d, line, at, at + new Point(-12 * line.TestScale, 0));
        check(p.Plan.Phases[0].Windup is >= 14 and <= 18, $"and the warning shorter at its edge ({p.Plan.Phases[0].Windup})");
        check((int)Box("AttackWindup").Value == p.Plan.Phases[0].Windup, "the numbers beside follow");
        p.Undo(); p.Undo(); check(p.Plan.ToJson() == start, "each pull is one step for Undo");
        p.RedoAgain(); p.RedoAgain(); check(p.Plan.Phases[0].Windup < 20 && p.Plan.Phases[0].Recovery > 50, "and Redo does them again");

        // numbers in units one knows
        Box("AttackWindup").Text = "0.5 s"; settle(1); check(p.Plan.Phases[0].Windup == 30, "half a second is typed as 0.5 s");
        Box("AttackReach").Text = "3 tiles"; settle(1); check(p.Plan.Phases[0].Reach == 48, "a reach of 3 tiles");
        Box("AttackDamage").Text = "1½"; settle(1); check(p.Plan.Phases[0].Damage == 12, "one and a half hearts");
        Box("AttackWindup").Text = "24 frames"; settle(1); check(p.Plan.Phases[0].Windup == 24, "frames are understood too");
        check(AttackUnit.Hearts.Words(4) == "½ heart" && AttackUnit.Time.Words(90) == "1.5 s" && AttackUnit.Distance.Words(0) == "any", "and read so");

        // an attack from the gallery, its place, a copy
        PressPart(d, "AttackAddFanoffire"); check(p.Plan.Phases.Count == 2 && p.Selected == 1 && p.Attack.Formation == AttackFormation.Fan, "a click in the gallery puts a fan after the slash");
        var fan = line.TestPlace(1); PlannerDrag(d, line, fan, new Point(line.TestPlace(0).X - 20, fan.Y));
        check(p.Plan.Phases[0].Formation == AttackFormation.Fan && p.Plan.Phases[0].Kind == AttackPhaseKind.Projectiles && p.Selected == 0, "a block is pulled before another one");
        var slash = line.TestPlace(1); PlannerDrag(d, line, slash, new Point(line.TestPlace(0).X - 20, slash.Y), RawInputModifiers.Control);
        check(p.Plan.Phases.Count == 3 && p.Plan.Phases[0].Kind == AttackPhaseKind.Melee && p.Plan.Phases[2].Kind == AttackPhaseKind.Melee, "with Ctrl it is a copy");
        p.Undo(); check(p.Plan.Phases.Count == 2, "undone in one step");

        // the keys
        d.MouseMove(line.TranslatePoint(line.TestPlace(1), d).Value); d.MouseDown(line.TranslatePoint(line.TestPlace(1), d).Value, MouseButton.Left); d.MouseUp(line.TranslatePoint(line.TestPlace(1), d).Value, MouseButton.Left); Dispatcher.UIThread.RunJobs();
        check(p.Selected == 1 && line.IsFocused, "a click chooses a block");
        Key(Avalonia.Input.Key.Left); check(p.Selected == 0, "the arrows go from block to block");
        Key(Avalonia.Input.Key.Right, RawInputModifiers.Control); check(p.Plan.Phases[1].Formation == AttackFormation.Fan && p.Selected == 1, "with Ctrl they move it");
        int lasts = p.Attack.Duration; Key(Avalonia.Input.Key.Right, RawInputModifiers.Shift); check(p.Attack.Duration == lasts + 3, "with Shift they make it longer"); p.Undo();
        Key(Avalonia.Input.Key.D, RawInputModifiers.Control); check(p.Plan.Phases.Count == 3, "Ctrl+D doubles it");
        Key(Avalonia.Input.Key.O); check(p.Attack.Off, "O switches it off");
        check(view.Simulation.Plan.Phases[p.Selected].Off, "the picture passes it over");
        Key(Avalonia.Input.Key.C, RawInputModifiers.Control); Key(Avalonia.Input.Key.Delete); check(p.Plan.Phases.Count == 2 && !p.Plan.Phases.Any(a => a.Off), "Delete takes it out");
        Key(Avalonia.Input.Key.V, RawInputModifiers.Control); check(p.Plan.Phases.Count == 3 && !p.Attack.Off, "Ctrl+V puts the copied one in, switched on"); Key(Avalonia.Input.Key.Z, RawInputModifiers.Control);
        check(p.Plan.Phases.Count == 2, "Ctrl+Z is Undo");

        // the stages
        p.Choose(0, 0); string before = p.Plan.ToJson(); p.AddStage(50, true);
        check(AttackStages.Of(p.Plan).Count == 2 && p.Stage == 1 && AttackStages.In(p.Plan, AttackStages.Of(p.Plan)[1]).Count == 2, "a stage added at half health begins with the same attacks");
        Box("AttackReach").Value = 64; settle(1);
        check(p.Plan.Phases.Count(a => a.Kind == AttackPhaseKind.Melee && a.Reach == 64) == 1 && p.Plan.Phases.First(a => a.HealthAbove == 50 && a.Kind == AttackPhaseKind.Melee).Reach == 48, "what is changed there leaves the first stage alone");
        var border = line.TestBorder(50); PlannerDrag(d, line, border, line.TestBorder(30));
        check(AttackStages.Of(p.Plan).Select(s => s.Above).SequenceEqual(new[] { 30, 0 }) && p.Plan.Phases.Count(a => a.HealthAtMost == 30) == 2, "the border is pulled to 30 % and both stages follow");
        PlannerDrag(d, line, line.TestHealth(80), line.TestHealth(20));
        check(p.Health < 30 && p.Stage == 1, "the health of the trial is pulled in the bar, and the stage goes with it"); view.Seek(3);
        check(p.Plan.Phases[view.Simulation.PhaseIndex].HealthAtMost == 30, "the picture then plays the second stage");
        fan = line.TestPlace(p.Plan.Phases.FindIndex(a => a.HealthAtMost == 30 && a.Kind == AttackPhaseKind.Projectiles)); PlannerDrag(d, line, fan, new Point(fan.X + 200, line.TestPlace(0).Y));
        check(p.Plan.Phases.Count(a => a.HealthAbove == 30) == 3 && p.Stage == 0, "a block is pulled from one stage to another");
        for (int i = 0; i < 40 && p.Plan.ToJson() != before; i++) p.Undo();
        check(p.Plan.ToJson() == before, "all of it is taken back with Undo"); p.AddStage(50, false);
        check(AttackStages.In(p.Plan, AttackStages.Of(p.Plan)[1]).Count == 0 && p.Plan.Phases.Count == 2, "a stage can begin with no attack");
        Pump(p.CheckAtOnce()); check(p.Notes.Any(n => n.Text.Contains("Stage 2 has no attack")), "which is told"); PressPart(d, "AttackAddGroundslam");
        check(p.Plan.Phases[^1] is { HealthAtMost: 50, Melee: MeleePattern.Slam }, "an attack taken from the gallery goes into the chosen stage");
        PressPart(d, "AttackStageRemove"); check(p.Plan.ToJson() == before, "a stage taken out leaves the plan as it was before it"); p.Undo();

        // pulled in the picture
        p.ChooseStage(0); p.Choose(p.Plan.Phases.FindIndex(a => a.Melee == MeleePattern.Sweep && a.Kind == AttackPhaseKind.Melee), 0); view.Playing = false; view.PutLink(72, 0); view.Restart(); settle(1);
        var point = view.TestPlace("reach"); PlannerDrag(d, view, point, point + new Point(16 * view.Scale, 0));
        check(p.Attack.Reach == 64, $"the reach is pulled in the picture ({p.Attack.Reach})");
        view.TestPull("angle", 0, 60); check(p.Attack.Angle == 90, "so is its direction"); view.TestPull("angle", 60, 0); check(p.Attack.Angle == 0, "and back");
        view.TestPull("arc", 0, 50); check(p.Attack.Arc == 180, "and how wide it swings");
        p.Choose(p.Plan.Phases.FindIndex(a => a.Formation == AttackFormation.Fan && a.Kind == AttackPhaseKind.Projectiles), 0);
        view.TestPull("launch", 20, 0); check(p.Attack.LaunchOffset == 20, "where its shots start"); view.TestPull("arc", 60, 60); check(p.Attack.Arc == 90, "how wide a fan is");
        Part<Slider>(d, "AttackPlanZoom").Value = .5; settle(1); view.TestPull("life", 140, 0); check(Math.Abs(AttackPlanCheck.Flies(p.Attack) - 140) < 3, "and how far they fly"); p.Undo(); Part<Slider>(d, "AttackPlanZoom").Value = 1; settle(1);
        PlannerTab(p, "AttackPagePlan"); view.TestPull("range", 0, 128); check(p.Plan.Range == 128, "and from how far it begins");
        var link = view.TestPlace("link"); PlannerDrag(d, view, link, link + new Point(-20 * view.Scale, 40 * view.Scale));
        check(Math.Abs(view.LinkHome.X - 52) < 3 && Math.Abs(view.LinkHome.Y - 40) < 3, $"Link is pulled to another place ({view.LinkHome})"); view.PutLink(72, 0);

        // what it says about a plan
        Pump(p.CheckAtOnce()); check(!p.Notes.Any(n => n.Serious), "a fair plan is found fair: " + string.Join(" | ", p.Notes.Select(n => n.Text)));
        PlannerTab(p, "AttackPageAttack"); p.Choose(p.Plan.Phases.FindIndex(a => a.Melee == MeleePattern.Sweep && a.Kind == AttackPhaseKind.Melee), 0);
        string fair = p.Plan.ToJson(); Box("AttackWindup").Value = 0; settle(1); Pump(p.CheckAtOnce());
        check(p.Notes.Any(n => n.Text.Contains("nobody is that quick")), "no time to react is told"); PressPart(d, "AttackPlanFix"); check(p.Plan.Phases[0].Windup >= 20 || p.Attack.Windup >= 20, "and put right with one click");
        view.TestPull("angle", -60, 0); Pump(p.CheckAtOnce()); check(p.Notes.Any(n => n.Text.Contains("touches nobody") && n.Text.Contains("180°")), "an attack that looks away never hits: told, with why");
        for (int i = 0; i < 10 && p.Plan.ToJson() != fair; i++) p.Undo();
        check(p.Minute != null, "a minute of the fight is counted");

        // the rest of it: kept, off, a better mail, from the air
        Part<TextBox>(d, "AttackPhaseName").Text = "My slash"; settle(1); PressPart(d, "AttackPhaseKeep"); check(OwnAttacks.Read().Attacks.Single().Name == "My slash", "an attack is kept for every enemy");
        Part<Expander>(d, "AttackMore").IsExpanded = true; settle(1); Part<CheckBox>(d, "AttackMailHelps").IsChecked = true; settle(1); check(p.Attack.MailHelps, "a better mail helps against it");
        p.DuplicateChosen(); PressPart(d, "AttackOff"); check(p.Attack.Off, "the button switches it off");
        PlannerTab(p, "AttackPagePlan"); Part<CheckBox>(d, "AttackPlanReachesGround").IsChecked = true; settle(1);
        view.Way = LinkWay.Circles; view.Seek(30); check(Math.Abs(view.Fight.LinkX - 72) > 3, "Link walks by himself when asked to"); view.Way = LinkWay.Stands;
        p.PlayOrPause(); var clock = new DispatcherFrame(); DispatcherTimer.RunOnce(() => clock.Continue = false, TimeSpan.FromMilliseconds(600)); Dispatcher.UIThread.PushFrame(clock);
        check(view.Simulation.Frame is > 8 and < 60, $"Play runs the fight, at the game's pace ({view.Simulation.Frame} frames in 0.6 s)"); p.PlayOrPause();
        PressPart(d, "AttackPlanCopy"); settle(2);
    }

    // "Try it in the game", played: the enemy alone before Link, back when it is beaten, Link alive again when he is
    private static List<(bool, string)> PlayEnemyTrial()
    {
        var results = new List<(bool, string)>(); void Check(bool ok, string name) => results.Add((ok, name));
        var runner = MapEventRunner.Instance; var native = Triforge.ZeldaGame.ZeldaRtl.CaptureState(); var type = Game.Sprites[SpriteId.GreenSwordSoldier]; var combat = type.Combat;
        var press = Buttons.None; void Frame(int n = 1) { for (int i = 0; i < n; i++) { GraphicsRegistry.Instance.BeginFrame(); Triforge.ZeldaGame.ZeldaRtl.RunFrame((int)runner.Filter(press, press)); runner.AfterFrame(); TextRegistry.Instance.AfterFrame(); GraphicsRegistry.Instance.SortForDrawing(); EnemyTrial.Frame(); } }
        try
        {
            runner.Use(new EventBook()); Triforge.ZeldaGame.Ram.sram_progress_indicator = 2; Game.World.ModWorlds.Warp(null, 0x2c, 13, 24);
            for (int i = 0; i < 400 && !(Triforge.ZeldaGame.Ram.main_module_index == 9 && Triforge.ZeldaGame.Ram.submodule_index == 0 && i > 30); i++) Frame();
            Game.Link.MaxHealth = 24; Game.Link.Health = 24;
            type.Combat = new EnemyCombatSettings { Plan = new EnemyAttackPlan { Name = "Trial", Range = 0, Phases = new() { new() { Name = "Now", Windup = 10, Duration = 1, Recovery = 20, Formation = AttackFormation.Ring, Count = 24, Damage = 8 } } } };
            Check(EnemyTrial.Begin($"{(int)SpriteId.GreenSwordSoldier}:0:50") == null, "the trial begins");
            Frame(40); var enemy = EnemyTrial.Enemy;
            Check(enemy is { IsAlive: true } && Game.Actors.Sprites.Count(s => s.Kind is ActorKind.Enemy or ActorKind.Boss) == 1 && enemy.DistanceTo(Game.Link.X, Game.Link.Y) is > 24 and < 140, "this enemy stands alone before Link");
            Check(runner.TestAttackPlan(enemy) != null, "and its plan is played");
            Check(enemy.Health == Math.Max(1, type.Health / 2), $"with the health asked for ({enemy.Health} of {type.Health})");
            int least = 24, again = 0; for (int i = 0; i < 500; i++) { int had = Game.Link.Health; Frame(); least = Math.Min(least, Game.Link.Health); if (had <= 8 && Game.Link.Health == 24) again++; }
            Check(again > 0 && Game.Link.Health > 0 && Triforge.ZeldaGame.Ram.main_module_index == 9, $"Link beaten stands again with his hearts back ({again} times; the least he had: {least})");
            for (int i = 0; i < 200 && EnemyTrial.Enemy == null; i++) Frame();
            EnemyTrial.Enemy?.Remove(); Frame(130); Check(EnemyTrial.Enemy is { Exists: true }, "the enemy beaten comes back");
            Check(EnemyTrial.Begin("300:0") != null && EnemyTrial.Begin("65:9999") != null, "an enemy that is not there is refused");
            EnemyTrial.Enemy?.Remove(); EnemyTrial.End(); Frame(4);
            // every boss, with the plan on top of its own moves and in place of them
            EnemyAttackPlan Ring(bool controls) => new() { Name = "Ring", Range = 0, ControlsActor = controls, ReachesGround = true, Phases = new() { new() { Name = "Ring", Windup = 10, Duration = 1, Recovery = 20, Formation = AttackFormation.Ring, Count = 8, Damage = 1 } } };
            var silent = new List<string>(); var field = Triforge.ZeldaGame.ZeldaRtl.CaptureState();
            foreach (var boss in Enum.GetValues<BossId>())
                foreach (bool controls in new[] { false, true })
                {
                    var kind = Game.Sprites[(SpriteId)boss]; var own = kind.Combat;
                    try
                    {
                        kind.Combat = new EnemyCombatSettings { Plan = Ring(controls) }; Game.Link.Health = 24;
                        var place = MainWindow.TrialPlaceOf((int)boss).Split(':');   // (its own room)
                        RoomArrival.Enter(Convert.ToInt32(place[1], 16), int.Parse(place[2]), int.Parse(place[3]));
                        for (int i = 0; i < 600 && !(i > 60 && Triforge.ZeldaGame.Ram.main_module_index is 7 or 14 && (Triforge.ZeldaGame.Ram.main_module_index == 14 || Triforge.ZeldaGame.Ram.submodule_index == 0)); i++) Frame();
                        EnemyTrial.Begin($"{(int)boss}:0:100");
                        int shot = 0; for (int i = 0; i < 900 && shot < 8; i++) { press = i % 24 < 3 ? Buttons.A : Buttons.None; Frame(); if (EnemyTrial.Enemy is { } b) shot = Math.Max(shot, runner.TestAttackPlan(b)?.Emitted ?? 0); }
                        if (shot < 8) silent.Add($"{boss}{(controls ? " (controlled)" : "")} {shot} [{(EnemyTrial.Enemy is { } e ? $"at {e.X - Game.Link.X},{e.Y - Game.Link.Y} state {e.State} floor {e.Floor}, Link {Game.Link.Floor}" : "gone")}, {Triforge.ZeldaGame.Ram.main_module_index}/{Triforge.ZeldaGame.Ram.submodule_index}]");
                    }
                    finally { kind.Combat = own; EnemyTrial.Enemy?.Remove(); EnemyTrial.End(); press = Buttons.None; Triforge.ZeldaGame.ZeldaRtl.RestoreState(field); Frame(4); }
                }
            Check(silent.Count == 0, "every boss plays a plan, with its own moves and without" + (silent.Count == 0 ? "" : ": not " + string.Join(", ", silent)));
            // several players on one device: the nearest is aimed at, and every one in the way is hurt
            type.Combat = new EnemyCombatSettings { Plan = Ring(true) }; type.Combat.Plan.Range = 60; type.Combat.Plan.Phases[0].Damage = 8; type.Combat.Plan.Phases[0].Count = 24;
            Game.Link.Health = 24; EnemyTrial.Begin($"{(int)SpriteId.GreenSwordSoldier}:0:100"); Triforge.ZeldaGame.Partners.Play(2);
            try
            {
                var target = EnemyTrial.Enemy; int first = Game.Players.Links[0].X;
                void Places(int one, int two) { Game.Players.Links[0].Do(l => { l.X = target.X + one; l.Y = target.Y - 8; }); Game.Players.Links[1].Do(l => { l.X = target.X + two; l.Y = target.Y - 8; }); }
                for (int i = 0; i < 90; i++) { Places(-100, 40); Frame(); }
                Check(Game.Players.Links[1].Health < 24, $"the second player alone near is fought and hurt ({Game.Players.Links[0].Health}, {Game.Players.Links[1].Health})");
                Game.Players.Links[0].Do(l => l.Health = 24); Game.Players.Links[1].Do(l => l.Health = 24);
                for (int i = 0; i < 90; i++) { Places(-40, 40); Frame(); }
                Check(Game.Players.Links[0].Health < 24 && Game.Players.Links[1].Health < 24, $"both near, both are hurt by one ring ({Game.Players.Links[0].Health}, {Game.Players.Links[1].Health})");
            }
            finally { Triforge.ZeldaGame.Partners.Alone(); }
        }
        finally { EnemyTrial.End(); type.Combat = combat; runner.Use(new EventBook()); Triforge.ZeldaGame.ZeldaRtl.RestoreState(native); }
        return results;
    }

    private static void PlannerShotsTest(MainWindow w, string folder, Action<string> log)
    {
        void Settle(int n = 3) { for (int i = 0; i < n; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(40)); } }
        void Frames(AttackPlanner p, int n) { Part<AttackPlanPreview>(p, "AttackPlanPreview").Seek(n); Dispatcher.UIThread.RunJobs(); }
        // ---- the pictures, in both sizes
        foreach (var (width, height, tag) in new[] { (1920, 1080, "1080"), (1280, 720, "720") })
        {
            w.TestDatabaseWindow = win =>
            {
                win.Width = width; win.Height = height; win.Show(); Settle();
                var model = win.SpritesModel; var soldier = model.All.Single(s => s.Id == (int)EnemyId.GreenSwordSoldier);
                win.ShowCategory("Enemies"); Pump(win.ChooseSprite(soldier)); Settle();
                win.TestDetailTab("Attacks"); Settle(6);
                Snap(win, Path.Combine(folder, $"after-tab-none-{tag}.png"));
                win.TestAttackPlanner = dialog =>
                {
                    dialog.Width = width; dialog.Height = height; dialog.Show(); Settle(30);
                    var p = PlannerOf(dialog); var preview = Part<AttackPlanPreview>(dialog, "AttackPlanPreview");
                    Pump(p.CheckAtOnce()); Frames(p, 12); Settle();
                    Snap(dialog, Path.Combine(folder, $"after-planner-new-{tag}.png"));
                    Frames(p, 38); Part<CheckBox>(dialog, "AttackShowArea").IsChecked = true; Settle();
                    Snap(dialog, Path.Combine(folder, $"after-planner-slash-{tag}.png"));
                    Part<CheckBox>(dialog, "AttackShowArea").IsChecked = false;
                    PressPart(dialog, "AttackAddFanoffire"); Pump(p.CheckAtOnce()); Frames(p, 68 + 52); Settle();
                    Snap(dialog, Path.Combine(folder, $"after-planner-fan-{tag}.png"));
                    p.AddStage(50, true); PressPart(dialog, "AttackAddGroundslam"); PlannerTab(p, "AttackGalleryPlans"); Pump(p.CheckAtOnce()); Settle();
                    Snap(dialog, Path.Combine(folder, $"after-planner-half-{tag}.png"));
                    PlannerTab(p, "AttackPagePlan"); Settle(); Snap(dialog, Path.Combine(folder, $"after-planner-whole-{tag}.png")); PlannerTab(p, "AttackPageAttack");
                    // why a shot never hits, and everything under More
                    p.ChooseStage(0); p.Choose(p.Plan.Phases.FindIndex(a => a.Formation == AttackFormation.Fan && a.Kind == AttackPhaseKind.Projectiles), 0); string good = p.Plan.ToJson();
                    Part<AttackPlanPreview>(dialog, "AttackPlanPreview").TestPull("angle", -60, 0); Pump(p.CheckAtOnce()); Frames(p, 68 + 52); Part<Expander>(dialog, "AttackMore").IsExpanded = true; Settle(8);
                    Snap(dialog, Path.Combine(folder, $"after-planner-never-{tag}.png")); Part<Expander>(dialog, "AttackMore").GetVisualAncestors().OfType<ScrollViewer>().First().ScrollToEnd(); Settle();
                    Snap(dialog, Path.Combine(folder, $"after-planner-more-{tag}.png")); Part<Expander>(dialog, "AttackMore").IsExpanded = false;
                    for (int i = 0; i < 10 && p.Plan.ToJson() != good; i++) p.Undo();
                    dialog.TestOk();
                };
                win.TestDetailTab("Attacks"); Settle(); PressPart(win, "EnemyCombatCustomize"); Settle(8);
                Snap(win, Path.Combine(folder, $"after-tab-{tag}.png"));
                var boss = model.All.Single(s => s.Id == (int)SpriteId.Mothula);
                Pump(win.ChooseSprite(boss)); win.TestDetailTab("Attacks"); Settle();
                win.TestAttackPlanner = dialog =>
                {
                    dialog.Width = width; dialog.Height = height; dialog.Show(); Settle(30);
                    var p = PlannerOf(dialog); p.UsePlan(ThreeStages()); Pump(p.CheckAtOnce()); p.ChooseStage(1); Frames(p, 60); PlannerTab(p, "AttackGalleryMine"); Settle();
                    Snap(dialog, Path.Combine(folder, $"after-planner-boss-{tag}.png"));
                    dialog.TestCancel();
                };
                win.TestDetailTab("Attacks"); Settle(); PressPart(win, "EnemyCombatCustomize");
                win.Close();
            };
            Pump(w.EditDatabase()); w.TestDatabaseWindow = null;
        }
        log("PASS pictures of the attack planner");
    }

    private static EnemyAttackPlan ThreeStages()
    {
        EnemyAttackPhase Of(string name, int atMost, int above) { var p = AttackGallery.Groups.SelectMany(g => g.Choices).Single(c => c.Name == name).Phase.Copy(); (p.HealthAtMost, p.HealthAbove) = (atMost, above); return p; }
        return new EnemyAttackPlan { Name = "Three stages", Range = 0, Phases = new()
        {
            Of("Fan of fire", 0, 60), Of("Rest", 0, 60), Of("Ring", 60, 25), Of("Rush at Link", 60, 25), Of("Ground slam", 60, 25), Of("Spiral", 25, 0), Of("Homing flame", 25, 0), Of("Rest", 25, 0),
        } };
    }
}
