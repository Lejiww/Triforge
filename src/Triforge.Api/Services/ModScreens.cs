using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

using Triforge.Modding;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

/// <summary>The mods' screens: the one shown (one at a time), opening one.</summary>
public sealed partial class ModScreens
{
    /// <summary>The one ModScreens (<c>Game</c> gives it).</summary>
    internal static readonly ModScreens Instance = new();

    private ModScreens() { }

    /// <summary>The retro screen open now, or null.</summary>
    public ModScreen Current { get; private set; }

    /// <summary>A retro screen is open.</summary>
    public bool IsOpen => Current != null;

    /// <summary>The open screen lets the game run under it (<see cref="ModScreen.RunsGame"/>).</summary>
    internal bool RunsGame => Current?.RunsGame == true;

    /// <summary>The open screen dims the game under it (<see cref="ModScreen.DimsGame"/>).</summary>
    internal bool DimsGame => Current?.DimsGame != false;

    // ---- A replay played: what opens a screen then comes with it (a control of the mod's, an item used), and nobody is there
    // to answer. The screen is not shown: it closes once that frame is played, as when the game went on. What was chosen on it
    // comes with the recording: the game as it was then. (Opened by the recording's last frame, it stays: that is where the
    // player stopped, often the very thing to look at.)
    private readonly System.Collections.Generic.Queue<Action> _notShown = new();

    private bool NotShown(bool opens, Action close)
    {
        if (opens || !Engine.Play.Replay.Unattended || !ModHooks.InFrame)
            return false;
        _notShown.Enqueue(close);
        return true;
    }

    /// <summary>A frame was played: the screens it opened in a replay close (host).</summary>
    internal void CloseNotShown()
    {
        while (_notShown.TryDequeue(out var close))
            close();
    }

    /// <summary>Opens a menu of the engine's own for a mod's choice, as a mod's.</summary>
    internal void Open(ModMenuScreen screen)
    {
        if (!NotShown(false, () => Presentation.Ui.UiScreens.Dismiss(screen)))
            Presentation.Ui.UiScreens.Open(screen);
    }

    private readonly ScreenInput s_input = new();
    private Buttons s_prev;
    private double s_heldFor;   // seconds the same buttons have been held (repeat in real time)

    /// <summary>Opens a screen (replacing the one open, if any). The game pauses until it closes.</summary>
    public void Open(ModScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        if (NotShown(screen.OpensInReplays, () =>
            {
                screen.Close();
                Closed(screen);
            }))
            return;
        Current = screen;
        s_input.Frame = 0;
        s_input.Seconds = 0;
        s_prev = (Buttons)~0;   // buttons already held (the one that opened it) do not count as pressed
        s_heldFor = 0;
        _pointerWaits = 7;
        _pointer = null;
        lock (_typed) _typed.Clear();
    }

    // ---- the mouse, or a finger, and what is typed

    private int _pointerWaits;   // the buttons still down since the screen opened
    private (Vector2 At, int Wheel)? _pointer;   // as it was at the update before
    private readonly System.Text.StringBuilder _typed = new();

    /// <summary>The open screen has the keys that write (<see cref="ModScreen.TakesKeyboard"/>).</summary>
    internal bool TakesKeyboard => Current?.TakesKeyboard == true;

    /// <summary>The host: a character was typed.</summary>
    internal void Typed(char c)
    {
        if (Current != null && (!char.IsControl(c) || c == '\b'))
            lock (_typed)
                if (_typed.Length < 256)
                    _typed.Append(c);
    }

    private void ReadPointer()
    {
        bool active = InputBindings.WindowActive || InputDevice.ScriptedMouse != null;
        var m = InputDevice.ScriptedMouse?.Invoke() ?? (active ? Presentation.WindowPicture.OnPicture(Mouse.GetState()) : default);
        var finger = TouchPad.Exists ? TouchPad.Finger : default;
        bool touches = finger.Down || finger.Released;
        var before = _pointer;
        var window = touches ? finger.At : active ? m.Position.ToVector2() : before?.At ?? new Vector2(-1);
        var (view, width, height) = HudPlaces.View;
        s_input.PointerX = (window.X - view.X) * width / Math.Max(1, view.Width);
        s_input.PointerY = (window.Y - view.Y) * height / Math.Max(1, view.Height);
        bool over = s_input.PointerIsOver = (touches || active) && view.Contains(window.ToPoint());
        s_input.PointerMoved = before is { } b && b.At != window;
        int down = (finger.Down || active && m.LeftButton == ButtonState.Pressed ? 1 : 0) | (active && m.RightButton == ButtonState.Pressed ? 2 : 0) | (active && m.MiddleButton == ButtonState.Pressed ? 4 : 0);
        _pointerWaits &= down;
        // (off the picture none is pressed anew, one that is held stays so: something dragged out of it)
        int held = (s_input.Left.IsHeld ? 1 : 0) | (s_input.Right.IsHeld ? 2 : 0) | (s_input.Middle.IsHeld ? 4 : 0);
        down &= ~_pointerWaits & (over ? 7 : held);
        s_input.Left.Frame((down & 1) != 0);
        s_input.Right.Frame((down & 2) != 0);
        s_input.Middle.Frame((down & 4) != 0);
        int wheelAt = active ? m.ScrollWheelValue : before?.Wheel ?? 0, steps = before is { } then && active ? (wheelAt - then.Wheel) / 120 : 0;
        s_input.Wheel = over ? steps : 0;
        _pointer = (window, before is { } w ? w.Wheel + steps * 120 : wheelAt);
        lock (_typed)
        {
            s_input.Text = _typed.ToString();
            _typed.Clear();
        }
    }

    /// <summary>Opens an HD screen (over the options, the game paused).</summary>
    public void Open(ModHdScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        if (!NotShown(screen.OpensInReplays, () => Presentation.Ui.UiScreens.Dismiss(screen)))
            Presentation.Ui.UiScreens.Open(screen);
    }

    /// <summary>Opens a menu the mod described (drawn and run by the engine, over the paused game).</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public void Open(ModMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        Open(new ModMenuScreen(menu, ModLoader.OwnerOf(System.Reflection.Assembly.GetCallingAssembly())));
    }

    /// <summary>Opens an entry of a mod's page (from the options) or a startup screen; false if the mod's code threw.</summary>
    internal bool Open(ModMenuEntry entry)
    {
        try
        {
            if (entry.Build != null)
                Open(new ModMenuScreen(entry.Build(), entry.Mod));
            else if (entry.OpenHd != null)
                Open(entry.OpenHd());
            else
                Open(entry.Open());
            return true;
        }
        catch (Exception ex)
        {
            ModLog.Error(entry.Mod, $"menu '{entry.Label}'", ex);
            return false;
        }
    }

    /// <summary>One frame of the open screen (host, once per picture); seconds: time since the last one.</summary>
    internal void Update(int buttons, double seconds)
    {
        var screen = Current;
        if (screen == null)
            return;
        var held = (Buttons)(buttons & 0xfff);
        s_input.Held = held;
        s_input.Pressed = held & ~s_prev;
        double before = held == s_prev ? s_heldFor : 0;
        s_heldFor = held == s_prev ? s_heldFor + seconds : 0;
        const double delay = Presentation.Ui.UiScreens.RepeatDelay, every = Presentation.Ui.UiScreens.RepeatEvery;
        s_input.RepeatTick = s_heldFor >= delay && Math.Floor((s_heldFor - delay) / every) != Math.Floor((before - delay) / every);
        s_prev = held;
        ReadPointer();
        s_input.Frame++;
        s_input.Seconds += seconds;
        try { screen.Update(s_input); }
        catch (Exception ex) { Fail(screen, "Update", ex); }
        if (screen.IsClosed && Current == screen)
        {
            Current = null;
            Closed(screen);
        }
    }

    private void Closed(ModScreen screen)
    {
        try { screen.OnClose(); }
        catch (Exception ex) { Fail(screen, "OnClose", ex); }
    }

    /// <summary>Draws the open screen onto a canvas of the game picture's size (host).</summary>
    internal bool Draw(Canvas canvas)
    {
        var screen = Current;
        if (screen == null)
            return false;
        canvas.Clear();
        try { screen.Draw(canvas); }
        catch (Exception ex) { Fail(screen, "Draw", ex); }
        return true;
    }

    internal Canvas NewCanvas(int w, int h) => new(w, h);
    internal Color[] PixelsOf(Canvas c) => c.Pixels;

    private void Fail(ModScreen screen, string where, Exception ex)
    {
        ModLog.Error(ModLoader.OwnerOf(screen.GetType().Assembly), $"{screen.GetType().Name}.{where}", ex);
        if (Current == screen)
            Current = null;   // a broken screen closes so the game does not stay paused
    }
}
