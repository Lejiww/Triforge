using System;
using System.IO;
using System.Reflection;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The interface, inside the program (its resources ui/...: never files beside it). The page is given to the web view
/// whole, its style, script and logo in it (<see cref="Page"/>: the start screen shows the logo at once); the font it
/// asks through the bridge (<see cref="Read"/>, only the interface's own resources).
/// </summary>
internal static class Assets
{
    // (a resource in a folder of ui/ may be named with a backslash, as the build saw its folder)
    private static Stream Open(string name) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream("ui/" + name)
        ?? Assembly.GetExecutingAssembly().GetManifestResourceStream("ui/" + name.Replace('/', '\\'));

    private static string Text(string name)
    {
        using var s = Open(name) ?? throw new FileNotFoundException(name);
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    private static byte[] Bytes(string name)
    {
        using var s = Open(name);
        if (s == null)
            return null;
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    /// <summary>
    /// index.html with app.css, app.js and the logo inside it (the tests' mock.js left out). phone: a touch screen's
    /// pages (phone.css, phone.js) with them; a computer's has the controller (pad.js: Android gives one as keys).
    /// </summary>
    public static string Page(bool phone = false)
    {
        string logo = Bytes("img/logo.png") is { } b ? "data:image/png;base64," + Convert.ToBase64String(b) : "";
        return Text("index.html")
            .Replace("<link rel=\"stylesheet\" href=\"app.css\">", "<style>\n" + Text("app.css") + "\n</style>")
            .Replace("<link rel=\"stylesheet\" href=\"phone.css\">", phone ? "<style>\n" + Text("phone.css") + "\n</style>" : "")
            .Replace("<script src=\"phone.js\"></script>", phone ? "<script>\n" + Text("phone.js").Replace("</script", "<\\/script") + "\n</script>" : "")
            .Replace("<html lang=\"en\">", phone ? "<html lang=\"en\" class=\"android\">" : "<html lang=\"en\">")
            .Replace("<script src=\"mock.js\" onerror=\"this.remove()\"></script>", "")
            .Replace("<script src=\"app.js\"></script>", "<script>\n" + Text("app.js").Replace("</script", "<\\/script") + "\n</script>")
            .Replace("<script src=\"pad.js\"></script>", phone ? "" : "<script>\n" + Text("pad.js").Replace("</script", "<\\/script") + "\n</script>")
            .Replace("__LOGO__", logo);
    }

    private static string TypeOf(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".png" => "image/png", ".ttf" => "font/ttf", ".jpg" => "image/jpeg", ".webp" => "image/webp", _ => "application/octet-stream",
    };

    /// <summary>One of the interface's resources (img/..., fonts/...) as base64 with its type, or null.</summary>
    public static object Read(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Contains("..") || !(name.StartsWith("img/") || name.StartsWith("fonts/")))
            return null;
        if (Bytes(name) is not { } bytes)
            return null;
        string type = TypeOf(name);
        return new { type, base64 = Convert.ToBase64String(bytes) };
    }
}
