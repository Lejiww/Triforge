using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Triforge.DevPanel;

/// <summary>
/// The dev panel's window: while the game starts, its steps (started, mods built, copied, loaded, running) with the
/// build's lines live; then the log (the mods' log, the build's, the engine's, the panel's), searched and filtered by
/// level and source, and the game driven from the toolbar (rebuild, restart, stop, pause, turbo, reset, inspector,
/// screenshot, data applied again, state slots, the folders).
/// </summary>
public partial class MainWindow : Window, INotifyPropertyChanged
{
    private const int MaxLines = 200000;

    private readonly GameLink _link;
    private readonly ConcurrentQueue<Action> _todo = new();
    private readonly ObservableCollection<LogEntry> _lines = new();
    private readonly ListCollectionView _view;
    private readonly ObservableCollection<SourceFilter> _sources = new();
    private readonly Dictionary<string, SourceFilter> _sourceByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly ObservableCollection<ModRow> _mods = new();
    private readonly Step _stepStarted = new() { Title = "Game started" };
    private readonly Step _stepBuild = new() { Title = "Mods built" };
    private readonly Step _stepCopy = new() { Title = "Mods copied" };
    private readonly Step _stepLoad = new() { Title = "Mods loaded" };
    private readonly Step _stepRunning = new() { Title = "Game running" };
    private readonly Stopwatch _launchClock = Stopwatch.StartNew();
    private readonly DispatcherTimer _timer;
    private long _index;
    private int _infos, _warnings, _errors, _slot;
    private bool _running, _crashed, _buildFailed, _launching = true, _follow = true;
    private string _modsDir, _gameDir;
    private Regex _search;
    private ScrollViewer _scroll;

    public event PropertyChangedEventHandler PropertyChanged;

    public MainWindow(string pipe)
    {
        InitializeComponent();
        _view = (ListCollectionView)CollectionViewSource.GetDefaultView(_lines);
        _view.Filter = o => Shown((LogEntry)o);
        LogList.ItemsSource = _view;
        SourcesList.ItemsSource = _sources;
        ModsList.ItemsSource = _mods;
        StepsList.ItemsSource = new[] { _stepStarted, _stepBuild, _stepCopy, _stepLoad, _stepRunning };
        _stepStarted.State = StepState.Active;
        Source("loader");
        Source("build");
        Source("engine").Shown = false;   // the engine's own diagnostics: many lines, rarely a mod maker's
        Settings.Load(this);

        _link = new GameLink(pipe);
        _link.Received += m => _todo.Enqueue(() => OnMessage(m));
        _link.Linked += on => _todo.Enqueue(() => OnLinked(on));
        _link.Exited += code => _todo.Enqueue(() => OnExited(code));
        _link.Start();

        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Background, (_, _) => Pump(), Dispatcher);
        _timer.Start();
        Loaded += (_, _) =>
        {
            _scroll = FindChild<ScrollViewer>(LogList);
            if (_scroll != null)
                _scroll.ScrollChanged += LogScrolled;
            TestHooks.Start(this);
        };
        Closing += (_, _) => Settings.Save(this);
        StateChanged += (_, _) => MaxGlyph.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        PreviewKeyDown += KeyPressed;
        Panel("The panel listens for the game.");
        UpdateButtons();
    }

    // --- bindings of the lines' template

    /// <summary>The search, marked in the lines (null: none).</summary>
    public Regex SearchRegex => _search;

    public bool ShowTimes => TimeToggle.IsChecked == true;

    public TextWrapping LineWrap => WrapToggle.IsChecked == true ? TextWrapping.Wrap : TextWrapping.NoWrap;

    private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    // --- what the game says

    private void Pump()
    {
        int n = 0;
        while (n++ < 5000 && _todo.TryDequeue(out var a))
            a();
        if (_launching)
            LaunchTime.Text = $"{_launchClock.Elapsed.TotalSeconds:0.0} s";
    }

    private void OnLinked(bool on)
    {
        LinkDot.Fill = (Brush)FindResource(on ? "Ok" : "Faint");
        LinkText2.Text = on ? "linked to the game" : "not linked";
        UpdateButtons();
    }

    private void OnMessage(JsonElement m)
    {
        string t = Str(m, "t");
        switch (t)
        {
            case "hello": Hello(m); break;
            case "log": Log(Str(m, "src"), (Level)Int(m, "lvl"), Str(m, "msg"), Str(m, "detail"), Str(m, "time")); break;
            case "phase": Phase(Str(m, "text"), m.TryGetProperty("frac", out var f) ? f.GetDouble() : 0); break;
            case "mods": ModsLoaded(m.GetProperty("list")); break;
            case "running": Running(); break;
            case "status": Status(m); break;
            case "shot":
                string path = Str(m, "path");
                Add("panel", Level.Info, $"Screenshot saved: {path}", null);
                break;
            case "crash":
                _crashed = true;
                Add("crash", Level.Error, "The game crashed: " + Str(m, "msg"), Str(m, "detail"));
                SetState("Crashed", "Bad");
                Fail(_running ? _stepRunning : CurrentStep());
                break;
            case "waiting": Waiting(Bool(m, "on"), Int(m, "errors")); break;
            case "bye": SetState("Closing", "Dim"); break;
        }
    }

    private void Hello(JsonElement m)
    {
        _link.Exe = Str(m, "exe");
        _link.Dir = Str(m, "dir");
        // the first game's arguments are kept: a game restarted without its build still rebuilds on Rebuild
        if (_link.Args.Length == 0)
            _link.Args = m.TryGetProperty("args", out var a) ? a.EnumerateArray().Select(x => x.GetString()).ToArray() : Array.Empty<string>();
        bool builds = m.TryGetProperty("args", out var now) && now.EnumerateArray().Any(x => x.GetString() == "--build");
        _modsDir = Str(m, "mods");
        _gameDir = _link.Dir;
        _link.Watch(Int(m, "pid"));
        SessionText.Text = $"{SessionName()}  ·  Triforge pid {Int(m, "pid")}  ·  API {Str(m, "api")}";
        Debugger(m.TryGetProperty("debugger", out var d) && d.GetBoolean());
        _stepStarted.State = StepState.Done;
        _stepStarted.Detail = Path.GetFileName(_link.Exe ?? "");
        _stepBuild.State = builds ? StepState.Waiting : StepState.Skipped;
        if (!builds)
        {
            _stepBuild.Detail = "started without a build";
            _stepCopy.State = StepState.Skipped;
            _stepCopy.Detail = "the mods as last built";
        }
        SetState("Starting", "Gold");
        Launch("Starting the game", "Triforge answered: loading...");
        UpdateButtons();
    }

    private void Phase(string text, double fraction)
    {
        if (text == "Building the mods")
        {
            _stepBuild.State = StepState.Active;
            _stepBuild.Detail = "dotnet build " + Path.GetFileName(Arg("--build") ?? "");
            SetState("Building", "Gold");
            Launch("Building the mods", _stepBuild.Detail);
            return;
        }
        if (_stepBuild.State == StepState.Active)
            BuildFinished();
        if (_stepLoad.State != StepState.Active && _stepLoad.State != StepState.Done)
        {
            _stepLoad.State = StepState.Active;
            SetState("Loading", "Gold");
        }
        _stepLoad.Detail = text;
        _stepLoad.Progress = fraction;
        Launch("Loading the mods", text, fraction);
    }

    // the problems' screen: the game waits for the player (or the panel's Continue)
    private void Waiting(bool on, int errors)
    {
        WaitButtons.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (!on)
        {
            SetState("Loading", "Gold");
            return;
        }
        SetState("Waiting", "Warn");
        _stepLoad.State = StepState.Failed;
        _stepLoad.Detail = $"{errors} error{(errors == 1 ? "" : "s")}: the game waits on its loading screen";
        _launching = false;
        LaunchProgress.IsIndeterminate = false;
        LaunchProgress.Value = 1;
        LaunchTitle.Text = errors == 1 ? "A mod has a problem" : "The mods have problems";
        LaunchTitle.Foreground = (Brush)FindResource("Warn");
        LaunchDetail.Text = "The game waits on its loading screen. Continue starts it anyway (Enter there does the same).";
        LogList.SelectedItem = null;
        NextError(-1);   // the newest error
    }

    private void ContinueClick(object sender, RoutedEventArgs e)
    {
        _link.Send("continue");
        WaitButtons.Visibility = Visibility.Collapsed;
        _launching = true;
        Launch("Starting the game", "the mods that failed stay off");
    }

    private string _session;

    // what the panel watches: the solution (or the folder the mods are built in)
    private string SessionName()
    {
        if (_session != null)
            return _session;
        string build = Arg("--build");
        if (build != null)
            return _session = Path.GetFileName(build);
        string dir = _modsDir?.TrimEnd('\\', '/');
        for (int i = 0; i < 3 && dir != null; i++)
        {
            string name = Path.GetFileName(dir);
            if (name is not ("Mods" or ".triforge"))
                return _session = name;
            dir = Path.GetDirectoryName(dir);
        }
        return _session = "Triforge";
    }

    private void BuildFinished()
    {
        _stepBuild.State = _buildFailed ? StepState.Failed : StepState.Done;
        _stepBuild.Detail = _buildFailed ? "the build failed: the mods as last built" : "built";
        // the build put each mod in the mods' folder: what is there now
        _stepCopy.State = StepState.Done;
        _stepCopy.Detail = string.Join(", ", ModFolders().Select(d => $"{Path.GetFileName(d)} ({FilesOf(d)})"));
    }

    private void ModsLoaded(JsonElement list)
    {
        if (_stepBuild.State == StepState.Active)
            BuildFinished();
        if (_stepCopy.State == StepState.Waiting)
        {
            _stepCopy.State = StepState.Done;
            _stepCopy.Detail = string.Join(", ", ModFolders().Select(d => Path.GetFileName(d)));
        }
        _mods.Clear();
        foreach (var e in list.EnumerateArray())
        {
            string id = Str(e, "id");
            var src = Source(id);
            var row = new ModRow
            {
                Id = id, Name = Str(e, "name"), Version = Str(e, "version"), Ok = e.GetProperty("ok").GetBoolean(),
                Problem = Str(e, "problem"), Folder = Str(e, "folder"), Files = FilesOf(Str(e, "folder")), Brush = src.Brush,
                Errors = _lines.Count(l => l.Source == id && l.IsError), Warnings = _lines.Count(l => l.Source == id && l.IsWarning),
            };
            _mods.Add(row);
        }
        NoMods.Visibility = _mods.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_mods.Count == 0)
            NoMods.Text = "No mod in " + _modsDir;
        bool bad = _mods.Any(x => !x.Ok);
        _stepLoad.State = bad ? StepState.Failed : StepState.Done;
        _stepLoad.Detail = $"{_mods.Count(x => x.Ok)} of {_mods.Count} running";
    }

    private void Running()
    {
        _running = true;
        _stepRunning.State = StepState.Done;
        _stepRunning.Detail = $"in {_launchClock.Elapsed.TotalSeconds:0.0} s";
        Add("panel", Level.Info, $"The game runs ({_launchClock.Elapsed.TotalSeconds:0.0} s after the start).", null);
        SetState("Running", "Ok");
        FoldLaunch();
        UpdateButtons();
    }

    private void Status(JsonElement m)
    {
        string place = Str(m, "place"), dungeon = Str(m, "dungeon");
        PlaceText.Text = place.Length == 0 ? "(not in the world)" : dungeon.Length == 0 ? place : $"{place} · {dungeon}";
        LinkText.Text = $"x {Int(m, "x")}  y {Int(m, "y")}";
        int hp = Int(m, "hp"), max = Int(m, "maxHp");
        HealthText.Text = max == 0 ? "-" : $"♥ {hp / 8.0:0.##} / {max / 8}";
        RupeesText.Text = Int(m, "rupees").ToString();
        FrameText.Text = $"{m.GetProperty("frame").GetUInt32()}  (module {Int(m, "module")})";
        bool paused = Bool(m, "paused"), turbo = Bool(m, "turbo");
        FpsText.Text = paused ? "paused" : $"{Int(m, "fps")}{(turbo ? " · turbo" : "")}";
        string screen = Str(m, "screen");
        ScreenText.Text = screen.Length == 0 ? "the game" : screen;
        PauseButton.IsChecked = paused;
        TurboButton.IsChecked = turbo;
        InspectorButton.IsChecked = Bool(m, "inspector");
        Debugger(Bool(m, "debugger"));
    }

    private void OnExited(int code)
    {
        if (!_running && !_launching && _stateText == "Stopped")
            return;   // told twice
        _running = false;
        string how = code == int.MinValue ? "" : $" (exit code {code})";
        Add("panel", code == 0 || code == int.MinValue ? Level.Info : Level.Error, $"The game closed{how}.", null);
        if (_crashed || code != 0 && code != int.MinValue)
            SetState("Crashed", "Bad");
        else
            SetState("Stopped", "Dim");
        WaitButtons.Visibility = Visibility.Collapsed;
        if (_launching)
            Fail(CurrentStep());
        else if (LaunchCard.Visibility == Visibility.Visible)
        {
            LaunchTitle.Text = "The game stopped";
            LaunchTitle.Foreground = (Brush)FindResource("Dim");
            LaunchDetail.Text = "before it ran: Restart or Rebuild starts it again";
        }
        UpdateButtons();
    }

    // --- the log

    private void Log(string src, Level level, string msg, string detail, string time)
    {
        if (src == "build")
        {
            if (msg.Contains(": warning "))
                level = Level.Warning;   // the game keeps them as information; here they stand out
            if (level == Level.Error)
                _buildFailed = true;
            if (_stepBuild.State == StepState.Active)
                Launch("Building the mods", msg);
        }
        Add(src, level, msg, detail, time);
        var mod = _mods.FirstOrDefault(x => string.Equals(x.Id, src, StringComparison.OrdinalIgnoreCase));
        if (mod != null)
        {
            if (level == Level.Error) mod.Errors++;
            if (level == Level.Warning) mod.Warnings++;
        }
    }

    private void Panel(string msg) => Add("panel", Level.Info, msg, null);

    private void Add(string src, Level level, string msg, string detail, string time = null)
    {
        var s = Source(src);
        s.Count++;
        var e = new LogEntry
        {
            Index = _index++, Time = time ?? DateTime.Now.ToString("HH:mm:ss.fff"), Source = src, Level = level, Message = msg ?? "",
            Detail = detail, SourceBrush = s.Brush,
        };
        if (_lines.Count >= MaxLines)
            _lines.RemoveAt(0);
        _lines.Add(e);
        switch (level)
        {
            case Level.Error: _errors++; break;
            case Level.Warning: _warnings++; break;
            default: _infos++; break;
        }
        Counts();
        if (_follow && Shown(e))
            ScrollToEnd();
        EmptyText.Visibility = Visibility.Collapsed;
    }

    private bool _scrollQueued;

    private void ScrollToEnd()
    {
        if (_scrollQueued)
            return;
        _scrollQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _scrollQueued = false;
            _scroll?.ScrollToBottom();
        });
    }

    private void Counts()
    {
        InfoCount.Text = $"Info {_infos}";
        WarnCount.Text = $"Warnings {_warnings}";
        ErrorCount.Text = $"Errors {_errors}";
        LinesText.Text = $"{_view.Count} of {_lines.Count} lines shown";
    }

    private bool Shown(LogEntry e) => Kept(e) && (_search == null || OnlyMatchesToggle.IsChecked != true || Found(e));

    private bool Found(LogEntry e) => _search.IsMatch(e.Message) || e.HasDetail && _search.IsMatch(e.Detail);

    // shown by its level and its source (the search apart)
    private bool Kept(LogEntry e)
    {
        if (e.Level == Level.Info && InfoToggle.IsChecked != true || e.Level == Level.Warning && WarnToggle.IsChecked != true || e.Level == Level.Error && ErrorToggle.IsChecked != true)
            return false;
        return !(_sourceByName.TryGetValue(e.Source, out var s) && !s.Shown);
    }

    private static readonly string[] kPalette = { "#7FD4FF", "#FF8FC8", "#A6E36E", "#FFB86B", "#C3A6FF", "#6EE7C8", "#FF7F7F", "#E3D46E", "#8FA8FF", "#F2A0FF" };

    private SourceFilter Source(string name)
    {
        name ??= "?";
        if (_sourceByName.TryGetValue(name, out var s))
            return s;
        string color = name switch
        {
            "loader" => "#F2A52B", "build" => "#D8D0C2", "engine" => "#7C7896", "panel" => "#B48CFF", "crash" => "#FF8A6A",
            _ => kPalette[(int)((uint)StableHash(name) % kPalette.Length)],
        };
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        s = new SourceFilter { Name = name, Brush = brush };
        _sourceByName[name] = s;
        _sources.Add(s);
        return s;
    }

    private static int StableHash(string s)
    {
        int h = 17;
        foreach (char c in s.ToLowerInvariant())
            h = h * 31 + c;
        return h;
    }

    private void Refilter()
    {
        _view.Refresh();
        Counts();
        SearchCount.Text = _search == null ? "" : $"{_lines.Count(l => Kept(l) && Found(l))} found";
        if (_follow)
            ScrollToEnd();
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        BuildSearch();
        Refilter();
    }

    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        BuildSearch();
        Refilter();
    }

    private void BuildSearch()
    {
        string q = SearchBox.Text;
        Regex r = null;
        if (q.Length != 0)
        {
            var opt = (CaseToggle.IsChecked == true ? RegexOptions.None : RegexOptions.IgnoreCase) | RegexOptions.CultureInvariant;
            try { r = new Regex(RegexToggle.IsChecked == true ? q : Regex.Escape(q), opt, TimeSpan.FromMilliseconds(50)); }
            catch (ArgumentException) { r = null; }   // a regular expression being typed
        }
        SearchBox.Foreground = (Brush)FindResource(q.Length != 0 && r == null ? "Bad" : "Text");
        _search = r;
        Raise(nameof(SearchRegex));
    }

    private void LogScrolled(object sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange != 0 || e.VerticalChange == 0)
            return;   // lines added, not a scroll by hand
        bool atEnd = _scroll.VerticalOffset >= _scroll.ScrollableHeight - 2;
        _follow = atEnd;
        FollowToggle.IsChecked = atEnd;
    }

    private void FollowClick(object sender, RoutedEventArgs e)
    {
        _follow = FollowToggle.IsChecked == true;
        if (_follow)
            ScrollToEnd();
    }

    private void TimeClick(object sender, RoutedEventArgs e) => Raise(nameof(ShowTimes));

    private void WrapClick(object sender, RoutedEventArgs e) => Raise(nameof(LineWrap));

    private void NextErrorClick(object sender, RoutedEventArgs e) => NextError(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1);

    private void NextError(int dir)
    {
        var shown = _view.Cast<LogEntry>().ToList();
        if (shown.Count == 0)
            return;
        int from = LogList.SelectedItem is LogEntry sel ? shown.IndexOf(sel) : dir > 0 ? -1 : shown.Count;
        for (int k = 1; k <= shown.Count; k++)
        {
            int i = ((from + dir * k) % shown.Count + shown.Count) % shown.Count;
            if (shown[i].IsError)
            {
                _follow = false;
                FollowToggle.IsChecked = false;
                LogList.SelectedItem = shown[i];
                LogList.ScrollIntoView(shown[i]);
                shown[i].Expanded = shown[i].HasDetail;
                return;
            }
        }
        Panel("No error in the lines shown.");
    }

    private void LogDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (LogList.SelectedItem is not LogEntry l)
            return;
        if (l.HasDetail)
            l.Expanded = !l.Expanded;
        else if (l.Source == "panel" && l.Message.StartsWith("Screenshot saved: "))
            Open(l.Message["Screenshot saved: ".Length..]);
        else if (FilePlace(l.Message) is { } file)
            Open(file);
    }

    // a build line's file (path(line,col): error ...): opened
    private static string FilePlace(string msg)
    {
        var m = Regex.Match(msg, @"^(?<f>[A-Za-z]:\\[^(]+?)\((?<l>\d+),\d+\)");
        return m.Success && File.Exists(m.Groups["f"].Value) ? m.Groups["f"].Value : null;
    }

    private void LogKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            CopySelectedClick(null, null);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && LogList.SelectedItem is LogEntry l && l.HasDetail)
            l.Expanded = !l.Expanded;
    }

    private IEnumerable<LogEntry> Selected() => LogList.SelectedItems.Cast<LogEntry>().OrderBy(l => l.Index);

    private void CopySelectedClick(object sender, RoutedEventArgs e) => Copy(Selected().Select(l => l.ToString()));

    private void CopyDetailsClick(object sender, RoutedEventArgs e) => Copy(Selected().Select(l => l.WithDetail));

    private void CopyClick(object sender, RoutedEventArgs e) => Copy(_view.Cast<LogEntry>().Select(l => l.WithDetail));

    private void Copy(IEnumerable<string> lines)
    {
        string text = string.Join(Environment.NewLine, lines);
        if (text.Length == 0)
            return;
        try { Clipboard.SetText(text); }
        catch (Exception) { }
    }

    private void ExportClick(object sender, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.SaveFileDialog { FileName = $"triforge_{DateTime.Now:yyyyMMdd_HHmmss}.log", Filter = "Log (*.log)|*.log|Text (*.txt)|*.txt" };
        if (d.ShowDialog(this) == true)
            File.WriteAllLines(d.FileName, _view.Cast<LogEntry>().Select(l => l.WithDetail));
    }

    private void ClearClick(object sender, RoutedEventArgs e) => ClearLog();

    private void ClearLog()
    {
        _lines.Clear();
        _infos = _warnings = _errors = 0;
        foreach (var s in _sources)
            s.Count = 0;
        foreach (var m in _mods)
            m.Errors = m.Warnings = 0;
        Counts();
        EmptyText.Visibility = Visibility.Visible;
    }

    private void SourceSolo(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is SourceFilter s)
            Solo(s.Name);
        e.Handled = true;
    }

    // only this source; again: every source
    private void Solo(string name)
    {
        bool already = _sources.All(x => x.Shown == string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        foreach (var x in _sources)
            x.Shown = already ? x.Name != "engine" : string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase);
        Refilter();
    }

    private void OnlySourceClick(object sender, RoutedEventArgs e)
    {
        if (LogList.SelectedItem is LogEntry l)
            Solo(l.Source);
    }

    private void HideSourceClick(object sender, RoutedEventArgs e)
    {
        if (LogList.SelectedItem is LogEntry l)
        {
            Source(l.Source).Shown = false;
            Refilter();
        }
    }

    private void AllSourcesClick(object sender, RoutedEventArgs e)
    {
        foreach (var x in _sources)
            x.Shown = true;
        Refilter();
    }

    private void SearchThisClick(object sender, RoutedEventArgs e)
    {
        if (LogList.SelectedItem is LogEntry l)
        {
            RegexToggle.IsChecked = false;
            SearchBox.Text = l.Message.Length > 80 ? l.Message[..80] : l.Message;
        }
    }

    private void ModClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is ModRow m)
            Solo(m.Id);
    }

    // --- the start's steps, the state

    private string _stateText = "";

    private void SetState(string text, string brush)
    {
        _stateText = text;
        var b = (Brush)FindResource(brush);
        StateText.Text = text;
        StateText.Foreground = b;
        StateDot.Fill = b;
        StatePill.BorderBrush = b;
        StatePill.Background = (Brush)FindResource("TabOnBrush");
        Title = $"Triforge - Dev panel - {text}";
    }

    private void Debugger(bool attached)
    {
        DebuggerBadge.Visibility = Visibility.Visible;
        DebuggerText.Text = attached ? "Debugger attached" : "No debugger";
        DebuggerText.Foreground = (Brush)FindResource(attached ? "Teal" : "Faint");
        DebuggerBadge.ToolTip = attached
            ? "Visual Studio's debugger is attached to this game: breakpoints in the mods' code stop it."
            : "No debugger on this game (a game the panel restarted, or one not started from Visual Studio): Play in Visual Studio again to debug.";
    }

    private Step CurrentStep() =>
        new[] { _stepStarted, _stepBuild, _stepCopy, _stepLoad, _stepRunning }.FirstOrDefault(s => s.State is StepState.Active or StepState.Waiting) ?? _stepRunning;

    private void Fail(Step s)
    {
        s.State = StepState.Failed;
        _launching = false;
        LaunchProgress.IsIndeterminate = false;
        LaunchProgress.Value = 0;
        LaunchTitle.Text = "The game stopped";
        LaunchTitle.Foreground = (Brush)FindResource("Bad");
        LaunchDetail.Text = $"at \"{s.Title}\": see the log below";
    }

    private void Launch(string title, string detail, double fraction = -1)
    {
        LaunchCard.Visibility = Visibility.Visible;
        LaunchTitle.Text = title;
        LaunchTitle.Foreground = (Brush)FindResource("Gold");
        LaunchDetail.Text = detail;
        LaunchProgress.IsIndeterminate = fraction < 0;
        if (fraction >= 0)
            LaunchProgress.Value = fraction;
    }

    // the game runs: the start's card folds away, the log takes its place
    private void FoldLaunch()
    {
        _launching = false;
        LaunchTitle.Text = "The game runs";
        LaunchDetail.Text = $"started in {_launchClock.Elapsed.TotalSeconds:0.0} s";
        LaunchProgress.IsIndeterminate = false;
        LaunchProgress.Value = 1;
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(450)) { BeginTime = TimeSpan.FromMilliseconds(900) };
        fade.Completed += (_, _) =>
        {
            if (_running)
                LaunchCard.Visibility = Visibility.Collapsed;
            LaunchCard.BeginAnimation(OpacityProperty, null);
        };
        LaunchCard.BeginAnimation(OpacityProperty, fade);
    }

    private void ResetSession()
    {
        _running = _crashed = _buildFailed = false;
        _launching = true;
        _launchClock.Restart();
        foreach (var s in new[] { _stepStarted, _stepBuild, _stepCopy, _stepLoad, _stepRunning })
        {
            s.State = StepState.Waiting;
            s.Detail = "";
            s.Progress = -1;
        }
        _stepStarted.State = StepState.Active;
        WaitButtons.Visibility = Visibility.Collapsed;
        _mods.Clear();
        NoMods.Visibility = Visibility.Visible;
        NoMods.Text = "The mods show here once the game has loaded them.";
        Launch("Starting the game", "Waiting for Triforge to answer...");
    }

    private void UpdateButtons()
    {
        bool linked = _link?.IsLinked == true, game = _running && linked;
        foreach (var b in new ButtonBase[] { PauseButton, TurboButton, ResetButton, InspectorButton, ShotButton, ReloadButton, SaveStateButton, LoadStateButton })
            b.IsEnabled = game;
        FocusButton.IsEnabled = linked;
        RebuildButton.IsEnabled = !string.IsNullOrEmpty(_link?.Exe) && _link.Builds;
        RestartButton.IsEnabled = !string.IsNullOrEmpty(_link?.Exe);
        StopButton.IsEnabled = _link?.GameRunning == true;
    }

    // --- the toolbar

    private async void RebuildClick(object sender, RoutedEventArgs e) => await Restart(true);

    private async void RestartClick(object sender, RoutedEventArgs e) => await Restart(false);

    private async Task Restart(bool build)
    {
        if (string.IsNullOrEmpty(_link.Exe))
            return;
        Panel(build ? "Rebuild: the game closes, the mods are built again, the game starts again." : "Restart: the game closes and starts again.");
        SetState("Restarting", "Gold");
        await _link.StopAsync();
        _todo.Enqueue(() =>
        {
            ResetSession();
            Add("panel", Level.Info, "──────── a new start ────────", null);
            if (!_link.StartGame(build))
            {
                Add("panel", Level.Error, $"Cannot start {_link.Exe}.", null);
                SetState("Stopped", "Dim");
            }
            else
                SetState("Starting", "Gold");
            UpdateButtons();
        });
    }

    private async void StopClick(object sender, RoutedEventArgs e)
    {
        Panel("Stop: the game closes.");
        await _link.StopAsync();
    }

    private void PauseClick(object sender, RoutedEventArgs e) => _link.Send("pause");
    private void TurboClick(object sender, RoutedEventArgs e) => _link.Send("turbo");
    private void ResetClick(object sender, RoutedEventArgs e) => _link.Send("reset");
    private void InspectorClick(object sender, RoutedEventArgs e) => _link.Send("inspector");
    private void ShotClick(object sender, RoutedEventArgs e) => _link.Send("shot");
    private void FocusClick(object sender, RoutedEventArgs e) => _link.Send("focus");

    private void ReloadClick(object sender, RoutedEventArgs e)
    {
        Panel("The mods' data files applied again.");
        _link.Send("reloadData");
    }

    private void SaveStateClick(object sender, RoutedEventArgs e)
    {
        _link.Send("save", new { slot = _slot });
        Panel($"State saved in slot {_slot + 1}.");
    }

    private void LoadStateClick(object sender, RoutedEventArgs e)
    {
        _link.Send("load", new { slot = _slot });
        Panel($"State of slot {_slot + 1} loaded.");
    }

    private void SlotDown(object sender, RoutedEventArgs e) => Slot(_slot - 1);
    private void SlotUp(object sender, RoutedEventArgs e) => Slot(_slot + 1);

    private void Slot(int s)
    {
        _slot = (s % 10 + 10) % 10;
        SlotText.Text = $"Slot {_slot + 1}";
    }

    private void FoldersClick(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender, Placement = PlacementMode.Bottom };
        void Item(string header, string path, bool file = false)
        {
            var mi = new MenuItem { Header = header, IsEnabled = path != null && (file ? File.Exists(path) : Directory.Exists(path)) };
            mi.Click += (_, _) => Open(path);
            menu.Items.Add(mi);
        }
        string root = _modsDir == null ? null : Path.GetDirectoryName(_modsDir.TrimEnd('\\', '/'));
        Item("The mods (built)", _modsDir);
        Item("The mods' log (mods.log)", _modsDir == null ? null : Path.Combine(_modsDir, "mods.log"), true);
        Item("The screenshots", root == null ? null : Path.Combine(root, "Screenshots"));
        string build = Arg("--build");
        Item("The solution's folder", build == null ? null : Path.GetDirectoryName(build));
        Item("The game's folder", _gameDir);
        menu.IsOpen = true;
    }

    private static void Open(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception) { }
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        bool ctrl = mods == ModifierKeys.Control, shift = mods == ModifierKeys.Shift, none = mods == ModifierKeys.None;
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        RoutedEventHandler act = null;
        if (key == Key.F5 && none) act = RebuildClick;
        else if (key == Key.F5 && shift) act = StopClick;
        else if (key == Key.R && ctrl) act = RestartClick;
        else if (key == Key.F9 && none) act = PauseClick;
        else if (key == Key.F10 && none) act = TurboClick;
        else if (key == Key.I && ctrl) act = InspectorClick;
        else if (key == Key.F12 && none) act = ShotClick;
        else if (key == Key.L && ctrl) act = ClearClick;
        else if (key == Key.F8) { NextError(shift ? -1 : 1); e.Handled = true; return; }
        else if (key == Key.F && ctrl) { SearchBox.Focus(); SearchBox.SelectAll(); e.Handled = true; return; }
        else if (key == Key.Escape && SearchBox.IsKeyboardFocused) { SearchBox.Text = ""; e.Handled = true; return; }
        else if (key == Key.End && !SearchBox.IsKeyboardFocused) { FollowToggle.IsChecked = true; FollowClick(null, null); e.Handled = true; return; }
        if (act != null)
        {
            act(this, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    // --- the window

    private void MinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseClick(object sender, RoutedEventArgs e) => Close();

    // --- helpers

    private string Arg(string name)
    {
        int i = Array.IndexOf(_link.Args, name);
        return i >= 0 && i + 1 < _link.Args.Length ? _link.Args[i + 1] : null;
    }

    private IEnumerable<string> ModFolders()
    {
        try { return _modsDir != null && Directory.Exists(_modsDir) ? Directory.GetDirectories(_modsDir).OrderBy(d => d) : Enumerable.Empty<string>(); }
        catch (Exception) { return Enumerable.Empty<string>(); }
    }

    // a mod's folder in a few words: its libraries, data files, pictures and sounds
    private static string FilesOf(string dir)
    {
        try
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return "";
            int dlls = Directory.GetFiles(dir, "*.dll").Length;
            int data = Directory.Exists(Path.Combine(dir, "Data")) ? Directory.GetFiles(Path.Combine(dir, "Data"), "*.json").Length : 0;
            int content = Directory.Exists(Path.Combine(dir, "Content")) ? Directory.GetFiles(Path.Combine(dir, "Content"), "*", SearchOption.AllDirectories).Length : 0;
            var parts = new List<string> { $"{dlls} library" + (dlls == 1 ? "" : "s") };
            if (data != 0) parts.Add($"{data} data file" + (data == 1 ? "" : "s"));
            if (content != 0) parts.Add($"{content} content file" + (content == 1 ? "" : "s"));
            return string.Join(" · ", parts);
        }
        catch (Exception) { return ""; }
    }

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";

    private static int Int(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : 0;

    private static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private static T FindChild<T>(DependencyObject d) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
        {
            var c = VisualTreeHelper.GetChild(d, i);
            if (c is T t)
                return t;
            if (FindChild<T>(c) is { } found)
                return found;
        }
        return null;
    }

    // --- for the settings and the tests

    internal void SetToggles(bool times, bool wrap, bool engine)
    {
        TimeToggle.IsChecked = times;
        WrapToggle.IsChecked = wrap;
        Source("engine").Shown = engine;
        Raise(nameof(ShowTimes));
        Raise(nameof(LineWrap));
    }

    internal (bool times, bool wrap, bool engine) Toggles => (TimeToggle.IsChecked == true, WrapToggle.IsChecked == true, Source("engine").Shown);

    internal void SetSearch(string text) => SearchBox.Text = text;

    internal void Command(string cmd) => _link.Send(cmd);

    internal void Click(string button)
    {
        if (FindName(button) is ButtonBase b && b.IsEnabled)
        {
            if (b is ToggleButton t)
                t.IsChecked = !t.IsChecked;
            b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        }
    }

    internal void ExpandFirstError()
    {
        var first = _view.Cast<LogEntry>().FirstOrDefault(l => l.IsError && l.HasDetail);
        if (first != null)
        {
            first.Expanded = true;
            LogList.SelectedItem = first;
            LogList.ScrollIntoView(first);
        }
    }

    internal void SavePicture(string path)
    {
        var root = (FrameworkElement)Content;
        var dpi = VisualTreeHelper.GetDpi(root);
        var bmp = new RenderTargetBitmap((int)(root.ActualWidth * dpi.DpiScaleX), (int)(root.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        var back = new DrawingVisual();
        using (var dc = back.RenderOpen())
            dc.DrawRectangle(Background, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
        bmp.Render(back);
        bmp.Render(root);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var fs = File.Create(path);
        enc.Save(fs);
    }
}
