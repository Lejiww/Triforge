using Avalonia;
using Avalonia.Input;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void TerrainBrushDemo(MainWindow w,string folder,Action<string> log)
    {
        int id=w.MakeField("Terrain brush demonstration",0,30,30,44);
        var node=Find(w.Maps,MapKind.Field,id);w.Select(node);Pump(w.Open(node));
        w.SetLayer(EditLayer.Lower);w.SetTool(PaintTool.Pencil);w.SetZoom(2);
        var sample=new[,]{{158,159,380},{169,198,377},{173,165,172}};
        w.TestSetBrush(sample);
        var map=w.MapGrid;
        void Drag(PixelPoint a,PixelPoint b){map.TestPress(a,false);map.TestDrag(b);map.TestRelease(b);Pump(Task.Delay(80));}
        // The ordinary user workflow: stamp a sample; pick it back from the map.
        Drag(new(1,1),new(1,1));
        map.TestButton(MouseButton.Right,new(1,1));map.TestMove(new(3,3));map.TestUp(new(3,3));
        Pump(w.UndoStep(true));w.SetTool(PaintTool.Terrain);
        w.TestKey(Avalonia.Input.Key.F);Pump(Task.Delay(80));
        Drag(new(5,5),new(20,5));
        Snap(w,Path.Combine(folder,"Terrain-Brush-Actual-Straight.png"));
        Drag(new(5,5),new(5,20));
        Snap(w,Path.Combine(folder,"Terrain-Brush-Actual-Inward-Corner.png"));
        log($"Merged 3x3 brush inside corner: tile {w.OpenTiles[7,7]} (centre {sample[1,1]})");
        if(w.OpenTiles[7,7]!=198)throw new InvalidOperationException("Original 3 x 3 behavior changed.");
        var extended=new[,]{{158,159,380,163,511},{169,198,377,452,164},{173,165,172,52,52}};
        // Pick the extended sample with the normal right-drag gesture, rather than
        // introducing a dialog or changing the brush's footprint.
        long before=w.JournalPosition;
        w.SetTool(PaintTool.Pencil);w.TestSetBrush(extended);
        Drag(new(23,23),new(23,23));
        Snap(w,Path.Combine(folder,"Terrain-Brush-Extended-Sample.png"));
        map.TestButton(MouseButton.Right,new(23,23));map.TestMove(new(27,25));map.TestUp(new(27,25));
        Pump(w.UndoStep(true));w.SetTool(PaintTool.Terrain);
        // The extended sample upgrades a previously painted corner in place.
        Drag(new(5,5),new(5,5));
        if(w.OpenTiles[7,7]!=164 || w.JournalPosition!=before+1)throw new InvalidOperationException("Inward corner repair or journal failed.");
        log("Extended brush: actual inward corner corrected with original tile 164 in one stroke.");
        map.TestMove(new(25,25));Pump(Task.Delay(80));
        Snap(w,Path.Combine(folder,"Terrain-Brush-Refined-Inward-Corner.png"));
        Pump(w.UndoStep(true));
        if(w.OpenTiles[7,7]!=198)throw new InvalidOperationException("Undo refinement failed.");
        Pump(w.UndoStep(false));
        if(w.OpenTiles[7,7]!=164)throw new InvalidOperationException("Redo refinement failed.");
        log("Extended brush: undo and redo restore the correct inward corner.");

    }
}
