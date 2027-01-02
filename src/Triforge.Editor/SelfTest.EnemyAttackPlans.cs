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
using ActorSprite = Triforge.Api.Sprite;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EnemyAttackPlansTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException("Attack plans: " + name); log($"PASS Attack plans {++count:00}: {name}"); }
        void Click(Control host, string name) => host.GetVisualDescendants().OfType<Button>().Single(b => b.Name == name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        for (int i = 0; i < EnemyAttackPlan.PresetNames.Length; i++)
        {
            var preset = EnemyAttackPlan.Preset(i);
            Check(preset.Problem() == null && EnemyAttackPlan.Read(preset.ToJson(), out var back, out _) && back.ToJson() == preset.ToJson(), "preset roundtrip: " + preset.Name);
        }
        Check(!EnemyAttackPlan.Preset(0).ControlsActor && !EnemyAttackPlan.Preset(1).ControlsActor
            && EnemyAttackPlan.Preset(2).ControlsActor && EnemyAttackPlan.Preset(3).ControlsActor,
            "projectile presets keep normal movement; lunge presets own movement");
        var heldPlan = EnemyAttackPlan.Preset(1); heldPlan.ControlsActor = true;
        Check(EnemyAttackPlan.Read(heldPlan.ToJson(), out var heldBack, out _) && heldBack.ControlsActor,
            "existing explicit movement ownership survives save and reopen");
        Check(!EnemyAttackPlan.Read("{broken", out _, out _) && !EnemyAttackPlan.Read("null", out _, out _), "malformed plans fail without creating a fallback attack");
        var invalid = EnemyAttackPlan.Preset(0); invalid.Phases[0].Count = 65;
        Check(invalid.Problem() != null, "oversized formations rejected");
        invalid = EnemyAttackPlan.Preset(2); invalid.ControlsActor = false;
        Check(invalid.Problem() == null, "lunges can supplement native movement");
        Check(EventCombat.Problem(new("enemyplan", EnemyAttackPlan.Preset(0).ToJson(), -2, 1)) != null, "waiting on an infinite plan is rejected");

        EnemyAttackPlan One(EnemyAttackPhase p) => new() { Loops = 1, Phases = new() { p } };
        var phase = new EnemyAttackPhase { Formation = AttackFormation.Ring, Count = 8, Windup = 6, Duration = 1, Recovery = 2, Life = 20, Damage = 0, Aim = AttackAim.Fixed };
        var sim = new EnemyAttackSimulation(One(phase));
        for (int i = 0; i < 6; i++) sim.Advance(0, 0, 100, 0);
        Check(sim.Bullets.Count == 0 && sim.Telegraph, "wind-up is visible and harmless");
        sim.Advance(0, 0, 100, 0);
        Check(sim.Emitted.Count == 8 && sim.Emitted.Select(b => b.Angle).Distinct().Count() == 8, "ring distributes eight distinct launch directions");
        for (int i = 0; i < 30; i++) sim.Advance(0, 0, 100, 0);
        Check(sim.SequenceDone && sim.TotalEmitted == 8 && sim.Bullets.Count == 0, "finite plan finishes and bullet lifetime drains its tail");
        phase = new EnemyAttackPhase { Formation = AttackFormation.Spiral, Count = 3, Rotation = 17, Interval = 2, Windup = 0, Duration = 5, Aim = AttackAim.Fixed, Damage = 0 };
        sim = new(One(phase));
        for (int i = 0; i < 5; i++) sim.Advance(0, 0, 100, 0);
        Check(sim.TotalEmitted == 9 && sim.Bullets.Skip(6).Select(b => b.Angle).SequenceEqual(new double[] { 34, 154, 274 }), "spiral rotates every emitted volley");
        phase = new EnemyAttackPhase { Windup = 4, Duration = 1, Formation = AttackFormation.Stream, Aim = AttackAim.LockAtWindup };
        sim = new(One(phase)); sim.Advance(0, 0, 100, 0);
        for (int i = 0; i < 4; i++) sim.Advance(0, 0, 0, 100);
        Check(Math.Abs(sim.Emitted.Single().Angle) < 0.01, "locked aim keeps the telegraphed direction when target dodges");
        phase.Aim = AttackAim.TrackPlayer; sim = new(One(phase)); sim.Advance(0, 0, 100, 0);
        for (int i = 0; i < 4; i++) sim.Advance(0, 0, 0, 100);
        Check(Math.Abs(sim.Emitted.Single().Angle - 90) < 0.01, "tracking aim follows the moving target");
        phase = new EnemyAttackPhase { Formation = AttackFormation.Stream, Windup = 0, Duration = 1, Speed = 16, Acceleration = 1, Curve = 6, Aim = AttackAim.Fixed };
        sim = new(One(phase)); sim.Advance(0, 0, 100, 0); sim.Advance(0, 0, 100, 0);
        Check(sim.Bullets[0].Y > 0 && sim.Bullets[0].Speed > 1, "curved accelerating bullets use the shared flight simulation");
        phase.Shot = -1;
        sim = new(One(phase)); sim.Advance(0, 0, 100, 0); sim.Advance(0, 0, 100, 0);
        Check(sim.Bullets[0].Y == 0 && sim.Bullets[0].Speed == 1, "native launch paths ignore hidden planned-bullet flight settings");
        phase = new EnemyAttackPhase { Formation = AttackFormation.Ring, Count = 64, Interval = 1, Windup = 0, Duration = 100, Life = 900, Damage = 0 };
        sim = new(One(phase)); for (int i = 0; i < 20; i++) sim.Advance(0, 0, 1000, 0);
        Check(sim.Bullets.Count == EnemyAttackSimulation.BulletLimit && sim.Dropped > 0, "dense patterns enforce the live-bullet cap");
        Check(EnemyAttackSimulation.SegmentTouches(-50, 0, 50, 0, 2, new Box(-3, -3, 6, 6))
            && !EnemyAttackSimulation.SegmentTouches(-50, 12, 50, 12, 2, new Box(-3, -3, 6, 6)), "swept bullet collision catches fast crossings without hitting distant targets");
        phase = new EnemyAttackPhase { Kind = AttackPhaseKind.Melee, Melee = MeleePattern.Thrust, Windup = 2, Duration = 10, Reach = 60, Width = 12, Aim = AttackAim.Fixed };
        sim = new(One(phase)); sim.Advance(0, 0, 100, 0);
        Check(!sim.MeleeTouches(new Box(20, -3, 6, 6)), "melee warning cannot damage the target");
        sim.Advance(0, 0, 100, 0); sim.Advance(0, 0, 100, 0);
        Check(sim.MeleeTouches(new Box(20, -3, 6, 6)) && !sim.MeleeTouches(new Box(-25, -3, 6, 6)), "thrust hits only its forward capsule");
        sim.MeleeHit(); Check(!sim.MeleeTouches(new Box(20, -3, 6, 6)), "a melee phase can hit only once");
        phase.Melee = MeleePattern.Lunge; phase.Windup = 0; phase.Travel = 72; phase.Duration = 18;
        sim = new(One(phase)); double moved = 0;
        for (int i = 0; i < 18; i++) { sim.Advance(moved, 0, 100, 0); moved += sim.MoveX; }
        Check(Math.Abs(moved - 72) < 0.01, "lunge timing covers its configured travel exactly");
        var sequence = EnemyAttackPlan.Preset(2); sequence.Loops = 1;
        sim = new(sequence); var phases = new HashSet<int>();
        for (int i = 0; i < sequence.Phases.Sum(p => p.Frames) + 1; i++) { sim.Advance(0, 0, 100, 0); phases.Add(sim.PhaseIndex); }
        Check(sim.SequenceDone && phases.Count == sequence.Phases.Count, "melee combo advances through every phase in order");

        phase = new() { Formation = AttackFormation.Orbit, Count = 4, OrbitRadius = 32, OrbitSpeed = 7, Windup = 0, Duration = 30, Life = 60, Shielded = true, Art = AttackArt.Ice };
        sim = new(One(phase)); sim.Advance(0,0,100,0); sim.Advance(15,20,100,0);
        Check(sim.Bullets.Count == 4 && sim.Shielded && sim.Bullets.All(b => Math.Abs(Math.Sqrt(Math.Pow(b.X-15,2)+Math.Pow(b.Y-20,2))-32)<.001), "orbit follows moving owner and shield is active");
        Check(AttackPixelArt.Sprites(sim).Count() == 8 && AttackPixelArt.Pixels(AttackPixelArt.Sprites(sim).First()).Any(c=>c!=0), "orbit and shield use original pixel sprites");
        phase = new() { Kind = AttackPhaseKind.Maneuver, Maneuver = AttackManeuver.Flank, Speed = 24, SpeedVariation = 12, Windup = 0, Duration = 8 };
        var maneuver = One(phase); maneuver.ControlsActor = false;
        sim = new(maneuver); sim.Advance(0,0,100,0);
        Check(sim.MoveX > 0 && sim.MoveY > 0 && EnemyAttackPlan.Read(maneuver.ToJson(), out var restored, out _) && restored.Phases[0].SpeedVariation == 12, "native AI can add a variable-speed flank phase and save it");
        phase = new() { Formation = AttackFormation.Stream, Flight = AttackFlight.Homing, Windup = 0, Duration = 1, Life = 60, Aim = AttackAim.Fixed };
        sim = new(One(phase)); sim.Advance(0,0,100,0); sim.Advance(0,0,0,100);
        Check(sim.Bullets[0].Angle > 0 && sim.Bullets[0].Angle <= 6, "homing projectile turns gradually toward target");
        phase = new() { Formation = AttackFormation.GapRing, Count=12, Arc=90, Aim=AttackAim.Fixed, Windup=0, Duration=1 };
        sim=new(One(phase)); sim.Advance(0,0,100,0);
        Check(sim.Emitted.Count==12&&sim.Emitted.All(b=>Math.Abs(Math.IEEERemainder(b.Angle,360))>45),"gap ring has a real empty escape lane");
        phase.Formation=AttackFormation.AlternatingFan;phase.Count=4;phase.Arc=60;phase.Duration=3;phase.Interval=2;
        sim=new(One(phase));sim.Advance(0,0,100,0);var firstVolley=sim.Emitted.Select(b=>b.Angle).ToArray();sim.Advance(0,0,100,0);sim.Advance(0,0,100,0);
        Check(sim.Emitted.Count==4&&!sim.Emitted.Select(b=>b.Angle).SequenceEqual(firstVolley),"alternating fan staggers shots");
        phase=new(){Kind=AttackPhaseKind.Projectiles,Formation=AttackFormation.Stream,Aim=AttackAim.Feint,Windup=3,Duration=2,Interval=1,LaunchOffset=12};
        sim=new(One(phase));sim.Advance(0,0,100,0);sim.Advance(0,0,0,100);sim.Advance(0,0,0,100);sim.Advance(0,0,0,100);
        Check(Math.Abs(sim.Emitted.Single().Angle-90)<.01&&Math.Abs(sim.Emitted.Single().Y-12)<.01,"feint reacquires Link and launches from authored muzzle");
        sim.Advance(0,0,-100,0);Check(Math.Abs(sim.Emitted.Single().Angle-90)<.01,"feint locks the true strike rather than chasing indefinitely");
        phase=new(){Formation=AttackFormation.Stream,Aim=AttackAim.Fixed,Flight=AttackFlight.DelayedHoming,SeekDelay=3,TurnRate=2,Windup=0,Duration=1};
        sim=new(One(phase));sim.Advance(0,0,100,0);sim.Advance(0,0,0,100);sim.Advance(0,0,0,100);
        Check(sim.Bullets.Single().Angle==0,"delayed seeking initially travels straight");sim.Advance(0,0,0,100);Check(sim.Bullets.Single().Angle==2,"delayed seeking obeys custom turn rate");
        Check(Colors.ShiftSnes(31,120,0)==31<<5&&Colors.ShiftSnes(31,240,0)==31<<10,"shared palette grade rotates red to green and blue exactly");
        int grey=Colors.ShiftSnes(31,-180,-100);Check((grey&31)==(grey>>5&31)&&(grey&31)==(grey>>10&31)&&Colors.ShiftSnes(-1,90,20)==-1,"desaturation is neutral and sentinel stays untouched");
        var command = EventCommands.Make("enemyplan")[0];
        w.TestCommandWindow = win =>
        {
            win.Show(); Dispatcher.UIThread.RunJobs();
            var planner = PlannerOf(win); var preview = win.GetVisualDescendants().OfType<AttackPlanPreview>().Single();
            CheckBox Movement() => win.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "AttackPlanControlsActor");
            PlannerTab(planner, "AttackPagePlan"); PlannerTab(planner, "AttackGalleryPlans");
            Click(win, "AttackPlanUse2");
            Check(Movement().IsChecked == true, "using a lunge plan enables required movement ownership");
            Click(win, "AttackPlanUse0");
            Check(Movement().IsChecked == false && win.GetVisualDescendants().OfType<TextBlock>().Single(c => c.Name == "AttackPlanMovementHint").Text.Contains("as the game made it"),
                "using a plan of shots restores normal movement with visible explanation");
            int before = planner.Plan.Phases.Count;
            PlannerTab(planner, "AttackGalleryAttacks"); PlannerTab(planner, "AttackPageAttack"); Click(win, "AttackAddSwordslash"); Dispatcher.UIThread.RunJobs();
            Check(planner.Plan.Phases.Count == before + 1, "visual planner adds a melee phase");
            win.GetVisualDescendants().OfType<TextBox>().Single(c => c.Name == "AttackPhaseName").Text = "Testing slash"; Dispatcher.UIThread.RunJobs();
            Click(win, "AttackPhaseDuplicate"); planner.MoveChosen(-1);
            Check(planner.Plan.Phases.Count == before + 2 && planner.Attack.Name == "Testing slash", "phases duplicate and reorder without losing their settings");
            win.GetVisualDescendants().OfType<NumericUpDown>().Single(c => c.Name == "AttackReach").Value = 88;
            Click(win, "AttackPlanRestart"); Click(win, "AttackPlanStep"); Click(win, "AttackPlanStep");
            Check(preview.Simulation.Frame == 2, "frame stepping advances the shared rehearsal clock");
            planner.SeekTo(0, 70);
            Check(preview.Simulation.Frame == 70, "a click in the timeline replays to the selected frame");
            Snap(win, Path.Combine(folder, "attack-plan-editor.png"));
            var only = win.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "AttackSelectedPhaseOnly");
            only.IsChecked = true;
            Check(preview.Simulation.Plan.Phases.Count == 1 && preview.Simulation.Current.Name == "Testing slash", "a selected phase rehearses in isolation without changing the authored sequence");
            preview.Seek(12);
            Snap(win, Path.Combine(folder, "attack-plan-melee.png"));
            only.IsChecked = false;
            Check(preview.Simulation.Plan.Phases.Count == planner.Plan.Phases.Count, "whole-sequence rehearsal restores all phases");
            // Load game-sourced body pictures off the UI thread; wait for the sample once in the fixture.
            for(int i=0;i<100&&!preview.ActorPictureAvailable;i++){Dispatcher.UIThread.RunJobs();Thread.Sleep(10);}
            Check(preview.ActorPictureAvailable,"rehearsal loads real native enemy pictures");
            PlannerTab(planner, "AttackGalleryPlans"); Click(win,"AttackPlanUse7"); Dispatcher.UIThread.RunJobs();
            var countBefore=planner.Plan.Phases.Count; Click(win,"AttackPlanAdd7");
            Check(planner.Plan.Phases.Count==countBefore*2,"append combo preserves prior phases");
            PlannerTab(planner, "AttackPagePlan");
            int timeBefore=preview.Simulation.Plan.Phases.Sum(p=>p.Frames);Click(win,"AttackFaster");
            Check(preview.Simulation.Plan.Phases.Sum(p=>p.Frames)<timeBefore,"combo pace changes all phase timings");
            Click(win,"AttackPlanUse7");preview.Seek(38);Snap(win,Path.Combine(folder,"combat-duelist.png"));
            Click(win,"AttackPlanUse0");PlannerTab(planner, "AttackGalleryAttacks");PlannerTab(planner, "AttackPageAttack");Click(win,"AttackAddSwordslash");
            win.GetVisualDescendants().OfType<TextBox>().Single(c=>c.Name=="AttackPhaseName").Text="Testing slash"; Dispatcher.UIThread.RunJobs();
            win.GetVisualDescendants().OfType<NumericUpDown>().Single(c=>c.Name=="AttackReach").Value=88;
            Check(win.TestOk() == null, "planner saves a valid modular sequence");
        };
        try
        {
            var task = w.TestEditEnemyCommand(command); Pump(task);
            File.WriteAllText(Path.Combine(folder, "attack-plan-saved.json"), command.T);
            Check(task.Result && EnemyAttackPlan.Read(command.T, out var edited, out _) && edited.Phases.Any(p => p.Name == "Testing slash" && p.Reach == 88), "phase edits survive the event command payload");
            var book = new EventBook { Events = { new() { Id = 99, Pages = new() { new() { Commands = { command } } } } } };
            Check(EventBook.FromJson(book.ToJson()).ToJson() == book.ToJson(), "attack plan survives event-book save and reopen");
            string before = command.T;
            w.TestCommandWindow = win => { win.Show(); Dispatcher.UIThread.RunJobs(); Click(win, "AttackAddRest"); win.AskClose = () => Task.FromResult(1); win.TestCancel(); };
            task = w.TestEditEnemyCommand(command); Pump(task);
            Check(!task.Result && command.T == before, "Cancel discards phase-list edits");
            File.WriteAllText(Path.Combine(folder, "attack-plan-example.json"), before);
        }
        finally { w.TestCommandWindow = null; }

        var play = GameEngine.Run(() => PlayAttackPlans(folder)); Pump(play);
        foreach (var (good, name) in play.Result) Check(good, name);
        log($"Attack plans: {count} passed");
    }

    private static List<(bool, string)> PlayAttackPlans(string folder)
    {
        var results = new List<(bool, string)>();
        void Check(bool ok, string text) => results.Add((ok, text));
        var runner = MapEventRunner.Instance; var snapshot = ZeldaRtl.CaptureState();
        void Frame(int count = 1)
        {
            for (int i = 0; i < count; i++)
            {
                GraphicsRegistry.Instance.BeginFrame();
                ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None, Buttons.None));
                runner.AfterFrame(); TextRegistry.Instance.AfterFrame();
                GraphicsRegistry.Instance.SortForDrawing();
            }
        }
        uint[] Capture(string name)
        {
            int side = ZeldaRtl.Env.ppu.extraLeftRight, width = 256 + side * 2;
            var buffer = new byte[width * 240 * 4];
            ZeldaRtl.DrawPpuFrame(buffer, width * 4, Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
            var pixels = new uint[256 * 224];
            for (int y = 0; y < 224; y++) for (int x = 0; x < 256; x++)
            {
                int at = (y * width + x + side) * 4;
                pixels[y * 256 + x] = 0xff000000u | (uint)buffer[at + 2] | (uint)buffer[at + 1] << 8 | (uint)buffer[at] << 16;
            }
            Triforge.Editor.Controls.Png.Write(Path.Combine(folder, name + ".png"), pixels, 256, 224);
            return pixels;
        }
        try
        {
            runner.Use(new EventBook()); sram_progress_indicator = 2;
            Game.World.ModWorlds.Warp(null, 0x2c, 13, 24);
            for (int i = 0; i < 400 && !(main_module_index == 9 && submodule_index == 0 && i > 30); i++) Frame();
            link_player_handler_state = 0; Game.Link.MaxHealth = Game.Link.Health = 160;
            foreach (var s in Game.Actors.Sprites.ToArray()) s.Remove(); Frame(2);
            var controller = new EventPage { Trigger = EventTrigger.Call };
            runner.Use(new EventBook { Events =
            {
                new() { Id = 1, Name = "Attack controller", Map = "area:2C", Pages = new() { controller } },
                new() { Id = 2, Name = "Plan enemy", Map = "area:2C", X = 17, Y = 24, Pages = new() { new() { Trigger = EventTrigger.Call, Sprite = (int)EnemyId.Octorok, GameBehavior = true } } },
            } }); Frame(12);
            var actor = runner.LookOf(2); var previous = actor.Behavior; var look = actor.Look;
            void Begin(params EventCommand[] commands) { controller.Commands = commands.ToList(); if (runner.StartEvent(1) is { } why) throw new InvalidOperationException(why); Frame(); }
            void Run(params EventCommand[] commands) { Begin(commands); for (int i = 0; i < 1800 && runner.Busy; i++) Frame(); if (runner.Busy) throw new InvalidOperationException("Attack plan event did not finish"); }
            EnemyAttackPlan One(EnemyAttackPhase p) => new() { Loops = 1, Range = 0, Phases = new() { p } };
            EventCommand Play(EnemyAttackPlan plan, bool wait = false) => new("enemyplan", plan.ToJson(), 2, wait ? 1 : 0);
            EventCommand Stop() => new("enemyplanstop", "", 2);
            Check(EntityShader.Problem("rgb(b,g,r)")==null&&new EntityMaterial{Shader="rgb(b,g,r)"}.Preview(0xff0000ff)==0xffff0000,
                "safe shader swaps channels on opaque source pixels");
            Check(EntityShader.Problem("System.IO.File.Delete()")!=null&&EntityShader.Problem("rgb(r,g)")!=null&&
                new EntityMaterial{Shader="rgb(b,g,r)"}.Preview(0)==0,"unsafe or malformed shader rejected and empty pixels remain transparent");
            Check(Triforge.Editor.Controls.PixelCanvas.CompositeChecker(0x800000ff,0xff000000)==0xff000080,"preview checker composites partial alpha instead of thresholding");
            var material=new EntityMaterial{Opacity=40,Hue=120,Saturation=0};
            Check(material.Preview(0)==0 && material.Preview(0xff0000ff)==0x6600ff00 &&
                material.Preview(0x800000ff)>>24==51,"entity material uses a transparent mask and hue/opacity on the same source pixels");
            actor.Material=material;Frame(3);
            Check(actor.IsAlive && actor.ActiveLook==null && ZeldaRtl.Env.ppu.extObjs.Any(o=>o.Style is {Opacity:>=0.399f and <=0.401f}),"native enemy is captured and rendered through material opacity");
            Capture("entity-native-material");
            var nativeMaterial=actor.Material;
            Run(new EventCommand("enemymaterial","",2,65,0,-100,10,0,2,70));
            Check(actor.Material is {Opacity:65,Saturation:-100,Effect:EntityPixelEffect.Spectral},"event applies masked material independently of native palette");
            Run(new EventCommand("enemymaterial","",2,-1));
            Check(actor.Material==nativeMaterial,"material restore preserves previous API setting");
            var imported=new Look(new ModImage(2,2,new uint[]{0xff0000ff,0x400000ff,0,0x800000ff}));
            actor.Look=imported;actor.Scale=2;Frame(2);
            Check(ZeldaRtl.Env.ppu.extObjs.Any(o=>o.Style is {Opacity:>=0.399f and <=0.401f} && o.Image.Alpha!=null && o.Image.Alpha.Contains((byte)64) && o.Image.Alpha.Contains((byte)0)),
                "custom image alpha survives scaling, color grading and opacity");
            Capture("entity-imported-material");
            actor.Look=look;actor.Scale=null;actor.Material=null;
            Check(actor.ActiveMaterial==null && !actor.HasMaterial,"clearing material restores unchanged native rendering");
            var palettes=Game.Graphics.SpritePalettes;
            int row=palettes.Of(actor.GameType);
            palettes.SetColors(actor,row,new[]{31});
            palettes.SetHueSaturation(actor,120,0);
            var graded=ModHost.Enemies.ColorsOf(actor.Slot);
            Check(graded!=null&&(graded[row][1]&0x7fff)==31<<5&&graded.All(p=>p[0]==0),"runtime grade transforms all indexed rows, preserves transparency");
            palettes.SetHueSaturation(actor,120,0);
            Check((ModHost.Enemies.ColorsOf(actor.Slot)[row][1]&0x7fff)==31<<5,"repeated runtime hue does not accumulate");
            Run(new EventCommand("enemygrade","",2,240,0,0,0));
            Check((ModHost.Enemies.ColorsOf(actor.Slot)[row][1]&0x7fff)==31<<10,"event grade applies the same transform in live game");
            Run(new EventCommand("enemygrade","",2,0,0,0,0));
            Check((ModHost.Enemies.ColorsOf(actor.Slot)[row][1]&0x7fff)==31<<5,"event restores prior mod grade without touching palette override");
            palettes.ClearHueSaturation(actor);Check(palettes.ColorsSet(actor,row)[0]==31,"clearing grade preserves authored palette");
            palettes.SetColors(actor,row,null);
            var dense = One(new() { Formation = AttackFormation.Ring, Count = 32, Windup = 10, Duration = 90, Interval = 2, Speed = 12, Life = 120, Damage = 0 });
            int actors = Game.Actors.Sprites.Count();
            Run(Play(dense)); Frame(7);
            Check(runner.TestAttackPlan(actor)?.Emitted == 0, "game honors the projectile warning before emitting");
            Frame(24);
            Check(runner.TestAttackPlan(actor) is { Bullets: > 64 } && Game.Actors.Sprites.Count() == actors, "bullet hell exceeds native slot counts without creating native actors");
            var held = runner.TestAttackPlan(actor); Game.Actors.AreHeld = true; Frame(20);
            Check(runner.TestAttackPlan(actor) == held, "holding actors pauses the attack plan and its bullets");
            Game.Actors.AreHeld = false;
            actor.Facing = Facing.Left; Frame(10);
            Check(actor.Facing == Facing.Left, "projectile aim does not force a held enemy through cardinal body poses");
            Run(Stop());
            Check(runner.TestAttackPlan(actor) == null && actor.Behavior == previous && actor.Look == look, "stop clears planned bullets and restores previous control and art");
            var rings = One(new() { Formation = AttackFormation.Ring, Count = 12, Windup = 12, Duration = 90, Interval = 18, Speed = 32, Life = 120, Damage = 0 });
            Run(Play(rings)); Frame(75);
            Check(Capture("planned-bullets-in-game").Count(pixel => Math.Abs((int)(pixel & 255) - 0x58) <= 8 && Math.Abs((int)(pixel >> 8 & 255) - 0xa9) <= 8 && (pixel >> 16 & 255) >= 247) > 64,
                "the game renderer shows the authored bullet color in the actual world frame");
            Run(Stop());
            var finite = One(new() { Windup = 2, Duration = 1, Recovery = 0, Count = 3, Life = 8, Damage = 0 });
            Begin(Play(finite, true), EventCommand.SetSwitch(733, true));
            Check(!runner.Switch(733), "wait holds following commands until the finite plan drains"); Frame(20);
            Check(runner.Switch(733) && runner.TestAttackPlan(actor) == null, "finite plan resumes the event and restores the enemy");
            var melee = One(new() { Kind = AttackPhaseKind.Melee, Melee = MeleePattern.Thrust, Aim = AttackAim.Fixed, Windup = 20, Duration = 12, Recovery = 4, Reach = 72, Width = 22, Damage = 8 });
            void PlaceTarget(int dx, int dy)
            {
                var center = actor.Center; Game.Link.X = center.X + dx - 8; Game.Link.Y = center.Y + dy - 16;
                countdown_for_blink = 0; link_give_damage = 0; link_disable_sprite_damage = 0; Game.Link.Health = 160;
            }
            PlaceTarget(40, 0); Run(Play(melee)); Frame(10);
            Check(Game.Link.Health == 160, "melee telegraph deals no early damage in the engine"); Capture("melee-warning-in-game"); Frame(20);
            Check(Game.Link.Health == 152, "active melee strike deals its authored damage once"); Run(Stop());
            PlaceTarget(40, 0); Run(Play(melee)); Frame(8); PlaceTarget(0, 100); Frame(30);
            Check(Game.Link.Health == 160, "moving out of the telegraphed melee area avoids the hit"); Run(Stop());
            PlaceTarget(40, 0); link_disable_sprite_damage = 1; Run(Play(melee)); Frame(35);
            Check(Game.Link.Health == 160, "scripted attacks respect player invulnerability"); link_disable_sprite_damage = 0; Run(Stop());
            PlaceTarget(40, 0); Game.Link.Floor = 1 - actor.Floor; Run(Play(melee)); Frame(35);
            Check(Game.Link.Health == 160 && runner.TestAttackPlan(actor)?.Phase == 0, "attacks wait across dungeon floors"); Game.Link.Floor = actor.Floor; Run(Stop());
            var aimedBullet = One(new() { Formation = AttackFormation.Stream, Aim = AttackAim.Fixed, Windup = 8, Duration = 1, Recovery = 0, Speed = 64, Radius = 3, Life = 90, Damage = 8 });
            PlaceTarget(48, 0); Run(Play(aimedBullet)); Frame(35);
            Check(Game.Link.Health == 152, "planned bullets deal their authored damage when their path crosses the player"); Run(Stop());
            PlaceTarget(48, 0); Run(Play(aimedBullet)); Frame(7); PlaceTarget(0, 80); Frame(30);
            Check(Game.Link.Health == 160, "dodging a planned bullet's path prevents damage"); Run(Stop());
            var lunge = One(new() { Kind = AttackPhaseKind.Melee, Melee = MeleePattern.Lunge, Aim = AttackAim.Fixed, Windup = 4, Duration = 16, Recovery = 2, Travel = 48, Damage = 0 });
            PlaceTarget(-96, 0); Run(Play(lunge));
            int x = actor.X, y = actor.Y; Frame(20); // wind-up plus active frames; native AI is still suspended
            bool travelled = actor.X >= x && actor.X <= x + 48 && Math.Abs(actor.Y - y) <= 1;
            Frame(8); // recovery ends, then the original AI is allowed to move again
            Check(travelled && actor.Behavior == previous,
                "lunge moves in its planned direction with bounded travel and restores native behavior");
            var native = One(new() { Shot = -1, Formation = AttackFormation.Fan, Count = 3, Windup = 2, Duration = 1, Recovery = 0, Life = 90, Aim = AttackAim.Fixed });
            var shots = new List<ActorSprite>();
            using var spawned = Game.Enemies[EnemyId.FireballZora].Spawned.Subscribe(e => shots.Add((ActorSprite)e.Actor));
            Run(Play(native)); Frame(6);
            Check(shots.Count == 3 && shots.All(s => sprite_E[s.Slot] == 0x54), "plans can launch prepared native projectiles");
            Run(Stop()); Check(shots.All(s => !s.Exists), "stopping a plan removes only its owned native shots");
            PlaceTarget(-96, 0); Run(Play(dense)); Frame(18);
            var external = Behavior.From(_ => { }); actor.Behavior = external; Frame(2);
            Check(runner.TestAttackPlan(actor) == null && actor.Behavior == external, "external behavior replacement cancels the plan without being overwritten");
            actor.Behavior = previous;
            var longPlan = new EnemyAttackPlan { Loops = 1, Range = 0, Phases = Enumerable.Range(0, 3).Select(i => new EnemyAttackPhase { Kind = AttackPhaseKind.Rest, Name = "Long recovery", Duration = 1250, Windup = 0, Recovery = 0 }).ToList() };
            Begin(Play(longPlan, true), EventCommand.SetSwitch(734, true)); Frame(3760);
            Check(runner.Switch(734) && !runner.Busy, "long finite plans are treated as deliberate waits instead of stuck events");
            Run(Play(dense)); Frame(18); actor.Remove(); Frame(2);
            Check(runner.TestAttackPlan(actor) == null, "owner death or removal clears its attack plan");
            runner.Use(new EventBook()); Frame(2);
            foreach (var s in Game.Actors.Sprites.ToArray()) s.Remove();
            Game.Link.X = BG2HOFS_copy2 + 24; Game.Link.Y = BG2VOFS_copy2 + 184;
            var vectors = new (int X, int Y)[] { (48, 13), (37, 29), (13, 48), (-13, 48), (-48, 13), (-48, -13), (-13, -48), (13, -48), (48, -13) };
            int arrowX = BG2HOFS_copy2 + 128, arrowY = BG2VOFS_copy2 + 112;
            for (int n = 0; n < vectors.Length; n++)
            {
                var v = vectors[n];
                var arrow = Game.Projectiles[ProjectileId.Arrow].Spawn(arrowX, arrowY, s =>
                {
                    s.VelocityX = v.X; s.VelocityY = v.Y; s.FaceMovement(); s.Floor = Game.Link.Floor;
                    sprite_E[s.Slot] = 1; // open-flight rendering fixture; native collision is not changed by the look
                });
                Frame(3);
                double heading = Math.Atan2(v.Y, v.X) * 180 / Math.PI;
                var rotated = ZeldaRtl.Env.ppu.extObjs.Where(o => o.Style != null).ToArray();
                var drawn = Capture($"arrow-flight-{n + 1:00}");
                ZeldaRtl.Env.ppu.extObjs.RemoveAll(o => o.Style != null);
                var behind = Capture($"arrow-background-{n + 1:00}");
                ZeldaRtl.Env.ppu.extObjs.AddRange(rotated);
                var pixels = Enumerable.Range(0, drawn.Length).Where(i => drawn[i] != behind[i]).Select(i => (X: (double)(i % 256), Y: (double)(i / 256))).ToArray();
                double axis = 0;
                if (pixels.Length > 0)
                {
                    double cx = pixels.Average(p => p.X), cy = pixels.Average(p => p.Y);
                    double xx = pixels.Sum(p => (p.X - cx) * (p.X - cx)), yy = pixels.Sum(p => (p.Y - cy) * (p.Y - cy)), xy = pixels.Sum(p => (p.X - cx) * (p.Y - cy));
                    axis = Math.Atan2(2 * xy, xx - yy) / 2;
                }
                Check(arrow.IsAlive && ArrowFlightLook.For(arrow) is { } flight && Math.Abs(flight.Heading - heading) < 0.01
                    && pixels.Length > 8 && Math.Abs(Math.Cos(axis - heading * Math.PI / 180)) > 0.96,
                    $"native arrow pixels align with flight at {heading:0.0} degrees");
                int ax = arrow.X, ay = arrow.Y; Frame(8);
                Check(Math.Abs(arrow.X - ax - v.X / 2.0) <= 1 && Math.Abs(arrow.Y - ay - v.Y / 2.0) <= 1,
                    $"rotated arrow retains native movement at {heading:0.0} degrees");
                if (n == 0)
                {
                    arrow.VelocityX = -48; arrow.VelocityY = 13; arrow.FaceMovement(); Frame();
                    Check(ArrowFlightLook.For(arrow) is { } turned && Math.Abs(turned.Heading - Math.Atan2(13, -48) * 180 / Math.PI) < 0.01,
                        "an arrow changing velocity follows its new flight angle");
                }
                if (n == 1)
                {
                    arrow.Timer = 48; sprite_A[arrow.Slot] = 2; Frame(8);
                    Check(ArrowFlightLook.For(arrow) is { } stuck && Math.Abs(stuck.Heading - heading) < 0.01,
                        "wall impact animation keeps the incoming angle during native wobble");
                    arrow.Look = new Look(new ModImage(2, 2, Enumerable.Repeat(0xffffffffu, 4).ToArray()));
                    Check(ArrowFlightLook.For(arrow) == null, "custom arrow artwork keeps ownership of its rendering");
                    arrow.Look = null; sprite_state[arrow.Slot] = 6;
                    Check(ArrowFlightLook.For(arrow) == null, "deflected arrows use their native falling and spinning animation");
                }
                arrow.Remove(); Frame();
            }
            bool cardinal = true;
            foreach (var v in new (int X, int Y)[] { (48, 0), (0, 48), (-48, 0), (0, -48) })
            {
                var arrow = Game.Projectiles[ProjectileId.Arrow].Spawn(arrowX, arrowY, s =>
                {
                    s.VelocityX = v.X; s.VelocityY = v.Y; s.FaceMovement(); s.Floor = Game.Link.Floor; sprite_E[s.Slot] = 1;
                });
                Frame(2); cardinal &= arrow.IsAlive && ArrowFlightLook.For(arrow) == null; arrow.Remove(); Frame();
            }
            Check(cardinal, "arrows already pointing along their flight retain the unchanged native drawing path");
            runner.Use(new EventBook { Events =
            {
                new() { Id = 1, Name = "Arrow controller", Map = "area:2C", Pages = new() { controller } },
                new() { Id = 2, Name = "Blue archer", Map = "area:2C", X = 16, Y = 24, Pages = new() { new() { Trigger = EventTrigger.Call, Sprite = (int)EnemyId.BlueArcher, GameBehavior = true } } },
            } }); Frame(12);
            actor = runner.LookOf(2); actor.Facing = Facing.Right; actor.AiState = 1; actor.Timer = 100;
            var mobile = EnemyAttackPlan.Preset(1); mobile.Loops = 1; mobile.Range = 0;
            mobile.Phases = new() { new() { Name = "Arrow fan", Shot = (int)ProjectileId.Arrow, Formation = AttackFormation.Fan, Count = 3,
                Aim = AttackAim.Fixed, Angle = -24, Arc = 50, Windup = 5, Duration = 90, Interval = 24, Recovery = 0, Life = 60 } };
            Run(Play(mobile));
            var places = new HashSet<(int, int)>(); var nativeFrames = new HashSet<int>();
            bool ownArt = true;
            for (int f = 0; f < 55; f++)
            {
                Frame(); places.Add((actor.X, actor.Y)); nativeFrames.Add(actor.Frame); ownArt &= actor.ActiveLook == null;
                if (f == 24) Capture("native-archer-arrow-fan");
            }
            Check(ownArt && places.Count > 5 && nativeFrames.Count > 1,
                "blue archer keeps its native walking animation and movement while firing an authored fan");
            Run(Stop());
            Check(actor.ActiveLook == null && actor.Behavior == null, "stopping the mobile arrow plan leaves native guard behavior and art intact");
            var overlay = new EnemyAttackPlan { Name = "Guard defense", ControlsActor = false, Range = 0, Loops = 1,
                Phases = new() { new() { Kind = AttackPhaseKind.Maneuver, Maneuver = AttackManeuver.Flank, Windup = 2, Duration = 20, Recovery = 4, Speed = 24, SpeedVariation = 8, Shielded = true },
                new() { Formation = AttackFormation.Orbit, Art = AttackArt.Ice, Count = 4, Windup = 4, Duration = 30, Recovery = 4, Life = 35, OrbitRadius = 30, Damage = 0 },
                new() { Kind = AttackPhaseKind.Melee, Melee = MeleePattern.Claw, Art = AttackArt.Claw, Windup = 4, Duration = 12, Recovery = 4, Damage = 0 } } };
            bool originalShield = actor.Invincible;
            Run(Play(overlay)); Frame(8);
            Check(actor.Invincible && actor.ActiveLook == null, "shielded tactic protects the native actor without changing its look");
            Check(runner.WalkOf(actor) is {Ticks:>0,Frame:not null}, "layered native flank uses a directional stepping presentation");
            Capture("shield-flank-in-game"); Frame(29);
            Check(actor.Invincible == originalShield && runner.TestAttackPlan(actor) is { Bullets: 4 }, "shield restores and four orbiting projectiles survive the tactic transition");
            Capture("orbit-in-game"); Frame(34); Capture("claw-in-game");
            Run(Stop()); Check(actor.Invincible == originalShield && actor.Behavior == null && actor.ActiveLook == null,
                "stopping layered tactics restores native AI, shield state and art");

            // The donor must be prepared as its actual native type, not get another type's update delegate.
            var borrowed = new SpriteVariant((SpriteId)EnemyId.GreenSwordSoldier)
            {
                BehaviorType=(SpriteId)EnemyId.Stalfos, Health=40, ContactDamage=3, PrizePack=4, Speed=150, Scale=1.25,
                Colors=Enumerable.Repeat(0x3e0,15).ToArray()
            };
            borrowed.Register(993);
            Check(borrowed.NativeType==(SpriteId)EnemyId.Stalfos &&
                new SpriteVariant((SpriteId)EnemyId.GreenSwordSoldier) { BehaviorType=(SpriteId)BossId.Ganon }.NativeType==(SpriteId)EnemyId.GreenSwordSoldier,
                "supported native donor resolves while multipart boss is rejected");
            runner.Use(new EventBook { Events =
            {
                new() { Id=1, Name="Borrowed behavior controller", Map="area:2C", Pages=new(){controller} },
                new() { Id=2, Name="Stalfos soldier", Map="area:2C", X=16,Y=24, Pages=new(){new(){Trigger=EventTrigger.Call,Sprite=(int)EnemyId.GreenSwordSoldier,EnemyVariant=993,GameBehavior=true,Material=new EntityMaterial{Opacity=70,Shader="rgb(b,g,r)"}} } },
                new() { Id=3, Name="Ghost NPC", Map="area:2C", X=15,Y=24, Pages=new(){new(){Trigger=EventTrigger.Call,Sprite=(int)SpriteId.KakarikoAdult,GameBehavior=false,Material=new EntityMaterial{Opacity=45}} } },
            }}); Frame(12);
            actor=runner.LookOf(2);
            Check(actor is { IsAlive:true, GameType:SpriteId.Stalfos, Health:40, Scale:1.25 } &&
                SpriteVariant.Of(actor)==borrowed && actor.ActiveLook is EnemySkinLook { Source:SpriteId.GreenSwordSoldier } &&
                actor.Behavior==null,"event variant initializes actual Stalfos AI and keeps soldier look and custom numbers");
            Check(actor.Material is {Opacity:70,Shader:"rgb(b,g,r)"} && runner.LookOf(3)?.Material is {Opacity:45},
                "native and scripted NPC event pages have independent materials");
            Check(palettes.ColorsSet(actor,palettes.Of(actor.GameType))?.All(c=>c==0x3e0)==true,"borrowed look receives independent variant palette");
            int startX=actor.X,startY=actor.Y, startZ=actor.Z;
            bool moved=false; for(int i=0;i<100;i++){Frame();if(actor.X!=startX||actor.Y!=startY||actor.Z!=startZ)moved=true;}
            Check(moved && actor.IsAlive && actor.GameType==SpriteId.Stalfos,"borrowed native behavior actually runs for 100 frames");
            Capture("stalfos-soldier");
            Run(new EventCommand("enemyspawn","",EventCombat.VariantOffset+993,18,24));
            Check(Game.Actors.Sprites.Count(a=>a.IsAlive&&SpriteVariant.Of(a)==borrowed)>=2,"spawn enemy command uses same donor and preserves variant identity");
            actor.Remove(); Frame(2);
            // Test the map placement hook with the same metadata a native area sprite receives.
            int placeX=20,placeY=24, area=Game.Memory.overworld_area_index;
            borrowed.PlaceInArea((AreaId)area,placeX,placeY);
            var placement=Game.Sprites[(SpriteId)EnemyId.GreenSwordSoldier].Spawn(Game.Link.X+48,Game.Link.Y);
            int slot=placement.Slot;
            sprite_N_word[slot]=(ushort)((placeX&15)|((placeY&15)<<4)|((placeX>>4)<<8)|((placeY>>4)<<10));
            Frame(5);
            var fromMap=ActorTable.At(slot);
            Check(fromMap is {IsAlive:true,GameType:SpriteId.Stalfos,Health:40} && SpriteVariant.Of(fromMap)==borrowed &&
                fromMap.ActiveLook is EnemySkinLook {Source:SpriteId.GreenSwordSoldier},"placed sprite chooses donor before native prep, without changing map identity");
            SpriteVariant.ClearAreaPlace((AreaId)area,placeX,placeY);
            fromMap?.Remove(); Frame(2);

            // Previously excluded appearances really instantiate the donor and retain their own source pictures.
            foreach (var (appearance,donor) in new[] {
                (SpriteId.Raven,SpriteId.Stalfos), (SpriteId.Buzzblob,SpriteId.GreenSwordSoldier),
                (SpriteId.Poe,SpriteId.Wizzrobe), (SpriteId.Hinox,SpriteId.Keese),
                (SpriteId.Octorok,SpriteId.Buzzblob), (SpriteId.GreenSwordSoldier,SpriteId.Raven),
                (SpriteId.Gibdo,SpriteId.Kodongo) })
            {
                var mix = new SpriteVariant(appearance) { BehaviorType=donor, Health=60, Material=material };
                var actual = mix.Spawn(Game.Link.X+32, Game.Link.Y+16, a=>a.Floor=Game.Link.Floor);
                Frame(8);
                Check(actual is {IsAlive:true} && actual.GameType==donor && SpriteVariant.Of(actual)==mix
                    && actual.Material==material && actual.ActiveLook is EnemySkinLook skin && skin.Source==appearance && skin.HasPictures,
                    $"{appearance} can borrow {donor} while retaining its real appearance");
                Frame(24);
                Check(actual.Exists && actual.GameType==donor,$"{appearance} with {donor} AI runs safely");
                actual?.Remove(); Frame(2);
            }

        }
        finally { Game.Actors.AreHeld = false; runner.Use(new EventBook()); ZeldaRtl.RestoreState(snapshot); }
        return results;
    }
}
