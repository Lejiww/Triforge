using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Triforge.Launcher.Model;

/// <summary>A program's window brought in front, on Windows (which lets only the program the player just used ask for it).</summary>
internal static class WindowsFront
{
    public static void Show(Process program)
    {
        try
        {
            program.Refresh();
            IntPtr window = program.MainWindowHandle;
            if (window == IntPtr.Zero)
                return;
            if (IsIconic(window))
                ShowWindow(window, 9);   // SW_RESTORE
            SetForegroundWindow(window);
        }
        catch (InvalidOperationException) { }   // (it is over)
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
}
