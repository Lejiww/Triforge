using Triforge.Api;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Threading;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// Nothing lost, ever: a save is whole or not at all (every file the editor writes is made in a folder of its own, then
/// put in place, the files as they were kept in the game data's <c>backups</c> - the last five saves -); a copy of the
/// work not saved is kept every two minutes and at any error (the launcher's <c>editor-recovery</c>), offered back when
/// the editor opens that game data again; a file beside the game data that cannot be read is never written over; one
/// editor at a time on a game data (<c>editor.lock</c>); a save into an original game data first offers a game data of
/// one's own.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>The window open (the global error handler's way to the work).</summary>
    public static MainWindow Current { get; private set; }

    private const string LockName = "editor.lock", Staging = ".saving", BackupsName = "backups";
    private const int KeptBackups = 5;
    private bool _bookBroken, _databaseBroken;
    private bool _originalAsked;
    private DispatcherTimer _autosave;

    private string DataFolder => Path.GetDirectoryName(Path.GetFullPath(_data.DataPath));
    private string DatName => Path.GetFileName(_data.DataPath);

    /// <summary>What the editor writes in a game data's folder (what a save changes and a backup keeps).</summary>
    private IEnumerable<string> OwnedNames => new[]
    {
        DatName, Path.ChangeExtension(DatName, ".tables"), EventBook.FileName, RoomBook.FileName, GameDatabase.FileName, GameDatabase.PicturesFolder, "rom.json", DecorBook.FileName,
        WorldBook.FileName, BookTileset.Folder,
    };

    // ---------------------------------------------------------------- the models into the game data

    /// <summary>Every change of the editor's models into the game data in memory (still to write on the disk).</summary>
    private void WriteModels()
    {
        _maps.WriteTo(_file);
        _ow.WriteTo(_file);
        _rm.WriteTo(_file);
        _props.WriteTo(_file);
        _ro.WriteTo(_file);
        _tables.WriteTo(_file);
        _tiles.WriteTo(_file);
        foreach (var t in _textsBy.Values.Append(_texts).Where(t => t != null).Distinct()) t.WriteTo(_file).GetAwaiter().GetResult();
        _sheets?.WriteTo(_file);
        _link?.WriteTo(_file, copy: true);
    }

    /// <summary>
    /// The game data with every change written as <paramref name="dataPath"/> (its folder already holding copies of what
    /// lies beside the game data open); nothing marked saved.
    /// </summary>
    private void WriteDataInto(string dataPath)
    {
        WriteModels();
        _file.Save(dataPath);
        _sets?.WriteTo(dataPath, copy: true);
        if (_sprites != null) _sprites.Placed = PlacedVariants();
        if (_sprites != null && (!_databaseBroken || _sprites.Changed)) _sprites.WriteTo(dataPath, copy: true);
        if (!_bookBroken || !_book.IsEmpty) _book.WriteBeside(dataPath);
        WritePlaces(dataPath);
        WriteWorld(dataPath);
        _decor.WriteBeside(dataPath);
    }

    /// <summary>Everything said saved (after a save that went through).</summary>
    private void MarkAllSaved()
    {
        _tilesetSources.Clear();   // (their pictures beside the game data now)
        _link?.MarkSaved();
        _sets?.MarkSaved();
        _sprites?.MarkSaved();
        _sheets?.MarkSaved();
        _bookSaved = _book.ToJson();
        JournalSaved();
        DropRecovery();
    }

    // ---------------------------------------------------------------- saving, whole or not at all

    /// <summary>
    /// The game data open saved in its folder: every file the editor writes made in a folder of its own (a copy of
    /// them, then the changes), then the files as they were moved to a backup and the new ones put in place.
    /// </summary>
    private void SaveWhole()
    {
        string folder = DataFolder, staging = Path.Combine(folder, Staging);
        if (Directory.Exists(staging)) Directory.Delete(staging, true);
        Directory.CreateDirectory(staging);
        foreach (var n in OwnedNames) CopyEntry(Path.Combine(folder, n), Path.Combine(staging, n));
        WriteDataInto(Path.Combine(staging, DatName));
        // the files the events brought in (Link's looks, pictures), beside the database's pictures
        foreach (var (rel, bytes) in EventFiles)
        {
            string to = Path.Combine(staging, GameDatabase.PicturesFolder, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.WriteAllBytes(to, bytes);
        }
        MarkEdited(staging);
        // from here on: the files as they were kept first, then the new ones put in place
        string backup = NewBackupFolder(folder);
        foreach (var n in OwnedNames) MoveEntry(Path.Combine(folder, n), Path.Combine(backup, n));
        foreach (var n in OwnedNames) MoveEntry(Path.Combine(staging, n), Path.Combine(folder, n));
        Directory.Delete(staging, true);
        PruneBackups(folder);
    }

    private static string NewBackupFolder(string folder)
    {
        string root = Path.Combine(folder, BackupsName), stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"), dir = Path.Combine(root, stamp);
        for (int i = 2; Directory.Exists(dir); i++) dir = Path.Combine(root, $"{stamp}_{i}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void PruneBackups(string folder)
    {
        string root = Path.Combine(folder, BackupsName);
        if (!Directory.Exists(root)) return;
        foreach (var d in Directory.GetDirectories(root).OrderByDescending(d => d, StringComparer.Ordinal).Skip(KeptBackups))
            try { Directory.Delete(d, true); } catch { }
    }

    private static void CopyEntry(string from, string to)
    {
        if (File.Exists(from)) File.Copy(from, to, true);
        else if (Directory.Exists(from)) CopyTree(from, to);
    }

    private static void MoveEntry(string from, string to)
    {
        if (File.Exists(from)) File.Move(from, to, true);
        else if (Directory.Exists(from))
        {
            if (Directory.Exists(to)) Directory.Delete(to, true);
            Directory.Move(from, to);
        }
    }

    /// <summary>A folder copied whole (its folders too), but the editor's own (backups, a save under way, its lock).</summary>
    private static void CopyTree(string from, string to, Func<string, bool> skip = null)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from))
        {
            string name = Path.GetFileName(f);
            if (name.Equals(LockName, StringComparison.OrdinalIgnoreCase) || skip?.Invoke(name) == true) continue;
            File.Copy(f, Path.Combine(to, name), true);
        }
        foreach (var d in Directory.GetDirectories(from))
        {
            string name = Path.GetFileName(d);
            if (name is BackupsName or Staging || skip?.Invoke(name) == true) continue;
            CopyTree(d, Path.Combine(to, name));
        }
    }

    /// <summary>A save stopped half way (the editor killed while saving): what it had moved away put back from the backup.</summary>
    private static string RepairInterruptedSave(string folder, IEnumerable<string> owned)
    {
        string staging = Path.Combine(folder, Staging);
        if (!Directory.Exists(staging)) return null;
        string root = Path.Combine(folder, BackupsName);
        string last = Directory.Exists(root) ? Directory.GetDirectories(root).OrderByDescending(d => d, StringComparer.Ordinal).FirstOrDefault() : null;
        int put = 0;
        if (last != null)
            foreach (var n in owned)
            {
                string here = Path.Combine(folder, n), kept = Path.Combine(last, n);
                if (!File.Exists(here) && !Directory.Exists(here) && (File.Exists(kept) || Directory.Exists(kept))) { CopyEntry(kept, here); put++; }
            }
        Directory.Delete(staging, true);
        return put > 0 ? "The last save was cut off: the game data was put back as it was before it." : null;
    }

    // ---------------------------------------------------------------- the backups

    /// <summary>The backups of the game data open, newest first (their folders).</summary>
    internal List<string> Backups()
    {
        string root = Path.Combine(DataFolder, BackupsName);
        return Directory.Exists(root) ? Directory.GetDirectories(root).OrderByDescending(d => d, StringComparer.Ordinal).ToList() : new();
    }

    private static string BackupWords(string dir)
    {
        string n = Path.GetFileName(dir);
        return DateTime.TryParseExact(n.Length >= 19 ? n[..19] : n, "yyyy-MM-dd_HH-mm-ss", null, System.Globalization.DateTimeStyles.None, out var t)
            ? "Before the save of " + t.ToString("dddd d MMMM, HH:mm") : n;
    }

    /// <summary>The menu's "Go back to an earlier save...": a backup chosen, put in place (the game data now kept too), the editor opened again on it.</summary>
    private async Task RestoreBackupAsk()
    {
        var list = Backups();
        if (list.Count == 0) { await Dialogs.Ask(this, "No earlier save", "This game data has no earlier save kept yet: one is kept each time you save (the last five).", "OK"); return; }
        int k = await Dialogs.Ask(this, "Go back to an earlier save", "The game data as it was at an earlier save. What it is now is kept too, so you can come back to it."
            + (Unsaved ? "\n\nYour changes not saved are lost." : ""), list.Take(3).Select(BackupWords).Append("Cancel").ToArray());
        if (k < 0 || k >= Math.Min(3, list.Count)) return;
        string folder = DataFolder, now = NewBackupFolder(folder);
        foreach (var n in OwnedNames) CopyEntry(Path.Combine(folder, n), Path.Combine(now, n));
        foreach (var n in OwnedNames)
        {
            string here = Path.Combine(folder, n), kept = Path.Combine(list[k], n);
            if (File.Exists(here)) File.Delete(here); else if (Directory.Exists(here)) Directory.Delete(here, true);
            CopyEntry(kept, here);
        }
        PruneBackups(folder);
        Reopen();
    }

    /// <summary>The editor started again on the same game data (after a backup or a recovery put in place).</summary>
    private void Reopen()
    {
        DropRecovery();
        ReleaseLock();
        var args = new List<string> { "--launcher", "--assets", _data.DataPath, "--name", _data.Name, "--id", _data.Id ?? "" };
        if (Environment.ProcessPath is { } exe) Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false });
        _closeAsked = true;
        Close();
    }

    // ---------------------------------------------------------------- the copy of the work not saved

    private string RecoveryFolder => Path.Combine(RecoveryRoot ?? Path.Combine(PlayerFiles, "LauncherData", "editor-recovery"), Path.GetFileName(DataFolder));
    internal static string RecoveryRoot;   // (the self test's own)

    private void StartAutosave()
    {
        _autosave = new DispatcherTimer { Interval = TimeSpan.FromMinutes(2) };
        _autosave.Tick += (_, _) => { if (Unsaved && !_painting) KeepRecovery(); };
        _autosave.Start();
    }

    /// <summary>The work not saved kept aside (the game data with it, in the launcher's editor-recovery); false if it could not be.</summary>
    internal bool KeepRecovery()
    {
        if (_file == null) return false;
        try
        {
            string dir = RecoveryFolder, tmp = dir + ".new";
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            Directory.CreateDirectory(tmp);
            foreach (var n in OwnedNames) CopyEntry(Path.Combine(DataFolder, n), Path.Combine(tmp, n));
            WriteDataInto(Path.Combine(tmp, DatName));
            File.WriteAllText(Path.Combine(tmp, "recovery.json"), new JsonObject { ["name"] = _data.Name, ["time"] = DateTime.Now }.ToJsonString());
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.Move(tmp, dir);
            return true;
        }
        catch { return false; }
    }

    private void DropRecovery()
    {
        try { if (Directory.Exists(RecoveryFolder)) Directory.Delete(RecoveryFolder, true); } catch { }
    }

    /// <summary>Work kept aside by an editor that closed without saving: offered back (put in place, the game data as it was kept in a backup).</summary>
    private async Task OfferRecovery()
    {
        string dir = RecoveryFolder, info = Path.Combine(dir, "recovery.json");
        if (!File.Exists(info)) return;
        DateTime when = File.GetLastWriteTime(info);
        try { when = JsonNode.Parse(File.ReadAllText(info))?["time"]?.GetValue<DateTime>() ?? when; } catch { }
        if (TestEventWindow == null && TestDatabaseWindow == null) await WhenShown();
        int a = await Dialogs.Ask(this, "Get your work back?",
            $"The GD Editor closed on {when:dddd d MMMM, HH:mm} without saving \"{_data.Name}\". It had kept a copy of your changes.",
            "Get my changes back", "Throw them away");
        if (a == 0)
        {
            string folder = DataFolder, backup = NewBackupFolder(folder);
            foreach (var n in OwnedNames) MoveEntry(Path.Combine(folder, n), Path.Combine(backup, n));
            foreach (var n in OwnedNames) CopyEntry(Path.Combine(dir, n), Path.Combine(folder, n));
            MarkEdited(folder);
            PruneBackups(folder);
            _state.Text = "Your changes are back (and saved). The game data as it was before is kept: ... > Go back to an earlier save.";
        }
        DropRecovery();
    }

    private readonly TaskCompletionSource _shown = new();
    private Task WhenShown() => _shown.Task;

    // ---------------------------------------------------------------- one editor at a time on a game data

    private string LockPath => Path.Combine(DataFolder, LockName);

    /// <summary>The game data taken (its lock written); false when another editor has it.</summary>
    private bool TakeLock()
    {
        if (OtherEditorHolds(DataFolder)) return false;
        try { File.WriteAllText(LockPath, Environment.ProcessId.ToString()); } catch { }
        return true;
    }

    private void ReleaseLock()
    {
        try { if (File.Exists(LockPath) && File.ReadAllText(LockPath).Trim() == Environment.ProcessId.ToString()) File.Delete(LockPath); } catch { }
    }

    /// <summary>Whether a GD Editor (another than this one) has a game data's folder open.</summary>
    public static bool OtherEditorHolds(string folder)
    {
        string path = Path.Combine(folder, LockName);
        try
        {
            if (!File.Exists(path) || !int.TryParse(File.ReadAllText(path).Trim(), out int pid) || pid == Environment.ProcessId) return false;
            using var p = Process.GetProcessById(pid);
            return !p.HasExited && p.ProcessName.StartsWith("TriforgeEditor", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    // ---------------------------------------------------------------- the files beside the game data

    /// <summary>
    /// The files beside the game data that cannot be read: a copy kept (".broken"), never written over while nothing in
    /// them is changed. The words to tell, or null.
    /// </summary>
    private string CheckSideFiles()
    {
        var bad = new List<string>();
        string Keep(string path)
        {
            string copy = path + $".broken-{DateTime.Now:yyyyMMdd-HHmmss}";
            try { File.Copy(path, copy, true); } catch { }
            return Path.GetFileName(copy);
        }
        string events = EventBook.PathBeside(_data.DataPath);
        if (File.Exists(events))
            try { EventBook.FromJson(File.ReadAllText(events)); }
            catch { _bookBroken = true; bad.Add($"the events with commands ({EventBook.FileName}, kept as {Keep(events)})"); }
        string db = GameDatabase.PathBeside(_data.DataPath);
        if (File.Exists(db))
            try { GameDatabase.FromJson(File.ReadAllText(db)); }
            catch { _databaseBroken = true; bad.Add($"the database ({GameDatabase.FileName}, kept as {Keep(db)})"); }
        string tables = Path.ChangeExtension(_data.DataPath, ".tables");
        if (File.Exists(tables))
            try { TablesFile.Read(tables); }
            catch { bad.Add($"the version tables ({Path.GetFileName(tables)}, kept as {Keep(tables)}): the graphics sets cannot be saved"); }
        return bad.Count == 0 ? null : "These files beside the game data could not be read: " + string.Join("; ", bad)
            + ". Nothing is written over them unless you change what they hold.";
    }

    // ---------------------------------------------------------------- an original game data

    /// <summary>A game data made from a ROM, not changed yet (the launcher makes it again from the ROM).</summary>
    private bool IsOriginal()
    {
        string json = Path.Combine(DataFolder, "rom.json");
        if (!File.Exists(json)) return false;
        try
        {
            if (JsonNode.Parse(File.ReadAllText(json)) is not JsonObject o) return false;
            var edited = o.FirstOrDefault(p => string.Equals(p.Key, "edited", StringComparison.OrdinalIgnoreCase)).Value;
            return edited?.GetValue<bool>() != true;
        }
        catch { return false; }
    }

    /// <summary>Save (the button, Ctrl+S, closing): an original game data first offers a game data of one's own.</summary>
    public async Task<bool> SaveAsk()
    {
        if (!_originalAsked && IsOriginal() && TestEventWindow == null && TestDatabaseWindow == null)
        {
            int a = await Dialogs.Ask(this, "Keep the original game?",
                $"\"{_data.Name}\" is the game as your ROM makes it. Save your changes as a game data of your own and keep the original as it is (recommended), or change the original?",
                "Save as my own...", "Change the original", "Cancel");
            if (a == 0) return await SaveAsAsk();
            if (a != 1) return false;
            _originalAsked = true;
        }
        return Save();
    }

    // ---------------------------------------------------------------- errors

    /// <summary>
    /// Something went wrong (the global handler): the work kept aside at once, the error written down and told; the
    /// editor goes on.
    /// </summary>
    public void OnError(Exception e)
    {
        bool kept = Unsaved && KeepRecovery();
        try
        {
            string log = Path.Combine(PlayerFiles, "LauncherData", "editor-errors.log");
            File.AppendAllText(log, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {e}\n\n");
        }
        catch { }
        _state.Text = "Something went wrong: " + e.Message;
        if (_errorShown) return;
        _errorShown = true;
        _ = ShowError(e, kept);
    }

    private bool _errorShown;
    private async Task ShowError(Exception e, bool kept)
    {
        try
        {
            await Dialogs.Ask(this, "Something went wrong", e.Message
                + (kept ? "\n\nYour work is safe: a copy of your changes was kept. You can go on; if something looks wrong, close the editor and open it again: your changes will be offered back." : "\n\nYou can go on working."),
                "OK");
        }
        finally { _errorShown = false; }
    }

    // ---- the self test's hands
    internal string TestCheckSideFiles() => CheckSideFiles();
    internal bool BookBroken => _bookBroken;
    internal string TestRepair() => RepairInterruptedSave(DataFolder, OwnedNames);
    internal string TestRecoveryFolder => RecoveryFolder;
    internal int PieceCount => _maps.PieceCount;
    internal bool CanUndoNow => CanUndo(true);
    internal void TestBrush(int tile) { _placing = null; SetBrush(new[,] { { tile } }); }
}
