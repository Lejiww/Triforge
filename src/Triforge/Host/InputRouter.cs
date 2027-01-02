using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The keyboard and the controllers each update: the SNES buttons through the player's bindings
/// (Presentation.Input.InputBindings, settings.json controls) and the host's own keys - P pause, the player's shortcuts
/// (turbo, a state saved or loaded, a picture), Escape / the menu input for the pause menu, the inputs that save and quit, the one that marks a bug,
/// F12 the autotest, F1-F10 the state slots, Ctrl+R reset; in the debug
/// mode F3 the debug overlay (F3+B its hitboxes; Shift / Ctrl+F3 still the slot's) and Ctrl+I the inspector. A screen
/// that takes the keyboard (the inspector) leaves only Ctrl+I.
/// </summary>
public sealed class InputRouter
{
    private readonly Action<string> _openPauseMenu;
    private readonly Func<bool, bool> _saveAndQuit;
    private readonly Action _toggleAutoTest, _markBug;
    private readonly Action<int, int> _stateSlot;

    private KeyboardState _prevKeyboard;
    private int _inputState;          // the keyboard and the controllers' buttons
    private int _screenState;         // the same as the menus read them (the player's own buttons there)
    private byte _gamepadButtons;     // the controllers' directions (dropped when the keyboard holds one)
    private bool _menuHeld, _markHeld;
    private long _quitSince;          // the inputs that save and quit are held since then (0: they are not, -1: dealt with)
    private int _quitDown, _quitKept; // the game's buttons among them: those down, those that are not for the game
    private KeyboardState _keyboard;  // this update's
    private readonly bool[] _shortcutHeld = new bool[Presentation.Input.InputBindings.Shortcuts];
    private int _gameDown, _shortcutKept;   // the game's buttons down at its last frame; those that completed a shortcut, not for the game
    private bool _screenWasOpen;      // a screen was open: the buttons still down as it closes are not the game's until they are released
    private int _screenKept;          // those buttons

    /// <param name="openPauseMenu">opens the pause menu, on a question ("Reset") or none</param>
    /// <param name="saveAndQuit">saves and goes back to the game files; false: not at this moment, asked again while the
    /// inputs are held, the last time with true</param>
    /// <param name="markBug">marks this moment for a bug report</param>
    /// <param name="stateSlot">(ZeldaRtl.kSaveLoad_*, slot)</param>
    public InputRouter(Action<string> openPauseMenu, Func<bool, bool> saveAndQuit, Action toggleAutoTest, Action markBug, Action<int, int> stateSlot)
    {
        _openPauseMenu = openPauseMenu;
        _saveAndQuit = saveAndQuit;
        _toggleAutoTest = toggleAutoTest;
        _markBug = markBug;
        _stateSlot = stateSlot;
    }

    /// <summary>The P key's pause (the dev panel's too).</summary>
    public bool Paused { get; set; }

    /// <summary>The turbo key is held, or the dev panel's turbo is on.</summary>
    public bool Turbo { get; private set; }

    /// <summary>A picture of the screen is asked for: taken once this update's is drawn.</summary>
    public bool PictureWanted { get; set; }

    /// <summary>The slot of the player's own state (the Save state and Load state shortcuts), after F1 to F10's.</summary>
    public const int OwnSlot = 10;

    /// <summary>The dev panel's turbo: on until turned off.</summary>
    public bool TurboLatched { get; set; }

    /// <summary>The buttons for a screen over the paused game: keyboard and controllers together, as the menus read them.</summary>
    public int ScreenButtons => _screenState;

    /// <summary>A screen is open over the game: its buttons are not the game's once it closes.</summary>
    public void ScreenOpen()
    {
        _screenWasOpen = true;
        Modding.ModControls.ScreenOpen();
        Api.GameMouse.Instance.ScreenOpen();
        Modding.PlayerControllers.ScreenOpen();
        Presentation.Input.Party.ScreenOpen();
    }

    /// <summary>Reads the keyboard and the controllers, only while the window has the focus (the controllers behind another
    /// window too, where the player wants it); <paramref name="scripted"/>: a test's buttons.</summary>
    public void Update(bool windowActive, int scripted = 0)
    {
        Presentation.Input.InputBindings.Scripted = scripted;
        // Keys typed in another window (or one left held when the focus went) must not move Link.
        Presentation.Input.InputBindings.WindowActive = windowActive;
        bool reads = Presentation.Input.InputBindings.ControllersActive || scripted != 0;   // (without the focus the bindings see no key)
        KeyboardState kb = windowActive ? Presentation.Input.PlayerKeys.State : default;
        GamePad.GetState(PlayerIndex.One);
        Presentation.Input.OtherPads.Update();
        Presentation.Input.Party.Update(kb);

        int padBits = Presentation.Input.InputBindings.ControllerBits();
        _inputState = Presentation.Input.InputBindings.KeyboardBits(kb) | padBits & ~0xf0;
        _gamepadButtons = (byte)(padBits & 0xf0);
        bool writes = Api.ModScreens.Instance.TakesKeyboard;   // (a mod's screen is being written on)
        _screenState = (writes ? Presentation.Input.InputBindings.BitsWhileWriting(kb) : Presentation.Input.InputBindings.KeyboardBits(kb, menus: true)) | Presentation.Input.InputBindings.ControllerBits(menus: true);

        // the inspector types and has its own keys: the host's wait (only Ctrl+I closes it)
        bool keysFree = !Presentation.Ui.UiScreens.TakesKeyboard && !writes;
        if (keysFree && Pressed(kb, Keys.P) && !Presentation.Input.Party.SharesKeyboard)   // (a key of one of two players then)
            Paused = !Paused;
        if (Presentation.Input.NetParty.Running)
            (Paused, TurboLatched) = (false, false);   // (others play in it)
        _keyboard = kb;
        bool listens = keysFree && reads;
        Turbo = TurboLatched || Presentation.Input.InputBindings.TurboKept || Config.Instance.TurboKey && listens
                    && Presentation.Input.InputBindings.ShortcutHeld(Presentation.Input.Shortcut.Turbo, kb)
                || Presentation.Input.TouchPad.FastForward;   // the key left of 1 (² on AZERTY), or the player's own
        Turbo &= !Presentation.Input.NetParty.Running;
        Presentation.Input.InputBindings.RunsFaster = Turbo;
        if (Shortcut(Presentation.Input.Shortcut.Screenshot, listens, kb)
            || keysFree && OperatingSystem.IsMacOS() && Pressed(kb, Keys.G) && (kb.IsKeyDown(Keys.LeftWindows) || kb.IsKeyDown(Keys.RightWindows)))
        {
            PictureWanted = true;   // (Cmd+G on a Mac too, whose system keeps F11 for itself)
            Presentation.Ui.QuickNote.Hide();
        }
        bool playing = listens && !Presentation.Ui.UiScreens.IsOpen && !Api.ModScreens.Instance.IsOpen, guest = Presentation.Input.NetParty.IsGuest;
        if (Presentation.Input.NetParty.Running && Shortcut(Presentation.Input.Shortcut.Talk, playing, kb))
            Presentation.Input.NetParty.Now.Talk();
        if (guest)
        {
            // (another device's game: no state of it is saved here, none is loaded)
            if (Shortcut(Presentation.Input.Shortcut.SaveState, playing, kb) | Shortcut(Presentation.Input.Shortcut.LoadState, playing, kb))
                Presentation.Ui.QuickNote.Show(Presentation.Ui.EngineTexts.NetNotHere);
        }
        else if (Shortcut(Presentation.Input.Shortcut.SaveState, playing, kb))
        {
            _stateSlot(ZeldaRtl.kSaveLoad_Save, OwnSlot);
            Presentation.Ui.QuickNote.Show(Presentation.Ui.EngineTexts.StateSaved);
        }
        else if (Shortcut(Presentation.Input.Shortcut.LoadState, playing, kb))
        {
            bool there = System.IO.File.Exists(ZeldaRtl.SlotFile(OwnSlot));
            if (there)
                _stateSlot(ZeldaRtl.kSaveLoad_Load, OwnSlot);
            Presentation.Ui.QuickNote.Show(there ? Presentation.Ui.EngineTexts.StateLoaded : Presentation.Ui.EngineTexts.StateNone);
        }

        // The pause menu: Escape, or the player's menu key / controller input (one, or two held together)
        bool menuHeld = reads && Presentation.Input.InputBindings.MenuHeld(writes ? Presentation.Input.InputBindings.WithoutLetters(kb) : kb);
        bool menuPressed = Pressed(kb, Keys.Escape) || menuHeld && !_menuHeld;
        _menuHeld = menuHeld;
        if (menuPressed && Api.ModScreens.Instance.IsOpen)
            Api.ModScreens.Instance.Current.Close();   // it leaves a mod's screen first
        else if (menuPressed && !Presentation.Ui.UiScreens.IsOpen)
            _openPauseMenu(null);   // pause menu instead of closing the game at once (an HD screen takes it as Back)

        SaveAndQuit(listens && Presentation.Input.InputBindings.QuitHeld(kb));

        bool markHeld = Presentation.Input.InputBindings.MarkHeld(kb);
        if (markHeld && !_markHeld && !Presentation.Ui.UiScreens.IsOpen && !Api.ModScreens.Instance.IsOpen && !ReplayPlayer.Active)
            _markBug();
        _markHeld = markHeld;

        if (keysFree && Pressed(kb, Keys.F12))
            _toggleAutoTest();

        for (int i = 0; i < 10 && keysFree && !guest; i++)
        {
            if (Pressed(kb, Keys.F1 + i))
            {
                bool shift = kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift);
                bool ctrl = kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl);
                if (i == 2 && !shift && !ctrl && Triforge.Engine.Settings.DebugMode.IsOn)
                    continue;   // F3 alone: the debug overlay (below)
                if (!ctrl || !Presentation.Input.NetParty.Running)
                    _stateSlot(shift ? ZeldaRtl.kSaveLoad_Save : ctrl ? ZeldaRtl.kSaveLoad_Replay : ZeldaRtl.kSaveLoad_Load, i);
            }
        }
        if (keysFree && Triforge.Engine.Settings.DebugMode.IsOn)
            DebugOverlayKeys(kb);

        // The inspector (the mod makers' tools): Ctrl+I, in the debug mode only
        if (Pressed(kb, Keys.I) && (kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl)) && Triforge.Engine.Settings.DebugMode.IsOn)
            Triforge.Api.Inspector.Instance.Toggle();

        // Reset: asked first, as in the pause menu
        if (Pressed(kb, Keys.R) && (kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl)) && !Presentation.Ui.UiScreens.IsOpen)
            _openPauseMenu("Reset");

        _prevKeyboard = kb;
    }

    // A shortcut just pressed (all of its inputs down, not at the last update), where it is listened to.
    private bool Shortcut(Presentation.Input.Shortcut s, bool listens, KeyboardState kb)
    {
        bool held = Presentation.Input.InputBindings.ShortcutHeld(s, kb), was = _shortcutHeld[(int)s];
        _shortcutHeld[(int)s] = held;
        return held && !was && listens;
    }

    // The press that completes a shortcut held together is not the game's until it is let go.
    private int WithoutShortcuts(int inputs)
    {
        _shortcutKept |= Presentation.Input.InputBindings.ShortcutBitsHeld(_keyboard) & inputs & ~_gameDown;
        _shortcutKept &= inputs;
        _gameDown = inputs;
        return inputs & ~_shortcutKept;
    }

    // The inputs that save and quit, held together: done at once, or as soon as the game can be saved (it is between two
    // rooms); after a second it is asked for the last time.
    private void SaveAndQuit(bool held)
    {
        if (!held)
            _quitSince = 0;
        else if (_quitSince == 0)
            _quitSince = Environment.TickCount64;
        if (_quitSince > 0 && _saveAndQuit(Environment.TickCount64 - _quitSince > 1000))
            _quitSince = -1;
    }

    // Of the inputs that save and quit, the ones pressed with two others down (or that end a combination of two) are not the
    // game's until they are let go: Start would open the item menu, Select the options.
    private int WithoutQuit(int inputs)
    {
        int all = Presentation.Input.InputBindings.QuitBits, down = inputs & all, pressed = down & ~_quitDown;
        if (System.Numerics.BitOperations.PopCount((uint)down) >= Math.Clamp(System.Numerics.BitOperations.PopCount((uint)all), 2, 3))
            _quitKept |= pressed;
        _quitKept &= down;
        _quitDown = down;
        return inputs & ~_quitKept;
    }

    /// <summary>
    /// The game's buttons this frame, with <paramref name="scripted"/> ones added (autotest, TF_HOLD). A screen just
    /// closed: the buttons still down (the one that closed it) are not presses for the game (the file select would
    /// take the B that closed the options as choosing them again), each until it is let go; another one pressed meanwhile
    /// is. The d-pad goes through at once: a direction held from the menu walks on, as after the game's own item menu.
    /// </summary>
    public int GameButtons(int scripted)
    {
        int inputs = _inputState;
        // (a TV's remote has one button, OK, that is Start: where a name is written it takes the letter, as A, and the word at their end says it is done)
        if (Presentation.Input.TvRemote.InHand && Ram.main_module_index == 4 && (inputs & JoypadButtons.Start) != 0)
            inputs = inputs & ~JoypadButtons.Start | JoypadButtons.A;
        if ((_inputState & 0xf0) != 0)
            _gamepadButtons = 0;
        inputs |= _gamepadButtons;
        inputs = WithoutShortcuts(WithoutQuit(inputs | scripted));
        if (_screenWasOpen)
        {
            _screenWasOpen = false;
            _screenKept = inputs & JoypadButtons.All & ~JoypadButtons.Directions;
        }
        _screenKept &= inputs;
        return inputs & ~_screenKept;
    }

    // F3 as Minecraft's: released with no other key, the debug overlay on or off; F3+B, the hitboxes
    private bool _f3Combo;

    private void DebugOverlayKeys(KeyboardState kb)
    {
        bool f3 = kb.IsKeyDown(Keys.F3), f3Before = _prevKeyboard.IsKeyDown(Keys.F3);
        bool mods = kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift) || kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl);
        if (f3 && !f3Before)
            _f3Combo = mods;   // Shift / Ctrl+F3: the state slot's, not the overlay
        if (f3 && Pressed(kb, Keys.B))
        {
            Triforge.Api.Game.Ui.Debug.Hitboxes = !Triforge.Api.Game.Ui.Debug.Hitboxes;
            _f3Combo = true;
        }
        if (!f3 && f3Before && !_f3Combo)
            Triforge.Api.Game.Ui.Debug.IsOn = !Triforge.Api.Game.Ui.Debug.IsOn;
    }

    private bool Pressed(KeyboardState kb, Keys key) => kb.IsKeyDown(key) && _prevKeyboard.IsKeyUp(key);
}
