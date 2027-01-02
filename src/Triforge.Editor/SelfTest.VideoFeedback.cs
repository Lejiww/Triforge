using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Api;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void VideoFeedbackTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        int checks=0;
        void Check(bool ok,string message){log((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);checks++;}
        void Done(Task task){Pump(task);if(!task.IsCompletedSuccessfully)throw new Exception("Operation incomplete",task.Exception);}
        void Click(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(Task.Delay(80));}
        void Ready(){Done(w.Shapes.Pending);if(w.Shapes.SamplesReady!=null)Done(w.Shapes.SamplesReady);Pump(Task.Delay(80));}
        void Mode(Button b){Click(b);Done(w.WorkspaceSwitch);if(w.Shapes!=null)Ready();}
        void Drag(int x,int y,int r,int b){w.MapGrid.TestPress(new(x,y),false);w.MapGrid.TestDrag(new(r,b));w.MapGrid.TestRelease(new(r,b));Ready();}
        bool Same(int[,] a,int[,] b)=>a.Cast<int>().SequenceEqual(b.Cast<int>());
        bool Words(string text)=>w.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text?.Contains(text)==true);
        w.Width=1440;w.Height=980;w.FitMap();
        w.SetAuthoringStyle(true);
        w.TestBook(book=>book.Events.Add(new ScriptEvent{Id=book.NewEventId(),Map=EventBook.FieldKey(1),Name="Path test actor",X=17,Y=15,Pages=[new(){Sprite=0x49,GameBehavior=false}]}));
        Done(w.Open(w.OpenNode));
        Check(w.OpenEvents.Any(e=>e.X==17 && e.Y==15),"Fixture has a real sprite event beside the start");
        var original=(int[,])w.OpenTiles.Clone();var start=w.World.Start;
        Mode(w.BuildMode);var d=w.Shapes;
        Check(d.BuildWorkspace && d.Style.StartsWith("Buildings & doors"),"Native Build opens an actual building recipe");
        Check(d.Samples.ContainsKey(d.Style) && w.MapGrid.Ghost!=null,"Native building thumbnail and cursor show the complete footprint");
        Snap(w,Path.Combine(folder,"01-native-build.png"));
        Drag(3,3,3,3);
        Check(d.Output.Count==36 && d.ApplyButton.IsEnabled,"One click previews one complete native house");
        Check(Same(original,w.OpenTiles),"Building preview leaves map untouched");
        var planned=d.Output.ToDictionary(x=>x.Key,x=>x.Value.Tile);
        Click(d.ApplyButton);Done(w.PaintCommit);
        Check(w.Shapes==null && planned.All(p=>w.OpenTiles[p.Key.Y,p.Key.X]==p.Value),"Apply commits exactly the shown house");
        Done(w.UndoStep(true));Check(Same(original,w.OpenTiles),"Building Undo restores exact ground");
        Mode(w.BuildMode);d=w.Shapes;Drag(27,27,27,27);
        Check(d.Output.Count==0 && !d.ApplyButton.IsEnabled && d.PlacementReason?.Contains("needs") == true,"Edge placement reports the required footprint");
        Check(d.DiscardDraft.IsEnabled,"Discard remains available when Apply is disabled");
        Click(d.DiscardDraft);Ready();Check(!d.HasDraft && d.PlacementReason==null,"Discard clears invalid preview and error");
        Drag(27,27,27,27);Mode(w.PaintMode);
        Check(w.Shapes!=d && w.PaintMode.IsChecked==true,"Invalid draft never traps workspace switching");

        d=w.Shapes;d.PickBrush("Dirt path");d._instant.IsChecked=false;d.Shape.SelectedIndex=1;Ready();
        Drag(11,11,19,19);
        Check(d.Output.ContainsKey(new(start.X,start.Y)),"Walkable path paints underneath the start point");
        Check(d.Output.ContainsKey(new(17,15)),"Walkable path paints underneath a sprite event");
        Check(w.World.Start==start && Same(original,w.OpenTiles),"Path preview preserves event metadata and original map");
        Click(d.ApplyButton);Done(w.PaintCommit);Check(w.OpenTiles[start.Y,start.X]!=original[start.Y,start.X],"Path commits under start without a grass island");
        Done(w.UndoStep(true));
        Mode(w.PaintMode);d=w.Shapes;d.PickBrush("Lake");d._instant.IsChecked=false;d.Shape.SelectedIndex=1;Ready();Drag(11,11,19,19);
        Check(d.Output.Count==0 && d.BlockedCells.Contains(new(start.X,start.Y)) && d.BlockedCells.Contains(new(17,15)) && d.PlacementReason.Contains("event"),"Hazardous terrain highlights both the sprite and start conflict");
        Snap(w,Path.Combine(folder,"02-event-conflict.png"));Click(d.DiscardDraft);Ready();
        var ribbon=w.GetVisualDescendants().OfType<WrapPanel>().First(t=>t.Name=="BrushContextRibbon");
        Check(ribbon.IsEffectivelyVisible&&d._density.GetVisualAncestors().Contains(ribbon),"Detail density is always in the contextual top ribbon");
        d.Shape.SelectedIndex=0;Ready();var width=d._size.Value;
        w.TestKey(Avalonia.Input.Key.OemCloseBrackets);Ready();Check(d._size.Value==width+1&&d._size.GetVisualAncestors().Contains(ribbon),"Right bracket changes the visible width fader");
        w.TestKey(Avalonia.Input.Key.OemOpenBrackets);Ready();Check(d._size.Value==width,"Left bracket restores the width");
        d.ClearSite.IsChecked=true;Ready();
        Check(d.KeepGround.IsEnabled && d.KeepGround.IsChecked==true && d.KeepGround.GetVisualAncestors().Contains(ribbon),"Clear and preserve ground are visible in the top ribbon");
        Drag(4,4,9,9);Snap(w,Path.Combine(folder,"06-tool-ribbon.png"));Click(d.DiscardDraft);Ready();
        Click(w.CanvasLayout);w.TestKey(Avalonia.Input.Key.Tab);Ready();Check(ribbon.IsEffectivelyVisible&&d._size.IsEffectivelyVisible,"Faders stay available with the palette collapsed");
        Click(w.LibraryLayout);d.ClearSite.IsChecked=false;Ready();
        w.OpenUpper[4,4]=54;
        d.PickBrush("Dirt path");d._instant.IsChecked=false;d.Shape.SelectedIndex=1;Ready();Drag(3,3,5,5);
        Check(!d.Canopy.TryGetValue(new(4,4),out var ordinaryClear)||ordinaryClear>=0,"Normal brush does not erase upper object");
        d.ClearSite.IsChecked=true;Ready();
        Check(d.ClearedBrushCells>0&&d.Canopy.TryGetValue(new(4,4),out var clear)&&clear<0,"Clear brush previews removing upper scenery");
        Check(w.OpenUpper[4,4]==54,"Clear preview leaves upper scenery untouched until Apply");
        Click(d.ApplyButton);Done(w.PaintCommit);
        Check(w.OpenUpper[4,4]<0,"Apply removes upper obstruction");
        Done(w.UndoStep(true));Check(w.OpenUpper[4,4]==54,"Undo restores cleared scenery");
        Mode(w.PaintMode);d=w.Shapes;d.ClearSite.IsChecked=false;Ready();
        d.PickBrush("Dirt path");d._instant.IsChecked=false;d.Shape.SelectedIndex=1;Ready();Drag(2,20,12,27);Click(d.ApplyButton);Done(w.PaintCommit);
        Mode(w.GenerateMode);Click(w.GeneratorButtons["Polish field"]);Ready();
        Check(w.Shapes.Style=="Polish field" && Words("Clean up edges"),"Native polish has a valid recipe and visible title");
        Click(w.Shapes.DiscardDraft);Ready();Mode(w.GenerateMode);Click(w.GeneratorButtons["Wilderness"]);Ready();
        Check(w.Shapes.Style=="Native field" && w.Shapes.Material.ItemCount>0,"Native wilderness resolves to a supported landscape tool");
        w.Shapes.Shape.SelectedIndex=1;Drag(20,2,28,10);
        Check(w.Shapes.Output.Count>0 && w.Shapes.NewTiles.Count==0 && w.Shapes.Extra.Count==0,"Native wilderness draws a real preview without expanded tiles");
        Click(w.Shapes.DiscardDraft);Ready();Mode(w.PaintMode);d=w.Shapes;
        var rock=d.Material.Items.Cast<string>().First(n=>n.StartsWith("Bushes & rocks  2") && n.Contains("1×1"));
        d.PickBrush(rock);d._instant.IsChecked=false;d.Shape.SelectedIndex=1;Ready();
        Check(d._quick.ContainsKey(rock) && d._quick[rock].IsVisible && d._quick[rock].IsChecked==true,"Individual rock selection synchronizes gallery and active thumbnail");
        Drag(1,1,28,28);var sparse=d.Output.Keys.ToArray();
        Check(sparse.Length>0 && sparse.Length<180,"Individual rock brush respects spacing instead of carpeting the map");
        Check(sparse.All(a=>sparse.All(b=>a==b || Math.Abs(a.X-b.X)>1 || Math.Abs(a.Y-b.Y)>1)),"Minimum gap separates all individual rocks");
        var first=sparse.ToHashSet();d.ScatterGap.Value=3;Ready();Check(d.Output.Count<first.Count,"Increasing spacing reduces obstacle count");
        Snap(w,Path.Combine(folder,"03-scatter-controls.png"));Click(d.DiscardDraft);Ready();
        var beforeClick=(int[,])w.OpenTiles.Clone();
        d._instant.IsChecked=true;d.Shape.SelectedIndex=0;d._size.Value=1;Ready();Drag(1,1,1,1);Done(w.PaintCommit);Ready();d=w.Shapes;
        Check(!Same(beforeClick,w.OpenTiles) && d.Instant,"A single object click paints immediately without a random miss");
        Check(d.ScatterGap.Value==3 && d.SmallDensity.Value==30,"Repeated immediate strokes preserve scatter settings");
        var firstClick=(int[,])w.OpenTiles.Clone();Drag(3,1,3,1);Done(w.PaintCommit);Ready();d=w.Shapes;
        Check(Same(firstClick,w.OpenTiles),"Minimum gap also respects objects placed by earlier strokes");
        Click(d.DiscardDraft);Ready();d.UndoPaint();Done(w.PaintCommit);Ready();d=w.Shapes;
        Check(Same(beforeClick,w.OpenTiles),"Immediate painting Undo restores the prior map");
        w.TestKey(Avalonia.Input.Key.Y,KeyModifiers.Control);Done(w.PaintCommit);Ready();d=w.Shapes;
        Check(Same(firstClick,w.OpenTiles),"Immediate painting Redo restores the stroke");
        foreach(var (name,pic) in d.Samples.Where(p=>p.Key.StartsWith("Trees & big things")))SavePng(pic,Path.Combine(folder,"sample-"+d.Samples.Keys.ToList().IndexOf(name)+".png"));
        Check(Words("Save") && Words("Test play"),"Save and Test play stay visible while painting");
        Mode(w.BuildMode);d=w.Shapes;Click(d.DiscardDraft);Ready();Mode(w.StampMode);
        w.SetAuthoringStyle(false);Mode(w.PaintMode);d=w.Shapes;
        var stump=d.Material.Items.Cast<string>().First(n=>n.StartsWith("Trees & big things") && n.Contains("3×3"));
        d.PickBrush("Lake");d._instant.IsChecked=false;d.Shape.SelectedIndex=0;Ready();
        Check(d.BankStyle.IsEffectivelyVisible && d.BankStyle.GetVisualAncestors().OfType<WrapPanel>().Any(p=>p.Name=="BrushContextRibbon"),"Expanded lake exposes shore picker in ribbon");
        d._size.Value=5;Drag(3,3,9,7);Snap(w,Path.Combine(folder,"07-expanded-water-ribbon.png"));Click(d.DiscardDraft);Ready();
        d.PickBrush(stump);d._instant.IsChecked=false;d.Shape.SelectedIndex=1;Ready();Drag(1,1,12,12);
        log($"Stump preview: native={w.VanillaOnly}, style={d.Style}, output={d.Output.Count}, canopy={d.Canopy.Count}, blends={d.Extra.Count}, reason={d.PlacementReason}");
        Snap(w,Path.Combine(folder,"05-stump-blending.png"));
        Check(d.Output.Count>0 && d.Canopy.Count>0 && d.Extra.Count>0,"Expanded stumps blend their border ground into the map");
        Check(d.Output.Values.All(m=>m.Tile<w.TilesModel.GameCount),"Stump blending retains original native collision tiles");
        Snap(w,Path.Combine(folder,"05-stump-blending.png"));Click(d.ApplyButton);Done(w.PaintCommit);
        var blended=(int[,])w.OpenTiles.Clone();var blendedTop=(int[,])w.OpenUpper.Clone();
        Done(w.UndoStep(true));Check(!Same(blended,w.OpenTiles),"Undo removes complete blended stump placements");
        Done(w.UndoStep(false));Check(Same(blended,w.OpenTiles) && Same(blendedTop,w.OpenUpper),"Redo restores stump pixels and collision layers");
        Mode(w.BuildMode);d=w.Shapes;
        Check(d.Style=="Structures" && d.Catalog.Count>8 && d.Catalog[0].Content is StackPanel,"Expanded Build renders sprite cards");
        Click(d.PiecesTab);Ready();Check(d.HouseTool.SelectedIndex>=13,"Construction pieces can be selected without a stale draft");
        Snap(w,Path.Combine(folder,"04-expanded-build.png"));
        Mode(w.StampMode);Check(w.Save(),"Updated map saves");
        var saved=(int[,])w.OpenTiles.Clone();var savedTop=(int[,])w.OpenUpper.Clone();
        var reopen=new MainWindow(new GameDataChoice("Feedback reopen","",assets)){Width=1280,Height=850};reopen.Show();Done(reopen.Ready);Done(reopen.Open(reopen.OpenNode));
        Check(Same(saved,reopen.OpenTiles) && reopen.World.Start.Map==start.Map && reopen.World.Start.X==start.X && reopen.World.Start.Y==start.Y && reopen.World.Start.Room==start.Room,"Save and reopen preserve tiles and start");reopen.Close();
        Check(Same(savedTop,reopen.OpenUpper) && reopen.OpenEvents.Any(e=>e.X==17 && e.Y==15),"Save and reopen preserve blended art and the sprite event");
        log($"VIDEO FEEDBACK: {checks} checks passed");
    }
}
