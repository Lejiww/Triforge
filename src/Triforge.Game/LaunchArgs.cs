using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge;

/// <summary>
/// The run's own settings, given on its command line as <c>--NAME=value</c> (or <c>--NAME</c> alone: "1"), names in
/// capitals, digits and '_' (the program's other arguments, <c>--debug</c>, <c>--mods</c>..., are lower case). Tests,
/// tools and the mods' test switches are set this way only: the project reads no environment variable.
/// </summary>
public static class LaunchArgs
{
    private static Dictionary<string, string> s_args;

    /// <summary>A setting's value, null when it was not given.</summary>
    public static string Get(string name) => Map.TryGetValue(name, out var v) ? v : null;

    /// <summary>The setting was given.</summary>
    public static bool Has(string name) => Map.ContainsKey(name);

    /// <summary>Every setting given (name, value).</summary>
    public static IReadOnlyDictionary<string, string> All => Map;

    /// <summary>The argument is a setting (<c>--NAME=value</c> or <c>--NAME</c>, the name in capitals).</summary>
    public static bool IsSetting(string arg) => TryParse(arg, out _, out _);

    /// <summary>The settings given whose name starts with <paramref name="prefix"/>, as arguments again (for a program this one starts).</summary>
    public static IEnumerable<string> ArgumentsStartingWith(string prefix) =>
        Map.Where(kv => kv.Key.StartsWith(prefix, StringComparison.Ordinal)).Select(kv => $"--{kv.Key}={kv.Value}");

    /// <summary>The settings of a run no command line starts (the Android app's): read from these arguments instead.</summary>
    public static void Use(IEnumerable<string> args) => s_args = Parse(args);

    private static Dictionary<string, string> Map => s_args ??= Parse(Environment.GetCommandLineArgs().Skip(1));

    private static Dictionary<string, string> Parse(IEnumerable<string> args)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var a in args)
            if (TryParse(a, out var name, out var value))
                d[name] = value;
        return d;
    }

    private static bool TryParse(string arg, out string name, out string value)
    {
        name = value = null;
        if (arg == null || !arg.StartsWith("--", StringComparison.Ordinal) || arg.Length < 3)
            return false;
        int eq = arg.IndexOf('=');
        string n = eq < 0 ? arg[2..] : arg[2..eq];
        if (n.Length == 0 || !char.IsAsciiLetterUpper(n[0]) || !n.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c) || c == '_'))
            return false;
        name = n;
        value = eq < 0 ? "1" : arg[(eq + 1)..];
        return true;
    }
}
