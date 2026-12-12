using Triforge.Api;
using System.Text.Json;
using Avalonia.Platform.Storage;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// More › Export / Import / Picture: the map open (an area: its tiles, sprites and secrets; a room: its pieces, sprites,
/// pots, chests and properties) or its events with commands, written to a file of their own (.tfmap, .tfevents: JSON) to
/// share or use again, and taken back onto the map open (a step of the journal: Ctrl+Z takes it back). Picture: the map
/// as the editor draws it, a PNG.
/// </summary>
public sealed partial class MainWindow
{
    internal string TestSharePath;   // (the self test: the file chosen)

    private static readonly JsonSerializerOptions kShareJson = new() { WriteIndented = true };

    /// <summary>A map in a file of its own.</summary>
    internal sealed class SharedMap
    {
        public string Kind { get; set; } = "";       // "area" or "room"
        public string Name { get; set; } = "";
        public bool Large { get; set; }
        public int[][] Tiles { get; set; }
        public List<OverworldSprite>[] Sprites { get; set; }
        public List<OverworldSecret> Secrets { get; set; }
        public string Pieces { get; set; }           // (a room: its pieces as the game stores them, hex)
        public List<ushort> Blocks { get; set; }
        public List<ushort> Torches { get; set; }
        public List<RmSprite> RoomSprites { get; set; }
        public List<RmSecret> Pots { get; set; }
        public List<RmChest> Chests { get; set; }
        public string Header { get; set; }
        public List<ScriptEvent> Events { get; set; }
    }

    private async Task<string> SharePath(bool save, string title, string name, string ext)
    {
        if (TestSharePath != null) return TestSharePath;
        var type = new FilePickerFileType(ext == "png" ? "Picture" : ext == "tfmap" ? "Map" : "Events") { Patterns = new[] { "*." + ext } };
        if (save)
        {
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = title, SuggestedFileName = name + "." + ext, DefaultExtension = ext, FileTypeChoices = new[] { type } });
            return f?.TryGetLocalPath();
        }
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title, FileTypeFilter = new[] { type } });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    private string OpenName => _open == null ? "" : _open.Kind == MapKind.Room ? MapCatalog.Title(_open.Id) : MapCatalog.AreaName(_open.Id);

    private static string FileName(string s) => string.Concat(s.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim();

    /// <summary>The map open as a file (its events with commands too).</summary>
    internal SharedMap ShareOpen()
    {
        if (_open is not { Kind: MapKind.Area or MapKind.Room }) return null;
        int id = _open.Id;
        var m = new SharedMap { Name = OpenName, Events = _book.Events.Where(e => e.Map == OpenMapKey).Select(e => ScriptEvent(e)).ToList() };
        if (_open.Kind == MapKind.Area)
        {
            m.Kind = "area";
            m.Large = MapCatalog.IsLarge(id);
            var t = (int[,])Capture($"tiles:{id}");
            m.Tiles = Enumerable.Range(0, t.GetLength(0)).Select(y => Enumerable.Range(0, t.GetLength(1)).Select(x => t[y, x]).ToArray()).ToArray();
            var ow = (OwPart)Capture($"ow:{id}");
            m.Sprites = ow.Sprites;
            m.Secrets = ow.Secrets;
        }
        else
        {
            m.Kind = "room";
            var s = _ro.Get(id);
            m.Pieces = Convert.ToHexString(s.Encode(out _));
            m.Blocks = s.Blocks.ToList();
            m.Torches = s.Torches.ToList();
            m.RoomSprites = _rm.Sprites(id).ToList();
            m.Pots = _rm.Secrets(id).ToList();
            m.Chests = _rm.ChestsOf(id).ToList();
            m.Header = Convert.ToHexString(_props.Header(id));
        }
        return m;
    }

    private static ScriptEvent ScriptEvent(ScriptEvent e) => JsonSerializer.Deserialize<ScriptEvent>(JsonSerializer.Serialize(e));

    private async Task ExportMap()
    {
        if (ShareOpen() is not { } m) { _state.Text = "Open an area or a room first: it is the one written to a file."; return; }
        if (await SharePath(true, "Export the map", FileName(m.Name), "tfmap") is not { } path) return;
        File.WriteAllText(path, JsonSerializer.Serialize(m, kShareJson));
        _state.Text = $"{m.Name}: written to {Path.GetFileName(path)}.";
    }

    private async Task ExportEvents()
    {
        if (_open is not { Kind: MapKind.Area or MapKind.Room }) { _state.Text = "Open an area or a room first."; return; }
        var chosen = _selEvents.Select(e => e.Source).OfType<ScriptRef>().Select(r => Script(r.Id)).Where(e => e != null).ToList();
        var events = chosen.Count > 0 ? chosen : _book.Events.Where(e => e.Map == OpenMapKey).ToList();
        if (events.Count == 0) { _state.Text = "This map has no event with commands to export."; return; }
        if (await SharePath(true, "Export events", FileName(events.Count == 1 ? EventTitle(events[0]) : OpenName + " events"), "tfevents") is not { } path) return;
        File.WriteAllText(path, JsonSerializer.Serialize(new SharedMap { Kind = "events", Name = OpenName, Events = events.Select(ScriptEvent).ToList() }, kShareJson));
        _state.Text = $"{(events.Count == 1 ? "1 event" : $"{events.Count} events")} written to {Path.GetFileName(path)}.";
    }

    private async Task ImportShared()
    {
        if (_open is not { Kind: MapKind.Area or MapKind.Room }) { _state.Text = "Open the area or the room to put it on first."; return; }
        if (await SharePath(false, "Import a map or events", "", "tfmap") is not { } path) return;
        SharedMap m;
        try { m = JsonSerializer.Deserialize<SharedMap>(File.ReadAllText(path)); }
        catch (Exception) { m = null; }
        if (m == null) { _state.Text = $"{Path.GetFileName(path)} is not a map or events exported by the editor."; return; }
        _state.Text = await Import(m);
    }

    /// <summary>A shared map (or events) put on the map open; what was done (or why not).</summary>
    internal async Task<string> Import(SharedMap m)
    {
        int id = _open.Id;
        bool room = _open.Kind == MapKind.Room;
        if (m.Kind == "area" && room || m.Kind == "room" && !room) return $"\"{m.Name}\" is {(room ? "an area" : "a room")}: open {(room ? "an area" : "a room")} to put it on.";
        if (m.Kind == "area" && m.Large != MapCatalog.IsLarge(id)) return $"\"{m.Name}\" is a {(m.Large ? "large" : "small")} area: open one of that size to put it on.";
        var parts = new List<string> { "book" };
        if (m.Kind == "area") parts.AddRange(new[] { $"tiles:{id}", $"ow:{id}" });
        if (m.Kind == "room") parts.AddRange(new[] { $"ro:{id}", $"rm:{id}", "props" });
        var s = Begin($"{OpenName}: {m.Name} imported", parts);
        if (m.Kind == "area")
        {
            int h = m.Tiles.Length, w = m.Tiles[0].Length;
            var t = new int[h, w];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t[y, x] = m.Tiles[y][x];
            await Put($"tiles:{id}", t);
            await Put($"ow:{id}", new OwPart(m.Sprites ?? new[] { new List<OverworldSprite>(), new(), new() }, id < 0x80 ? m.Secrets ?? new() : new()));
        }
        else if (m.Kind == "room")
        {
            var bytes = Convert.FromHexString(m.Pieces);
            var shape = RoomShape.Decode(bytes, 0, out _);
            shape.Blocks = m.Blocks ?? new();
            shape.Torches = m.Torches ?? new();
            await Put($"ro:{id}", shape);
            await Put($"rm:{id}", new RmPart(m.RoomSprites ?? new(), m.Pots ?? new(), (m.Chests ?? new()).Select(c => c with { Room = id }).ToList()));
            if (m.Header is { Length: > 0 }) _props.SetHeader(id, Convert.FromHexString(m.Header));
        }
        int events = 0;
        foreach (var e in m.Events ?? new())
        {
            var copy = ScriptEvent(e);
            copy.Id = _book.NewEventId();
            copy.Map = OpenMapKey;
            _book.Events.Add(copy);
            events++;
        }
        End(s);
        await Refresh(s, true);
        return (m.Kind == "events" ? "" : $"{m.Name} put on {OpenName}") + (events > 0 ? $"{(m.Kind == "events" ? "" : ", ")}{(events == 1 ? "1 event" : $"{events} events")} added" : "") + " (Ctrl+Z takes it back).";
    }

    private async Task SavePicture()
    {
        if (_map.Bitmap == null || _open == null) { _state.Text = "Open a map first."; return; }
        if (await SharePath(true, "The map as a picture", FileName(OpenName), "png") is not { } path) return;
        _map.Bitmap.Save(path);
        _state.Text = $"{OpenName}: picture written to {Path.GetFileName(path)} ({_map.Bitmap.PixelSize.Width} × {_map.Bitmap.PixelSize.Height}).";
    }

    // ---- the self test's hands (--tools9)
    internal Task TestExportMap() => ExportMap();
    internal Task TestSavePicture() => SavePicture();
    internal void TestWriteInto(string dataPath) => WriteDataInto(dataPath);
    internal MapNode Find(MapKind kind, int id) => Find(Maps, kind, id);
    internal async Task<ToolListWindow> TestToolWindow(int which)
    {
        if (which == 0) await CheckMyGame(); else if (which == 1) FindOnMaps(); else await WhatIChanged();
        return which == 0 ? _checkWindow : which == 1 ? _findWindow : _changesWindow;
    }
}
