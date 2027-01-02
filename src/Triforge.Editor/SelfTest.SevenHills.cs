using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using System.Text.Json;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;
using MW=Triforge.Editor.Views.MainWindow;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void SevenHillTest(MW w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Wait()=>Pump(Task.Delay(140));
        void Image(string name){Wait();Snap(w,Path.Combine(folder,name+".png"));}
        void Click(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait();}
        var grid=w.MapGrid;
        w.DecorModel.Depth.Clear();
        var original=(int[,])w.OpenTiles.Clone();
        w.FitMap();
        MW.ShapeWindow d=null;
        void Brush(string name)
        {
            Click(w.PaintMode);d=w.Shapes;
            d.Material.SelectedItem=name;d.Shape.SelectedIndex=1;
            Pump(d.SamplesReady);Pump(d.Pending);
        }
        void Draw(int tool,int left,int top,int right,int bottom)
        {
            if(tool>=0)d.HillTool.SelectedIndex=tool;
            grid.TestPress(new(left,top),false);grid.TestDrag(new(right,bottom));Pump(d.Pending);
            grid.TestRelease(new(right,bottom));Pump(d.Pending);
        }
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Ready to apply "+d.Style);
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();
            Check(w.Shapes==null,"Applied "+d.Style);
        }
        Brush("Hills & ramps");
        Check(d.TerraceHeight.SelectedIndex==2,"Three-tier automatic default");
        for(int n=0;n<7;n++)Draw(n,1+n*2,1+n,28-n*2,28-n*2);
        Check(d.Output.Values.Select(m=>m.Rise).Distinct().Count()==7,"Seven individually painted shelves");
        Image("steps");
        d.UndoMask();Pump(d.Pending);
        Check(d.Output.Values.Max(m=>m.Rise)==6,"Local undo removes only the seventh stroke");
        Draw(0,0,0,29,29);Draw(6,0,0,29,29);
        grid.TestPress(new(0,0),true);grid.TestDrag(new(29,29));grid.TestRelease(new(29,29));Pump(d.Pending);
        Check(d.Output.Count==0,"Subtract leaves no orphaned high-ground tiles");
        d.TerraceHeight.SelectedIndex=6;
        Draw(MW.AutoTerrace,1,1,28,28);
        Check(d.Output.Values.Where(m=>m.Ramp && m.Surface==0).Select(m=>m.Rise).Distinct().Count()==7,"Auto ramp passes through seven terraces");
        Image("auto");
        d.UndoMask();Pump(d.Pending);
        Draw(6,2,2,27,21);
        var probe=Enumerable.Range(15,7).Select(y=>d.Output[new(10,y)]).ToArray();
        log("Wall masks "+string.Join(" ",probe.Select(m=>m.Surface.ToString("X4"))));
        Check(probe[0].Surface==0 && probe.Skip(1).All(m=>m.Surface>0),"The 85px face continues across six tile rows to a clear top");
        Check(probe.Skip(1).Select(m=>m.Tile).Distinct().Count()>=5,"Distinct layered front artwork");
        Image("sheer");
        Draw(MW.OpenRamp,13,13,16,24);
        Check(Enumerable.Range(14,8).All(y=>d.Output[new(14,y)].Surface==0),"Walkable ascent through the entire bluff");
        Draw(MW.CloseRamp,13,13,16,24);
        Check(d.Output[new(14,18)].Surface>0,"Reclosing a tall ramp restores collision");
        d.UndoMask();Pump(d.Pending);
        Check(d.Output[new(14,18)].Ramp && original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo ramp closure without changing saved ground");
        d.ShowSlopes.IsChecked=true;Pump(d.Pending);Image("walls");
        d.ShowSlopes.IsChecked=false;Pump(d.Pending);
        Commit();
        var hillMarks=w.DecorModel.ToJson();
        Pump(w.UndoStep(true));Wait();
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Map undo restores the original field");
        Pump(w.UndoStep(false));Wait();
        Check(w.DecorModel.ToJson()==hillMarks,"Map redo restores all elevation and collision marks");
        Check(w.Save(),"Save seven-level terrain");
        var map=w.World.Maps.Single(m=>m.Id==w.OpenNode.Id);
        var runtime=JsonSerializer.Deserialize<FieldTerrain.Book>(hillMarks);
        var cells=runtime.Depth[$"{0x100000+map.Id}/0/{map.Width}/{map.Height}"];
        int count=cells.Values.Max(m=>m.Tile)-BookMap.OwnBase+1;
        var sheet=new ModImage(16,16*count,new uint[256*count],16,16);
        var world=new ModWorld(null,"seven",0);
        var own=new OwnTiles();own.Add(0,sheet,[]);
        FieldTerrain.Attach(runtime,map,world,own,[]);
        int probes=0;
        foreach(var (key,mark) in cells.Where(k=>k.Value.Rise==7))
        for(int q=0;q<4;q++)
        {
            int x=(key&65535)*16+(q&1)*8,y=(key>>16)*16+(q>>1)*8;
            if(TileRegistry.Instance.OutdoorTile(world,x,y,255)!=((mark.Surface>>(q*4))&15))
                throw new Exception($"Runtime surface mismatch at {x}, {y}");
            probes++;
        }
        Check(probes>1000,$"Runtime tiles match all {probes} editor collision quadrants");
        Brush("Waterfalls");d.FallTool.SelectedIndex=1;
        Draw(-1,7,16,10,16);
        Check(d.Output.Values.Any(m=>m.Cascade is {} f && f.Foot-f.Lip>=80) &&
            d.Output.Keys.Select(p=>p.Y).Distinct().Count()==6,"Waterfall from the lip reaches the base");
        Image("cascade");
        Commit();
        var withFalls=w.DecorModel.ToJson();
        Check(w.Save(),"Save seven-level field with waterfall");
        var reload=new MW(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(withFalls==reload.DecorModel.ToJson() && w.OpenTiles.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()),"Save and reopen preserves the bank, ramp and falls");
        reload.FitMap();Wait();Snap(reload,Path.Combine(folder,"reopened.png"));reload.Close();
        Pump(w.UndoStep(true));Wait();
        Brush("Hills & ramps");Draw(MW.FlattenHill,0,0,29,29);
        Check(d.Output.Values.All(m=>m.Rise==0 && m.Tile==52),"Flatten restores the source under all seven levels");
        Click(d.CancelPreviewButton);
        Pump(w.UndoStep(true));Wait();
        CaveFrontRules(log);

        w.OpenGenerator();d=w.Shapes;Pump(d.Pending);
        Check(d.Sliders["Height"].Maximum==7 && d.Sliders["Height"].Value<=3,"Old preset default with a seven-tier range");
        d.Climate.SelectedIndex=5;d.Sliders["Hill frequency"].Value=100;
        d.Sliders["Rivers"].Value=d.Sliders["Lake size"].Value=d.Sliders["Connections"].Value=0;
        d.Sliders["Steepness"].Value=d.Sliders["Ramps"].Value=100;d.Sliders["Height"].Value=7;
        d.Sliders["Cliffs"].Value=0;d.Sliders["Region size"].Value=100;
        Pump(d.Pending);Image("generator7");
        int max=d.Output.Values.Max(m=>m.Rise);
        Check(max>3 && d.Output.Values.Any(m=>m.Ramp && m.Rise>3 && m.Surface==0),$"Terrain preview reaches tier {max} with an upper ramp");
        w.FinishGenerator(false);Wait();

        var settings=new MW.WorldGeography(Hills:95,HillSize:130,TierSpacing:50,MaxTier:7,RampCount:3,Vines:0,Trees:0,Plants:0,Rocks:0);
        Check(settings.Valid && !(settings with{MaxTier=8}).Valid && new MW.WorldGeography().MaxTier==2,"World preset bounds and default");
        var planner=new MW.ShapeWindow(w,studio:true);
        var light=planner.PlanContinent(3,3,42173,50,40,landscape:settings);
        var dark=planner.PlanContinent(3,3,42173,50,40,light,landscape:settings);
        foreach(var plan in new[]{light,dark})
        {
            int peak=plan.Rise.Cast<int>().Max();
            Check(peak==7 && plan.Ramps.Any(p=>plan.Rise[p.Y,p.X]==7) &&
                plan.Road.All(p=>plan.Rise[p.Y,p.X]==0),$"{(plan.Dark?"Dark":"Light")} World reaches tier {peak} with a ramp and clear roads");
            var paint=new MW.ShapeWindow(w,studio:true,continent:plan);
            Pump(paint.DrawContinent(plan,0,_=>{}));
            Check(plan.Ramps.All(p=>paint.Output[p].Surface==0 && paint.Output[p].Ramp),"All generated ramp entrances are clear");
            var image=new Picture(plan.Width*16,plan.Height*16);
            for(int n=0;n<plan.Columns*plan.Rows;n++)
            {
                var o=plan.Origin(n);
                var (art,_)=paint.PreviewRegion(plan,new MW.Sheet(n,"",0,0,plan.Wide(n),plan.Tall(n)));
                for(int y=0;y<art.Height;y++)
                    Array.Copy(art.Bgra,y*art.Width*4,image.Bgra,((o.Y*16+y)*image.Width+o.X*16)*4,art.Width*4);
            }
            using var full=Bitmaps.From(image);
            SavePng(full,Path.Combine(folder,plan.Dark?"dark.png":"light.png"));
            paint.CanvasMap.Bitmap?.Dispose();paint.Close();
        }
        planner.Close();
        foreach(bool wall in new[]{false,true})
        {
            var a=new MW.Continent(1,1,143,48,48){Geography=settings};
            foreach(var p in a.Cells(0))a.Soil[p.Y,p.X]=9;
            var paint=a.Cells(0).Where(p=>p.X>=4 && p.X<=43 && p.Y>=4 && p.Y<=43)
                .ToDictionary(p=>p,p=>new MW.Guide(Height:7,Sheer:wall));
            a.Sculpt(new(paint,[],143),[]);
            Check(a.Rise[43,24]==(wall?7:1) && a.Rise[24,24]==7,"World brush honors "+(wall?"sheer faces":"stepped tiers"));
            if(!wall)Check(a.Rise[42,24]==1 && a.Rise[41,24]==2,"Broad stepped brush leaves exposed shelves");
            var draw=new MW.ShapeWindow(w,studio:true,continent:a);
            Pump(draw.DrawContinent(a,0,_=>{}));
            var (art,_)=draw.PreviewRegion(a,new MW.Sheet(0,"",0,0,a.Width,a.Height));
            using var full=Bitmaps.From(art);
            SavePng(full,Path.Combine(folder,wall?"world-wall.png":"world-steps.png"));
            var seen=new HashSet<PixelPoint>();
            var wave=new Queue<PixelPoint>();wave.Enqueue(new(24,46));
            while(wave.TryDequeue(out var p))
            {
                if(!draw.Output.TryGetValue(p,out var m) || m.Surface>0 || !seen.Add(p))continue;
                foreach(var q in MW.Continent.Adjacent(p))wave.Enqueue(q);
            }
            Check(a.Ramps.Count>=2 && seen.Contains(new(24,24)),"Walk from the plain to the world sketch summit");
            draw.CanvasMap.Bitmap?.Dispose();draw.Close();
        }
    }
}
