namespace Triforge.Launcher.Model;

/// <summary>Every address of the internet the launcher knows, in one place.</summary>
public static class Links
{
    /// <summary>The project's page.</summary>
    public const string GitHub = "https://github.com/Lejiww/Triforge";
    /// <summary>The guides (playing, making mods).</summary>
    public const string Wiki = "https://github.com/Lejiww/Triforge/wiki";
    /// <summary>The news and the last version announced (its own repository: see its README).</summary>
    public const string News = "https://raw.githubusercontent.com/Lejiww/Triforge-news/main/news.json";
    /// <summary>Where each version's files are (then v1.0.1/ and the file's name): ProgramUpdate.</summary>
    public const string Releases = "https://github.com/Lejiww/Triforge/releases/download/";
    /// <summary>The mod catalogue's index (its own repository: see its README).</summary>
    public const string Catalog = "https://raw.githubusercontent.com/Lejiww/Triforge-mods/main/index.json";
    /// <summary>Where a mod's author proposes it to the catalogue.</summary>
    public const string CatalogRepository = "https://github.com/Lejiww/Triforge-mods";
}
