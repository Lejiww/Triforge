using System;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;

namespace Triforge.Host;

/// <summary>
/// A run nobody sees: a preview's scene (--TF_PREVIEWSCENE, started by the game's options) or the launcher's title clip
/// (--TF_TITLECLIP, started when a ROM is added). Its window must never show, not even for the moment between the
/// platform showing it as the game starts to run and the first update hiding it again (a window opening and closing on
/// the player's screen).
/// <list type="bullet">
/// <item>On Windows the run starts itself again on a desktop of its own that is never shown (as the test scripts'
/// tools/run-hidden.ps1: the whole process made there, which OpenGL needs), with the same arguments and the same
/// standard input, output and error (the launcher reads the clip's progress there), waits for it and quits with its
/// exit code: this first process makes no window at all.</item>
/// <item>Elsewhere, and if that start fails, the window is made fully transparent and put far off the screen before it
/// is shown (<see cref="BeforeShown"/>), then hidden at each update (<see cref="TitleClip.Hide"/>).</item>
/// </list>
/// </summary>
internal static class HiddenRun
{
    private const string kOnDesktop = "--TF_HIDDENDESKTOP=1";   // the run started again on the hidden desktop

    /// <summary>This run is one nobody sees.</summary>
    public static bool Active => SceneMaker.Active || LaunchArgs.Get("TF_TITLECLIP") is { Length: > 0 };

    /// <summary>
    /// At the program's start, before any window: on Windows, the run made again on a hidden desktop and its exit code
    /// returned (the program then quits with it); null: this process goes on (not such a run, already there, or the
    /// start failed).
    /// </summary>
    public static int? Relay(string[] args)
    {
        if (!Active || !OperatingSystem.IsWindows() || Array.IndexOf(args, kOnDesktop) >= 0)
            return null;
        IntPtr desktop = IntPtr.Zero;
        try
        {
            string name = "TriforgeHiddenRun" + Environment.ProcessId;
            desktop = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000u /* GENERIC_ALL */, IntPtr.Zero);
            if (desktop == IntPtr.Zero)
                return null;
            var si = new STARTUPINFO { lpDesktop = name, dwFlags = 0x100 /* STARTF_USESTDHANDLES */,
                                       hStdInput = GetStdHandle(-10), hStdOutput = GetStdHandle(-11), hStdError = GetStdHandle(-12) };
            si.cb = Marshal.SizeOf(si);
            var cmd = new System.Text.StringBuilder(Quote(Environment.ProcessPath));
            foreach (string a in args)
                cmd.Append(' ').Append(Quote(a));
            cmd.Append(' ').Append(kOnDesktop);
            if (!CreateProcess(null, cmd.ToString(), IntPtr.Zero, IntPtr.Zero, true, 0, IntPtr.Zero, Environment.CurrentDirectory,
                               ref si, out var pi))
                return null;
            WaitForSingleObject(pi.hProcess, 0xffffffff);
            GetExitCodeProcess(pi.hProcess, out uint code);
            CloseHandle(pi.hThread);
            CloseHandle(pi.hProcess);
            return (int)code;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { return null; }
        finally
        {
            if (desktop != IntPtr.Zero)
                CloseDesktop(desktop);
        }
    }

    // An argument as the command line gives it back (CommandLineToArgvW's rules: quotes, backslashes before them doubled).
    private static string Quote(string a)
    {
        if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '"' }) < 0)
            return a;
        var sb = new System.Text.StringBuilder("\"");
        int slashes = 0;
        foreach (char c in a)
        {
            if (c == '\\') { slashes++; continue; }
            sb.Append('\\', c == '"' ? slashes * 2 + 1 : slashes);
            slashes = 0;
            sb.Append(c);
        }
        sb.Append('\\', slashes * 2).Append('"');
        return sb.ToString();
    }

    /// <summary>Once the window is made, before the platform shows it: transparent and far off the screen.</summary>
    public static void BeforeShown(GameWindow window)
    {
        if (!Active)
            return;
        try
        {
            SDL_SetWindowOpacity(window.Handle, 0f);
            SDL_SetWindowPosition(window.Handle, -32000, -32000);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct STARTUPINFO
    {
        public int cb;
        public string lpReserved, lpDesktop, lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr devmode, int flags, uint access, IntPtr sa);
    [DllImport("user32.dll")] private static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcess(string app, string cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env,
                                             string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll")] private static extern IntPtr GetStdHandle(int which);
    [DllImport("kernel32.dll")] private static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] private static extern bool GetExitCodeProcess(IntPtr h, out uint code);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_SetWindowOpacity(IntPtr window, float opacity);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_SetWindowPosition(IntPtr window, int x, int y);
}
