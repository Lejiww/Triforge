using System;
using System.Runtime.InteropServices;

namespace Triforge.Presentation.Input;

/// <summary>
/// The turbo key: the key left of 1, under Escape (² on an AZERTY keyboard, ` on QWERTY). MonoGame only knows
/// keys by the character they type and has no name for ², so its state is read from SDL by physical position.
/// </summary>
internal static class TurboKey
{
    private const int SDL_SCANCODE_GRAVE = 53;

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_GetKeyboardState(out int numkeys);

    private static bool s_unavailable;

    public static bool IsHeld()
    {
        if (s_unavailable)
            return false;
        try
        {
            IntPtr state = SDL_GetKeyboardState(out int n);
            return state != IntPtr.Zero && n > SDL_SCANCODE_GRAVE && Marshal.ReadByte(state, SDL_SCANCODE_GRAVE) != 0;
        }
        catch (Exception)
        {
            s_unavailable = true;   // no SDL (other MonoGame platform)
            return false;
        }
    }
}
