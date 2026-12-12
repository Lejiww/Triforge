using System;
using System.Collections.Generic;
using System.Numerics;
using Triforge.Presentation.Input;

namespace Triforge.Api;

/// <summary>
/// The player's controls: for each SNES button (<see cref="Buttons"/>, one at a time) one keyboard key and one
/// controller input. The engine reads them for the game and its menus, and keeps them in settings.json (controls, as the C's zelda3.ini [KeyMap] and
/// [GamepadMap] "Controls ="); every change applies at once and is saved. A mod offers the screen to change them.
/// </summary>
public sealed partial class GameControls
{
    /// <summary>The one GameControls (<c>Game</c> gives it).</summary>
    internal static readonly GameControls Instance = new();

    private GameControls() { }

    /// <summary>The 12 SNES buttons, in the order of zelda3.ini's lines.</summary>
    public IReadOnlyList<Buttons> All { get; } = new[]
    {
        Buttons.Up, Buttons.Down, Buttons.Left, Buttons.Right, Buttons.Select, Buttons.Start,
        Buttons.A, Buttons.B, Buttons.X, Buttons.Y, Buttons.L, Buttons.R,
    };

    /// <summary>Raised after any change of the controls (by a mod or on loading).</summary>
    public GameEvent Changed => _changed ??= MakeChanged();

    private GameEvent _changed;

    private static GameEvent MakeChanged()
    {
        var e = new GameEvent("Controls.Changed");
        InputBindings.Changed += e.Raise;
        return e;
    }

    private SnesButton Snes(Buttons b)
    {
        if (b == Buttons.None || BitOperations.PopCount((uint)b) != 1 || (int)b > (int)Buttons.R)
            throw new ArgumentException("one SNES button", nameof(b));
        return (SnesButton)Array.IndexOf(InputBindings.Bit, BitOperations.TrailingZeroCount((uint)b));
    }

    /// <summary>The key of a SNES button (null: none).</summary>
    public ControlInput Keyboard(Buttons b) => ControlInput.From(InputBindings.Keyboard[(int)Snes(b)]);
    /// <summary>The controller input of a SNES button (null: none).</summary>
    public ControlInput Controller(Buttons b) => ControlInput.From(InputBindings.Controller[(int)Snes(b)]);
    /// <summary>The engine's own key for a button.</summary>
    public ControlInput DefaultKeyboard(Buttons b) => ControlInput.From(InputBindings.DefaultKeyboard[(int)Snes(b)]);
    /// <summary>The engine's own controller input for a button.</summary>
    public ControlInput DefaultController(Buttons b) => ControlInput.From(InputBindings.DefaultController[(int)Snes(b)]);

    /// <summary>
    /// Binds an input to a SNES button (a key replaces its key, anything else its controller input) and saves. When
    /// another button had that input, the two swap: <paramref name="swappedWith"/> is that button (else None).
    /// Returns null, or why the input was refused (a key the engine keeps for itself: Escape, F1-F12, P...).
    /// </summary>
    public string Set(Buttons b, ControlInput input, out Buttons swappedWith)
    {
        ArgumentNullException.ThrowIfNull(input);
        var sb = Snes(b);
        swappedWith = Buttons.None;
        if (InputBindings.ReservedBy(input.Binding) is string what)
            return $"{input.Name} is the key of {what}.";
        var other = InputBindings.Set(sb, input.Binding);
        if (other is SnesButton o)
            swappedWith = All[(int)o];
        return null;
    }

    /// <summary>Unbinds the key (keyboard) or the controller input of a SNES button, and saves.</summary>
    public void Clear(Buttons b, bool keyboard) => InputBindings.Clear(Snes(b), keyboard);

    /// <summary>Puts a SNES button back to its default key and controller input, and saves.</summary>
    public void Reset(Buttons b) => InputBindings.Reset(Snes(b));

    /// <summary>Puts every SNES button back to the defaults, and saves.</summary>
    public void ResetAll() => InputBindings.Reset();

    /// <summary>Starts listening for a new input: what is held now does not count (call it when the player asks).</summary>
    public void StartListening() => InputBindings.ResetDetection();

    /// <summary>
    /// While listening, call it every update: the first input pressed since the last call on any device (a key, a
    /// controller button, trigger, stick, axis or hat), or null.
    /// </summary>
    public ControlInput Listen() => ControlInput.From(InputBindings.DetectPress());

    /// <summary>Every SNES button held now, as the player bound them (keyboard and every controller).</summary>
    public Buttons Held =>
        (Buttons)(InputBindings.KeyboardBits(Microsoft.Xna.Framework.Input.Keyboard.GetState()) | InputBindings.ControllerBits());

    /// <summary>The SNES button held now, as the player bound it (keyboard or any controller).</summary>
    public bool IsHeld(Buttons b) =>
        InputBindings.IsHeld(Snes(b), Microsoft.Xna.Framework.Input.Keyboard.GetState());

    // ---- The pause menu (not a SNES button): Escape always, plus one input or two held together on the keyboard
    // and one or two on a controller (default: Escape and the right stick's click).

    /// <summary>The pause menu's keyboard inputs (one, or two held together; empty: Escape only).</summary>
    public IReadOnlyList<ControlInput> MenuKeyboard => Combo(InputBindings.MenuKeyboard);

    /// <summary>The pause menu's controller inputs (one, or two held together; empty: none).</summary>
    public IReadOnlyList<ControlInput> MenuController => Combo(InputBindings.MenuController);

    private List<ControlInput> Combo(InputBinding[] side)
    {
        var r = new List<ControlInput>();
        foreach (var b in side)
            if (!b.IsNone)
                r.Add(ControlInput.From(b));
        return r;
    }

    /// <summary>
    /// Sets the pause menu's inputs: one, or two held together, all keyboard or all controller (that side is
    /// replaced) and saves. Returns null, or why they were refused. An input of a SNES button may be part of a
    /// combination (Select + Start...): the game also sees it, as on the console.
    /// </summary>
    public string SetMenu(params ControlInput[] inputs)
    {
        if (inputs == null || inputs.Length is < 1 or > 2 || Array.Exists(inputs, i => i == null))
            return "One input, or two held together.";
        bool keyboard = inputs[0].IsKeyboard;
        if (inputs.Length == 2 && inputs[1].IsKeyboard != keyboard)
            return "Both on the keyboard, or both on a controller.";
        if (inputs.Length == 1 && !keyboard && Array.IndexOf(InputBindings.Controller, inputs[0].Binding) is int i && i >= 0)
            return $"{inputs[0].Name} is the controller's {All[i]}: hold a second input with it to make a combination.";
        if (inputs.Length == 1 && keyboard && Array.IndexOf(InputBindings.Keyboard, inputs[0].Binding) is int j && j >= 0)
            return $"{inputs[0].Name} is the key of {All[j]}: hold a second key with it to make a combination.";
        InputBindings.SetMenu(keyboard, inputs[0].Binding, inputs.Length == 2 ? inputs[1].Binding : InputBinding.None);
        return null;
    }

    /// <summary>Puts the pause menu's inputs back to Escape and the right stick's click, and saves.</summary>
    public void ResetMenu() => InputBindings.ResetMenu();

    /// <summary>One input held now (to see a combination being made).</summary>
    public bool IsHeld(ControlInput input) =>
        input != null && InputBindings.IsBindingHeld(input.Binding, Microsoft.Xna.Framework.Input.Keyboard.GetState());

    /// <summary>The names of the controllers connected now (empty: none).</summary>
    public IReadOnlyList<string> ConnectedControllers() => InputBindings.ConnectedControllers();
}
