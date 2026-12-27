using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Api;
using Triforge.Diagnostics;
using Triforge.Engine.Achievements;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;
using Ancilla = Triforge.ZeldaGame.Ancilla;
using Sprite = Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Host;

/// <summary>
/// The speed test: three places of the game played by themselves with four sets of options, each for the same seconds and
/// with the same buttons on every device, and how fast it went. The places are kept full of enemies, shots and blasts
/// (<see cref="Crowd"/>, <see cref="Strike"/>), the same ones each time. The game played is not the player's
/// (<see cref="ZeldaRtl.ForeignGame"/>: nothing of it is saved); his own is kept in memory and put back, his options too.
/// The picture has the test's shapes and takes the whole screen, a window coming back after (<see cref="Display.KeepWindow"/>).
/// <see cref="SpeedTestScreen"/> is over it and drives it (<see cref="Step"/>), the engine tells it its frames and pictures.
/// </summary>
internal sealed class SpeedTest
{
    /// <summary>What a place gave with a set of options. Times in milliseconds.</summary>
    /// <param name="Fps">Pictures a second.</param>
    /// <param name="Speed">The game's speed, percent of the console's.</param>
    /// <param name="Slowest">The time between two pictures that one in a hundred goes over.</param>
    /// <param name="Worst">The longest time between two pictures.</param>
    /// <param name="Pauses">How many were longer than <see cref="kPause"/>.</param>
    /// <param name="Game">What a game frame takes.</param>
    /// <param name="Draw">What the processor takes to draw a picture.</param>
    /// <param name="Whole">What a game frame and its picture take, the graphics card's work done (0: not known).</param>
    /// <param name="Picture">The game's picture: 256 x 224, more when it is wide.</param>
    internal sealed record Result(string Place, string Options, string Picture, double Fps, double Speed, double Slowest, double Worst, int Pauses, double Game, double Draw, double Whole);

    /// <param name="Enemies">Those whose pictures the game loads there.</param>
    private sealed record Place(string Name, Action Enter, bool Outdoors, params SpriteId[] Enemies);

    private enum Stage { Going, Settling, Timing, Weighing, Done }

    // the sound has about four frames in advance: a longer pause is heard
    private const double kPause = 67;
    private const double kSettle = 1.2, kTime = 5, kWeigh = 1;   // seconds
    private const int kStill = 120, kLongest = 6000;             // frames: the place still before it is kept; to get there
    private const int kEnemies = 24;                             // the console's game has 16 at most
    private const int kSword = 1, kUp = 16, kDown = 32, kLeft = 64, kRight = 128;

    private static readonly Place[] s_places =
    {
        // Kakariko: houses, trees, people
        new("village", () => Outside(0x2f, dark: false), true,
            SpriteId.BlueSwordSoldier, SpriteId.Cucco, SpriteId.GreenSwordSoldier, SpriteId.Bee, SpriteId.RedSpearSoldier, SpriteId.Cucco),
        // the Swamp Palace: water around it
        new("swamp", () => Outside(0x28, dark: true), true,
            SpriteId.Moblin, SpriteId.Ropa, SpriteId.Snapdragon, SpriteId.GreenZirro, SpriteId.Hinox, SpriteId.Pikit),
        // the Eastern Palace's first room
        new("palace", () => Inside(8), false,
            SpriteId.Stalfos, SpriteId.Popo2, SpriteId.AntiFairyCircle, SpriteId.GreenEyegore, SpriteId.BlueBari, SpriteId.RedEyegore, SpriteId.AntiFairy),
    };

    // The ready choices of the picture (PicturePresets), then the last one in the widest and tallest picture: the most there is to draw.
    private static readonly string[] s_all = { "fast", "balanced", "beautiful", "wide" };

    /// <summary>The sets of options it plays with. (Held upright, a phone has no wide picture.)</summary>
    public IReadOnlyList<string> Options { get; }

    /// <summary>The one going on, or null.</summary>
    public static SpeedTest Running { get; private set; }

    private readonly GraphicsDevice _gd;
    private readonly Display _display;
    private readonly object _sound;
    private readonly Action _apply;
    private readonly Func<bool> _alone;   // nothing else of the program's takes the processor
    private readonly List<Result> _results = new();
    private readonly List<double> _times = new();   // between two pictures
    private readonly Color[] _pixel = new Color[1];

    private ZeldaRtl.GameSnapshot _own, _start;
    private ulong _ownHash;
    private (bool, bool) _clean;
    private Stage _stage;
    private int _place, _options, _frames, _still;
    private uint _dice;   // where the next enemy or blast comes: the test's own, the same on every device
    private long _since, _shown, _game, _draw, _whole;
    private int _gameFrames, _pictures, _weighed;

    public SpeedTest(GraphicsDevice gd, Display display, object sound, Action apply, Func<bool> alone) 
    {
        (_gd, _display, _sound, _apply, _alone) = (gd, display, sound, apply, alone);
        Options = display.IsUpright ? s_all[..^1] : s_all;
    }

    public IReadOnlyList<Result> Results => _results;

    /// <summary>The game goes to the next place: its frames run at once, unseen.</summary>
    public bool Readying => _stage == Stage.Going;

    /// <summary>Everything was measured.</summary>
    public bool Finished => _stage == Stage.Done;

    /// <summary>Which part it is at, of <see cref="Parts"/>.</summary>
    public int Part => _place * Options.Count + _options + 1;
    public int Parts => s_places.Length * Options.Count;
    public string OptionsNow => Options[_options];

    public DeviceInfo Device => DeviceInfo.Read(_gd, _display);

    /// <summary>The player's game is put aside, the test's begins.</summary>
    public void Start()
    {
        lock (_sound)
        {
            _own = ZeldaRtl.CaptureState();
            _ownHash = ZeldaRtl.StateHash();
            _clean = AchievementBook.Cleanness;
            Running = this;
            ZeldaRtl.BeginForeignGame();
            _display.KeepWindow(true);
            Go(0);
        }
        GameLog.Log("[SPEED] the speed test begins");
    }

    /// <summary>The player's game and options as they were (the test done, given up or failed).</summary>
    public void End()
    {
        if (Running != this)
            return;
        Running = null;
        SettingsStore.Try(null);
        lock (_sound)
        {
            ZeldaRtl.EndForeignGame();
            ZeldaRtl.RestoreState(_own);
            AchievementBook.Cleanness = _clean;
        }
        _apply();
        _display.KeepWindow(false);
        GameLog.Log($"[SPEED] the speed test ends ({_results.Count} of {Parts} parts); the player's game is back, {(ZeldaRtl.StateHash() == _ownHash ? "the same" : "NOT the same")}");
    }

    /// <summary>The buttons of the next frame: about the place, so that the picture moves, his sword out; never back to the door he came by.</summary>
    public int Buttons
    {
        get
        {
            if (Readying)
                return 0;
            int f = _frames % 300;
            int way = f < 60 ? kRight : f < 180 ? kLeft : f < 240 ? kRight : s_places[_place].Outdoors ? f < 272 ? kDown : f < 296 ? kUp : 0 : f < 272 ? kUp : f < 296 ? kDown : 0;
            return f % 30 < 2 ? way | kSword : way;
        }
    }

    // ---------------------------------------------------------------- the places

    // A new game file with all it takes to live through it, in memory only; Link then comes out of a room or into one, as the game does it.
    private void Go(int place)
    {
        (_place, _options, _stage, _frames, _still) = (place, 0, Stage.Going, 0, 0);
        _dice = 1;
        byte[] s = ZeldaRtl.Env.sram;
        Array.Clear(s, 0, 0x500);
        for (int i = 0; i < 6; i++)
            BitConverter.GetBytes((ushort)0xa9).CopyTo(s, LoadGfx.kSrmOffs_Name + i * 2);
        BitConverter.GetBytes((ushort)0x55aa).CopyTo(s, 0x3e5);
        s[0x36c] = s[0x36d] = 20 * 8;   // twenty hearts
        s[0x379] = 0xf8;                // what Link can do (a new file's)
        s[0x359] = 2;                   // the Master Sword: its beams
        s[0x35a] = 1;                   // shield
        s[0x357] = 1;                   // the pearl: Link himself in the Dark World
        s[0x3c5] = 2;                   // Zelda saved: no rain
        s[0x3c6] = 0x10;                // the intro seen
        g_ram[0] = g_ram[1] = 0;        // (the file's place in the save memory)
        Messaging.CopySaveToWRAM();
        // loaded at once, not by the next frame: no game file of the player's is opened by it
        Misc.Module05_LoadFile();
        s_places[place].Enter();
    }

    private static void Outside(int room, bool dark)
    {
        savegame_is_darkworld = (byte)(dark ? 0x40 : 0);
        dungeon_room_index = (ushort)room;
        Hud.Hud_SearchForEquippedItem();
        Hud.Hud_Rebuild();
        Hud.Hud_UpdateEquippedItem();
        Enter(8);
    }

    private static void Inside(int entrance)
    {
        savegame_is_darkworld = 0;
        which_entrance = (byte)entrance;
        Enter(6);
    }

    private static void Enter(byte module)
    {
        death_var5 = death_var4 = 0;
        main_module_index = module;
        submodule_index = subsubmodule_index = 0;
    }

    // ---------------------------------------------------------------- what goes on there

    private int Dice(int sides)
    {
        _dice = _dice * 1103515245 + 12345;
        return (int)((_dice >> 16) % (uint)sides);
    }

    // A point of the picture, or a little past its sides (a wide one shows them).
    private (int X, int Y) Somewhere() => (BG2HOFS_copy2 + 128 + Dice(341) - 170, BG2VOFS_copy2 + 112 + Dice(181) - 90);

    /// <summary>One more enemy on open ground when some are missing: beaten, or left behind.</summary>
    private void Crowd()
    {
        int there = 0;
        for (int k = 0; k <= ExtSpriteSlots.Last; k++)
            if (sprite_state[k] != 0)
                there++;
        if (there >= kEnemies)
            return;
        var enemies = s_places[_place].Enemies;
        int type = (int)enemies[Dice(enemies.Length)];
        for (int tries = 0; tries < 8; tries++)
        {
            var (x, y) = Somewhere();
            ushort column = (ushort)(x + 8);
            if (Math.Abs(x - link_x_coord) + Math.Abs(y - link_y_coord) < 48 || Sprite.GetTileAttribute(link_is_on_lower_level, ref column, (ushort)(y + 12)) != 0)
                continue;
            ActorQuery.SpawnGameSprite(type, x, y);
            return;
        }
    }

    /// <summary>Link's rods and a blast, now and then.</summary>
    private void Strike()
    {
        switch (_frames % 120)
        {
            case 10 or 70: Ancilla.AncillaAdd_FireRodShot(2, 1); break;
            case 40 or 100: Ancilla.AncillaAdd_IceRodShot(0xb, 1); break;
            case 20:
                var (x, y) = Somewhere();
                Ancilla.ModEffect_BigBlast(x, y);
                break;
            case 50 or 80 or 110:
                (x, y) = Somewhere();
                Ancilla.ModEffect_IceShatter(x, y);
                break;
        }
    }

    // ---------------------------------------------------------------- the options

    private void Set(int options)
    {
        var s = SettingsStore.CopyOfOwn();
        var own = s.Effects;
        s.Effects = new EffectSettings { WorldMap = own.WorldMap, MapNames = own.MapNames };   // (the map is not shown, and long to make)
        (s.Display.FpsLimit, s.Display.RenderLines, s.Display.HudSize, s.Display.Filter, s.Display.ScreenEffect, s.Display.Brightness) = (60, 0, 100, "", "", 100);
        s.Controls.GameSpeed = 1;
        bool wide = Options[options] == "wide";
        (s.Display.AspectRatio, s.Display.TallerScreen) = (wide ? "21:9" : "4:3", wide);
        (s.Display.FillScreen, s.Display.MotionSmoothing, s.Display.ConsoleEnemies) = (true, true, false);
        if (!s.Display.Fullscreen && !OperatingSystem.IsAndroid())   // (a phone: it has the screen already)
            (s.Display.Fullscreen, s.Display.Resolution) = (true, "auto");
        PicturePresets.Choose(s, Options[options] switch { "fast" => PicturePreset.Fast, "balanced" => PicturePreset.Balanced, _ => PicturePreset.Beautiful });
        s.Effects.WorldMap = own.WorldMap;
        SettingsStore.Try(s);
        _apply();
    }

    private void Begin(int options)
    {
        _options = options;
        Set(options);
        lock (_sound)
            ZeldaRtl.RestoreState(_start);
        (_frames, _dice) = (0, 1);
        Next(Stage.Settling);
    }

    private void Next(Stage stage)
    {
        _stage = stage;
        _since = Stopwatch.GetTimestamp();
        if (stage == Stage.Timing)
        {
            _times.Clear();
            (_shown, _game, _draw, _whole, _gameFrames, _pictures, _weighed) = (0, 0, 0, 0, 0, 0, 0);
        }
    }

    // ---------------------------------------------------------------- once a picture, and what the engine tells

    /// <summary>On to the next part when this one is over. Throws when a place is not reached.</summary>
    public void Step()
    {
        double seconds = Stopwatch.GetElapsedTime(_since).TotalSeconds;
        switch (_stage)
        {
            case Stage.Going:
                if (_still >= kStill && !_alone())
                    break;
                if (_still >= kStill)
                {
                    lock (_sound)
                        _start = ZeldaRtl.CaptureState();
                    Begin(0);
                }
                else if (_still == 0 && _frames > kLongest)
                    throw new InvalidOperationException($"the {s_places[_place].Name} was not reached (module {main_module_index:x2}.{submodule_index:x2})");
                break;
            case Stage.Settling when seconds >= kSettle:
                Next(Stage.Timing);
                break;
            case Stage.Timing when seconds >= kTime:
                Keep(seconds);
                Next(Stage.Weighing);
                break;
            case Stage.Weighing when seconds >= kWeigh:
                if (_weighed != 0)
                    _results[^1] = _results[^1] with { Whole = Round(Ms(_whole) / _weighed + _results[^1].Game) };
                GameLog.Log($"[SPEED] {_results[^1]}");
                if (_options + 1 < Options.Count)
                    Begin(_options + 1);
                else if (_place + 1 < s_places.Length)
                    lock (_sound)
                        Go(_place + 1);
                else
                    _stage = Stage.Done;
                break;
        }
    }

    private void Keep(double seconds)
    {
        var t = _times.Order().ToList();
        double At(double part) => t.Count == 0 ? seconds * 1000 : t[Math.Min(t.Count - 1, (int)(t.Count * part))];
        _results.Add(new Result(s_places[_place].Name, Options[_options], $"{_display.SnesWidth}x{_display.SnesHeight}", Round(_pictures / seconds), Math.Round(100 * _gameFrames / (seconds * FrameClock.GameHz)),
            Round(At(0.99)), Round(At(1)), t.Count(x => x > kPause), Round(Ms(_game) / Math.Max(1, _gameFrames)), Round(Ms(_draw) / Math.Max(1, _pictures)), 0));
    }

    /// <summary>A game frame was run, begun at that time.</summary>
    public void FrameRun(long began)
    {
        _frames++;
        _still = main_module_index is 7 or 9 && submodule_index == 0 ? _still + 1 : 0;
        if (_stage == Stage.Timing)
        {
            _game += Stopwatch.GetTimestamp() - began;
            _gameFrames++;
        }
        if (_still == 0)
            return;
        // Link comes through it: nothing hurts him
        link_disable_sprite_damage = 1;
        link_health_current = link_health_capacity;
        Crowd();
        if (!Readying)
            Strike();
    }

    /// <summary>A picture was drawn, begun at that time, and given to the window (<see cref="Presentation.WindowPicture"/>), not shown yet. In the last second of a part it is waited for: a point of it read back.</summary>
    public void Drawn(long began)
    {
        if (_stage == Stage.Timing)
            _draw += Stopwatch.GetTimestamp() - began;
        else if (_stage == Stage.Weighing)
        {
            try { _gd.GetBackBufferData(new Rectangle(0, 0, 1, 1), _pixel, 0, 1); }
            catch (Exception ex)
            {
                GameLog.LogOnce("speed_weigh", $"[SPEED] the graphics card's time is not known: {ex.Message}");
                return;
            }
            _whole += Stopwatch.GetTimestamp() - began;
            _weighed++;
        }
    }

    /// <summary>The picture is on the screen.</summary>
    public void Shown()
    {
        if (_stage != Stage.Timing)
            return;
        long now = Stopwatch.GetTimestamp();
        if (_shown != 0)
            _times.Add(Ms(now - _shown));
        _shown = now;
        _pictures++;
    }

    private static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
    private static double Round(double x) => Math.Round(x, 1);
}
