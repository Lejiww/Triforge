using System;
using System.Runtime.InteropServices;

namespace Triforge.Presentation.Input;

/// <summary>The system's clipboard, only read: what the player copied elsewhere and pastes in the game.</summary>
public static class Clipboard
{
    /// <summary>How a system that is not a computer's reads it (Android's activity sets it).</summary>
    public static Func<string> Phone;

    /// <summary>How it is written there.</summary>
    public static Action<string> PhoneSet;

    /// <summary>The text copied, "" when there is none; set, the text to paste elsewhere.</summary>
    public static string Text
    {
        set
        {
            if (PhoneSet != null)
                PhoneSet(value ?? "");
            else if (!OperatingSystem.IsAndroid())
                try { SDL_SetClipboardText(value ?? ""); }
                catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
        }
        get
        {
            if (Phone != null)
                return Phone() ?? "";
            if (OperatingSystem.IsAndroid())
                return "";
            IntPtr text = IntPtr.Zero;
            try
            {
                text = SDL_GetClipboardText();
                return Marshal.PtrToStringUTF8(text) ?? "";
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { return ""; }
            finally
            {
                if (text != IntPtr.Zero)
                    SDL_free(text);
            }
        }
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_GetClipboardText();

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_SetClipboardText([MarshalAs(UnmanagedType.LPUTF8Str)] string text);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_free(IntPtr memory);
}
