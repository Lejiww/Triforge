using System;
using System.Collections.Generic;

namespace Triforge.Launcher.Model;

/// <summary>
/// The launcher's launch arguments, --NAME=value (names in capitals), as the game's: --GAME=&lt;folder&gt; (the game to
/// run, else found beside the launcher), --TF_SHOT=&lt;png&gt; (a picture of the launcher, no window on the screen) with
/// --TF_PAGE=&lt;page&gt; and --TF_SIZE=&lt;width&gt;x&lt;height&gt;; --TF_SELFTEST=&lt;log&gt; (what the profiles' buttons do, checked on the game given);
/// --NEWS=&lt;address or file&gt; and --CATALOG=&lt;address or file&gt; (the news and the mod catalogue read from elsewhere),
/// --RELEASES=&lt;address&gt; (the versions' files, for ProgramUpdate), --ALLOW_LOCAL (http on 127.0.0.1 accepted, for the tests' own server); --TF_DECK (as on a Steam Deck: GameSystem.IsSteamDeck); --VERSION (says the
/// launcher's version and ends), --UPDATED=&lt;process&gt; (started by an update: the launcher to wait for), --APPIMAGE=&lt;file&gt; (the
/// AppImage it is in, given by the AppImage itself); anything else is a file to open. The launcher reads
/// no environment variable.
/// </summary>
public static class LaunchArgs
{
    private static readonly Dictionary<string, string> s_values = new(StringComparer.Ordinal);

    /// <summary>The files given ("Open with", or dropped on the program's icon), those that are there.</summary>
    public static IReadOnlyList<string> Files { get; private set; } = Array.Empty<string>();

    public static void Read(string[] args)
    {
        var files = new List<string>();
        foreach (string a in args)
        {
            if (!a.StartsWith("--", StringComparison.Ordinal))
            {
                if (System.IO.File.Exists(a))
                    files.Add(System.IO.Path.GetFullPath(a));
                continue;
            }
            int eq = a.IndexOf('=');
            if (eq > 2)
                s_values[a.Substring(2, eq - 2)] = a.Substring(eq + 1);
            else
                s_values[a.Substring(2)] = "1";
        }
        Files = files;
    }

    /// <summary>The value given for NAME, or null.</summary>
    public static string Get(string name) => s_values.TryGetValue(name, out string v) ? v : null;

    /// <summary>Gives NAME a value, or takes it away (null): the self test's own steps.</summary>
    internal static void Set(string name, string value)
    {
        if (value == null)
            s_values.Remove(name);
        else
            s_values[name] = value;
    }
}
