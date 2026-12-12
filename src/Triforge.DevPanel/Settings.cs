using System;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace Triforge.DevPanel;

/// <summary>The panel's place on the screen and its toggles, kept next to it (panel.json) from one start to the next.</summary>
internal static class Settings
{
    private sealed class Data
    {
        public double Left { get; set; } = double.NaN;
        public double Top { get; set; } = double.NaN;
        public double Width { get; set; } = 1180;
        public double Height { get; set; } = 760;
        public bool Maximized { get; set; }
        public bool Times { get; set; } = true;
        public bool Wrap { get; set; }
        public bool Engine { get; set; }
    }

    private static string FilePath => Path.Combine(AppContext.BaseDirectory, "panel.json");

    public static void Load(MainWindow w)
    {
        Data d;
        try { d = File.Exists(FilePath) ? JsonSerializer.Deserialize<Data>(File.ReadAllText(FilePath)) ?? new Data() : new Data(); }
        catch (Exception) { d = new Data(); }
        w.Width = Math.Max(w.MinWidth, d.Width);
        w.Height = Math.Max(w.MinHeight, d.Height);
        // a place still on a screen, else the middle of the main one
        var area = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (!double.IsNaN(d.Left) && area.Contains(new Point(d.Left + 60, d.Top + 20)))
        {
            w.Left = d.Left;
            w.Top = d.Top;
        }
        else
            w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (d.Maximized)
            w.WindowState = WindowState.Maximized;
        w.SetToggles(d.Times, d.Wrap, d.Engine);
    }

    public static void Save(MainWindow w)
    {
        var b = w.RestoreBounds;
        var (times, wrap, engine) = w.Toggles;
        var d = new Data
        {
            Left = b.Left, Top = b.Top, Width = b.Width, Height = b.Height, Maximized = w.WindowState == WindowState.Maximized,
            Times = times, Wrap = wrap, Engine = engine,
        };
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(d, new JsonSerializerOptions { WriteIndented = true })); }
        catch (Exception) { }
    }
}
