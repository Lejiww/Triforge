using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // The same source-aware brush serves neighbor strips and World Overview.
    private int[,] BrushForMap(int key) => BrushForMap(key,_brush,LookArea & 127,_open?.Kind == MapKind.Field ? _project.Map(_open.Id)?.Tileset ?? 0 : 0);

    private int[,] BrushForMap(int key,int[,] source,int sourceLook,int sourceSet)
    {
        if (!AllowedBrush(source)) throw new InvalidOperationException("These tiles are not allowed now. Set Allowed to All tiles at the top, or choose game tiles.");
        var field = IsFieldKey(key) ? _project.Map(key - FieldBase) : null;
        int look = field?.Look ?? key;
        var ids = source.Cast<int>().Distinct().ToDictionary(t => t, t => t);
        GameEngine.RunFirst(() =>
        {
            foreach (int t in ids.Keys.ToArray())
            {
                if (t < 0) continue;
                if (IsOwnClipboardTile(t))
                {
                    if ((ids[t] = OwnOn(field, t, sourceSet)) < 0)
                        throw new InvalidOperationException("That map does not have this tile's tileset. Open it and add the tileset above its tiles first.");
                    continue;
                }
                int from = t >= BookMap.KeptBase ? BookMap.KeptLook(t) : sourceLook & 127;
                int tile = BookMap.GameTile(t);
                if (from != (look & 127) && (field != null || key < 128)) ids[t] = BookMap.Keep(from, tile);
                else if (PixelDigest(SurfaceRecipe.LocalTile(from, tile)) == PixelDigest(SurfaceRecipe.LocalTile(look & 127, tile))) ids[t] = tile;
                else throw new InvalidOperationException("A map of the original game cannot keep the look of another area. Use a map of your own, or this area's tiles.");
            }
            return true;
        }).GetAwaiter().GetResult();
        var result = (int[,])source.Clone();
        for (int y = 0; y < result.GetLength(0); y++) for (int x = 0; x < result.GetLength(1); x++) result[y, x] = ids[result[y, x]];
        return result;
    }
}
