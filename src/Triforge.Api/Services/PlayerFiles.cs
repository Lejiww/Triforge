using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Triforge.Modding;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

/// <summary>
/// The files of the player's device (<c>Game.Ui.Files</c>): one they choose, one they keep where they want. On a computer a
/// screen of the game shows the folders, made for the controller as for the mouse; on a phone the system's own does.
/// Nothing is read or written that the player did not point at.
/// </summary>
/// <example><code>
/// Game.Ui.Files.Choose("Choose a map", new[] { ".json" }, (name, bytes) => context.Log($"{name}: {bytes.Length} bytes"));
/// Game.Ui.Files.Keep("my map.json", new byte[] { 0x7B, 0x7D }, name => context.Log($"kept as {name}"));
/// </code></example>
public sealed class PlayerFiles
{
    /// <summary>The one PlayerFiles (<c>Game.Ui</c> gives it).</summary>
    internal static readonly PlayerFiles Instance = new();

    private PlayerFiles() { }

    /// <summary>
    /// Asks the player for a file: <paramref name="chosen"/> is given its name and its bytes, and is not called when they change
    /// their mind.
    /// </summary>
    /// <param name="title">What is asked for, at the top of the screen.</param>
    /// <param name="kinds">The files shown, by their endings (".json").</param>
    /// <param name="chosen">What is done with it.</param>
    public void Choose(string title, IReadOnlyList<string> kinds, Action<string, byte[]> chosen)
    {
        if (SystemFiles.Choose is { } system)
            system(kinds, (name, bytes) => SystemFiles.Answers.Enqueue(() =>
            {
                if (bytes != null)
                    chosen(name, bytes);
            }));
        else
            UiScreens.Open(new FilesScreen(title, kinds, chosen));
    }

    /// <summary>
    /// Asks the player where to keep a file, and writes it: <paramref name="kept"/> is told the name it was given there (another
    /// one if that name was taken), and is not called when they change their mind.
    /// </summary>
    /// <param name="name">The name offered, with its ending; what a file's name cannot hold is taken out.</param>
    /// <param name="bytes">What is written.</param>
    /// <param name="kept">What is done then (null: nothing).</param>
    public void Keep(string name, byte[] bytes, Action<string> kept = null)
    {
        name = Cleaned(name);
        if (SystemFiles.Keep is { } system)
            system(name, bytes, given => SystemFiles.Answers.Enqueue(() =>
            {
                if (given != null)
                    kept?.Invoke(given);
            }));
        else
            UiScreens.Open(new FilesScreen(name, bytes, kept));
    }

    private static string Cleaned(string name)
    {
        string clean = string.Concat(name.Select(c => c < ' ' || "<>:\"/\\|?*".Contains(c) ? '-' : c)).Trim(' ', '.');
        return clean.Length == 0 ? "file" : clean;
    }

    // A file given to the running game: the mods are told, and the player when none takes it.
    internal static void Given(GivenFiles.Given given)
    {
        if (given.Bytes == null)
        {
            Notifications.Instance.Show(null, 0, EngineTexts.FilesUnread, given.Name);
            return;
        }
        var args = new FileGivenArgs(given.Name, given.Bytes);
        EventHub.Instance.Program.FileGiven.Raise(args);
        if (!args.Handled)
            Notifications.Instance.Show(null, 0, EngineTexts.FilesNoTaker, given.Name);
    }
}

/// <summary>A file the player gave the running game (<c>Game.Events.Program.FileGiven</c>).</summary>
public sealed class FileGivenArgs
{
    internal FileGivenArgs(string name, byte[] bytes) => (Name, Bytes) = (name, bytes);

    /// <summary>Its name, with its ending.</summary>
    public string Name { get; }

    /// <summary>What it holds.</summary>
    public byte[] Bytes { get; }

    /// <summary>Its ending, in small letters (".json").</summary>
    public string Kind => Path.GetExtension(Name).ToLowerInvariant();

    /// <summary>Set by the mod that takes it: the others leave it alone then.</summary>
    public bool Handled { get; set; }
}
