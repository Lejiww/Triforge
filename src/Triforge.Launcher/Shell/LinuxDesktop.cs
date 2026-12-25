using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Triforge.Launcher.Shell;

/// <summary>
/// What the launcher asks of a Linux desktop before its window exists. The window has no frame of the system: the page
/// moves it, which Wayland lets no program do; through X11 (XWayland, there on every such desktop) it does. And WebKit
/// draws the page without the graphics card's shared buffers, which show an empty window with some drivers (NVIDIA's).
/// The AppImage brings its own GTK and WebKit, in the folder gtk beside the launcher (tools/release/appimage.sh): they are
/// loaded from there before anything asks the system for one of them, and find their own files from the launcher's folder.
/// </summary>
internal static class LinuxDesktop
{
    [DllImport("libglib-2.0.so.0")] private static extern void g_set_prgname([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport("libgdk-3.so.0")] private static extern void gdk_set_allowed_backends([MarshalAs(UnmanagedType.LPUTF8Str)] string backends);
    [DllImport("libc")] private static extern int setenv(string name, string value, int overwrite);   // (WebKit's own setting: it takes no other)
    [DllImport("libc")] private static extern int unsetenv(string name);

    public static void Prepare()
    {
        if (!OperatingSystem.IsLinux())
            return;
        try
        {
            OwnLibraries(Path.Combine(AppContext.BaseDirectory, "gtk"));
            gdk_set_allowed_backends("x11,wayland");
            setenv("WEBKIT_DISABLE_DMABUF_RENDERER", "1", 0);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
    }

    // the AppImage's own GTK and WebKit, when this launcher has them beside it
    private static void OwnLibraries(string gtk)
    {
        if (!Directory.Exists(gtk))
            return;
        // the programs the launcher starts (the game, the system's file manager) are given the environment as it is now,
        // without what follows, which is GTK's and WebKit's own
        _ = Environment.GetEnvironmentVariables();
        Environment.CurrentDirectory = AppContext.BaseDirectory;
        setenv("GSETTINGS_SCHEMA_DIR", Path.Combine(gtk, "schemas"), 1);
        setenv("GIO_MODULE_DIR", Path.Combine(gtk, "gio", "modules"), 1);
        setenv("GDK_PIXBUF_MODULE_FILE", Path.Combine(gtk, "gdk-pixbuf-2.0", "2.10.0", "loaders.cache"), 1);
        foreach (string name in new[] { "GTK_PATH", "GTK_MODULES", "GTK3_MODULES", "GTK_IM_MODULE", "GIO_EXTRA_MODULES", "GTK_EXE_PREFIX", "GTK_DATA_PREFIX" })
            unsetenv(name);   // (the system's own modules are made for its GTK, not for this one)
        foreach (string name in new[] { "libgtk-3.so.0", "libwebkit2gtk-4.1.so.0", "libnotify.so.4" })
            NativeLibrary.Load(Path.Combine(gtk, name));
        g_set_prgname("TriforgeLauncher");   // (WebKit's folder of the player's is named after it: not after the AppImage's file, another one at each version)
    }
}
