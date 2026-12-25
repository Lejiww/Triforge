using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Triforge.Presentation.Input;

/// <summary>
/// SDL as the window's library (MonoGame) loaded it, for the engine's own calls to "SDL2": that is its file's name on
/// Windows only. Looked for where MonoGame does, in the same order, so that it is the very same one.
/// </summary>
internal static class SdlLibrary
{
#pragma warning disable CA2255   // (this assembly's own calls, before any of them)
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Own() => KnownTo(typeof(SdlLibrary).Assembly);

    /// <summary>The calls to "SDL2" of that assembly find it (once an assembly).</summary>
    public static void KnownTo(Assembly assembly)
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            NativeLibrary.SetDllImportResolver(assembly, Find);
    }

    private static IntPtr Find(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != "SDL2")
            return IntPtr.Zero;
        bool mac = OperatingSystem.IsMacOS();
        string file = mac ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0", at = AppContext.BaseDirectory;
        string rid = mac ? "osx" : RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "linux-arm64" : "linux-x64";
        foreach (string there in new[] { Path.Combine(at, "runtimes", rid, "native", file), Path.Combine(at, file) })
            if (File.Exists(there) && NativeLibrary.TryLoad(there, out var sdl))
                return sdl;
        return NativeLibrary.TryLoad(file, out var system) ? system : IntPtr.Zero;
    }
}
