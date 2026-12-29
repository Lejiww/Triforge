using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.LogicalTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void DarkClassicTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string text){log((ok?"PASS ":"FAIL ")+text);if(!ok)throw new Exception(text);}
        void Wait()=>Pump(Task.Delay(180));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        w.DecorModel.Depth.Clear();
        var original=(int[,])w.OpenTiles.Clone();
        var action=w.ShapePaint();Wait();var d=w.Shapes;
        void Ready(){Pump(d.Pending);Wait();Pump(d.Pending);}
        void Stroke(int x,int y,int right,int bottom)
        {
            d.Shape.SelectedIndex=1;
            d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(right,bottom));d.CanvasMap.TestRelease(new(right,bottom));Ready();
        }
        Check(d.ClassicDark,"Paint defaults to Classic");
        d.Material.SelectedItem="Biome brush";d.Species.SelectedIndex=19;Stroke(3,3,6,7);
        Check(d.ApplyButton.IsEnabled && d.Output.Values.Count(m=>m.Stamp!=null)>10,"Paint a complete native tree");
        Check(d.Output.Values.Count(m=>m.Tile!=m.Under)==2 && d.Output.Values.All(m=>m.Crown>=0 && m.Foot==8),"Only two tree feet are solid, canopy shares sorting base");
        var after=d.DarkTreePicture();Png.Write(Path.Combine(folder,"tree-after-classic.png"),after,64,80);
        var native=Png.Read(Path.Combine(folder,"tree-native-alpha.png")).Px;
        var before=Png.Read(Path.Combine(folder,"tree-before-mask.png")).Px;
        int restored=Enumerable.Range(0,after.Length).Count(i=>after[i]!=0 && before[i]==0);
        Check(restored>100 && after.Where(c=>c!=0).All(c=>native.Contains(c)),"Native root colors restored without recoloring ("+restored+" pixels)");
        Check(after[79*64]==0 && after[79*64+63]==0 && after[70*64+32]!=0,"Exterior ground transparent while central trunk remains");
        foreach(var (p,m) in d.Output)
        {
            var tile=d.GroundPixels(m.Crown);
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
                CheckPixel(tile[y*16+x]==after[((p.Y-3)*16+y)*64+(p.X-3)*16+x]);
        }
        void CheckPixel(bool ok){if(!ok)throw new Exception("Paint and thumbnail pixels differ");}
        log("PASS Native tree thumbnail and painted pieces match every pixel");
        SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"classic-tree-preview.png"));Snap(d,Path.Combine(folder,"classic-paint.png"));
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Preview preserves source map");
        Click(d.ApplyButton);Pump(action);Wait();
        var painted=(int[,])w.OpenTiles.Clone();var upper=(int[,])w.OpenUpper.Clone();
        Pump(w.UndoStep(true));Wait();Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo restores untouched field");
        Pump(w.UndoStep(false));Wait();Check(painted.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Redo restores tree feet");
        Check(w.Save(),"Save Classic tree");
        var reload=new MainWindow(new GameDataChoice("Dark World Lab","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(Find(reload.Maps,MapKind.Field,1)));Wait();
        Check(painted.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()) && upper.Cast<int>().SequenceEqual(reload.OpenUpper.Cast<int>()),"Saved ground and transparent upper layer reopen identically");
        Snap(reload,Path.Combine(folder,"classic-tree-reopened.png"));
        reload.TestMapPng(Path.Combine(folder,"tree-lower.png"),Path.Combine(folder,"tree-upper.png"));reload.Close();

        int field=w.MakeField("Classic brush gallery",0,30,30,0x6c);Pump(w.Open(Find(w.Maps,MapKind.Field,field)));Wait();
        foreach(int brush in new[]{20,21,22,23,24,25,26,32})
        {
            action=w.ShapePaint();Wait();d=w.Shapes;d.Material.SelectedItem="Biome brush";d.Species.SelectedIndex=brush;
            Stroke(3,3,12,12);
            Check(d.ApplyButton.IsEnabled && d.Output.Count>0,"Classic brush "+brush);
            Check(d.Output.Values.All(m=>m.Terrain!="dark:pool" && m.Plant is not (19 or 20 or 21 or 22 or 24 or 25 or 32)),"Classic has native behavior without spectral hazards "+brush);
            if(brush is 20 or 32)Check(d.Output.Values.Any(m=>m.Surface==0x8888),"Native swimming collision");
            SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"classic-brush-"+brush+".png"));
            if(brush is 20 or 21 or 23)
            {
                Click(d.ApplyButton);Pump(action);Wait();
                action=w.ShapePaint(brush==20?"Reset ground":brush==21?"Shuffle vegetation":"Erase vegetation");Wait();d=w.Shapes;
                if(brush==20)
                {
                    Stroke(6,6,8,8);
                    Check(d.Output[new(7,7)].Terrain==null && d.Output[new(5,7)] is
                        {Terrain:"auto:lake",ClassicDark:true,WaterArt:true,Detail:>=0},"Cut and redraw Classic shoreline");
                }
                else if(brush==21)
                {
                    Stroke(3,3,12,12);
                    Check(d.Output.Count>0 && d.Output.Values.All(m=>m.ClassicDark && m.Plant is 5 or 6 &&
                        m.Tile==m.Under),"Shuffle painted Classic plants without changing their ground");
                }
                else
                {
                    Stroke(3,3,12,12);
                    Check(d.Output.Count==0 && d.Canopy.Count==0,"Vegetation eraser preserves Classic boulders");
                }
                d.Close();Pump(action);Wait();Pump(w.UndoStep(true));Wait();
                continue;
            }
            d.Close();Pump(action);Wait();
        }

        // The legacy Paint > Wilderness preview uses the same collection.
        action=w.ShapePaint();Wait();d=w.Shapes;d.Material.SelectedItem="Wilderness";d.Climate.SelectedIndex=8;Ready();
        Check(d.ApplyButton.IsEnabled && d.Output.Values.Any(m=>m.Plant==23),"Classic Wilderness grows native trees");
        Check(d.Output.Values.All(m=>m.Terrain!="dark:pool" && m.Plant is not (19 or 20 or 21 or 22 or 24 or 25 or 32)),"Classic Wilderness keeps native behavior");
        Snap(d,Path.Combine(folder,"classic-wilderness-8.png"));SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"classic-wilderness-map.png"));
        d.Close();Pump(action);Wait();
        MixedDarkGroundTest(w,folder,assets,log);
        field=w.MakeField("Classic generated terrain",0,30,30,0x6c);Pump(w.Open(Find(w.Maps,MapKind.Field,field)));Wait();
        w.OpenGenerator();d=w.Shapes;Ready();Check(d.ClassicDark,"Terrain Generate defaults to Classic");
        for(int climate=8;climate<=12;climate++)
        {
            d.Climate.SelectedIndex=climate;Ready();log("STATUS "+climate+" "+d.GeneratorStatus.Text+" cells="+d.Output.Count);
            Check(d.ApplyButton.IsEnabled && d.Output.Count>400,"Classic generated biome "+climate);
            Check(d.Output.Values.All(m=>m.Terrain!="dark:pool" && m.Plant is not (19 or 20 or 21 or 22 or 24 or 25 or 32)),"Native plants and water in generated biome "+climate);
            Check(d.Output.All(k=>k.Value.Terrain is not ("wild:tree" or "wild:plant") || !k.Value.Ramp && k.Value.Surface<=0),"Vegetation respects ramps and walls "+climate);
            SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"classic-generator-"+climate+".png"));
        }
        d.Climate.SelectedIndex=8;d.Sliders["Lake size"].Value=0;d.Sliders["Tree density"].Value=100;Ready();
        var classicPixels=d.CanvasMap.Bitmap;SavePng(classicPixels,Path.Combine(folder,"classic-generator-forest.png"));
        d.DarkCollection.SelectedIndex=1;Ready();
        Check(!d.ClassicDark && d.ApplyButton.IsEnabled,"Switch to Extended refreshes cached preview");
        SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"extended-generator-forest.png"));
        d.Climate.SelectedIndex=11;Ready();
        Check(d.Output.Values.Any(m=>m.Plant is 19 or 21 or 22 or 24 or 25),"Extended preserves crystal fen features");
        d.DarkCollection.SelectedIndex=0;d.Climate.SelectedIndex=8;Ready();
        Click(d.ApplyButton);Pump(w.GeneratorCommit);Wait();Check(w.Save(),"Save Classic generated map");

        var launch=w.OpenContinent();Wait();var world=w.WorldDialog;
        Check(world.Pair.IsChecked!=true && world.DarkCollection.SelectedIndex==0,"World stays opt-in and defaults to Classic");
        world.Across.SelectedIndex=0;world.Down.SelectedIndex=0;world.Extent.SelectedIndex=0;
        world.Seed.Value=42173;world.TitleBox.Text="Dark World Lab";world.Pair.IsChecked=true;
        world.Populate.IsChecked=false;Wait();
        Check(world.Night!=null && world.Night.Geography.ClassicDark,"Classic World plan");
        var controls=world.GetLogicalDescendants().OfType<Slider>().ToDictionary(s=>s.Name??Guid.NewGuid().ToString());
        controls["AtlasMaxTier"].Value=1;controls["AtlasTrees"].Value=70;controls["AtlasTreeGap"].Value=2;
        world.DarkCollection.SelectedIndex=1;for(int i=0;i<30 && (world.Night==null || world.Night.Geography.ClassicDark);i++)Wait();
        Check(!world.Night.Geography.ClassicDark,"Extended World plan");
        Check(world.Night.Geography.MaxTier==1 && world.Night.Geography.Trees==70 && world.Night.Geography.TreeGap==2,"Extended honors Height and Scenery controls");
        world.DarkCollection.SelectedIndex=0;for(int i=0;i<30 && (world.Night==null || !world.Night.Geography.ClassicDark);i++)Wait();
        Check(world.Night.Geography.MaxTier==1 && world.Night.Geography.Trees==70 && world.Night.Geography.TreeGap==2,"Classic honors Height and Scenery controls");
        var height=world.GetVisualDescendants().OfType<Button>().FirstOrDefault(b=>b.Content as string=="Height");
        var scenery=world.GetVisualDescendants().OfType<Button>().FirstOrDefault(b=>b.Content as string=="Scenery");
        Check(height!=null && scenery!=null,"Coordinated Height and Scenery tabs retained");
        world.ShowNight.IsChecked=true;Wait();Snap(world,Path.Combine(folder,"classic-world-settings.png"));
        Click(world.Generate);for(int i=0;i<1800 && world.Busy;i++)Wait();
        if(world.Failure!=null)throw world.Failure;
        Check(!world.Busy,"Generate Classic paired world");Pump(launch);Wait();
        var pairs=w.DecorModel.WorldPairs;Check(pairs.Count==4,"Four isolated portal pairs");
        foreach(var pair in pairs)
        {
            var dark=w.World.Map(pair.Dark);
            Check(dark.Overlay?.Kind is null or AtmosphereKind.None,"Classic world excludes custom atmospheric effects "+dark.Id);
            var marks=w.DecorModel.Depth[$"{MainWindow.FieldBase+dark.Id}/0/{dark.Width}/{dark.Height}"];
            Check(marks.Values.All(m=>m.Plant is not (19 or 20 or 21 or 22 or 24 or 25 or 32)),"Classic world contains native scenery "+dark.Id);
            var gate=w.BookModel.Events.Single(e=>e.Id==pair.Return);var transfer=gate.Pages.Single().Commands.Single();
            Check(transfer.Arg(1)==pair.Light && w.OppositeField(pair.Light)==pair.Dark,"Paired transition targets "+dark.Id);
            Pump(w.Open(Find(w.Maps,MapKind.Field,dark.Id)));Wait();Snap(w,Path.Combine(folder,"classic-world-map-"+dark.Id+".png"));
            w.TestMapPng(Path.Combine(folder,$"world-{dark.Id}-lower.png"),Path.Combine(folder,$"world-{dark.Id}-upper.png"));
        }
        Check(w.Save(),"Save separate playable Dark World lab project");
        File.WriteAllText(Path.Combine(folder,"lab-project.txt"),assets);
        log("PASS Classic Paint, Generate, World and Extended compatibility complete");
    }

    private static void MixedDarkGroundTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string text){log((ok?"PASS ":"FAIL ")+text);if(!ok)throw new Exception(text);}
        void Wait()=>Pump(Task.Delay(190));
        int field=w.MakeField("Classic and Extended ground",0,30,30,0x6c);Pump(w.Open(Find(w.Maps,MapKind.Field,field)));Wait();
        var action=w.ShapePaint();Wait();var d=w.Shapes;d.Material.SelectedItem="Blend biomes";d.Shape.SelectedIndex=1;d.RegionPicker.SelectedIndex=10;
        void Stroke(int x,int right){d.CanvasMap.TestPress(new(x,0),false);d.CanvasMap.TestDrag(new(right,29));d.CanvasMap.TestRelease(new(right,29));Pump(d.Pending);Wait();}
        Stroke(0,14);d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();
        action=w.ShapePaint();Wait();d=w.Shapes;d.Material.SelectedItem="Blend biomes";d.Shape.SelectedIndex=1;d.RegionPicker.SelectedIndex=10;d.DarkCollection.SelectedIndex=1;
        Stroke(15,29);
        Check(d.Output.Any(k=>k.Key.X==14 && k.Value.ClassicDark) && d.Output.Any(k=>k.Key.X==15 && !k.Value.ClassicDark),"Classic/Extended boundary preserves both saved identities");
        d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();Check(w.Save(),"Save mixed collections");
        var marks=w.DecorModel.Depth[$"{MainWindow.FieldBase+field}/0/30/30"];
        Check(marks[10<<16|10].ClassicDark && !marks[10<<16|20].ClassicDark,"Separate palette identities serialized");
        var reload=new MainWindow(new GameDataChoice("Mixed collections","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(Find(reload.Maps,MapKind.Field,field)));Wait();
        var saved=reload.DecorModel.Depth[$"{MainWindow.FieldBase+field}/0/30/30"];
        Check(saved[10<<16|10].ClassicDark && !saved[10<<16|20].ClassicDark,"Mixed collections survive reload");
        Snap(reload,Path.Combine(folder,"mixed-collections.png"));reload.Close();
    }
}
