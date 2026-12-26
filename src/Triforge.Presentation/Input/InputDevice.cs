using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Triforge.Presentation.Input;

/// <summary>How the buttons are drawn in the screens' key help: the keyboard's keys, or a controller's own buttons.</summary>
internal enum GlyphStyle
{
    /// <summary>The keyboard (and the mouse): key caps.</summary>
    Keyboard,
    /// <summary>An Xbox-style controller (also the Steam Deck and the controllers the system does not name): A B X Y, LB RB.</summary>
    Xbox,
    /// <summary>A PlayStation controller: cross, circle, square, triangle, L1 R1.</summary>
    PlayStation,
    /// <summary>A Nintendo controller: A B X Y as the system names them, L R, ZL ZR.</summary>
    Nintendo,
}

/// <summary>
/// The device the player used last (the keyboard or the mouse, or a controller and its kind), so that the key help
/// shows the buttons really pressed. Read while a screen is open and while the engine draws its hints; at start, a
/// connected controller counts. The test runs set it with --TF_GLYPHS=keyboard|xbox|playstation|nintendo.
/// </summary>
internal static class InputDevice
{
    private static GlyphStyle? s_style;
    private static KeyboardState s_prevKb;
    private static MouseState s_prevMouse;
    private static int s_prevScripted;
    private static bool s_primed;

    /// <summary>A test run's mouse, instead of the system's (null: the system's).</summary>
    internal static Func<MouseState> ScriptedMouse { get; set; }

    /// <summary>The controller used last (its number, 0-3).</summary>
    public static int PadInUse { get; private set; }

    /// <summary>The style the key help is drawn in now.</summary>
    public static GlyphStyle Style
    {
        get
        {
            if (Forced is GlyphStyle f)
                return f;
            if (TouchPad.Shown)
                return GlyphStyle.Nintendo;   // (its buttons are placed as the SNES ones)
            return s_style ??= ConnectedStyle() ?? GlyphStyle.Keyboard;
        }
    }

    /// <summary>A controller is the last device used.</summary>
    public static bool IsController => Style != GlyphStyle.Keyboard;

    /// <summary>--TF_GLYPHS names a controller.</summary>
    internal static bool ForcedController => Forced is not (null or GlyphStyle.Keyboard);

    /// <summary>
    /// Controllers are connected and none has a right stick to click (the Super Nintendo's and its like, or one the system does
    /// not recognise). A test run says it with --TF_GLYPHS=snes.
    /// </summary>
    public static bool NoRightStick
    {
        get
        {
            if ((Triforge.LaunchArgs.Get("TF_GLYPHS") ?? "").Equals("snes", StringComparison.OrdinalIgnoreCase))
                return true;
            long now = Environment.TickCount64;
            if (s_sticksRead == 0 || now - s_sticksRead > 1000)
                (s_sticksRead, s_noRightStick) = (now, ReadSticks());
            return s_noRightStick;
        }
    }

    private static long s_sticksRead;
    private static bool s_noRightStick;

    private static bool ReadSticks()
    {
        try
        {
            bool any = false;
            for (int p = 0; p < 4; p++)
                if (GamePad.GetCapabilities(p) is { IsConnected: true } c)
                {
                    if (c.HasRightStickButton)
                        return false;
                    any = true;
                }
            for (int j = 0; j < 8 && !any; j++)
                any = Joystick.GetCapabilities(j) is { IsConnected: true, IsGamepad: false };
            return any;
        }
        catch (Exception) { return false; }   // no controller support
    }

    private static GlyphStyle? Forced => (Triforge.LaunchArgs.Get("TF_GLYPHS") ?? "").ToLowerInvariant() switch
    {
        "keyboard" => GlyphStyle.Keyboard,
        "xbox" => GlyphStyle.Xbox,
        "playstation" => GlyphStyle.PlayStation,
        "nintendo" or "snes" => GlyphStyle.Nintendo,
        _ => null,
    };

    /// <summary>
    /// What was used this frame: a key pressed or the mouse moved or clicked (the keyboard), a controller's button, cross,
    /// stick or trigger (that controller's kind); a test script's buttons count as a controller.
    /// </summary>
    public static void Poll(bool active, int scripted)
    {
        if (!active && ScriptedMouse == null)
            return;
        var kb = PlayerKeys.State;
        var mouse = ScriptedMouse?.Invoke() ?? Mouse.GetState();
        if (!s_primed)
        {
            s_primed = true;
            s_prevKb = kb;
            s_prevMouse = mouse;
        }
        foreach (var k in kb.GetPressedKeys())
            if (!s_prevKb.IsKeyDown(k))
            {
                s_style = GlyphStyle.Keyboard;
                break;
            }
        var moved = mouse.Position - s_prevMouse.Position;
        if (Math.Abs(moved.X) + Math.Abs(moved.Y) > 6 || mouse.LeftButton == ButtonState.Pressed && s_prevMouse.LeftButton == ButtonState.Released
            || mouse.ScrollWheelValue != s_prevMouse.ScrollWheelValue)
            s_style = GlyphStyle.Keyboard;
        for (int p = 0; p < 4; p++)
        {
            var gp = GamePad.GetState(p);
            if (gp.IsConnected && Used(gp))
            {
                PadInUse = p;
                s_style = StyleOf(GamePad.GetCapabilities(p).DisplayName);
                break;
            }
        }
        if (scripted != 0 && scripted != s_prevScripted)
            s_style = ConnectedStyle() ?? GlyphStyle.Xbox;
        s_prevScripted = scripted;
        s_prevKb = kb;
        s_prevMouse = mouse;
    }

    // a button pressed, the cross, a stick pushed well past its dead zone, a trigger
    private static bool Used(GamePadState gp)
    {
        var b = gp.Buttons;
        if (b.A == ButtonState.Pressed || b.B == ButtonState.Pressed || b.X == ButtonState.Pressed || b.Y == ButtonState.Pressed
            || b.Start == ButtonState.Pressed || b.Back == ButtonState.Pressed || b.LeftShoulder == ButtonState.Pressed
            || b.RightShoulder == ButtonState.Pressed || b.LeftStick == ButtonState.Pressed || b.RightStick == ButtonState.Pressed)
            return true;
        var d = gp.DPad;
        if (d.Up == ButtonState.Pressed || d.Down == ButtonState.Pressed || d.Left == ButtonState.Pressed || d.Right == ButtonState.Pressed)
            return true;
        float dz = Math.Max(0.5f, InputBindings.Deadzone);
        return gp.ThumbSticks.Left.Length() > dz || gp.ThumbSticks.Right.Length() > dz || gp.Triggers.Left > 0.5f || gp.Triggers.Right > 0.5f;
    }

    // the first connected controller's kind, null with none
    private static GlyphStyle? ConnectedStyle()
    {
        try
        {
            for (int p = 0; p < 4; p++)
            {
                var c = GamePad.GetCapabilities(p);
                if (c.IsConnected)
                {
                    PadInUse = p;
                    return StyleOf(c.DisplayName);
                }
            }
        }
        catch (Exception) { }   // no controller support (a tool without a window)
        return null;
    }

    /// <summary>A controller's kind from the name the system gives it.</summary>
    public static GlyphStyle StyleOf(string name)
    {
        string n = (name ?? "").ToLowerInvariant();
        if (n.Contains("ps3") || n.Contains("ps4") || n.Contains("ps5") || n.Contains("playstation") || n.Contains("dualshock")
            || n.Contains("dualsense") || n.Contains("sony"))
            return GlyphStyle.PlayStation;
        if (n.Contains("nintendo") || n.Contains("switch") || n.Contains("joy-con") || n.Contains("joycon") || n.Contains("pro controller"))
            return GlyphStyle.Nintendo;
        return GlyphStyle.Xbox;
    }
}
