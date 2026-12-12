using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Triforge.Host;
using Triforge.Host.DevTools;
using Triforge.ZeldaGame;

namespace RomDiff.Session;

/// <summary>The buttons pressed on each frame (0-based), as ZeldaDiff takes them.</summary>
public static class InputSources
{
    public static readonly IReadOnlyList<(string Name, int Bit)> Buttons =
    [
        ("B", JoypadButtons.B), ("Y", JoypadButtons.Y), ("SELECT", JoypadButtons.Select), ("START", JoypadButtons.Start),
        ("UP", JoypadButtons.Up), ("DOWN", JoypadButtons.Down), ("LEFT", JoypadButtons.Left), ("RIGHT", JoypadButtons.Right),
        ("A", JoypadButtons.A), ("X", JoypadButtons.X), ("L", JoypadButtons.L), ("R", JoypadButtons.R),
    ];

    public static string Names(int buttons)
    {
        var names = Buttons.Where(b => (buttons & b.Bit) != 0).Select(b => b.Name).ToList();
        return names.Count == 0 ? "none" : string.Join("+", names);
    }

    /// <summary>The game's own --autotest script (boot, file select, play), frame by frame.</summary>
    public static Func<int, int> AutoTest()
    {
        var test = new AutoTest(true);
        var frames = new List<int>();
        return frame =>
        {
            while (frames.Count <= frame)
            {
                frames.Add(test.GetFrameInput());
                test.Tick();
            }
            return frames[frame];
        };
    }

    /// <summary>
    /// A script: one entry a line, "start[-end] BUTTON[+BUTTON...]" (0-based frames), '#' a comment; entries that
    /// overlap are combined. ZeldaDiff's inputs (tools/ZeldaDiff/inputs) work here too.
    /// </summary>
    public static Func<int, int> Script(string path)
    {
        var entries = new List<(int Start, int End, int Buttons)>();
        int lineNo = 0;
        foreach (string raw in File.ReadLines(path))
        {
            lineNo++;
            string line = raw.Split('#')[0].Trim();
            if (line.Length == 0)
                continue;
            string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
                throw new FormatException($"{path}:{lineNo}: expected 'start[-end] BUTTONS'");
            string[] range = parts[0].Split('-');
            int start = int.Parse(range[0], CultureInfo.InvariantCulture);
            int end = range.Length > 1 ? int.Parse(range[1], CultureInfo.InvariantCulture) : start;
            int buttons = 0;
            foreach (string name in parts[1].ToUpperInvariant().Split('+'))
            {
                var button = Buttons.FirstOrDefault(b => b.Name == name);
                if (button.Name == null)
                    throw new FormatException($"{path}:{lineNo}: unknown button '{name}'");
                buttons |= button.Bit;
            }
            entries.Add((start, end, buttons));
        }
        return frame => entries.Where(e => frame >= e.Start && frame <= e.End).Aggregate(0, (all, e) => all | e.Buttons);
    }

    /// <summary>Random buttons held for random lengths (the same seed, the same run).</summary>
    public static Func<int, int> Random(int seed)
    {
        var random = new System.Random(seed);
        var frames = new List<int>();
        return frame =>
        {
            while (frames.Count <= frame)
            {
                int buttons = 0;
                foreach (var b in Buttons)
                    if (b.Name != "START" && b.Name != "SELECT" && random.Next(4) == 0)
                        buttons |= b.Bit;
                for (int n = random.Next(4, 40); n > 0; n--)
                    frames.Add(buttons);
            }
            return frames[frame];
        };
    }
}
