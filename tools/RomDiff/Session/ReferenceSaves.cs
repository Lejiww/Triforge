using System;
using System.IO;
using System.Linq;

namespace RomDiff.Session;

/// <summary>zelda3's reference saves (external/zelda3-reference/saves/ref): "Chapter N - ....sav", a state and the
/// buttons recorded from it to the chapter's end, through the whole game.</summary>
public static class ReferenceSaves
{
    public const int Count = 13;

    public static string Path(string repo, int chapter)
    {
        if (chapter < 1 || chapter > Count)
            throw new ArgumentException($"--chapter: 1 to {Count}");
        string folder = System.IO.Path.Combine(repo, "external", "zelda3-reference", "saves", "ref");
        return Directory.GetFiles(folder, $"Chapter {chapter} - *.sav").SingleOrDefault()
            ?? throw new FileNotFoundException($"No reference save for chapter {chapter} in {folder}");
    }
}
