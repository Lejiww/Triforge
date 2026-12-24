using System.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Presentation.Settings;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;
using Triforge.Diagnostics;

namespace Triforge.Presentation.Input;

/// <summary>The 12 buttons of the SNES controller, in the order of the settings' "keyboard" / "gamepad" lines (as zelda3.ini's "Controls =").</summary>
internal enum SnesButton { Up, Down, Left, Right, Select, Start, A, B, X, Y, L, R }

/// <summary>What a binding listens to.</summary>
internal enum BindingKind
{
    None,
    Key,          // a keyboard key (Code = Keys)
    Pad,          // a button of a recognised controller (Code = PadInput), any of the four
    JoyButton,    // a button of any other controller (Code = button index)
    JoyAxis,      // an axis of any other controller pushed one way (Code = axis, Dir = +1 / -1)
    JoyHat,       // a hat of any other controller (Code = hat, Dir = 1 up, 2 down, 4 left, 8 right)
}

/// <summary>The inputs of a recognised controller (SDL game controller: Xbox, PlayStation, Switch... layouts).</summary>
internal enum PadInput
{
    A, B, X, Y, Back, Guide, Start, LeftStick, RightStick, LeftShoulder, RightShoulder,
    DPadUp, DPadDown, DPadLeft, DPadRight, LeftTrigger, RightTrigger,
    LeftStickUp, LeftStickDown, LeftStickLeft, LeftStickRight,
    RightStickUp, RightStickDown, RightStickLeft, RightStickRight,
}

/// <summary>One input bound to a SNES button: a key, a controller button, an axis direction or a hat direction.</summary>
internal readonly record struct InputBinding(BindingKind Kind, int Code = 0, int Dir = 0)
{
    public static readonly InputBinding None = default;
    public bool IsNone => Kind == BindingKind.None;
    public bool IsKeyboard => Kind == BindingKind.Key;
    public static InputBinding Key(Keys k) => new(BindingKind.Key, (int)k);
    public static InputBinding Pad(PadInput p) => new(BindingKind.Pad, (int)p);

    // zelda3.ini names: the C's SDL names for keys and controller buttons (zelda3.ini stays readable by the C for
    // those), plus the port's own names for sticks, triggers and other controllers.
    private static readonly string[] kPadNames =
    {
        "A", "B", "X", "Y", "Back", "Guide", "Start", "L3", "R3", "Lb", "Rb",
        "DpadUp", "DpadDown", "DpadLeft", "DpadRight", "L2", "R2",
        "LsUp", "LsDown", "LsLeft", "LsRight", "RsUp", "RsDown", "RsLeft", "RsRight",
    };
    private static readonly string[] kPadDisplay =
    {
        "A", "B", "X", "Y", "Back", "Guide", "Start", "L3", "R3", "LB", "RB",
        "D-pad Up", "D-pad Down", "D-pad Left", "D-pad Right", "LT", "RT",
        "L-stick Up", "L-stick Down", "L-stick Left", "L-stick Right",
        "R-stick Up", "R-stick Down", "R-stick Left", "R-stick Right",
    };
    private static readonly string[] kHatDirs = { "Up", "Down", "Left", "Right" };

    /// <summary>The name written in the settings ("" for none): the C's zelda3.ini names.</summary>
    public string IniName => Kind switch
    {
        BindingKind.Key => Config.NameOfKey(KeyTranslation.ToGame((Keys)Code)),
        BindingKind.Pad => kPadNames[Code],
        BindingKind.JoyButton => $"Joy Button {Code}",
        BindingKind.JoyAxis => $"Joy Axis {Code}{(Dir > 0 ? "+" : "-")}",
        BindingKind.JoyHat => $"Joy Hat {Code} {kHatDirs[HatIndex(Dir)]}",
        _ => "",
    };

    /// <summary>The name shown to the player.</summary>
    public string DisplayName => Kind switch
    {
        BindingKind.Key => Config.DisplayNameOfKey(KeyTranslation.ToGame((Keys)Code)),
        BindingKind.Pad => kPadDisplay[Code],
        BindingKind.JoyButton => $"Button {Code + 1}",
        BindingKind.JoyAxis => $"Axis {Code + 1}{(Dir > 0 ? "+" : "-")}",
        BindingKind.JoyHat => $"Hat {kHatDirs[HatIndex(Dir)]}",
        _ => "-",
    };

    private static int HatIndex(int dir) => dir switch { 1 => 0, 2 => 1, 4 => 2, _ => 3 };

    /// <summary>Reads an input's name (keys, controller buttons, "Joy ..." inputs; the C's zelda3.ini names); None when unknown.</summary>
    public static InputBinding Parse(string s, bool keyboard)
    {
        s = (s ?? "").Trim();
        if (s.Length == 0)
            return None;
        if (keyboard)
        {
            var k = KeyTranslation.FromGame(Config.KeyFromName(s));
            return k == Keys.None ? None : Key(k);
        }
        for (int i = 0; i < kPadNames.Length; i++)
            if (string.Equals(s, kPadNames[i], StringComparison.OrdinalIgnoreCase))
                return Pad((PadInput)i);
        // the C's other names of the shoulders and triggers
        if (s.Equals("L1", StringComparison.OrdinalIgnoreCase)) return Pad(PadInput.LeftShoulder);
        if (s.Equals("R1", StringComparison.OrdinalIgnoreCase)) return Pad(PadInput.RightShoulder);
        string[] w = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (w.Length >= 3 && w[0].Equals("Joy", StringComparison.OrdinalIgnoreCase))
        {
            if (w[1].Equals("Button", StringComparison.OrdinalIgnoreCase) && int.TryParse(w[2], out int b))
                return new(BindingKind.JoyButton, b);
            if (w[1].Equals("Axis", StringComparison.OrdinalIgnoreCase) && w[2].Length >= 2
                && int.TryParse(w[2][..^1], out int a) && w[2][^1] is '+' or '-')
                return new(BindingKind.JoyAxis, a, w[2][^1] == '+' ? 1 : -1);
            if (w[1].Equals("Hat", StringComparison.OrdinalIgnoreCase) && w.Length >= 4 && int.TryParse(w[2], out int h))
            {
                int d = Array.FindIndex(kHatDirs, x => x.Equals(w[3], StringComparison.OrdinalIgnoreCase));
                if (d >= 0)
                    return new(BindingKind.JoyHat, h, 1 << d);
            }
        }
        return None;
    }
}

/// <summary>
/// The player's controls (host): for each SNES button one keyboard key and one controller input, read from and saved
/// to settings.json (controls: keyboard, gamepad). Every connected controller counts (the recognised ones by
/// their layout, the others by raw button / axis / hat); a recognised controller's left stick also moves like the
/// d-pad. Changes apply at once.
/// </summary>
internal static class InputBindings
{
    public const int Count = 12;

    /// <summary>The game's joypad bit of each SNES button (B 0, Y 1, Select 2, Start 3, Up 4... A 8, X 9, L 10, R 11).</summary>
    public static readonly int[] Bit = { 4, 5, 6, 7, 2, 3, 8, 0, 9, 1, 10, 11 };

    public static readonly InputBinding[] DefaultKeyboard =
    {
        InputBinding.Key(Keys.Up), InputBinding.Key(Keys.Down), InputBinding.Key(Keys.Left), InputBinding.Key(Keys.Right),
        InputBinding.Key(Keys.RightShift), InputBinding.Key(Keys.Enter), InputBinding.Key(Keys.X), InputBinding.Key(Keys.Z),
        InputBinding.Key(Keys.S), InputBinding.Key(Keys.A), InputBinding.Key(Keys.C), InputBinding.Key(Keys.V),
    };

    // The SNES positions on an Xbox-style layout: SNES A right (B), B bottom (A), X top (Y), Y left (X).
    public static readonly InputBinding[] DefaultController =
    {
        InputBinding.Pad(PadInput.DPadUp), InputBinding.Pad(PadInput.DPadDown), InputBinding.Pad(PadInput.DPadLeft),
        InputBinding.Pad(PadInput.DPadRight), InputBinding.Pad(PadInput.Back), InputBinding.Pad(PadInput.Start),
        InputBinding.Pad(PadInput.B), InputBinding.Pad(PadInput.A), InputBinding.Pad(PadInput.Y), InputBinding.Pad(PadInput.X),
        InputBinding.Pad(PadInput.LeftShoulder), InputBinding.Pad(PadInput.RightShoulder),
    };

    public static readonly InputBinding[] Keyboard = (InputBinding[])DefaultKeyboard.Clone();
    public static readonly InputBinding[] Controller = (InputBinding[])DefaultController.Clone();

    // ---- The pause menu's own inputs (not a SNES button): one or two held together (a combination) on the keyboard
    // and on a controller. Escape always opens it too. settings.json: controls.keyboardMenu / gamepadMenu "A & B".
    public static readonly InputBinding[] DefaultMenuKeyboard = { InputBinding.Key(Keys.Escape), InputBinding.None };
    public static readonly InputBinding[] DefaultMenuController = { InputBinding.Pad(PadInput.RightStick), InputBinding.None };
    public static readonly InputBinding[] MenuKeyboard = (InputBinding[])DefaultMenuKeyboard.Clone();
    public static readonly InputBinding[] MenuController = (InputBinding[])DefaultMenuController.Clone();

    /// <summary>The pause menu's inputs held now: all of the keyboard's (one or two), or all of a controller's.</summary>
    public static bool MenuHeld(KeyboardState kb) => AllHeld(MenuKeyboard, kb) || AllHeld(MenuController, kb) || TouchPad.MenuHeld;

    private static bool AllHeld(InputBinding[] combo, KeyboardState kb)
    {
        bool any = false;
        foreach (var b in combo)
        {
            if (b.IsNone)
                continue;
            if (!IsBindingHeld(b, kb))
                return false;
            any = true;
        }
        return any;
    }

    /// <summary>The input a test run holds now (TF_PRESS), none otherwise.</summary>
    public static InputBinding Injected { get; set; }

    /// <summary>One input held now (a key, or on any connected controller).</summary>
    public static bool IsBindingHeld(InputBinding b, KeyboardState kb)
    {
        if (!Injected.IsNone && b.Equals(Injected))
            return true;
        if (!WindowActive)
            return false;
        switch (b.Kind)
        {
            case BindingKind.Key:
                return kb.IsKeyDown((Keys)b.Code);
            case BindingKind.Pad:
                for (int p = 0; p < kPads; p++)
                {
                    var gp = GamePad.GetState(p);
                    if (gp.IsConnected && IsDown(gp, (PadInput)b.Code))
                        return true;
                }
                return false;
            case BindingKind.None:
                return false;
            default:
                for (int j = 0; j < kJoysticks; j++)
                {
                    if (IsGamepad(j))
                        continue;
                    var js = Joystick.GetState(j);
                    if (js.IsConnected && IsDown(js, b))
                        return true;
                }
                return false;
        }
    }

    /// <summary>Sets the pause menu's keyboard or controller inputs (one, or two held together) and saves.</summary>
    public static void SetMenu(bool keyboard, InputBinding first, InputBinding second)
    {
        var side = keyboard ? MenuKeyboard : MenuController;
        side[0] = first;
        side[1] = second == first ? InputBinding.None : second;
        Save();
    }

    /// <summary>Puts the pause menu's inputs back to Escape and the right stick's click, and saves.</summary>
    public static void ResetMenu()
    {
        Array.Copy(DefaultMenuKeyboard, MenuKeyboard, 2);
        Array.Copy(DefaultMenuController, MenuController, 2);
        Save();
    }

    /// <summary>Stick and trigger travel that counts as pressed (from [gamepad] Deadzone).</summary>
    public static float Deadzone = 0.3f;
    /// <summary>A recognised controller's left stick moves like the d-pad (from [gamepad] analog_stick).</summary>
    public static bool StickAsDpad = true;

    /// <summary>Raised after any change (a binding set, reset or loaded).</summary>
    public static event Action Changed;


    // ---------------------------------------------------------------- reading the devices

    private const int kPads = 4, kJoysticks = 8;

    /// <summary>The game's window has the focus (set each frame by the game): otherwise no key and no controller is
    /// held for it, so what is typed in another window, or a key left held when the focus went, does nothing.</summary>
    public static bool WindowActive = true;

    /// <summary>The SNES buttons (game joypad bits) held on the keyboard.</summary>
    public static int KeyboardBits(KeyboardState kb)
    {
        if (!WindowActive)
            return 0;
        int bits = 0;
        for (int i = 0; i < Count; i++)
            if (Keyboard[i].Kind == BindingKind.Key && kb.IsKeyDown((Keys)Keyboard[i].Code))
                bits |= 1 << Bit[i];
        return bits;
    }

    /// <summary>The SNES buttons (game joypad bits) held on any controller.</summary>
    public static int ControllerBits()
    {
        int bits = TouchPad.Bits;
        if (!WindowActive)
            return 0;
        for (int p = 0; p < kPads; p++)
        {
            var gp = GamePad.GetState(p);
            if (!gp.IsConnected)
                continue;
            for (int i = 0; i < Count; i++)
                if (Controller[i].Kind == BindingKind.Pad && IsDown(gp, (PadInput)Controller[i].Code))
                    bits |= 1 << Bit[i];
            if (StickAsDpad)
            {
                Vector2 s = gp.ThumbSticks.Left;
                if (s.Y > Deadzone) bits |= 1 << Bit[(int)SnesButton.Up];
                if (s.Y < -Deadzone) bits |= 1 << Bit[(int)SnesButton.Down];
                if (s.X < -Deadzone) bits |= 1 << Bit[(int)SnesButton.Left];
                if (s.X > Deadzone) bits |= 1 << Bit[(int)SnesButton.Right];
            }
        }
        if (HasJoyBindings())
            for (int j = 0; j < kJoysticks; j++)
            {
                if (IsGamepad(j))
                    continue;
                var js = Joystick.GetState(j);
                if (!js.IsConnected)
                    continue;
                for (int i = 0; i < Count; i++)
                    if (IsDown(js, Controller[i]))
                        bits |= 1 << Bit[i];
            }
        return bits;
    }

    /// <summary>The SNES button as the player holds it now, on the keyboard or a controller.</summary>
    public static bool IsHeld(SnesButton b, KeyboardState kb) =>
        ((KeyboardBits(kb) | ControllerBits()) & 1 << Bit[(int)b]) != 0;

    private static bool HasJoyBindings()
    {
        foreach (var c in Controller)
            if (c.Kind is BindingKind.JoyButton or BindingKind.JoyAxis or BindingKind.JoyHat)
                return true;
        return false;
    }

    // A joystick SDL also opens as a recognised controller is read through GamePad (by its layout), not raw.
    private static bool IsGamepad(int j)
    {
        try { return Joystick.GetCapabilities(j).IsGamepad; }
        catch (Exception) { return false; }
    }

    private static bool IsDown(GamePadState gp, PadInput p) => p switch
    {
        PadInput.A => gp.Buttons.A == ButtonState.Pressed,
        PadInput.B => gp.Buttons.B == ButtonState.Pressed,
        PadInput.X => gp.Buttons.X == ButtonState.Pressed,
        PadInput.Y => gp.Buttons.Y == ButtonState.Pressed,
        PadInput.Back => gp.Buttons.Back == ButtonState.Pressed,
        PadInput.Guide => gp.Buttons.BigButton == ButtonState.Pressed,
        PadInput.Start => gp.Buttons.Start == ButtonState.Pressed,
        PadInput.LeftStick => gp.Buttons.LeftStick == ButtonState.Pressed,
        PadInput.RightStick => gp.Buttons.RightStick == ButtonState.Pressed,
        PadInput.LeftShoulder => gp.Buttons.LeftShoulder == ButtonState.Pressed,
        PadInput.RightShoulder => gp.Buttons.RightShoulder == ButtonState.Pressed,
        PadInput.DPadUp => gp.DPad.Up == ButtonState.Pressed,
        PadInput.DPadDown => gp.DPad.Down == ButtonState.Pressed,
        PadInput.DPadLeft => gp.DPad.Left == ButtonState.Pressed,
        PadInput.DPadRight => gp.DPad.Right == ButtonState.Pressed,
        PadInput.LeftTrigger => gp.Triggers.Left > 0.5f,
        PadInput.RightTrigger => gp.Triggers.Right > 0.5f,
        PadInput.LeftStickUp => gp.ThumbSticks.Left.Y > Deadzone,
        PadInput.LeftStickDown => gp.ThumbSticks.Left.Y < -Deadzone,
        PadInput.LeftStickLeft => gp.ThumbSticks.Left.X < -Deadzone,
        PadInput.LeftStickRight => gp.ThumbSticks.Left.X > Deadzone,
        PadInput.RightStickUp => gp.ThumbSticks.Right.Y > Deadzone,
        PadInput.RightStickDown => gp.ThumbSticks.Right.Y < -Deadzone,
        PadInput.RightStickLeft => gp.ThumbSticks.Right.X < -Deadzone,
        PadInput.RightStickRight => gp.ThumbSticks.Right.X > Deadzone,
        _ => false,
    };

    private static bool IsDown(JoystickState js, InputBinding b)
    {
        switch (b.Kind)
        {
            case BindingKind.JoyButton:
                return b.Code < js.Buttons.Length && js.Buttons[b.Code] == ButtonState.Pressed;
            case BindingKind.JoyAxis:
                return b.Code < js.Axes.Length && js.Axes[b.Code] * b.Dir > 32767 * Math.Max(Deadzone, 0.5f);
            case BindingKind.JoyHat:
                if (b.Code >= js.Hats.Length)
                    return false;
                var h = js.Hats[b.Code];
                return b.Dir switch
                {
                    1 => h.Up == ButtonState.Pressed, 2 => h.Down == ButtonState.Pressed,
                    4 => h.Left == ButtonState.Pressed, _ => h.Right == ButtonState.Pressed,
                };
            default:
                return false;
        }
    }

    // ---------------------------------------------------------------- detecting a press (rebinding)

    private static HashSet<Keys> s_prevKeys = new();
    private static readonly Queue<InputBinding> s_injected = new();

    /// <summary>A test run's press (TF_PRESS): <see cref="DetectPress"/> reports it next, as if it had just been pressed.</summary>
    public static void InjectPress(InputBinding b)
    {
        lock (s_injected)
            s_injected.Enqueue(b);
    }
    private static readonly HashSet<InputBinding> s_prevController = new();

    /// <summary>
    /// Forgets what is held now: <see cref="DetectPress"/> then reports only inputs pressed after this call (the key
    /// that started listening is not taken for the new binding).
    /// </summary>
    public static void ResetDetection()
    {
        s_prevKeys = new HashSet<Keys>(Microsoft.Xna.Framework.Input.Keyboard.GetState().GetPressedKeys());
        s_prevController.Clear();
        foreach (var b in HeldControllerInputs())
            s_prevController.Add(b);
    }

    /// <summary>
    /// The first input pressed since the last call (a key, a controller button, a trigger, a stick or axis pushed, a
    /// hat), or None. Call it every update while listening.
    /// </summary>
    public static InputBinding DetectPress()
    {
        lock (s_injected)
            if (s_injected.Count != 0)
                return s_injected.Dequeue();
        var found = InputBinding.None;
        var keys = new HashSet<Keys>(Microsoft.Xna.Framework.Input.Keyboard.GetState().GetPressedKeys());
        foreach (var k in keys)
            if (!s_prevKeys.Contains(k) && found.IsNone)
                found = InputBinding.Key(k);
        s_prevKeys = keys;
        var held = HeldControllerInputs();
        foreach (var b in held)
            if (!s_prevController.Contains(b) && found.IsNone)
                found = b;
        s_prevController.Clear();
        foreach (var b in held)
            s_prevController.Add(b);
        return found;
    }

    private static List<InputBinding> HeldControllerInputs()
    {
        var r = new List<InputBinding>();
        for (int p = 0; p < kPads; p++)
        {
            var gp = GamePad.GetState(p);
            if (!gp.IsConnected)
                continue;
            foreach (PadInput i in Enum.GetValues<PadInput>())
                if (IsDown(gp, i))
                    r.Add(InputBinding.Pad(i));
        }
        for (int j = 0; j < kJoysticks; j++)
        {
            if (IsGamepad(j))
                continue;
            var js = Joystick.GetState(j);
            if (!js.IsConnected)
                continue;
            for (int b = 0; b < js.Buttons.Length; b++)
                if (js.Buttons[b] == ButtonState.Pressed)
                    r.Add(new(BindingKind.JoyButton, b));
            for (int a = 0; a < js.Axes.Length; a++)
                if (Math.Abs(js.Axes[a]) > 32767 * 0.6f)
                    r.Add(new(BindingKind.JoyAxis, a, Math.Sign(js.Axes[a])));
            for (int h = 0; h < js.Hats.Length; h++)
                for (int d = 0; d < 4; d++)
                    if (IsDown(js, new(BindingKind.JoyHat, h, 1 << d)))
                        r.Add(new(BindingKind.JoyHat, h, 1 << d));
        }
        return r;
    }

    /// <summary>The names of the controllers connected now.</summary>
    public static List<string> ConnectedControllers()
    {
        var r = new List<string>();
        for (int p = 0; p < kPads; p++)
        {
            var c = GamePad.GetCapabilities(p);
            if (c.IsConnected)
                r.Add(string.IsNullOrEmpty(c.DisplayName) ? $"Controller {p + 1}" : c.DisplayName);
        }
        for (int j = 0; j < kJoysticks; j++)
        {
            var c = Joystick.GetCapabilities(j);
            if (c.IsConnected && !c.IsGamepad)
                r.Add(string.IsNullOrEmpty(c.DisplayName) ? $"Controller {r.Count + 1}" : c.DisplayName);
        }
        return r;
    }

    // ---------------------------------------------------------------- changing the bindings

    /// <summary>
    /// The engine's command already on a key (the save states, pause, cheats...), or null when the key is free for a
    /// SNES button. Escape always opens the pause menu / goes back.
    /// </summary>
    public static string ReservedBy(InputBinding b)
    {
        if (!b.IsNone && Array.IndexOf(b.IsKeyboard ? MenuKeyboard : MenuController, b) >= 0)
            return "the pause menu";
        if (b.Kind != BindingKind.Key)
            return null;
        var k = (Keys)b.Code;
        if (k == Keys.Escape) return "the pause menu";
        if (k >= Keys.F1 && k <= Keys.F10) return $"save state {k - Keys.F1 + 1}";
        if (k == Keys.F11) return "screenshots";
        if (k == Keys.F12) return "the autotest";
        if (k == Keys.P) return "pause";
        if (k == Keys.OemTilde) return "turbo";
        if (k is Keys.LeftControl or Keys.RightControl) return "Ctrl+R (reset)";
        return null;
    }

    /// <summary>
    /// Binds an input to a SNES button (a key on the keyboard side, anything else on the controller side) and saves.
    /// The button that had that input before gets this one's old input (a swap). Returns that button, or null.
    /// </summary>
    public static SnesButton? Set(SnesButton b, InputBinding input)
    {
        var side = input.IsKeyboard ? Keyboard : Controller;
        SnesButton? swapped = null;
        for (int i = 0; i < Count; i++)
            if (i != (int)b && side[i] == input)
            {
                side[i] = side[(int)b];
                swapped = (SnesButton)i;
            }
        side[(int)b] = input;
        Save();
        return swapped;
    }

    /// <summary>Removes the keyboard or the controller input of a SNES button, and saves.</summary>
    public static void Clear(SnesButton b, bool keyboard)
    {
        (keyboard ? Keyboard : Controller)[(int)b] = InputBinding.None;
        Save();
    }

    /// <summary>Puts a SNES button (null: all of them) back to the default inputs, and saves.</summary>
    public static void Reset(SnesButton? b = null)
    {
        for (int i = 0; i < Count; i++)
            if (b == null || (int)b == i)
            {
                // the default may be on another button now: swap it there, like Set
                foreach (var (side, def) in new[] { (Keyboard, DefaultKeyboard), (Controller, DefaultController) })
                {
                    int other = Array.IndexOf(side, def[i]);
                    if (other >= 0 && other != i)
                        side[other] = side[i];
                    side[i] = def[i];
                }
            }
        Save();
    }

    // ---------------------------------------------------------------- settings.json

    /// <summary>Reads the bindings from the settings (empty or unreadable entries keep the defaults).</summary>
    public static void Load()
    {
        Array.Copy(DefaultKeyboard, Keyboard, Count);
        Array.Copy(DefaultController, Controller, Count);
        Array.Copy(DefaultMenuKeyboard, MenuKeyboard, 2);
        Array.Copy(DefaultMenuController, MenuController, 2);
        var c = SettingsStore.General.Controls;
        ReadLine(c.Keyboard, Keyboard, true);
        ReadLine(c.Gamepad, Controller, false);
        ReadMenu(c.KeyboardMenu, MenuKeyboard, true);
        ReadMenu(c.GamepadMenu, MenuController, false);
        Deadzone = Math.Clamp(c.Deadzone, 0f, 0.95f);
        StickAsDpad = c.StickAsDpad;
        Changed?.Invoke();
    }

    private static void ReadMenu(string line, InputBinding[] into, bool keyboard)
    {
        if (string.IsNullOrWhiteSpace(line))
            return;
        string[] parts = line.Split('&');
        for (int i = 0; i < 2; i++)
            into[i] = i < parts.Length ? InputBinding.Parse(parts[i], keyboard) : InputBinding.None;
    }

    private static string MenuLine(InputBinding[] combo) =>
        string.Join(" & ", Array.FindAll(combo, b => !b.IsNone).Select(b => b.IniName));

    private static void ReadLine(string line, InputBinding[] into, bool keyboard)
    {
        if (string.IsNullOrWhiteSpace(line))
            return;
        string[] parts = line.Split(',');
        for (int i = 0; i < Count && i < parts.Length; i++)
            into[i] = InputBinding.Parse(parts[i], keyboard);   // an empty or unknown entry: unbound
    }

    /// <summary>Writes the bindings to the settings (all 12 entries of each side, the menu's inputs) and saves them.</summary>
    public static void Save()
    {
        var c = SettingsStore.General.Controls;
        c.Keyboard = Line(Keyboard);
        c.Gamepad = Line(Controller);
        c.KeyboardMenu = MenuLine(MenuKeyboard);
        c.GamepadMenu = MenuLine(MenuController);
        c.Deadzone = Deadzone;
        c.StickAsDpad = StickAsDpad;
        SettingsStore.Save();
        Changed?.Invoke();
    }

    private static string Line(InputBinding[] side) => string.Join(", ", Array.ConvertAll(side, b => b.IniName));
}
