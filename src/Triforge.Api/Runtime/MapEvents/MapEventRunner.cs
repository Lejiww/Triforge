using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The game data's events with commands (<see cref="EventBook"/>) at work while the game plays: the map Link is in
/// (its area, its room), each of its events' page at work (the last whose conditions hold), its sprite shown, what
/// starts its commands (A pressed facing it, Link walking onto it, at once, over and over, coming into the map), the
/// commands run one after the other (a text waits for the box to close, an item for Link to hold it up, a transfer
/// for the new place...), Link held still while an event that is not a parallel one runs. The switches, variables and
/// self switches are saved with the game file (<see cref="Game.Scripts.SavedValues"/>). Started only when the game data
/// has events (the original game is left as it is).
/// </summary>
internal sealed class MapEventRunner
{
    internal static readonly MapEventRunner Instance = new();
    private MapEventRunner() { }

    private EventBook _book = new();
    private string _map;
    private readonly List<Live> _live = new();
    // the open world: the events of the areas Link walked out of whose look still lives (the world goes on there, in
    // view), by map; taken back as they are when Link comes into their area again (never a second look: a boss's body
    // is one for the whole game, two would share it)
    private readonly Dictionary<string, List<Live>> _away = new();
    private readonly List<Interp> _running = new();
    private Interp _blocking;
    private int _blockingFrames;
    private readonly Queue<Interp> _queue = new();
    private readonly Dictionary<int, Interp> _commonParallel = new();
    private int _lastCellX = -1, _lastCellY = -1;
    private bool _actionPressed;
    private readonly Queue<int[]> _tilesBack = new();   // the tiles the events changed in the map Link came into, put again

    // the player's buttons (before the events take them): held, and pressed this frame
    internal Buttons Held, Pressed;
    // the timer (RPG Maker's): frames left, -1 when not running; shown at the top of the screen
    private int _timer = -1, _timerShown = -1;
    private ModImage _timerImage;
    // a number the player is choosing (Input number): its digits, the one chosen
    private sealed class NumberAsk { public int[] Digits; public int At; public bool Done; public ModImage[] Shown; public int ShownAt = -1; }
    private NumberAsk _number;

    /// <summary>The timer's seconds left (rounded up), -1 when it does not run.</summary>
    internal int TimerSeconds => _timer < 0 ? -1 : (_timer + 59) / 60;
    internal void SetTimer(int seconds) { _timer = seconds < 0 ? -1 : seconds * 60; _timerShown = -1; }

    private static readonly Buttons[] ButtonOfCode = { Buttons.None, Buttons.Down, Buttons.Left, Buttons.Right, Buttons.Up, Buttons.A, Buttons.B, Buttons.X, Buttons.Y, Buttons.L, Buttons.R, Buttons.Start, Buttons.Select };
    /// <summary>A button's code (RPG Maker's: 1 down, 2 left, 3 right, 4 up, then A, B, X, Y, L, R, Start, Select), 0 none.</summary>
    internal static Buttons ButtonOf(int code) => code > 0 && code < ButtonOfCode.Length ? ButtonOfCode[code] : Buttons.None;
    internal static int CodeOf(Buttons pressed)
    {
        for (int i = 1; i < ButtonOfCode.Length; i++) if ((pressed & ButtonOfCode[i]) != 0) return i;
        return 0;
    }

    // the timer counted while Link plays, and drawn; the number asked drawn
    private ModHudPart _timerPart;   // (the player can move it)
    private void TimerAndNumberFrame()
    {
        if (_timerPart != null) _timerPart.Shown = false;
        if (_timer > 0 && Game.World.IsPlaying && (Game.Memory.main_module_index is 7 or 9) && Game.Memory.submodule_index == 0) _timer--;
        var g = Game.Graphics;
        if (_timer >= 0 && g.IsHudShown)
        {
            int s = TimerSeconds;
            if (s != _timerShown || _timerImage == null) { _timerShown = s; _timerImage = ModImage.Text($"{s / 60}:{s % 60:D2}"); }
            int x = (256 - _timerImage.FrameWidth) / 2;
            _timerPart ??= Game.Ui.Hud.AddPart("Timer", "Timer", x, 40, 0, 0);
            (_timerPart.Area, _timerPart.Shown) = (new Box(x, 40, _timerImage.FrameWidth, _timerImage.FrameHeight), true);
            g.DrawHud(_timerImage, 0, x, 40);
        }
        if (_number is { Done: false } nb)
        {
            if (nb.Shown == null || nb.ShownAt != nb.At || nb.Shown.Length != nb.Digits.Length)
            {
                nb.Shown = nb.Digits.Select((d, i) => ModImage.Text(d.ToString(), i == nb.At ? 0xff38d0f8u : 0xfff8f8f8u, true)).ToArray();
                nb.ShownAt = nb.At;
            }
            int x = (256 - nb.Digits.Length * 10) / 2;
            for (int i = 0; i < nb.Digits.Length; i++) g.DrawHud(nb.Shown[i], 0, x + i * 10, 150);
        }
    }

    // the player's buttons on the number asked: up / down change the digit, left / right choose another, A gives it
    private void NumberKeys(Buttons p)
    {
        var nb = _number;
        int Dig() => nb.Digits[nb.At];
        if ((p & Buttons.Up) != 0) nb.Digits[nb.At] = (Dig() + 1) % 10;
        else if ((p & Buttons.Down) != 0) nb.Digits[nb.At] = (Dig() + 9) % 10;
        else if ((p & Buttons.Left) != 0) nb.At = Math.Max(0, nb.At - 1);
        else if ((p & Buttons.Right) != 0) nb.At = Math.Min(nb.Digits.Length - 1, nb.At + 1);
        else if ((p & Buttons.A) != 0) { nb.Done = true; Game.Sound.PlayEffect(SoundEffect.Blip); return; }
        else return;
        nb.Shown = null;
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
    }

    /// <summary>A number asked of the player (its digits, starting from <paramref name="value"/>); done once A gives it.</summary>
    private NumberAsk AskNumber(int digits, int value)
    {
        digits = Math.Clamp(digits, 1, 8);
        value = Math.Clamp(value, 0, (int)Math.Pow(10, digits) - 1);
        _number = new NumberAsk { Digits = value.ToString().PadLeft(digits, '0').Select(ch => ch - '0').ToArray() };
        return _number;
    }

    /// <summary>The game data has events: they run.</summary>
    public bool Active { get; private set; }

    /// <summary>Reads the events beside the game data played; true when there are some (the runner then starts).</summary>
    public bool Load(string assetsFile)
    {
        try { _book = EventBook.Beside(assetsFile); }
        catch (Exception e) { Game.Log.Error("Events", "The game data's events could not be read: " + e.Message); _book = new EventBook(); }
        Active = !_book.IsEmpty;
        GameState.ApplyGates(_book, this);   // (the story's gates the project sets)
        UseScenes();
        if (Active)
        {
            ListenInput();
            Game.Log.Write("Events", $"{_book.Events.Count} events with commands and {_book.Common.Count} common events read beside the game data ({EventBook.PathBeside(assetsFile)})");
        }
        return Active;
    }

    /// <summary>A book given (a mod's, the self test's): it runs from now on.</summary>
    internal void Use(EventBook book)
    {
        // one book runs at a time: the game's project. A second one given takes the first's place, said in the log
        if (_book is { IsEmpty: false } && !ReferenceEquals(_book, book))
            Game.Log.Error("Events", $"A book of events was given while another ran ({_book.Events.Count} events, {_book.Common.Count} common events): it takes its place. Only one book runs at a time.");
        _book = book ?? new EventBook(); Active = true; ListenInput(); GameState.ApplyGates(_book, this); UseScenes(); Reset();
    }

    internal EventBook Book => _book;

    private bool _listening;
    private void ListenInput()
    {
        if (_listening) return;
        _listening = true;
        Game.Events.Input.Read.Subscribe(OnInput);
    }

    /// <summary>Commands run now (after those at work), as a common event called.</summary>
    internal void RunCommands(List<EventCommand> commands)
    {
        var it = new Interp(this, commands, null, null);
        if (_blocking == null) _blocking = it; else _queue.Enqueue(it);
    }

    // ---------------------------------------------------------------- the game's scenes as events (GameScenes)

    private void UseScenes() =>
        Game.Story.SceneHandler = _book.Events.Any(e => e.Pages.Any(p => p.Trigger == EventTrigger.Scene)) || _book.Common.Any(c => c.Trigger == EventTrigger.Scene) ? RunScene : null;

    /// <summary>
    /// A person's words in one of the game's scenes (GameScenes.Words) that the project's scene event no longer has
    /// (its "The game's words" line taken away): skipped, as if read at once. No event for the scene: the game's.
    /// </summary>
    internal bool SkipsWords(int message)
    {
        if (Game.Story.SceneHandler == null || !GameScenes.ByWords.TryGetValue(message, out var scene)) return false;
        string name = scene.Event.ToString();
        bool any = false;
        foreach (var e in _book.Events)
            if (ActivePage(e) is { Trigger: EventTrigger.Scene } p && p.Scene == name)
            {
                any = true;
                if (p.Commands.Any(c => c.Op == "gamewords" && c.Arg(0) == message)) return false;
            }
        foreach (var c in _book.Common)
            if (c.Trigger == EventTrigger.Scene && c.Scene == name)
            {
                any = true;
                if (c.Commands.Any(x => x.Op == "gamewords" && x.Arg(0) == message)) return false;
            }
        return any;
    }

    /// <summary>A common event run from the game (an own item used): its commands after those at work; false when there is none.</summary>
    internal bool RunCommon(int id)
    {
        if (Common(id) is not { } c || c.Commands.Count == 0) return false;
        var it = new Interp(this, c.Commands, null, null);
        if (_blocking == null) _blocking = it; else _queue.Enqueue(it);
        return true;
    }

    /// <summary>The scene's events (a map's event whose page at work is started by it, a common event): their commands, true when there is one.</summary>
    internal bool RunScene(int ev, bool first)
    {
        string name = ((StoryEvent)ev).ToString();
        var lists = new List<(List<EventCommand> Cmds, ScriptEvent Event)>();
        foreach (var e in _book.Events)
            if (ActivePage(e) is { Trigger: EventTrigger.Scene } p && p.Scene == name) lists.Add((p.Commands, e));
        foreach (var c in _book.Common)
            if (c.Trigger == EventTrigger.Scene && c.Scene == name) lists.Add((c.Commands, null));
        if (lists.Count == 0) return false;
        if (!first) return true;   // (a scene of several frames: written once)
        foreach (var (cmds, e) in lists)
        {
            var it = new Interp(this, cmds, e, null);
            if (GameScenes.AtOnce(cmds)) it.Step();   // as the C writes: inside the frame
            else if (_blocking == null) _blocking = it;
            else _queue.Enqueue(it);
        }
        return true;
    }

    internal void Reset()
    {
        foreach (var l in _live) RemoveLook(l);
        DropAway();
        // the commands at work stopped (a fade they were making finished: never a screen left half dark)
        _blocking?.Abort();
        foreach (var it in _running) it.Abort();
        foreach (var it in _queue) it.Abort();
        foreach (var it in _commonParallel.Values) it.Abort();
        _live.Clear(); _running.Clear(); _queue.Clear(); _commonParallel.Clear();
        _blocking = null; _map = null; _blockingFrames = 0;
        _lastCellX = _lastCellY = -1;
        StopLinkRoute();
        _tilesBack.Clear();
        _timer = -1; _number = null;
        // a screen the events faded: shown again (the title, a file loaded, never dark for good)
        if (_fadeTouched) { Game.Graphics.Grade.Fade = 1f; _fadeTouched = false; }
        // a tint, a shake, the weather the events made: gone too
        if (_tintTouched) { var gr = Game.Graphics.Grade; (gr.Red, gr.Green, gr.Blue, gr.Saturation) = (1f, 1f, 1f, 1f); _tintTouched = false; }
        _tintLeft = 0;
        _shakeLeft = 0;
        _balloons.Clear();
        _pictures.Clear();
        StopMusicFile();
        // Link's look an event gave: the game's again out of play (the next file's is put as it plays)
        if (!string.IsNullOrEmpty(_linkLookApplied)) { Game.Graphics.Link.Current = Game.Graphics.Link.Original; }
        _linkLookApplied = null;
        if (_weatherTouched) { Game.Graphics.Sky.SetFall(Precipitation.None, 0); _weatherTouched = false; }
    }

    private bool _fadeTouched, _tintTouched, _weatherTouched;

    // ---------------------------------------------------------------- music and sounds of the game data's files

    /// <summary>A file of the game data's zelda3_database (sounds/a.ogg, music/b.ogg), its full path.</summary>
    internal static string DataFile(string sub, string name) =>
        System.IO.Path.Combine(Game.Data.Folder, GameDatabase.PicturesFolder, sub, System.IO.Path.GetFileName(name ?? ""));

    private string _musicFile;   // the game data's music file the events play now (null: the game's music)

    internal bool PlayMusicFile(string name)
    {
        string path = DataFile("music", name);
        if (string.IsNullOrEmpty(name) || !System.IO.File.Exists(path)) { Game.Log.Write("Events", $"The music {name}: not in the game data's music"); return false; }
        if (!Game.Sound.PlayMusicAt(path)) { Game.Log.Write("Events", $"The music {name}: not a music file it can play"); return false; }
        _musicFile = name;
        return true;
    }

    internal void StopMusicFile()
    {
        if (_musicFile == null) return;
        Game.Sound.StopMusic();
        _musicFile = null;
    }

    /// <summary>The music playing kept (RPG Maker's memorize BGM), in the game file.</summary>
    internal void MemorizeMusic()
    {
        Data.Set("MusicKept", (int)Game.Sound.LastMusic);
        Data.Set("MusicFileKept", _musicFile ?? "");
    }

    internal void ResumeMusic()
    {
        string file = Data.Get("MusicFileKept", "");
        if (!string.IsNullOrEmpty(file)) { PlayMusicFile(file); return; }
        StopMusicFile();
        int track = Data.Get("MusicKept", -1);
        if (track > 0) Game.Sound.PlayMusic((MusicTrack)track);
    }

    internal static void PlaySoundFile(string name, int volume, int pan)
    {
        string path = DataFile("sounds", name);
        if (string.IsNullOrEmpty(name) || !System.IO.File.Exists(path)) { Game.Log.Write("Events", $"The sound {name}: not in the game data's sounds"); return; }
        Game.Sound.PlayEffectAt(path, Math.Clamp(pan, -100, 100) / 100f, Math.Clamp(volume, 0, 100) / 100f);
    }

    // ---------------------------------------------------------------- pictures (RPG Maker's: shown over the game, by number)

    private sealed class Pic
    {
        public ModImage Image; public int Origin;
        public float X, Y, Opacity, Zoom;                     // now
        public float FX, FY, FOpacity, FZoom, TX, TY, TOpacity, TZoom; public int Left, Frames;   // a move
        public ModImage Shown; public int ShownZoom = -1, ShownOpacity = -1;
    }
    private readonly SortedDictionary<int, Pic> _pictures = new();

    /// <summary>A picture file of the game data (zelda3_database/pictures), null when there is none.</summary>
    private static ModImage PictureFile(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string path = System.IO.Path.Combine(Game.Data.Folder, GameDatabase.PicturesFolder, "pictures", System.IO.Path.GetFileName(name));
        try { return System.IO.File.Exists(path) ? ModImage.Load(path) : null; }
        catch (Exception e) { Game.Log.Error("Events", $"The picture {name}: {e.Message}"); return null; }
    }

    internal bool ShowPicture(int n, string file, int x, int y, int origin, int opacity, int zoom)
    {
        var img = PictureFile(file);
        if (img == null) { Game.Log.Write("Events", $"The picture {file}: not in the game data's pictures"); return false; }
        _pictures[n] = new Pic { Image = img, Origin = origin, X = x, Y = y, Opacity = Math.Clamp(opacity, 0, 100), Zoom = Math.Clamp(zoom, 10, 400) };
        return true;
    }

    internal void MovePicture(int n, int x, int y, int opacity, int zoom, int frames)
    {
        if (!_pictures.TryGetValue(n, out var p)) return;
        (p.FX, p.FY, p.FOpacity, p.FZoom) = (p.X, p.Y, p.Opacity, p.Zoom);
        (p.TX, p.TY, p.TOpacity, p.TZoom) = (x, y, Math.Clamp(opacity, 0, 100), Math.Clamp(zoom, 10, 400));
        p.Frames = p.Left = Math.Max(1, frames);
    }

    internal bool PictureMoved(int n) => !_pictures.TryGetValue(n, out var p) || p.Left == 0;
    internal void ErasePicture(int n) => _pictures.Remove(n);
    /// <summary>A picture shown now: its place, opacity and zoom (the self test's).</summary>
    internal (float X, float Y, float Opacity, float Zoom)? PictureNow(int n) => _pictures.TryGetValue(n, out var p) ? (p.X, p.Y, p.Opacity, p.Zoom) : null;

    private void PictureFrame()
    {
        foreach (var p in _pictures.Values)
        {
            if (p.Left > 0)
            {
                p.Left--;
                float t = 1f - p.Left / (float)p.Frames;
                (p.X, p.Y, p.Opacity, p.Zoom) = (p.FX + (p.TX - p.FX) * t, p.FY + (p.TY - p.FY) * t, p.FOpacity + (p.TOpacity - p.FOpacity) * t, p.FZoom + (p.TZoom - p.FZoom) * t);
            }
            int zoom = (int)Math.Round(p.Zoom), op = (int)Math.Round(p.Opacity / 5) * 5;
            if (op <= 0) continue;
            if (p.Shown == null || p.ShownZoom != zoom || p.ShownOpacity != op) { p.Shown = Scaled(p.Image, zoom, op); (p.ShownZoom, p.ShownOpacity) = (zoom, op); }
            int x = (int)Math.Round(p.X), y = (int)Math.Round(p.Y);
            if (p.Origin == 1) { x -= p.Shown.Width / 2; y -= p.Shown.Height / 2; }
            Game.Graphics.DrawScreenInFront(p.Shown, x, y);
        }
    }

    private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    // a picture at a zoom (percent: its pixels repeated) and an opacity (percent: the screen has no see-through
    // colors, so a part of its pixels left out, spread evenly - the old consoles' dithering)
    private static ModImage Scaled(ModImage img, int zoom, int opacity)
    {
        int w = Math.Max(1, img.Width * zoom / 100), h = Math.Max(1, img.Height * zoom / 100);
        var src = img.GetPixels();
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                uint c = src[Math.Min(img.Height - 1, y * 100 / zoom) * img.Width + Math.Min(img.Width - 1, x * 100 / zoom)];
                bool shown = (c >> 24) >= 0x80 && opacity * 16 > Bayer[(y & 3) * 4 + (x & 3)] * 100;
                px[y * w + x] = shown ? c | 0xff000000u : 0;
            }
        return new ModImage(w, h, px);
    }

    // ---------------------------------------------------------------- balloons, looks

    private sealed class Balloon { public int Who, Icon, Frame; }
    private readonly List<Balloon> _balloons = new();
    private const int BalloonFrames = 72;

    /// <summary>A balloon over Link (0) or an event of the map (its id).</summary>
    internal void ShowBalloon(int who, int icon) { _balloons.RemoveAll(b => b.Who == who); _balloons.Add(new Balloon { Who = who, Icon = icon }); }
    internal bool BalloonShown(int who) => _balloons.Exists(b => b.Who == who);

    private void BalloonFrame()
    {
        for (int i = _balloons.Count - 1; i >= 0; i--)
        {
            var b = _balloons[i];
            int x, y;
            if (b.Who == 0) (x, y) = (Game.Memory.link_x_coord, Game.Memory.link_y_coord - 6);
            else if (_live.Find(l => l.Event.Id == b.Who)?.Sprite is { IsAlive: true } s) (x, y) = (s.X, s.Y - 12);
            else { _balloons.RemoveAt(i); continue; }
            // popping up the first frames
            int rise = b.Frame < 6 ? 6 - b.Frame : 0;
            Game.Graphics.DrawWorld(EventBalloon.Picture(b.Icon), 0, x, y - 16 + rise, 3);
            if (++b.Frame >= BalloonFrames) _balloons.RemoveAt(i);
        }
    }

    /// <summary>Link's look: a .zspr of the game data's (its folder zelda3_database/looks), "" the game's own. Kept in the game file.</summary>
    internal void SetLinkLook(string file)
    {
        Data.Set("LinkLook", file ?? "");
        ApplyLinkLook();
    }

    private string _linkLookApplied;
    private void ApplyLinkLook()
    {
        string file = Data.Get("LinkLook", "");
        if (file == _linkLookApplied) return;
        _linkLookApplied = file;
        var lg = Game.Graphics.Link;
        if (string.IsNullOrEmpty(file)) { lg.Current = lg.Original; return; }
        try
        {
            string path = System.IO.Path.Combine(Game.Data.Folder, GameDatabase.PicturesFolder, "looks", System.IO.Path.GetFileName(file));
            lg.Current = LinkSprite.LoadZspr(path);
        }
        catch (Exception e) { Game.Log.Error("Events", $"Link's look {file}: {e.Message}"); }
    }

    // ---------------------------------------------------------------- tint, shake (the screen's, going on while the commands go on)

    private float[] _tintFrom = new float[4], _tintTo = new float[4];
    private int _tintLeft, _tintFrames, _shakeLeft;

    /// <summary>The picture tinted (red, green, blue, saturation: 1 as it is) over so many frames.</summary>
    internal void Tint(float r, float g, float b, float sat, int frames)
    {
        var gr = Game.Graphics.Grade;
        _tintFrom = new[] { gr.Red, gr.Green, gr.Blue, gr.Saturation };
        _tintTo = new[] { r, g, b, sat };
        _tintFrames = _tintLeft = Math.Max(1, frames);
        _tintTouched = true;
    }

    internal bool TintDone => _tintLeft == 0;
    internal bool ShakeDone => _shakeLeft == 0;

    /// <summary>The screen shaken as the game shakes it (its tremor: the boots' dash into a wall) for so many frames.</summary>
    internal void Shake(int frames) => _shakeLeft = Math.Max(_shakeLeft, Math.Max(1, frames));

    internal void SetWeather(int kind, int strength)
    {
        Game.Graphics.Sky.SetFall(kind == 1 ? Precipitation.Rain : kind == 2 ? Precipitation.Snow : Precipitation.None, Math.Clamp(strength, 1, 10) / 10f);
        _weatherTouched = kind != 0;
    }

    private void ScreenFrame()
    {
        if (_tintLeft > 0)
        {
            _tintLeft--;
            float t = 1f - _tintLeft / (float)_tintFrames;
            var gr = Game.Graphics.Grade;
            float L(int i) => _tintFrom[i] + (_tintTo[i] - _tintFrom[i]) * t;
            (gr.Red, gr.Green, gr.Blue, gr.Saturation) = (L(0), L(1), L(2), L(3));
        }
        if (_shakeLeft > 0)
        {
            // the game's tremor (its ancilla 0x1D) kept going while frames are left, each for at most 2 seconds
            if (Game.Memory.submodule_index == 0 && !Enumerable.Range(0, 5).Any(k => Game.Memory.ancilla_type[k] == 0x1d))
            {
                Game.Effects.Tremor();
                for (int k = 0; k < 5; k++) if (Game.Memory.ancilla_type[k] == 0x1d) Game.Memory.ancilla_item_to_link[k] = (byte)Math.Min(_shakeLeft, 120);
            }
            _shakeLeft--;
        }
    }

    /// <summary>
    /// Out of the game being played: the title, the files, a new file's name, a file loading, Link's death, the attract
    /// mode, quitting, the place chosen when starting. Everything starts again from there: erased events come back, the
    /// commands at work stop, the buttons are never held back there.
    /// </summary>
    internal static bool OutOfPlay => Game.Memory.main_module_index is 0 or 1 or 2 or 3 or 4 or 5 or 0x12 or 0x14 or 0x17 or 0x1b;
    private bool _wasOut;

    // ---------------------------------------------------------------- saved values

    private static ModFileData Data => Game.Scripts.SavedValues;
    // (from GameState.First: the game file's own story, its bytes)
    public bool Switch(int n) => GameState.IsGame(n) ? GameState.Switch(n)?.Get() == 1 : Data.Get($"S{n}", false);
    public void SetSwitch(int n, bool v) { if (GameState.IsGame(n)) GameState.Switch(n)?.Set?.Invoke(v ? 1 : 0); else Data.Set($"S{n}", v); }
    public int Variable(int n) => GameState.IsGame(n) ? GameState.Variable(n)?.Get() ?? 0 : Data.Get($"V{n}", 0);
    public void SetVariable(int n, int v) { if (GameState.IsGame(n)) GameState.Variable(n)?.Set?.Invoke(v); else Data.Set($"V{n}", v); }
    private static string SelfKey(string map, int id, int c) => $"Self:{map}:{id}:{"ABCD"[c & 3]}";
    public bool SelfSwitch(string map, int id, int c) => Data.Get(SelfKey(map, id, c), false);
    public void SetSelfSwitch(string map, int id, int c, bool v) => Data.Set(SelfKey(map, id, c), v);

    // ---------------------------------------------------------------- the map

    private sealed class Live
    {
        public ScriptEvent Event;
        public EventPage Page;
        public Triforge.Api.Sprite Sprite;
        public bool Touching;
        public int Rest;            // frames before its look's touch may start it again (after its commands)
        public bool Killed;         // its look was beaten: gone until Link comes into the map again
        public bool HomeSeen, Paused;       // its place was in view last frame (its look comes back when it comes into view)
        public Interp Running;      // its commands at work
        public int Slot = -1, Type = -1, Age;   // the game's sprite of a page playing its behavior: its slot, its type, its frames
        public bool Erased;
        public int PutBacks;        // its game sprite put back after the game took it away in its first frames
        public Interp Parallel;
    }

    /// <summary>The map Link is in now ("area:2C", "room:104"), null between them.</summary>
    internal static string MapNow()
    {
        if (Game.Memory.main_module_index == 7) return EventBook.MapKey((RoomId)Game.Memory.dungeon_room_index);
        if (Game.Memory.main_module_index is 9 or 0x0b && WorldBook.MapOf(Game.World.ModWorlds.Current) is int field and >= 0) return EventBook.FieldKey(field);
        if (Game.Memory.main_module_index is 9 or 0x0b) return EventBook.MapKey((AreaId)Game.Memory.overworld_area_index);
        return null;
    }

    // the map's top left in world pixels
    private static (int X, int Y) Origin(string map)
    {
        if (map.StartsWith("map")) return (0, 0);   // (a map of the game data's own: one area, at its world's top left)
        int id = Convert.ToInt32(map[(map.IndexOf(':') + 1)..], 16);
        return map.StartsWith("room") ? ((id & 15) * 512, Game.World.Rooms.WorldY((RoomId)id, 0)) : ((id & 7) * 512, ((id & 0x3f) >> 3) * 512);   // (a room: its place in the game's grid, rooms 0x100+ on its rows)
    }

    // Link's tile in the map (16 pixels, his feet)
    internal static (int X, int Y) LinkCell(string map)
    {
        var (ox, oy) = Origin(map);
        return ((Game.Memory.link_x_coord + 8 - ox) >> 4, (Game.Memory.link_y_coord + 16 - oy) >> 4);
    }

    private EventPage ActivePage(ScriptEvent e)
    {
        for (int i = e.Pages.Count - 1; i >= 0; i--)
        {
            var p = e.Pages[i];
            if (p.Switch1 > 0 && !Switch(p.Switch1)) continue;
            if (p.Switch2 > 0 && !Switch(p.Switch2)) continue;
            if (p.Variable > 0 && Variable(p.Variable) < p.VariableAtLeast) continue;
            if (p.SelfSwitch is { Length: 1 } ss && !SelfSwitch(e.Map, e.Id, "ABCD".IndexOf(ss[0]))) continue;
            if (p.Item >= 0 && !Game.Items[(ItemId)p.Item].Has) continue;
            return p;
        }
        return null;
    }

    private void Enter(string map)
    {
        bool walking = _map != null && _map.StartsWith("area") && map.StartsWith("area") && Game.World.IsOpenWorld;
        if (walking)
        {
            // walked into the next area (the open world): the looks alive stay where they are, the rest go
            var kept = new List<Live>();
            foreach (var l in _live)
                if ((l.Sprite != null && l.Sprite.IsAlive || PutBack(l)) && !l.Erased) { l.Touching = false; l.Running = null; kept.Add(l); }
                else RemoveLook(l);
            if (kept.Count != 0) _away[_map] = kept;
        }
        else
        {
            foreach (var l in _live) RemoveLook(l);
            DropAway();
        }
        _away.Remove(map, out var back);
        _live.Clear();
        foreach (var it in _running.Where(i => i.Event != null)) it.Abort();
        _running.RemoveAll(i => i.Event != null);
        // what waited its turn in the map left: never run in the next one (a transfer's own event goes on: _blocking)
        var waiting = _queue.Where(i => i.Event == null || i.Event.Map == map).ToList();
        foreach (var it in _queue.Except(waiting)) it.Abort();
        _queue.Clear();
        foreach (var it in waiting) _queue.Enqueue(it);
        string prev = _map;
        _map = map;
        _lastCellX = _lastCellY = -1;
        StopLinkRoute();
        _tilesBack.Clear();
        foreach (var k in EventWorld.Changed(map)) _tilesBack.Enqueue(k);
        _balloons.Clear();
        ApplyLinkLook();
        if (Trace) Game.Log.Write("Events", $"map {map} (from {prev}): {_book.Events.Count(e => e.Map == map)} events, {back?.Count ?? 0} kept, frame {Game.Memory.frame_counter}");
        foreach (var e in _book.Events.Where(e => e.Map == map))
        {
            var l = back?.FirstOrDefault(b => b.Event == e);
            if (l != null)
            {
                _live.Add(l);   // as it was (its look where it went)
                continue;
            }
            l = new Live { Event = e };
            _live.Add(l);
            Refresh(l);
            if (l.Page?.Trigger == EventTrigger.Enter) Start(l, blocking: true);
        }
    }

    // the event's page at work now; its sprite with it
    private void Refresh(Live l)
    {
        var p = l.Erased ? null : ActivePage(l.Event);
        if (p == l.Page) return;
        // where the event's figure stands now and its facing: a page changed keeps them (RPG Maker's), on its tile
        var (ox0, oy0) = Origin(l.Event.Map);
        int faced = EventActorType.FacingOf(l.Sprite);
        (int X, int Y)? stands = faced >= 0 ? (ox0 + (l.Sprite.X - ox0 + 8) / 16 * 16, oy0 + (l.Sprite.Y - oy0 + 8) / 16 * 16) : null;
        RemoveLook(l);
        l.Sprite = null;
        l.Parallel?.Abort();   // (one parallel process an event: the old page's stops)
        l.Parallel = null;
        l.Page = p;
        // its look: the event itself in the world (EventActor: the game sprite's own pictures wherever it is, its page's
        // movement, in Link's way), not a live sprite of the game that would fight and show in the colours of the place
        if (p != null && p.Sprite >= 0)
        {
            var (ox, oy) = Origin(l.Event.Map);
            try
            {
                l.Sprite = p.GameBehavior
                    ? Game.Sprites[(SpriteId)p.Sprite].Spawn(ox + l.Event.X * 16, oy + l.Event.Y * 16)   // the game's sprite, its AI (its pictures where not loaded: SpriteFit)
                    : EventActorType.Put(p.Sprite, p, ox + l.Event.X * 16, oy + l.Event.Y * 16);
                if (!p.GameBehavior && stands is { } at && l.Sprite is { } moved && moved.Data<EventActorType.State>() is { } st)
                {
                    (moved.X, moved.Y) = at;
                    if (!st.FixedFacing) st.Facing = faced;
                }
                (l.Slot, l.Type, l.Age) = p.GameBehavior && l.Sprite != null ? (l.Sprite.Slot, p.Sprite, 0) : (-1, -1, 0);
                if (Trace) Game.Log.Write("Events", $"Event {l.Event.Name}: look 0x{p.Sprite:X2} put, slot {l.Sprite?.Slot} (map {_map}, frame {Game.Memory.frame_counter})");
            }
            catch (Exception ex) { Game.Log.Error("Events", $"Event {l.Event.Name}: its look: {ex.Message}"); }
        }
    }

    // the column of the two-answer arrow: where the game data's own message 1 (the arrow the game draws when the answer
    // moves, "[3]      [2]    >[Choose]" in the USA's) puts it: the spaces between its last line command and its ">"
    private static int ArrowColumn()
    {
        try
        {
            string m = Game.Texts.GameMessage((MessageId)1) ?? "";
            int arrow = m.IndexOf('>');
            if (arrow > 0)
            {
                int n = 0, i = arrow - 1;
                for (; i >= 0 && m[i] == ' '; i--) n++;
                if (i >= 0 && m[i] == ']') { Game.Log.Write("Events", $"the answers' arrow column: {n} (message 1: {m})"); return n; }
            }
            Game.Log.Write("Events", $"the answers' arrow column not found in message 1: {m}");
        }
        catch (Exception e) { Game.Log.Write("Events", $"the answers' arrow column: {e.Message}"); }
        return 4;
    }

    // A page's game sprite the game takes away as it sets it up (its story says it is gone: a barrier already broken, a
    // boss already beaten): put there by the game data's maker, it stays, its behavior running (set up as active); if it
    // cannot, the event's own figure stands there instead.
    private void KeepPlaced(Live l)
    {
        if (l.Slot < 0 || l.Page == null || !l.Page.GameBehavior) return;
        if (++l.Age > 8)
        {
            if (Trace && l.Age == 9 && l.Slot < 16)
                Game.Log.Write("Events", $"Event {l.Event.Name}: slot {l.Slot} type 0x{Game.Memory.sprite_type[l.Slot]:X2} state {Game.Memory.sprite_state[l.Slot]} gfx {Game.Memory.sprite_graphics[l.Slot]} flags2 {Game.Memory.sprite_flags2[l.Slot]:X2} at {(Game.Memory.sprite_x_lo[l.Slot] | Game.Memory.sprite_x_hi[l.Slot] << 8):X},{(Game.Memory.sprite_y_lo[l.Slot] | Game.Memory.sprite_y_hi[l.Slot] << 8):X} api {(l.Sprite?.IsAlive == true ? "alive" : "gone")}");
            // set up: the API follows it from now on, unless the game took it away and it was put back (the API's sprite
            // ended then): its slot stays its own mark
            if (l.Sprite != null && l.Sprite.IsAlive) l.Slot = -1;
            return;
        }
        int k = l.Slot;
        if (k < 16 && Game.Memory.sprite_state[k] == 0 && Game.Memory.sprite_type[k] == l.Type)
        {
            // taken away: first set up again (state 8, its prep runs: its pictures, its OAM size...); taken away by its own
            // prep again (its story: a boss already beaten), kept active as it was set up
            bool again = l.PutBacks++ > 0;
            if (!again)
            {
                // (the place's loading cleared it: at its event's tile again)
                var (px, py) = Origin(l.Event.Map);
                { int sx = (ushort)(px + l.Event.X * 16); Game.Memory.sprite_x_lo[k] = (byte)sx; Game.Memory.sprite_x_hi[k] = (byte)(sx >> 8); }
                { int sy = (ushort)(py + l.Event.Y * 16); Game.Memory.sprite_y_lo[k] = (byte)sy; Game.Memory.sprite_y_hi[k] = (byte)(sy >> 8); }
            }
            Game.Memory.sprite_state[k] = (byte)(again ? 9 : 8);
            Game.Log.Write("Events", again
                ? $"Event {l.Event.Name}: the game took sprite 0x{l.Type:X2} away as it set it up (its story); kept, active"
                : $"Event {l.Event.Name}: sprite 0x{l.Type:X2} taken away as the place loaded; set up again");
            return;
        }
        if (k < 16 && Game.Memory.sprite_type[k] != l.Type && Game.Memory.sprite_state[k] == 0)
        {
            var (ox, oy) = Origin(l.Event.Map);
            l.Sprite = EventActorType.Put(l.Type, l.Page, ox + l.Event.X * 16, oy + l.Event.Y * 16);
            l.Slot = -1;
            Game.Log.Write("Events", $"Event {l.Event.Name}: sprite 0x{l.Type:X2} gone as the game set it up: its own figure instead");
        }
    }

    // its look taken away, only if it is still its own (a slot it left may be another sprite's now)
    // the looks kept in the areas Link left, taken away (Link left the world, a room, a reset)
    private void DropAway()
    {
        foreach (var list in _away.Values)
            foreach (var l in list) RemoveLook(l);
        _away.Clear();
    }

    // the areas Link left: a look the game took away (out of the open world's reach) or beaten is no longer kept
    private void AwayFrame()
    {
        foreach (var key in _away.Keys.ToList())
        {
            var list = _away[key];
            list.RemoveAll(l => !(l.Sprite != null && l.Sprite.IsAlive || PutBack(l)));
            if (list.Count == 0) _away.Remove(key);
        }
    }

    // a page's game sprite the game took away as it set it up and KeepPlaced put back: alive in its slot (the API's sprite
    // ended when the game took it away)
    private static bool PutBack(Live l) => l.Slot >= 0 && l.Slot < 16 && Game.Memory.sprite_type[l.Slot] == l.Type && Game.Memory.sprite_state[l.Slot] >= 8;

    private static void RemoveLook(Live l)
    {
        if (PutBack(l)) Game.Memory.sprite_state[l.Slot] = 0;
        if (l.Sprite != null && l.Sprite.IsAlive && (l.Slot < 0 || l.Slot >= 16 || Game.Memory.sprite_type[l.Slot] == l.Type)) l.Sprite.Remove();
        l.Sprite = null;
    }

    // an event's look each frame: it rests a moment after its commands (so that it does not start them again at once);
    // the game's sprite stands still while an event's commands hold Link (it neither moves nor hurts him); beaten, it
    // stays gone until Link comes into the map again; gone off the screen (the game takes away what leaves the view), it
    // comes back at its place when its place comes into view again, as the game's own sprites do
    private void Look(Live l)
    {
        if (l.Running != null && l.Running.Done) { l.Running = null; l.Rest = 90; }
        if (l.Rest > 0 && l.Running == null) l.Rest--;
        if (l.Page == null || l.Page.Sprite < 0 || l.Erased) return;
        var (ox, oy) = Origin(l.Event.Map);
        int hx = ox + l.Event.X * 16, hy = oy + l.Event.Y * 16;
        bool homeSeen = hx + 16 > Game.Memory.BG2HOFS_copy2 - 16 && hx < Game.Memory.BG2HOFS_copy2 + 272 && hy + 16 > Game.Memory.BG2VOFS_copy2 - 16 && hy < Game.Memory.BG2VOFS_copy2 + 240;
        bool alive = l.Sprite != null && l.Sprite.IsAlive && (l.Slot < 0 || l.Slot >= 16 || Game.Memory.sprite_type[l.Slot] == l.Type)
            || PutBack(l) || l.Slot >= 0 && l.Age <= 8;   // (its first frames: the game may take it away as it sets it up)
        if (alive && l.Slot >= 0 && l.Slot < 16)
        {
            if (Game.Memory.sprite_state[l.Slot] == 6) l.Killed = true;   // dying
            if (_blocking != null) { Game.Memory.sprite_pause[l.Slot] = 1; l.Paused = true; }
            else if (l.Paused) { Game.Memory.sprite_pause[l.Slot] = 0; l.Paused = false; }   // (only what it paused itself)
        }
        // (no place for its look among the game's sprites: tried again now and then)
        if (!alive && !l.Killed && homeSeen && (!l.HomeSeen || l.Sprite != null || (Game.Memory.frame_counter & 31) == 0))
        {
            // back in view, or gone while its place is in view (the game took it away: an area loaded again, a warp,
            // it wandered off the screen): its look again, at its place
            l.Sprite = null;   // (its old slot may be another sprite's now: not removed)
            l.Page = null;
            Refresh(l);
        }
        l.HomeSeen = homeSeen;
    }

    /// <summary>An event's commands hold Link now (the events' people stand still meanwhile).</summary>
    internal bool Holding => _blocking != null;

    // the tile an event is on now: its look's, as it walks about
    private (int X, int Y) CellOf(Live l)
    {
        if (l.Sprite == null || !l.Sprite.IsAlive) return (l.Event.X, l.Event.Y);
        var (ox, oy) = Origin(l.Event.Map);
        return ((l.Sprite.X + 8 - ox) / 16, (l.Sprite.Y + 8 - oy) / 16);
    }

    private void Start(Live l, bool blocking)
    {
        if (l.Running != null && !l.Running.Done) return;   // (already at work: not twice)
        var it = new Interp(this, l.Page.Commands, l.Event, l);
        l.Running = it;
        if (blocking) { if (_blocking == null) _blocking = it; else _queue.Enqueue(it); }
        else _running.Add(it);
    }

    // ---------------------------------------------------------------- each frame

    // (the player's own buttons of the frame before: a button the events took away is still held, not pressed again)
    private void OnInput(InputArgs a) => a.Held = Filter(a.Held, Game.Controls.HeldBefore);

    /// <summary>The buttons a frame is given: none while an event holds Link (the text box still reads them); A
    /// pressed facing an event (or on it) starts its commands and is not the game's.</summary>
    internal Buttons Filter(Buttons held, Buttons previous)
    {
        Held = held;
        Pressed = held & ~previous;
        if (!Active || OutOfPlay) return held;
        // a number asked: the buttons choose it, Link stays
        if (_number is { Done: false })
        {
            NumberKeys(Pressed);
            return Buttons.None;
        }
        // Link on a move route: walked by his own buttons (the game's walking, its walls), the player's taken away
        if (_linkRoute is { Done: false, Way: >= 0 } lr && Game.Memory.main_module_index != 0x0e) return lr.Way switch { 0 => Buttons.Up, 1 => Buttons.Down, 2 => Buttons.Left, _ => Buttons.Right };
        if (_linkRoute is { Done: false, Repeat: false } && Game.Memory.main_module_index != 0x0e) return Buttons.None;
        if (_blocking != null && Game.Memory.main_module_index != 0x0e) return Buttons.None;
        if (Game.World.IsPlaying && (held & ~previous & Buttons.A) != 0 && _map != null && ActionEvent() is { } l)
        {
            Start(l, blocking: true);
            return held & ~Buttons.A;
        }
        return held;
    }

    private Live ActionEvent()
    {
        var (x, y) = LinkCell(_map);
        int dx = 0, dy = 0;
        switch (Game.Memory.link_direction_facing) { case 0: dy = -1; break; case 2: dy = 1; break; case 4: dx = -1; break; case 6: dx = 1; break; }
        return _live.FirstOrDefault(l =>
        {
            if (l.Page?.Trigger != EventTrigger.Action) return false;
            if (l.Sprite != null && l.Sprite.IsAlive)
            {
                // a look: A facing it, near it (it stands in Link's way), its middle from his feet
                int ex = l.Sprite.X - Game.Link.X, ey = l.Sprite.Y + 8 - (Game.Link.Y + 16);
                if (dx != 0 ? Math.Sign(ex) == dx && Math.Abs(ex) <= 24 && Math.Abs(ey) < 14 : Math.Sign(ey) == dy && Math.Abs(ey) <= 24 && Math.Abs(ex) < 14) return true;
            }
            var (cx, cy) = CellOf(l);
            return cx == x + dx && cy == y + dy || cx == x && cy == y;
        });
    }

    /// <summary>After a game frame: the map, the pages, what starts, the commands at work.</summary>
    public void AfterFrame()
    {
        if (!Active) return;
        // out of play (the title, a file loaded, Link dead...): all as when the game data was opened
        bool outNow = OutOfPlay;
        if (outNow && !_wasOut) Reset();
        _wasOut = outNow;
        if (outNow) return;
        string map = MapNow();
        if (map != null && map != _map && Game.World.IsPlaying) Enter(map);
        if (_map != null && map == _map)
        {
            LinkRouteFrame();
            TimerAndNumberFrame();
            ScreenFrame();
            BalloonFrame();
            PictureFrame();
            // the tiles the events changed here, a few a frame (as the game sends tiles to the screen)
            for (int n = 0; n < 8 && _tilesBack.Count > 0 && (Game.Memory.main_module_index is 7 or 9) && Game.Memory.submodule_index == 0; n++) EventWorld.PutBack(_map, _tilesBack.Dequeue());
            foreach (var l in _live) { Refresh(l); KeepPlaced(l); Look(l); }
            if (_away.Count != 0) AwayFrame();
            if (Game.World.IsPlaying && _blocking == null)
            {
                // walking onto an event
                var (x, y) = LinkCell(_map);
                if (x != _lastCellX || y != _lastCellY)
                    foreach (var l in _live.Where(l => l.Page?.Trigger == EventTrigger.Touch && (l.Page.Sprite < 0 || !l.Killed && (l.Sprite == null || !l.Sprite.IsAlive) && !PutBack(l)) && l.Event.X == x && l.Event.Y == y))   // (a look with no place: its tile)
                        Start(l, blocking: true);
                // touching an event's look (it stands in Link's way)
                foreach (var l in _live.Where(l => l.Page?.Trigger == EventTrigger.Touch && l.Sprite != null && l.Sprite.IsAlive))
                {
                    bool touch = Math.Abs(l.Sprite.X - Game.Link.X) <= 20 && Math.Abs(l.Sprite.Y - Game.Link.Y) <= 20;   // (it stops a step before Link: 18)
                    if (touch && !l.Touching && _blocking == null && l.Rest == 0) Start(l, blocking: true);
                    l.Touching = touch;
                }
                _lastCellX = x; _lastCellY = y;
                // at once
                foreach (var l in _live.Where(l => l.Page?.Trigger == EventTrigger.Autorun))
                    if (_blocking == null) Start(l, blocking: true);
            }
            foreach (var l in _live.Where(l => l.Page?.Trigger == EventTrigger.Parallel))
                if (l.Parallel == null || l.Parallel.Done) { l.Parallel = new Interp(this, l.Page.Commands, l.Event, l); _running.Add(l.Parallel); }
        }
        // the common events that run on their own
        foreach (var c in _book.Common.Where(c => c.Trigger is EventTrigger.Autorun or EventTrigger.Parallel))
        {
            bool on = c.Switch > 0 && Switch(c.Switch);
            if (!on) { _commonParallel.Remove(c.Id); continue; }
            if (c.Trigger == EventTrigger.Parallel)
            {
                if (!_commonParallel.TryGetValue(c.Id, out var it) || it.Done) { _commonParallel[c.Id] = it = new Interp(this, c.Commands, null, null); _running.Add(it); }
            }
            else if (_blocking == null && Game.World.IsPlaying)
                _blocking = new Interp(this, c.Commands, null, null);
        }
        // the commands at work
        if (_blocking != null)
        {
            // a minute of play stuck on one thing (a text being read, a menu, a wait asked for are not stuck): stopped,
            // Link free again, and the event can start again (it is done)
            if (Game.Memory.main_module_index != 0x0e && Game.World.IsPlaying && !_blocking.Waiting) _blockingFrames++;
            if (_blockingFrames > 3600)
            {
                Game.Log.Warning("Events", "an event's commands were stuck a minute: stopped (Link free again)");
                _blocking.Abort();
                _blocking = _queue.Count > 0 ? _queue.Dequeue() : null;
                _blockingFrames = 0;
                return;
            }
            _blocking.Step();
            if (_blocking.Done) _blockingFrames = 0;
            if (_blocking.Done) _blocking = _queue.Count > 0 ? _queue.Dequeue() : null;
        }
        foreach (var it in _running.ToList()) { it.Step(); if (it.Done) _running.Remove(it); }
    }

    /// <summary>Each map entered and each text shown written in the log (for a test).</summary>
    internal static bool Trace = Game.Launch.Has("TF_EVENTTRACE");
    internal bool Busy => _blocking != null;
    /// <summary>What the runner sees (the self test's): the map, Link's tile and facing, the events' pages.</summary>
    internal string Where() => $"map {_map} (now {MapNow()}), playing {Game.World.IsPlaying}, Link {(_map != null ? LinkCell(_map).ToString() : "-")} facing {Game.Memory.link_direction_facing}, " +
        string.Join("; ", _live.Select(l => $"{l.Event.Name} at ({l.Event.X},{l.Event.Y}) page {(l.Page == null ? "none" : l.Page.Trigger.ToString())}"));
    /// <summary>A text with the variables it names put in: [Var 12] is variable 12's number now.</summary>
    internal string FillText(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text ?? "", @"\[Var (\d+)\]", m => Variable(int.Parse(m.Groups[1].Value)).ToString());

    internal CommonEvent Common(int id) => _book.Common.FirstOrDefault(c => c.Id == id);

    /// <summary>A page of an event (1 the first; 0: the one at work now), for Call event.</summary>
    internal EventPage PageOf(int id, int page)
    {
        var e = _book.Events.FirstOrDefault(x => x.Id == id);
        if (e == null) return null;
        return page <= 0 ? ActivePage(e) : page <= e.Pages.Count ? e.Pages[page - 1] : null;
    }
    /// <summary>An event's look in the map now (the self test's), or null.</summary>
    /// <summary>The way an event of the map faces (its figure's; the API's Facing), -1 when it has none here.</summary>
    internal int FacingOf(int id) => EventActorType.FacingOf(_live.FirstOrDefault(l => l.Event.Id == id)?.Sprite);

    internal Triforge.Api.Sprite LookOf(int id) => _live.FirstOrDefault(l => l.Event.Id == id)?.Sprite;
    private void Erase(Live l) { if (l != null) { l.Erased = true; Refresh(l); } }

    // ---------------------------------------------------------------- Link's move route

    /// <summary>Link's move route (a command's): its steps, the one at work, a tile walked (by his own buttons), a wait.</summary>
    private sealed class LinkRoute
    {
        public List<string> Steps;
        public int At, Wait, Way = -1, FromX, FromY, Moved, Still, Blocked, SettleX = -1, SettleY = -1;
        public bool Repeat, Skip, Done;
    }

    private LinkRoute _linkRoute;
    private bool _linkHidden;

    /// <summary>Link's route is done (none given, or every step taken; one over and over never is).</summary>
    internal bool LinkRouteDone => _linkRoute == null || _linkRoute.Done;

    private void StopLinkRoute()
    {
        _linkRoute = null;
        if (_linkHidden) { Game.Memory.link_visibility_status = 0; _linkHidden = false; }
    }

    internal void SetLinkRoute(List<string> steps, bool repeat, bool skip) =>
        _linkRoute = new LinkRoute { Steps = steps.ToList(), Repeat = repeat, Skip = skip, Done = steps.Count == 0 };

    // the step at work, after each frame: a tile walked (16 pixels, or blocked: skipped or waited), a turn, a wait
    private void LinkRouteFrame()
    {
        var r = _linkRoute;
        if (r == null || r.Done || Game.Memory.main_module_index == 0x0e || !Game.World.IsPlaying) return;
        if (r.SettleX >= 0)
        {
            // the frame after a tile walked (the game's walking goes on a frame after the button): on the tile exactly
            (Game.Memory.link_x_coord, Game.Memory.link_y_coord) = ((ushort)r.SettleX, (ushort)r.SettleY);
            r.SettleX = r.SettleY = -1;
            r.At++;
        }
        else if (r.Way >= 0)
        {
            int moved = r.Way < 2 ? Math.Abs(Game.Memory.link_y_coord - r.FromY) : Math.Abs(Game.Memory.link_x_coord - r.FromX);
            if (moved >= 16)
            {
                // there: a frame without a button, then on the tile (the pixels past it taken back)
                var (dx, dy) = EventRoute.Delta(r.Way);
                (r.SettleX, r.SettleY) = r.Way < 2 ? ((int)Game.Memory.link_x_coord, r.FromY + dy * 16) : (r.FromX + dx * 16, (int)Game.Memory.link_y_coord);
                (r.Way, r.Blocked) = (-1, 0);
                return;
            }
            else
            {
                r.Still = moved > r.Moved ? 0 : r.Still + 1;
                r.Moved = moved;
                // blocked (a wall, a sprite in the way): skipped, or tried again (a minute at most)
                if (r.Still > 20 && (r.Skip || ++r.Blocked > 180)) { (r.Way, r.Blocked) = (-1, 0); r.At++; }
                else return;
            }
        }
        if (r.Wait > 0) { if (--r.Wait == 0) r.At++; return; }
        for (int n = 0; n < 32; n++)
        {
            if (r.At >= r.Steps.Count)
            {
                if (!r.Repeat || r.Steps.Count == 0) { r.Done = true; return; }
                r.At = 0;
                if (n > 0) return;
            }
            var step = EventRoute.Read(r.Steps[r.At]);
            int facing = Game.Memory.link_direction_facing >> 1;   // (the game's 0 up, 2 down, 4 left, 6 right: the API's ways)
            int way = -1, face = -1;
            switch (step?.Kind.Words)
            {
                case "Up": way = 0; break;
                case "Down": way = 1; break;
                case "Left": way = 2; break;
                case "Right": way = 3; break;
                case "Forward": way = facing; break;
                case "Random step": way = Game.Random.Next(4); break;
                case "Face up": face = 0; break;
                case "Face down": face = 1; break;
                case "Face left": face = 2; break;
                case "Face right": face = 3; break;
                case "Turn left": face = EventRoute.TurnLeft(facing); break;
                case "Turn right": face = EventRoute.TurnRight(facing); break;
                case "Turn around": face = EventRoute.Back(facing); break;
                case "Wait {0}": r.Wait = Math.Max(1, step.Value.A); return;
                case "Hide": Game.Memory.link_visibility_status = 12; _linkHidden = true; break;
                case "Show": Game.Memory.link_visibility_status = 0; _linkHidden = false; break;
            }
            if (face >= 0) Game.Memory.link_direction_facing = (byte)(face * 2);
            if (way < 0) { r.At++; continue; }
            (r.Way, r.FromX, r.FromY, r.Moved, r.Still) = (way, Game.Memory.link_x_coord, Game.Memory.link_y_coord, 0, 0);
            return;
        }
    }

    /// <summary>Every route that ends is done (Link's and the map's events'; the ones over and over not waited for).</summary>
    private bool RoutesDone() => (_linkRoute == null || _linkRoute.Done || _linkRoute.Repeat) && _live.All(l => !EventActorType.RouteBusy(l.Sprite));

    // ---------------------------------------------------------------- the commands

    /// <summary>One event's commands being run: where it is, what it waits for.</summary>
    private sealed class Interp
    {
        private readonly MapEventRunner _r;
        private readonly Stack<(List<EventCommand> Cmds, int Pc)> _calls = new();
        private List<EventCommand> _cmds;
        private int _pc;
        private readonly ScriptEvent _event;
        private readonly Live _live;
        private int _wait;                 // frames to wait
        private Func<bool> _until;         // waits until it is true
        private int _guard;                // frames waited for something to start
        private int _lastChoice;

        private float? _fadeTo;            // a fade being made: where it goes

        public bool Done { get; private set; }
        public ScriptEvent Event => _event;
        /// <summary>It waits as asked (a Wait command), not stuck.</summary>
        public bool Waiting => _wait > 0;

        /// <summary>Stopped where it is: a fade it was making finished at once.</summary>
        public void Abort()
        {
            if (Done) return;
            if (_fadeTo is { } to) Game.Graphics.Grade.Fade = to;
            _fadeTo = null;
            _until = null;
            Done = true;
        }

        public Interp(MapEventRunner r, List<EventCommand> cmds, ScriptEvent ev, Live live) { _r = r; _cmds = cmds ?? new(); _event = ev; _live = live; }

        public void Step()
        {
            if (Done) return;
            if (_wait > 0) { _wait--; return; }
            if (_until != null)
            {
                if (!_until()) return;
                _until = null;
            }
            for (int n = 0; n < 2000 && !Done; n++)
            {
                if (_pc >= _cmds.Count)
                {
                    if (_calls.Count == 0) { Done = true; return; }
                    (_cmds, _pc) = _calls.Pop();
                    continue;
                }
                var c = _cmds[_pc++];
                try { Run(c); }
                catch (Exception e) { Game.Log.Error("Events", $"Event {_event?.Name}: {c.Op}: {e.Message}"); }
                if (_wait > 0 || _until != null) return;
            }
        }

        // the index of the command closing the block that opens at i ("end"), and the parts in it at its depth
        private int EndOf(int i)
        {
            int depth = 0;
            for (int j = i; j < _cmds.Count; j++)
            {
                if (EventCommands.Kind(_cmds[j].Op)?.OpensBlock == true) depth++;
                if (_cmds[j].Op == "end" && --depth == 0) return j;
            }
            return _cmds.Count - 1;
        }

        private int OpenerOf(int i)
        {
            int depth = 0;
            for (int j = i; j >= 0; j--)
            {
                if (_cmds[j].Op == "end" && j != i) depth++;
                if (EventCommands.Kind(_cmds[j].Op)?.OpensBlock == true) { if (depth == 0) return j; depth--; }
            }
            return -1;
        }

        private int PartOf(int open, string op, int n = -1)
        {
            int depth = 0;
            for (int j = open + 1; j < _cmds.Count; j++)
            {
                if (EventCommands.Kind(_cmds[j].Op)?.OpensBlock == true) depth++;
                else if (_cmds[j].Op == "end") { if (depth == 0) return -1; depth--; }
                else if (depth == 0 && _cmds[j].Op == op && (n < 0 || _cmds[j].Arg(0) == n)) return j;
            }
            return -1;
        }

        // commands made at run time (a shop, an inn, a place recalled): run as a call, then back here
        private void Call(List<EventCommand> l) { if (_calls.Count < 32) { _calls.Push((_cmds, _pc)); _cmds = l; _pc = 0; } }

        private static EventCommand Cmd(string op, string t, params int[] n) => new() { Op = op, N = n, T = t ?? "" };

        // a ware bought: paid and held up, or the shopkeeper says there are not rupees enough
        private static IEnumerable<EventCommand> Buy(int ware, int price) => new[]
        {
            Cmd("if", null, 4, price, 0, 0, 0), Cmd("rupees", null, -price), Cmd("item", null, ware),
            Cmd("else", null), Cmd("text", "You don't have enough Rupees."), Cmd("end", null),
        };

        private static List<EventCommand> ShopCommands(EventCommand c)
        {
            string Name(int r) => EventCommands.Spaced(((ReceiptId)r).ToString());
            var wares = new List<(int Ware, int Price)> { (c.Arg(0), c.Arg(1)) };
            if (c.Arg(3) >= 0) wares.Add((c.Arg(2), c.Arg(3)));
            string ask = string.IsNullOrWhiteSpace(c.T) ? "What will you buy?" : c.T.Replace("\r", "").Replace("\n", " ");
            var l = new List<EventCommand> { Cmd("choices", ask + "\n" + string.Join("\n", wares.Select(w => $"{Name(w.Ware)} {w.Price}")) + "\nNothing") };
            for (int i = 0; i < wares.Count; i++) { l.Add(Cmd("when", null, i)); l.AddRange(Buy(wares[i].Ware, wares[i].Price)); }
            l.Add(Cmd("when", null, wares.Count));
            l.Add(Cmd("end", null));
            return l;
        }

        private static List<EventCommand> InnCommands(EventCommand c)
        {
            int price = Math.Max(0, c.Arg(0));
            string ask = string.IsNullOrWhiteSpace(c.T) ? $"Rest here for {price} Rupees?" : c.T.Replace("\r", "").Replace("\n", " ");
            return new List<EventCommand>
            {
                Cmd("choices", ask + "\nYes\nNo"), Cmd("when", null, 0),
                Cmd("if", null, 4, price, 0, 0, 0), Cmd("rupees", null, -price), Cmd("fade", null, 0, 30), Cmd("fullheal", null), Cmd("wait", null, 40), Cmd("fade", null, 1, 30),
                Cmd("else", null), Cmd("text", "You don't have enough Rupees."), Cmd("end", null),
                Cmd("when", null, 1), Cmd("end", null),
            };
        }

        private void WaitText()
        {
            _guard = 0;
            bool opened = false;
            _until = () =>
            {
                if (Game.Memory.main_module_index == 0x0e) { opened = true; return false; }
                if (!opened) return ++_guard > 240;   // never opened: go on
                return Game.World.IsPlaying;
            };
        }

        private bool Cond(EventCommand c)
        {
            var link = Game.Link;
            int Cmp(int a, int op, int b) => op switch { 0 => a == b ? 1 : 0, 1 => a >= b ? 1 : 0, 2 => a <= b ? 1 : 0, 3 => a > b ? 1 : 0, 4 => a < b ? 1 : 0, _ => a != b ? 1 : 0 };
            return c.Arg(0) switch
            {
                0 => _r.Switch(c.Arg(1)) == (c.Arg(2) != 0),
                1 => Cmp(_r.Variable(c.Arg(1)), c.Arg(2), c.Arg(4) != 0 ? _r.Variable(c.Arg(3)) : c.Arg(3)) != 0,
                2 => _event != null && _r.SelfSwitch(_event.Map, _event.Id, c.Arg(1)) == (c.Arg(2) != 0),
                3 => Game.Items[(ItemId)c.Arg(1)].Has,
                4 => link.Rupees >= c.Arg(1),
                5 => link.Health >= c.Arg(1),
                6 => _lastChoice == c.Arg(1),
                7 => Game.Memory.link_direction_facing == new[] { 0, 2, 4, 6 }[Math.Clamp(c.Arg(1), 0, 3)],
                8 => MapNow() == c.T,
                9 => EventWorld.ChestOpened(MapKey(c), c.Arg(1)),
                10 => EventWorld.BossBeaten(MapKey(c)),
                11 => Game.Memory.sram_progress_indicator >= c.Arg(1),
                12 => EventWorld.HasDungeonItem(c.Arg(1), c.Arg(2)),
                13 => EventWorld.HasPrize(c.Arg(1), c.Arg(2)),
                14 => EventWorld.PrizeCount(c.Arg(1)) >= c.Arg(2),
                15 => EnemiesLeft() >= Math.Max(1, c.Arg(1)),
                16 => (_r.Held & ButtonOf(c.Arg(1))) != 0,
                17 => _r.TimerSeconds >= 0 && Cmp(_r.TimerSeconds, c.Arg(1) == 0 ? 2 : 1, c.Arg(2)) != 0,
                18 => (c.Arg(1) == 0 ? Game.Memory.link_sword_type is >= 1 and <= 4 ? Game.Memory.link_sword_type : 0 : c.Arg(1) == 1 ? Game.Memory.link_shield_type : Game.Memory.link_armor + 1) >= c.Arg(2),
                19 => Count(c.Arg(1)) >= c.Arg(2),
                20 => _r.FacingOf(c.Arg(1) < 0 ? _event?.Id ?? -1 : c.Arg(1)) == c.Arg(2),
                _ => false,
            };
        }

        // Link's counts: bombs, arrows, the dungeon's keys, magic, hearts (whole)
        private static int Count(int what)
        {
            var link = Game.Link;
            return what switch
            {
                0 => link.Bombs, 1 => link.Arrows, 2 => Game.World.CurrentDungeon?.Keys ?? 0, 3 => link.Magic, 4 => link.Health / 8, _ => link.MaxHealth / 8,
            };
        }

        // the enemies there, alive or being set up by the game (one just shown counts at once)
        // (not the events' own figures, nor a game sprite an event's page plays: they are the map's people, not its enemies)
        private int EnemiesLeft() => Game.Actors.Enemies.Count(e => e is Triforge.Api.Sprite s && s.ModType != EventActorType.Instance && !_r._live.Any(l => l.Sprite == s)
            && (s.IsAlive || s.Exists && Game.Memory.sprite_state[s.Slot] == 8));

        // the map a command names (its text), or the one Link is in
        private string MapKey(EventCommand c) => string.IsNullOrEmpty(c.T) ? MapNow() : c.T;

        private int Operand(EventCommand c)
        {
            var link = Game.Link;
            return c.Arg(3) switch
            {
                0 => c.Arg(4),
                1 => _r.Variable(c.Arg(4)),
                2 => Game.Random.Next(Math.Min(c.Arg(4), c.Arg(5)), Math.Max(c.Arg(4), c.Arg(5)) + 1),
                3 => link.Rupees,
                4 => link.Health,
                5 => _r._map != null ? LinkCell(_r._map).X : 0,
                6 => _r._map != null ? LinkCell(_r._map).Y : 0,
                7 => _lastChoice,
                8 => link.Magic,
                _ => 0,
            };
        }

        private void Run(EventCommand c)
        {
            var link = Game.Link;
            switch (c.Op)
            {
                case "text":
                    if (Trace) Game.Log.Write("Events", $"text: {c.T}");
                    Game.Texts.Show(_r.FillText(c.T));
                    WaitText();
                    break;
                case "message":
                    Game.Texts.Show((MessageId)c.Arg(0));
                    WaitText();
                    break;
                case "choices":
                {
                    var l = _r.FillText(c.T).Replace("\r", "").Split('\n').Select(s => s.Trim()).ToList();
                    string q = l.Count > 0 ? l[0] : "";
                    var ans = l.Skip(1).Where(s => s.Length > 0).Take(3).ToList();
                    if (ans.Count < 2) ans.Add("");
                    // two answers: the arrow where the game data's own message 2 puts it when it moves it (a version's
                    // column: the French one's is not the USA's), the answers after it as the game's own questions
                    int col = ArrowColumn();
                    string text = ans.Count == 3
                        ? $"[1]> {ans[0]}[2]  {ans[1]}[3]  {ans[2]}[Choose3]"
                        : $"{q}[2]{new string(' ', col)}> {ans[0]}[3]{new string(' ', col + 3)}{ans[1]}[Choose]";
                    if (ans.Count == 3 && q.Length > 0) Game.Texts.Show(q);
                    Game.Texts.Show(text);
                    int open = _pc - 1;
                    _guard = 0;
                    int shown = 0;
                    bool opened = false;
                    int texts = ans.Count == 3 && q.Length > 0 ? 2 : 1;
                    _until = () =>
                    {
                        if (Game.Memory.main_module_index == 0x0e) { opened = true; return false; }
                        if (!opened) return ++_guard > 240;
                        if (!Game.World.IsPlaying) return false;
                        if (++shown < texts) { opened = false; _guard = 0; return false; }
                        // the answer chosen: on to its commands
                        _lastChoice = Game.Texts.LastChoice;
                        int when = PartOf(open, "when", _lastChoice);
                        _pc = when >= 0 ? when + 1 : EndOf(open) + 1;
                        return true;
                    };
                    break;
                }
                case "when":   // the end of an answer's commands: past the block
                case "else":   // the end of the branch done: past the block
                {
                    int open = OpenerOf(_pc - 1);
                    _pc = open >= 0 ? EndOf(open) + 1 : _pc;
                    break;
                }
                case "if":
                    if (!Cond(c))
                    {
                        int open = _pc - 1, el = PartOf(open, "else");
                        _pc = el >= 0 ? el + 1 : EndOf(open) + 1;
                    }
                    break;
                case "end":
                {
                    int open = OpenerOf(_pc - 1);
                    if (open >= 0 && _cmds[open].Op == "loop") _pc = open + 1;
                    break;
                }
                case "loop": break;
                case "break":
                {
                    // the nearest loop around it (the blocks closed before it skipped whole)
                    int depth = 0;
                    for (int j = _pc - 2; j >= 0; j--)
                    {
                        if (_cmds[j].Op == "end") { depth++; continue; }
                        if (EventCommands.Kind(_cmds[j].Op)?.OpensBlock != true) continue;
                        if (depth > 0) { depth--; continue; }
                        if (_cmds[j].Op == "loop") { _pc = EndOf(j) + 1; break; }
                    }
                    break;
                }
                case "label": case "comment": case "gamewords": case "gamegift": break;   // (the scene's: its person says, gives, as the game)
                case "jump":
                {
                    int to = _cmds.FindIndex(x => x.Op == "label" && x.T == c.T);
                    if (to >= 0) _pc = to + 1;
                    break;
                }
                case "wait": _wait = Math.Max(1, c.Arg(0)); break;
                case "timer": _r.SetTimer(c.Arg(0) == 0 ? Math.Max(0, c.Arg(1)) : -1); break;
                case "waitkey":
                {
                    // the next button pressed (or the one asked), its code kept in a variable
                    int v = c.Arg(0), only = c.Arg(1);
                    _guard = 0;
                    _until = () =>
                    {
                        if (++_guard < 2) return false;   // (not the button that started the event)
                        var p = only > 0 ? _r.Pressed & ButtonOf(only) : _r.Pressed;
                        if (p == Buttons.None) return false;
                        _r.SetVariable(v, CodeOf(p));
                        return true;
                    };
                    break;
                }
                case "inputnumber":
                {
                    int v = c.Arg(0);
                    var nb = _r.AskNumber(c.Arg(1, 1), _r.Variable(v));
                    _until = () =>
                    {
                        if (!nb.Done) return false;
                        _r.SetVariable(v, nb.Digits.Aggregate(0, (a, d) => a * 10 + d));
                        if (_r._number == nb) _r._number = null;
                        return true;
                    };
                    break;
                }
                case "callevent":
                    if (_r.PageOf(c.Arg(0) == 0 ? _event?.Id ?? -1 : c.Arg(0), c.Arg(1)) is { } pg && _calls.Count < 32) { _calls.Push((_cmds, _pc)); _cmds = pg.Commands; _pc = 0; }
                    break;
                case "common":
                    if (_r.Common(c.Arg(0)) is { } ce && _calls.Count < 32) { _calls.Push((_cmds, _pc)); _cmds = ce.Commands; _pc = 0; }
                    break;
                case "exit": _pc = _cmds.Count; _calls.Clear(); break;
                case "ownitem": ProjectItems.Give(c.Arg(0), c.Arg(1) != 0); break;
                case "switch":
                    for (int n = c.Arg(0); n <= Math.Max(c.Arg(0), c.Arg(1)); n++)
                        _r.SetSwitch(n, c.Arg(2) == 2 ? !_r.Switch(n) : c.Arg(2) != 0);
                    break;
                case "variable":
                    for (int n = c.Arg(0); n <= Math.Max(c.Arg(0), c.Arg(1)); n++)
                    {
                        int v = _r.Variable(n), o = Operand(c);
                        v = c.Arg(2) switch { 0 => o, 1 => v + o, 2 => v - o, 3 => v * o, 4 => o == 0 ? v : v / o, _ => o == 0 ? v : v % o };
                        _r.SetVariable(n, v);
                    }
                    break;
                case "selfswitch":
                    if (_event != null)
                        _r.SetSelfSwitch(_event.Map, _event.Id, c.Arg(0), c.Arg(1) == 2 ? !_r.SelfSwitch(_event.Map, _event.Id, c.Arg(0)) : c.Arg(1) != 0);
                    break;
                case "item":
                {
                    var r = (ReceiptId)c.Arg(0);
                    bool given = false;
                    int after = 0;
                    _guard = 0;
                    _until = () =>
                    {
                        if (!given) { given = link.Receive(r); return ++_guard > 600; }
                        // held up: until Link is free again
                        return ++after > 600 || after > 8 && Game.World.IsPlaying && Game.Memory.link_pose_for_item == 0 && Game.Memory.link_receiveitem_index == 0;
                    };
                    break;
                }
                case "rupees": link.Rupees += c.Arg(0); break;
                // ---- phase 5: RPG Maker's commands the game had none of
                case "itemlevel": Game.Items[(ItemId)c.Arg(0)].Level = Math.Max(0, c.Arg(1)); break;
                case "equip": Game.Items[(Equipment)Math.Clamp(c.Arg(0), 0, 6)].Level = Math.Max(0, c.Arg(1)); break;
                case "follower": link.Follower = (Follower)c.Arg(0); break;
                case "gameover": link.Kill(); _pc = _cmds.Count; _calls.Clear(); break;
                case "endgame": Game.Story.EndGame(); _pc = _cmds.Count; _calls.Clear(); break;
                case "savemenu":
                {
                    bool opened = false;
                    _guard = 0;
                    _until = () =>
                    {
                        if (!opened)
                        {
                            if (!Game.World.IsPlaying || Game.Memory.submodule_index != 0) return ++_guard > 600;
                            Game.Ui.ShowSelectMenu();   // (the game's own: Select's menu)
                            opened = true;
                            return false;
                        }
                        return Game.World.IsPlaying && Game.Memory.submodule_index == 0;
                    };
                    break;
                }
                case "title":
                    _guard = 0;
                    _until = () =>
                    {
                        if (!Game.World.IsPlaying || Game.Memory.submodule_index != 0) return ++_guard > 600;
                        // the game's Save and quit (Module0E_0B_SaveMenu's second answer)
                        Game.Memory.sound_effect_ambient = 15;
                        Game.Memory.main_module_index = 23;
                        Game.Memory.submodule_index = 1;
                        Game.Memory.Set_index_of_changable_dungeon_objs(0, 0);
                        Game.Memory.Set_index_of_changable_dungeon_objs(1, 0);
                        _pc = _cmds.Count; _calls.Clear();
                        return true;
                    };
                    break;
                case "memorize":
                {
                    string m = MapNow();
                    if (m == null) break;
                    var (x, y) = LinkCell(m);
                    int id = Convert.ToInt32(m[(m.IndexOf(':') + 1)..], 16);
                    _r.SetVariable(c.Arg(0), m.StartsWith("room") ? 2000 + id : m.StartsWith("map") ? 3000 + id : id);
                    _r.SetVariable(c.Arg(1), x);
                    _r.SetVariable(c.Arg(2), y);
                    break;
                }
                case "recall":
                {
                    int code = _r.Variable(c.Arg(0));
                    int kind = code >= 3000 ? 3 : code >= 2000 ? 2 : 0, id = code >= 3000 ? code - 3000 : code >= 2000 ? code - 2000 : code;
                    Call(new List<EventCommand> { new() { Op = "transfer", N = new[] { kind, id, _r.Variable(c.Arg(1)), _r.Variable(c.Arg(2)), 0, 1 } } });
                    break;
                }
                case "camera":
                {
                    var cam = Game.Camera;
                    int speed = Math.Clamp(c.Arg(3, 2), 1, 8);
                    if (c.Arg(0) == 1) cam.Follow(speed);
                    else if ((_r._map ?? MapNow()) is { } m) { var (ox, oy) = Origin(m); cam.PanTo(ox + c.Arg(1) * 16 + 8, oy + c.Arg(2) * 16 + 8, speed); }
                    _guard = 0;
                    _until = () => cam.Arrived || ++_guard > 900;
                    break;
                }
                case "shop": Call(ShopCommands(c)); break;
                case "inn": Call(InnCommands(c)); break;
                case "hearts": if (c.Arg(0) >= 0) link.Heal(c.Arg(0)); else link.Damage(-c.Arg(0)); break;
                case "fullheal": link.Heal(link.MaxHealth); link.Magic = 128; break;
                case "maxhearts": link.MaxHealth += c.Arg(0) * 8; break;
                case "magic": link.Magic += c.Arg(0); break;
                case "bombs": link.Bombs += c.Arg(0); break;
                case "arrows": link.Arrows += c.Arg(0); break;
                case "keys": if (Game.World.CurrentDungeon is { } d) d.Keys = Math.Max(0, d.Keys + c.Arg(0)); break;
                case "transfer":
                {
                    // to an area's tile (0), through an entrance (1), into a room onto a tile (2); facing a way (0: as he is);
                    // the screen faded to black before and back after (fade 1), or as the game goes (0)
                    string from = MapNow();
                    int kind = c.Arg(0), facing = c.Arg(4), step = c.Arg(5) == 1 ? 0 : 1, f = 0;
                    bool Go()
                    {
                        try
                        {
                            // an area: Link free at once on the tile (his feet), facing the way asked (else as he is), not walking out of a door
                            if (kind == 0) Game.World.ModWorlds.Warp(null, Game.World.Exits.Add((AreaId)c.Arg(1), c.Arg(2), Math.Max(0, c.Arg(3) - 1)),
                                (Facing)(facing is >= 1 and <= 4 ? facing - 1 : (Game.Memory.link_direction_facing >> 1) & 3));   // (the game's 0, 2, 4, 6: the API's order)
                            else if (kind == 1) Game.World.EnterEntrance((EntranceId)c.Arg(1));
                            else if (kind == 3)
                            {
                                // a map of the game data's own: Link free at once on its tile, as onto an area's
                                var to = WorldBook.WorldOf(c.Arg(1)) ?? throw new InvalidOperationException($"no map {c.Arg(1)} in this game data");
                                Game.World.ModWorlds.Warp(to, to.AddExit(0, c.Arg(2), Math.Max(0, c.Arg(3) - 1)),
                                    (Facing)(facing is >= 1 and <= 4 ? facing - 1 : (Game.Memory.link_direction_facing >> 1) & 3));
                            }
                            else Game.World.Rooms.Enter((RoomId)c.Arg(1), c.Arg(2), c.Arg(3));
                            return true;
                        }
                        catch (Exception e) { Game.Log.Error("Events", "Transfer: " + e.Message); return false; }
                    }
                    const int FadeFrames = 16;
                    if (step == 0) { _fadeTo = 1f; _r._fadeTouched = true; }
                    _guard = 0;
                    _until = () =>
                    {
                        switch (step)
                        {
                            case 0:   // the screen going dark
                                Game.Graphics.Grade.Fade = 1f - Math.Min(1f, ++f / (float)FadeFrames);
                                if (f < FadeFrames) return false;
                                if (!Go()) { Game.Graphics.Grade.Fade = 1f; _fadeTo = null; return true; }
                                step = 2; f = 0;
                                return false;
                            case 1:   // as the game goes
                                if (!Go()) return true;
                                step = 2;
                                return false;
                            case 2:   // there: the new map, Link walking around
                                if (!(++_guard > 900 || _guard > 10 && Game.World.IsPlaying && Game.Memory.submodule_index == 0 && MapNow() != null && (MapNow() != from || _guard > 120))) return false;
                                if (facing is >= 1 and <= 4) Game.Memory.link_direction_facing = (byte)((facing - 1) * 2);   // (the game's 0 up, 2 down, 4 left, 6 right)
                                if (_fadeTo == null) return true;
                                step = 3;
                                return false;
                            default:   // the screen coming back
                                Game.Graphics.Grade.Fade = Math.Min(1f, ++f / (float)FadeFrames);
                                if (f < FadeFrames) return false;
                                _fadeTo = null;
                                return true;
                        }
                    };
                    break;
                }
                case "sprite":
                {
                    string map = _r._map ?? MapNow();
                    if (map == null) break;
                    var (ox, oy) = Origin(map);
                    int x = c.Arg(1) < 0 ? _event?.X ?? 0 : c.Arg(1), y = c.Arg(2) < 0 ? _event?.Y ?? 0 : c.Arg(2);
                    bool ready = false;
                    var shown = Game.Sprites[(SpriteId)c.Arg(0)].Spawn(ox + x * 16, oy + y * 16, _ => ready = true);
                    // waits until it is beaten (its death begun, or it is gone: fallen, taken away); seen each frame, before its slot is used again
                    if (c.Arg(3) != 0 && shown != null) { _guard = 0; _until = () => (ready || ++_guard > 10) && !shown.IsAlive; }
                    break;
                }
                case "route":
                {
                    var steps = EventRoute.Lines(c.T);
                    int who = c.Arg(0, -1);
                    bool repeat = c.Arg(1) != 0, skip = c.Arg(2) != 0, wait = c.Arg(3) != 0 && !repeat;
                    if (who == 0)
                    {
                        _r.SetLinkRoute(steps, repeat, skip);
                        if (wait) _until = () => _r.LinkRouteDone;
                        break;
                    }
                    var target = who < 0 ? _live : _r._live.FirstOrDefault(l => l.Event.Id == who);
                    var spr = target?.Sprite;
                    if (spr == null || !spr.IsAlive || spr.ModType != EventActorType.Instance)
                    {
                        Game.Log.Write("Events", $"Event {_event?.Name}: a move route for {(target == null ? $"event {who}, not in this map" : target.Event.Name + ", which has no figure of its own here")}: not moved");
                        break;
                    }
                    EventActorType.SetRoute(spr.Data<EventActorType.State>(), steps, repeat, skip);
                    if (wait) _until = () => EventActorType.RouteDone(spr);
                    break;
                }
                case "waitroutes": _until = () => _r.RoutesDone(); break;
                case "waitenemies": _until = () => EnemiesLeft() == 0; break;
                case "doors":
                {
                    if (!EventWorld.Shutters(c.Arg(0) == 0)) break;
                    // their animation played (the game's submodule) before the next command
                    _guard = 0;
                    _until = () => ++_guard > 300 || _guard > 2 && Game.Memory.submodule_index == 0;
                    break;
                }
                case "tile":
                    if (!EventWorld.ChangeTile(_event?.Map ?? MapNow(), c.Arg(0), c.Arg(1), c.Arg(2), c.Arg(3)))
                        Game.Log.Write("Events", $"Event {_event?.Name}: a tile changed in {_event?.Map}, but Link is in {MapNow()}: not changed");
                    break;
                case "chest": EventWorld.SetChest(MapKey(c), c.Arg(0), c.Arg(1) != 0); break;
                case "boss": EventWorld.SetBoss(MapKey(c), c.Arg(0) != 0); break;
                case "story": Game.Memory.sram_progress_indicator = (byte)Math.Clamp(c.Arg(0), 0, 3); break;
                case "dungeonitem": EventWorld.SetDungeonItem(c.Arg(0), c.Arg(1), c.Arg(2) != 0); break;
                case "prize": EventWorld.SetPrize(c.Arg(0), c.Arg(1), c.Arg(2) != 0); break;
                case "erase": _r.Erase(_live); _pc = _cmds.Count; _calls.Clear(); break;   // (in a common event: the caller stops too)
                case "sound": Game.Sound.PlayEffect((SoundEffect)c.Arg(0)); break;
                case "music": if (c.Arg(0) < 0) Game.Sound.FadeOutMusic(); else Game.Sound.PlayMusic((MusicTrack)c.Arg(0)); break;
                case "flash": Game.Graphics.Sky.Flash(); break;
                case "tint":
                    _r.Tint(c.Arg(0, 100) / 100f, c.Arg(1, 100) / 100f, c.Arg(2, 100) / 100f, c.Arg(3, 100) / 100f, c.Arg(4, 30));
                    if (c.Arg(5) != 0) _until = () => _r.TintDone;
                    break;
                case "shake":
                    _r.Shake(c.Arg(0, 30));
                    if (c.Arg(1) != 0) _until = () => _r.ShakeDone;
                    break;
                case "weather": _r.SetWeather(c.Arg(0), c.Arg(1, 5)); break;
                case "musicvolume": if (c.Arg(0) == 0) Game.Sound.RaiseMusic(); else Game.Sound.LowerMusic(); break;
                case "memorizemusic": _r.MemorizeMusic(); break;
                case "resumemusic": _r.ResumeMusic(); break;
                case "musicfile": if (c.Arg(0) == 0) _r.PlayMusicFile(c.T); else _r.StopMusicFile(); break;
                case "soundfile": PlaySoundFile(c.T, c.Arg(0, 100), c.Arg(1)); break;
                case "picture": _r.ShowPicture(c.Arg(0, 1), c.T, c.Arg(1), c.Arg(2), c.Arg(3), c.Arg(4, 100), c.Arg(5, 100)); break;
                case "movepicture":
                {
                    int n = c.Arg(0, 1);
                    _r.MovePicture(n, c.Arg(1), c.Arg(2), c.Arg(3, 100), c.Arg(4, 100), c.Arg(5, 30));
                    if (c.Arg(6) != 0) _until = () => _r.PictureMoved(n);
                    break;
                }
                case "erasepicture": _r.ErasePicture(c.Arg(0, 1)); break;
                case "balloon":
                {
                    int who = c.Arg(0, -1) < 0 ? _event?.Id ?? 0 : c.Arg(0);
                    _r.ShowBalloon(who, c.Arg(1));
                    if (c.Arg(2) != 0) _until = () => !_r.BalloonShown(who);
                    break;
                }
                case "look":
                {
                    int who = c.Arg(0, -1);
                    if (who == 0) { _r.SetLinkLook(c.T); break; }
                    var target = who < 0 ? _live : _r._live.FirstOrDefault(l => l.Event.Id == who);
                    if (!EventActorType.SetLook(target?.Sprite, c.Arg(1)))
                        Game.Log.Write("Events", $"Event {_event?.Name}: a look changed for {(target == null ? $"event {who}, not in this map" : target.Event.Name + ", which has no figure of its own here")}: not changed");
                    break;
                }
                case "fade":
                {
                    int frames = Math.Max(1, c.Arg(1)), f = 0;
                    float from = Game.Graphics.Grade.Fade, to = c.Arg(0) == 0 ? 0f : 1f;   // (1: shown, 0: black)
                    _fadeTo = to;
                    _r._fadeTouched = true;
                    _until = () => { f++; Game.Graphics.Grade.Fade = from + (to - from) * Math.Min(1f, f / (float)frames); if (f >= frames) _fadeTo = null; return f >= frames; };
                    break;
                }
            }
        }
    }
}
