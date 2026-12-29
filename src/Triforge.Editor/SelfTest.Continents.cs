using Avalonia;
using Avalonia.VisualTree;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void ContinentTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string message){log((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        void Pause()=>Pump(Task.Delay(90));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var prior=w.TestWorldJson();var priorEvents=w.BookModel.ToJson();var priorMarks=w.DecorModel.ToJson();
        var launch=w.OpenContinent();Pause();
        var d=w.WorldDialog;d.Extent.SelectedIndex=0;
        d.Seed.Value=42173;Pause();
        Check(d.Pair.IsChecked!=true && d.Night==null && d.Populate.IsChecked!=true && d.Requests==null &&
            d.Rates.All(r=>r.Value==0) && d.Residents.IsChecked!=true && d.WalkEdges.IsChecked!=true,
            "World defaults to geography and roads only");
        var a=d.Plan;
        var png=a.Overview();
        d.Seed.Value=52301;
        Check(!png.Bgra.SequenceEqual(d.Plan.Overview().Bgra),"Seed changes the land");
        d.Seed.Value=42173;
        Check(png.Bgra.SequenceEqual(d.Plan.Overview().Bgra),"Same seed recreates the map");
        Check(d.Move.IsChecked==false,"Keep the current starting map by default");
        d.Close();Pump(launch);Pause();
        Check(prior==w.TestWorldJson() && priorEvents==w.BookModel.ToJson() && priorMarks==w.DecorModel.ToJson(),"Cancel leaves existing work alone");

        void VerifyRoutes(MainWindow.Continent plan)
        {
            var seen=new HashSet<PixelPoint>{plan.Hubs[plan.Home]};
            var queue=new Queue<PixelPoint>(seen);
            while(queue.TryDequeue(out var p))
            foreach(var q in new PixelPoint[]{new(p.X-1,p.Y),new(p.X+1,p.Y),new(p.X,p.Y-1),new(p.X,p.Y+1)})
                if(plan.Road.Contains(q) && seen.Add(q))queue.Enqueue(q);
            var sea=new HashSet<PixelPoint>{new(0,0)};
            var mouth=new Queue<PixelPoint>(sea);
            while(mouth.TryDequeue(out var p))
            foreach(var q in new PixelPoint[]{new(p.X-1,p.Y),new(p.X+1,p.Y),new(p.X,p.Y-1),new(p.X,p.Y+1)})
                if(plan.Water.Contains(q) && sea.Add(q))mouth.Enqueue(q);
            if(plan.Dark)log($"River {plan.River.Count}, inland {plan.River.Except(sea).Count()}, roads {seen.Count}/{plan.Road.Count}, floods {seen.Intersect(plan.Water).Count()}, hills on road {seen.Count(p=>plan.Rise[p.Y,p.X]!=0)}, climates {plan.Soil.Cast<int>().Distinct().Count()}");
            Check(plan.River.Count>0 && plan.River.IsSubsetOf(sea) && seen.SetEquals(plan.Road) && plan.Hubs.All(seen.Contains) && !seen.Overlaps(plan.Water) &&
                seen.All(p=>plan.Rise[p.Y,p.X]==0) && plan.Soil.Cast<int>().Distinct().Count()>=4,
                $"{plan.Columns} × {plan.Rows}  ·  seed {plan.Seed}  ·  connected roads, varied terrain and dry clearings");
        }
        var trial=new MainWindow.ShapeWindow(w,studio:true);
        bool night=Environment.GetCommandLineArgs().Contains("--night-relief");
        if(night || Environment.GetCommandLineArgs().Contains("--relief"))
        {
            var original=trial.PlanContinent(5,3,42173,50,40,landscape:new(Contrast:0,Detail:0));
            var varied=trial.PlanContinent(5,3,42173,50,40);
            int Raised(MainWindow.Continent world)=>Enumerable.Range(0,world.Hubs.Length)
                .Count(n=>world.Cells(n).Any(p=>world.Rise[p.Y,p.X]>0));
            Check(Raised(varied)>Raised(original),$"Spread hills across regions ({Raised(original)} to {Raised(varied)})");
            var plain=trial.PlanContinent(5,3,42173,50,40,landscape:new(Hills:0,Contrast:100,Detail:100));
            if(night)plain=trial.PlanNight(plain);
            Check(!plain.Rise.Cast<int>().Any(v=>v>0),"Zero hill setting survives maximum local relief");
            if(Environment.GetCommandLineArgs().Contains("--world-studio"))
            {
                var frozen=trial.PlanContinent(5,3,79241,50,40,landscape:new(LayoutLock:42173));
                var target=night?trial.PlanNight(varied):varied;
                if(night)frozen=trial.PlanNight(frozen);
                Check(target.Road.SetEquals(frozen.Road) && target.Water.SetEquals(frozen.Water) &&
                    target.Soil.Cast<int>().SequenceEqual(frozen.Soil.Cast<int>()) &&
                    target.Rise.Cast<int>().SequenceEqual(frozen.Rise.Cast<int>()),"Hold terrain across scenery rolls");
            }
            int narrowRoad=0;
            void Render(string name,MainWindow.WorldGeography style)
            {
                var land=trial.PlanContinent(5,3,42173,50,40,landscape:style);
                if(night)
                {
                    var light=varied;
                    var before=light.Overview().Bgra;
                    land=trial.PlanContinent(5,3,light.Seed^0x576b1,50,40,light,landscape:style);
                    Check(before.SequenceEqual(light.Overview().Bgra),"Dark relief preserves Light terrain");
                    if(name=="default")Check(land.Overview().Bgra.SequenceEqual(trial.PlanNight(light).Overview().Bgra),"Reproducible night plan");
                }
                VerifyRoutes(land);
                if(name=="narrow")narrowRoad=land.Road.Count;
                if(name=="wide")Check(land.Road.Count>narrowRoad && land.Rise.Cast<int>().Any(v=>v>0),"Wide roads with isolated cliffs and no terraces");
                if(name=="fen")
                    foreach(var p in Enumerable.Range(0,land.Hubs.Length).SelectMany(land.Cells))
                        if(!land.Water.Contains(p))land.Soil[p.Y,p.X]=14;
                if(name=="lakes")
                {
                    var dry=night?trial.PlanContinent(5,3,land.Seed,50,40,varied,landscape:style with{Lakes=0}):
                        trial.PlanContinent(5,3,land.Seed,50,40,landscape:style with{Lakes=0});
                    Check(land.Water.Except(dry.Water).Count()>20,"Additional inland water with safe connections");
                }
                var draw=new MainWindow.ShapeWindow(w,studio:true,continent:land);
                try
                {
                    Pump(draw.DrawContinent(land,65,_=>{}));
                    var tops=draw.Output.Values.Where(m=>m.Rise>0).ToArray();
                    var doors=land.Ramps.Where(p=>draw.Output[p].Ramp).ToArray();
                    int clear=doors.Count(p=>draw.Output[new(p.X,p.Y-1)].Surface==0);
                    int woods=tops.Count(m=>m.Terrain=="wild:tree");
                    log($"HEIGHT {name} raised {tops.Length} planned {land.Ramps.Count} rendered {doors.Length} clear {clear} trees {woods}");
                    Check(clear==land.Ramps.Count && doors.All(p=>draw.Output[p].Surface==0),
                        "Planned ramps open through the whole front lip");
                    if(name=="wide")Check(clear>0,"Isolated cliffs with room for ramps have access");
                    Check(tops.Where(m=>m.Terrain=="wild:tree").All(m=>m.Surface==0 && !m.Ramp && m.HillBase>0),
                        "Raised stamps preserve terrain and avoid walls");
                    if(name=="high")Check(tops.Any(m=>m.Terrain=="wild:tree" && m.Tile!=m.Under && (!night || m.Plant==23)),
                        "Tree trunks grow on raised ground");
                    if(night)
                    {
                        Check(draw.Output.All(k=>land.Water.Contains(k.Key)==(k.Value.Terrain=="auto:lake")),"Water covers exactly the planned channels");
                        if(style.ClassicDark)Check(land.Water.All(p=>draw.Output[p].WaterArt && draw.Output[p].Detail>=0),"Classic water preserves native collision underneath its artwork");
                    }
                    if(name is not ("stands" or "narrow" or "wide" or "classic" or "fen" or "flowers" or "bare" or "lakes") && Environment.GetCommandLineArgs().Contains("--ages"))
                    {
                        var stands=draw.Output.Values.Where(m=>m.Terrain=="wild:tree" && m.Stamp!=null && (!night || m.Plant==23)).GroupBy(m=>m.Stamp).ToArray();
                        int young=stands.Count(g=>g.Count(m=>m.Tile!=m.Under)==1);
                        Check(stands.Length>0 && (style.Saplings==100?young==stands.Length:style.Saplings==0?young==0:young>0 && young<stands.Length),
                            $"{name} sapling trunks {young} of {stands.Length} trees");
                    }
                    var cover=draw.Output.Values.Where(m=>m.Terrain=="wild:plant").ToArray();
                    if(name=="stands")Check(draw.Output.Values.Any(m=>m.TreeDepth!=null && m.Stamp!=null),"Merged woodland preserves crown sorting");
                    if(name=="narrow")Check(cover.Length==0 && draw.Output.Values.All(m=>m.Terrain!="wild:tree"),"Zero coverage keeps required routes without scenery");
                    if(name=="wide")Check(draw.Output.Values.Any(m=>m.Plant==19 && m.Crown>=0 && m.Tile!=m.Under),"Crystal stamps have grounded bases");
                    if(name=="classic")Check(!draw.Output.Values.Any(m=>m.Plant is 19 or 24 or 25),"Classic excludes crystal and fen artwork");
                    if(name=="bare")Check(cover.Length==0,"Bare ground removes low plants including verges");
                    if(name=="lakes")Check(cover.Length>0 && cover.All(m=>m.Plant is not (5 or 21)),"Flowers off retains underbrush");
                    if(name=="flowers")Check(cover.Length>0 && cover.All(m=>m.Plant is 5 or 21),"Flower beds without underbrush or rocks");
                    if(name=="fen")Check(draw.Output.Values.Any(m=>m.Plant==25 && m.Tile!=m.Under && m.Crown>=0),"Extended fen mushroom trunks and caps");
                    int accents=draw.Output.Count(k=>k.Value.Rise>0 && k.Value.Plant>0);
                    Check((style.Detail==0 || name is "bare" or "flowers" or "lakes" or "fen" or "narrow" or "wide" || accents>0) && !draw.Output.Any(k=>k.Value.Plant>0 && (land.Road.Contains(k.Key) || k.Value.Ramp)),$"Terrace details {accents} avoid ramps and roads");
                    var mosaic=new Picture(land.Width*5,land.Height*5);
                    for(int n=0;n<land.Hubs.Length;n++)
                    {
                        var o=land.Origin(n);
                        var (art,_)=draw.PreviewRegion(land,new MainWindow.Sheet(n,"",0,0,land.Wide(n),land.Tall(n)));
                        if(n==7 || n==1){using var full=Bitmaps.From(art);SavePng(full,Path.Combine(folder,name+n+".png"));}
                        for(int y=0;y<land.Tall(n)*5;y++)for(int x=0;x<land.Wide(n)*5;x++)
                            Array.Copy(art.Bgra,4*((y*16/5)*art.Width+x*16/5),mosaic.Bgra,4*((o.Y*5+y)*mosaic.Width+o.X*5+x),4);
                        var cells=land.Cells(n).Where(p=>!land.Water.Contains(p)).ToList();
                        log($"{name} {n} dry {cells.Count} raised {cells.Count(p=>land.Rise[p.Y,p.X]>0)} biomes {cells.Select(p=>land.Soil[p.Y,p.X]).Distinct().Count()} plants {cells.Count(p=>draw.Output[p].Plant>0)}");
                    }
                    using var bitmap=Bitmaps.From(mosaic);SavePng(bitmap,Path.Combine(folder,name+".png"));
                }
                finally{draw.CanvasMap.Bitmap?.Dispose();draw.Close();}
            }
            if(Environment.GetCommandLineArgs().Contains("--ages"))
            {
                Render("mature",new(Saplings:0,Clearings:0));
                Render("young",new(Saplings:100,Clearings:0));
                Render("glades",new(Saplings:100,Clearings:85));
            }
            if(Environment.GetCommandLineArgs().Contains("--habitats"))
            {
                Render("lakes",new(Lakes:100,LakeSize:90,Flowers:0));
                Render("bare",new(BareGround:100));
                Render("flowers",new(Flowers:200,Underbrush:0,Rocks:0));
                if(night)Render("fen",new(ClassicDark:false,Trees:180));
            }
            if(Environment.GetCommandLineArgs().Contains("--world-studio"))
            {
                Render("stands",new(Trees:190,Stands:100));
                Render("narrow",new(RoadWidth:1,Coverage:0,Blend:0));
                Render("wide",new(RoadWidth:6,Branches:2,Hills:0,Cliffs:90,Crystals:85,ClassicDark:false,Spacing:20,Blend:100));
                if(night)Render("classic",new(Crystals:100,ClassicDark:true));
            }
            Render("default",new());
            if(night)Render("baseline",new(Contrast:0,Detail:0));
            Render("high",new(Hills:90,HillSize:70,MaxTier:3,TierSpacing:65,Coast:85,Rain:75,Rivers:4,Plants:180,Trees:150));
            return;
        }
        for(int c=2;c<=5;c++)for(int r=2;r<=5;r++)foreach(int level in new[]{0,50,100})
            VerifyRoutes(trial.PlanContinent(c,r,c*1187+r*799+level,level,100-level));
        var high=new MainWindow.WorldGeography(Hills:95,MaxTier:3,TierSpacing:50,RampCount:4,HillSize:130);
        var peaks=trial.PlanContinent(3,3,42173,50,40,landscape:high);
        VerifyRoutes(peaks);
        Check(peaks.Rise.Cast<int>().Max()==3 && peaks.Ramps.Count>0,"Three accessible tiers with ramps");
        var low=trial.PlanContinent(3,3,42173,50,40,landscape:high with {MaxTier=1});
        Check(low.Rise.Cast<int>().Max()==1,"Cap the hills at one level");
        var flat=trial.PlanContinent(3,3,42173,50,40,landscape:high with {Hills=0});
        Check(flat.Rise.Cast<int>().All(i=>i==0) && flat.Ramps.Count==0,"Flat worlds have no natural ramps");
        var sparse=trial.PlanContinent(3,3,42173,50,40,landscape:high with {RampCount=1});
        Check(peaks.Ramps.Count>sparse.Ramps.Count,"Add spaced ramps where the terrace permits");
        Check(System.Text.Json.JsonSerializer.Deserialize<MainWindow.WorldGeography>("{}")==MainWindow.WorldGeography.Standard,
            "Older presets inherit standard terrain detail");
        var bare=trial.PlanContinent(2,2,42173,45,40,landscape:high with {Trees=0,Plants=0,Rocks=0,Verge=0,Vines=0});
        var canvas=new MainWindow.ShapeWindow(w,studio:true,continent:bare);
        try
        {
            Pump(canvas.DrawContinent(bare,80,_=>{}));
            Check(canvas.Output.Values.All(m=>m.Terrain is not ("wild:tree" or "wild:plant")),"Zero scenery groups leave terrain clear");
            Check(canvas.Output.Values.Any(m=>m.Rise>0),"Terrain artwork preserves height with foliage off");
        }
        finally{canvas.CanvasMap.Bitmap?.Dispose();canvas.Close();}
        for(int form=0;form<=4;form++)
        {
            var landscape=high with{Landform=form,Angle=45,RidgeWidth=120,Temperature=36,Erosion=2,Falls=true};
            var island=trial.PlanContinent(3,3,42173,50,40,landscape:landscape);
            Check(!island.Water.Overlaps(island.Road) && island.Hubs.All(island.Road.Contains),"Dry routes through landform "+form);
        }
        var falls=trial.PlanContinent(2,2,48888,50,50,landscape:new(Falls:true));
        falls.Ramps.Clear();falls.Reserve.Clear();falls.Road.Clear();falls.Water.Clear();
        for(int y=0;y<falls.Height;y++)for(int x=0;x<falls.Width;x++)
        {
            falls.Rise[y,x]=x>=6 && x<=20 && y>=8 && y<=15?1:0;
            if(y is >=16 and <=21 && x is >=7 and <=19)falls.Water.Add(new(x,y));
        }
        var drop=new MainWindow.ShapeWindow(w,studio:true,continent:falls);
        try
        {
            Pump(drop.DrawContinent(falls,0,_=>{}));
            Check(drop.Output.Values.Any(m=>m.Cascade!=null),"World draws a waterfall where a raised shelf meets water");
        }
        finally{drop.CanvasMap.Bitmap?.Dispose();drop.Close();}
        trial.Close();
        launch=w.OpenContinent();Pause();d=w.WorldDialog;d.Extent.SelectedIndex=0;
        bool lab=Environment.GetCommandLineArgs().Contains("--night-lab");
        d.Pair.IsChecked=lab;
        if(lab){d.Across.SelectedIndex=3;d.Down.SelectedIndex=1;}
        bool large=Environment.GetCommandLineArgs().Contains("--large-world");
        if(large){d.Across.SelectedIndex=3;d.Down.SelectedIndex=3;}
        if(Environment.GetCommandLineArgs().Contains("--five-wide"))d.Across.SelectedIndex=3;
        bool studio=Environment.GetCommandLineArgs().Contains("--studio-lab");
        if(studio)
        {
            Click(d.GetVisualDescendants().OfType<Button>().First(b=>b.Name=="WorldPageTerrain"));Pause();
            d.WorldLocks["Stands"].Dial.Value=90;
            d.WorldLocks["RoadWidth"].Dial.Value=1;
            d.WorldLocks["RoadWidth"].Hold.IsChecked=true;
            var reset=d.GetVisualDescendants().OfType<Button>().First(b=>b.Content as string=="Reset terrain, height & scenery");
            Click(reset);Pause();
            Check(d.WorldLocks["RoadWidth"].Dial.Value==1 && d.WorldLocks["Stands"].Dial.Value==0,"Reset retains locked values only");
            d.WorldLocks["Stands"].Dial.Value=90;
            d.WorldLocks["Trees"].Dial.Value=160;
            d.WorldLocks["Cliffs"].Dial.Value=36;
            d.WorldLocks["Branches"].Dial.Value=1;
            d.WorldLocks["Wetlands"].Dial.Value=60;
            Pause();Pause();Pause();
        }
        d.Seed.Value=large?118002:42173;d.TitleBox.Text="Foxglove Coast";d.Move.IsChecked=true;
        a=d.Plan;VerifyRoutes(a);Pause();
        if(studio)Check(a.Geography is {Branches:1,RoadWidth:1,Cliffs:36,Trees:160,Stands:90,Wetlands:60},"Preview inherits field controls");
        Snap(d,Path.Combine(folder,"world-dialog.png"));
        SavePng(Bitmaps.From(a.Overview()),Path.Combine(folder,"atlas.png"));
        Click(d.Generate);
        for(int i=0;i<700 && d.Busy;i++)Pause();
        if(d.Failure!=null)throw d.Failure;
        Check(!d.Busy,"Finished drawing");Pump(launch);Pause();
        Check(w.DecorModel.WorldHistory?.Count==1,"One history entry after generation");
        var maps=w.World.Maps.Skip(1).ToArray();
        if(lab)
        {
            Check(maps.Length==30 && maps.All(m=>w.OppositeField(m.Id)!=m.Id && maps.Any(other=>other.Id==w.OppositeField(m.Id) && w.OppositeField(other.Id)==m.Id)),"15 paired regions");
            Check(w.Save(),"Save paired terrain lab");
            if(studio)
            {
                var reopened=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
                reopened.Show();Pump(reopened.Ready);Pump(reopened.Open(reopened.OpenNode));Pause();
                Check(reopened.TestWorldJson()==w.TestWorldJson() && reopened.BookModel.ToJson()==w.BookModel.ToJson() &&
                    reopened.DecorModel.ToJson()==w.DecorModel.ToJson(),"Reopen paired maps, roads and tree stamps unchanged");
                Check(reopened.DecorModel.Depth.Values.SelectMany(v=>v.Values).Any(m=>m.TreeDepth!=null),"Saved canopy depths");
                if(studio && Environment.GetCommandLineArgs().Contains("--world-history"))
                {
                    var oldFolder=MainWindow.GameFolderOverride;
                    try
                    {
                        MainWindow.GameFolderOverride=folder;
                        var again=reopened.OpenContinent();Pause();
                        var dialog=reopened.WorldDialog;
                        T ControlNamed<T>(string name) where T:Control =>
                            dialog.GetVisualDescendants().OfType<T>().First(c=>c.Name==name);
                        Click(ControlNamed<Button>("WorldPagePresets"));Pause();
                        dialog.Seed.Value=12345;
                        dialog.WorldLocks["Trees"].Dial.Value=25;
                        dialog.WorldLocks["Trees"].Hold.IsChecked=true;
                        var title=ControlNamed<TextBox>("HistoryName");
                        Check(title.Text=="Foxglove Coast","Reopened history uses the generated title");
                        title.Text="Saved after reopening";
                        Click(ControlNamed<Button>("KeepWorld"));Pause();
                        var file=Directory.GetFiles(Path.Combine(folder,"LauncherData","WorldPresets"),"*.json").Single();
                        using var json=System.Text.Json.JsonDocument.Parse(File.ReadAllText(file));
                        var saved=json.RootElement;
                        var original=reopened.DecorModel.WorldHistory.Single().GetProperty("Settings");
                        Check(dialog.Seed.Value==12345 && saved.GetProperty("Name").GetString()==title.Text &&
                            original.EnumerateObject().Where(p=>p.Name!="Name").All(p=>
                                System.Text.Json.JsonElement.DeepEquals(p.Value,saved.GetProperty(p.Name))),
                            "Save original settings independently of the current draft");
                        Click(ControlNamed<Button>("RecallWorld"));Pause();
                        Check(dialog.Seed.Value==42173 && dialog.Pair.IsChecked==true && dialog.Move.IsChecked!=true &&
                            dialog.Plan.Geography.Trees==160 && dialog.WorldLocks["Trees"].Hold.IsChecked!=true &&
                            dialog.WorldLocks["RoadWidth"].Hold.IsChecked==true &&
                            dialog.Plan.Overview().Bgra.SequenceEqual(a.Overview().Bgra),"Recover exact plan and locks without moving start");
                        Snap(dialog,Path.Combine(folder,"history.png"));
                        dialog.Close();Pump(again);
                        Check(reopened.DecorModel.WorldHistory.Count==1,"Cancel leaves history alone");
                        var next=reopened.OpenContinent();Pause();
                        var second=reopened.WorldDialog;
                        second.Extent.SelectedIndex=0;
                        second.Across.SelectedIndex=second.Down.SelectedIndex=0;
                        second.Seed.Value=81624;second.TitleBox.Text="Second";Pause();
                        Click(second.Generate);
                        for(int i=0;i<700 && second.Busy;i++)Pause();
                        if(second.Failure!=null)throw second.Failure;
                        Check(!second.Busy,"Second generation finished");Pump(next);Pause();
                        var history=reopened.DecorModel.WorldHistory;
                        Check(history?.Count==2 && history[0].GetProperty("Settings").GetProperty("Seed").GetInt32()==42173 &&
                            history[1].GetProperty("Settings").GetProperty("Seed").GetInt32()==81624,"Keep both worlds in order");
                        Pump(reopened.UndoStep(true));Pause();
                        Check(reopened.DecorModel.WorldHistory.Count==1,"Undo removes only the newest generation");
                    }
                    finally{MainWindow.GameFolderOverride=oldFolder;}
                }
                reopened.Close();
            }
            if(Environment.GetCommandLineArgs().Contains("--finish-brushes"))
            {
                string key=$"{MainWindow.FieldBase+w.OpenNode.Id}/0/32/32";
                foreach(string style in new[]{"Shuffle vegetation","Blend terrain"})
                {
                    var marks=w.DecorModel.Depth[key];
                    var before=w.DecorModel.ToJson();
                    var lower=(int[,])w.OpenTiles.Clone();var upper=(int[,])w.OpenUpper.Clone();
                    Click(w.PaintMode);Pause();
                    var tool=w.Shapes;
                    tool.PickBrush(style);Pause();Pump(tool.SamplesReady);
                    bool shuffle=style=="Shuffle vegetation";
                    tool._instant.IsChecked=false;
                    tool.Shape.SelectedIndex=0;tool._size.Value=5;
                    w.TestKey(Avalonia.Input.Key.OemCloseBrackets);
                    Check(tool._size.Value==6,"Increase brush width on canvas");
                    w.TestKey(Avalonia.Input.Key.OemOpenBrackets);
                    Check(tool._size.Value==5,"Decrease brush width on canvas");
                    tool.Shape.SelectedIndex=1;
                    Check(tool.Samples.ContainsKey(style) && tool._quick[style].IsVisible,style+" shows a sample");
                    w.MapGrid.TestPress(new(1,1),false);w.MapGrid.TestDrag(new(30,30));Pump(tool.Pending);Pause();
                    Check(tool.Drawing && tool.Output.Count>0 && w.DecorModel.ToJson()==before,style+" live draft without commit");
                    w.MapGrid.TestRelease(new(30,30));Pump(tool.Pending);Pause();
                    tool.Original.IsChecked=true;Pause();
                    Check(tool.Original.IsEffectivelyVisible && w.MapGrid.PaintDraft==null && !tool.ApplyButton.IsEnabled &&
                        w.DecorModel.ToJson()==before,style+" compare safely");
                    tool.Original.IsChecked=false;Pause();
                    Check(w.MapGrid.PaintDraft==tool.CanvasMap && tool.ApplyButton.IsEnabled,style+" return to preview");
                    if(shuffle)
                    {
                        var first=tool.Output.ToDictionary(k=>k.Key,k=>tool.GroundPixels(k.Value.Detail>=0?k.Value.Detail:k.Value.Crown));
                        Check(tool.Output.Values.Any(m=>m.Terrain=="wild:tree"),"Shuffle whole trees");
                        Check(tool.Output.Values.Any(m=>m.Terrain=="wild:plant"),"Shuffle biome ground cover");
                        Check(tool.RerollDraft.IsEffectivelyVisible,"Reroll visible above map");
                        Click(tool.RerollDraft);Pump(tool.Pending);Pause();
                        Check(tool.Output.Any(k=>k.Value.Detail>=0 && first.TryGetValue(k.Key,out var pixels) &&
                            !pixels.SequenceEqual(tool.GroundPixels(k.Value.Detail))),"Reroll changes plant artwork");
                        Click(tool.PreviousDraft);Pump(tool.Pending);Pause();
                        Check(!tool.PreviousDraft.IsEnabled && first.Count==tool.Output.Count && tool.Output.All(k=>
                            first[k.Key].SequenceEqual(tool.GroundPixels(k.Value.Detail>=0?k.Value.Detail:k.Value.Crown))),
                            "Previous restores exact first roll");
                        Click(tool.RerollDraft);Pump(tool.Pending);Pause();
                    }
                    else
                    {
                        foreach(int scope in new[]{2,3,4,1,0})
                        {
                            tool.BlendScope.SelectedIndex=scope;Pump(tool.Pending);Pause();
                            Check(tool.BlendScope.IsEffectivelyVisible && tool.Output.Values.All(m=>scope switch {
                                2=>m.Terrain=="auto:path",3=>m.Terrain is "auto:lake" or "dark:pool",
                                4=>m.Terrain is "wild:soil" or "auto:hill",_=>true}),"Blend respects scope "+scope);
                        }
                    }
                    foreach(var (p,m) in tool.Output)
                    {
                        var old=marks.GetValueOrDefault((p.Y<<16)|p.X);
                        if(old?.Design!=null || old?.Crossing!=null || old?.Piece!=null || old?.Cascade!=null ||
                            m.Surface!=(old?.Surface??-1) || m.Rise!=(old?.Rise??0) || m.Biome!=(old?.Biome??0) ||
                            shuffle && (m.Tile!=old?.Tile || m.Stamp!=old?.Stamp))throw new Exception("Unsafe finish at "+p);
                    }
                    Check(tool.ApplyButton.IsEnabled,style+" preserves features, biome and collision");
                    Snap(w,Path.Combine(folder,shuffle?"shuffle.png":"blend.png"));
                    Click(tool.ApplyButton);Pump(w.PaintCommit);Pause();
                    Check(w.DecorModel.ToJson()!=before,style+" commits");
                    if(!shuffle)
                    {
                        Click(w.PaintMode);Pause();var repeat=w.Shapes;
                        repeat.PickBrush(style);repeat._instant.IsChecked=false;repeat.Shape.SelectedIndex=1;
                        w.MapGrid.TestPress(new(1,1),false);w.MapGrid.TestRelease(new(30,30));Pump(repeat.Pending);Pause();
                        Check(repeat.Output.Count==0 && !repeat.ApplyButton.IsEnabled,"Second Blend pass is stable");
                        repeat.UndoMask();Pump(repeat.Pending);repeat._instant.IsChecked=true;
                        repeat.BlendScope.SelectedIndex=2;repeat.Shape.SelectedIndex=0;repeat._size.Value=1;
                        w.MapGrid.TestPress(new(0,0),false);w.MapGrid.TestRelease(new(0,0));Pump(w.PaintCommit);Pause();
                        Check(repeat.Output.Count==0 && w.Shapes==repeat,"Direct miss preserves map");
                        repeat._instant.IsChecked=false;
                        repeat._instant.IsChecked=true;
                        Check(repeat.Instant,"A miss leaves no hidden stroke in the undo stack");
                    }
                    if(w.Shapes!=null){w.TestKey(Avalonia.Input.Key.Escape);Pause();}
                    Pump(w.UndoStep(true));Pause();
                    Check(w.OpenTiles.Cast<int>().SequenceEqual(lower.Cast<int>()) && w.OpenUpper.Cast<int>().SequenceEqual(upper.Cast<int>()) &&
                        w.DecorModel.ToJson()==before,style+" undo restores both layers");
                }
            }
            if(Environment.GetCommandLineArgs().Contains("--cleanup"))
            {
                string key=$"{MainWindow.FieldBase+w.OpenNode.Id}/0/32/32";
                foreach(string kind in new[]{"wild:tree","auto:lake","auto:hill","auto:path"})
                {
                    var marks=w.DecorModel.Depth[key];
                    bool erase=kind=="wild:tree";
                    string style=erase?"Erase vegetation":"Reset ground";
                    var item=marks.First(k=>k.Value.Terrain==kind && k.Value.Crossing==null && k.Value.Cascade==null &&
                        (!erase || k.Value.Plant!=19 && k.Value.Tile!=k.Value.Under) &&
                        (kind!="auto:path" || marks.GetValueOrDefault(k.Key+1)?.Terrain==kind &&
                            marks.GetValueOrDefault(k.Key-1)?.Terrain==kind && k.Value.Detail<0));
                    var p=new PixelPoint(item.Key&65535,item.Key>>16);
                    var before=w.DecorModel.ToJson();
                    int top=w.OpenUpper[p.Y,p.X];
                    Click(w.PaintMode);Pause();
                    var tool=w.Shapes;
                    tool.PickBrush(style);Pause();Pump(tool.SamplesReady);
                    tool._instant.IsChecked=true;tool.Shape.SelectedIndex=0;tool._size.Value=1;
                    Check(tool.Instant && tool.Samples.ContainsKey(style),style+" available with sample");
                    w.MapGrid.TestPress(p,false);w.MapGrid.TestDrag(p);Pump(tool.Pending);Pause();
                    Check(tool.Drawing && tool.Output.ContainsKey(p) && w.OpenTiles[p.Y,p.X]==item.Value.Tile &&
                        w.OpenUpper[p.Y,p.X]==top,style+" live preview leaves map untouched");
                    if(erase)
                    {
                        Check(tool.EraseKind.IsEffectivelyVisible,"Vegetation filter visible in Paint");
                        tool.EraseKind.SelectedIndex=3;Pump(tool.Pending);Pause();
                        Check(tool.Output.Count==0,"Ground cover filter leaves the tree alone");
                        tool.EraseKind.SelectedIndex=1;Pump(tool.Pending);Pause();
                    }
                    if(erase)Check(marks.Where(k=>k.Value.Stamp==item.Value.Stamp).All(k=>
                        tool.Output.ContainsKey(new(k.Key&65535,k.Key>>16))),"Complete tree selected");
                    if(kind=="auto:path")Check(tool.Output.Any(k=>k.Value.Terrain=="auto:path" &&
                        k.Value.Tile!=marks[(k.Key.Y<<16)|k.Key.X].Tile),"Redraw exposed path ends");
                    var target=tool.Output[p];
                    Check(erase?target.Tile==item.Value.Under:target.Rise==0 && target.Terrain is null or "wild:soil",style+" restores floor");
                    if(kind=="auto:path")
                    {
                        Check(target.Tile==item.Value.Under && target.Biome==item.Value.Biome,"Reset restores forest floor under path");
                        tool.ResetFloor.SelectedIndex=1;Pump(tool.Pending);Pause();
                        Check(tool.Output[p].Terrain==null && tool.Output[p].Biome==0,"Plain ground remains available");
                        tool.ResetFloor.SelectedIndex=0;Pump(tool.Pending);Pause();
                    }
                    Snap(w,Path.Combine(folder,erase?"erase.png":kind=="auto:lake"?"reset-water.png":kind=="auto:path"?"reset-path.png":"reset.png"));
                    w.MapGrid.TestRelease(p);Pump(w.PaintCommit);Pause();
                    if(erase)Check(w.Shapes.EraseKind.SelectedIndex==1,"Remember vegetation filter across strokes");
                    Check(w.OpenTiles[p.Y,p.X]==target.Tile && w.OpenUpper[p.Y,p.X]<0,style+" applied like preview");
                    w.TestKey(Avalonia.Input.Key.Escape);Pause();Pump(w.UndoStep(true));Pause();
                    Check(w.OpenTiles[p.Y,p.X]==item.Value.Tile && w.OpenUpper[p.Y,p.X]==top &&
                        w.DecorModel.ToJson()==before,style+" undo restores both layers and marks");
                }
            }
            if(Environment.GetCommandLineArgs().Contains("--sapling-world"))
            {
                var marksHere=w.DecorModel.Depth[$"{MainWindow.FieldBase+w.OpenNode.Id}/0/32/32"];
                Click(w.PaintMode);Pause();
                var brush=w.Shapes;
                Click(brush._quick["Biome brush"]);Pause();
                brush.Species.SelectedIndex=31;brush.Shape.SelectedIndex=0;
                Check(brush._instant.IsVisible && brush._size.Value==3 && brush.ReplaceCover.IsChecked==true,"Sapling click defaults");
                brush._instant.IsChecked=false;brush.ClosePlanting.IsChecked=true;
                bool placed=false;
                foreach(var pair in marksHere.Where(k=>k.Value is {Terrain:"wild:plant",Plant:5 or 6 or 7 or 8} && k.Value.Tile==k.Value.Under).ToArray())
                {
                    var pos=new PixelPoint(pair.Key&65535,(pair.Key>>16)-1);
                    if(pos.X<2 || pos.Y<2 || pos.X>=30 || pos.Y>=30)continue;
                    void Dab(){w.MapGrid.TestPress(pos,false);w.MapGrid.TestRelease(pos);Pump(brush.Pending);}
                    brush.ReplaceCover.IsChecked=false;Dab();
                    Check(brush.Output.Count==0,"Preserve cover on request");
                    brush.ReplaceCover.IsChecked=true;Pump(brush.Pending);
                    if(brush.Output.Count==0){log(brush._count.Text);brush.UndoMask();Pump(brush.Pending);continue;}
                    Check(w.OpenUpper[pos.Y+1,pos.X]==pair.Value.Detail,"Preview preserves flower layer");
                    brush.UndoMask();Pump(brush.Pending);
                    brush._instant.IsChecked=true;Dab();Pump(w.PaintCommit);Pause();
                    Check(w.Shapes.Species.SelectedIndex==31 && w.Shapes.ClosePlanting.IsChecked==true && w.OpenTiles[pos.Y+1,pos.X]!=pair.Value.Tile,"Click replaces cover with trunk and keeps brush");
                    w.TestKey(Avalonia.Input.Key.Escape);Pause();Pump(w.UndoStep(true));
                    Check(w.OpenUpper[pos.Y+1,pos.X]==pair.Value.Detail && w.OpenTiles[pos.Y+1,pos.X]==pair.Value.Tile,"Undo restores flower and collision");
                    placed=true;break;
                }
                Check(placed,"Plant over generated cover");
            }
            return;
        }
        Check(maps.Length==a.Hubs.Length && maps.All(m=>m.Folder==maps[0].Folder) && maps.Select(m=>m.Tileset).Distinct().Count()==maps.Length,"One new folder with editable fields and independent sheets");
        Check(w.World.Start.Map==maps[a.Home].Id && w.OpenNode.Id==maps[a.Home].Id,"Start and editor open in central clearing");
        Check(maps.All(m=>m.Overlay==null && m.Music==0 && m.Weather==0 && w.OppositeField(m.Id)==0) &&
            w.BookModel.Events.Where(e=>maps.Any(m=>EventBook.FieldKey(m.Id)==e.Map)).All(e=>
                e.Pages.Count==1 && e.Pages[0].Commands.Count==1 && e.Pages[0].Commands[0].Op=="transfer" &&
                e.Pages[0].Commands[0].Arg(0)==3 && !e.Pages[0].GameBehavior),
            "No automatic portals, enemies, room entrances, atmosphere or music");
        var newEvents=w.BookModel.Events.Where(e=>e.Name.StartsWith("Road · ")).ToList();
        Check(newEvents.Count==4*a.Links.Count,"Two lanes, both ways on every road");
        foreach(var link in a.Links)foreach(bool from in new[]{true,false})for(int k=0;k<=1;k++)
        {
            int n=from?link.A:link.B,b=from?link.B:link.A;
            var p=a.Local(n,a.Gate(link,from,1,k));
            var q=a.Local(b,a.Gate(link,!from,3,k));
            var page=newEvents.Single(e=>e.Map==EventBook.FieldKey(maps[n].Id) && e.X==p.X && e.Y==p.Y).Pages.Single();
            var c=page.Commands.Single();
            Check(c.Op=="transfer" && c.Arg(0)==3 && c.Arg(1)==maps[b].Id && c.Arg(2)==q.X && c.Arg(3)==q.Y &&
                page.Trigger==EventTrigger.Touch && page.Priority==EventPriority.Below &&
                !newEvents.Any(e=>e.Map==EventBook.FieldKey(maps[b].Id) && e.X==q.X && e.Y==q.Y),
                $"ROAD {maps[n].Id} {p.X},{p.Y} -> {maps[b].Id} {q.X},{q.Y} face {c.Arg(4)}");
        }
        Check(w.Save(),"Save the connected world");
        string after=w.TestWorldJson(),events=w.BookModel.ToJson(),depth=w.DecorModel.ToJson();
        Pump(w.UndoStep(true));Pause();
        Check(prior==w.TestWorldJson() && priorEvents==w.BookModel.ToJson() && priorMarks==w.DecorModel.ToJson(),"Undo restores the project, events and start");
        Pump(w.UndoStep(false));Pause();
        Check(after==w.TestWorldJson() && events==w.BookModel.ToJson() && depth==w.DecorModel.ToJson(),"Redo restores world and events");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Pause();
        Check(reload.TestWorldJson()==after && reload.BookModel.ToJson()==events && reload.DecorModel.ToJson()==depth,"Reload the saved world, terrain and roads");
        var image=new Picture(a.Width*16,a.Height*16);
        int hills=0,ramps=0,foam=0,forest=0;
        for(int n=0;n<maps.Length;n++)
        {
            var m=reload.World.Map(maps[n].Id);
            Pump(reload.Open(Find(reload.Maps,MapKind.Field,m.Id)));Pause();
            if(n==a.Home)Snap(reload,Path.Combine(folder,"central.png"));
            var sheet=reload.World.Tilesets.Single(t=>t.Id==m.Tileset);
            var native=reload.OpenPicture.TilePictures;
            var art=MainWindow.CutTiles(reload.TilesetFile(sheet));
            var marks=reload.DecorModel.Depth[$"{MainWindow.FieldBase+m.Id}/0/32/32"];
            bool safe=true,aligned=true,match=true;
            foreach(var p in a.Cells(n))
            {
                var q=a.Local(n,p);var mark=marks[q.Y<<16|q.X];
                int id=reload.OpenTiles[q.Y,q.X],upper=reload.OpenUpper[q.Y,q.X];
                match&=id==mark.Tile && upper==(mark.Detail>=0?mark.Detail:mark.Crown);
                aligned&=(mark.Terrain=="auto:lake")==a.Water.Contains(p) && mark.Biome==a.Soil[p.Y,p.X];
                if(a.Road.Contains(p))safe&=mark.Terrain=="auto:path" && mark.Surface<=0 && upper<0 && sheet.Types[id-BookMap.OwnBase]==0;
                if(mark.Rise>0)hills++;
                if(mark.Ramp)ramps++;
                if(mark.WaterArt && mark.Detail>=0)foam++;
                if(mark.Terrain=="wild:tree")forest++;
                var ground=id>=BookMap.OwnBase?art[id-BookMap.OwnBase]:native[id];
                var over=upper>=BookMap.OwnBase?art[upper-BookMap.OwnBase]:null;
                for(int j=0;j<16;j++)for(int i=0;i<16;i++)
                {
                    int pixel=j*16+i;
                    uint ink=over!=null && over[pixel]>>24!=0?over[pixel]:ground[pixel];
                    int at=((p.Y*16+j)*image.Width+p.X*16+i)*4;
                    image.Bgra[at]=(byte)(ink>>16);image.Bgra[at+1]=(byte)(ink>>8);image.Bgra[at+2]=(byte)ink;image.Bgra[at+3]=255;
                }
            }
            Check(safe && aligned && match,$"{m.Name}  ·  saved tiles, coast, biome, upper layer and walkable road match");
        }
        SavePng(Bitmaps.From(image),Path.Combine(folder,"world.png"));
        Check(hills>0 && ramps>0 && foam>0 && forest>0,$"Hills {hills}, ramps {ramps}, animated shore {foam}, tree tiles {forest}");
        Pump(reload.Open(Find(reload.Maps,MapKind.Field,maps[a.Home].Id)));Pause();
        var village=reload.ShapePaint("Generate village");Pause();
        var builder=reload.Shapes;
        builder.VillageCount.Value=3;builder.ClearSite.IsChecked=true;
        Pump(builder.Pending);Pause();
        log(builder.VillageStatus);
        Snap(builder,Path.Combine(folder,"village-preview.png"));
        Check(builder.ApplyButton.IsEnabled && builder.VillageDoors.Count>0,"The village generator finds lots on a saved world road");
        var border=newEvents.Where(e=>e.Map==EventBook.FieldKey(maps[a.Home].Id)).ToList();
        Check(border.All(e=>!builder.Output.ContainsKey(new(e.X,e.Y))),"Village preview respects the road exits");
        Click(builder.ApplyButton);Pump(village);Pause();
        Check(border.All(e=>reload.BookModel.Events.Any(v=>v.Id==e.Id && v.Map==e.Map && v.X==e.X && v.Y==e.Y)),"Planting a village preserves road transfers");
        Pump(reload.UndoStep(true));Pause();
        Check(reload.BookModel.ToJson()==events && reload.DecorModel.ToJson()==depth && reload.TestWorldJson()==after,"Undo village independently of world");
        var older=reload.MakeDarkFields(maps.Select(m=>m.Id).ToArray());
        Pump(older);Pause();
        Check(older.Result==maps.Length,"Retrofit every field in a generated legacy folder");
        var nightMaps=maps.Select(m=>reload.OppositeField(m.Id)).ToArray();
        var retroRoads=reload.BookModel.Events.Where(e=>e.Name.StartsWith("Road · ") && nightMaps.Any(id=>EventBook.FieldKey(id)==e.Map)).ToList();
        Check(retroRoads.Count==4*a.Links.Count && retroRoads.DistinctBy(e=>(e.Map,e.X,e.Y)).Count()==retroRoads.Count,$"All {retroRoads.Count} retrofitted roads are present without duplicates");
        foreach(var road in retroRoads)
        {
            var command=road.Pages[0].Commands[0];
            int other=command.Arg(1);var dest=reload.DecorModel.Depth[$"{MainWindow.FieldBase+other}/0/32/32"];
            Check(nightMaps.Contains(other) && dest[command.Arg(3)<<16|command.Arg(2)].Terrain=="auto:path","Dark road arrives on a dark path");
        }
        var anchor=nightMaps[0];
        Check(reload.PlanDarkRoadRepair(anchor).Count==0,"A complete retrofit needs no repair");
        reload.BookModel.Events.RemoveAll(e=>retroRoads.Contains(e));
        var broken=reload.BookModel.ToJson();
        var repair=reload.PlanDarkRoadRepair(anchor);
        Check(repair.Count==retroRoads.Count && reload.BookModel.ToJson()==broken,"Review missing roads without editing");
        Pump(reload.ApplyDarkRoadRepair(repair.Book));Pause();
        Check(reload.PlanDarkRoadRepair(anchor).Count==0,"Repaired roads cannot duplicate");
        Pump(reload.UndoStep(true));Pause();
        Check(reload.BookModel.ToJson()==broken,"Undo road repair in one step");
        Pump(reload.UndoStep(false));Pause();
        Check(reload.Save(),"Save repaired roads");
        int firstId=reload.World.NextMapId;
        Pump(reload.NewMapWindow(0));Pause();
        var nw=reload.MapWindowShown;
        Check(nw.GetVisualDescendants().OfType<CheckBox>().Any(b=>b.Content?.ToString()?.Contains("Dark World")==true && b.IsChecked!=true),"New map keeps portals off");
        Click(nw.GetVisualDescendants().OfType<Button>().Single(t=>t.Content?.ToString()=="Create"));
        for(int i=0;i<90 && reload.World.Map(firstId)==null;i++)Pause();
        Pause();
        Check(reload.World.Map(firstId)!=null && reload.OppositeField(firstId)==0,"New map leaves Dark World and portals off by default");
        Check(reload.OpenNode.Id==firstId,"New map dialog keeps the original in view");
        reload.Close();
        log("OK continents");
    }
}
