using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // References, recipes and appearance checksums only. Never image bytes or filesystem paths.
    private sealed record PortableTile(int Tile, int Look, string Appearance, int[] Types, SurfaceRecipe Recipe = null);

    private static string PixelDigest(uint[] pixels)
    {
        var bytes = new byte[pixels.Length * sizeof(uint)];
        Buffer.BlockCopy(pixels, 0, bytes, 0, bytes.Length);
        return Digest(bytes);
    }

    private static string NativeDigest(int look, int tile) => PixelDigest(
        SurfaceRecipe.LocalTile(look, tile).Concat(Enumerable.Range(0, 3).SelectMany(f => Game.Graphics.MovingPixels(look, tile, f))).ToArray());

    private void EncodePortableTiles(SelectionPacket packet)
    {
        if (packet.Tiles == null) return;
        var set = _project.Tilesets?.FirstOrDefault(s => s.Id == packet.Tileset);
        packet.Sources = GameEngine.RunFirst(() => packet.Tiles.Distinct().Where(t => t >= 0).Select(t =>
        {
            if (IsOwnClipboardTile(t))
            {
                int index = t - BookMap.OwnBase;
                if (set?.Surfaces == null || TilesetOfTile(t, packet.Tileset, out _) is { } its && its != set) return null; // Existing image sheets still require an identical local tileset.
                RequireClipboard(index < set.Surfaces.Count, "A selected surface recipe is missing.");
                var recipe = set.Surfaces[index];
                return new PortableTile(t, recipe.Look, PixelDigest(recipe.Render(SurfaceRecipe.LocalTile)),
                    new[] { set.Types?.ElementAtOrDefault(index) ?? 0 }, recipe);
            }
            int look = t >= BookMap.KeptBase ? BookMap.KeptLook(t) : packet.Look;
            int id = BookMap.GameTile(t);
            return new PortableTile(t, look, NativeDigest(look, id), _tiles.Types(id));
        }).Where(s => s != null).ToList()).GetAwaiter().GetResult();
    }

    private static void ValidatePortablePacket(SelectionPacket p)
    {
        RequireClipboard(p.Sources != null && p.Sources.Count <= SurfaceRecipe.MaxTiles);
        var tiles = p.Tiles?.ToHashSet();
        var seen = new HashSet<int>();
        foreach (var s in p.Sources)
        {
            RequireClipboard(s != null && seen.Add(s.Tile) && tiles?.Contains(s.Tile) == true &&
                s.Look is >= 0 and < 128 && s.Appearance is { Length: 64 } && s.Types != null &&
                s.Types.All(t => t is >= 0 and <= 255));
            RequireClipboard(IsOwnClipboardTile(s.Tile) ? s.Recipe is { Valid: true } && s.Types.Length == 1 :
                s.Tile >= 0 && IsClipboardTile(s.Tile) && s.Recipe == null && s.Types.Length == 4 &&
                s.Look == (s.Tile >= BookMap.KeptBase ? BookMap.KeptLook(s.Tile) : p.Look));
        }
        RequireClipboard(p.Tiles == null || p.Tiles.Where(t => t >= 0 && !IsOwnClipboardTile(t)).All(seen.Contains),
            "This selection is missing source appearance references. Copy it again.");
    }

    private void ValidatePortableTarget(SelectionPacket p, bool ours)
    {
        if (p.Tiles == null) return;
        RequireClipboard(!VanillaOnly || p.Tiles.All(NativeAuthoringTile), "This selection holds tiles that are not allowed now. Set Allowed to All tiles at the top to paste it.");
        if (p.Sources.Any(s => s.Recipe != null))
        {
            RequireClipboard(!VanillaOnly, "This selection holds mixed tiles. Set Allowed to All tiles at the top to paste it.");
            RequireClipboard(_open.Kind == MapKind.Field && (SurfaceSet == null || SurfaceSet.Surfaces != null),
                "Surface recipes need a project map with no tileset or a surface-recipe tileset. Existing image tilesets are kept intact.");
            RequireClipboard((SurfaceSet?.Surfaces.Count ?? 0) + p.Sources.Count(s => s.Recipe != null) <= SurfaceRecipe.MaxTiles,
                "The target surface tileset has no room for this selection.");
        }
        GameEngine.RunFirst(() =>
        {
            foreach (var s in p.Sources)
            {
                if (s.Recipe != null)
                    RequireClipboard(ours || PixelDigest(s.Recipe.Render(SurfaceRecipe.LocalTile)) == s.Appearance,
                        "A surface's local game sources differ. No tiles were pasted.");
                else
                {
                    int tile = BookMap.GameTile(s.Tile);
                    RequireClipboard(tile < _tiles.Count && (!VanillaOnly || NativeAuthoringTile(tile)) &&
                        (ours || _tiles.Types(tile).SequenceEqual(s.Types) && NativeDigest(s.Look, tile) == s.Appearance),
                        "A source tile's artwork or collision differs in this project. No tiles were pasted.");
                    // Special native scenes do not have ordinary overworld coordinates.
                    if (_open.Kind == MapKind.Area && _open.Id >= 128 && !UpperPainting)
                        RequireClipboard(NativeDigest(LookArea & 127, tile) == s.Appearance,
                            "This special scene cannot retain a foreign source palette. Paste into a regular overworld or project map.");
                }
            }
            return true;
        }).GetAwaiter().GetResult();
    }

    private async Task<int[,]> TakePortableTiles(SelectionPacket p, Clip clip)
    {
        var mapped = new Dictionary<int, int>();
        var surfaces = p.Sources.Where(s => s.Recipe != null).ToList();
        if (surfaces.Count > 0)
        {
            // Other maps sharing the old set keep their tile indices and appearance: a set of its own then, and only when something is missing.
            var old = SurfaceSet;
            int had = old?.Surfaces.Count ?? 0;
            var recipes = old?.Surfaces.ToList() ?? new();
            var types = Enumerable.Range(0, recipes.Count).Select(i => old.Types?.ElementAtOrDefault(i) ?? 0).ToList();
            foreach (var s in surfaces)
            {
                int index = recipes.FindIndex(r => r == s.Recipe);
                if (index < 0 || types[index] != s.Types[0]) { index = recipes.Count; recipes.Add(s.Recipe); types.Add(s.Types[0]); }
                mapped[s.Tile] = BookMap.OwnBase + index;
            }
            if (old == null || recipes.Count > had && _project.Maps.Any(m => m.Id != _open.Id && m.Tileset == old.Id))
            {
                _project.Tilesets ??= new();
                int id = _project.Tilesets.Select(s => s.Id).DefaultIfEmpty(0).Max() + 1;
                _project.Tilesets.Add(new BookTileset { Id = id, Name = "Copied surfaces · " + _open.Name, Surfaces = recipes, Types = types.ToArray() });
                _project.Map(_open.Id).Tileset = id;
            }
            else if (recipes.Count > had) { old.Surfaces = recipes; old.Types = types.ToArray(); }
            var drawn = await GameEngine.Run(() => SurfaceRecipe.RenderAll(recipes, SurfaceRecipe.LocalTile));
            for (int i = 0; i < drawn.Count; i++) _openPicture.TilePictures[BookMap.OwnBase + i] = drawn[i];
            _drawn.Remove((MapKind.Field, _open.Id));
        }
        foreach (var s in p.Sources.Where(s => s.Recipe == null))   // (the same look as the map's: its own tile, that the tools know and that follows its look)
            mapped[s.Tile] = s.Look == (LookArea & 127) || _open.Kind == MapKind.Area && !UpperPainting && _open.Id >= 128
                ? BookMap.GameTile(s.Tile) : BookMap.Keep(s.Look, BookMap.GameTile(s.Tile));
        foreach (int t in clip.Tiles.Cast<int>().Where(t => IsOwnClipboardTile(t) && !mapped.ContainsKey(t)).Distinct().ToList())
            mapped[t] = OwnOn(_project.Map(_open.Id), t, clip.Tileset);
        var native = mapped.Values.Where(t => t >= BookMap.KeptBase).ToArray();
        if (native.Length > 0) AddPictures(await GameEngine.Run(() => GameEngine.PicturesOf(native, LookArea & 127)));
        var result = (int[,])clip.Tiles.Clone();
        for (int y = 0; y < result.GetLength(0); y++) for (int x = 0; x < result.GetLength(1); x++)
            if (mapped.TryGetValue(result[y, x], out int tile)) result[y, x] = tile;
        return result;
    }
}
