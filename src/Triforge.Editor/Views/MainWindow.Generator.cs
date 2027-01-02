using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // The generator is an editor mode. Keep the exact tools, scroll offsets and
    // selection behind it. A preview never starts a stroke or writes a tile.
    private Control _generatorView;
    internal Task GeneratorCommit=Task.CompletedTask;
    internal void OpenGenerator(string regional=null)
    {
        if(regional=="Castle"){_state.Text="Castles are made in Buildings.";return;}
        if (VanillaOnly) { StartNativeField(); return; }
        if(!TerrainTools || Shapes!=null || EventsOn || UpperPainting || _painting || _picking ||
            _open?.Kind!=MapKind.Field || _worldBroken || !CanPaint || !GeneratorCommit.IsCompleted)return;
        if(_after || _typesView || _mirrorView){_state.Text="Go back to the normal view of the map first.";return;}
        var w=Shapes=new ShapeWindow(this,true);
        var host=(Panel)Content;
        _generatorView=w.GeneratorView();
        _terrainTouched=false;
        WatchPreview(_generatorView,()=>_terrainTouched=true);
        host.Children.Add(_generatorView);
        host.Children[0].IsEnabled=false;
        w.Climate.Focus();
    }

    internal void FinishGenerator(bool apply)
    {
        if(Shapes is not {Studio:true} w || apply && !w.ApplyButton.IsEnabled)return;
        var host=(Panel)Content;
        host.Children.Remove(_generatorView);
        host.Children[0].IsEnabled=true;
        _generatorView=null;
        Shapes=null;
        w.EndGenerator();
        if(GeneratorsOpen && GeneratorButtons.TryGetValue("Terrain",out var origin))origin.Focus();
        else _map.Focus();
        if(apply)GeneratorCommit=CommitShape(w);
    }

    internal sealed partial class ShapeWindow
    {
        internal readonly bool Studio;
        internal readonly Dictionary<string,Slider> Sliders=new();
        internal readonly Dictionary<string,CheckBox> Locks=new();
        internal readonly Dictionary<string,ToggleButton> Pins=new();
        internal readonly CheckBox Compare=new(){Content="Original"};
        internal readonly TextBlock GeneratorStatus=Muted("");
        private readonly TextBlock _routeLegend=Muted("");
        private readonly TextBlock _live=new(){FontWeight=FontWeight.SemiBold,VerticalAlignment=VerticalAlignment.Center};
        private readonly Dictionary<string,StackPanel> _studioGroups=new();
        private readonly Dictionary<string,Button> _headers=new();
        private bool _loadingStudio;
        private long _studioDeadline;
        private int StudioDelay()
        {
            // Coalesce slider messages without waiting for the pointer to stop.
            long now=Environment.TickCount64;
            int delay=NextPreviewDelay();
            if(_studioDeadline==0)_studioDeadline=now+delay;
            return (int)Math.Clamp(_studioDeadline-now,1,delay);
        }
        private bool Comparing=>Compare.IsChecked==true;
        private int Dial(string label)=>(int)Sliders[label].Value;
        private bool Frozen(string label)=>Locks[label].IsChecked==true;
        private static readonly string[] Sections=["Ground","Elevation","Water","Vegetation","Geology","Paths","Polish"];
        private static readonly (string group,string name,int min,int max,int value,string tip)[] Dials=[
            ("Ground","Coverage",0,100,100,"Share of open ground included in the preview."),
            ("Ground","Region size",0,100,56,"Larger values join small patches into broad areas."),
            ("Ground","Bare ground",0,100,28,"Amount of exposed earth, gravel or dark veins."),
            ("Elevation","Hill frequency",0,100,42,"How much of the open ground is covered with hills."),
            ("Elevation","Height",1,MaxHill,2,"Maximum number of tiers. Narrow hills have fewer tiers."),
            ("Elevation","Steepness",0,100,57,"Move the next ledge closer to the edge."),
            ("Elevation","Mountain ridges",0,100,0,"Vary terrace spacing and elevation along ridges. Zero gives conventional hills."),
            ("Elevation","Open cliff edges",0,1,1,"Continue raised terrain past the map border; turn off to close the silhouette."),
            ("Elevation","Ramps",0,100,65,"Open approaches from low ground onto each hill."),
            ("Water","Lake size",0,100,34,"Expand pools from the lowest patches of terrain."),
            ("Water","Rivers",0,100,0,"Add winding channels across open ground."),
            ("Water","Shore roughness",0,100,38,"Break up long smooth banks with small coves."),
            ("Vegetation","Tree density",0,100,58,"Plant whole trees where their footprints fit."),
            ("Vegetation","Saplings",0,100,27,"Chance to plant a young tree or a small fen cap. At 100%, all new trees are young."),
            ("Vegetation","Tree spacing",0,100,20,"Lower values stagger trees and overlap their crowns while leaving room to walk between trunks. Higher values open up the grove."),
            ("Vegetation","Clustering",0,100,48,"Gather trees and smaller plants into groves."),
            ("Vegetation","Underbrush",0,100,38,"Scatter bushes, ferns and moss in the gaps."),
            ("Vegetation","Flowers",0,100,42,"Scatter blooms on clear ground."),
            ("Vegetation","Vines",0,100,44,"Grow local plants on cliff faces and trailing vines on the ground."),
            ("Geology","Rocks",0,100,25,"Place throwable stones away from entrances and narrow gaps."),
            ("Geology","Cliffs",0,100,26,"Grow steep isolated outcrops between the hills."),
            ("Geology","Crystals",0,100,0,"Grow single gems and larger crystal clusters."),
            ("Geology","Erosion",0,100,34,"Weather outcrop edges and scatter loose stone."),
            ("Paths","Width",1,6,2,"Width in tiles. Set Connections to zero to remove paths."),
            ("Paths","Winding",0,100,39,"How much the paths bend on their way."),
            ("Paths","Connections",0,4,1,"Number of linked trail branches. Zero removes the network."),
            ("Polish","Blending",0,100,68,"Soften soil boundaries and add small details along the shore."),
            ("Polish","Spacing",0,100,45,"Leave larger gaps between scenery and clear space beside trails."),
            ("Polish","Cleanup",0,100,52,"Smooth narrow spurs and discard small isolated patches.")];

        private void StudioBusy(bool busy)
        {
            if(!busy)_studioDeadline=0;
            _live.Text=busy?"Updating…":Comparing?"Original map":"Live preview";
            _live.Foreground=busy?Ui.Gold:Ui.Ok;
            GeneratorStatus.Text=busy?"Updating terrain…":Comparing?"This is the map as it was.":_count.Text.Split('\n')[0];
            _routeLegend.Text=!busy && !Comparing && ApplyButton.IsEnabled && RouteSummary.Length>0?
                RouteSummary.Replace("\n","     /     "):
                $"{_w._open.Name}  ·  {_width} × {_height}     /     Section locks keep placement. Padlocks keep slider values.";
            _routeLegend.Foreground=OpenRegions>1 && !busy && !Comparing?Ui.Gold:Ui.Muted;
            foreach(var l in Locks.Values)l.IsEnabled=!busy && _lastWorld!=null;
            if(!busy && Comparing)ApplyButton.IsEnabled=false;
        }

        private void StudioChange()
        {
            if(_loadingStudio)return;
            if(Comparing)Compare.IsChecked=false;
            else Refresh();
        }

        private void Defaults()
        {
            if(Climate.SelectedIndex<0)return;
            _loadingStudio=true;
            int b=Climate.SelectedIndex;
            var d=_defaults[b];
            foreach(var (group,name,_,_,value,_) in Dials)
            {
                if(Frozen(group) || Pins[name].IsChecked==true)continue;
                Sliders[name].Value=name switch{
                    "Saplings"=>ClassicDark && b>=8?0:YoungDefault(b),"Tree spacing"=>GapDefault(b),
                    "Tree density"=>ClassicDark && b>=8?b switch{8=>92,9=>22,10=>44,11=>46,_=>12}:b is 10 or 11?23:b==9?18:d[0],"Underbrush"=>b>=8?13:d[1]*.65,"Flowers"=>b==7?95:b==2?70:d[1]*.48,
                    "Lake size"=>d[2],"Bare ground"=>d[3],"Region size"=>d[4],"Vines"=>b is 3 or 4 or 8 or 10?80:29,
                    "Hill frequency"=>b==8 && ClassicDark?12:b is 5 or 9 or 12?76:b is 4 or 7 or 10 or 11?13:38,
                    "Cliffs"=>b==8 && ClassicDark?0:b is 5 or 9 or 12?64:b is 4 or 7 or 10 or 11?0:14,"Rocks"=>b is 5 or 9 or 12?66:17,
                    "Crystals"=>ClassicDark?0:b>=9?d[0]+16:b==8?11:0,"Rivers"=>b==12?36:b is 4 or 10?30:0,
                    "Mountain ridges"=>b is 5 or 9 or 12?65:0,
                    "Height"=>b is 5 or 9 or 12?5:2,_=>value};
            }
            if(!Frozen("Water"))BankStyle.SelectedIndex=b is 5 or 9 or 12?2:b==6?1:0;
            _loadingStudio=false;
            StudioChange();
        }

        private void ExpandGroup(string name,bool open)
        {
            _studioGroups[name].IsVisible=open;
            _headers[name].Content=(open?"▾   ":"▸   ")+name;
        }

        private Control Section(string name)
        {
            var body=_studioGroups[name]=new StackPanel{Spacing=1,Margin=new Thickness(6,0,5,6)};
            var header=_headers[name]=ActionButton("",()=>ExpandGroup(name,!body.IsVisible));
            header.Foreground=Ui.Gold;header.FontWeight=FontWeight.Bold;
            header.HorizontalAlignment=HorizontalAlignment.Stretch;
            header.HorizontalContentAlignment=HorizontalAlignment.Left;
            header.Background=Brushes.Transparent;
            var hold=Locks[name]=new CheckBox{Content="Lock",Margin=new Thickness(0,0,8,0),FontSize=12};
            ToolTip.SetTip(hold,name=="Polish"?"Keep these settings across preset changes.":"Keep this part of the preview in place when you change the seed or biome.");
            hold.IsCheckedChanged+=(_,_)=>{
                LayerHelp();
                body.IsEnabled=!Frozen(name);
                if(name=="Elevation")Sliders["Cliffs"].IsEnabled=!Frozen(name) && Pins["Cliffs"].IsChecked!=true;
                hold.Content=Frozen(name)?"Locked":"Lock";
                hold.Foreground=Frozen(name)?Ui.Gold:Ui.Muted;
                if(!Frozen(name))StudioChange();
            };
            if(name=="Water")
            {
                body.Children.Add(BankStyle);
                BankStyle.SelectionChanged+=(_,_)=>StudioChange();
            }
            foreach(var def in Dials.Where(x=>x.group==name))
            {
                string key=def.name;
                var s=Sliders[key]=new Slider {Minimum=def.min,Maximum=def.max,Value=def.value,
                    IsSnapToTickEnabled=true,TickFrequency=1,Height=32,MinHeight=0,VerticalAlignment=VerticalAlignment.Center};
                var label=new TextBlock{Text=key,Width=105,FontSize=13,VerticalAlignment=VerticalAlignment.Center};
                var reading=new TextBlock{Width=42,TextAlignment=TextAlignment.Right,Foreground=Ui.Cream,FontSize=13,VerticalAlignment=VerticalAlignment.Center};
                void Read()=>reading.Text=key=="Open cliff edges"?(Dial(key)>0?"Open":"Closed"):Dial(key)+(def.max==100?"%":"");
                Read();
                s.ValueChanged+=(_,_)=>{Read();if(key=="Coverage")UpdateSky();StudioChange();};
                var pin=Pins[key]=new ToggleButton { Padding=new Thickness(3),Width=24,Height=25,MinHeight=0,MinWidth=0,
                    Margin=new Thickness(5,0,0,0),VerticalAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Center };
                void Pin()
                {
                    bool on=pin.IsChecked==true;
                    pin.Content=Ui.Icon((on?"M6 10H18V21H6Z M8 10V7a4 4 0 0 1 8 0V10 M12 14V17":
                        "M6 10H18V21H6Z M8 10V7a4 4 0 0 1 8 0 M12 14V17",true),14,on?Ui.GoldInk:Ui.Muted);
                    s.IsEnabled=!on && (key!="Cliffs" || !Frozen("Elevation"));
                }
                Pin();pin.IsCheckedChanged+=(_,_)=>Pin();
                ToolTip.SetTip(pin,"Lock just the "+key.ToLowerInvariant()+" value across presets.");
                Avalonia.Automation.AutomationProperties.SetName(pin,"Lock "+key);
                Avalonia.Automation.AutomationProperties.SetName(s,key);
                var row=new DockPanel {Children={Docked(label,Dock.Left),Docked(pin,Dock.Right),Docked(reading,Dock.Right),s}};
                ToolTip.SetTip(label,def.tip);
                body.Children.Add(row);
            }
            ExpandGroup(name,name is "Ground" or "Elevation");
            return new Border{Background=Ui.Island,CornerRadius=new CornerRadius(8),Child=new StackPanel{Children={
                new DockPanel{Children={Docked(hold,Dock.Right),header}},body}}};
        }

        internal Control GeneratorView()
        {
            _loadingStudio=true;
            var scroll=new StackPanel {Spacing=5,Margin=new Thickness(0,0,9,0)};
            scroll.Children.Add(LayerOptions());
            foreach(string name in Sections)
            {
                scroll.Children.Add(Section(name));
            }
            var seedLock=new CheckBox{Content="Lock",FontSize=12,VerticalAlignment=VerticalAlignment.Center};
            WildSeed.ShowButtonSpinner=false;WildSeed.Width=95;
            var next=ActionButton("New seed",()=>WildSeed.Value=Random.Shared.Next(10000000));
            seedLock.IsCheckedChanged+=(_,_)=>next.IsEnabled=WildSeed.IsEnabled=seedLock.IsChecked!=true;
            WildSeed.ValueChanged+=(_,_)=>StudioChange();
            Climate.SelectionChanged+=(_,_)=>Defaults();
            var all=ActionButton("Expand all",()=>{
                bool expand=_studioGroups.Values.Any(x=>!x.IsVisible);
                foreach(string n in Sections)ExpandGroup(n,expand);
            });
            all.Click+=(_,_)=>all.Content=_studioGroups.Values.All(x=>x.IsVisible)?"Collapse all":"Expand all";
            var defaults=ActionButton("Defaults",Defaults);
            var unlock=ActionButton("Unlock all",()=>{
                _loadingStudio=true;
                foreach(var l in Locks.Values)l.IsChecked=false;
                foreach(var pin in Pins.Values)pin.IsChecked=false;
                seedLock.IsChecked=false;
                _loadingStudio=false;StudioChange();
            });
            foreach(var b in new[]{all,defaults,unlock}){b.FontSize=12;b.Padding=new Thickness(9,5);}
            var title=new TextBlock{Text="Terrain generator",Classes={"title"},FontSize=21};
            var header=new StackPanel{Spacing=5,Margin=new Thickness(0,0,8,8),Children={
                title,DarkCollection,Climate,
                Row(new TextBlock{Text="Seed",VerticalAlignment=VerticalAlignment.Center},WildSeed,next,seedLock),
                Row(all,defaults,unlock)}};
            ApplyButton.Classes.Add("accent");
            ApplyButton.Content=new TextBlock{Text="Apply terrain",Foreground=Ui.GoldInk,FontWeight=FontWeight.Bold};
            var cancel=ActionButton(_w.GeneratorsOpen?"Back to Generate":"Cancel",()=>_=_w.LeaveTerrain());
            var footer=new StackPanel{Margin=new Thickness(0,6,8,0),Children={GeneratorStatus,Row(ApplyButton,cancel)}};
            var left=new Border{Width=348,Padding=new Thickness(12,12,3,12),Background=Ui.Head,Child=
                new DockPanel {Children={Docked(header,Dock.Top),Docked(footer,Dock.Bottom),
                    new ScrollViewer{Content=scroll,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}}}};
            var grid=new CheckBox{Content="Grid"};
            grid.IsCheckedChanged+=(_,_)=>CanvasMap.ShowGrid=grid.IsChecked==true;
            ShowSlopes.Content="Ledges";
            ToolTip.SetTip(ShowSlopes,"Red marks solid ledges, gold marks open ramps and pink stripes mark separate areas of open ground.");
            ShowSlopes.IsCheckedChanged+=(_,_)=>StudioChange();
            Compare.IsCheckedChanged+=(_,_)=>Refresh();
            var canvas=new ScrollViewer{Content=CanvasMap,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            CanvasMap.HorizontalAlignment=HorizontalAlignment.Center;
            CanvasMap.VerticalAlignment=VerticalAlignment.Center;
            bool fit=true;
            void Fit()
            {
                fit=true;
                if(canvas.Bounds.Width>0)CanvasMap.Scale=Math.Min(4,Math.Min((canvas.Bounds.Width-22)/_original.Width,(canvas.Bounds.Height-22)/_original.Height));
            }
            canvas.SizeChanged+=(_,_)=>{if(fit)Fit();};
            var dock = new Button();
            void DockSettings()
            {
                dock.Content = _w.ToolsOnRight ? "Dock left" : "Dock right";
                DockPanel.SetDock(left,_w.ToolsOnRight ? Dock.Right : Dock.Left);
            }
            dock.Click += (_,_) => { _w.SetToolSide(!_w.ToolsOnRight); DockSettings(); };
            DockSettings();
            var bar=new DockPanel{Margin=new Thickness(12,9),Children={
                Docked(Row(dock,Compare,ShowSlopes,grid,ActionButton("−",()=>{fit=false;CanvasMap.Scale/=1.25;}),
                    ActionButton("Fit",Fit),ActionButton("+",()=>{fit=false;CanvasMap.Scale*=1.25;})),Dock.Right),_live}};
            var legend=_routeLegend;
            legend.Margin=new Thickness(14,8);
            var view=new DockPanel{Background=Ui.Bg,Children={left,Docked(bar,Dock.Top),Docked(legend,Dock.Bottom),
                new Border{Background=Ui.MapBack,Child=canvas}}};
            Defaults();
            return view;
        }

        internal void EndGenerator()
        {
            ++_generation;
            _wavePic=null;
            CanvasMap.Bitmap?.Dispose();
            Close();
        }
    }
}
