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

/// <summary>What Triforge itself does at an input of the player's choice, beside the pause menu and saving and quitting.</summary>
internal enum Shortcut { Turbo, SaveState, LoadState, Screenshot }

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

    // ---- The pause menu's own inputs (not a SNES button): one, or several held together (a combination) on the keyboard
    // and on a controller. Escape always opens it too. settings.json: controls.keyboardMenu / gamepadMenu "A & B".
    /// <summary>The most inputs a combination holds.</summary>
    public const int Together = 4;
    public static readonly InputBinding[] DefaultMenuKeyboard = { InputBinding.Key(Keys.Escape), default, default, default };
    public static readonly InputBinding[] DefaultMenuController = { InputBinding.Pad(PadInput.RightStick), default, default, default };
    public static readonly InputBinding[] MenuKeyboard = (InputBinding[])DefaultMenuKeyboard.Clone();
    public static readonly InputBinding[] MenuController = (InputBinding[])DefaultMenuController.Clone();

    /// <summary>The pause menu's inputs held now: all of the keyboard's, or all of a controller's.</summary>
    public static bool MenuHeld(KeyboardState kb) => AllHeld(MenuKeyboard, kb) || AllHeld(MenuController, kb) || TouchPad.MenuHeld
        || AllHeld(s_shoulders, kb) && MenuIsShoulders;

    /// <summary>The pause menu's inputs on one side as they work now (see <see cref="MenuIsShoulders"/>).</summary>
    public static InputBinding[] MenuInputs(bool keyboard) => keyboard ? MenuKeyboard : MenuIsShoulders ? s_shoulders : MenuController;

    // A controller with no right stick to click, as the Super Nintendo's: L and R together open the pause menu, until the
    // player chooses something else.
    private static bool MenuIsShoulders => MenuController.AsSpan().SequenceEqual(DefaultMenuController) && InputDevice.NoRightStick;
    private static InputBinding[] s_shoulders = { Controller[(int)SnesButton.L], Controller[(int)SnesButton.R] };

    // ---- Marking a moment for a bug report while playing: as the pause menu's, one input or several held together.
    // settings.json: controls.keyboardMark / gamepadMark ("none": nothing).
    private static readonly InputBinding[] s_markKeyboard = new InputBinding[Together], s_markController = new InputBinding[Together];

    private static void DefaultMark()
    {
        Array.Clear(s_markKeyboard);
        Array.Clear(s_markController);
        (s_markKeyboard[0], s_markController[0]) = (InputBinding.Key(Keys.M), InputBinding.Pad(PadInput.LeftStick));
    }

    /// <summary>The inputs that mark a moment on one side, held together; empty: none (one alone that a player gave to a button
    /// of the game, to the pause menu or to a shortcut is theirs).</summary>
    public static InputBinding[] MarkInputs(bool keyboard)
    {
        var inputs = Array.FindAll(keyboard ? s_markKeyboard : s_markController, b => !b.IsNone);
        return inputs.Length == 1 && HasOtherUse(inputs[0]) ? Array.Empty<InputBinding>() : inputs;
    }

    private static bool HasOtherUse(InputBinding b)
    {
        if (Array.IndexOf(b.IsKeyboard ? Keyboard : Controller, b) >= 0)
            return true;
        var menu = b.IsKeyboard ? MenuKeyboard : MenuController;
        if (menu[0] == b && menu[1].IsNone)
            return true;
        for (int s = 0; s < Shortcuts; s++)
            if (ShortcutInputs((Shortcut)s, b.IsKeyboard) is { Length: 1 } one && one[0] == b)
                return true;
        return false;
    }

    public static bool MarkHeld(KeyboardState kb) => AllHeld(MarkInputs(true), kb) || AllHeld(MarkInputs(false), kb);

    /// <summary>Sets the inputs that mark a moment on one side (none: nothing) and saves.</summary>
    public static void SetMark(bool keyboard, params InputBinding[] inputs)
    {
        var side = keyboard ? s_markKeyboard : s_markController;
        for (int i = 0; i < Together; i++)
            side[i] = i < inputs.Length ? inputs[i] : InputBinding.None;
        Save();
    }

    // ---- Saving and going back to the game files at once: several inputs held together, the SNES's L, R, Start and
    // Select until the player chooses others. settings.json: controls.keyboardSaveQuit / gamepadSaveQuit.
    private static InputBinding[] s_quitKeyboard, s_quitController;   // null: the SNES buttons, empty: nothing
    private static readonly SnesButton[] s_quitButtons = { SnesButton.L, SnesButton.R, SnesButton.Start, SnesButton.Select };

    /// <summary>The inputs that save and go back to the game files on one side, held together; empty: none.</summary>
    public static InputBinding[] QuitInputs(bool keyboard)
    {
        if ((keyboard ? s_quitKeyboard : s_quitController) is { } chosen)
            return chosen;
        var side = keyboard ? Keyboard : Controller;
        var r = Array.ConvertAll(s_quitButtons, b => side[(int)b]);
        return Array.Exists(r, b => b.IsNone) ? Array.Empty<InputBinding>() : r;
    }

    /// <summary>The inputs that save and go back to the game files are held now, all of them.</summary>
    public static bool QuitHeld(KeyboardState kb) => AllHeld(QuitInputs(true), kb) || AllHeld(QuitInputs(false), kb);

    /// <summary>The game's buttons (joypad bits) among those inputs: Start and Select are not for the game while the others are held.</summary>
    public static int QuitBits
    {
        get
        {
            int bits = 0;
            foreach (bool keyboard in new[] { true, false })
                foreach (var b in QuitInputs(keyboard))
                    if (Array.IndexOf(keyboard ? Keyboard : Controller, b) is >= 0 and var i)
                        bits |= 1 << Bit[i];
            return bits;
        }
    }

    /// <summary>Sets the inputs that save and go back to the game files on one side (empty: none) and saves.</summary>
    public static void SetQuit(bool keyboard, InputBinding[] inputs)
    {
        if (keyboard) s_quitKeyboard = inputs; else s_quitController = inputs;
        Save();
    }

    // ---- Triforge's own shortcuts: one input, or several held together, on each side. settings.json: controls.keyboardTurbo...
    public const int Shortcuts = 4;
    private static readonly InputBinding[][] s_shortcutKeyboard = new InputBinding[Shortcuts][], s_shortcutController = new InputBinding[Shortcuts][];   // null: as it comes, empty: nothing

    private static readonly InputBinding[] s_f11 = { InputBinding.Key(Keys.F11) };

    /// <summary>A shortcut's inputs on one side; empty: none (or the turbo's own key, that MonoGame has no name for: <see cref="TurboHasItsKey"/>).</summary>
    public static InputBinding[] ShortcutInputs(Shortcut s, bool keyboard) =>
        (keyboard ? s_shortcutKeyboard : s_shortcutController)[(int)s]
        ?? (keyboard && s == Shortcut.Screenshot ? s_f11 : Array.Empty<InputBinding>());

    /// <summary>The turbo is still on the key it comes with, the one left of 1.</summary>
    public static bool TurboHasItsKey => s_shortcutKeyboard[(int)Shortcut.Turbo] == null;

    /// <summary>The shortcut's inputs are held now (on one side, all of them).</summary>
    public static bool ShortcutHeld(Shortcut s, KeyboardState kb) =>
        AllHeld(ShortcutInputs(s, true), kb) || AllHeld(ShortcutInputs(s, false), kb) || s == Shortcut.Turbo && TurboHasItsKey && TurboKey.IsHeld();

    /// <summary>Sets a shortcut's inputs on one side (empty: none) and saves.</summary>
    public static void SetShortcut(Shortcut s, bool keyboard, InputBinding[] inputs)
    {
        (keyboard ? s_shortcutKeyboard : s_shortcutController)[(int)s] = inputs;
        Save();
    }

    /// <summary>
    /// The game's buttons (joypad bits) of the shortcuts held now: the press that completes one is not for the game (a
    /// trigger and Y for a state: the item must not be used too).
    /// </summary>
    public static int ShortcutBitsHeld(KeyboardState kb)
    {
        int bits = 0;
        for (int s = 0; s < Shortcuts; s++)
            foreach (bool keyboard in s_bothSides)
            {
                var combo = ShortcutInputs((Shortcut)s, keyboard);
                if (combo.Length < 2 || !AllHeld(combo, kb))
                    continue;
                foreach (var b in combo)
                    if (Array.IndexOf(keyboard ? Keyboard : Controller, b) is >= 0 and var i)
                        bits |= 1 << Bit[i];
            }
        return bits;
    }
    private static readonly bool[] s_bothSides = { true, false };

    private static bool AllHeld(InputBinding[] combo, KeyboardState kb)
    {
        bool any = false;
        foreach (var b in combo)
        {
            if (b.IsNone)
                continue;
            if (!IsBindingHeld(b, kb) && !IsScripted(b))
                return false;
            any = true;
        }
        return any;
    }

    /// <summary>The game's buttons a test script holds now (TF_HOLD), as a controller's own.</summary>
    internal static int Scripted { get; set; }

    private static bool IsScripted(InputBinding b) =>
        Scripted != 0 && Array.IndexOf(Controller, b) is >= 0 and var i && (Scripted & 1 << Bit[i]) != 0;

    // ---- The buttons in the menus: the game's, with the player's own to confirm and to go back when they want others
    // there (the one that had that input gets the other's place). settings.json: controls.keyboardInMenus / gamepadInMenus.
    private static readonly InputBinding[] s_chosenKeyboard = new InputBinding[2], s_chosenController = new InputBinding[2];   // confirm, back; none: the game's A, B
    private static InputBinding[] s_menusKeyboard = DefaultKeyboard, s_menusController = DefaultController;

    /// <summary>One side's inputs as the menus read them, in the SNES buttons' order (A confirms, B goes back).</summary>
    public static InputBinding[] InMenus(bool keyboard) => keyboard ? s_menusKeyboard : s_menusController;

    /// <summary>Sets what confirms (or goes back) in the menus on one side; none: as in the game. The other takes its old input when it had this one. Saves.</summary>
    public static void SetInMenus(bool keyboard, bool confirm, InputBinding input)
    {
        var chosen = keyboard ? s_chosenKeyboard : s_chosenController;
        var now = InMenus(keyboard);
        int mine = confirm ? 0 : 1, other = 1 - mine;
        var (had, others) = (now[(int)(confirm ? SnesButton.A : SnesButton.B)], now[(int)(confirm ? SnesButton.B : SnesButton.A)]);
        chosen[mine] = input;
        if (input.IsNone)
            chosen[other] = InputBinding.None;   // (the two go back together: one alone would leave both on the same input)
        else if (others == input)
            chosen[other] = had;
        Save();
    }

    private static InputBinding[] MadeForMenus(InputBinding[] side, InputBinding[] chosen)
    {
        var r = (InputBinding[])side.Clone();
        foreach (var (button, input) in new[] { (SnesButton.A, chosen[0]), (SnesButton.B, chosen[1]) })
        {
            if (input.IsNone)
                continue;
            int had = Array.IndexOf(r, input);
            if (had >= 0)
                r[had] = r[(int)button];
            r[(int)button] = input;
        }
        return r;
    }

    /// <summary>The game's buttons held by a test script, as the menus read them.</summary>
    internal static int ScriptedInMenus(int bits)
    {
        if (bits == 0 || s_chosenController[0].IsNone && s_chosenController[1].IsNone)
            return bits;
        int r = 0;
        for (int i = 0; i < Count; i++)
            if ((bits & 1 << Bit[i]) != 0)
                r |= 1 << Bit[!Controller[i].IsNone && Array.IndexOf(s_menusController, Controller[i]) is >= 0 and var at ? at : i];
        return r;
    }

    /// <summary>Counts the changes of the bindings: an input held through one is not a new press of what it does now.</summary>
    internal static int Changes { get; private set; }

    // What follows from the bindings, after any change of them.
    private static void Follow()
    {
        Changes++;
        s_shoulders = new[] { Controller[(int)SnesButton.L], Controller[(int)SnesButton.R] };
        s_menusKeyboard = MadeForMenus(Keyboard, s_chosenKeyboard);
        s_menusController = MadeForMenus(Controller, s_chosenController);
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

    /// <summary>Sets the pause menu's keyboard or controller inputs (one, or several held together; none: nothing) and saves.</summary>
    public static void SetMenu(bool keyboard, params InputBinding[] inputs)
    {
        var side = keyboard ? MenuKeyboard : MenuController;
        var kept = inputs.Where(b => !b.IsNone).Distinct().ToArray();
        for (int i = 0; i < Together; i++)
            side[i] = i < kept.Length ? kept[i] : InputBinding.None;
        Save();
    }

    /// <summary>Puts the pause menu's inputs back to Escape and the right stick's click, and saves.</summary>
    public static void ResetMenu()
    {
        Array.Copy(DefaultMenuKeyboard, MenuKeyboard, Together);
        Array.Copy(DefaultMenuController, MenuController, Together);
        Save();
    }

    /// <summary>Puts everything that is not a SNES button back as it came: the pause menu, saving and quitting, the shortcuts, the menus' two buttons; saves.</summary>
    public static void ResetOthers()
    {
        s_quitKeyboard = s_quitController = null;
        Array.Clear(s_chosenKeyboard);
        Array.Clear(s_chosenController);
        Array.Clear(s_shortcutKeyboard);
        Array.Clear(s_shortcutController);
        DefaultMark();
        ResetMenu();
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

    /// <summary>The SNES buttons (game joypad bits) held on the keyboard; <paramref name="menus"/>: as the menus read them.</summary>
    public static int KeyboardBits(KeyboardState kb, bool menus = false)
    {
        if (!WindowActive)
            return 0;
        var Keyboard = menus ? s_menusKeyboard : InputBindings.Keyboard;
        int bits = 0;
        for (int i = 0; i < Count; i++)
            if (Keyboard[i].Kind == BindingKind.Key && kb.IsKeyDown((Keys)Keyboard[i].Code))
                bits |= 1 << Bit[i];
        return bits;
    }

    /// <summary>The SNES buttons (game joypad bits) held on any controller; <paramref name="menus"/>: as the menus read them.</summary>
    public static int ControllerBits(bool menus = false)
    {
        var Controller = menus ? s_menusController : InputBindings.Controller;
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
        if (HasJoyBindings(Controller))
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

    private static bool HasJoyBindings(InputBinding[] side)
    {
        foreach (var c in side)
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
        s_prevKeys = new HashSet<Keys>(PlayerKeys.State.GetPressedKeys());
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
        var keys = new HashSet<Keys>(PlayerKeys.State.GetPressedKeys());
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
        var r = Controller.Where(b => !b.IsNone && IsScripted(b)).ToList();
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

    /// <summary>Every input held now on the keyboard, or on the controllers (a test script's buttons too).</summary>
    public static List<InputBinding> HeldNow(bool keyboard) =>
        keyboard ? PlayerKeys.State.GetPressedKeys().Select(InputBinding.Key).ToList() : HeldControllerInputs();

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

    /// <summary>A shortcut's work, as a refusal says it ("F11 is kept for screenshots").</summary>
    public static string ShortcutName(Shortcut s) => s switch
    {
        Shortcut.Turbo => "turbo", Shortcut.SaveState => "saving a state", Shortcut.LoadState => "loading a state", _ => "screenshots",
    };

    /// <summary>
    /// The engine's command already on a key (the save states, pause, cheats...), or null when the key is free for a
    /// SNES button. Escape always opens the pause menu / goes back.
    /// </summary>
    public static string ReservedBy(InputBinding b)
    {
        if (!b.IsNone && (b.IsKeyboard ? MenuKeyboard : MenuController) is var menu && menu[0] == b && menu[1].IsNone)
            return "the pause menu";   // (an input of a combination does its own work too)
        for (int s = 0; s < Shortcuts && !b.IsNone; s++)
            if (ShortcutInputs((Shortcut)s, b.IsKeyboard) is { Length: 1 } one && one[0] == b)
                return ShortcutName((Shortcut)s);
        if (!b.IsNone && MarkInputs(b.IsKeyboard) is [var mark] && mark == b)
            return "marking a bug";
        if (b.Kind != BindingKind.Key)
            return null;
        var k = (Keys)b.Code;
        if (k == Keys.Escape) return "the pause menu";
        if (k >= Keys.F1 && k <= Keys.F10) return $"save state {k - Keys.F1 + 1}";
        if (k == Keys.F12) return "the autotest";
        if (k == Keys.P) return "pause";
        if (k == Keys.OemTilde && TurboHasItsKey) return "turbo";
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
        Array.Copy(DefaultMenuKeyboard, MenuKeyboard, Together);
        Array.Copy(DefaultMenuController, MenuController, Together);
        var c = SettingsStore.General.Controls;
        ReadLine(c.Keyboard, Keyboard, true);
        ReadLine(c.Gamepad, Controller, false);
        ReadMenu(c.KeyboardMenu, MenuKeyboard, true);
        ReadMenu(c.GamepadMenu, MenuController, false);
        DefaultMark();
        ReadMenu(c.KeyboardMark, s_markKeyboard, true);
        ReadMenu(c.GamepadMark, s_markController, false);
        s_quitKeyboard = ReadQuit(c.KeyboardSaveQuit, true);
        s_quitController = ReadQuit(c.GamepadSaveQuit, false);
        ReadShortcut(Shortcut.Turbo, c.KeyboardTurbo, c.GamepadTurbo);
        ReadShortcut(Shortcut.SaveState, c.KeyboardSaveState, c.GamepadSaveState);
        ReadShortcut(Shortcut.LoadState, c.KeyboardLoadState, c.GamepadLoadState);
        ReadShortcut(Shortcut.Screenshot, c.KeyboardScreenshot, c.GamepadScreenshot);
        ReadInMenus(c.KeyboardInMenus, s_chosenKeyboard, true);
        ReadInMenus(c.GamepadInMenus, s_chosenController, false);
        Deadzone = Math.Clamp(c.Deadzone, 0f, 0.95f);
        StickAsDpad = c.StickAsDpad;
        Follow();
        Changed?.Invoke();
    }

    private static void ReadMenu(string line, InputBinding[] into, bool keyboard)
    {
        if (string.IsNullOrWhiteSpace(line))
            return;
        var read = ReadCombination(line, keyboard);
        for (int i = 0; i < Together; i++)
            into[i] = i < read.Length ? read[i] : InputBinding.None;
    }

    private static InputBinding[] ReadCombination(string line, bool keyboard) =>
        line.Split('&').Select(p => InputBinding.Parse(p, keyboard)).Where(b => !b.IsNone).Distinct().Take(Together).ToArray();

    // "": the SNES's buttons (null); "none", or one input alone: nothing
    private static InputBinding[] ReadQuit(string line, bool keyboard) => string.IsNullOrWhiteSpace(line) ? null
        : ReadCombination(line, keyboard) is { Length: > 1 } read ? read : Array.Empty<InputBinding>();

    private static void ReadShortcut(Shortcut s, string keyboard, string controller)
    {
        s_shortcutKeyboard[(int)s] = string.IsNullOrWhiteSpace(keyboard) ? null : ReadCombination(keyboard, true);
        s_shortcutController[(int)s] = string.IsNullOrWhiteSpace(controller) ? null : ReadCombination(controller, false);
    }

    private static string ShortcutLine(Shortcut s, bool keyboard) => QuitLine((keyboard ? s_shortcutKeyboard : s_shortcutController)[(int)s]);

    private static string QuitLine(InputBinding[] combo) => combo == null ? "" : combo.Length == 0 ? "none" : MenuLine(combo);

    private static void ReadInMenus(string line, InputBinding[] into, bool keyboard)
    {
        string[] parts = (line ?? "").Split(',');
        for (int i = 0; i < 2; i++)
            into[i] = i < parts.Length ? InputBinding.Parse(parts[i], keyboard) : InputBinding.None;
        if (!into[0].IsNone && into[0] == into[1])
            into[1] = InputBinding.None;
    }

    private static string InMenusLine(InputBinding[] chosen) => chosen[0].IsNone && chosen[1].IsNone ? "" : Line(chosen);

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
        c.KeyboardMark = MenuLine(s_markKeyboard) is { Length: > 0 } mk ? mk : "none";
        c.GamepadMark = MenuLine(s_markController) is { Length: > 0 } mc ? mc : "none";
        c.KeyboardSaveQuit = QuitLine(s_quitKeyboard);
        c.GamepadSaveQuit = QuitLine(s_quitController);
        (c.KeyboardTurbo, c.GamepadTurbo) = (ShortcutLine(Shortcut.Turbo, true), ShortcutLine(Shortcut.Turbo, false));
        (c.KeyboardSaveState, c.GamepadSaveState) = (ShortcutLine(Shortcut.SaveState, true), ShortcutLine(Shortcut.SaveState, false));
        (c.KeyboardLoadState, c.GamepadLoadState) = (ShortcutLine(Shortcut.LoadState, true), ShortcutLine(Shortcut.LoadState, false));
        (c.KeyboardScreenshot, c.GamepadScreenshot) = (ShortcutLine(Shortcut.Screenshot, true), ShortcutLine(Shortcut.Screenshot, false));
        c.KeyboardInMenus = InMenusLine(s_chosenKeyboard);
        c.GamepadInMenus = InMenusLine(s_chosenController);
        c.Deadzone = Deadzone;
        c.StickAsDpad = StickAsDpad;
        Follow();
        SettingsStore.Save();
        Changed?.Invoke();
    }

    private static string Line(InputBinding[] side) => string.Join(", ", Array.ConvertAll(side, b => b.IniName));
}
