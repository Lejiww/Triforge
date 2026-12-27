using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private HashSet<(int X, int Y)> _terrainCells;
    private Dictionary<int, DecorBook.TerrainMark> _terrainMarks;
    private int[,] _terrainSample;
    private string _terrainKey, _terrainId;

    private bool CanTerrain => CanPaint && !UpperPainting && !_after && !_typesView && !_mirrorView;
    private bool TerrainSampleReady => TerrainBrushRules.IsSample(_brush);

    private void BeginTerrain()
    {
        _terrainCells = new();
        _terrainSample = (int[,])_brush.Clone();
        _terrainId = TerrainBrushRules.SampleId(_terrainSample);
        string oldId = TerrainBrushRules.HasInner(_terrainSample) ? TerrainBrushRules.OuterId(_terrainSample) : _terrainId;
        _terrainKey = $"{OpenKey}/{LookArea}/{Painted.GetLength(1)}/{Painted.GetLength(0)}";
        _terrainMarks = new();
        var tiles = Painted;
        if (_decor.Terrain.TryGetValue(_terrainKey, out var saved))
            foreach (var (key, mark) in saved)
            {
                int x = key & 65535, y = key >> 16;
                if ((uint)x >= tiles.GetLength(1) || (uint)y >= tiles.GetLength(0) || tiles[y, x] != mark.Tile) continue;
                _terrainMarks.Add(key, mark);
                if (mark.Sample == _terrainId || mark.Sample == oldId) _terrainCells.Add((x,y));
            }
    }

    private void GrowTerrain(PixelPoint at)
    {
        if (_terrainCells == null) return;
        var tiles = Painted;
        var changes = TerrainBrushRules.Grow(_terrainSample, _terrainCells, at.X, at.Y, tiles.GetLength(1), tiles.GetLength(0));
        foreach (var (x, y, tile) in changes) _terrainMarks[(y << 16) | x] = new(tile, _terrainId);
        Apply(changes);
    }

    private bool TerrainChanged()
    {
        if (_terrainCells == null || _tool != PaintTool.Terrain || _terrainMarks.Count == 0) return false;
        return !_decor.Terrain.TryGetValue(_terrainKey, out var old) ||
            old.Count != _terrainMarks.Count || _terrainMarks.Any(pair => old.GetValueOrDefault(pair.Key) != pair.Value);
    }

    // The tags and tiles belong to the same undo step, after StoreTiles succeeded.
    private void FinishTerrain(Step step)
    {
        if (_terrainCells == null || _tool != PaintTool.Terrain) return;
        step.Before["decor"] = _decor.ToJson();
        _decor.Terrain[_terrainKey] = _terrainMarks;
        step.After["decor"] = _decor.ToJson();
    }

    private void ClearTerrainStroke()
    {
        _terrainCells = null;
        _terrainMarks = null;
        _terrainSample = null;
    }
}
