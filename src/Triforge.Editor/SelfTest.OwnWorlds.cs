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

/// <summary>
/// <c>--selftest &lt;folder&gt; --ownworlds</c>: a mod's creature put on a project's own map and in its own room
/// (Game.World.Project), and what an enemy does by its health: a phase of an attack plan, a conditional branch.
/// </summary>
internal static partial class SelfTest
{
    private sealed class OwnWorldsMod : Mod
    {
        public override string Id => "OwnWorldsTest";
        public override string Name => "Own worlds test";
        public override Version Version => new(1, 0, 0);
        public override void Load(ModContext context) { }
        public override void LoadServer(ModServer server) { }
    }

    // stays: it stays off the screen too (in a room, one that does not goes once far out of the view)
    private sealed class OwnWorldsCreature(string id, bool stays) : ModSpriteType
    {
        public override string Id => id;
        public override bool StaysOffScreen => stays;
        public override int Health => 40;
        public override int ContactDamage => 0;
        public override void Update(Triforge.Api.Sprite sprite) { }
    }

    private static void OwnWorldsTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException("Own worlds: " + name); log($"PASS Own worlds {++count:00}: {name}"); }
        void Click(Control host, string name) => host.GetVisualDescendants().OfType<Button>().Single(b => b.Name == name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        // plans of before: the same text, the same clock, whatever the enemy's health
        for (int i = 0; i < EnemyAttackPlan.PresetNames.Length; i++)
        {
            var plan = EnemyAttackPlan.Preset(i); plan.Loops = 2;
            int cycle = plan.Phases.Sum(p => p.Frames);
            bool clock = true;
            string Play(double health)
            {
                var sim = new EnemyAttackSimulation(plan); var seen = new System.Text.StringBuilder();
                for (int f = 0; f < cycle * 2 + 5; f++)
                {
                    sim.Advance(0, 0, 90, 40, 0, true, health);
                    int at = f % cycle, phase = 0;
                    while (phase < plan.Phases.Count - 1 && at >= plan.Phases[phase].Frames) at -= plan.Phases[phase++].Frames;
                    clock &= !sim.Waiting && (f < cycle * 2 ? sim.PhaseIndex == phase && sim.PhaseFrame == at + 1 && !sim.SequenceDone : sim.SequenceDone);
                    seen.Append($"{sim.PhaseIndex} {sim.PhaseFrame} {sim.Bullets.Count} {sim.Angle:0.##} {sim.MoveX:0.##} {sim.Shielded};");
                }
                return seen.ToString();
            }
            string whole = Play(100);
            Check(clock && whole == Play(30) && whole == Play(0) && clock && !plan.ToJson().Contains("Health"), "a plan of before plays and is written as before: " + plan.Name);
        }

        EnemyAttackPhase Rest(string name, int frames, int atMost = 0, int above = 0) => new() { Kind = AttackPhaseKind.Rest, Name = name, Windup = 0, Recovery = 0, Duration = frames, HealthAtMost = atMost, HealthAbove = above };
        var half = new EnemyAttackPlan { Phases = { Rest("Calm", 10, above: 50), Rest("Fury", 10, atMost: 50), Rest("Breath", 5) } };
        Check(EnemyAttackPlan.Read(half.ToJson(), out var back, out _) && back.Phases[0].HealthAbove == 50 && back.Phases[1].HealthAtMost == 50 && back.ToJson() == half.ToJson(), "the health conditions are kept in the plan");
        var s = new EnemyAttackSimulation(half); var visited = new List<int>();
        void Turn(int frames, double health) { for (int i = 0; i < frames; i++) { s.Advance(0, 0, 50, 0, 0, true, health); if (visited.Count == 0 || visited[^1] != s.PhaseIndex) visited.Add(s.PhaseIndex); } }
        Turn(45, 100);
        Check(visited.SequenceEqual(new[] { 0, 2, 0, 2, 0, 2 }), "above half its health the second attack is passed over");
        s = new(half); visited.Clear(); Turn(4, 51); Turn(6, 50);
        Check(visited.SequenceEqual(new[] { 0 }), "a phase begun goes to its end though its health falls meanwhile");
        Turn(40, 50);
        Check(visited.SequenceEqual(new[] { 0, 1, 2, 1, 2, 1 }), "at half its health the second attack begins, the first is over");
        var fury = new EnemyAttackPlan { Loops = 1, Phases = { new() { Name = "Fury", Windup = 2, Duration = 4, Recovery = 0, Shielded = true, HealthAtMost = 50 } } };
        s = new(fury); visited.Clear(); Turn(200, 80);
        Check(s.Waiting && !s.SequenceDone && !s.Telegraph && !s.Active && !s.Shielded && s.TotalEmitted == 0, "no phase may begin: the plan waits, and is not over");
        Turn(1, 50); Check(!s.Waiting && s.Telegraph, "it begins on the very frame its health allows it");
        Turn(10, 50); Check(s.SequenceDone && s.TotalEmitted > 0, "played once, it is over");
        s = new(new EnemyAttackPlan { Loops = 1, Phases = { Rest("Always", 5), Rest("Fury", 5, atMost: 50) } }); Turn(6, 100);
        Check(s.SequenceDone, "a finite plan does not wait for a phase passed over");
        foreach (var (atMost, above) in new[] { (101, 0), (-1, 0), (0, 100), (30, 50), (50, 50) })
            Check(new EnemyAttackPlan { Phases = { Rest("Wrong", 5, atMost, above) } }.Problem() != null, $"refused: at most {atMost} %, above {above} %");

        // the plan's window
        var command = EventCommands.Make("enemyplan")[0];
        w.TestCommandWindow = win =>
        {
            win.Show(); Dispatcher.UIThread.RunJobs();
            NumericUpDown Number(string name) => win.GetVisualDescendants().OfType<NumericUpDown>().Single(c => c.Name == name);
            var planner = PlannerOf(win);
            var preview = win.GetVisualDescendants().OfType<AttackPlanPreview>().Single();
            win.GetVisualDescendants().OfType<Expander>().Single(c => c.Name == "AttackMore").IsExpanded = true; Dispatcher.UIThread.RunJobs();
            Number("AttackHealthAtMost").Value = 50; Dispatcher.UIThread.RunJobs();
            Check(AttackStages.Of(planner.Plan).Count == 2, "an attack that begins at half health makes a second stage");
            planner.TryHealth(100); Click(win, "AttackPlanRestart"); Click(win, "AttackPlanStep");
            Check(preview.Simulation.PhaseIndex == 1, "rehearsed at full health, the phase is passed over");
            planner.TryHealth(40); Click(win, "AttackPlanRestart"); Click(win, "AttackPlanStep");
            Check(preview.Simulation.PhaseIndex == 0, "rehearsed at 40 %, it begins");
            planner.Choose(0, 1);
            var only = win.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "AttackSelectedPhaseOnly");
            only.IsChecked = true; Click(win, "AttackPlanStep");
            Check(!preview.Simulation.Waiting && preview.Simulation.PhaseFrame == 1, "the selected phase alone is seen whatever its health"); only.IsChecked = false;
            planner.Choose(1, 0); Dispatcher.UIThread.RunJobs();
            Number("AttackHealthAbove").Value = 50; Dispatcher.UIThread.RunJobs();
            Snap(win, Path.Combine(folder, "plan-health.png"));
            Check(win.TestOk() == null, "the plan is kept");
        };
        try
        {
            var task = w.TestEditEnemyCommand(command); Pump(task);
            Check(task.Result && EnemyAttackPlan.Read(command.T, out var kept, out _) && kept.Phases[0].HealthAtMost == 50 && kept.Phases[1].HealthAbove == 50, "what the window chose is in the command");

            // the conditional branch's window
            var branch = EventCommands.Make("if")[0];
            w.TestCommandWindow = win =>
            {
                win.Show(); Dispatcher.UIThread.RunJobs();
                win.GetVisualDescendants().OfType<ComboBox>().First().SelectedIndex = 21; Dispatcher.UIThread.RunJobs(); Dispatcher.UIThread.RunJobs();
                var percent = win.GetVisualDescendants().OfType<NumericUpDown>().Single();
                Check(percent.Value == 50 && win.GetVisualDescendants().OfType<ComboBox>().Count() == 2, "the condition asks which enemy and how much health (50 %)");
                percent.Value = 30; Dispatcher.UIThread.RunJobs();
                Snap(win, Path.Combine(folder, "if-health.png"));
                win.TestOk();
            };
            task = w.TestEditEnemyCommand(branch); Pump(task);
            Check(task.Result && branch.N.Take(3).SequenceEqual(new[] { 21, EventCombat.Selected, 30 }), $"the branch keeps them ({string.Join(" ", branch.N)})");
            Check(EventCommands.Describe(branch, new EventBook()) is "If the health of the selected enemy <= 30 %", "its line says it: " + EventCommands.Describe(branch, new EventBook()));
        }
        finally { w.TestCommandWindow = null; }

        var play = GameEngine.Run(() => PlayOwnWorlds(folder, assets)); Pump(play);
        foreach (var (good, name) in play.Result) Check(good, name);
        log($"Own worlds: {count} passed");
    }

    private static List<(bool, string)> PlayOwnWorlds(string folder, string assets)
    {
        var results = new List<(bool, string)>();
        void Check(bool ok, string text) => results.Add((ok, text));
        var runner = MapEventRunner.Instance;
        var snapshot = ZeldaRtl.CaptureState();
        string before = GameFolders.AssetsFile;
        // as the program does around a frame (GameRunner.RunAside)
        void Frame(int count = 1)
        {
            for (int i = 0; i < count; i++)
            {
                ModHooks.InFrame = true;
                try { int held = ModHooks.BeforeFrame(0); ZeldaRtl.RunFrame(held); ModHooks.AfterFrame(); }
                finally { ModHooks.InFrame = false; }
            }
        }
        void Until(Func<bool> there) { for (int i = 0; i < 700 && !(i > 50 && submodule_index == 0 && there()); i++) Frame(); Frame(4); }
        string Put(string name, params (string File, string Text)[] files)
        {
            string dir = Path.Combine(folder, name), file = Path.Combine(dir, "zelda3_assets.dat");
            Directory.CreateDirectory(dir); File.Copy(assets, file, true);
            foreach (var (f, text) in files) File.WriteAllText(Path.Combine(dir, f), text);
            return file;
        }
        var project = Game.World.Project;
        try
        {
            GameFolders.UseAssets(Put("no-project"));
            Check(project.Name == null && project.Maps.Count + project.Places.Count + project.Rooms.Count == 0 && project.Map("Misty Hollow") == null && project.Map(2) == null
                && project.Room("Hall") == null && project.Room((RoomId)0x202) == null && project.Place("Den") == null && project.CurrentMap == null && project.CurrentRoom == null,
                "a game without own maps: empty lists, and null for what is asked");

            string game = Put("own-game",
                (WorldBook.FileName, "{ \"Version\": 1, \"Kind\": \"Empty\", \"Name\": \"My game\", \"Maps\": [ { \"Id\": 1, \"Name\": \"Field\", \"Folder\": 0, \"Width\": 30, \"Height\": 30, \"Look\": 44 }, { \"Id\": 2, \"Name\": \"Misty Hollow\", \"Folder\": 0, \"Width\": 40, \"Height\": 36, \"Look\": 44 } ], \"NextMapId\": 3, \"NextFolderId\": 1 }"),
                (RoomBook.FileName, "{ \"Version\": 1, \"Places\": [ { \"Id\": 1, \"Name\": \"Warden's den\", \"Kind\": \"Dungeon\", \"BossRoom\": 514, \"Floors\": [ { \"Floor\": 0, \"Bank\": 2 } ] } ], \"Rooms\": [ { \"Id\": 512, \"Name\": \"Way in\", \"Place\": 1, \"Floor\": 0, \"Sprites\": \"00141208FF\" }, { \"Id\": 514, \"Name\": \"Hall\", \"Place\": 1, \"Floor\": 0 } ], \"NextPlaceId\": 2 }"));
            GameFolders.UseAssets(game);
            var hollow = project.Map("misty hollow"); var hall = project.Room("Hall"); var den = project.Place("warden's den");
            Check(project.Name == "My game" && project.Maps.Select(m => m.Name).SequenceEqual(new[] { "Field", "Misty Hollow" }) && hollow is { Id: 2, Width: 40, Height: 36 } && project.Map(2) == hollow && project.Map("Nowhere") == null,
                "the own maps are listed, and found by name and by number, before the game has them");
            Check(hall != null && (int)hall.Id == 0x202 && hall.Floor == 0 && hall.Place == den && den is { Id: 1, Kind: ProjectPlaceKind.Dungeon } && den.Rooms.Count == 2 && den.BossRoom == hall && den.Room("way in") == project.Room((RoomId)0x200)
                && project.Room("Nowhere") == null, "the own rooms too, with their place, its kind and its boss's room");

            // the mod loads: it puts its creature there
            var mod = new OwnWorldsMod(); OwnWorldsCreature slime = new("Slime", false), warden = new("Warden", true);
            ModSpriteRunner.Instance.Register(mod, slime); ModSpriteRunner.Instance.Register(mod, warden);
            bool early = hollow.World == null;
            hollow.AddSprite(16, 13, slime); hollow.RemoveSprite(16, 13); hollow.AddSprite(20, 12, warden); hollow.AddSprite(20, 12, slime);
            hall.AddSprite(13, 14, warden); hall.RemoveSprite(13, 14); hall.AddSprite(15, 14, warden); hall.AddSprite(15, 14, warden);
            bool refused = false; try { hollow.AddSprite(40, 0, slime); } catch (ArgumentOutOfRangeException) { refused = true; }
            bool refusedRoom = false; try { hall.AddSprite(0, 32, warden); } catch (ArgumentOutOfRangeException) { refusedRoom = true; }
            Check(early && refused && refusedRoom, "put there as the mod loads; a tile off the map or the room is refused");

            // then the game takes its maps and rooms, and starts (ModStartup.Finish)
            runner.Use(new()); sram_progress_indicator = 2;
            RoomBook.Apply(game); WorldBook.Apply(game); ProjectWorld.Ready(); ModHooks.Start();
            List<Triforge.Api.Sprite> Here() => Game.Actors.ModSprites.Where(a => a.ModType is OwnWorldsCreature && a.IsAlive).ToList();
            void Go(ProjectMap map, int x, int y)
            {
                Game.World.ModWorlds.Warp(map.World, map.World.AddExit(0, x, y), Facing.Up);
                Until(() => main_module_index == 9 && map.IsHere); link_player_handler_state = 0;
            }
            void Enter(ProjectRoom room) { Game.World.Rooms.Enter(room.Id, 15, 20); Until(() => main_module_index == 7 && room.IsHere); }
            Go(hollow, 15, 17);
            var there = Here();
            Check(hollow.World != null && project.CurrentMap == hollow && hollow.IsHere && project.CurrentRoom == null && there.Count == 1 && there[0].ModType == slime && (there[0].X, there[0].Y) == (20 * 16, 12 * 16),
                $"Link comes onto the own map: the mod's creature is on its tile ({project.CurrentMap?.Name}, {string.Join(" ", there.Select(a => $"{a.X / 16},{a.Y / 16}"))})");
            Enter(hall); there = Here();
            int rx = Game.World.Rooms.WorldX(hall.Id, 15 * 16), ry = Game.World.Rooms.WorldY(hall.Id, 14 * 16);
            Check(project.CurrentRoom == hall && hall.IsHere && project.CurrentMap == null && !hollow.IsHere && there.Count == 1 && there[0].ModType == warden && (there[0].X, there[0].Y) == (rx, ry),
                $"and in the own room ({project.CurrentRoom?.Name}, {string.Join(" ", there.Select(a => $"{a.X - rx},{a.Y - ry}"))})");
            for (int k = 0; k < 16; k++) sprite_health[k] = 200;   // (what other enemies leave in the slots)
            Enter(den.Room("Way in"));
            var octorok = Game.Actors.Sprites.FirstOrDefault(a => a.GameType == SpriteId.Octorok);
            Check(project.CurrentRoom?.Name == "Way in" && Here().Count == 0, "in the room beside it, none");
            Check(octorok is { IsAlive: true, Health: < 200 } && octorok.MaxHealth == octorok.Health, $"an enemy's full health is its own, not what was left in its slot ({octorok?.Health} of {octorok?.MaxHealth})");
            hall.RemoveSprite(15, 14); hall.AddSprite(8, 9, warden); Enter(hall); there = Here();
            Check(there.Count == 1 && there[0].X - rx == (8 - 15) * 16, $"taken away and put elsewhere while the game runs: so the next time Link comes in");
            Go(project.Map("Field"), 15, 15);
            Check(project.CurrentMap?.Id == 1 && Here().Count == 0, "on another own map, none");
            Go(hollow, 15, 17);
            Check(Here().Count == 1, "back on the first, it is there again");

            // an enemy's health: the branch, the plan
            foreach (var a in Game.Actors.Sprites.ToArray()) a.Remove();
            Frame(2);
            string map = EventBook.FieldKey(hollow.Id);
            var controller = new EventPage { Trigger = EventTrigger.Call };
            var chiefPage = new EventPage { Trigger = EventTrigger.Call, Sprite = (int)EnemyId.Octorok, GameBehavior = true };
            runner.Use(new EventBook { Events =
            {
                new() { Id = 1, Name = "Controller", Map = map, Pages = new() { controller } },
                new() { Id = 5, Name = "Chief", Map = map, X = 18, Y = 17, Pages = new() { chiefPage } },
            } });
            Frame(12);
            var chief = runner.LookOf(5);
            chief.Behavior = Behavior.From(_ => { });   // (it stays where it is)
            chief.Health = 40; Frame(2);
            int asked = 800;
            bool Holds(int who, int percent, EventPage page = null, int id = 1)
            {
                int yes = ++asked, no = ++asked;
                (page ?? controller).Commands = new() { new("if", null, 21, who, percent, 0, 0), EventCommand.SetSwitch(yes, true), new("else"), EventCommand.SetSwitch(no, true), new("end") };
                if (runner.StartEvent(id) is { } why) throw new InvalidOperationException(why);
                for (int i = 0; i < 60 && runner.Busy; i++) Frame();
                if (runner.Switch(yes) == runner.Switch(no)) throw new InvalidOperationException("The branch went neither way");
                return runner.Switch(yes);
            }
            Check(!Holds(5, 50) && Holds(5, 100), "the branch is not taken at full health, at most 50 %");
            chief.Health = 21; Frame(); bool above = Holds(5, 50); chief.Health = 20; Frame();
            Check(!above && Holds(5, 50) && !Holds(5, 49), "it is at exactly half of it");
            Check(Holds(EventCombat.ThisEvent, 50, chiefPage, 5) && !Holds(EventCombat.ThisEvent, 30, chiefPage, 5), "an enemy's own event asks for its own");
            Check(!Holds(77, 100) && !Holds(EventCombat.Selected, 100), "never true for an enemy that is not there");

            var plan = new EnemyAttackPlan { Range = 0, Phases = { new() { Kind = AttackPhaseKind.Rest, Name = "Calm", Windup = 0, Recovery = 0, Duration = 10, HealthAbove = 50 },
                new() { Name = "Fury", Formation = AttackFormation.Ring, Count = 6, Windup = 2, Duration = 1, Recovery = 5, Damage = 0, HealthAtMost = 50 } } };
            chief.Health = 40; Frame();
            controller.Commands = new() { new("enemyplan", plan.ToJson(), 5, 0) };
            runner.StartEvent(1); Frame(40);
            var calm = runner.TestAttackPlan(chief);
            chief.Health = 20; Frame(40);
            var angry = runner.TestAttackPlan(chief);
            Check(calm is { Emitted: 0, Phase: 0 } && angry is { Emitted: >= 12, Phase: 1 }, $"in the game the second attack begins at half its health ({calm}, then {angry})");
            plan.Phases.RemoveAt(0); chief.Health = 40; Frame();
            controller.Commands = new() { new("enemyplan", plan.ToJson(), 5, 0) };
            runner.StartEvent(1); Frame(40); var waits = runner.TestAttackPlan(chief); chief.Health = 20; Frame(6);
            Check(waits is { Plans: 1, Emitted: 0 } && runner.TestAttackPlan(chief)?.Emitted == 6, "with that attack alone it waits for it, then attacks");

            // beaten long after it was set up
            bool Stands() => Game.Actors.Sprites.Any(a => a.GameType == SpriteId.Octorok && a.IsAlive);
            bool stood = Stands(); chief.Kill(); Frame(200);
            Check(stood && !Stands(), "an event's enemy that is beaten does not come back while Link stays");
            Go(project.Map("Field"), 15, 15); Go(hollow, 15, 17); Frame(12);
            Check(Stands(), "it is there again when he comes back to the map");
        }
        finally
        {
            runner.Use(new());
            GameFolders.UseAssets(before);
            ZeldaRtl.RestoreState(snapshot);
        }
        return results;
    }
}
