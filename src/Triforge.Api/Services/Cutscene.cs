using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// A cutscene: steps run one after the other, one game frame at a time, while the player's buttons are ignored
/// (except to read texts): Link walks where it says with the game's own walking (walls, slopes and animations as
/// when the player walks), the camera moves, texts show, the mod's own actions run.
/// <code>
/// new Cutscene()
///     .Walk(Game.Link.X, Game.Link.Y - 48).Face(Facing.Down)
///     .CameraTo(Game.Link.X + 96, Game.Link.Y).Wait(60).Say("Look!").CameraBack()
///     .Do(() => Game.Sound.PlayEffect(SoundEffect.SwordSwing1))
///     .Start();
/// </code>
/// One cutscene runs at a time; starting one while another runs queues it after.
/// </summary>
public sealed class Cutscene
{
    /// <summary>A new cutscene, empty: add its steps, then play it.</summary>
    public Cutscene() { }

    private readonly List<Func<Step>> _steps = new();

    // A step: returns true when it is done; Buttons: what Link's controller holds this frame.
    private sealed class Step
    {
        public Func<int, bool> Update;   // frame of the step (0 first) -> done
        public Buttons Held;
        public bool PassButtons;          // the player's own buttons (to read a text)
    }

    /// <summary>Link walks to world point (x, y) (his top left), the game's way; he stops if he cannot go on.</summary>
    public Cutscene Walk(int x, int y)
    {
        _steps.Add(() =>
        {
            var st = new Step();
            int stuck = 0, lastX = -1, lastY = -1;
            st.Update = f =>
            {
                st.Held = 0;
                if (!WorldRegistry.Instance.IsPlaying)
                    return false;   // still coming in through a door, in a transition...
                int dx = x - PlayerCharacter.Instance.X, dy = y - PlayerCharacter.Instance.Y;
                if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1)
                    return true;
                stuck = PlayerCharacter.Instance.X == lastX && PlayerCharacter.Instance.Y == lastY ? stuck + 1 : 0;
                (lastX, lastY) = (PlayerCharacter.Instance.X, PlayerCharacter.Instance.Y);
                if (stuck > 30)
                    return true;
                st.Held = (dx > 1 ? Buttons.Right : dx < -1 ? Buttons.Left : 0) | (dy > 1 ? Buttons.Down : dy < -1 ? Buttons.Up : 0);
                return false;
            };
            return st;
        });
        return this;
    }

    /// <summary>Link walks by (dx, dy) pixels from where he is when the step starts.</summary>
    public Cutscene WalkBy(int dx, int dy)
    {
        _steps.Add(() =>
        {
            // From where Link is once he can walk (the step may start while he still comes in through a door).
            Step inner = null;
            var st = new Step();
            st.Update = f =>
            {
                if (inner == null)
                {
                    if (!WorldRegistry.Instance.IsPlaying)
                        return false;
                    inner = new Cutscene().Walk(PlayerCharacter.Instance.X + dx, PlayerCharacter.Instance.Y + dy)._steps[0]();
                }
                bool done = inner.Update(f);
                st.Held = inner.Held;
                return done;
            };
            return st;
        });
        return this;
    }

    /// <summary>Link turns to face a direction.</summary>
    public Cutscene Face(Facing facing) => Do(() =>
    {
        link_direction_facing = (byte)((int)facing << 1);
        link_direction_last = (byte)(facing switch { Facing.Up => 8, Facing.Down => 4, Facing.Left => 2, _ => 1 });
    });

    /// <summary>Waits <paramref name="frames"/> frames (60 a second).</summary>
    public Cutscene Wait(int frames)
    {
        _steps.Add(() => new Step { Update = f => f >= frames });
        return this;
    }

    /// <summary>Holds buttons for a few frames (B: a sword swing, A: talk or lift, Y: the item...).</summary>
    public Cutscene Press(Buttons buttons, int frames = 1)
    {
        _steps.Add(() => new Step { Held = buttons, Update = f => f >= frames });
        return this;
    }

    /// <summary>Shows a text (a game message's number or a mod's text's Id, <see cref="Message.Id"/>) and waits until the player closed it.</summary>
    public Cutscene Say(MessageId message) => Say((int)message);
    internal Cutscene Say(int message)
    {
        _steps.Add(() =>
        {
            bool opened = false;
            return new Step
            {
                PassButtons = true,
                Update = f =>
                {
                    if (f == 0)
                        TextRegistry.Instance.Show(message);
                    if (main_module_index == 0x0e && submodule_index == 0x02)
                        opened = true;
                    return opened && WorldRegistry.Instance.IsPlaying || f > 60 * 60;
                },
            };
        });
        return this;
    }

    /// <summary>Shows a text of the mod's own (registered once) and waits until it is closed.</summary>
    public Cutscene Say(string text)
    {
        int id = TextRegistry.Instance.Register(text);
        return Say(id);
    }

    /// <summary>Moves the camera to center world point (x, y), and waits until it is there (or as far as it goes).</summary>
    public Cutscene CameraTo(int x, int y, int speed = 2)
    {
        _steps.Add(() =>
        {
            GameCamera.Instance.PanTo(x, y, speed);
            int lastX = -1, lastY = -1, still = 0;
            return new Step
            {
                Update = f =>
                {
                    // Done once the camera's point is there and the view stopped following it (it may stop
                    // earlier at an area's or room's edge).
                    still = GameCamera.Instance.X == lastX && GameCamera.Instance.Y == lastY ? still + 1 : 0;
                    (lastX, lastY) = (GameCamera.Instance.X, GameCamera.Instance.Y);
                    return GameCamera.Instance.Arrived && still >= 4 || f > 60 * 30;
                },
            };
        });
        return this;
    }

    /// <summary>The camera goes back to Link, and the step waits until it is there.</summary>
    public Cutscene CameraBack(int speed = 2)
    {
        _steps.Add(() =>
        {
            GameCamera.Instance.Follow(speed);
            return new Step { Update = f => !GameCamera.Instance.IsLed || f > 60 * 30 };
        });
        return this;
    }

    /// <summary>Runs an action of the mod (spawn a sprite, play a sound, give an item...).</summary>
    public Cutscene Do(Action action)
    {
        _steps.Add(() => new Step { Update = f => { action(); return true; } });
        return this;
    }

    /// <summary>Waits until a condition holds (checked every frame).</summary>
    public Cutscene WaitUntil(Func<bool> condition)
    {
        _steps.Add(() => new Step { Update = f => condition() });
        return this;
    }

    /// <summary>Runs the cutscene from its first step (after the one running, if any); it can be run again later.</summary>
    public void Start()
    {
        _index = -1;
        _step = null;
        GameCutscenes.Instance.Queue(this);
    }

    // ---- Running ----

    private int _index = -1, _frame;
    private Step _step;

    // One frame of the cutscene, after the game's frame: false once it is over.
    internal bool Advance()
    {
        while (true)
        {
            if (_step == null)
            {
                if (++_index >= _steps.Count)
                    return false;
                _step = _steps[_index]();
                _frame = 0;
            }
            bool done = _step.Update(_frame++);
            if (!done)
                return true;
            _step = null;   // the next step starts in this same frame (actions, a walk's first buttons)
        }
    }

    internal Buttons Held => _step?.Held ?? 0;
    internal bool PassButtons => _step?.PassButtons ?? false;
}
