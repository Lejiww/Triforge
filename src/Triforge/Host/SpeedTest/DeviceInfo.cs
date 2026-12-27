using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Host;

/// <summary>
/// What the speed test tells of the device: the kind it is, never which one or whose. No name of the computer or of its user,
/// no folder, no serial number, no address, nothing of the player's games.
/// </summary>
/// <param name="Device">A phone's maker and model, "" on a computer.</param>
/// <param name="CoreSpeeds">The processor's cores by their highest speed, "4 x 2.4 GHz, 4 x 1.9 GHz"; "" when not told.</param>
/// <param name="Window">The window's size, or a phone's screen.</param>
/// <param name="Mods">How many mods are on.</param>
internal sealed record DeviceInfo(string Triforge, string System, string Architecture, string Device, string Processor, int Cores, string CoreSpeeds,
    double MemoryGB, string Graphics, string Screen, string Window, int Mods)
{
    /// <summary>The name of a phone's chip, where the system gives one (set at the game's start).</summary>
    public static string Chip { get; set; }

    /// <summary>Asks for the graphics card's name where MonoGame does not tell it (Android: set at the game's start).</summary>
    public static Func<string> GraphicsCard { get; set; }

    public static DeviceInfo Read(GraphicsDevice gd, Display display)
    {
        var mode = gd.Adapter.CurrentDisplayMode;
        var window = gd.PresentationParameters;
        return new DeviceInfo(CrashReport.Version, RuntimeInformation.OSDescription.Trim(), RuntimeInformation.ProcessArchitecture.ToString(), CrashReport.Device ?? "",
            Try(ReadProcessor), Environment.ProcessorCount, Try(ReadCoreSpeeds), ReadMemory(), Try(() => string.IsNullOrWhiteSpace(gd.Adapter.Description) ? GraphicsCard?.Invoke() : gd.Adapter.Description), $"{mode.Width} x {mode.Height}",
            $"{window.BackBufferWidth} x {window.BackBufferHeight}", Modding.ModLoader.Loaded.Count());
    }

    private static string Try(Func<string> read)
    {
        try { return read()?.Trim() ?? ""; }
        catch (Exception) { return ""; }   // (this system does not tell)
    }

    private static string ReadProcessor()
    {
        if (!string.IsNullOrWhiteSpace(Chip))
            return Chip;
        if (OperatingSystem.IsWindows())
            return Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "") as string;
        if (OperatingSystem.IsMacOS())
        {
            using var p = Process.Start(new ProcessStartInfo("/usr/sbin/sysctl", "-n machdep.cpu.brand_string") { RedirectStandardOutput = true, UseShellExecute = false });
            return p.StandardOutput.ReadToEnd();
        }
        return File.ReadLines("/proc/cpuinfo").FirstOrDefault(l => l.StartsWith("model name", StringComparison.Ordinal))?.Split(':', 2)[1];
    }

    private static string ReadCoreSpeeds()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid())
            return "";
        var speeds = Enumerable.Range(0, Environment.ProcessorCount).Select(i => $"/sys/devices/system/cpu/cpu{i}/cpufreq/cpuinfo_max_freq").Where(File.Exists)
            .Select(f => long.Parse(File.ReadAllText(f), CultureInfo.InvariantCulture)).Where(kHz => kHz >= 100_000);
        return string.Join(", ", speeds.GroupBy(kHz => kHz).OrderByDescending(g => g.Key).Select(g => string.Create(CultureInfo.InvariantCulture, $"{g.Count()} x {g.Key / 1e6:0.0#} GHz")));
    }

    // To the half GB: a kind of device, not one
    private static double ReadMemory()
    {
        double gb = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (double)(1 << 30);
        // "MemTotal:  3809036 kB": the device's own, where a program may be given less
        if ((OperatingSystem.IsLinux() || OperatingSystem.IsAndroid())
            && double.TryParse(Try(() => File.ReadLines("/proc/meminfo").First().Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]), CultureInfo.InvariantCulture, out double kB))
            gb = kB / (1 << 20);
        return Math.Round(gb * 2) / 2;
    }
}
