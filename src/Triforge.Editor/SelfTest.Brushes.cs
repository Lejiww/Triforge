using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Editor.Controls;
using Triforge.RomData;
using Triforge.Api;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void BrushTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        void Check(bool ok, string what)
        {
            log((ok ? "PASS " : "FAIL ") + what);
            if (!ok) throw new Exception(what);
        }
        void Drag(PixelGrid grid, int x, int y, int u, int v, bool right = false)
        {
            grid.TestPress(new(x,y),right);
            grid.TestDrag(new(u,v));
            grid.TestRelease(new(u,v));
        }
        var area = w.EmptyProject ? w.OpenNode : Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); w.ShowTab(SideTab.Place); w.SetLayer(EditLayer.Lower);
        w.SetTool(PaintTool.Pencil);
        var map = w.MapGrid;
        w.ToggleTerrainTools();
        w.TestKey(Avalonia.Input.Key.T); w.TestKey(Avalonia.Input.Key.J);
        Check(!w.TerrainTools && w.Shapes==null && w.BrushDialog==null,"Disable terrain shortcuts");
        w.ToggleTerrainTools();
        Check(w.TerrainTools,"Enable terrain tools");
        if(Environment.GetCommandLineArgs().Contains("--video-feedback")){VideoFeedbackTest(w,folder,assets,log);return;}
        if(Environment.GetCommandLineArgs().Contains("--native-plus")){NativePlusTest(w,folder,assets,log);return;}
        if(Environment.GetCommandLineArgs().Contains("--native-feedback")){NativeFeedbackTest(w,folder,log);return;}
        if(Environment.GetCommandLineArgs().Contains("--ground-color")){GroundColorTest(w,folder,log);return;}
        if(Environment.GetCommandLineArgs().Contains("--native-banks")){NativeBanksTest(w,folder,log);return;}
        if(Environment.GetCommandLineArgs().Contains("--native-smart")){NativeSmartTest(w,folder,assets,log);return;}
        if(Environment.GetCommandLineArgs().Contains("--construction-kit")){ConstructionKitTest(w,folder,assets,log);return;}
        if(Environment.GetCommandLineArgs().Contains("--hillfield"))
        {
            var grid=(int[,])w.OpenTiles.Clone();
            var top=(int[,])w.OpenUpper.Clone();
            var old=w.DecorModel.ToJson();
            var act=w.ShapePaint();Pause();var d=w.Shapes;
            d.Material.SelectedItem="Hills & ramps";d.HillTool.SelectedIndex=MainWindow.OpenRamp;d.Shape.SelectedIndex=1;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            Drag(d.CanvasMap,93,53,96,62);Pump(d.Pending);
            log($"Conversion: {d.Output.Count} changes, {d.Extra.Count} new tiles in {timer.ElapsedMilliseconds}ms");
            Check(d.ApplyButton.IsEnabled && d.Output.Values.Any(m=>m.Ramp),"Cross an existing field cliff");
            var savedGround=w.DecorModel.Depth.First(k=>k.Key.Contains("/0/")).Value;
            Check(d.Output.Keys.All(p=>savedGround[(p.Y<<16)|p.X].Terrain=="auto:cliff"),"No other terrain consumed");
            Check(d.Output.Count<savedGround.Values.Count(m=>m.Terrain=="auto:cliff"),"Disconnected cliffs untouched");
            Check(d.Extra.Count+d.Existing.Count<=16384,"Fits saved field sheet");
            var raised=w.DecorModel.Depth.First(k=>k.Key.Contains("/1/")).Value.Keys.ToArray();
            d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(act);Pause();
            Check(raised.All(k=>top[k>>16,k&65535]==w.OpenUpper[k>>16,k&65535]),"Upper scenery survives the conversion");
            Pump(w.UndoStep(true));Pause();
            Check(old==w.DecorModel.ToJson() && grid.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) &&
                top.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),"Undo field conversion restores both layers and metadata");
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--polish"))
        {
            var land=(int[,])w.OpenTiles.Clone();
            var over=(int[,])w.OpenUpper.Clone();
            var marks=w.DecorModel.ToJson();
            var stampCells=w.DecorModel.Depth.Where(k=>k.Key.Contains("/1/")).SelectMany(k=>k.Value.Keys).ToArray();
            var action=w.ShapePaint();Pause();var win=w.Shapes;
            win.Material.SelectedItem="Polish field";Pump(win.Pending);Pause();
            int groups=win.Spaced,scraps=win.StrayCount;
            win.Thin.IsChecked=false;Pump(win.Pending);
            Check(win.Spaced==0 && win.PathHoles==0 && win.StrayCount==scraps,"Spacing can be disabled independently");
            win.Strays.IsChecked=false;Pump(win.Pending);
            Check(win.StrayCount==0 && win.Output.All(k=>land[k.Key.Y,k.Key.X]==k.Value.Tile),"Both cleanup options off preserve every ground tile");
            win.Thin.IsChecked=true;Pump(win.Pending);
            Check(win.Spaced==groups && win.StrayCount==0,"Shore cleanup can be disabled independently");
            win.Strays.IsChecked=true;Pump(win.Pending);Pause();
            log($"Polish: {win.Output.Count} changes, {win.Extra.Count} new tiles, {win.StrayCount} lone water cells, {win.Spaced} groups, {win.SpacedCells} scatter cells");
            Snap(win,Path.Combine(folder,"polish.png"));
            Check(win.ApplyButton.IsEnabled && win.Extra.Count+(win.Existing?.Count??0)<=16384,"Preview whole field within tile budget");
            Check(w.DecorModel.ToJson()==marks && w.OpenTiles.Cast<int>().SequenceEqual(land.Cast<int>()),"Preview preserves the source");
            win.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Pause();
            Check(stampCells.All(k=>over[k>>16,k&65535]==w.OpenUpper[k>>16,k&65535]),"Keep every placed upper stamp");
            int changed=land.Cast<int>().Zip(w.OpenTiles.Cast<int>()).Count(p=>p.First!=p.Second);
            Check(win.Output.Keys.All(p=>land[p.Y,p.X]!=52 || w.OpenTiles[p.Y,p.X]==52),"Preserve open grass around road repairs");
            log($"Path holes: {win.PathHoles}, adjacent path tiles redrawn: {win.Resurfaced}");
            Check(changed==win.StrayCount+win.SpacedCells+win.Resurfaced,"Only remove opted-in remnants and crowded groups and repair bordering paths");
            Pump(w.UndoStep(true));Pause();
            Check(w.OpenTiles.Cast<int>().SequenceEqual(land.Cast<int>()) && w.OpenUpper.Cast<int>().SequenceEqual(over.Cast<int>()) &&
                w.DecorModel.ToJson()==marks,"Undo restores both layers and all marks");
            Pump(w.UndoStep(false));Pause();
            Check(w.Save(),"Save polished copy");
            Snap(w,Path.Combine(folder,"after.png"));
            var repeatPolish=w.ShapePaint();Pause();win=w.Shapes;win.Material.SelectedItem="Polish field";Pump(win.Pending);Pause();
            log($"Repeat: {win.Output.Count} changed, {win.Extra.Count} new tiles, {win.Spaced} groups");
            foreach(var (p,v) in win.Output.Take(8))log($"Delta {p.X},{p.Y} tile {w.OpenTiles[p.Y,p.X]} -> {v.Tile}, detail {w.OpenUpper[p.Y,p.X]} -> {v.Detail}, {v.Terrain}");
            Check(!win.ApplyButton.IsEnabled && win.Output.Count==0 && win.Extra.Count==0,"Repeat polish is stable");
            win.Close();Pump(repeatPolish);
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--refine"))
        {
            if(Environment.GetCommandLineArgs().Contains("--legacy-edges"))
            {
                // Simulate older block-filled terrain in a disposable, saved blend field.
                var legacyMarks=w.DecorModel.Depth.Values.Single(m=>m.Values.Any(v=>v.Terrain=="auto:lake"));
                foreach(var (key,mark) in legacyMarks.ToArray())
                {
                    if(mark.Terrain is not ("auto:lake" or "auto:path"))continue;
                    int tile=mark.Terrain=="auto:lake"?717:198;
                    w.OpenTiles[key>>16,key&65535]=tile;
                    legacyMarks[key]=mark with{Tile=tile};
                }
            }
            if(Environment.GetCommandLineArgs().Contains("--finish-check"))
            {
                var task=w.ShapePaint("Blend terrain");Pause();
                var brush=w.Shapes;brush.Shape.SelectedIndex=1;
                Drag(brush.CanvasMap,0,0,29,29);Pump(brush.Pending);Pause();
                Check(brush.Output.Values.Any(m=>m.Terrain=="auto:path" && m.Tile!=198),"Blend brush rounds old square paths");
                Check(brush.Output.Values.Any(m=>m.Terrain=="auto:lake"),"Blend brush refreshes rough banks");
                brush.Close();Pump(task);Pause();
            }
            foreach(string style in new[]{"Lake","Dirt path"})
            {
                var originalMap=(int[,])w.OpenTiles.Clone();
                int countBefore=w.TilesModel.Count;
                var open=w.ShapePaint(); Pause(); var dialog=w.Shapes;
                dialog.Material.SelectedItem=style;
                Check(dialog.Refine.IsVisible,"Found saved "+style+" marks");
                dialog.Refine.IsChecked=true; Pump(dialog.Pending); Pause();
                Check(dialog.ApplyButton.IsEnabled && countBefore==w.TilesModel.Count && originalMap.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Preview previous "+style+" without changes");
                var positions=w.DecorModel.Depth.Values.SelectMany(k=>k).Where(pair=>pair.Value.Terrain==(style=="Lake"?"auto:lake":"auto:path")).Select(pair=>pair.Key).ToHashSet();
                Check(dialog.Output.All(k=>positions.Contains((k.Key.Y<<16)|k.Key.X) ||
                    (style=="Dirt path" && k.Value.Tile==originalMap[k.Key.Y,k.Key.X] && k.Value.Detail>=0 &&
                     k.Value.Terrain==null && dialog.Canopy.ContainsKey(k.Key) &&
                     positions.Any(v=>Math.Abs((v&65535)-k.Key.X)+Math.Abs((v>>16)-k.Key.Y)==1))),
                    "Refine only matching ground and adjacent path fillets");
                Snap(dialog,Path.Combine(folder,style+"-refined.png"));
                dialog.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(open); Pause();
                var updated=(int[,])w.OpenTiles.Clone();
                Check(!originalMap.Cast<int>().SequenceEqual(updated.Cast<int>()),"Applied refined "+style);
                Pump(w.UndoStep(true));
                Check(originalMap.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && countBefore==w.TilesModel.Count,"Undo refined corners and slots");
                Pump(w.UndoStep(false));
                Check(updated.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Redo corner refinement");
                open=w.ShapePaint(); Pause(); dialog=w.Shapes; dialog.Material.SelectedItem=style;
                dialog.Refine.IsChecked=true; Pump(dialog.Pending); Pause();
                Check(dialog.Output.Count==0 && dialog.NewTiles.Count==0 && !dialog.ApplyButton.IsEnabled,"Second pass is stable");
                dialog.Close(); Pump(open);
            }
            Check(w.Save(),"Save refined field");
            return;
        }
        // As the editor opens: a stamp is flat ground, a drag paints at every tile.
        int marked = w.DecorModel.Depth.Count;
        w.TestSetBrush(new[,] { { 2,3,4 }, { 5,6,7 }, { 8,9,10 } });
        Drag(map,9,8,10,8);
        Check(w.DecorModel.Depth.Count==marked && w.OpenTiles[8,9]==2 && w.OpenTiles[8,10]==2 && w.OpenTiles[10,12]==10, "The pencil stamps flat ground, at every tile");
        Pump(w.UndoStep(true));
        w.SpaceCopies = w.PencilDepth = true;
        if (w.EmptyProject)
        {
            // Seed the sample rectangle with valid local tiles on the otherwise blank field.
            w.TestSetBrush(new[,] { { 2,3,4 }, { 5,6,7 }, { 8,9,10 } });
            Drag(map,9,8,9,8);
        }
        var before = (int[,])w.OpenTiles.Clone();
        Drag(map, 9, 8, 11, 10, true);
        Check(w.Brush.Length == 9, "Right-drag samples a block");
        w.TestKey(Avalonia.Input.Key.J); Pump(Task.Delay(120));
        var editor = w.BrushDialog;
        Check(editor != null, "J opens the builder");
        Drag(editor.Source, 4, 5, 5, 5);
        Drag(editor.Board, 0, 0, 0, 0);
        Drag(editor.Board, 1, 1, 1, 1, true);
        editor.NameBox.Text = "Garden";
        Snap(editor, Path.Combine(folder,"builder.png"));
        editor.Use.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump(Task.Delay(150));
        var b = w.Brush;
        Check(b.Length == 9 && b[0,0] == before[5,4] && b[0,1] == before[5,5] && b[1,1] == -1, "Compose and erase");
        Check(DecorBook.FromJson(w.DecorModel.ToJson()).Objects[0].Stamp.Cast<int>().SequenceEqual(b.Cast<int>()), "Named brush round trip");
        Snap(w, Path.Combine(folder,"palette.png"));
        int j = w.JournalCount;
        Drag(map, 2, 2, 14, 2);
        for (int n = 0; n < 5; n++)
            for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++)
            {
                int xx = 2 + 3*n + x, yy = 2 + y;
                if (w.OpenTiles[yy,xx] != (b[y,x] < 0 ? before[yy,xx] : b[y,x])) throw new Exception($"Stamp mismatch {xx},{yy}");
            }
        Check(w.JournalCount == j+1,"Fast drag repeats five intact stamps with holes in one undo step");
        Pump(w.UndoStep(true));
        Check(w.OpenTiles.Cast<int>().SequenceEqual(before.Cast<int>()), "Undo restores every tile");
        Pump(w.UndoStep(false));
        Check(!w.OpenTiles.Cast<int>().SequenceEqual(before.Cast<int>()), "Redo restores painting");
        Pump(w.UndoStep(true));
        Drag(map, 5, 5, 0, 0);
        Check(w.OpenTiles[0,0] == before[0,0] && w.OpenTiles[1,1] == b[2,2], "Reverse diagonal clips safely at top left");
        Pump(w.UndoStep(true));
        Drag(map, before.GetLength(1)-1, before.GetLength(0)-1, before.GetLength(1)-1, before.GetLength(0)-1);
        Check(w.OpenTiles[before.GetLength(0)-1,before.GetLength(1)-1] == b[0,0], "Bottom right clipped stamp");
        w.TestSetBrush(new[,] { { 2,3,4 }, { 5,6,7 }, { 8,9,10 } });
        w.GrowEdges = true;
        Drag(map, 1, 1, 8, 1);
        Check(w.OpenTiles[1,1] == 2 && w.OpenTiles[1,5] == 3 && w.OpenTiles[1,10] == 4 &&
            w.OpenTiles[2,1] == 5 && w.OpenTiles[2,7] == 6 && w.OpenTiles[2,10] == 7 &&
            w.OpenTiles[3,1] == 8 && w.OpenTiles[3,4] == 9 && w.OpenTiles[3,10] == 10, "Terrain stroke extends edges and center");
        Pump(w.UndoStep(true));
        w.SetTool(PaintTool.Rectangle);
        Drag(map, 10, 11, 4, 4);
        Check(w.OpenTiles[4,4] == 2 && w.OpenTiles[4,10] == 4 && w.OpenTiles[7,8] == 6 &&
            w.OpenTiles[11,4] == 8 && w.OpenTiles[11,10] == 10, "Terrain rectangle in reverse");
        w.GrowEdges = false;
        w.SetLayer(EditLayer.Upper); w.SetTool(PaintTool.Pencil); w.TestSetBrush(b);
        var lower = (int[,])w.OpenTiles.Clone();
        Drag(map, 1, 2, 7, 2);
        Check(lower.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && w.OpenUpper[2,7] == b[0,0] && w.OpenUpper[3,8] == -1, "Upper stamps preserve lower layer and transparent gaps");
        var upper = (int[,])w.OpenUpper.Clone();
        Check(w.Save(), "Save disposable project");
        var again = new MainWindow(new GameDataChoice("Test", "", assets)) { Width = 1400, Height = 860 };
        again.Show(); Pump(again.Ready);
        var saved = again.EmptyProject ? again.OpenNode : Find(again.Maps, MapKind.Area, 0x2c);
        Pump(again.Open(saved)); again.SetLayer(EditLayer.Upper); Pump(Task.Delay(150));
        Check(again.DecorModel.Objects[0].Name == "Garden" && again.DecorModel.Objects[0].Stamp.Cast<int>().SequenceEqual(b.Cast<int>()), "Reopen named brush from disk");
        Check(lower.Cast<int>().SequenceEqual(again.OpenTiles.Cast<int>()) && upper.Cast<int>().SequenceEqual(again.OpenUpper.Cast<int>()), "Reopen both painted layers");
        again.Close();
        w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Pencil);
        w.TestSetBrush(new[,]{{52,52},{53,53},{54,54}});
        Drag(map,15,13,15,13);
        w.TestSetBrush(new[,]{{113,113},{113,113},{113,113}});
        Drag(map,15,12,15,12);
        Check(w.OpenTiles[12,15]==113 && w.OpenTiles[13,15]==52 && w.OpenTiles[14,15]==53,"Front stamp wins when back stamp is painted last");
        Pump(w.UndoStep(true)); Pump(w.UndoStep(false));
        Check(w.OpenTiles[13,15]==52,"Y order after undo and redo");
        void Pause() { for(int i=0;i<500&&(i<7||w.RoomBusy);i++)Pump(Task.Delay(15)); }
        void PaintShape(string style,int shape,PixelPoint a, PixelPoint z,string file,bool apply)
        {
            var action=w.ShapePaint(); Pause(); var win=w.Shapes;
            if(action.IsFaulted)action.GetAwaiter().GetResult();
            if(win==null)log("Shape unavailable: "+w.StateText);
            Check(win!=null,"Shape dialog");
            win.Material.SelectedItem=style;
            Check(win.Style==style,"Choose "+style);
            win.Shape.SelectedIndex=shape;
            Drag(win.CanvasMap,a.X,a.Y,z.X,z.Y); Pump(win.Pending); Pause();
            Snap(win,Path.Combine(folder,file+".png"));
            Check(win.ApplyButton.IsEnabled,"Rendered "+style);
            if(apply)win.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));else win.Close();
            Pump(action);Pause();
        }
        if(w.EmptyProject)
        {
            w.SetLayer(EditLayer.Upper); w.SetTool(PaintTool.Eraser); Drag(map,0,2,12,2); Drag(map,0,3,12,3); Drag(map,0,4,12,4); w.SetLayer(EditLayer.Lower);
            w.TestSetBrush(new[,]{{52}}); w.SetTool(PaintTool.Rectangle); Drag(map,0,0,29,29); w.SetTool(PaintTool.Pencil);
            var original=(int[,])w.OpenTiles.Clone();
            if(Environment.GetCommandLineArgs().Contains("--population"))
            {
                w.GenerateMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pause();
                Check(w.GeneratorButtons.ContainsKey("Encounters"),"Generate > Encounters available");
                int populationBefore=w.OpenEvents.Count;
                w.GeneratorButtons["Encounters"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pause();
                var populationTool=w.Shapes;
                Check(populationTool is not null && populationTool.IsVisible,"Map population opens from Generate");
                Check(populationTool.EnemyCount.Value==0 && populationTool.NpcCount.Value==0 && !populationTool.ApplyButton.IsEnabled,"Population is opt-in");
                populationTool.PopulationBiome.SelectedIndex=7;
                populationTool.EnemyCount.Value=4;
                populationTool.NpcCount.Value=2;
                var dune=MainWindow.PopulationHabitat(6);
                Check(populationTool.Population.Count==6 && populationTool.Population.Count(e=>e.Pages[0].GameBehavior)==4,"Preview four enemies and two NPCs");
                Check(populationTool.Population.Where(e=>e.Pages[0].GameBehavior).All(e=>dune.Enemies.Contains((SpriteId)e.Pages[0].Sprite)),"Dune enemies retain native AI");
                Check(populationTool.Population.Where(e=>!e.Pages[0].GameBehavior).All(e=>e.Pages[0].Move==EventMove.Random && e.Pages[0].Commands.Count>0),"NPCs wander and talk");
                Snap(populationTool,Path.Combine(folder,"population-preview.png"));
                populationTool.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pause();
                Check(w.OpenEvents.Count==populationBefore+6,"Apply places six editable events");
                Pump(w.UndoStep(true));Pause();
                Check(w.OpenEvents.Count==populationBefore,"Population has one undo");
                Pump(w.UndoStep(false));Pause();
                Check(w.OpenEvents.Count==populationBefore+6,"Population redo restores all actors");
                var sites=Enumerable.Range(0,20).SelectMany(y=>Enumerable.Range(0,20).Select(x=>new PixelPoint(x,y))).ToArray();
                var band=MainWindow.PopulateBands("sample",sites,8,6,41);
                var repeat=MainWindow.PopulateBands("sample",sites.Reverse(),8,6,41);
                Check(band.Count==8 && band.Select(e=>(e.X,e.Y,e.Pages[0].Sprite)).SequenceEqual(repeat.Select(e=>(e.X,e.Y,e.Pages[0].Sprite))),"World bands deterministic");
                Check(band.Select(e=>(e.X,e.Y)).Distinct().Count()==8 && band.All(e=>dune.Enemies.Contains((SpriteId)e.Pages[0].Sprite)),"World bands use distinct sites and habitat");
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--darkart")) { DarkArtTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--overview")) { OverviewTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--replace-world")) { ReplaceWorldTest(w,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--darkworld")) { DarkWorldTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--continents")) { ContinentTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--village")) { VillageTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--skies")) { BiomeSkyTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--overlays")) { OverlayTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--structures")) { StructureTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--homelayouts")) { LayoutTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--interiors") || Environment.GetCommandLineArgs().Contains("--residents")) { InteriorTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--flora")) { FloraTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--falls")) { FallsTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--fen")) { FenTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--mosaic")) { MosaicTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--spectral")) { SpectralTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--routes")) { RoutingTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--landforms")) { LandformsTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--speed")) { SpeedTest(w,folder,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--generator")) { GeneratorTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--crossings")) { CrossingTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--mountain-sculpt")) { MountainSculptTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--sevenhills")) { SevenHillTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--hills")) { HillTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--hill-edges")) { HillEdgesTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--regions")) { RegionTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--wilderness")) { WildernessTest(w,folder,assets,log);return; }
            if(Environment.GetCommandLineArgs().Contains("--blend"))
            {
                var untouched=(int[,])w.OpenTiles.Clone();
                void ClickMode(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pause();}
                T FindPart<T>(Window host,string name) where T:Control =>
                    host.GetVisualDescendants().OfType<T>().FirstOrDefault(x=>x.Name==name);
                void OpenChapter(string title)
                {
                    w.TestKey(Avalonia.Input.Key.F1, KeyModifiers.Control);Pause();
                    Check(w.GuideWindow?.IsVisible==true && FindPart<TextBlock>(w.GuideWindow,"GuideTitle")?.Text==title,"Guide opens "+title);
                }
                void EndLesson()
                {
                    var end=w.GetVisualDescendants().OfType<Button>().First(b=>b.Content is "End guide" or "Finish");
                    ClickMode(end);
                }
                OpenChapter("Inspect before editing");
                var search=FindPart<TextBox>(w.GuideWindow,"GuideSearch");
                search.Text="edge of a panel";Pause();
                Check(FindPart<TextBlock>(w.GuideWindow,"GuideTitle")?.Text=="Arrange your workspace","Full text guide search");
                search.Text="xyzdoesnotexist";Pause();
                Check(FindPart<TextBlock>(w.GuideWindow,"GuideTitle")==null,"Empty search result clears the old chapter");
                w.GuideWindow.Close();Pause();
                var oldWidth=w.Width;
                w.Width=900;Pause();
                Check(w.GenerateMode.TranslatePoint(new Point(w.GenerateMode.Bounds.Width,0),w)?.X < w.Bounds.Width-70,"All workflow tabs fit at minimum width");
                Snap(w,Path.Combine(folder,"small-stamp.png"));
                w.Width=oldWidth;Pause();
                w.StartPractice("Stamp");
                w.TestKey(Avalonia.Input.Key.S);Pause();
                map.TestMove(new(8,8));map.TestButton(MouseButton.Left,new(8,8));map.TestUp(new(8,8));Pause();
                string step=FindPart<TextBlock>(w,"FirstEditHint")?.Text;
                Check(step?.Contains("Inspected!")==true,"Stamp practice responds to inspecting a tile. "+step);
                EndLesson();
                w.ResizeInspector(394);w.SwapDockSides();
                var inspector=FindPart<Border>(w,"MapInspector");
                Check(inspector.IsEffectivelyVisible && inspector.Bounds.Width>=393 && inspector.TranslatePoint(default,w)?.X<10,"Inspector stretches and follows the opposite side");
                Snap(w,Path.Combine(folder,"two-docks.png"));
                w.SwapDockSides();w.ResizeInspector(0);
                w.TestKey(Avalonia.Input.Key.F4);Pause();
                Check(w.Tool==PaintTool.Select,"Hiding inspector leaves Inspect selected");
                w.TestKey(Avalonia.Input.Key.B);
                Check(w.Tool==PaintTool.Pencil,"B resumes pencil stamping after inspection");
                w.SetLayer(EditLayer.Events);
                ClickMode(w.GenerateMode);
                Check(w.GenerateMode.IsChecked==true && w.GeneratorButtons["Terrain"].IsEnabled,"Generator library selects the ground from Events");
                w.TestKey(Avalonia.Input.Key.F7);Pause();
                Check(w.GeneratorButtons["Terrain"].IsEnabled && w.Layer==EditLayer.Lower,"Stamp hotkeys cannot invalidate the gallery");
                OpenChapter("Preview a landscape");
                Snap(w.GuideWindow,Path.Combine(folder,"guide.png"));
                ClickMode(FindPart<Button>(w.GuideWindow,"PracticeLesson"));
                Pump(Task.Delay(260));
                Check(FindPart<TextBlock>(w,"FirstEditHint")?.Text.Contains("Part of the map")==true,"Guided practice follows the open gallery");
                EndLesson();
                Snap(w,Path.Combine(folder,"library-gen.png"));
                ClickMode(w.CanvasLayout);
                Drag(map,5,12,21,12);
                Check(untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Generator picker prevents stray stamps");
                Snap(w,Path.Combine(folder,"canvas-gen.png"));
                ClickMode(w.GeneratorButtons["Terrain"]);
                Check(w.Shapes is {Studio:true},"Generator card opens terrain studio");
                w.TestKey(Avalonia.Input.Key.Escape); Pause();
                Check(w.Shapes==null && w.GenerateMode.IsChecked==true && w.GeneratorButtons.Count>0,"Escape returns to Generate");
                ClickMode(w.LibraryLayout);
                foreach(string tool in new[]{"Village","Encounters","World","Dungeon","Cave"})
                {
                    ClickMode(w.GeneratorButtons[tool]);
                    Window opened=tool switch {"World"=>w.WorldDialog,"Dungeon" or "Cave"=>w.DungeonTool,_=>w.Shapes};
                    Check(opened?.IsVisible==true,"Open "+tool+" from Generate");
                    if(tool=="Encounters")
                    {
                        Check(w.Shapes.EnemyCount.Value==0 && !w.Shapes.ApplyButton.IsEnabled,"Enemy placement defaults off");
                        w.Shapes.EnemyCount.Value=2;
                        Check(w.Shapes.Population.Count==2 && w.Shapes.Population.All(e=>e.Pages.Single().GameBehavior),"Preview native enemies on request");
                        w.Shapes.PopulationBiome.SelectedIndex=7; // Dunes
                        var dune=MainWindow.PopulationHabitat(6);
                        Check(w.Shapes.Population.All(e=>dune.Enemies.Contains((SpriteId)e.Pages[0].Sprite)),"Habitat changes native enemy selection");
                        w.Shapes.EnemyCount.Value=0;
                        w.Shapes.NpcCount.Value=2;
                        Check(w.Shapes.Population.Count==2 && w.Shapes.Population.All(e=>!e.Pages[0].GameBehavior &&
                            e.Pages[0].Move==EventMove.Random && e.Pages[0].Trigger==EventTrigger.Action),"Preview friendly wandering NPCs");
                        var populationSites=Enumerable.Range(0,20).SelectMany(y=>Enumerable.Range(0,20).Select(x=>new PixelPoint(x,y))).ToArray();
                        var band=MainWindow.PopulateBands("sample",populationSites,8,6,41);
                        var secondBand=MainWindow.PopulateBands("sample",populationSites.Reverse(),8,6,41);
                        Check(band.Count==8 && band.Select(e=>(e.X,e.Y,e.Pages[0].Sprite)).SequenceEqual(secondBand.Select(e=>(e.X,e.Y,e.Pages[0].Sprite))),"World bands are deterministic");
                        Check(band.Select(e=>(e.X,e.Y)).Distinct().Count()==8 && band.All(e=>dune.Enemies.Contains((SpriteId)e.Pages[0].Sprite)),"World bands occupy distinct sites and stay biome-themed");
                    }
                    if(tool is "Dungeon" or "Cave")
                        Check(w.DungeonTool.Sliders["Enemies"].Value==0 && w.DungeonTool.Sliders["Treasure"].Value==0 &&
                            w.DungeonTool.Levels.All(l=>l.Rooms.Values.All(c=>c.Guards.Count==0 && !c.Loot.Any())),"No automatic loot or enemies in "+tool);
                    Snap(opened,Path.Combine(folder,tool+"-open.png"));
                    opened.Close();Pause();
                    Check(w.GenerateMode.IsChecked==true && w.Shapes==null && w.WorldDialog==null && w.DungeonTool==null,"Return from "+tool);
                }
                ClickMode(w.GeneratorButtons["Wilderness"]);
                Check(w.Shapes is {Inline:true,AreaGenerator:true} && w.Shapes.Style=="Wilderness" && w.GenerateMode.IsChecked==true,"Wilderness stays in Generate");
                var wilderness=w.Shapes;
                ClickMode(w.GenerateMode);
                Check(w.Shapes==wilderness && w.GenerateMode.IsChecked==true,"Clicking Generate again keeps the wilderness preview");
                w.TestKey(Avalonia.Input.Key.Escape);Pause();
                Check(w.GeneratorButtons.Count>0 && w.GenerateMode.IsChecked==true,"Return from Wilderness to Generate");
                ClickMode(w.StampMode);
                ClickMode(w.BuildMode);
                Check(w.Shapes?.BuildWorkspace==true,"Build on current field");
                Pump(w.Shapes.SamplesReady);Pause();
                OpenChapter("Place a building");
                ClickMode(FindPart<Button>(w.GuideWindow,"PracticeLesson"));Pump(Task.Delay(255));
                Check(FindPart<TextBlock>(w,"FirstEditHint")?.Text.Contains("House")==true,"Build practice starts at the catalog");
                EndLesson();
                Snap(w,Path.Combine(folder,"build-dock.png"));
                ClickMode(w.StampMode);
                w.TestKey(Avalonia.Input.Key.T); Pause(); var dialog=w.Shapes;
                Check(dialog is {Inline:true} && !dialog.IsVisible && map.PaintDraft==dialog.CanvasMap,"T opens the material panel on the map");
                Pump(dialog.SamplesReady);
                var missing=dialog.Material.Items.Cast<string>().Except(dialog.Samples.Keys).ToList();
                Check(missing.Count==0 && dialog.Samples.Count>=10,"Paint samples cover all "+dialog.Samples.Count+" materials including stamps "+string.Join(",",missing));
                foreach(string shortcut in new[]{"Saplings","Wildflowers","Ferns"})
                {
                    var tile=dialog._quick[shortcut];
                    tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Pump(dialog.Pending);Pause();
                    Check(dialog.Samples.ContainsKey(shortcut) && dialog.BrushKey==shortcut && tile.IsChecked==true &&
                        dialog.Instant==(shortcut=="Saplings") && dialog.ApplyButton.IsVisible!=dialog.Instant,
                        shortcut+" selects its material, sample and stroke mode");
                }
                ClickMode(w.CanvasLayout);
                dialog.BrowseBrushes();Pause();
                Check(dialog._quick["Saplings"].IsVisible,"Canvas first can browse Nature shortcuts");
                dialog._quick["Saplings"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(dialog.Pending);Pause();
                Check(dialog.Instant && !dialog._quick["Saplings"].IsEffectivelyVisible && dialog.MapHint.Contains("Saplings"),"Return to canvas with the selected brush");
                ClickMode(w.LibraryLayout);
                dialog._instant.IsChecked=false;
                dialog.Material.SelectedItem="Dirt path";
                dialog.Shape.SelectedIndex=0;
                dialog._size.Value=5;
                map.TestPress(new(5,12),false);
                map.TestDrag(new(21,12));
                Pump(dialog.Pending);Pause();
                Check(dialog.Drawing && dialog.Output.Count>16 && untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Live terrain before release");
                Snap(w,Path.Combine(folder,"drag.png"));
                var live=dialog.Output.Keys.ToHashSet();
                map.TestRelease(new(21,12)); Pump(dialog.Pending);
                OpenChapter("Paint a path");w.GuideWindow.Close();
                w.SwapDockSides();w.ResizeTools(395);Pause();
                Check(w.ToolsOnRight && FindPart<DockPanel>(w,"WorkspaceDock").Bounds.Width>=394 && w.Shapes==dialog && live.SetEquals(dialog.Output.Keys),"Dock right and stretch with live preview");
                Snap(w,Path.Combine(folder,"dock-right.png"));
                w.TestSwitchChoice=canApply=>canApply?2:-1;
                ClickMode(w.BuildMode);Pump(w.WorkspaceSwitch);
                Check(w.Shapes==dialog && w.PaintMode.IsChecked==true && live.SetEquals(dialog.Output.Keys),"Keep editing when switching tabs preserves draft");
                w.TestSwitchChoice=null;
                w.SwapDockSides();w.ResizeTools(312);
                int prompts=0;
                MainWindow.TestDiscardChoice=()=>{prompts++;return Task.FromResult(false);};
                try
                {
                    w.TestKey(Avalonia.Input.Key.Escape);Pause();
                    Check(prompts==1 && w.Shapes==dialog && live.SetEquals(dialog.Output.Keys),"Keep editing preserves preview on Escape");
                    ClickMode(dialog.CancelPreviewButton);
                    Check(prompts==2 && w.Shapes==dialog && live.SetEquals(dialog.Output.Keys),"Cancel button protects the same preview");
                }
                finally {MainWindow.TestDiscardChoice=null;}
                ClickMode(w.CanvasLayout);
                Check(w.Shapes==dialog && live.SetEquals(dialog.Output.Keys) && w.CanvasLayout.IsChecked==true,"Layout switch retains live stroke");
                Snap(w,Path.Combine(folder,"canvas.png"));
                w.TestKey(Avalonia.Input.Key.Tab);Pause();
                var compact=FindPart<Button>(w,"CompactApply");
                Check(compact?.IsEffectivelyVisible==true && compact.IsEnabled && live.SetEquals(dialog.Output.Keys),"Settings can be hidden without losing Apply");
                Snap(w,Path.Combine(folder,"compact.png"));
                ClickMode(w.LibraryLayout);
                var path=dialog.Output.Keys.ToHashSet();
                Check(dialog.ApplyButton.IsEnabled && path.Count>16,"Freehand preview uses stroke width");
                dialog.Shape.SelectedIndex=1;
                Drag(map,10,5,15,19,true); Pump(dialog.Pending);
                Check(dialog.Output.Count>0 && dialog.Output.Count<path.Count,"Right-drag rectangle subtracts from preview");
                dialog.UndoMask(); Pump(dialog.Pending);
                Check(path.SetEquals(dialog.Output.Keys),"Undo restores the original preview");
                dialog.Shape.SelectedIndex=2;
                Drag(map,4,18,12,25); Pump(dialog.Pending);
                Check(dialog.Output.Count>path.Count,"Ellipse adds to preview");
                var tree=dialog._trees.First(t=>t[0,0]==174);
                int h=tree.GetLength(0),tw=tree.GetLength(1);
                log($"Tree {tw}x{h}: "+string.Join(",",tree.Cast<int>()));
                w.TestKey(Avalonia.Input.Key.Escape);Pause();
                Check(w.Shapes==null && untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Cancel leaves the field unchanged");
                ClickMode(w.PaintMode);
                Check(!w.Shapes.Instant && w.Shapes.Shape.SelectedIndex==2 && w.Shapes._size.Value==5,"Reopen with the same draft settings");
                w.Shapes.Shape.SelectedIndex=0;
                Drag(map,5,12,21,12); Pump(w.Shapes.Pending);
                w.TestSwitchChoice=canApply=>canApply?1:0;
                ClickMode(w.BuildMode); Pump(w.WorkspaceSwitch);
                Check(w.Shapes?.BuildWorkspace==true && untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Discard and switch changes no tiles");
                ClickMode(w.PaintMode);
                Drag(map,5,12,21,12); Pump(w.Shapes.Pending);
                w.TestSwitchChoice=canApply=>canApply?0:-1;
                ClickMode(w.GenerateMode);Pump(w.WorkspaceSwitch);
                w.TestSwitchChoice=null;
                Check(w.GenerateMode.IsChecked==true && !untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Apply and switch commits path");
                ClickMode(w.StampMode);
                Pump(w.UndoStep(true));Pause();
                Check(untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo after switching restores the field");
                w.TestKey(Avalonia.Input.Key.T); Pause();
                ClickMode(w.CanvasLayout);
                w.Shapes._instant.IsChecked=true;
                w.TestKey(Avalonia.Input.Key.Tab);Pause();
                Check(w.Shapes.Instant,"Direct strokes enabled");
                Drag(map,5,12,21,12); Pump(w.PaintCommit); Pause();
                Check(w.Shapes is {Inline:true} && !untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Release paints directly and keeps the brush");
                Snap(w,Path.Combine(folder,"direct.png"));
                w.Shapes._quick["Lake"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                w.TestKey(Avalonia.Input.Key.O); Pause();
                Check(w.Shapes.Style=="Lake" && w.Shapes.Shape.SelectedIndex==2,"Lake icon and ellipse shortcut");
                var beforeLake=(int[,])w.OpenTiles.Clone();
                map.TestPress(new(2,2),false);
                map.TestDrag(new(15,9));Pump(w.Shapes.Pending);Pause();
                Check(w.Shapes.Output.Count>0 && beforeLake.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Lake renders before direct commit");
                Snap(w,Path.Combine(folder,"live-lake.png"));
                map.TestRelease(new(15,9));Pump(w.PaintCommit);Pause();
                ClickMode(w.LibraryLayout);
                Check(w.Shapes.Style=="Lake" && !beforeLake.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Lake painted over the same map");
                Snap(w,Path.Combine(folder,"lake-direct.png"));
                w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control); Pump(w.PaintCommit); Pause();
                Check(beforeLake.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo lake keeps the path");
                w.TestKey(Avalonia.Input.Key.Y,KeyModifiers.Control); Pump(w.PaintCommit); Pause();
                Check(!beforeLake.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Redo lake");
                w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control); Pump(w.PaintCommit); Pause();
                w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); Pump(w.PaintCommit); Pause();
                Check(untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo direct paint");
                w.Shapes._quick["Biome brush"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(w.Shapes.Pending); Pause();
                Check(w.Shapes.Style=="Biome brush" && !w.Shapes.Instant,"Biome uses the on-map draft");
                Drag(map,3,3,22,20); Pump(w.Shapes.Pending); Pause();
                Check(w.Shapes.ApplyButton.IsEnabled && untouched.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Biome preview leaves the field intact");
                Snap(w,Path.Combine(folder,"biome-direct.png"));
                w.TestKey(Avalonia.Input.Key.Escape);Pause();
                Check(w.Tool==PaintTool.Pencil && w.Shapes==null,"Return from Paint to the Stamp pencil");
                w.TestSetBrush(tree);
                foreach(var c in new PixelPoint[]{new(3,11-h),new(10,10-h),new(5,16),new(10,22-h),new(18,22-h),new(24,20)})
                    Drag(map,c.X,c.Y,c.X,c.Y);
                var initial=(int[,])w.OpenTiles.Clone();
                var treeMarks=w.DecorModel.Depth.Values.SelectMany(d=>d.Values).Where(m=>m.Stamp!=null).Select(m=>m.Stamp).Distinct();
                Check(treeMarks.Count()>=6,"Separate identities for trees sharing a baseline");
                if(Environment.GetCommandLineArgs().Contains("--wild"))
                {
                    PaintShape("Cliff",2,new(15,1),new(28,13),"headland",true);
                    var run=w.ShapePaint();Pause();var win=w.Shapes;
                    win.Material.SelectedItem="Lake";win.Shape.SelectedIndex=0;win._size.Value=6;
                    win.CanvasMap.TestPress(new(0,14),false);
                    foreach(var pt in new PixelPoint[]{new(7,13),new(11,14),new(17,12),new(21,10),new(26,11)})win.CanvasMap.TestDrag(pt);
                    win.CanvasMap.TestRelease(new(29,14));Pump(win.Pending);Pause();
                    Check(win.ApplyButton.IsEnabled,"Preview broken shoreline");
                    win.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(run);Pause();
                    run=w.ShapePaint(); Pause();win=w.Shapes;win.Material.SelectedItem="Dirt path";win.Shape.SelectedIndex=0;win._size.Value=2;
                    win.CanvasMap.TestPress(new(0,27),false);
                    foreach(var pt in new PixelPoint[]{new(6,24),new(10,22),new(18,22),new(21,23)})win.CanvasMap.TestDrag(pt);
                    win.CanvasMap.TestRelease(new(29,19));Pump(win.Pending);Pause();
                    Snap(win,Path.Combine(folder,"branch.png"));
                    win.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(run);Pause();
                    PaintShape("Grove",1,new(0,0),new(29,29),"wild",true);
                    Check(w.Save(),"Save wild scene");Snap(w,Path.Combine(folder,"world.png"));
                    return;
                }
                PaintShape("Cliff",1,new(17,2),new(28,9),"mesa",true);
                PaintShape("Lake",1,new(1,10),new(28,15),"bank",true);
                Check(w.DecorModel.Depth.Values.SelectMany(d=>d.Values).Any(m=>m.Detail>=0),"Contact tiles generated");
                for(int style=0;style<3;style++)
                {
                    var task=w.ShapePaint(); Pause();var win=w.Shapes;
                    win.Material.SelectedItem="Lake";win.BankStyle.SelectedIndex=style;win.Refine.IsChecked=true;
                    Pump(win.Pending);Pause();
                    Check(win.BankStyle.IsVisible && (style==0?win.Extra.Count==0:win.Extra.Count>0),"Refine shore style "+style);
                    Check(Enumerable.Range(0,8).Select(win.WaveSample).Distinct().Count()==8 &&
                        win.WaveSample(0)==win.WaveSample(8),"Eight looping water phases for bank "+style);
                    Snap(win,Path.Combine(folder,"shore-"+style+".png"));
                    win.Close();Pump(task);Pause();
                }
                var tagged=w.DecorModel.Depth.Values.SelectMany(d=>d.Values).Where(m=>m.Surface>=0).ToArray();
                Check(tagged.Any(m=>m.Terrain=="auto:cliff" && m.Surface==0x1111) &&
                    tagged.Any(m=>m.Terrain=="auto:lake" && m.Surface==0x8888) &&
                    tagged.Any(m=>m.Terrain=="auto:lake" && Enumerable.Range(0,4).Any(q=>(m.Surface>>(4*q)&15)==9)),
                    "Solid, swimming and wading cells derived from rendered edges");
                Check(w.OpenTiles[12,24]<4096 && w.OpenUpper[10,23]>=65536,"Animated lake with separate rock foreground");
                var savedLand=(int[,])w.OpenTiles.Clone(); var savedCanopy=(int[,])w.OpenUpper.Clone();
                int slots=w.TilesModel.Count;
                PaintShape("Dirt path",1,new(1,21),new(28,22),"under-tree",false);
                Check(w.TilesModel.Count==slots && w.OpenTiles.Cast<int>().SequenceEqual(savedLand.Cast<int>()) && w.OpenUpper.Cast<int>().SequenceEqual(savedCanopy.Cast<int>()),"Cancel keeps both layers and tile allocations");
                PaintShape("Dirt path",1,new(1,21),new(28,22),"roots",true);
                Check(w.OpenTiles[21,15]>=65536 && w.OpenUpper[21,11]>=65536,"Root forks above a reusable custom road tile");
                Check(w.OpenTiles[23,24]==initial[23,24] && w.OpenUpper[21,25]>=65536,"Canopy remains intact above path");
                var painted=(int[,])w.OpenTiles.Clone();var over=(int[,])w.OpenUpper.Clone();
                Pump(w.UndoStep(true));Pause();
                Check(w.OpenTiles.Cast<int>().SequenceEqual(savedLand.Cast<int>()) && w.OpenUpper.Cast<int>().SequenceEqual(savedCanopy.Cast<int>()),"One undo restores ground and canopy");
                Pump(w.UndoStep(false));Pause();
                Check(w.OpenTiles.Cast<int>().SequenceEqual(painted.Cast<int>()) && w.OpenUpper.Cast<int>().SequenceEqual(over.Cast<int>()),"One redo restores custom tiles on both layers");
                PaintShape("Dirt path",1,new(6,16),new(7,28),"trunk",true);
                Check(w.OpenTiles[17,5]!=initial[17,5] && w.OpenTiles[17,8]!=initial[17,8],"No sliced tree on trunk hit");
                PaintShape("Grove",1,new(0,0),new(29,29),"valley",false);
                Check(w.Save(),"Save blended tiles");
                var reopened=new MainWindow(new GameDataChoice("Test","",assets)){ Width=1400,Height=860 };
                reopened.Show();Pump(reopened.Ready);Pump(reopened.Open(reopened.OpenNode));Pause();
                Check(reopened.OpenTiles.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && reopened.OpenUpper.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),"Reopen generated tiles and depth overlay");
                var savedFile=Directory.GetFiles(Path.Combine(Path.GetDirectoryName(assets),"zelda3_tilesets")).Single();
                var savedSet=reopened.World.Tilesets.Single();
                var kept=MainWindow.CutTiles(reopened.TilesetFile(savedSet));
                Check(savedFile.EndsWith(".tfblend") && kept.Count>over.Cast<int>().Max()-65536,"Reopen saved blend sheet");
                var made=w.OpenPicture.TilePictures.Where(t=>t.Key is >=65536 and <0x20000).ToArray();
                Check(made.Length>0 && made.All(t=>kept[t.Key-65536].AsSpan().SequenceEqual(t.Value)),"The blended tiles come back pixel for pixel, no picture in the project");
                Snap(reopened,Path.Combine(folder,"reload.png"));reopened.Close();
                GivenToOthers(w,folder,made,Check,Pause);
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--corners"))
            {
                void Sketch(string style,int width,string name,bool apply,params PixelPoint[][] lines)
                {
                    var task=w.ShapePaint(); Pause(); var win=w.Shapes;
                    win.Material.SelectedItem=style; win.Shape.SelectedIndex=0;
                    win._size.Value=width;
                    foreach(var line in lines)
                    {
                        win.CanvasMap.TestPress(line[0],false);
                        foreach(var p in line.Skip(1))win.CanvasMap.TestDrag(p);
                        win.CanvasMap.TestRelease(line[^1]);
                    }
                    Pump(win.Pending);Pause();
                    Check(win.Style==style && win.ApplyButton.IsEnabled,"Preview "+name);
                    Snap(win,Path.Combine(folder,name+".png"));
                    if(name=="switchback")
                    {
                        win.CanvasMap.Scale=2.7;Pause();
                        Snap(win,Path.Combine(folder,"close-bend.png"));
                    }
                    if(apply)win.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));else win.Close();
                    Pump(task); Pause();
                }
                PixelPoint[][] bends = [
                    [new(3,20),new(3,17),new(9,11),new(17,11),new(23,5),new(26,5)],
                    [new(16,11),new(20,15),new(20,16)] ];
                Sketch("Lake",5,"banks",false,bends);
                Sketch("Cliff",5,"ridges",false,bends);
                Sketch("Cliff",5,"switchback",false,[new PixelPoint(3,4),new(15,4),new(20,9),new(17,12),new(10,12),new(6,16),new(11,21),new(25,21)]);
                Sketch("Dirt path",2,"roads",false,bends);
                Sketch("Lake",5,"river",true,bends);
                Sketch("Dirt path",2,"footpath",true,
                    [new(1,9),new(5,9),new(10,4),new(17,4),new(18,3)],
                    [new(12,4),new(12,7)],
                    [new(2,26),new(9,26),new(12,23),new(18,23),new(26,15),new(26,10)],
                    [new(12,23),new(12,16),new(14,16)]);
                Sketch("Grove",7,"landscape",false,[new PixelPoint(9,18),new(9,20)],[new PixelPoint(4,4),new(4,4)],[new PixelPoint(25,24),new(25,26)]);
                Check(w.Save(),"Save corner test field");
                return;
            }
            if(Environment.GetCommandLineArgs().Contains("--terrain"))
            {
                int count=w.TilesModel.Count;
                PaintShape("Lake",2,new(1,1),new(15,13),"lake-preview",false);
                Check(count==w.TilesModel.Count && w.OpenTiles.Cast<int>().SequenceEqual(original.Cast<int>()),"Preview leaves tiles and map alone");
                PaintShape("Lake",2,new(1,1),new(15,13),"lake",true);
                int total=w.TilesModel.Count;
                var lake=(int[,])w.OpenTiles.Clone();
                Check(w.TilesModel.Types(lake[7,8]).All(v=>v==8) && lake[1,8]!=lake[7,8] && lake[0,8]==52,"Water inside the bank");
                Pump(w.UndoStep(true));
                Check(w.TilesModel.Count==count && w.OpenTiles.Cast<int>().SequenceEqual(original.Cast<int>()),"Undo restores edge slots and map");
                Pump(w.UndoStep(false));
                Check(w.TilesModel.Count==total && w.OpenTiles.Cast<int>().SequenceEqual(lake.Cast<int>()),"Redo restores edge slots and map");
                PaintShape("Cliff",2,new(17,1),new(28,14),"cliff",true);
                PaintShape("Dirt path",0,new(2,24),new(27,19),"trail",true);
                int oldEdge=w.OpenTiles[18,20];
                PaintShape("Dirt path",0,new(20,16),new(19,28),"join",true);
                Check(w.OpenTiles[18,20] is 198 or 171 && oldEdge!=w.OpenTiles[18,20],"Path intersection replaces former edge");
                Check(w.Save(),"Save terrain");
                var test=new MainWindow(new GameDataChoice("Test","",assets)){ Width=1400,Height=860 };
                test.Show();Pump(test.Ready);Pump(test.Open(test.OpenNode));
                Check(test.TilesModel.Count==w.TilesModel.Count && test.OpenTiles.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Reopen custom edges");
                Check(test.DecorModel.Depth.Values.Any(m=>m.Values.Any(v=>v.Terrain=="auto:lake")),"Reopen terrain tags");
                var previous=w;
                w=test; w.ShowTab(SideTab.Place); w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Pencil);
                PaintShape("Lake",2,new(4,9),new(12,17),"extend",true);
                Check(w.OpenTiles[13,8]!=lake[13,8],"Rebuild former shoreline");
                PaintShape("Grove",1,new(0,0),new(29,29),"terrain",false);
                log("Added "+(w.TilesModel.Count-count)+" tiles");
                test.Close(); w=previous;
                return;
            }
            PaintShape("Grove",2,new(0,0),new(26,19),"grove",false);
            Check(w.OpenTiles.Cast<int>().SequenceEqual(original.Cast<int>()),"Cancel preserves field");
            PaintShape("Dirt path",0,new(2,21),new(27,25),"path",true);
            Check(!w.OpenTiles.Cast<int>().SequenceEqual(original.Cast<int>()),"Path applied");
            Pump(w.UndoStep(true)); Check(w.OpenTiles.Cast<int>().SequenceEqual(original.Cast<int>()),"Undo whole path");
            Pump(w.UndoStep(false));
            PaintShape("Grove",2,new(1,1),new(28,27),"combined",true);
            Check(w.Save(),"Save combined shapes");
            foreach(int look in new[]{0,3,0x5b})
            {
                int id=w.MakeField("Style "+look,0,32,30,look);
                var next=Find(w.Maps,MapKind.Field,id);
                Pump(w.Open(next));Pause();
                PaintShape("Local ground",2,new(1,1),new(28,22),"style"+look,false);
                if(look!=3) PaintShape("Lake",2,new(1,1),new(16,13),"water"+look,false);
                PaintShape("Cliff",1,new(4,4),new(18,16),"ledge"+look,false);
                PaintShape("Dirt path",0,new(2,8),new(19,14),"path"+look,false);
            }
        }
        else
        {
            var room=Find(w.Maps,MapKind.Room,0x12); Pump(w.Open(room));Pause(); w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Select);
            var start=w.RoomModel.Get(room.Id);
            PaintShape("Floor · Room surface",1,new(18,12),new(33,27),"floor",false);
            PaintShape("Pillared hall",1,new(18,12),new(43,37),"hall",true);
            Check(w.RoomModel.Get(room.Id).Objects[0].Count>start.Objects[0].Count,"Native walls placed");
            Pump(w.UndoStep(true));Pause(); Check(start.SameAs(w.RoomModel.Get(room.Id)),"Undo hall");
            PaintShape("Columns",1,new(10,12),new(28,28),"columns",true);
            var chosen=w.RoomItems.Where(i=>i.Layer==0 && i.Kind==RoomItemKind.Object && i.Index>=start.Objects[0].Count).Take(2).ToList();
            Check(chosen.Count==2,"Native columns");
            w.TestGroupSelection(chosen); Pump(w.CaptureGroup("Pair"));Pause();
            log($"Group {w.ActiveGroup?.Name}, tool {w.Tool}, ghost {w.GhostShown}");
            Check(w.ActiveGroup!=null && w.ActiveGroup.Parts.Count==2 && w.GhostShown,"Two room pieces captured with preview");
            int initial=w.RoomModel.Get(room.Id).Objects[0].Count;
            var group=w.ActiveGroup;
            Drag(map,3,35,3+group.Width,35); Pause();
            Check(w.RoomModel.Get(room.Id).Objects[0].Count==initial+4,"Room stamp repeated twice in one stroke");
            Drag(map,3,34,3,34);Pause();
            var runs=w.DecorModel.Runs[$"{room.Id}/0"];
            Check(runs.Select(s=>s.Foot).SequenceEqual(runs.Select(s=>s.Foot).Order()),"Room groups sorted by base");
            Check(w.Save() && DecorBook.Beside(assets).Groups.Any(g=>g.Name=="Pair"),"Room stamp saved");
            Pump(w.UndoStep(true));Pause();Check(w.RoomModel.Get(room.Id).Objects[0].Count==initial+4,"Undo room stamp");
        }
        log("BRUSH TEST COMPLETE");
    }

    // A map with blended tiles copied, widened, in a file of its own, then the whole game shared and received: the same
    // tiles each time, and never a picture of them.
    private static void GivenToOthers(MainWindow w,string folder,KeyValuePair<int,uint[]>[] made,Action<bool,string> check,Action pause)
    {
        bool Shown(MainWindow m,int[,] tiles,int[,] upper)
        {
            for(int y=0;y<tiles.GetLength(0);y++)for(int x=0;x<tiles.GetLength(1);x++)
                if(m.OpenTiles[y,x]!=tiles[y,x] || m.OpenUpper[y,x]!=upper[y,x])return false;
            return made.All(t=>m.OpenPicture.TilePictures.TryGetValue(t.Key,out var p) && p.AsSpan().SequenceEqual(t.Value));
        }
        void Go(MainWindow m,int map){var n=FindNode(m,MapKind.Field,map);m.Select(n);Pump(m.Open(n));pause();}
        var tiles=(int[,])w.OpenTiles.Clone();var upper=(int[,])w.OpenUpper.Clone();
        int maps=w.World.Maps.Count,from=w.World.Maps.Single(m=>m.Tileset!=0).Id;
        int copy=w.CopyField(from);pause();Go(w,copy);
        check(w.World.Tilesets.Count==1 && Shown(w,tiles,upper),"A copied map keeps its blended tiles");
        var c=w.World.Map(copy);int width=c.Width+9;
        w.ChangeField(copy,c.Name,c.Folder,width,c.Height+5,c.Look,c.Music,c.Weather);pause();Go(w,copy);
        check(w.World.Map(copy).Width==width && Shown(w,tiles,upper),"Widened, it keeps them where they were");
        w.TestSharePath=Path.Combine(folder,"blend.tfmap");
        Pump(w.TestExportMap());
        var alone=MainWindow.ReadShared(w.TestSharePath);w.TestSharePath=null;
        check(alone is {TilesetPicture:null,TilesetBlend.Length:>0},"The map's own file carries them, no picture");
        Pump(w.Import(alone,MainWindow.ImportTo.New));pause();
        check(w.World.Maps.Count==maps+2 && w.World.Tilesets.Count==2 && Shown(w,tiles,upper),"Imported as a new map: the same tiles");
        w.TestShareGamePath=Path.Combine(folder,"blend.tfgame");
        Pump(w.ShareMyGame());pause();
        using(var z=System.IO.Compression.ZipFile.OpenRead(w.TestShareGamePath))
        {
            var names=z.Entries.Select(e=>e.FullName).ToArray();
            check(names.Count(n=>n.EndsWith(".tfblend"))==2 && !names.Any(n=>n.EndsWith(".png") || n.EndsWith(".dat")),"The shared game holds the blended tiles, no picture nor game data");
        }
        string game=Path.Combine(folder,"roms","ROOT"),into=Path.Combine(folder,"blend-received");
        SharedGame.Install(w.TestShareGamePath,Path.Combine(game,"zelda3_assets.dat"),Path.Combine(game,"zelda3_assets.tables"),into,"zelda3_assets.dat","zelda3_assets.tables");
        var again=new MainWindow(new GameDataChoice("Received","",Path.Combine(into,"zelda3_assets.dat"))){Width=1400,Height=860};
        again.Show();Pump(again.Ready);Go(again,from);
        check(Shown(again,tiles,upper),"Received by another player: the same map");
        again.Close();
    }
}
