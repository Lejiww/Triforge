using Avalonia;
using Avalonia.Input;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void TerrainBrushTest(MainWindow w, string assets, Action<string> log)
    {
        void Check(bool ok, string name)
        {
            log($"terrain brush: {(ok ? "OK" : "FAILED")} {name}");
            if (!ok) throw new InvalidOperationException(name);
        }
        var sample = new[,] { { 2, 3, 4 }, { 5, 6, 7 }, { 8, 9, 10 } };
        var cells = new HashSet<(int X, int Y)>();
        var first = TerrainBrushRules.Grow(sample, cells, 1, 1, 20, 20);
        Check(first.Count == 9 && first.Contains((1, 1, 2)) && first.Contains((2, 2, 6)) &&
            first.Contains((3, 3, 10)), "sample corners and centre");
        var join = TerrainBrushRules.Grow(sample, cells, 4, 1, 20, 20);
        Check(join.Contains((3, 2, 6)) && join.Contains((4, 2, 6)) && join.Contains((6, 2, 7)), "old border becomes centre");
        Check(TerrainBrushRules.Grow(sample, cells, 4, 1, 20, 20).Count == 0, "repeat is idempotent");
        cells.Clear();
        Check(TerrainBrushRules.Grow(sample, cells, 19, 19, 20, 20).Count == 1, "right and bottom clipping");
        cells.Clear();
        Check(TerrainBrushRules.Grow(sample, cells, -2, -2, 20, 20).Count == 1, "left and top clipping");
        Check(!TerrainBrushRules.IsSample(new[,] { { 1, 2 }, { 3, 4 } }), "invalid sample refused");
        var extended=new[,]{{2,3,4,11,12},{5,6,7,13,14},{8,9,10,-1,-1}};
        Check(TerrainBrushRules.IsSample(extended) && TerrainBrushRules.OuterId(extended)==TerrainBrushRules.SampleId(sample),
            "extended sample retains the original outer nine tiles");
        string sig=TerrainBrushRules.SampleId(extended);
        extended[2,3]=99;extended[2,4]=98;
        Check(sig==TerrainBrushRules.SampleId(extended),"unused bottom cells do not affect identity");
        foreach(var (dx,dy,expected) in new[]{(-1,-1,11),(1,-1,12),(-1,1,13),(1,1,14)})
        {
            var turn=new HashSet<(int X,int Y)>();
            for(int y=0;y<3;y++)for(int x=0;x<3;x++)if((x,y)!=(1+dx,1+dy))turn.Add((x,y));
            Check(TerrainBrushRules.TileAt(extended,turn,1,1)==expected,$"inward corner {dx},{dy}");
            Check(TerrainBrushRules.TileAt(sample,turn,1,1)==6,"original sample keeps centre");
        }
        var lShape=new HashSet<(int X,int Y)>();
        TerrainBrushRules.Grow(extended,lShape,0,0,20,20);
        TerrainBrushRules.Grow(extended,lShape,3,0,20,20);
        var bend=TerrainBrushRules.Grow(extended,lShape,0,3,20,20);
        Check(bend.Contains((2,2,14)),"growing an L updates the inner diagonal");
        var fillCorner=TerrainBrushRules.Grow(extended,lShape,3,3,20,20);
        Check(fillCorner.Contains((2,2,6)),"filling the diagonal restores the centre");

        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area));
        w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Terrain);
        var map = w.MapGrid;
        void Drag(PixelPoint a, PixelPoint b)
        {
            map.TestPress(a, false); map.TestDrag(b); map.TestRelease(b);
            Pump(Task.Delay(60));
        }
        int[,] Copy() => (int[,])w.OpenTiles.Clone();
        bool Same(int[,] a, int[,] b) => a.Cast<int>().SequenceEqual(b.Cast<int>());
        var before = Copy();
        long n = w.JournalPosition;
        w.TestSetBrush(new[,] { { 2 } });
        Drag(new(1, 1), new(8, 1));
        Check(Same(before, Copy()) && n == w.JournalPosition, "wrong sample does not paint");
        // Paint a sample with the ordinary pencil, right-drag it back, undo just the
        // pencil placement (the picked brush survives), then use the terrain tool.
        w.SetTool(PaintTool.Pencil); w.TestSetBrush(sample);
        Drag(new(22, 22), new(22, 22));
        map.TestButton(MouseButton.Right, new(22, 22));
        map.TestMove(new(24, 24)); map.TestUp(new(24, 24));
        Pump(w.UndoStep(true));
        Check(Same(before, Copy()), "sample picked by real right-drag without modifying map");
        w.SetTool(PaintTool.Terrain);
        Drag(new(1, 1), new(8, 1));
        var after = Copy();
        Check(after[1, 1] == 2 && after[1, 5] == 3 && after[1, 10] == 4 &&
            after[2, 1] == 5 && after[2, 7] == 6 && after[2, 10] == 7 &&
            after[3, 1] == 8 && after[3, 4] == 9 && after[3, 10] == 10, "fast pointer drag has connected border");
        Check(n + 1 == w.JournalPosition && after[0, 0] == before[0, 0] && after[15, 15] == before[15, 15], "one journal step; unrelated cells untouched");
        Drag(new(11, 1), new(11, 1));
        var joined = Copy();
        Check(joined[2, 10] == 6 && joined[2, 11] == 6 && joined[2, 13] == 7, "next stroke joins earlier one");
        Pump(w.UndoStep(true)); Check(Same(after, Copy()), "undo second stroke");
        Pump(w.UndoStep(true)); Check(Same(before, Copy()), "undo first stroke");
        Pump(w.UndoStep(false)); Pump(w.UndoStep(false)); Check(Same(joined, Copy()), "redo both strokes");
        Check(w.Save(), "save terrain brush");
        var again = new MainWindow(new GameDataChoice("Test", "", assets)) { Width = 1400, Height = 860 };
        again.Show(); Pump(again.Ready);
        var opened = Find(again.Maps, MapKind.Area, 0x2c);
        again.Select(opened); Pump(again.Open(opened));
        Check(Same(joined, again.OpenTiles), "save and reopen ordinary tiles");
        again.SetLayer(EditLayer.Lower); again.SetTool(PaintTool.Terrain); again.TestSetBrush(sample);
        var reopenedMap = again.MapGrid;
        reopenedMap.TestPress(new(14, 1), false); reopenedMap.TestRelease(new(14, 1));
        Check(again.OpenTiles[2, 13] == 6 && again.OpenTiles[2, 16] == 7, "reopened terrain tags reconnect");
        again.SetLayer(EditLayer.Upper);
        Check(!again.ToolEnabled(PaintTool.Terrain), "upper layer refuses terrain tool");
        Pump(again.UndoStep(true));
        Check(Same(joined, again.OpenTiles), "undo lower terrain from upper view");
        again.Close();
    }
}
