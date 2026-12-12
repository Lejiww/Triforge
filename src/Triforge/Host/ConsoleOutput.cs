using System;
using System.Runtime.InteropServices;

namespace Triforge.Host;

/// <summary>
/// The program has no console of its own (a window program): a command of it that only writes lines (--pack) writes
/// them to the console it was started from, if any. Started by a build (its output redirected), they go there anyway.
/// </summary>
internal static class ConsoleOutput
{
    [DllImport("kernel32.dll")] private static extern bool AttachConsole(int processId);
    [DllImport("kernel32.dll")] private static extern IntPtr GetStdHandle(int handle);
    private const int kParent = -1, kStdOutput = -11;

    public static void Attach()
    {
        if (!OperatingSystem.IsWindows() || GetStdHandle(kStdOutput) != IntPtr.Zero)
            return;   // a redirected output (a build): written there already
        if (AttachConsole(kParent))
        {
            var o = new System.IO.StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
            Console.SetOut(o);
            Console.WriteLine();
        }
    }
}
