using System.Text.Json.Nodes;
using Avalonia.Platform.Storage;
using Triforge.Modding;
using Triforge.RomData;

namespace Triforge.Editor.Views;

/// <summary>
/// More › Share my game (GD Editor 2, phase 7): the game data open as a .tfgame file to give to other players - only
/// what its author made (Triforge.RomData's SharedGame: the differences from the data their ROM makes, and the
/// project's own files). The player adds it in the launcher (Game data › Add a shared game) with their own ROM.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>The game data this one was made from at the start of the chain: the ROM's own (its folder), with its rom.json.</summary>
    internal (string Folder, JsonObject Rom) RomDataOf(string folder)
    {
        string roms = Path.GetDirectoryName(folder);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (string f = folder; f != null && seen.Add(f);)
        {
            string json = Path.Combine(f, "rom.json");
            if (!File.Exists(json)) return (null, null);
            var o = JsonNode.Parse(File.ReadAllText(json)) as JsonObject;
            string Val(string k) => o?.FirstOrDefault(p => string.Equals(p.Key, k, StringComparison.OrdinalIgnoreCase)).Value?.ToString();
            bool edited = string.Equals(Val("edited"), "true", StringComparison.OrdinalIgnoreCase);
            if (!edited) return (f, o);
            string b = Val("base");
            if (string.IsNullOrEmpty(b) || roms == null) return (null, null);
            f = Path.Combine(roms, b);
        }
        return (null, null);
    }

    /// <summary>The self test's: the file shared, without the dialogs.</summary>
    internal string TestShareGamePath;

    /// <summary>What Share my game wrote last (the self test reads it).</summary>
    internal SharedGame.Info LastShared;

    internal async Task ShareMyGame()
    {
        if (Unsaved)
        {
            int a = TestShareGamePath != null ? 0 : await Dialogs.Ask(this, "Share my game", "The game is shared as it is saved. Save the changes first?", "Save and share", "Cancel");
            if (a != 0 || !await SaveAsk()) return;
        }
        string folder = Path.GetDirectoryName(_data.DataPath);
        var (romFolder, rom) = RomDataOf(folder);
        string Val(string k) => rom?.FirstOrDefault(p => string.Equals(p.Key, k, StringComparison.OrdinalIgnoreCase)).Value?.ToString() ?? "";
        if (romFolder == null || !File.Exists(Path.Combine(romFolder, DatName)))
        {
            await Dialogs.Ask(this, "Share my game", "The game data of the ROM this game was made from is no longer in the launcher. Add that ROM again, then share.", "OK");
            return;
        }
        string name = _project.Name is { Length: > 0 } pn ? pn : _data.Name;
        string path = TestShareGamePath;
        if (path == null)
        {
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Share my game", SuggestedFileName = FileName(name) + SharedGame.Extension, DefaultExtension = SharedGame.Extension.TrimStart('.'),
                FileTypeChoices = new[] { new FilePickerFileType("Triforge game") { Patterns = new[] { "*" + SharedGame.Extension } } },
            });
            path = f?.TryGetLocalPath();
            if (path == null) return;
        }
        var info = new SharedGame.Info
        {
            Name = name,
            Kind = File.Exists(Path.Combine(folder, WorldBook.FileName)) ? _project.Kind.ToString() : null,
            Rom = Val("sha1"), RomLabel = Val("label"), Language = Val("language"),
            Builder = int.TryParse(Val("builder"), out int b) ? b : 0,
        };
        string tables = Path.ChangeExtension(DatName, ".tables");
        try
        {
            _state.Text = "Sharing the game...";
            await Task.Run(() => SharedGame.Make(path, info, _data.DataPath, Path.Combine(romFolder, DatName), Path.Combine(folder, tables), Path.Combine(romFolder, tables), folder, SharedFiles));
        }
        catch (Exception e)
        {
            _state.Text = "Not shared: " + e.Message;
            if (TestShareGamePath == null) await Dialogs.Ask(this, "Share my game", "The game could not be shared: " + e.Message, "OK");
            return;
        }
        LastShared = info;
        string size = new FileInfo(path).Length is long n && n >= 1 << 20 ? $"{n / (1024.0 * 1024):0.0} MB" : $"{new FileInfo(path).Length / 1024.0:0} KB";
        _state.Text = $"Shared: {Path.GetFileName(path)} ({size}).";
        if (TestShareGamePath == null)
            await Dialogs.Ask(this, "Your game is ready to share",
                $"{Path.GetFileName(path)} ({size}) holds only what you made: {info.Assets} parts of the game changed and {info.Files} files of your own. "
                + $"Nothing of the game itself is in it: a player adds it in the launcher (Game data › Add a shared game) with their own ROM of A Link to the Past ({(info.RomLabel is { Length: > 0 } l ? l : "the same version as yours")}).", "OK");
    }

    // the project's files beside the data (its maps, events, rooms, decor, database and its pictures and sounds, tilesets)
    private IEnumerable<string> SharedFiles => OwnedNames.Where(n => n != DatName && n != Path.ChangeExtension(DatName, ".tables") && n != "rom.json");
}

public sealed partial class MainWindow
{
    /// <summary>More › Resources: the database at its Resources page (the author's own files, where each is used).</summary>
    private Task OpenResources() => EditDatabase("Resources", 0);
}
