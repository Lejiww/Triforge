using Triforge.Engine.Play;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>The game's buttons as each player's own device has them (<see cref="Party"/>): another controller, the keyboard or a half of it.</summary>
internal static class PlayerButtons
{
    /// <summary>The device that player has (<see cref="Party"/>'s numbers); alone on this computer: everything there is here.</summary>
    public static int DeviceOf(int player) => LocalPlayers.ComputerOf(player) != null ? Party.Computer : player >= 0 && player < Party.Seats.Count ? Party.Seats[player].Device : Party.Everything;

    /// <summary>One of them drawn as that device shows it, its left at x, centred on cy; its width.</summary>
    public static float Draw(UiPainter p, int device, SnesButton b, float x, float cy, bool draw)
    {
        if (KeyOf(device, b) is { } key)
            return draw ? p.Key(key, x, cy - p.LineHeight(UiTextSize.Small) / 2) : p.Measure(key, UiTextSize.Small).X + 16 * p.S;
        return IsPad(device) ? p.ControllerGlyph(InputBindings.Controller[(int)b], InputDevice.StyleOfDevice(device), x, cy, draw) : p.GameButton(b, x, cy, draw);
    }

    /// <summary>Its name there: "Q", "RB", "Circle".</summary>
    public static string NameOf(int device, SnesButton b)
    {
        if (KeyOf(device, b) is { } key)
            return key;
        if (!IsPad(device) && TouchPad.Shown)
            return b.ToString();
        var style = IsPad(device) ? InputDevice.StyleOfDevice(device) : InputDevice.Style;
        if (style == GlyphStyle.Keyboard)
            return InputBindings.Keyboard[(int)b].DisplayName;
        var input = InputBindings.Controller[(int)b];
        return input.Kind == BindingKind.Pad ? UiPainter.PadName(InputBindings.OnPad((PadInput)input.Code), style) : input.DisplayName;
    }

    private static bool IsPad(int device) => device is >= 0 and < Party.Touch;

    // The key it is on for the one who has the keyboard, or a half of it.
    private static string KeyOf(int device, SnesButton b) => device switch
    {
        Party.LeftKeys or Party.RightKeys => HalfKeys.NameOf(HalfKeys.Of(device == Party.RightKeys)[(int)b]),
        Party.Keyboard => InputBindings.Keyboard[(int)b].DisplayName,
        _ => null,
    };
}
