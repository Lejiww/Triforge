using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The project's own tilesets (GD Editor 2, phase 6): a PNG of 16 x 16 tiles in free colours, each tile with its type
/// (ground, wall, water...: the game's tile attributes), kept in the project's file (<see cref="BookTileset"/>) and its
/// picture beside the game data (zelda3_tilesets/, copied there on Save). A project map that has one (its properties)
/// paints its tiles from the palette's first section; the game draws them in place of its own (TileRegistry's pictures)
/// with their types.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>The tilesets' pictures not yet beside the game data (made since the last save): where they are.</summary>
    private readonly Dictionary<int, string> _tilesetSources = new();

    /// <summary>Where a tileset's picture is now (made since the save: its PNG; else beside the game data).</summary>
    internal string TilesetFile(BookTileset ts) => _tilesetSources.TryGetValue(ts.Id, out var src) ? src
        : _data?.DataPath is { } dp && ts.Picture is { Length: > 0 } ? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dp)) ?? "", ts.Picture) : null;

    /// <summary>A tileset's tiles (RGBA 16 x 16, row after row of its picture); empty when its picture cannot be read.</summary>
    internal static List<uint[]> CutTiles(string file)
    {
        var r = new List<uint[]>();
        if (file == null || !File.Exists(file)) return r;
        uint[] px; int w, h;
        try { (px, w, h) = Png.Read(file); }
        catch (Exception) { return r; }
        for (int ty = 0; ty < h / 16; ty++)
            for (int tx = 0; tx < w / 16; tx++)
            {
                var t = new uint[256];
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        uint c = px[(ty * 16 + y) * w + tx * 16 + x];
                        t[y * 16 + x] = (c >> 24) < 128 ? 0 : c;
                    }
                r.Add(t);
            }
        return r;
    }

    /// <summary>The tileset of a project map as the editor draws it (null: none).</summary>
    private OwnTileset OwnOf(int mapId)
    {
        if (_project.Map(mapId) is not { Tileset: > 0 } m || _project.Tilesets?.FirstOrDefault(t => t.Id == m.Tileset) is not { } ts) return null;
        List<uint[]> tiles;
        if (ts.Surfaces != null)
        {
            try { tiles = GameEngine.RunFirst(() => SurfaceRecipe.RenderAll(ts.Surfaces, SurfaceRecipe.LocalTile)).GetAwaiter().GetResult(); }
            catch (Exception ex) { throw new InvalidDataException("Cannot reconstruct local surface tiles: " + ex.Message, ex); }
        }
        else tiles = CutTiles(TilesetFile(ts));
        return new OwnTileset(string.IsNullOrWhiteSpace(ts.Name) ? $"{ts.Id}" : ts.Name, tiles, ts.Types ?? new int[tiles.Count]);
    }

    /// <summary>A new tileset from a PNG (its width and height multiples of 16): its id, or -1 (not a picture of tiles).</summary>
    internal int NewTileset(string png, string name)
    {
        int count = CutTiles(png).Count;
        if (count == 0) return -1;
        _project.Tilesets ??= new();
        int id = _project.Tilesets.Count == 0 ? 1 : _project.Tilesets.Max(t => t.Id) + 1;
        _project.Tilesets.Add(new BookTileset { Id = id, Name = name, Picture = BookTileset.PictureOf(id), Types = new int[count] });
        _tilesetSources[id] = png;
        return id;
    }

    /// <summary>A tileset's tile given a type (the game's tile attribute).</summary>
    internal void SetTilesetType(int id, int tile, int type)
    {
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == id) is not { } ts || tile < 0 || ts.Types == null || tile >= ts.Types.Length || ts.Types[tile] == type) return;
        ts.Types[tile] = type;
        TilesetsChanged();
    }

    internal void RenameTileset(int id, string name)
    {
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == id) is not { } ts || ts.Name == name || string.IsNullOrWhiteSpace(name)) return;
        ts.Name = name.Trim();
        TilesetsChanged();
    }

    /// <summary>A tileset taken away (the maps that had it: none; their own tiles show their ground).</summary>
    internal void RemoveTileset(int id)
    {
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == id) is not { } ts) return;
        SyncWorldTiles();
        _project.Tilesets.Remove(ts);
        if (_project.Tilesets.Count == 0) _project.Tilesets = null;
        foreach (var m in _project.Maps.Where(m => m.Tileset == id)) m.Tileset = 0;
        TilesetsChanged();
    }

    /// <summary>The maps with a tileset drawn again (its tiles, types or name changed).</summary>
    private void TilesetsChanged()
    {
        foreach (var m in _project.Maps.Where(m => m.Tileset > 0)) { _drawn.Remove((MapKind.Field, m.Id)); _thumbs.Remove((MapKind.Field, m.Id)); }
        if (_open?.Kind == MapKind.Field && _project.Map(_open.Id)?.Tileset > 0) _ = Redraw();
    }

    /// <summary>The tilesets' pictures written beside the game data (those no longer used taken away).</summary>
    private void WriteTilesets(string dataPath)
    {
        string dir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dataPath)) ?? "", BookTileset.Folder);
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ts in _project.Tilesets ?? new())
        {
            // Generated surfaces are reconstructed on demand by both the editor and game.
            if (ts.Surfaces != null) continue;
            string to = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dataPath)) ?? "", ts.Picture);
            keep.Add(Path.GetFileName(to));
            if (_tilesetSources.TryGetValue(ts.Id, out var src) && File.Exists(src) && !string.Equals(Path.GetFullPath(src), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(dir);
                File.Copy(src, to, true);
            }
        }
        if (Directory.Exists(dir))
        {
            foreach (var f in Directory.GetFiles(dir)) if (!keep.Contains(Path.GetFileName(f))) File.Delete(f);
            if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
        }
    }
}
