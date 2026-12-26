using System;

namespace Triforge.Diagnostics;

/// <summary>
/// The player's own folder in the texts others read (the logs, the crash report): it holds their name, "~" is written in its place.
/// </summary>
public static class HomeFolder
{
    private static readonly string[] s_written = Written(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    // its path as it is, with the other slashes, and as a JSON text writes it
    private static string[] Written(string home)
    {
        home = home.TrimEnd('/', '\\');
        return home.Length < 4 ? Array.Empty<string>() : new[] { home, home.Replace('\\', '/'), home.Replace("\\", "\\\\") };
    }

    /// <summary>The text with "~" in the place of the player's folder.</summary>
    public static string Hidden(string text)
    {
        if (!string.IsNullOrEmpty(text))
            foreach (string home in s_written)
                text = text.Replace(home, "~", StringComparison.OrdinalIgnoreCase);
        return text;
    }
}
