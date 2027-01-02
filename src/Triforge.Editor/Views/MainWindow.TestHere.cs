using System.Diagnostics;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// Test play (F9, the green button), as RPG Maker's: the game played the normal way, a new game from its start, Link on
/// the project's "Link starts here" tile (the gold star: right click a tile of a map, Set Link's start here). A project
/// with no start (or one on a map gone, or off its map) is refused with why, before anything is made; a project of the
/// real game with no start of its own starts where the game does (its own starting points). The game data being changed,
/// with every change not saved yet, is written as a copy for the test (the game's LauncherData\editor-test\data, its
/// files copied in the background: the editor does not freeze); the game starts with it on a profile of its own
/// (LauncherData\editor-test\profile, its saves made new each time, no mod: the player's profiles and saves are never
/// touched, nor the game data open): the game's own Triforge.Modding.EditorTest (--TF_TESTHERE=start). The editor follows
/// the test (testhere.log, the game's errors): once Link is there it says so; when he cannot be, or the game closes or
/// stalls first, it says why. A test still running is closed for the new one, and with the editor.
/// (<see cref="TestHere"/>, Link put on a tile of the map open: also available from the map context menu.)
/// </summary>
public sealed partial class MainWindow
{
    private Process _testGame;
    private PixelPoint? _lastHover;
    private bool _testMaking;
    private System.Threading.Timer _testWatch;
    private readonly StringBuilder _testErrors = new();
    private MapNode _testRoom;
    private PixelPoint? _testAt;     // the tile asked for the test going on (the self tests' TestHere)
    private bool _testFromStart;     // the test going on plays the game from its start (Test play)
    private Button _testButton;

    /// <summary>The longest wait for Link to be where the test asked (the game's start, the file, the way there).</summary>
    internal static TimeSpan TestTimeout = TimeSpan.FromSeconds(90);

    /// <summary>The game's folder: the editor's (Editor\) parent, where the game is.</summary>
    private static string GameFolder => GameFolderOverride ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ".."));

    // where the player's files are: the game's folder, or the player's own when that one cannot be written to
    private static string PlayerFiles => s_playerFiles ??= Triforge.ZeldaGame.GameFolders.DataOf(GameFolder);
    private static string s_playerFiles;

    /// <summary>The self tests' own game folder (a game, its profiles), else the editor's parent.</summary>
    internal static string GameFolderOverride { get => s_gameFolder; set { s_gameFolder = value; s_playerFiles = null; } }
    private static string s_gameFolder;

    internal static string TestRootOverride;
    private static string TestRoot => TestRootOverride ?? Path.Combine(PlayerFiles, "LauncherData", "editor-test");

    /// <summary>Where Link starts a temporary test: the map open's tile (16 pixels) asked, under the mouse, or its middle.</summary>
    internal (bool Room, int Map, int X, int Y) TestTarget()
    {
        if (_testRoom != null && _testAt is { } start) return (true, _testRoom.Id, start.X, start.Y);
        bool room = _open.Kind == MapKind.Room;
        PixelPoint? c = _testAt ?? (_lastHover is { } h ? EventCell(h) : _evCell ?? (room && _roomCell is { } rc ? new PixelPoint(rc.X / 2, rc.Y / 2) : null));
        int w = _openPicture.Picture.Width / 16, ht = _openPicture.Picture.Height / 16;
        var p = c ?? new PixelPoint(w / 2, ht / 2);
        return (room, _open.Id, Math.Clamp(p.X, 0, w - 1), Math.Clamp(p.Y, 0, ht - 1));
    }

    /// <summary>Why Link cannot start on that tile (a wall all over), or null.</summary>
    internal string WallAt(bool room, int x, int y)
    {
        if (room)
        {
            var a = _openPicture?.Attributes;
            if (a == null || a.Length < 0x1000) return null;
            int[] cells = { y * 2 * 64 + x * 2, y * 2 * 64 + x * 2 + 1, (y * 2 + 1) * 64 + x * 2, (y * 2 + 1) * 64 + x * 2 + 1 };
            if (cells.All(i => i < 0x1000 && Collision(a[i])?.Name == "Wall")) return $"Link cannot start on tile {x}, {y}: it is a wall. Point at the floor (or choose a place) and test again.";
            return null;
        }
        if (!OpenPaints || _tiles == null) return null;
        var t = Painted;
        if (y >= t.GetLength(0) || x >= t.GetLength(1)) return null;
        var types = _tiles.Types(t[y, x]);
        if (types.All(k => TileTypes.Of(k).Name.StartsWith("Wall"))) return $"Link cannot start on tile {x}, {y}: it is a wall. Point at the ground (or choose a place) and test again.";
        return null;
    }

    /// <summary>
    /// Test play: the game played from its start, Link on the project's start tile. False (and why, in the status and a
    /// window) when the project has none, or it cannot start.
    /// </summary>
    public Task<bool> TestPlay()
    {
        if (_testMaking) return Task.FromResult(false);
        if (StartProblem() is { } why)
        {
            TestReport(why);
            return Task.FromResult(false);
        }
        return RunTest(null, true);
    }

    /// <summary>Why the game cannot be tested from the project's start (no "Link starts here" tile...), or null.</summary>
    internal string StartProblem()
    {
        var s = _project.Start;
        if (s == null)
            return EmptyProject
                ? "no map of the project holds Link's start. Open a map, right click the tile where the game begins: Set Link's start here (the gold star)."
                : null;   // (the real game's project: the game's own start)
        if (s.Room is int room)
            return _places.Room(room) != null ? null
                : "Link's start is in a room that is no longer in the project. Open a map, right click the tile where the game begins: Set Link's start here.";
        if (_project.Map(s.Map) is not { } m)
            return "Link's start is on a map that is no longer in the project. Open a map, right click the tile where the game begins: Set Link's start here.";
        if (s.X < 0 || s.Y < 0 || s.X >= m.Width || s.Y >= m.Height)
            return $"Link's start (tile {s.X}, {s.Y}) is off the map \"{m.Name}\" ({m.Width} × {m.Height} tiles). Right click a tile of it: Set Link's start here.";
        return null;
    }

    /// <summary>
    /// (The self tests and tools only.) The game started with the changes, Link taken to a tile of the map open (asked,
    /// under the mouse, else its middle; a wall refused). False (and why, in the status) if it cannot.
    /// </summary>
    internal Task<bool> TestHere(PixelPoint? at = null) => _open == null || _openPicture == null ? Task.FromResult(false) : RunTest(at, false);

    // the copy made in the background, then the game started
    private async Task<bool> RunTest(PixelPoint? at, bool fromStart, MapNode testRoom = null, Func<bool> continueTest = null, int? tryItem = null, Action<string> editCopy = null)
    {
        if (_testMaking) return false;
        string exe = Path.Combine(GameFolder, OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge");
        if (!File.Exists(exe)) { _state.Text = "Test play plays the game beside the editor: it is not there."; return false; }
        _testRoom = testRoom;
        _testAt = at;
        _testFromStart = fromStart;
        if (!fromStart && testRoom == null && _enemyTrial == null)
        {
            var (room, map, x, y) = TestTarget();
            if (WallAt(room, x, y) is { } why) { _state.Text = why; return false; }
        }
        StopTest();   // (a test still running closed first: its files are made again)
        _testMaking = true;
        _state.Text = "Making the test (a copy of the game data with your changes)...";
        try
        {
            if (BeforeTestCopy != null) await BeforeTestCopy();
            await PrepareTestAsync(TestRoot, editCopy);
            if (tryItem.HasValue) TestArguments.Add("--TF_TESTITEM=" + tryItem.Value);
        }
        catch (Exception e) { _state.Text = "The test could not be made: " + e.Message; return false; }
        finally { _testMaking = false; _testRoom = null; _enemyTrial = null; }
        if (continueTest?.Invoke() == false) { _state.Text = "Test cancelled. Continue editing."; return false; }
        var psi = new ProcessStartInfo(exe) { WorkingDirectory = GameFolder, UseShellExecute = false, RedirectStandardError = true };
        foreach (var a in TestArguments) psi.ArgumentList.Add(a);
        if (TestStart != null) { TestStart(psi); return true; }
        _testErrors.Clear();
        try
        {
            _testGame = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _testGame.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (_testErrors) { if (_testErrors.Length < 8000) _testErrors.AppendLine(e.Data); } };
            _testGame.Start();
            _testGame.BeginErrorReadLine();
        }
        catch (Exception e) { _state.Text = "The game could not start: " + e.Message; return false; }
        _state.Text = "Starting the game...";
        WatchTest(_testGame, Path.Combine(TestRoot, "profile", "testhere.log"));
        return true;
    }

    /// <summary>The test running closed (a new one, the editor closing).</summary>
    internal void StopTest()
    {
        _testWatch?.Dispose();
        _testWatch = null;
        try { if (_testGame is { HasExited: false }) { _testGame.Kill(); _testGame.WaitForExit(3000); } } catch { }
        _testGame = null;
    }

    // what the test does, read from its log every half second: Link there, the test failed, the game closed or stalled
    private void WatchTest(Process game, string log)
    {
        var started = DateTime.UtcNow;
        bool ready = false;
        _testGame = game;
        System.Threading.Timer timer = null;
        void Tick()
        {
            if (_testWatch != timer || timer == null) return;   // (stopped meanwhile)
            string[] lines = Array.Empty<string>();
            try { if (File.Exists(log)) using (var f = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var r = new StreamReader(f)) lines = r.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries); }
            catch (IOException) { }
            string Last() => lines.LastOrDefault(l => l.StartsWith("testhere:"))?.Trim()["testhere: ".Length..] ?? "the game did not start its test";
            string done = lines.FirstOrDefault(l => l.StartsWith("testhere: ready"));
            string failed = lines.FirstOrDefault(l => l.StartsWith("testhere: failed: "));
            if (!ready && done != null)
            {
                ready = true;
                _state.Text = (done.Contains("the game's start") ? "Testing: a new game, Link at his start" : "Testing: Link is there " + done.Trim()["testhere: ready: ".Length..].Split(" at frame")[0]) + ". Close the game to come back.";
            }
            if (failed != null) { Finish(); TestReport(failed.Trim()["testhere: failed: ".Length..] + "."); return; }
            if (game.HasExited)
            {
                Finish();
                if (TestCrash(game, Path.Combine(Path.GetDirectoryName(log), "crash-report.txt"), started) is { } crash) { TestReport(crash, "The game stopped on an error."); return; }
                if (ready) { _state.Text = "The test is over."; return; }
                string err;
                lock (_testErrors) err = _testErrors.ToString().Split('\n').FirstOrDefault(l => l.Contains("Exception") || l.Contains("rror"))?.Trim();
                TestReport($"the game closed before Link was there (its last step: {Last()}){(err != null ? ". The game said: " + err : "")}.");
                return;
            }
            if (!ready && DateTime.UtcNow - started > TestTimeout)
            {
                Finish();
                TestReport($"Link was not there after {TestTimeout.TotalSeconds:0} seconds (the last step: {Last()}). The game is left open.");
            }
        }
        void Finish() { timer?.Dispose(); if (_testWatch == timer) _testWatch = null; timer = null; }
        _testWatch?.Dispose();
        timer = _testWatch = new System.Threading.Timer(_ => Dispatcher.UIThread.Post(Tick), null, 500, 500);
    }

    // the game closed on an error nobody caught: its words and where its report is; null: it closed as it should
    private static string TestCrash(Process game, string report, DateTime started)
    {
        int exit = 0;
        try { exit = game.ExitCode; } catch (InvalidOperationException) { }
        string said = null;
        try
        {
            // (the report of this test, not of one before: its error is the line after the game's frame)
            if (File.Exists(report) && File.GetLastWriteTimeUtc(report) >= started.AddSeconds(-2))
                said = File.ReadLines(report).SkipWhile(l => !l.StartsWith("Game:")).Skip(1).FirstOrDefault(l => l.Trim().Length > 0)?.Trim();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return said != null ? $"{said}\n\nIts report: {report}" : exit != 0 ? $"It left no report (code {exit})." : null;
    }

    /// <summary>"The test failed because...": in the status and in a window (the self tests: theirs).</summary>
    private void TestReport(string why, string title = "The test cannot start:")
    {
        _state.Text = "Test play: " + (title.EndsWith('.') ? title + " " : "") + why.Split('\n')[0];
        if (TestReported != null) { TestReported(why); return; }
        _ = Dialogs.Ask(this, "Test play", title + " " + why, "OK");
    }

    private List<string> TestArguments = new();

    /// <summary>The test's game data (a copy with every change) and profile (new saves) made; the game's arguments.</summary>
    internal string PrepareTest(string root)
    {
        CopyForTest(root);
        return FinishTest(root);
    }

    private async Task PrepareTestAsync(string root, Action<string> editCopy)
    {
        await Task.Run(() => CopyForTest(root));
        FinishTest(root, editCopy);
    }

    // the slow part, away from the window: the game data's folder copied (its tables, its database and pictures, its
    // events, its title clip), the profile's saves and mods made new (none: the game as it is)
    private void CopyForTest(string root)
    {
        string dataDir = Path.Combine(root, "data"), profile = Path.Combine(root, "profile");
        if (Directory.Exists(dataDir)) Directory.Delete(dataDir, true);
        Directory.CreateDirectory(dataDir);
        CopyFolder(Path.GetDirectoryName(_data.DataPath), dataDir);
        foreach (var d in new[] { "saves", "Mods" })
            if (Directory.Exists(Path.Combine(profile, d))) Directory.Delete(Path.Combine(profile, d), true);
        Directory.CreateDirectory(profile);
        File.Delete(Path.Combine(profile, "testhere.log"));
        File.Delete(Path.Combine(profile, Triforge.Api.PuzzleMonitor.FileName));
    }

    // the changes written into the copy (the editor's models: on the window's thread), the game's arguments
    private string FinishTest(string root, Action<string> editCopy = null)
    {
        string dataDir = Path.Combine(root, "data"), profile = Path.Combine(root, "profile");
        string data = Path.Combine(dataDir, Path.GetFileName(_data.DataPath));
        WriteTestRomJson(dataDir, root);
        WriteDataInto(data);
        editCopy?.Invoke(data);
        if (_sceneTest is {} replay)
        {
            var copy=Triforge.Api.EventBook.Beside(data);
            PrepareSceneReplay(copy,replay.Id,replay.Setup);
            copy.WriteBeside(data);
        }
        // (the changes still to save: the editor's dot stays)
        if (_testFromStart)
        {
            TestArguments = new() { "--profile", profile, "--assets", data, "--TF_TESTHERE=start", "--TF_NOTOASTS=1" };
            return "start";
        }
        if (_enemyTrial is { } trial)
        {
            TestArguments = new() { "--profile", profile, "--assets", data, "--TF_TESTHERE=" + TrialPlaceOf(int.Parse(trial.Split(':')[0])), "--TF_TESTENEMY=" + trial, "--TF_TESTNAME=The fight", "--TF_NOTOASTS=1" };
            return TrialPlaceOf(int.Parse(trial.Split(':')[0]));
        }
        var (room, map, x, y) = TestTarget();
        string at = $"{(room ? "r" : _open?.Kind == MapKind.Field ? "m" : "a")}:{map:X}:{x}:{y}:{Math.Clamp(_spriteStep, 0, 2)}{(room && MapCatalog.IsDarkWorldRoom(map) ? ":d" : "")}";
        TestArguments = new() { "--profile", profile, "--assets", data, "--TF_TESTHERE=" + at, "--TF_NOTOASTS=1" };
        if (_testRoom != null) TestArguments.Add("--TF_TESTKIT=magic=128;keys=3;bigkeys=1;items=Lamp:1,FireRod:1");
        if ((_testRoom ?? _open)?.Name is { Length: > 0 } name) TestArguments.Add("--TF_TESTNAME=" + name);
        return at;
    }

    /// <summary>
    /// The test's copy said changed by the editor, made from the game data open (its rom.json: edited, its base the game
    /// data open, as a path from the test's folder): the game then knows the original game's placed sprites, and a sprite
    /// put where the original does not place it is drawn with its own graphics (GameDatabase.OriginalData, SpriteFit),
    /// as when the game data itself is played.
    /// </summary>
    private void WriteTestRomJson(string dataDir, string root)
    {
        var json = new System.Text.Json.Nodes.JsonObject();
        string own = Path.Combine(Path.GetDirectoryName(_data.DataPath), "rom.json");
        try { if (File.Exists(own) && System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(own)) is System.Text.Json.Nodes.JsonObject o) json = o; }
        catch { }
        json["edited"] = true;
        json["base"] = Path.GetRelativePath(root, Path.GetDirectoryName(Path.GetFullPath(_data.DataPath)));
        File.WriteAllText(Path.Combine(dataDir, "rom.json"), json.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    }

    private static void CopyFolder(string from, string to) =>
        CopyTree(from, to, name => name.Equals("rom.json", StringComparison.OrdinalIgnoreCase) || name.Contains(".broken-"));

    // ---- the self test's hands
    internal Action<ProcessStartInfo> TestStart;
    internal Func<Task> BeforeTestCopy;
    internal Action<string> TestReported;
    internal IReadOnlyList<string> TestArgs => TestArguments;
    internal PixelPoint? LastHover { get => _lastHover; set => _lastHover = value; }
    internal void TestWatch(Process game, string log) => WatchTest(game, log);
    internal bool TestWatched => _testWatch != null;
}
