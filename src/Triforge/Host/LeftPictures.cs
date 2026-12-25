using System;
using System.Reflection;
using System.Threading;
using Microsoft.Xna.Framework;

namespace Triforge.Host;

/// <summary>
/// The pictures of the graphics card no one holds any more, given back before the window closes. MonoGame frees them
/// from another thread, which waits for the window's thread: once that one is gone it would wait for ever, and the
/// program would never end.
/// </summary>
internal static class LeftPictures
{
    private const int kLongest = 1500;   // milliseconds

    /// <summary>To call from the window's thread, its graphics still there.</summary>
    public static void Release()
    {
        try
        {
            var asked = typeof(Game).Assembly.GetType("Microsoft.Xna.Framework.Threading")
                ?.GetMethod("Run", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes)?.CreateDelegate<Action>();
            if (asked == null)
                return;
            using var done = new ManualResetEventSlim();
            var freeing = new Thread(() =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                try { done.Set(); } catch (ObjectDisposedException) { }
            }) { IsBackground = true, Name = "Left pictures" };
            freeing.Start();
            long end = Environment.TickCount64 + kLongest;
            while (!done.Wait(1) && Environment.TickCount64 < end)
                asked();
        }
        catch (Exception) { }   // (the game ends anyway)
    }
}
