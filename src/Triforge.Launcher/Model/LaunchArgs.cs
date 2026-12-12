using System;
using System.Collections.Generic;

namespace Triforge.Launcher.Model;

/// <summary>
/// The launcher's launch arguments, --NAME=value (names in capitals), as the game's: --GAME=&lt;folder&gt; (the game to
/// run, else found beside the launcher), --TF_SHOT=&lt;png&gt; (a picture of the launcher, no window on the screen) with
/// --TF_PAGE=&lt;page&gt; and --TF_SIZE=&lt;width&gt;x&lt;height&gt;; --TF_SELFTEST=&lt;log&gt; (what the profiles' buttons do, checked on the game given). The launcher reads no environment variable.
/// </summary>
public static class LaunchArgs
{
    private static readonly Dictionary<string, string> s_values = new(StringComparer.Ordinal);

    public static void Read(string[] args)
    {
        foreach (string a in args)
        {
            if (!a.StartsWith("--", StringComparison.Ordinal))
                continue;
            int eq = a.IndexOf('=');
            if (eq > 2)
                s_values[a.Substring(2, eq - 2)] = a.Substring(eq + 1);
            else
                s_values[a.Substring(2)] = "1";
        }
    }

    /// <summary>The value given for NAME, or null.</summary>
    public static string Get(string name) => s_values.TryGetValue(name, out string v) ? v : null;
}
