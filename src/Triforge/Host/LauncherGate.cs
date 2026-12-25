using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Triforge.Host;

/// <summary>
/// The game started with no profile (not by the launcher, not as a mod maker's run): it does not play, it says to go
/// through the launcher, in a message of the system (SDL's, the library MonoGame runs on: Windows, macOS, Linux), and
/// opens it when asked.
/// </summary>
internal static class LauncherGate
{
    private const uint kInformation = 0x40;
    private const uint kReturnKeyDefault = 1, kEscapeKeyDefault = 2;
    private const int kOpen = 1, kClose = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct ButtonData
    {
        public uint Flags;
        public int Id;
        public IntPtr Text;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BoxData
    {
        public uint Flags;
        public IntPtr Window;
        public IntPtr Title;
        public IntPtr Message;
        public int ButtonCount;
        public IntPtr Buttons;
        public IntPtr Colors;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ShowMessageBox(ref BoxData data, out int button);

    /// <summary>The launcher's program beside the game (Launcher\), or null.</summary>
    public static string LauncherPath
    {
        get
        {
            string p = Path.Combine(AppContext.BaseDirectory, "Launcher", OperatingSystem.IsWindows() ? "TriforgeLauncher.exe" : "TriforgeLauncher");
            return File.Exists(p) ? p : null;
        }
    }

    public static void Show()
    {
        string launcher = LauncherPath;
        string message = launcher != null
            ? "Triforge starts from its launcher, where you choose the profile you play (its mods and its game files)."
            : "Triforge starts from its launcher, where you choose the profile you play (its mods and its game files).\n\nThe launcher is missing: install Triforge again.";
        int answer = Ask("Triforge", message, launcher != null);
        if (answer == kOpen && launcher != null)
            Open(launcher);
    }

    /// <summary>The launcher closed for the game (a Steam Deck: its Bridge.Play) and is opened again by it (--launcher-after).</summary>
    public static bool OpensAfter { get; set; }

    /// <summary>The game is over, whatever ended it: the launcher again, when it is for the game to open it.</summary>
    public static void After()
    {
        if (OpensAfter && LauncherPath is { } launcher)
            Open(launcher);
        OpensAfter = false;
    }

    private static void Open(string launcher)
    {
        var start = new ProcessStartInfo(launcher) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(launcher) };
        if (LaunchArgs.Get("APPIMAGE") is { Length: > 0 } image)
            start.ArgumentList.Add("--APPIMAGE=" + image);
        try { Process.Start(start); }
        catch (Exception ex) { Console.Error.WriteLine("The launcher could not start: " + ex.Message); }
    }

    /// <summary>
    /// The game's data is there (GameFolders.AssetsFile, or the patch that makes it); else the game does not start:
    /// it says what is missing, and to a mod maker (Play: the mod's own copy of the game) how to get it.
    /// </summary>
    public static bool GameDataThere(bool modMaker)
    {
        string file = Triforge.ZeldaGame.GameFolders.AssetsFile;
        if (File.Exists(file) || File.Exists(Path.ChangeExtension(file, ".bps")))
            return true;
        string message = modMaker
            ? $"This copy of Triforge has no game data ({file}).\n\nStart the installed Triforge, add your ROM there, then build the mod again: its copy of the game gets the data."
            : $"The game's data is missing ({file}).\n\nStart Triforge from its launcher: it makes the data from your ROM.";
        Console.Error.WriteLine(message);
        Ask("Triforge", message, false);
        return false;
    }

    // The message with its buttons (Open the launcher, Close); kClose when SDL cannot show it.
    private static int Ask(string title, string message, bool canOpen)
    {
        var show = LoadSdl();
        if (show == null)
        {
            Console.Error.WriteLine(message);
            return kClose;
        }
        var strings = new[] { title, message, "Open the launcher", "Close" };
        var ptrs = Array.ConvertAll(strings, Marshal.StringToCoTaskMemUTF8);
        var buttons = canOpen
            ? new[] { new ButtonData { Flags = kEscapeKeyDefault, Id = kClose, Text = ptrs[3] }, new ButtonData { Flags = kReturnKeyDefault, Id = kOpen, Text = ptrs[2] } }
            : new[] { new ButtonData { Flags = kReturnKeyDefault | kEscapeKeyDefault, Id = kClose, Text = ptrs[3] } };
        int size = Marshal.SizeOf<ButtonData>();
        IntPtr array = Marshal.AllocHGlobal(size * buttons.Length);
        try
        {
            for (int i = 0; i < buttons.Length; i++)
                Marshal.StructureToPtr(buttons[i], array + i * size, false);
            var data = new BoxData { Flags = kInformation, Title = ptrs[0], Message = ptrs[1], ButtonCount = buttons.Length, Buttons = array };
            return show(ref data, out int button) == 0 ? button : kClose;
        }
        finally
        {
            Marshal.FreeHGlobal(array);
            foreach (var p in ptrs)
                Marshal.FreeCoTaskMem(p);
        }
    }

    // SDL2 as MonoGame ships it (runtimes\<system>\native), else the system's.
    private static ShowMessageBox LoadSdl()
    {
        string rid = RuntimeInformation.ProcessArchitecture switch { Architecture.Arm64 => "arm64", Architecture.X86 => "x86", _ => "x64" };
        string[] candidates = OperatingSystem.IsWindows()
            ? new[] { Path.Combine(AppContext.BaseDirectory, "runtimes", "win-" + rid, "native", "SDL2.dll"), "SDL2.dll" }
            : OperatingSystem.IsMacOS()
                ? new[] { Path.Combine(AppContext.BaseDirectory, "runtimes", "osx", "native", "libSDL2-2.0.0.dylib"), "libSDL2-2.0.0.dylib" }
                : new[] { Path.Combine(AppContext.BaseDirectory, "runtimes", "linux-" + rid, "native", "libSDL2-2.0.so.0"), "libSDL2-2.0.so.0" };
        foreach (string c in candidates)
            if (NativeLibrary.TryLoad(c, out IntPtr lib) && NativeLibrary.TryGetExport(lib, "SDL_ShowMessageBox", out IntPtr fn))
                return Marshal.GetDelegateForFunctionPointer<ShowMessageBox>(fn);
        return null;
    }
}
