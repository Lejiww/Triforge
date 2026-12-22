using System;
using System.Runtime.InteropServices;

namespace Triforge.Launcher.Shell;

/// <summary>
/// What the launcher asks of a Linux desktop before its window exists. The window has no frame of the system: the page
/// moves it, which Wayland lets no program do; through X11 (XWayland, there on every such desktop) it does. And WebKit
/// draws the page without the graphics card's shared buffers, which show an empty window with some drivers (NVIDIA's).
/// </summary>
internal static class LinuxDesktop
{
    [DllImport("libgdk-3.so.0")] private static extern void gdk_set_allowed_backends([MarshalAs(UnmanagedType.LPUTF8Str)] string backends);
    [DllImport("libc")] private static extern int setenv(string name, string value, int overwrite);   // (WebKit's own setting: it takes no other)

    public static void Prepare()
    {
        if (!OperatingSystem.IsLinux())
            return;
        try
        {
            gdk_set_allowed_backends("x11,wayland");
            setenv("WEBKIT_DISABLE_DMABUF_RENDERER", "1", 0);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
    }
}
