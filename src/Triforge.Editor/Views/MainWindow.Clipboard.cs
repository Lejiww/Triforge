using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// OS clipboard selections contain references and editable values only, never pictures or asset bytes.
/// Untrusted input is bounded and checked before a journal step is opened. No local-clip fallback.
/// </summary>
public sealed partial class MainWindow
{
    internal static readonly DataFormat<string> SelectionFormat = DataFormat.CreateStringApplicationFormat("Triforge.MapSelection");
    private const int ClipboardVersion = 2, MaxClipboardText = 4 * 1024 * 1024, MaxClipboardCells = 512 * 512;
    private static readonly JsonSerializerOptions ClipboardJson = new()
    {
        MaxDepth = 32, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private sealed class SelectionPacket
    {
        public string Format { get; set; } = "Triforge.MapSelection";
        public int Version { get; set; } = ClipboardVersion;
        public string Project { get; set; }
        public string Game { get; set; }
        public string References { get; set; }
        public string TilesetReference { get; set; }
        public string From { get; set; }
        public bool Room { get; set; }
        public string RoomArt { get; set; }
        public bool Upper { get; set; }
        public int Look { get; set; }
        public int Tileset { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int TileX { get; set; }
        public int TileY { get; set; }
        public int[] Tiles { get; set; }
        public List<PortableTile> Sources { get; set; } = new();
        public List<ClipboardEvent> Events { get; set; } = new();
        public List<ClipboardObject> Objects { get; set; } = new();
        public List<ClipboardPlace> Places { get; set; } = new();
        public List<ClipboardDoor> Doors { get; set; } = new();
    }

    private sealed record ClipboardEvent(string Type, EventKind Kind, int X, int Y, string Value);
    private sealed record ClipboardObject(byte B0, byte B1, byte B2, RmChest Chest, RmSecret Pot, int Layer, int X, int Y, string Look = null);
    private sealed record ClipboardPlace(bool Torch, ushort Place, int X, int Y);
    private sealed record ClipboardDoor(int Layer, byte Lo, byte Type, string Look = null);

    // Tests inject the transport, not the parser, validation, commands or journal. Production uses Avalonia's OS clipboard.
    internal Func<string, Task> TestClipboardWrite;
    internal Func<Task<string>> TestClipboardRead;
    internal Action TestClipboardBeforeStore;
    internal void TestClipboardChooseEvent(MapEvent e) => ChooseOnly(e);
    internal Task ClipboardCommand { get; private set; } = Task.CompletedTask;
    private bool _clipboardBusy, _clipboardApplying;
    private string _clipboardWritten;   // what this window copied last: pasted here again, nothing to compare
    private static bool ClipboardCarries(object source) => source switch
    {
        OverworldSprite or OverworldSecret or OverworldDoor => true,
        ScriptEvent _ => true,
        RmSprite s => !s.IsKeyDrop,
        _ => false,
    };
    internal string ClipboardStatus => _state.Text;

    private void CopyToClipboard() => QueueSelectionCopy(cut: false);
    private void CutToClipboard() => QueueSelectionCopy(cut: true);
    private void QueueSelectionCopy(bool cut)
    {
        int request = _request; var layer = _layer; long position = Position;
        var tiles = _selTiles; var events = _selEvents.ToArray(); var items = _selItems.ToArray();
        ClipboardCommand = QueueClipboard(async () =>
        {
            if (request != _request || layer != _layer || position != Position || tiles != _selTiles ||
                !events.SequenceEqual(_selEvents) || !items.SequenceEqual(_selItems))
            { _state.Text = "The selection changed while waiting for the clipboard. Choose Copy or Cut again."; return; }
            await CopySelectionToClipboard(cut);
        });
    }
    private void PasteFromClipboard(PixelPoint at)
    {
        int request = _request; var layer = _layer;
        ClipboardCommand = QueueClipboard(async () =>
        {
            if (request != _request || layer != _layer) { _state.Text = "The target changed. Paste again on the intended map."; return; }
            await PasteSelectionFromClipboard(at);
        });
    }

    private async Task QueueClipboard(Func<Task> action)
    {
        await ClipboardCommand;
        await action();
    }

    private bool ClipboardReady()
    {
        if (_clipboardBusy || _gate.CurrentCount == 0 || PaintingOnMap || _painting || _committingPaint)
        { _state.Text = "Finish the current edit before using the clipboard."; return false; }
        if (_open == null || _openPicture == null || _clipboardBaseGame == null || _worldBroken || _bookBroken || _databaseBroken || _placesBroken)
        { _state.Text = "Open an editable map with readable project data first."; return false; }
        if (_after || _typesView || _mirrorView)
        { _state.Text = "Switch to the normal map view to copy or paste a selection."; return false; }
        return true;
    }

    internal async Task<bool> CopySelectionToClipboard(bool cut = false)
    {
        if (!ClipboardReady()) return false;
        _clipboardBusy = true;
        try
        {
            // Freeze the selection before the asynchronous OS write. A later selection must never be deleted by Cut.
            int request = _request; long position = Position;
            var evs = _selEvents.ToArray(); var items = _selItems.ToArray(); var tiles = _selTiles;
            bool upper = UpperPainting;
            bool piece = KitSelected() != null;
            if (cut && !piece && tiles is { } region && KitIntersect(region))
            { _state.Text = "A stretchable piece is cut as a whole: click it first. Or turn it into plain tiles."; return false; }
            if (!CopySelection()) return false;
            // what has no copy (the way out of a map, a mark of the game): the rest is copied, and it is said; nothing of it is cut
            string left = string.Join(", ", evs.Where(e => e.Source == null).Select(e => e.Kind).Concat(_clip.Events.Where(e => !ClipboardCarries(e.Source)).Select(e => e.Kind))
                .Distinct().Select(k => kEventLook[k].Name.ToLowerInvariant()));
            RequireClipboard(!cut || left == "", $"This has no copy: {left}. Take it out of the selection to cut the rest.");
            _clip.Events.RemoveAll(e => !ClipboardCarries(e.Source));
            RequireClipboard(_clip.Tiles != null || _clip.Events.Count + _clip.Objects.Count + _clip.Places.Count + _clip.Doors.Count > 0, $"This has no copy: {left}.");
            var packet = EncodeSelection(_clip, upper);
            string json = JsonSerializer.Serialize(packet, ClipboardJson);
            DecodeSelection(json); // the same structural limits apply to outgoing selections
            if (TestClipboardWrite != null) await TestClipboardWrite(json);
            else
            {
                var clipboard = Clipboard ?? throw new InvalidOperationException("The system clipboard is unavailable.");
                await clipboard.SetValueAsync(SelectionFormat, json);
                await clipboard.FlushAsync();
            }
            _clipboardWritten = json;
            if (cut)
            {
                if (request != _request || position != Position || upper != UpperPainting || tiles != _selTiles ||
                    !evs.SequenceEqual(_selEvents) || !items.SequenceEqual(_selItems) || _gate.CurrentCount == 0 || PaintingOnMap || _painting)
                { _state.Text = "Copied to the clipboard; Cut was cancelled because the selection or map changed."; return true; }
                _clipboardApplying = true; IsEnabled = false;
                if (piece) RemoveKit(false); else await CutClipboardSelection(upper);
                _state.Text = "Cut to the system clipboard. Undo restores the selection.";
            }
            else _state.Text = "Copied to the system clipboard with source appearances. Ctrl+V in another editor; images stay in your local game data." + (left == "" ? "" : $" (not copied: {left})");
            return true;
        }
        catch (Exception e)
        { _state.Text = "Could not copy the selection: " + e.Message; return false; }
        finally { if (_clipboardApplying) IsEnabled = true; _clipboardApplying = false; _clipboardBusy = false; }
    }

    private async Task CutClipboardSelection(bool upper)
    {
        await _gate.WaitAsync();
        Step step = null;
        try
        {
            step = Begin("Cut " + SelectionName(), upper ? new[] { AuthoredUpperPart } : ChoiceParts());
            if (_selTiles is { } t)
            {
                var cells = Enumerable.Range(0, t.Width * t.Height).Select(i => new PixelPoint(t.X + i % t.Width, t.Y + i / t.Width));
                if (upper) ApplyAuthoredUpper(cells.Select(p => (p.X, p.Y, -1)));
                else { EraseTiles(cells); TestClipboardBeforeStore?.Invoke(); StoreTiles(OpenKey, _work[OpenKey]); }
            }
            foreach (var ev in _selEvents.ToList()) DeleteNow(ev);
            if (InRoomObjects && _selItems.Count > 0)
            {
                var items = _selItems.ToList();
                await RoomChangeNow(w => DeleteItems(w, items), failOnReject: true);
            }
            ClearSelection();
            await RefreshEvents(true);
            if (InRoomObjects) await RefreshItems();
            End(step);
            step = null;
        }
        catch
        {
            if (step != null) { await Revert(step); await RefreshEvents(true); if (InRoomObjects) await RefreshItems(); }
            throw;
        }
        finally { _gate.Release(); }
    }

    internal async Task PasteSelectionFromClipboard(PixelPoint at)
    {
        if (!ClipboardReady()) return;
        _clipboardBusy = true;
        try
        {
            int request = _request; bool upper = UpperPainting; var layer = _layer;
            string json = TestClipboardRead != null ? await TestClipboardRead() :
                await (Clipboard ?? throw new InvalidOperationException("The system clipboard is unavailable.")).TryGetValueAsync(SelectionFormat);
            var (packet, clip) = DecodeSelection(json);
            if (request != _request || upper != UpperPainting || layer != _layer)
                throw new InvalidOperationException("The target map or layer changed. Paste again on the intended map.");
            _clipboardApplying = true; IsEnabled = false;
            if (_gate.CurrentCount == 0 || PaintingOnMap || _painting)
                throw new InvalidOperationException("Finish the current edit, then paste again.");
            await PasteClip(clip, at, "Paste ", packet, ours: json == _clipboardWritten && packet.Project == ClipboardProject);
        }
        catch (Exception e) { _state.Text = "Cannot paste: " + e.Message; }
        finally { if (_clipboardApplying) IsEnabled = true; _clipboardApplying = false; _clipboardBusy = false; }
    }

    private static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static string Digest(string text) => Digest(Encoding.UTF8.GetBytes(text));
    private string ClipboardProject => Digest(OperatingSystem.IsWindows() ? Path.GetFullPath(_data.DataPath).ToUpperInvariant() : Path.GetFullPath(_data.DataPath));

    // Deliberately conservative: independently changed game data, tile definitions or appearances are not interchangeable.
    private string _clipboardBaseGame;
    private void InitializeClipboardIdentity()
    {
        try
        {
            string FileIdentity(string path) => File.Exists(path) ? Digest(File.ReadAllBytes(path)) : "absent";
            _clipboardBaseGame = Digest(Digest(_file.Bytes()) + FileIdentity(Path.ChangeExtension(_data.DataPath, ".tables")) +
                FileIdentity(Path.Combine(DataFolder, GameDatabase.FileName)));
        }
        catch (IOException) { _clipboardBaseGame = null; }
        catch (UnauthorizedAccessException) { _clipboardBaseGame = null; }
    }
    private string ClipboardGame()
    {
        var tiles = _tiles.Snapshot();
        return Digest(_clipboardBaseGame + JsonSerializer.Serialize(tiles.Squares) + Digest(tiles.Types) +
            JsonSerializer.Serialize(_props.Snapshot(), new JsonSerializerOptions { IncludeFields = true }) + JsonSerializer.Serialize(DbCapture()));
    }

    private string ClipboardReferences() => Digest(JsonSerializer.Serialize(new
    {
        _book.Switches, _book.Variables, _book.Common, _book.Gates,
        Maps = _project.Maps.Select(m => new { m.Id, m.Name, m.Width, m.Height, m.Tileset }),
        Rooms = _places.Rooms.Select(r => r.Id),
        Tables = _tables.Snapshot(),
    }, new JsonSerializerOptions { IncludeFields = true }));

    private string ClipboardTileset(int id)
    {
        var ts = _project.Tilesets?.FirstOrDefault(t => t.Id == id);
        if (ts == null) throw new InvalidOperationException("The selection's project tileset is missing.");
        string art = "";
        if (ts.Surfaces == null)
        {
            string file = TilesetFile(ts);
            if (file == null || !File.Exists(file)) throw new InvalidOperationException("The selection's project tileset cannot be read.");
            art = Digest(File.ReadAllBytes(file)); // digest only; never place image bytes or a path on the clipboard
        }
        return Digest(JsonSerializer.Serialize(ts) + art);
    }

    // of the map's main tileset, and of those beside it that the tiles are of
    private string ClipboardTilesets(int[] tiles, int main)
    {
        var added = tiles.Where(IsOwnClipboardTile).Distinct().Select(t => TilesetOfTile(t, main, out _)).Where(s => s != null && s.Id != main).Distinct().OrderBy(s => s.Id).ToList();
        return added.Count == 0 ? ClipboardTileset(main) : Digest((main > 0 ? ClipboardTileset(main) : "") + string.Join("", added.Select(s => ClipboardTileset(s.Id))));
    }

    private SelectionPacket EncodeSelection(Clip clip, bool upper)
    {
        string EncodeLook(TileLook look)
        {
            if (look == null) return null;
            string value = look.ToString();
            RequireClipboard(TileLook.TryParse(value, out var parsed) && parsed == look,
                "This room appearance contains custom colors or images that cannot be carried as local source references.");
            return value;
        }
        var p = new SelectionPacket
        {
            Project = ClipboardProject, Game = ClipboardGame(), From = clip.From, Room = clip.FromRoom,
            RoomArt = EncodeLook(clip.RoomArt),
            Upper = upper, Look = clip.Look, Tileset = clip.Tileset, TileX = clip.TilesAt.X, TileY = clip.TilesAt.Y,
            Width = clip.Tiles?.GetLength(1) ?? 0, Height = clip.Tiles?.GetLength(0) ?? 0,
            Tiles = clip.Tiles?.Cast<int>().ToArray(),
        };
        if (p.Tiles?.Any(IsOwnClipboardTile) == true) p.TilesetReference = ClipboardTilesets(p.Tiles, p.Tileset);
        EncodePortableTiles(p);
        foreach (var (source, kind, x, y) in clip.Events)
        {
            string type = source switch
            {
                OverworldSprite => "area-sprite", RmSprite => "room-sprite", OverworldSecret => "secret",
                OverworldDoor => "entrance", ScriptEvent _ => "script",
                _ => throw new InvalidOperationException("This selection includes an event that cannot be copied. Choose tiles, sprites, secrets, entrances or scripted events."),
            };
            p.Events.Add(new(type, kind, x, y, JsonSerializer.Serialize(source, source.GetType(), ClipboardJson)));
        }
        foreach (var (o, chest, pot, layer, x, y) in clip.Objects) p.Objects.Add(new(o.B0, o.B1, o.B2, chest, pot, layer, x, y, EncodeLook(o.Look)));
        foreach (var (torch, place, x, y) in clip.Places) p.Places.Add(new(torch, place, x, y));
        foreach (var (layer, door) in clip.Doors) p.Doors.Add(new(layer, door.Lo, door.Type, EncodeLook(door.Look)));
        if (p.Events.Count > 0 || p.Objects.Count > 0 || p.Places.Count > 0 || p.Doors.Count > 0)
            p.References = ClipboardReferences(); // project-local event IDs, item IDs, variants, links and scripts stay local
        return p;
    }

    private static bool IsOwnClipboardTile(int tile) => tile is >= BookMap.OwnBase and < BookMap.KeptBase;
    private static bool IsClipboardTile(int tile) => tile == -1 || tile is >= 0 and < OverworldTiles.MaxTiles ||
        tile is >= BookMap.OwnBase and < BookMap.OwnBase + 65535 ||
        tile >= BookMap.KeptBase && tile <= BookMap.Keep(127, OverworldTiles.MaxTiles - 1) && BookMap.GameTile(tile) < OverworldTiles.MaxTiles;
    private static void RequireClipboard(bool condition, string message = "The clipboard selection is malformed or too large.")
    { if (!condition) throw new InvalidDataException(message); }

    private static void RejectDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                RequireClipboard(names.Add(property.Name));
                RejectDuplicateProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var child in element.EnumerateArray()) RejectDuplicateProperties(child);
    }

    private static (SelectionPacket Packet, Clip Clip) DecodeSelection(string json)
    {
        RequireClipboard(!string.IsNullOrEmpty(json), "The system clipboard does not contain a Triforge map selection. Copy a selection in the editor first.");
        RequireClipboard(json.Length <= MaxClipboardText && Encoding.UTF8.GetByteCount(json) <= MaxClipboardText);
        SelectionPacket p;
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32 });
            RequireClipboard(document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("Format", out _) && document.RootElement.TryGetProperty("Version", out _));
            RejectDuplicateProperties(document.RootElement);
            p = JsonSerializer.Deserialize<SelectionPacket>(json, ClipboardJson);
        }
        catch (JsonException) { throw new InvalidDataException("The clipboard selection is malformed or uses unsupported fields."); }
        RequireClipboard(p != null && p.Format == "Triforge.MapSelection");
        RequireClipboard(p.Version == ClipboardVersion, "This selection uses a different clipboard version. Copy it with the same editor version.");
        RequireClipboard(p.From is { Length: <= 256 } && p.Project?.Length == 64 && p.Game?.Length == 64 && p.Look is >= 0 and < 128 && p.Tileset >= 0);
        RequireClipboard(p.Events != null && p.Objects != null && p.Places != null && p.Doors != null);
        ValidatePortablePacket(p);
        RequireClipboard((long)p.Events.Count + p.Objects.Count + p.Places.Count + p.Doors.Count <= 4096);
        bool things = p.Events.Count + p.Objects.Count + p.Places.Count + p.Doors.Count > 0;
        RequireClipboard(p.Tiles != null || things, "The clipboard selection is empty.");
        RequireClipboard(!things || p.References?.Length == 64);
        RequireClipboard(!p.Upper || !things);
        TileLook ReadLook(string value)
        {
            if (value == null) return null;
            RequireClipboard(value.Length <= 256 && TileLook.TryParse(value, out _), "The selection has an invalid source room appearance.");
            return TileLook.Parse(value);
        }
        var clip = new Clip { From = p.From, FromRoom = p.Room, RoomArt = ReadLook(p.RoomArt), Look = p.Look, Tileset = p.Tileset, TilesAt = new(p.TileX, p.TileY) };
        bool Offset(int x, int y) => x is >= -1 and <= 1024 && y is >= -1 and <= 1024;
        if (p.Tiles != null)
        {
            RequireClipboard(!p.Room && p.Width is > 0 and <= 512 && p.Height is > 0 and <= 512 &&
                (long)p.Width * p.Height <= MaxClipboardCells && p.Tiles.Length == (long)p.Width * p.Height &&
                p.TileX is >= 0 and <= 1024 && p.TileY is >= 0 and <= 1024 && p.Tiles.All(IsClipboardTile));
            RequireClipboard(p.Upper || p.Tiles.All(t => t >= 0));
            RequireClipboard(!p.Tiles.Any(IsOwnClipboardTile) || (p.Tileset > 0 || p.Tiles.Where(IsOwnClipboardTile).All(t => t - BookMap.OwnBase >= BookTileset.FirstAdded)) && p.TilesetReference?.Length == 64);
            clip.Tiles = new int[p.Height, p.Width];
            for (int y = 0; y < p.Height; y++) for (int x = 0; x < p.Width; x++) clip.Tiles[y, x] = p.Tiles[y * p.Width + x];
        }
        foreach (var e in p.Events)
        {
            RequireClipboard(e != null && Offset(e.X, e.Y) && e.Value is { Length: > 0 and <= 1024 * 1024 });
            using (var eventDocument = JsonDocument.Parse(e.Value, new JsonDocumentOptions { MaxDepth = 32 }))
                RejectDuplicateProperties(eventDocument.RootElement);
            object source = e.Type switch
            {
                "area-sprite" when e.Kind == EventKind.Sprite => JsonSerializer.Deserialize<OverworldSprite>(e.Value, ClipboardJson),
                "room-sprite" when e.Kind == EventKind.Sprite => JsonSerializer.Deserialize<RmSprite>(e.Value, ClipboardJson),
                "secret" when e.Kind == EventKind.Secret => JsonSerializer.Deserialize<OverworldSecret>(e.Value, ClipboardJson),
                "entrance" when e.Kind is EventKind.Entrance or EventKind.Hole => JsonSerializer.Deserialize<OverworldDoor>(e.Value, ClipboardJson),
                "script" when e.Kind == EventKind.Script => JsonSerializer.Deserialize<ScriptEvent>(e.Value, ClipboardJson),
                _ => throw new InvalidDataException("This selection contains an unsupported event type."),
            };
            RequireClipboard(source != null);
            if (source is OverworldSprite s) RequireClipboard(s.Type is >= 0 and <= 255 && s.Variant >= 0);
            if (source is RmSprite rs) RequireClipboard(!rs.IsKeyDrop && rs.Variant >= 0);
            if (source is OverworldSecret secret) RequireClipboard((int)secret.What is >= 0 and <= 255);
            if (source is OverworldDoor door) RequireClipboard(door.Entrance is >= 0 and <= 255);
            if (source is ScriptEvent script)
                RequireClipboard(script.Name is { Length: <= 256 } && script.Pages is { Count: > 0 and <= 100 } && script.Pages.All(page => page != null &&
                    Enum.IsDefined(page.Trigger) && Enum.IsDefined(page.Move) && Enum.IsDefined(page.Priority) &&
                    page.Commands is { Count: <= 4096 } && page.Commands.All(c => c != null && c.N != null && c.Op != null && c.T != null)));
            clip.Events.Add((source, e.Kind, e.X, e.Y));
        }
        foreach (var o in p.Objects)
        {
            RequireClipboard(o != null && p.Room && o.Layer is >= 0 and < 3 && Offset(o.X, o.Y));
            RequireClipboard(!(o.B0 == 255 && o.B1 == 255)); // the room format's terminator is not an object
            RequireClipboard(o.Chest == null || o.Chest.Item is >= 0 and <= 255);
            clip.Objects.Add((RoomObject.FromStored(o.B0, o.B1, o.B2) with { Look = ReadLook(o.Look) }, o.Chest, o.Pot, o.Layer, o.X, o.Y));
        }
        foreach (var place in p.Places)
        {
            RequireClipboard(place != null && p.Room && Offset(place.X, place.Y));
            clip.Places.Add((place.Torch, place.Place, place.X, place.Y));
        }
        foreach (var door in p.Doors)
        {
            RequireClipboard(door != null && p.Room && door.Layer is >= 0 and < 3 && (door.Lo >> 4) <= 11);
            clip.Doors.Add((door.Layer, RoomDoor.FromStored(door.Lo, door.Type) with { Look = ReadLook(door.Look) }));
        }
        return (p, clip);
    }

    // ours: copied by this very window; what was changed in it since (a map made, a switch named) is no reason to refuse
    private void ValidateClipboardTarget(SelectionPacket p, Clip clip, PixelPoint at, bool ours)
    {
        RequireClipboard(_open != null && !_after && !_typesView && !_mirrorView, "Open the target map in its normal view first.");
        ValidatePortableTarget(p, ours);
        if (p.References != null && !ours)
        {
            RequireClipboard(p.Game == ClipboardGame(), "The game data or tile definitions differ between these windows. Use matching saved game data for events and room pieces.");
            RequireClipboard(p.Project == ClipboardProject && p.References == ClipboardReferences(),
                "Events and room pieces refer to this project's links, scripts and items. Paste into the same project with matching reference data.");
        }
        if (p.Tiles != null)
        {
            RequireClipboard(CanMoveTiles && !EventsOn && p.Upper == UpperPainting,
                p.Upper ? "Choose the target map's upper tile layer." : "Choose the target map's lower tile layer.");
            var tiles = Painted;
            RequireClipboard(at.X >= 0 && at.Y >= 0 && (long)at.X + p.TileX + p.Width <= tiles.GetLength(1) &&
                (long)at.Y + p.TileY + p.Height <= tiles.GetLength(0), "The whole tile selection must fit on the target map. Paste farther from the edge.");
            foreach (int t in p.Tiles.Where(t => t >= 0 && !IsOwnClipboardTile(t)))
                RequireClipboard(BookMap.GameTile(t) < _tiles.Count, "A referenced game tile is missing in this window.");
            if (p.Tiles.Any(t => IsOwnClipboardTile(t) && !p.Sources.Any(s => s.Tile == t)))
            {
                RequireClipboard(_open.Kind == MapKind.Field, "Tiles of your own tilesets can only be pasted on your own maps.");
                RequireClipboard(ours || p.Game == ClipboardGame() && p.Project == ClipboardProject && p.TilesetReference == ClipboardTilesets(p.Tiles, p.Tileset),
                    "Project tiles require the same project and an unchanged matching tileset. Tile numbers alone are not interchangeable.");
                var missing = TilesetsMissing(_project.Map(_open.Id), p.Tiles.Where(t => !p.Sources.Any(s => s.Tile == t)), p.Tileset);
                RequireClipboard(!missing.Contains(null), "A referenced project tile is missing from this tileset.");
                RequireClipboard(missing.All(IsPicked), "These tiles were made by the brushes of their map (blended ground): they stay with it. Copy tiles of the game or of a tileset.");
            }
        }
        bool room = InRoomObjects, area = _open.Kind == MapKind.Area;
        int width = room ? 32 : _map.Columns, height = room ? 32 : _map.Rows;
        var ec = room ? new PixelPoint(at.X / 2, at.Y / 2) : at;
        foreach (var (source, _, x, y) in clip.Events)
        {
            RequireClipboard(ec.X + (long)x >= 0 && ec.Y + (long)y >= 0 && ec.X + (long)x < width && ec.Y + (long)y < height,
                "The whole event selection must fit on the target map.");
            bool fits = source switch
            {
                OverworldSprite or RmSprite => room || area && _open.Id < 0x90,
                OverworldSecret s => area && _open.Id < 0x80 || _open.Kind == MapKind.Field && (int)s.What < 0x80,
                OverworldDoor => area && ec.X + x >= 1 && ec.Y + y >= 1,
                ScriptEvent _ => true, _ => false,
            };
            RequireClipboard(fits, "An event in this selection is incompatible with the target map. Nothing was pasted.");
        }
        RequireClipboard(room || clip.Objects.Count + clip.Places.Count + clip.Doors.Count == 0, "Room pieces can only be pasted into a room.");
        foreach (var (o, _, _, layer, x, y) in clip.Objects)
            RequireClipboard(!_layerLocked[layer] && !_layerHidden[layer] && at.X + (long)x >= 0 && at.Y + (long)y >= 0 &&
                at.X + (long)x <= RoomObjectBytes.MaxX(RoomObjectBytes.Family(o)) && at.Y + (long)y <= 63,
                "A room piece's origin would leave the room or enter a hidden/locked layer.");
        foreach (var (_, _, x, y) in clip.Places)
            RequireClipboard(at.X + (long)x >= 0 && at.Y + (long)y >= 0 && at.X + (long)x <= 62 && at.Y + (long)y <= 62,
                "The whole block/torch selection must fit inside the room.");
        foreach (var (layer, _) in clip.Doors)
            RequireClipboard(!_layerLocked[layer] && !_layerHidden[layer], "A door's layer is hidden or locked.");
    }
}
