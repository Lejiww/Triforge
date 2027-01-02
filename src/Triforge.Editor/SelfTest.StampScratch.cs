using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void StampScratchTest(MainWindow w,string folder,Action<string> log)
    {
        int checks=0;
        void Check(bool okay,string label){log(($"{(okay?"PASS":"FAIL")} stamp scratch: {label}"));if(!okay)throw new InvalidOperationException(label);checks++;}
        void Done(Task task){Pump(task);if(!task.IsCompletedSuccessfully)throw new Exception("Command incomplete",task.Exception);}
        void Open(int id){Done(w.Open(Find(w.Maps,MapKind.Area,id)));w.SetLayer(EditLayer.Lower);w.SetTool(PaintTool.Pencil);Pump(Task.Delay(50));}
        void Click(string name){var b=w.GetVisualDescendants().OfType<Button>().First(t=>t.Name==name&&t.IsEffectivelyVisible);b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Done(w.ScratchAction);Pump(Task.Delay(30));}
        bool Same(int[,] a,int[,] b)=>a.Cast<int>().SequenceEqual(b.Cast<int>());
        Open(0x2c);
        var source=(int[,])w.OpenTiles.Clone();int journal=w.JournalAt;
        var toggle=w.StampScratchToggle();if(toggle.IsChecked!=true){toggle.IsChecked=true;toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}Pump(Task.Delay(50));
        Check(w.CreateStampScratch().IsEffectivelyVisible,"scratch canvas toggles in stamp mode");
        var right=w.GetVisualDescendants().OfType<DockPanel>().Single(t=>t.Name=="StampScratchRightDock");
        var bottom=w.GetVisualDescendants().OfType<Border>().Single(t=>t.Name=="StampBottomDock");
        var scratchAt=right.TranslatePoint(default,w);var bottomAt=bottom.TranslatePoint(default,w);
        Check(right.IsEffectivelyVisible&&right.TranslatePoint(default,w)?.X>w.Width/2&&scratchAt.HasValue&&bottomAt.HasValue&&scratchAt.Value.Y+right.Bounds.Height<=bottomAt.Value.Y+2&&bottom.Bounds.Width>w.Width*.9,"scratch occupies the right-hand body while assets retain the full bottom width");

        var brush=source.Cast<int>().Distinct().Where(t=>t>=0).Take(2).ToArray();w.TestSetBrush(new[,]{{brush[0],brush[1]}});w.SetTool(PaintTool.Pencil);
        var board=w.ScratchBoard;board.TestPress(new(2,2),false);board.TestRelease(new(2,2));
        Check(BookMap.GameTile(w.ScratchSnapshot[2,2])==brush[0]&&BookMap.GameTile(w.ScratchSnapshot[2,3])==brush[1],"scratch paints the active brush without changing map tiles");
        Check(Same(source,w.OpenTiles)&&w.JournalAt==journal,"scratch painting leaves map and undo journal untouched");
        Click("ScratchUndo");Check(w.ScratchSnapshot.Cast<int>().All(v=>v<0),"scratch undo restores blank board");
        Click("ScratchRedo");Check(BookMap.GameTile(w.ScratchSnapshot[2,2])==brush[0],"scratch redo restores brush");
        string clip=null;w.TestClipboardRead=()=>Task.FromResult(clip);w.TestClipboardWrite=value=>{clip=value;return Task.CompletedTask;};
        w.SetTool(PaintTool.Select);w.TestChooseTiles(new PixelRect(4,4,2,2));Done(w.CopySelectionToClipboard());
        Check(!string.IsNullOrEmpty(clip),"map rectangle copied into regular tile clipboard");
        var oldScratch=w.ScratchSnapshot;Open(3);Click("ScratchPaste");
        Check(BookMap.GameTile(w.ScratchSnapshot[0,0])==source[4,4]&&w.ScratchSnapshot[2,2]==oldScratch[2,2],"clipboard paste retains a source tile appearance and previous scratch tiles across maps");
        var nativeBefore=(int[,])w.OpenTiles.Clone();journal=w.JournalAt;Click("ScratchUse");
        Check(BookMap.GameTile(w.BrushTile)==source[4,4]&&Same(nativeBefore,w.OpenTiles)&&w.JournalAt==journal,"using scratch makes a portable stamp without editing the map");
        w.TestSetBrush(new[,]{{brush[0],brush[1]}});w.SetTool(PaintTool.Pencil);w.StampRandomize=true;w.TestSetBrush(new[,]{{brush[0],brush[1]}});
        Check(w.StampRandomActive,"multi-tile selection enables random tile brush");
        var grid=w.MapGrid;grid.TestPress(new(4,9),false);grid.TestDrag(new(18,9));grid.TestRelease(new(18,9));Pump(Task.Delay(90));
        Check(Enumerable.Range(4,15).All(x=>brush.Contains(w.OpenTiles[9,x]))&&Enumerable.Range(4,15).Select(x=>w.OpenTiles[9,x]).Distinct().Count()>1,"random pencil draws varied single native tiles from the chosen pool");
        Done(w.UndoStep(true));Check(Same(nativeBefore,w.OpenTiles),"random stroke undo restores map exactly");
        w.StampRandomize=false;Click("ScratchCopy");Check(!string.IsNullOrEmpty(clip),"scratch selection copies to project tile clipboard");
        Snap(w,Path.Combine(folder,"stamp-scratch-right.png"));
        var kept=w.ScratchSnapshot;
        toggle.IsChecked=false;toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(Task.Delay(60));
        Check(!right.IsEffectivelyVisible&&Same(kept,w.ScratchSnapshot)&&bottom.IsEffectivelyVisible,"closing scratch preserves its board and bottom assets");
        toggle.IsChecked=true;toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(Task.Delay(60));
        Check(right.IsEffectivelyVisible&&Same(kept,w.ScratchSnapshot),"reopening right dock preserves the scratch board");
        w.SetLayer(EditLayer.Events);Pump(Task.Delay(50));Check(!right.IsEffectivelyVisible,"event placement hides the scratch right dock");
        w.SetLayer(EditLayer.Lower);Pump(Task.Delay(50));Check(right.IsEffectivelyVisible&&Same(kept,w.ScratchSnapshot),"returning to Stamp restores the scratch dock and board");
        w.TestKey(Avalonia.Input.Key.F4);Pump(Task.Delay(50));Check(!right.IsEffectivelyVisible&&Same(kept,w.ScratchSnapshot),"F4 switches right-hand space to Inspector without clearing scratch");
        toggle.IsChecked=true;toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(Task.Delay(50));
        Click("ScratchPopOut");var floating=w.ScratchFloatingWindow;
        Check(floating?.IsVisible==true&&!right.IsEffectivelyVisible&&Same(kept,w.ScratchSnapshot),"pop out uses the same scratch canvas and leaves the bottom library open");
        Snap(floating,Path.Combine(folder,"scratch-popout.png"));floating.Close();Pump(Task.Delay(60));
        Check(right.IsEffectivelyVisible&&Same(kept,w.ScratchSnapshot),"closing floating scratch redocks the same board");
        w.TestKey(Avalonia.Input.Key.Tab);Pump(Task.Delay(50));
        Check(!right.IsEffectivelyVisible&&!bottom.IsEffectivelyVisible&&Same(kept,w.ScratchSnapshot),"map focus hides docks without losing scratch artwork");
        w.TestKey(Avalonia.Input.Key.Tab);Pump(Task.Delay(50));Check(right.IsEffectivelyVisible&&bottom.IsEffectivelyVisible,"Tab restores chosen docks");
        Snap(w,Path.Combine(folder,"stamp-scratch-right.png"));
        log($"STAMP SCRATCH: {checks} checks passed");
    }
}
