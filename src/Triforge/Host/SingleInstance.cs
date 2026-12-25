using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Triforge.Host;

/// <summary>
/// One game per folder of the player's files (GameFolders.Data: the game's own folder, or the player's one of the
/// system): a second start brings the running one forward instead (two copies would each write saves/sram.dat, the
/// older one over the newer one's saves). Another folder (a test copy) runs its own. Never the program's folder alone:
/// an AppImage's is another one at each start.
/// </summary>
public static class SingleInstance
{
    /// <summary>The folder's lock, held until disposed; null when another copy runs (it was brought forward).</summary>
    public static IDisposable TryAcquire()
    {
        string folder = ZeldaGame.GameFolders.Data.TrimEnd('\\', '/').ToLowerInvariant();
        string name = "Triforge." + Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(folder)))[..16];
        var mutex = new Mutex(true, name, out bool first);
        if (first)
            return mutex;
        mutex.Dispose();
        BringRunningCopyForward();
        return null;
    }

    private static void BringRunningCopyForward()
    {
        var me = Process.GetCurrentProcess();
        foreach (var p in Process.GetProcessesByName(me.ProcessName))
            if (p.Id != me.Id && p.MainWindowHandle != IntPtr.Zero)
            {
                ShowWindow(p.MainWindowHandle, 9);   // SW_RESTORE
                SetForegroundWindow(p.MainWindowHandle);
            }
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
