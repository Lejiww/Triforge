using Avalonia;
using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

/// <summary>
/// <c>--story</c> (GD Editor 2, phase 3): the game's story as switches and variables of its own (the selector's group
/// "The game's story", their names in the commands' words), the database's Story page (a gate's condition changed,
/// Cancel, OK, undo, redo), the gates' marks on their maps (the pedestal, the barrier, Ganon's Tower), saved and read
/// back; then played by the game's engine: an event writing the game's switch and variable writes the game file's own
/// bytes, and the gates answer the game's story rules.
/// </summary>
internal static partial class SelfTest
{
    private static void Story(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"story {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        Settle();
        var book = w.BookModel;

        // ---------------------------------------------------------------- the selector: the game's story
        var names = new List<string> { "My switch" };
        var game = GameState.Switches.Select(g => (g.Name, g.Words, g.ReadOnly)).ToList();
        var pick = new NamePickWindow("Switch", names, 1, game: game, gameFirst: GameState.First);
        pick.Show(); Settle();
        Check("the selector's groups end with The game's story", pick.TestGroups.LastOrDefault() == "The game's story", string.Join(", ", pick.TestGroups));
        pick.TestGame(1); Settle();
        Check("its second switch: 9002 Uncle gave the sword, its name fixed", pick.TestNameShown == "Uncle gave the sword" && pick.TestNameLocked, pick.TestNameShown);
        pick.TestOk(); Settle();
        Check("chosen: 9002", pick.Chosen == 9002, pick.Chosen.ToString());
        var vars = new NamePickWindow("Variable", new List<string>(), 9001, game: GameState.Variables.Select(g => (g.Name, g.Words, g.ReadOnly)).ToList(), gameFirst: GameState.First);
        vars.Show(); Settle();
        Check("a game's variable shown in its group at once: Chapter", vars.TestNameShown == "Chapter" && vars.TestNameLocked, vars.TestNameShown);
        vars.Close();
        string said = EventCommands.Describe(new EventCommand { Op = "switch", N = new[] { 9002, 9002, 1 } }, book);
        Check("in the commands' words: [9002: Uncle gave the sword]", said.Contains("9002: Uncle gave the sword"), said);

        // ---------------------------------------------------------------- the database's Story page
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle();
            win.ShowCategory("Story"); Settle();
            win.TestGate(StoryRule.MasterSword, GateKind.Switch); Settle();
            win.TestGateValue(StoryRule.MasterSword, 9002, 0);
            win.TestGate(StoryRule.CastleBarrier, GateKind.Always); Settle();
            Snap(win, Path.Combine(folder, "story_database.png"));
            win.Close(); Settle();   // (Cancel)
        };
        Pump(w.EditDatabase()); Settle();
        Check("Cancel: no gate kept", book.Gates == null, book.Gates?.Count.ToString() ?? "");
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle();
            win.ShowCategory("Story"); Settle();
            win.TestGate(StoryRule.MasterSword, GateKind.Switch); Settle();
            win.TestGateValue(StoryRule.MasterSword, 9002, 0);
            win.TestGate(StoryRule.CastleBarrier, GateKind.Always); Settle();
            win.Accept(); Settle();
        };
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        bool two = book.Gates?.Count == 2 && book.Gates.Any(x => x.Rule == "MasterSword" && x.Kind == GateKind.Switch && x.A == 9002) && book.Gates.Any(x => x.Rule == "CastleBarrier" && x.Kind == GateKind.Always);
        Check("OK: the Master Sword opens with switch 9002, the barrier always", two, string.Join("; ", book.Gates?.Select(x => $"{x.Rule} {x.Kind} {x.A}") ?? Array.Empty<string>()));
        Pump(w.UndoStep(true)); Settle();
        Check("undo: the game's gates again", w.BookModel.Gates == null);
        Pump(w.UndoStep(false)); Settle();
        book = w.BookModel;
        Check("redo: both gates back", book.Gates?.Count == 2);

        // ---------------------------------------------------------------- the gates on their maps
        foreach (var (area, rule, words) in new[] { (0x80, StoryRule.MasterSword, "9002: Uncle gave the sword"), (0x1b, StoryRule.CastleBarrier, "Always open"), (0x43, StoryRule.GanonsTower, "opens when Link has the seven crystals") })
        {
            Pump(w.Open(Find(w.Maps, MapKind.Area, area))); w.SetEventMode(true); Settle();
            var mark = w.OpenEvents.FirstOrDefault(e => e.Source is GateRef gr && gr.Rule == rule);
            Check($"area {area:X2}: the gate's mark ({rule}) says when it opens", mark != null && mark.Detail.Contains(words), mark?.Detail ?? string.Join(", ", w.OpenEvents.Select(e => e.Title)));
            if (area == 0x1b && mark != null)
            {
                w.TestChooseEvent(mark.Source); Settle();
                Snap(w, Path.Combine(folder, "story_barrier.png"));
            }
        }

        // ---------------------------------------------------------------- saved, read back
        bool saved = w.Save();
        var back = EventBook.Beside(w.DataPath);
        Check("saved: the gates in zelda3_events.json", saved && back.Gates?.Count == 2 && back.ToJson() == book.ToJson());

        // ---------------------------------------------------------------- played by the game's engine
        var run = GameEngine.Run(() => PlayStory(back));
        Pump(run);
        foreach (var (what, good, detail) in run.Result) Check(what, good, detail);
        Log($"story: {ok} OK, {failed} FAILED");
    }

    private static List<(string, bool, string)> PlayStory(EventBook book)
    {
        var res = new List<(string, bool, string)>();
        void Add((string What, bool Good) x) => res.Add((x.What, x.Good, ""));
        var r = MapEventRunner.Instance;
        book.Events.Add(new ScriptEvent { Id = 900, Name = "Story", Map = "area:2C", X = 0, Y = 0, Pages = { new EventPage { Trigger = EventTrigger.Enter, Commands =
        {
            new EventCommand { Op = "if", N = new[] { 0, 9002, 0 } },
            new EventCommand { Op = "switch", N = new[] { 9002, 9002, 1 } },
            new EventCommand { Op = "variable", N = new[] { 9001, 9001, 0, 0, 1, 0 } },
            new EventCommand { Op = "rupees", N = new[] { 7 } },
            new EventCommand { Op = "end" },
        } } } });
        sram_progress_flags = 0; sram_progress_indicator = 0; link_which_pendants = 0;
        r.Use(book);
        bool swordBefore = Game.Story.RuleHolds(StoryRule.MasterSword);
        Game.World.ModWorlds.Warp(null, 0x2c, 10, 12);
        int rupees = PlayerCharacter.Instance.Rupees;
        for (int f = 0; f < 400 && !(main_module_index == 9 && submodule_index == 0 && f > 30); f++) { ZeldaRtl.RunFrame(0); r.AfterFrame(); }
        for (int f = 0; f < 30; f++) { ZeldaRtl.RunFrame(0); r.AfterFrame(); }
        res.Add(("the event read switch 9002 off, then wrote the game file's bytes: the uncle's sword mark (0x3C6 bit 0), the story's step 1",
            (sram_progress_flags & 1) != 0 && sram_progress_indicator == 1 && PlayerCharacter.Instance.Rupees == rupees + 7,
            $"flags {sram_progress_flags:X2} step {sram_progress_indicator} rupees {rupees} -> {PlayerCharacter.Instance.Rupees}"));
        Add(("read back as the events' switch and variable", r.Switch(9002) && r.Variable(9001) == 1 && !r.Switch(9003)));
        res.Add(("the Master Sword's gate: closed before (no pendants), open with switch 9002 on", !swordBefore && Game.Story.RuleHolds(StoryRule.MasterSword), $"before {swordBefore}"));
        Add(("the castle's barrier: always open (no Master Sword)", Game.Story.RuleHolds(StoryRule.CastleBarrier) && link_sword_type < 2));
        Add(("Ganon's Tower: the game's (no crystals: closed)", !Game.Story.RuleHolds(StoryRule.GanonsTower)));
        link_which_pendants = 7;
        Add(("the pendants read as the game's switches 9012-9014 and the variable Pendants", r.Switch(9012) && r.Switch(9014) && r.Variable(9002) == 3));
        r.SetSwitch(9013, false);
        res.Add(("a pendant taken by a switch: the game file's bits", (link_which_pendants & 7) != 7 && r.Variable(9002) == 2, $"pendants {link_which_pendants:X2}"));
        r.SetVariable(9002, 0);
        Add(("a read-only variable (Pendants) is not written", r.Variable(9002) == 2));
        // no gates: the game's own rules again
        r.Use(new EventBook());
        Add(("a book without gates: the game's own rules again", !Game.Story.RuleHolds(StoryRule.CastleBarrier) && !Game.Story.RuleHolds(StoryRule.MasterSword) == ((link_which_pendants & 7) != 7)));
        r.Reset();
        sram_progress_flags = 0; sram_progress_indicator = 0; link_which_pendants = 0;
        return res;
    }
}
