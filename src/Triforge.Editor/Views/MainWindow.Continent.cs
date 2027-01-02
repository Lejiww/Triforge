using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private void RestoreContinentSheets(Dictionary<int,string> sources)
    {
        foreach(var (id,source) in sources)
            if(source==null)_tilesetSources.Remove(id);
            else _tilesetSources[id]=source;
    }

    // Store a compact, independent brush sheet on each map. Subsequent
    // painting can extend just that sheet, even after saving and reopening.
    private string WriteRegion(Continent plan,int n,ShapeWindow canvas,BookMap map,WorldBook world,DecorBook decor,int setId,HashSet<PixelPoint> patch=null)
    {
        int width=map.Width,height=map.Height;
        const int own=BookMap.OwnBase;
        var marks=new Dictionary<int,DecorBook.Mark>();
        var art=new List<uint[]>();
        var kinds=new List<int>();
        if(patch!=null)
        {
            var current=MainOf(map.Id)??throw new InvalidOperationException("Missing region tileset.");
            art.AddRange(current.Pictures);
            kinds.AddRange(current.Types.Take(art.Count));
            while(kinds.Count<art.Count)kinds.Add(0);
            marks=new(decor.Depth[$"{FieldKey(map.Id)}/0/{width}/{height}"]);
        }
        // Reuse identical artwork on subsequent regional edits without renumbering any saved tile.
        static int Fingerprint(uint[] tile,int kind)
        {
            var h=new HashCode();h.Add(kind);
            foreach(var px in tile)h.Add(px);
            return h.ToHashCode();
        }
        var prior=new Dictionary<int,int>();
        for(int i=0;i<art.Count;i++)
            if(world.UpperSolid?.Contains(own+i)!=true)prior[Fingerprint(art[i],kinds[i])]=i;
        var references=new Dictionary<int,int>();
        int Tile(int id)
        {
            if(id<own)return id;
            if(references.TryGetValue(id,out var saved))return saved;
            if(patch!=null)
            {
                var pixels=canvas.Extra[id-own];int kind=canvas._extraTypes.GetValueOrDefault(id-own);
                if(prior.TryGetValue(Fingerprint(pixels,kind),out int at) && kinds[at]==kind && art[at].AsSpan().SequenceEqual(pixels))
                    return references[id]=own+at;
            }
            while(world.UpperSolid?.Contains(own+art.Count)==true)
            {
                art.Add(new uint[256]);kinds.Add(0);
            }
            if(art.Count>=16384)throw new InvalidOperationException("Too many reserved tile numbers on this project.");
            int next=own+art.Count;
            art.Add(canvas.Extra[id-own]);
            kinds.Add(canvas._extraTypes.GetValueOrDefault(id-own));
            references[id]=next;
            return next;
        }
        var lower=patch==null?new int[width*height]:map.GetTiles();
        var upper=patch==null?new int[width*height]:BookUpper.Decode(map.Upper,width*height);
        foreach(var p in plan.Cells(n))
        {
            if(patch!=null && !patch.Contains(p))continue;
            var q=plan.Local(n,p);
            int index=q.Y*width+q.X;
            var m=canvas.Output[p];
            var local=m with {Tile=Tile(m.Tile),Under=Tile(m.Under),Detail=Tile(m.Detail),Crown=Tile(m.Crown),
                Piece=m.Piece==null?null:m.Piece with {Ground=Tile(m.Piece.Ground)},
                HillBase=m.HillBase>0?Tile(m.HillBase-1)+1:0,Foot=m.Foot>0?m.Foot-plan.Origin(n).Y:m.Foot};
            // Preserve continuing cliffs when a single exported field is
            // later rebuilt or repainted. Only a real raised neighbor opens
            // a seam; a drop at the border keeps its original rock face.
            if(m.Rise>0 && plan.Geography.OpenEdges>0)
            {
                bool Continue(int dx,int dy)
                {
                    int xx=p.X+dx,yy=p.Y+dy;
                    return (uint)xx<plan.Width && (uint)yy<plan.Height
                        ?plan.Rise[yy,xx]>=m.Rise:m.OpenHillEdge;
                }
                bool boundary=q.X==0 || q.X==width-1 || q.Y==0 || q.Y==height-1;
                if(boundary)local=local with {OpenHillEdge=
                    (q.X!=0 || Continue(-1,0)) && (q.X!=width-1 || Continue(1,0)) &&
                    (q.Y!=0 || Continue(0,-1)) && (q.Y!=height-1 || Continue(0,1))};
            }
            if(m.Cascade is {} fall)
            {
                var o=plan.Origin(n);
                local=local with {Cascade=fall with {Left=fall.Left-o.X*16,Lip=fall.Lip-o.Y*16,Foot=fall.Foot-o.Y*16,
                    Art=Tile(fall.Art),Previous=Tile(fall.Previous)}};
            }
            lower[index]=local.Tile;
            upper[index]=local.Cascade?.Art??(local.Detail>=0?local.Detail:local.Crown);
            marks[q.Y<<16|q.X]=local;
        }
        map.SetTiles(lower);map.Upper=BookUpper.Encode(upper);
        decor.Depth[$"{FieldKey(map.Id)}/0/{width}/{height}"]=marks;
        int cols=Math.Min(32,art.Count),rows=(art.Count+cols-1)/cols;
        var pixels=new uint[cols*rows*256];
        var types=new int[art.Count];
        for(int i=0;i<art.Count;i++)
        {
            types[i]=kinds[i];
            for(int y=0;y<16;y++)Array.Copy(art[i],y*16,pixels,(i/cols*16+y)*cols*16+i%cols*16,16);
        }
        string tmp=BlendTemp();
        Png.Write(tmp,pixels,cols*16,rows*16);
        map.Tileset=setId;
        world.Tilesets.Add(new BookTileset{Id=setId,Types=types,Name="Terrain blends · "+map.Name,
            Picture=BookTileset.BlendOf(map.Id,setId)});
        return tmp;
    }

    internal static PixelPoint[] ReservePortals(Continent land,Continent plan,Continent night)
    {
        var gates=night==null?Array.Empty<PixelPoint>():Enumerable.Range(0,plan.Hubs.Length)
            .Select(n=>PortalPoint(plan,night,n)).ToArray();
        for(int g=0;g<gates.Length;g++)
        {
            var p=gates[g];
            for(int j=-1;j<=3;j++)for(int i=-1;i<=1;i++)land.Reserve.Add(new(p.X+i,p.Y+j));
            for(int j=0;j<=3;j++)land.PortalLandings.Add(new(p.X,p.Y+j));
            land.Reserve.UnionWith(DiscoveryTrail(p,land.Hubs[g]));
        }
        return gates;
    }

    internal async Task<int[]> MakeContinent(Continent plan,string title,bool moveStart,int density,Action<string> progress=null,
        WorldRequest[] requests=null,Continent night=null,WorldRequest[] darkRequests=null,bool openBorders=true,Action<DecorBook,string> remember=null)
    {
        if(_worldBroken || _bookBroken || _open?.Kind!=MapKind.Field || UpperPainting)
            throw new InvalidOperationException("Open an outside map of your own with its ground layer chosen first.");
        var world=WorldBook.FromJson(WorldJson());
        var script=EventBook.FromJson(_book.ToJson());
        var decor=DecorBook.FromJson(_decor.ToJson());
        world.Tilesets??=new();
        var folder=world.AddFolder(NewName(string.IsNullOrWhiteSpace(title)?$"World {plan.Seed}":title.Trim(),world.Folders.Select(f=>f.Name)),0);
        var sources=new Dictionary<int,string>();
        int roadGroup=0;
        async Task<List<BookMap>> Draw(Continent land,BookFolder group)
        {
            var regions=new List<BookMap>();
            int look=land.Dark?NightLook:LookArea;
            var canvas=new ShapeWindow(this,studio:true,continent:land);
            try
            {
                var gates=ReservePortals(land,plan,night);
                await canvas.DrawContinent(land,density,t=>progress?.Invoke((land.Dark?"Dark World  ·  ":"")+t));
                for(int n=0;n<land.Hubs.Length;n++)
                    regions.Add(world.AddMap(land.Name(n),group.Id,land.Wide(n),land.Tall(n),look,52));
                if(roadGroup==0)roadGroup=regions[0].Id;
                for(int n=0;n<regions.Count;n++)
                    regions[n].Region=new RegionAddress(regions[0].Id,n%land.Columns,n/land.Columns,openBorders||land.Geography.Landform==5,land.District[n],
                        Route:roadGroup,Stage:0,Sea:land.Geography.Landform==5);
                if(gates.Length!=0)await canvas.SetWarpTiles(gates);
                int setId=world.Tilesets.Select(t=>t.Id).DefaultIfEmpty().Max()+1;
                for(int n=0;n<land.Hubs.Length;n++)
                {
                    var map=regions[n];
                    sources[setId]=WriteRegion(land,n,canvas,map,world,decor,setId);
                    setId++;
                }
            }
            finally {canvas.CanvasMap.Bitmap?.Dispose();canvas.Close();}
            // Two lanes in each direction. Land several tiles beyond the return
            // trigger, so releasing the key or holding it never bounces the player.
            foreach(var link in land.Links)foreach(bool forward in new[]{true,false})for(int k=0;k<=1;k++)
            {
                int from=forward?link.A:link.B,to=forward?link.B:link.A;
                int face=link.East?(forward?4:3):(forward?2:1);
                int inset=1;
                var cell=land.Local(from,land.Gate(link,forward,inset,k));
                // A reverse journey can reach an unsolved gap through another road.
                int landing=3;
                var arrival=land.Local(to,land.Gate(link,!forward,landing,k));
                var ev=new ScriptEvent {Id=script.NewEventId(),Name="Road · "+regions[to].Name,
                    Map=EventBook.FieldKey(regions[from].Id),X=cell.X,Y=cell.Y};
                ev.Pages[0].Priority=EventPriority.Below;
                ev.Pages[0].Trigger=EventTrigger.Touch;
                ev.Pages[0].Commands.Add(new EventCommand("transfer",null,3,regions[to].Id,arrival.X,arrival.Y,face,1));
                script.Events.Add(ev);
            }
            return regions;
        }
        var regions=await Draw(plan,folder);
        var batches=new List<WorldBatch>{new(plan,regions,requests,folder.Id)};
        if(night!=null)
        {
            var twin=world.AddFolder(NewName(folder.Name+" · Dark World",world.Folders.Select(f=>f.Name)),0);
            var shadows=await Draw(night,twin);
            batches.Add(new(night,shadows,darkRequests,twin.Id));
            for(int n=0;n<regions.Count;n++)
            {
                var pos=plan.Local(n,PortalPoint(plan,night,n));
                PairFields(script,decor,regions[n],shadows[n],pos,pos);
            }
        }
        int home=regions[plan.Home].Id;
        var spawn=plan.Local(plan.Home,plan.Hubs[plan.Home]);
        if(moveStart)world.Start=new BookStart{Map=home,X=spawn.X,Y=spawn.Y};
        remember?.Invoke(decor,folder.Name);
        var results=await CommitGeneratedWorld(folder.Name,world,script,decor,sources,batches,progress);
        _treeOpen.Add("own:"+folder.Id);
        FieldsInTree();
        if(Find(Maps,MapKind.Field,home) is {} node){await Open(node);ShowInTree(node);}
        _state.Text=night==null?
            $"{folder.Name}  ·  {regions.Count} maps, {plan.Links.Count} two-way roads. "+results+"Ctrl+Z undoes the world.":
            $"{folder.Name}  ·  {regions.Count} map pairs. Step onto the whirlpool to travel. "+results+"Ctrl+Z undoes both worlds.";
        return regions.Select(m=>m.Id).ToArray();
    }

    internal ContinentWindow WorldDialog;
    private bool _openingContinent;
    internal async Task OpenContinent()
    {
        if (VanillaOnly) { _state.Text = "With Allowed set to Vanilla one map is made at a time. Set it to All tiles for whole worlds."; StartNativeField(); return; }
        if(_openingContinent || WorldDialog!=null || Shapes!=null || !TerrainTools || EventsOn || _painting || _picking || _openPicture==null)return;
        if(_after || _typesView || _mirrorView || _worldBroken || _bookBroken || UpperPainting || _open?.Kind!=MapKind.Field)
        { _state.Text="Open an outside map of your own with its ground layer chosen first.";return; }
        var field=_open;
        _openingContinent=true;
        try
        {
            // World Overview can keep the selected picture while its working map
            // is not loaded. The generator's shape tools require the editable tiles.
            if(_project.Map(field.Id)==null) { _state.Text="Choose an outside map of your own first.";return; }
            if(!CanPaint || !_drawn.TryGetValue((MapKind.Field,field.Id),out var picture) || picture!=_openPicture)
                await Open(field);
            if(_open!=field || !CanPaint || !_drawn.TryGetValue((MapKind.Field,field.Id),out picture) || picture!=_openPicture)
            { _state.Text="This map could not be read. Open it again first.";return; }
            var dialog=WorldDialog=new ContinentWindow(this);
            FitGenerator(dialog);await dialog.ShowDialog(this);
        }
        finally {WorldDialog=null;_openingContinent=false;}
    }

    internal sealed partial class ContinentWindow:Window
    {
        internal readonly Button Generate=new(){Content="Create world",Classes={"accent"}};
        internal readonly NumericUpDown Seed=new(){Minimum=1,Maximum=999999,Increment=1,FormatString="0",Value=Random.Shared.Next(1,999999)};
        internal readonly ComboBox Across=new(){ItemsSource=new[]{"2 wide","3 wide","4 wide","5 wide"},SelectedIndex=1,MinWidth=110};
        internal readonly ComboBox Down=new(){ItemsSource=new[]{"2 tall","3 tall","4 tall","5 tall"},SelectedIndex=1,MinWidth=110};
        internal readonly ComboBox Extent=new(){ItemsSource=new[]{"Classic  ·  32 × 32","Varied  ·  40–72 tiles","Vast  ·  56–88 tiles","Super-sized 128 x 128"},SelectedIndex=1,HorizontalAlignment=HorizontalAlignment.Stretch};
        internal readonly CheckBox Move=new(){Content="Start new games here"};
        internal readonly TextBox TitleBox=new(){Watermark="World name",MaxLength=54};
        internal readonly CheckBox Pair=new(){Content="Also create Dark World",IsChecked=false};
        internal readonly CheckBox WalkEdges=new(){Content="Open borders",IsChecked=false};
        internal readonly CheckBox ShowNight=new(){Content="Dark World"};
        internal Continent Plan,Night;
        internal Continent Shown=>ShowNight.IsChecked==true && Night!=null?Night:Plan;
        internal bool Busy;
        internal Exception Failure;
        internal ContinentWindow(MainWindow w)
        {
            Title="GD Editor  ·  Generate world";Width=1200;Height=754;MinWidth=950;MinHeight=600;
            ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var maker=new ShapeWindow(w,studio:true);
            var map=TerrainImage;
            RenderOptions.SetBitmapInterpolationMode(map,BitmapInterpolationMode.None);
            var summary=new TextBlock {TextWrapping=TextWrapping.Wrap};
            var status=new TextBlock {TextWrapping=TextWrapping.Wrap};
            var shuffle=new Button{Content="Shuffle"};
            var cancel=new Button{Content="Cancel",IsCancel=true};
            var settings=new StackPanel{Spacing=4,Margin=new Thickness(0,0,8,0)};
            TextBlock Label(string text)=>new(){Text=text,TextWrapping=TextWrapping.Wrap,FontSize=13};
            TextBlock Head(string text)=>new(){Text=text,Classes={"title"},FontSize=16};
            settings.Children.Add(Head("New world"));
            settings.Children.Add(TitleBox);
            settings.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,Children={Across,Down}});
            settings.Children.Add(Label("Region size"));
            settings.Children.Add(Extent);
            settings.Children.Add(WalkEdges);
            ToolTip.SetTip(Extent,"Widths vary by column, heights by row. Matching roads and rivers meet at each border.");
            settings.Children.Add(Label("Seed"));
            Seed.Width=145;
            settings.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,Children={Seed,shuffle}});
            ToolTip.SetTip(WalkEdges,"Walk across adjoining dry land. Turn off for road exits only.");
            var clearSketch=new Button{Content="Clear visible world sketch"};
            settings.Children.Add(clearSketch);
            settings.Children.Add(Pair);
            settings.Children.Add(Move);
            settings.Children.Add(Label("Existing maps stay in place. Undo removes the whole world in one step."));
            var right=new Grid{RowDefinitions=new RowDefinitions("Auto,*,Auto,Auto"),RowSpacing=12};
            Grid.SetRow(map,1);right.Children.Add(map);
            Grid.SetRow(summary,2);right.Children.Add(summary);
            var legend=Label("Pink diamond · central clearing     White · other clearings     Gold · roads\nFollow roads to cross between maps. Scenery is placed when you create the world.");
            Grid.SetRow(legend,3);right.Children.Add(legend);
            Grid.SetRow(_liveLegend,3);right.Children.Add(_liveLegend);
            var impact=Label("");
            impact.Foreground=Ui.Gold;
            var options=PopulationOptions(ShowPlan,Preview);
            var left=WorldPages(settings,options,Preview,w._decor);
            var toolbar=new DockPanel{Children={
                Docked(Artwork,Dock.Right),Docked(CompareSeeds,Dock.Right),
                Docked(ShowNight,Dock.Right),
                LiveTerrain}};
            CompareSeeds.Click+=async (_,_)=>await CompareLand(maker);
            ShowNight.Margin=new Thickness(0,0,16,0);
            right.Children.Add(toolbar);
            var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("310,*"),RowDefinitions=new RowDefinitions("*,Auto"),
                ColumnSpacing=18,RowSpacing=12,Margin=new Thickness(16)};
            grid.Children.Add(new Border{Background=Ui.Island,Padding=new Thickness(10),CornerRadius=new CornerRadius(8),Child=left});
            Grid.SetColumn(right,1);grid.Children.Add(right);
            var buttons=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,Children={cancel,Generate}};
            var footer=new DockPanel{Children={Docked(buttons,Dock.Right),new StackPanel{Spacing=3,Margin=new Thickness(0,0,12,0),Children={impact,status}}}};
            Grid.SetRow(footer,1);Grid.SetColumnSpan(footer,2);grid.Children.Add(footer);
            Content=new Grid{Children={grid}};
            void Availability()
            {
                CompareSeeds.IsEnabled=Artwork.IsEnabled=Generate.IsEnabled;
                map.Opacity=Generate.IsEnabled || RenderedLand!=null?1:.4;
            }
            Generate.PropertyChanged+=(_,e)=>{if(e.Property==IsEnabledProperty)Availability();};
            void Preview()
            {
                if(Busy || _adjusting)return;
                ClearSliderQueue();
                Generate.IsEnabled=false;
                impact.Text="";
                status.Text="Enter a seed from 1 to 999999.";
                if(Seed.Value is not decimal value || value<1 || value>999999 || Across.SelectedIndex<0 || Down.SelectedIndex<0)return;
                try
                {
                    Plan=maker.PlanContinent(Across.SelectedIndex+2,Down.SelectedIndex+2,(int)value,(int)_sea.Value,(int)_extra.Value,
                        scale:Extent.SelectedIndex,passes:false,landscape:ReadLandscape());
                }
                catch(InvalidOperationException error){status.Text=error.Message;return;}
                clearSketch.IsVisible=Guides!=null;
                SketchSource=null;
                if(Guides!=null)
                {
                    if(Guides.Paint.Keys.Concat(Guides.Protected).Any(p=>Plan.At(p.X,p.Y)<0))
                    {status.Text="The painted area extends past this size. Restore the size or clear the sketch.";return;}
                    SketchSource=new Landscape(w,new Spread("Draft",[]),Plan.CopyLand(Plan.Seed),(int)_scenery.Value);
                    Plan.Sculpt(Guides,SketchSource.Keep);
                }
                Night=null;_nightSource=null;
                if(Pair.IsChecked==true && NightGuides!=null)
                {
                    Night=maker.PlanNight(Plan);
                    if(NightGuides.Paint.Keys.Concat(NightGuides.Protected).Any(p=>Night.At(p.X,p.Y)<0))
                    {status.Text="The Dark World sketch extends past this size. Restore its grid first.";return;}
                    _nightSource=new Landscape(w,new Spread("Night draft",[]),Night.CopyLand(Night.Seed),(int)_scenery.Value);
                    Night.Sculpt(NightGuides,_nightSource.Keep);
                }
                Generate.IsEnabled=true;
                Remember(Plan.Seed);
                ShowPlan();
            }
            void ShowPlan()
            {
                if(Busy || _adjusting || Plan==null || !Generate.IsEnabled)return;
                ShowNight.IsVisible=Pair.IsChecked==true;
                if(ShowNight.IsVisible)Night??=maker.PlanNight(Plan);else Night=null;
                clearSketch.IsVisible=(Shown.Dark?NightGuides:Guides)!=null;
                impact.Text=$"Add {Plan.Hubs.Length*(Night==null?1:2)} maps  ·  "+(Night==null?"Light World":"Light + Dark Worlds")+
                    (Move.IsChecked==true?"  ·  Move start here":"  ·  Keep current start")+"  ·  One undo step";
                ReportLandscape();
                var pic=Shown.Overview();
                PreviewPopulation(pic);
                legend.IsVisible=LiveTerrain.IsChecked!=true;
                _liveLegend.IsVisible=!legend.IsVisible;
                ScheduleTerrain(w,pic);
                summary.Text=Plan.Geography.Landform==5?$"{Plan.Width} x {Plan.Height} tiles · {Plan.Water.Count*100/(Plan.Width*Plan.Height)}% ocean · {Plan.Hubs.Length} island clearings":Night==null?$"{Plan.Hubs.Length} maps of 32 × 32 tiles  ·  {Plan.Links.Count} two-way roads":
                    $"{Plan.Hubs.Length*2} maps  ·  {Plan.Hubs.Length} portal pairs  ·  {Plan.Links.Count} light and {Night.Links.Count} dark roads";
                if(Plan.Scale>0 && Plan.Geography.Landform!=5)
                {
                    int open=Plan.District.Count(z=>z==0),total=Plan.Hubs.Length;
                    summary.Text=$"{Plan.Width} × {Plan.Height} tiles   ·   {open} of {total} regions open from the start"+
                        (Night!=null?$"   ·   {total} pairs":"");
                }
                legend.Text=Requests==null?"Pink diamond · central clearing     White · other clearings     Gold · roads\nFollow roads to cross between maps. Scenery is placed when you create the world.":
                    "V  Village     C  Cave     D  Dungeon     E  Enemies\nClick a map to edit population for its biome. Crowded maps may skip sites to keep routes open.";
                status.Text=Requests==null?$"Central map  ·  {Shown.Name(Shown.Home)}":PlannedSummary();
                if(Plan.Geography.Landform==5){legend.Text="Open ocean. Large explorable islands, smaller outlying islets and navigable sea lanes; crossings require flippers.";}
                else if(WalkEdges.IsChecked==true)
                {
                    legend.Text=legend.Text.Replace("Follow roads to cross between maps. ","");
                    legend.Text+="Walk across shared dry land. Water and cliffs still block travel.";
                }
            }
            clearSketch.Click+=(_,_)=>{if(Shown?.Dark==true)NightGuides=null;else Guides=null;Preview();};
            Artwork.Click+=async (_,_)=>
            {
                var previous=status.Text;
                while(true)
                {
                    _resizeDraft=null;
                    await PreviewTerrain(w,t=>status.Text=t);
                    if(Failure!=null || _resizeDraft==null)break;
                    var (axis,step)=_resizeDraft.Value;
                    int before=axis.SelectedIndex;
                    axis.SelectedIndex=before+step;
                    if(Generate.IsEnabled)continue;
                    var reason=status.Text;
                    axis.SelectedIndex=before;
                    status.Text="Grid unchanged. "+reason;
                    return;
                }
                if(SketchChanged){SketchChanged=false;Preview();}
                else if(Failure==null){status.Text=previous;ShowPlan();}
            };
            LiveTerrain.IsCheckedChanged+=(_,_)=>ShowPlan();
            map.PointerMoved+=(_,e)=>SkyTip(map,e.GetPosition(map));
            map.PointerPressed+=(_,e)=>SelectBiome(map,e.GetPosition(map));
            Pair.IsCheckedChanged+=(_,_)=>
            {
                if(NightGuides!=null)Preview();else ShowPlan();
            };
            Move.IsCheckedChanged+=(_,_)=>ShowPlan();
            WalkEdges.IsCheckedChanged+=(_,_)=>ShowPlan();
            ShowNight.IsCheckedChanged+=(_,_)=>ShowPlan();
            shuffle.Click+=(_,_)=>Seed.Value=Random.Shared.Next(1,999999);
            Extent.SelectionChanged+=(_,_)=>{
                if(Extent.SelectedIndex==3&&LiveTerrain.IsChecked==true){bool wasAdjusting=_adjusting;_adjusting=true;LiveTerrain.IsChecked=false;_adjusting=wasAdjusting;}
                Preview();
            };
            Across.SelectionChanged+=(_,_)=>Preview();Down.SelectionChanged+=(_,_)=>Preview();
            Seed.ValueChanged+=(_,_)=>Preview();
            // While the world is made: stopped at its next step, everything put back.
            bool stop=false;
            void Stop(){stop=true;status.Text="Stopping…";}
            cancel.Click+=(_,_)=>{if(Busy)Stop();else Close();};
            bool created=false;
            Closing+=(_,e)=>{if(Busy){e.Cancel=true;Stop();}};
            ProtectWindow(this,()=>created,"Your world preview, guides and settings");
            Closed+=(_,_)=>{_liveClosed=true;_worldSources.Clear();(map.Source as WriteableBitmap)?.Dispose();maker.CanvasMap.Bitmap?.Dispose();maker.Close();};
            Generate.Click+=async (_,_)=>{
                if(Busy || !Generate.IsEnabled)return;
                Busy=true;stop=false;Failure=null;Generate.IsEnabled=left.IsEnabled=options.IsEnabled=ShowNight.IsEnabled=false;
                try
                {
                    var settingsUsed=Snapshot($"World {Plan.Seed}");
                    var sketched=Guides!=null || Night!=null && NightGuides!=null;
                    var moved=Move.IsChecked==true;
                    await w.MakeContinent(Plan, TitleBox.Text, Move.IsChecked == true, (int)_scenery.Value,
                        t=>{if(stop)throw new OperationCanceledException("Stopped. Nothing was changed.");status.Text=t;},
                        RequestsFor(Plan), Night, Night == null ? null : RequestsFor(Night),
                        WalkEdges.IsChecked == true,(book,name)=>
                            (book.WorldHistory??=new()).Add(System.Text.Json.JsonSerializer.SerializeToElement(
                                new Generation(name,settingsUsed,moved,sketched))));
                    created=true;Busy=false;Close();
                }
                catch(Exception e)
                {
                    Busy=false;Generate.IsEnabled=left.IsEnabled=options.IsEnabled=ShowNight.IsEnabled=true;
                    status.Text=e.Message;
                    Failure=e;
                }
            };
            Preview();
        }
    }
}
