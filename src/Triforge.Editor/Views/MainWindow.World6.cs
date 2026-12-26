using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The commands and conditions on the game's world (the plan's phase 6.B): the lists they offer (a room, its chests,
/// the dungeons, the pendants and crystals) and a map's picture to choose a tile on.
/// </summary>
public sealed partial class MainWindow
{
    private static readonly List<(int, string)> ChestChoices = Enumerable.Range(0, 6).Select(i => (i, $"Chest {i + 1} (the room's {i + 1}{(i == 0 ? "st" : i == 1 ? "nd" : i == 2 ? "rd" : "th")}, in its order)")).ToList();

    private static List<(int, string)> EventDungeonChoices =>
        new List<(int, string)> { (-1, "The dungeon Link is in") }.Concat(Enum.GetValues<DungeonId>().Distinct().Where(d => (int)d >= 0 && (int)d < 14).Select(d => ((int)d, Events.Words(d.ToString())))).ToList();

    // the rooms (their keys "room:104"), for a command on a room
    private List<(int, string)> RoomKeys()
    {
        var l = _places.Rooms.OrderBy(r => r.Id).Select((r, i) => (i, $"{MapCatalog.Title(r.Id)}  ({EventBook.MapKey(true, r.Id)})")).ToList();   // (the rooms made first)
        for (int r = 0; r < MapCatalog.RoomCount; r++) l.Add((l.Count, $"{MapCatalog.Title(r)}  ({EventBook.MapKey(true, r)})"));
        return l;
    }

    // the room an event's command is about by default: its own map's, else the first
    private static string DefaultRoom(ScriptEvent ev) => ev?.Map is { } m && m.StartsWith("room") ? m : EventBook.MapKey(true, 0);

    /// <summary>A room chosen (the command's text: its key).</summary>
    private Control RoomRow(EventWindow w, ScriptEvent ev, string key, Action<string> set)
    {
        var rooms = RoomKeys();
        int now = rooms.FindIndex(x => x.Item2.EndsWith($"({key})"));
        if (now < 0) { now = Math.Max(0, rooms.FindIndex(x => x.Item2.EndsWith($"({DefaultRoom(ev)})"))); set(KeyOf(rooms[now].Item2)); }
        return EventWindow.Row("Room", w.Choice(rooms, now, v => set(KeyOf(rooms[v].Item2))));
    }

    /// <summary>A pendant or a crystal: its kind (number <paramref name="at"/>) and its number (the next).</summary>
    private static void PrizeRows(EventWindow w, StackPanel p, List<int> n, int at)
    {
        p.Children.Add(EventWindow.Row("Kind", w.Choice(new[] { (0, "A pendant"), (1, "A crystal") }, n[at], v => { n[at] = v; n[at + 1] = 1; }, true)));
        var which = n[at] == 0
            ? Enumerable.Range(1, 3).Select(i => (i, EventCommands.Pendants[i]))
            : Enumerable.Range(1, 7).Select(i => (i, $"Crystal {i}"));
        if (n[at + 1] < 1) n[at + 1] = 1;
        p.Children.Add(EventWindow.Row("Which", w.Choice(which, n[at + 1], v => n[at + 1] = v)));
    }

    /// <summary>Files the events brought in, written with the game data at the next save (their place in zelda3_database: "looks/a.zspr").</summary>
    internal readonly Dictionary<string, byte[]> EventFiles = new();

    /// <summary>The files of a folder of the game data's zelda3_database (saved, and brought in since), by name.</summary>
    private List<string> EventFileNames(string sub, string ext)
    {
        var l = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        string dir = Path.Combine(DataFolder, GameDatabase.PicturesFolder, sub);
        var exts = ext.Split('|');
        if (Directory.Exists(dir)) foreach (var e in exts) foreach (var f in Directory.GetFiles(dir, "*" + e)) l.Add(Path.GetFileName(f));
        foreach (var k in EventFiles.Keys) if (k.StartsWith(sub + "/") && exts.Any(e => k.EndsWith(e, StringComparison.OrdinalIgnoreCase))) l.Add(k[(sub.Length + 1)..]);
        return l.ToList();
    }

    /// <summary>A file's bytes: brought in, or saved in the game data (null: none).</summary>
    internal byte[] EventFile(string sub, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (EventFiles.TryGetValue(sub + "/" + name, out var b)) return b;
        string path = Path.Combine(DataFolder, GameDatabase.PicturesFolder, sub, Path.GetFileName(name));
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    /// <summary>The self test's file to bring in (instead of the file picker).</summary>
    internal string TestImportPath;

    /// <summary>A file chosen on the disk brought into the game data (saved with it); its name, or null.</summary>
    private async Task<string> ImportEventFile(Window owner, string sub, string what, string ext)
    {
        string path = TestImportPath;
        if (path == null)
        {
            var files = await owner.StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions { Title = what, AllowMultiple = false,
                FileTypeFilter = new[] { new Avalonia.Platform.Storage.FilePickerFileType(what) { Patterns = ext.Split('|').Select(e => "*" + e).ToArray() } } });
            if (files.Count == 0) return null;
            path = files[0].TryGetLocalPath();
        }
        if (path == null || !File.Exists(path)) return null;
        string name = Path.GetFileName(path);
        EventFiles[sub + "/" + name] = File.ReadAllBytes(path);
        return name;
    }

    /// <summary>A file of the game data chosen (its name; "" the first line, <paramref name="none"/>), or brought in from the disk.</summary>
    private Control FileRow(EventWindow w, string sub, string ext, string label, string none, string what, string help, string now, Action<string> set)
    {
        var names = EventFileNames(sub, ext);
        var list = new List<(int, string)> { (0, none) };
        for (int i = 0; i < names.Count; i++) list.Add((i + 1, names[i]));
        int at = string.IsNullOrEmpty(now) ? 0 : names.FindIndex(n => string.Equals(n, now, StringComparison.OrdinalIgnoreCase)) + 1;
        if (at <= 0 && !string.IsNullOrEmpty(now)) { names.Add(now); list.Add((names.Count, now + " (not in the game data)")); at = names.Count; }
        var bring = EventWindow.Action(ext.Contains('|') ? "Bring in a file..." : $"Bring in a {ext}...", async () =>
        {
            if (await ImportEventFile(w, sub, what, ext) is { } n) { set(n); w.Rebuild(); }
        }, $"A file copied into the game data (zelda3_database/{sub}) when it is saved");
        return EventWindow.Row(label, w.Choice(list, at, v => set(v == 0 ? "" : names[v - 1]), true), help, bring);
    }

    /// <summary>Link's looks: the game's own, then the .zspr files of the game data.</summary>
    private Control LinkLookRow(EventWindow w, string now, Action<string> set) =>
        FileRow(w, "looks", ".zspr", "Link's look", "The game's own Link", "A look for Link (.zspr)", "Kept in the game file, put back each time it is played", now, set);

    /// <summary>A picture of the game data, as it looks (at most 256 wide in the window).</summary>
    private Control PicturePreview(string name)
    {
        var bytes = EventFile("pictures", name);
        if (bytes == null) return EventWindow.Note("No picture chosen.");
        try
        {
            var bmp = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(bytes));
            double k = Math.Min(2, 256.0 / Math.Max(1, bmp.PixelSize.Width));
            var img = new Image { Source = bmp, Width = bmp.PixelSize.Width * k, Height = bmp.PixelSize.Height * k, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 8) };
            Avalonia.Media.RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            return new StackPanel { Children = { img, EventWindow.Note($"{bmp.PixelSize.Width} x {bmp.PixelSize.Height} pixels (the game's screen: 256 x 224).") } };
        }
        catch (Exception e) { return EventWindow.Note("Not a picture: " + e.Message); }
    }

    /// <summary>A map's picture (an area or a room, its key), as the editor draws it now.</summary>
    private async Task<Picture> MapPictureOf(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (key.StartsWith("map:") && int.TryParse(key[4..], System.Globalization.NumberStyles.HexNumber, null, out int fid))
        {
            if (_project.Map(fid) is not { } fm) return null;
            if (_drawn.TryGetValue((MapKind.Field, fid), out var kf)) return kf.Picture;
            return (await GameEngine.Area(fm.Look, (int[,])FieldTilesNow(fid).Clone(), OwnOf(fid)))?.Picture;
        }
        bool room = key.StartsWith("room");
        if (!int.TryParse(key[(key.IndexOf(':') + 1)..], System.Globalization.NumberStyles.HexNumber, null, out int id)) return null;
        if (_drawn.TryGetValue((room ? MapKind.Room : MapKind.Area, id), out var known)) return known.Picture;
        var mp = room ? await GameEngine.Room(id, _props.Header(id), _ro.Get(id))
            : await GameEngine.Area(id, _work.TryGetValue(id, out var tiles) ? (int[,])tiles.Clone() : null);
        return mp?.Picture;
    }
}
