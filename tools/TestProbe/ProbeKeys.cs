using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Triforge.Api;

namespace Probe;

/// <summary>
/// PROBE=echo (with PSCRIPT="20-135:32"): a controller whose buttons a system types on the keyboard too, as Steam's desktop
/// layout does. A controller of SDL's own (attached here, no device on the PC) is pressed, the keys are SDL's events: the
/// whole way from SDL to the game. After each press the screen on top and the game's module are logged beside what is
/// expected ("echo: OK ..." / "echo: WRONG ..."). A shot at frame 900 at least keeps the game open long enough.
/// </summary>
internal static class ProbeKeys
{
    private const string Sdl = "SDL2";
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickAttachVirtual(int type, int axes, int buttons, int hats);
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_JoystickOpen(int index);
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickSetVirtualButton(IntPtr joystick, int button, byte value);
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickSetVirtualAxis(IntPtr joystick, int axis, short value);
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_PushEvent(byte[] e);

    private const int A = 0, B = 1, Start = 6, RightStick = 8, Down = 12;   // SDL's controller buttons
    private const int Enter = 13, Escape = 27, ArrowDown = 0x40000051, F11 = 0x40000044;   // SDL's keys

    private static IntPtr s_pad;

    public static void Start_(ModContext ctx)
    {
        int frames = 0;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (++frames == 1)
            {
                int index = SDL_JoystickAttachVirtual(1, 6, 15, 0);
                s_pad = SDL_JoystickOpen(index);
                SDL_JoystickSetVirtualAxis(s_pad, 4, short.MinValue);
                SDL_JoystickSetVirtualAxis(s_pad, 5, short.MinValue);
                ctx.Log($"echo: controller {index}, {(s_pad != IntPtr.Zero ? "open" : "refused")}");
            }
            if (frames == 200)
                new Thread(() => Play(ctx)) { IsBackground = true }.Start();
        });
    }

    private static void Key(int sym, bool down)
    {
        var e = new byte[56];
        BitConverter.GetBytes(down ? 0x300 : 0x301).CopyTo(e, 0);
        e[12] = (byte)(down ? 1 : 0);
        BitConverter.GetBytes(sym).CopyTo(e, 20);
        SDL_PushEvent(e);
    }

    private static void Pad(int button, bool down) => SDL_JoystickSetVirtualButton(s_pad, button, (byte)(down ? 1 : 0));

    private static string Top()
    {
        var screens = Type.GetType("Triforge.Presentation.Ui.UiScreens, Triforge.Presentation");
        string top = (string)screens.GetProperty("TopName", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        return top != "" ? top : Game.Memory.main_module_index == 14 ? "items" : "play";
    }

    // a button and / or a key, the key that many milliseconds after the button (before: less than 0), both held for a while
    private static void Press(ModContext ctx, string what, int button, int key, int after, string expected, int hold = 120)
    {
        if (after < 0) { Key(key, true); Thread.Sleep(-after); }
        if (button >= 0) Pad(button, true);
        if (after > 0) Thread.Sleep(after);
        if (after >= 0 && key != 0) Key(key, true);
        Thread.Sleep(hold);
        if (button >= 0) Pad(button, false);
        if (key != 0) Key(key, false);
        Thread.Sleep(900);
        string top = Top();
        ctx.Log($"echo: {(top == expected ? "OK   " : "WRONG")} {what}: {top} (expected {expected})");
    }

    private static void Play(ModContext ctx)
    {
        try
        {
            Press(ctx, "F11: a screenshot in the profile's folder", -1, F11, 0, "play", 40);
            Press(ctx, "F11 with a button: one more", B, F11, 0, "play");
            string shots = System.IO.Path.Combine(Triforge.ZeldaGame.GameFolders.Profile, "Screenshots");
            int saved = System.IO.Directory.Exists(shots) ? System.IO.Directory.GetFiles(shots, "*.bmp").Length : 0;
            ctx.Log($"echo: {(saved == 2 ? "OK   " : "WRONG")} screenshots: {saved} (expected 2)");
            Press(ctx, "B with Escape", B, Escape, 0, "play");
            Press(ctx, "B, Escape 30 ms after", B, Escape, 30, "play");
            Press(ctx, "B, Escape 25 ms before", B, Escape, -25, "play");
            Press(ctx, "A with Enter", A, Enter, 0, "play");
            Press(ctx, "Start with Escape", Start, Escape, 0, "items");
            Press(ctx, "Start with Escape again", Start, Escape, 0, "play");
            Press(ctx, "right stick's click with a key", RightStick, Enter, 0, "PauseScreen");
            Press(ctx, "Down with its arrow", Down, ArrowDown, 0, "PauseScreen");
            Press(ctx, "A (back) with Enter", A, Enter, 0, "play");
            Press(ctx, "Escape alone", -1, Escape, 0, "PauseScreen");
            Press(ctx, "B (confirm: Continue) with Escape", B, Escape, 0, "play");
            Press(ctx, "Escape alone, a short press", -1, Escape, 0, "PauseScreen", 20);
            Press(ctx, "Escape alone again", -1, Escape, 0, "play");
            Press(ctx, "Enter alone", -1, Enter, 0, "items");
            Press(ctx, "Enter alone again", -1, Enter, 0, "play");
            Press(ctx, "Start alone", Start, 0, 0, "items");
            Press(ctx, "Start alone again", Start, 0, 0, "play");
        }
        catch (Exception e) { ctx.Log("echo: " + e); }
        ctx.Log("echo: over");
    }
}
