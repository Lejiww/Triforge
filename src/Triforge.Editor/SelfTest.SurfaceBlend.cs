using Avalonia;
using Avalonia.Input;
using System.IO.Compression;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.RomData;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void SurfaceBlendTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        int passed=0;
        void Check(bool ok, string name)
        {
            log($"surface blends: {(ok?"OK":"FAILED")} {name}");
            if(!ok)throw new InvalidOperationException(name);
            passed++;
        }
        void Settle()=>Pump(Task.Delay(700));
        var syntheticGround=Enumerable.Repeat(0xff406020u,256).ToArray();
        var syntheticSurface=Enumerable.Repeat(0xff2060b0u,256).ToArray();
        var recipe=new SurfaceRecipe(44,52,198,511,0);
        uint[] Source(int look,int tile)=>tile==52?syntheticGround:syntheticSurface;
        Check(recipe.Render(Source).SequenceEqual(syntheticSurface),"solid interior uses the local material");
        var corner=recipe with { Mask=16 };
        var px=corner.Render(Source);
        Check(px.Contains(syntheticGround[0]) && px.Contains(syntheticSurface[0]) && px.Distinct().Count()>2,"original interpolated mask and shaded lip");
        Check(corner.Render(Source).SequenceEqual(px),"deterministic generation");
        bool refused=false;
        try { (recipe with {Algorithm=999}).Render(Source); } catch(InvalidDataException) {refused=true;}
        Check(refused,"unknown recipe version rejected");
        refused=false;
        try { recipe.Render((_,_)=>null); } catch(InvalidDataException) {refused=true;}
        Check(refused,"missing local material rejected without writing pixels");

        var field=FindNode(w,MapKind.Field,1);
        w.Select(field); Pump(w.Open(field)); Settle();
        w.SetLayer(EditLayer.Lower);
        var grid=w.MapGrid;
        void Drag(PixelPoint a,PixelPoint b)
        {
            grid.TestPress(a,false);grid.TestDrag(b);grid.TestRelease(b);Settle();
        }
        int[,] Copy()=>(int[,])w.OpenTiles.Clone();
        bool Same(int[,] a,int[,] b)=>a.Cast<int>().SequenceEqual(b.Cast<int>());
        int ground=w.OpenTiles[0,0], material=198;
        log($"surface sample ground {ground}, material {material}");
        w.SetTool(PaintTool.Pencil);w.TestSetBrush(new[,]{{ground,material}});
        Drag(new(25,25),new(25,25));
        grid.TestButton(MouseButton.Right,new(25,25));grid.TestMove(new(26,25));grid.TestUp(new(26,25));
        Pump(w.UndoStep(true));Settle();
        Check(w.Brush.GetLength(1)==2 && w.Brush[0,1]==material,"actual two-tile sample picked");
        Check(w.Save(),"baseline saved");
        var baseline=File.ReadAllBytes(assets);
        var original=Copy();long before=w.JournalPosition;
        w.SetTool(PaintTool.Surface);
        Check(w.ToolEnabled(PaintTool.Surface),"surface brush enabled on a project field");
        Drag(new(3,3),new(12,3));
        var first=Copy();
        Check(first[4,7]>=BookMap.OwnBase && w.JournalPosition==before+1,"first stroke is connected and one undo step");
        var set=w.World.Tilesets.Single(t=>t.Id==w.World.Map(1).Tileset);
        Check(set.Picture==null && set.Surfaces.Count>0 && set.Surfaces.All(r=>r.Valid),"only recipe metadata attached");
        Snap(w,Path.Combine(folder,"Surface-Blend-Actual-Editor.png"));
        Drag(new(12,4),new(12,12));
        var joined=Copy();
        Check(joined[10,13]>=BookMap.OwnBase && first[5,13]!=joined[5,13],$"later stroke reconnects existing edges (new={joined[10,13]} old={first[5,13]} new edge={joined[5,13]})");
        Check(joined[15,15]==original[15,15],"start protected");
        Pump(w.UndoStep(true));Settle();
        Check(Same(first,Copy()),"undo second stroke restores map and recipe IDs");
        Pump(w.UndoStep(true));Settle();
        Check(Same(original,Copy()) && w.World.Map(1).Tileset==0,"undo first stroke removes generated tileset");
        Pump(w.UndoStep(false));Pump(w.UndoStep(false));Settle();
        Check(Same(joined,Copy()),"redo recreates identical map");
        w.SetTool(PaintTool.Surface);
        w.SurfacePicker.SelectedIndex=1; // original dirty grass
        Drag(new(3,19),new(10,19));
        var firstRegion=Copy();
        var regionSet=w.World.Tilesets.Single();
        Check(firstRegion[20,6]>=BookMap.OwnBase && regionSet.Surfaces[firstRegion[20,6]-BookMap.OwnBase].Material==32,
            "original dirty-grass preset painted from local texture");
        w.SurfacePicker.SelectedIndex=3; // original rocky ground
        Drag(new(8,21),new(18,21));
        var secondRegion=Copy();
        regionSet=w.World.Tilesets.Single();
        var edge=regionSet.Surfaces[secondRegion[21,9]-BookMap.OwnBase];
        Check(edge.Algorithm==2 && edge.Region.Contains("32") && edge.Region.Contains("34"),"original quadratic blend connects different materials");
        w.SurfacePicker.SelectedIndex=5; // original sand
        Drag(new(12,24),new(22,24));
        w.SurfacePicker.SelectedIndex=4; // original gravel
        Drag(new(20,18),new(25,19));
        w.SurfacePicker.SelectedIndex=2; // original dry dirt
        Drag(new(3,25),new(7,25));
        w.SurfacePicker.SelectedIndex=6; // original mud
        Drag(new(20,13),new(25,13));
        regionSet=w.World.Tilesets.Single();
        Check(Enumerable.Range(32,6).All(code=>regionSet.Surfaces.Any(r=>r.Algorithm==2&&r.Material==code)),
            "all six original surface palettes reconstructed");
        w.SurfacePicker.SelectedIndex=7;
        Drag(new(10,22),new(10,22));
        var restoredGround=Copy();
        Check(restoredGround[23,11]==ground,"local ground restoration recalculates surrounding blend");
        Pump(w.UndoStep(true));Settle();Pump(w.UndoStep(false));Settle();
        Check(Same(restoredGround,Copy()),"restore-ground is one undo and redo step");
        joined=Copy();
        w.SurfacePicker.SelectedIndex=3;
        w.FitMap();Settle();
        Snap(w,Path.Combine(folder,"Surfaces-And-Blends-Actual-Editor.png"));
        Check(w.Save(),"surface project saved");
        Check(File.ReadAllBytes(assets).SequenceEqual(baseline),"native data file unchanged by blending");
        var dir=Path.GetDirectoryName(assets);
        Check(!Directory.Exists(Path.Combine(dir,BookTileset.Folder)),"no generated or derived PNG in saved project");
        var saved=WorldBook.Beside(assets);
        var recipes=saved.Tilesets.Single().Surfaces;
        var expected=GameEngine.Run(()=>SurfaceRecipe.RenderAll(recipes,SurfaceRecipe.LocalTile));Pump(expected);
        var runtime=GameEngine.Run(()=>SurfaceRecipe.Image(recipes));Pump(runtime);
        Check(runtime.Result.FrameCount>=recipes.Count && runtime.Result.GetPixels().Any(v=>v!=0),"runtime tileset reconstruction renders local art");
        // Map-only export currently supports native areas and rooms, not project fields.
        w.TestSharePath=Path.Combine(folder,"Surface-Map-Unsupported.tfmap");
        Pump(w.TestExportMap());
        Check(!File.Exists(w.TestSharePath),"existing map-only export refuses custom project fields; use .tfgame");
        w.TestSharePath=null;
        string shared=Path.Combine(folder,"Surface-Blend-Private-Test.tfgame");
        w.TestShareGamePath=shared;Pump(w.ShareMyGame());Settle();
        Check(File.Exists(shared) && w.LastShared!=null,"normal Share my game path produced archive");
        using(var z=ZipFile.OpenRead(shared))
        {
            var names=z.Entries.Select(e=>e.FullName).ToArray();
            Check(names.Contains("files/zelda3_world.json") && names.Contains("data.patch"),"portable project includes metadata");
            Check(!names.Any(n=>n.StartsWith("files/zelda3_tilesets/") || n.EndsWith(".png") || n.EndsWith(".dat")),"archive has no derived tile image or complete game data");
        }
        string root=Path.Combine(Path.GetDirectoryName(dir),"ROOT"), into=Path.Combine(folder,"surface-imported");
        SharedGame.Install(shared,Path.Combine(root,"zelda3_assets.dat"),Path.Combine(root,"zelda3_assets.tables"),into,"zelda3_assets.dat","zelda3_assets.tables");
        string received=Path.Combine(into,"zelda3_assets.dat");
        Check(File.ReadAllBytes(received).SequenceEqual(baseline),"imported data identical to saved baseline");
        var b=WorldBook.Beside(received);
        Check(b.Tilesets.Single().Surfaces.SequenceEqual(recipes) && b.Map(1).GetTiles().SequenceEqual(joined.Cast<int>()),"recipient has identical editable recipe map");
        var again=new MainWindow(new GameDataChoice("Imported surface project","",received)){Width=1400,Height=860};
        again.Show();Pump(again.Ready);var fn=FindNode(again,MapKind.Field,1);again.Select(fn);Pump(again.Open(fn));Settle();
        Check(Same(joined,again.OpenTiles),"fresh process window opens imported tiles");
        var restored=GameEngine.Run(()=>SurfaceRecipe.RenderAll(b.Tilesets.Single().Surfaces,SurfaceRecipe.LocalTile));Pump(restored);
        Check(restored.Result.Zip(expected.Result).All(p=>p.First.SequenceEqual(p.Second)),"reconstructed pixels match on import from local data");
        again.FitMap();Settle();
        Snap(again,Path.Combine(folder,"Surface-Blend-Reopened-Editor.png"));
        // Run the actual startup loader on the imported game's own data, not only the renderer.
        var runtimeRegistered=GameEngine.Run(()=>
        {
            if(!WorldBook.Apply(received)||WorldBook.WorldOf(1)==null)return false;
            var registry=Triforge.Api.Game.World.Tiles;
            var field=registry.GetType().GetField("s_outPictures",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var entries=(System.Collections.IDictionary)field.GetValue(registry);
            var maps=(Array)entries[(WorldBook.WorldOf(1),false)];
            return maps!=null && ((System.Collections.IDictionary)maps.GetValue(1)).Count==4*joined.Cast<int>().Count(id=>id>=BookMap.OwnBase);
        });
        Pump(runtimeRegistered);
        Check(runtimeRegistered.Result,"actual game-start loader places every generated surface into its native ground layer");
        again.SetLayer(EditLayer.Lower);again.SetTool(PaintTool.Surface);again.TestSetBrush(new[,]{{ground,material}});
        again.MapGrid.TestPress(new(12,13),false);again.MapGrid.TestRelease(new(12,13));Settle();
        Check(again.OpenTiles[14,13]>=BookMap.OwnBase && again.OpenTiles[15,15]==original[15,15],"recipient can continue painting original surface");
        again.SetLayer(EditLayer.Upper);
        Check(!again.ToolEnabled(PaintTool.Surface),"upper layer refuses blend painting");
        again.Close();
        log($"surface blends: {passed} OK, 0 FAILED");
    }
}
