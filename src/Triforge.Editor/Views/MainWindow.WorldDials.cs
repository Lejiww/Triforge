using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ContinentWindow
    {
        private int _sliderRevision;
        private bool _sliderPending;
        private void ClearSliderQueue(){_sliderPending=false;_sliderRevision++;}
        private bool _adjusting;
        internal readonly CheckBox HoldLayout=new(),HoldScenery=new();
        private int _layoutLock,_sceneryLock;
        private void ShowLocks()
        {
            HoldLayout.Content="Hold terrain seed"+(_layoutLock>0?$"  {_layoutLock}":"");
            HoldScenery.Content="Hold scenery seed"+(_sceneryLock>0?$"  {_sceneryLock}":"");
        }
        internal readonly Dictionary<string,(Slider Dial,CheckBox Hold)> WorldLocks=new();
        private readonly Slider[] _weights=new Slider[16];
        private readonly TextBlock[] _shares=new TextBlock[16];
        private readonly StackPanel[] _palettes=[new(){Spacing=3},new(){Spacing=3}];
        private readonly TextBlock _landReport=FinePrint("");
        private readonly TextBlock _mixHeader=Section("Light World");
        private readonly Button _swapMix=SmallButton("Dark World");
        private readonly ComboBox _landform=new(){ItemsSource=new[]{"Island","Archipelago","Inland sea","Peninsula","Continent","Open ocean / islands"},SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch};
        private readonly CheckBox _falls=new(){Content="Waterfalls at river drops"};
        private Slider _worldStands,_worldCoverage,_worldWetlands,_worldShore,_worldBlend,_worldCleanup,_worldCliffs,_worldWeathering,_worldCrystals,_worldSpacing,_worldRoadWidth,_worldBranches;
        private Slider _islandDensity,_islandSize,_islandSpacing;
        private Slider _lakes,_lakeSize,_flowers,_brushDensity,_bareGround,_clumping;
        private Slider _contrast,_detail,_young,_clearings;
        private Slider _angle,_ridgeWidth,_temperature,_erosion,_steepness,_mountainRidges,_openEdges;
        private Slider _maxTier,_hillSize,_tierSpacing,_minHill,_rampCount,_vines,_trees,_plants,_verge,_treeGap,_clusters,_rocks;
        internal readonly ComboBox DarkCollection=new(){ItemsSource=new[]{"Classic · original game","Extended · custom biomes"},SelectedIndex=0};
        private readonly TextBlock _heightReport=FinePrint("");
        private Slider _sea,_extra,_scenery,_coasts,_hills,_rain,_patches,_rivers,_breadth,_bends;
        private static TextBlock FinePrint(string s)=>new(){Text=s,FontSize=12,TextWrapping=TextWrapping.Wrap};
        private static TextBlock Section(string s)=>new(){Text=s,Classes={"title"},FontSize=16};
        private static Button SmallButton(string s)=>new(){Content=s,Padding=new Thickness(9,6),FontSize=13,
            HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Center};
        private WorldGeography ReadLandscape()
        {
            int[] weights=Enumerable.Repeat(100,16).ToArray();
            foreach(int k in Kinds)weights[k]=(int)_weights[k].Value;
            return new((int)_coasts.Value,(int)_hills.Value,(int)_rain.Value,(int)_patches.Value,
                (int)_rivers.Value,(int)_breadth.Value,(int)_bends.Value,weights,
                (int)_maxTier.Value,(int)_hillSize.Value,(int)_tierSpacing.Value,(int)_minHill.Value,
                (int)_rampCount.Value,(int)_vines.Value,(int)_trees.Value,(int)_plants.Value,(int)_verge.Value,
                (int)_treeGap.Value,(int)_clusters.Value,(int)_rocks.Value,
                _landform.SelectedIndex,(int)_angle.Value,(int)_ridgeWidth.Value,(int)_temperature.Value,(int)_erosion.Value,_falls.IsChecked==true,(int)_contrast.Value,(int)_detail.Value,DarkCollection.SelectedIndex==0,(int)_young.Value,(int)_clearings.Value,
                (int)_lakes.Value,(int)_lakeSize.Value,(int)_flowers.Value,(int)_brushDensity.Value,(int)_bareGround.Value,(int)_clumping.Value,
                (int)_worldCoverage.Value,(int)_worldWetlands.Value,(int)_worldShore.Value,(int)_worldBlend.Value,(int)_worldCleanup.Value,(int)_worldCliffs.Value,(int)_worldWeathering.Value,(int)_worldCrystals.Value,(int)_worldSpacing.Value,(int)_worldRoadWidth.Value,(int)_worldBranches.Value,(int)_worldStands.Value,_layoutLock,_sceneryLock,0,(int)_steepness.Value,(int)_mountainRidges.Value,(int)_openEdges.Value,(int)_islandDensity.Value,(int)_islandSize.Value,(int)_islandSpacing.Value);
        }

        private Action _showPopulation;
        private Control WorldPages(StackPanel world,Control population,Action preview,Triforge.Editor.Engine.DecorBook book)
        {
            void Later()
            {
                if(_adjusting || Busy)return;
                Generate.IsEnabled=false;
                if(LiveTerrain.IsChecked==true)_liveLegend.Text="Updating terrain…";
                if(_sliderPending)return;
                _sliderPending=true;
                _=RefreshSliders(++_sliderRevision);
            }

            async Task RefreshSliders(int revision)
            {
                // Coalesce continuous input into one pending update. Finish the
                // current frame before sampling all controls for the next one.
                await Task.Delay(110);
                if(_liveWorking && LiveTerrain.IsChecked==true)await LiveDrawing;
                if(_liveClosed || revision!=_sliderRevision)return;
                _sliderPending=false;
                preview();
            }

            StackPanel Page()=>new(){Spacing=5,Margin=new Thickness(0,0,9,0)};
            var height=Page();var scenery=Page();var terrain=Page();var mix=Page();var library=Page();
            var editors=new Control[]{world,terrain,height,scenery,mix,population,library};
            var pages=new Grid();
            var nav=new Grid{ColumnDefinitions=new("*,*"),RowDefinitions=new("Auto,Auto,Auto,Auto"),RowSpacing=4,ColumnSpacing=4};
            var labels=new[]{"World","Terrain","Height","Scenery","Biomes","Population","Presets"};
            var tabs=labels.Select(SmallButton).ToArray();
            var outer=new Grid{RowDefinitions=new("Auto,*"),RowSpacing=10};
            Grid.SetRow(pages,1);outer.Children.Add(nav);outer.Children.Add(pages);
            void Select(int index)
            {
                for(int n=0;n<tabs.Length;n++)
                {
                    pages.Children[n].IsVisible=n==index;
                    if(n==index)tabs[n].Classes.Add("gold");else tabs[n].Classes.Remove("gold");
                }
            }
            for(int n=0;n<tabs.Length;n++)
            {
                int id=n;
                var button=tabs[n];Grid.SetColumn(button,n%2);Grid.SetRow(button,n/2);
                button.Name="WorldPage"+labels[n];button.Click+=(_,_)=>Select(id);
                nav.Children.Add(button);
                pages.Children.Add(new ScrollViewer{Content=editors[n],HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled});
            }
            _showPopulation=()=>Select(5);
            Select(0);
            Slider Dial(StackPanel into,string title,string id,int start,int min=0,int max=100,int step=1,string suffix="%")
            {
                var caption=FinePrint("");
                var dial=new Slider{Name="Atlas"+id,Minimum=min,Maximum=max,Value=start,TickFrequency=step,
                    IsSnapToTickEnabled=true,Height=34,SmallChange=step,LargeChange=Math.Max(step,(max-min)/10)};
                void Value()=>caption.Text=$"{title}  ·  {(int)dial.Value}{suffix}";
                dial.ValueChanged+=(_,_)=>{Value();Later();};Value();
                var hold=new CheckBox{Content="Lock",FontSize=12,MinHeight=24,Name="Hold"+id};
                ToolTip.SetTip(hold,"Keep "+title.ToLowerInvariant()+" across presets and resets.");
                Avalonia.Automation.AutomationProperties.SetName(hold,"Lock "+title);
                WorldLocks[id]=(dial,hold);
                into.Children.Add(new DockPanel{Children={Docked(hold,Dock.Right),caption}});
                into.Children.Add(dial);return dial;
            }
            world.Children.Add(Section("When changing seeds"));
            world.Children.Add(HoldLayout);world.Children.Add(HoldScenery);
            world.Children.Add(FinePrint("Keep terrain to reroll just scenery. Land, water, elevation and routes share a seed so crossings line up. Scenery fits around the new terrain."));
            ShowLocks();
            HoldLayout.IsCheckedChanged+=(_,_)=>{
                if(_adjusting)return;
                _layoutLock=HoldLayout.IsChecked==true?(int)(Seed.Value??1):0;ShowLocks();Later();
            };
            HoldScenery.IsCheckedChanged+=(_,_)=>{
                if(_adjusting)return;
                _sceneryLock=HoldScenery.IsChecked==true?(int)(Seed.Value??1):0;ShowLocks();Later();
            };
            terrain.Children.Add(Section("Land & water"));
            terrain.Children.Add(_landReport);
            terrain.Children.Add(_landform);
            _islandDensity=Dial(terrain,"Island density","IslandDensity",45);
            _islandSize=Dial(terrain,"Island size","IslandSize",68);
            _islandSpacing=Dial(terrain,"Island spacing","IslandSpacing",50);
            void OceanDials(){foreach(var d in new[]{_islandDensity,_islandSize,_islandSpacing})d.IsEnabled=_landform.SelectedIndex==5;}
            OceanDials();_landform.SelectionChanged+=(_,_)=>{OceanDials();Later();};
            _contrast=Dial(terrain,"Regional contrast","Contrast",75);
            ToolTip.SetTip(_contrast,"Shape ridges and valleys in the Light World, broken peaks, mire channels and stepped terraces in the Dark World. Zero keeps the broad continental climate.");
            _sea=Dial(terrain,"Sea level","Sea",50);
            _coasts=Dial(terrain,"Coast roughness","Coasts",50);
            _lakes=Dial(terrain,"Inland lake frequency","Lakes",35);
            _lakeSize=Dial(terrain,"Lake size","LakeSize",45);
            _lakes.ValueChanged+=(_,_)=>_lakeSize.IsEnabled=_lakes.Value>0;
            terrain.Children.Add(FinePrint("Adds ponds and Dark World crater lakes where space allows. Use Rivers and Sea level to control the other water features."));
            terrain.Children.Add(Section("Ground & polish"));
            _worldCoverage=Dial(terrain,"Ground coverage","Coverage",100);
            _worldWetlands=Dial(terrain,"Wetlands","Wetlands",50);
            _worldShore=Dial(terrain,"Lake shore roughness","Shore",50);
            _worldBlend=Dial(terrain,"Ground and shore blending","Blend",68);
            _worldCleanup=Dial(terrain,"Patch cleanup","Cleanup",52);
            terrain.Children.Add(FinePrint("Coverage sets how much open ground receives biome textures and scenery. Water, ramps and connections stay intact."));
            height.Children.Add(Section("Hills & terraces"));
            height.Children.Add(_heightReport);
            _hills=Dial(height,"Hill frequency","Hills",50);
            _maxTier=Dial(height,"Height (tiers)","MaxTier",2,1,MaxHill,1,"");
            _steepness=Dial(height,"Steepness","Steepness",57);
            _mountainRidges=Dial(height,"Mountain ridges","MountainRidges",60);
            _openEdges=Dial(height,"Open cliff edges (1 = open)","OpenEdges",1,0,1,1,"");
            ToolTip.SetTip(_openEdges,"Continue elevation across generated map boundaries. Zero closes each map with low ground at its borders.");
            _hillSize=Dial(height,"Hill size","HillSize",100,50,200,5);
            _tierSpacing=Dial(height,"Space between tiers","TierSpacing",100,50,150,5);
            _minHill=Dial(height,"Minimum plateau","MinHill",13,13,120,1," tiles");
            _rampCount=Dial(height,"Ramp limit per terrace","RampCount",1,1,4,1,"");
            _angle=Dial(height,"Range direction","Angle",0,0,180,5,"°");
            _ridgeWidth=Dial(height,"Ridge width","RidgeWidth",100,40,200,5);
            _erosion=Dial(height,"Erosion passes","Erosion",1,0,4,1,"");
            height.Children.Add(FinePrint("Same relief rules as Terrain generation. Ridges can stay sheer and continue across maps; road passes stay clear."));
            void EnableHeight()
            {
                _maxTier.IsEnabled=_hillSize.IsEnabled=_minHill.IsEnabled=_steepness.IsEnabled=_mountainRidges.IsEnabled=_openEdges.IsEnabled=_hills.Value>0;
                _tierSpacing.IsEnabled=_hills.Value>0 && _maxTier.Value>1;
            }
            _hills.ValueChanged+=(_,_)=>EnableHeight();
            _maxTier.ValueChanged+=(_,_)=>EnableHeight();
            height.Children.Add(Section("Geology"));
            _worldCliffs=Dial(height,"Isolated cliffs","Cliffs",0);
            _worldWeathering=Dial(height,"Cliff weathering","Weathering",34);
            height.Children.Add(FinePrint("Isolated cliffs use the same outcrop shapes as individual maps. Set to zero for terraces alone."));
            var resetHeight=SmallButton("Reset height");
            resetHeight.Click+=(_,_)=>ChangeTogether(()=>ApplyHeight(WorldGeography.Standard),preview);
            height.Children.Add(resetHeight);
            _temperature=Dial(terrain,"Temperature","Temperature",50);
            _rain=Dial(terrain,"Rainfall","Rain",50);
            scenery.Children.Add(Section("Vegetation & details"));
            _detail=Dial(scenery,"Local detail","Detail",70);
            ToolTip.SetTip(_detail,"Group vegetation into glades, flower beds and rock outcrops in both worlds. Add fine relief to the terrain.");
            _scenery=Dial(scenery,"Scenery density","Scenery",58);
            scenery.Children.Add(FinePrint("Tree, plant, rock and verge densities scale with the overall setting. Vines are independent."));
            _trees=Dial(scenery,"Trees","Trees",100,0,200,5);
            _young=Dial(scenery,"Saplings","Saplings",27);
            ToolTip.SetTip(_young,"Chance to try a sapling instead of a mature tree. More fit in tight spaces. At 100% every tree is young.");
            _clearings=Dial(scenery,"Forest clearings","Clearings",30);
            ToolTip.SetTip(_clearings,"Open glades within natural groves. Painted forest keeps its trees.");
            _worldStands=Dial(scenery,"Overlapping tree groups","Stands",0);
            ToolTip.SetTip(_worldStands,"Trees close together become one group you can edit. With tree spacing 0 their tops overlap.");
            _treeGap=Dial(scenery,"Tree spacing","TreeGap",0,0,5,1," tiles");
            _clusters=Dial(scenery,"Grove size","Clusters",100,50,200,5);
            scenery.Children.Add(Section("Ground cover"));
            _plants=Dial(scenery,"Overall plant density","Plants",100,0,200,5);
            _flowers=Dial(scenery,"Flowers","Flowers",100,0,200,5);
            _brushDensity=Dial(scenery,"Underbrush","Underbrush",100,0,200,5);
            _clumping=Dial(scenery,"Clustering","Clumping",65);
            _bareGround=Dial(scenery,"Bare ground","BareGround",10);
            scenery.Children.Add(FinePrint("Flowers favor open ground. Brush gathers under trees and along banks. Bare ground thins low plants and loose stones."));
            _rocks=Dial(scenery,"Rocks","Rocks",100,0,200,5);
            _verge=Dial(scenery,"Roadside & shore details","Verge",100,0,200,5);
            _vines=Dial(scenery,"Cliff vines","Vines",30);
            _worldCrystals=Dial(scenery,"Crystal formations","Crystals",0);
            _worldSpacing=Dial(scenery,"Spacing near obstacles and paths","Spacing",45);
            scenery.Children.Add(FinePrint("Crystals appear only when you turn them up. The Classic Dark World keeps the game's own stone."));
            var resetScenery=SmallButton("Reset scenery");
            resetScenery.Click+=(_,_)=>ChangeTogether(()=>ApplyScenery(WorldGeography.Standard,58),preview);
            scenery.Children.Add(resetScenery);
            ToolTip.SetTip(_scenery,"Adjust trees, bushes and small details in the terrain preview.");
            ToolTip.SetTip(_hills,"Zero removes natural terraces. Required mountain passes are independent.");
            terrain.Children.Add(Section("Rivers"));
            _rivers=Dial(terrain,"Sources","Rivers",1,0,8,1,"");
            _breadth=Dial(terrain,"River width","Breadth",100,75,200,5);
            terrain.Children.Add(_falls);
            _falls.IsCheckedChanged+=(_,_)=>Later();
            _rivers.ValueChanged+=(_,_)=>_breadth.IsEnabled=_rivers.Value>0;
            terrain.Children.Add(FinePrint("Streams can merge. Small islands may fit fewer sources."));
            terrain.Children.Add(Section("Roads"));
            _extra=Dial(terrain,"Extra roads","Roads",40);
            _bends=Dial(terrain,"Winding paths","Bends",50);
            _worldRoadWidth=Dial(terrain,"Path width","RoadWidth",2,1,6,1,"");
            _worldBranches=Dial(terrain,"Local trail branches","Branches",0,0,4,1,"");
            terrain.Children.Add(FinePrint("Trails branch out from regional hubs. Border crossings always keep two transfer lanes."));
            terrain.Children.Add(FinePrint("Every region keeps a connecting road. Extra roads add loops where the land allows."));
            var restore=SmallButton("Reset terrain, height & scenery");
            restore.Click+=(_,_)=>ChangeTogether(()=>ApplyLand(new LandSettings(),false),preview);
            terrain.Children.Add(restore);

            mix.Children.Add(Section("Dark World collection"));
            mix.Children.Add(DarkCollection);
            DarkCollection.SelectionChanged+=(_,_)=>{if(!_adjusting && !Busy)preview();};
            mix.Children.Add(FinePrint("Classic uses original game colors, trees and plants. Extended keeps crystals, spectral flowers and volcanic scenery. Dark World creation remains optional."));
            mix.Children.Add(Section("Biome frequency"));
            _patches=Dial(mix,"Biome size","Patches",50);
            mix.Children.Add(FinePrint("Weights shift natural boundaries. 100% keeps the usual preference. Zero removes a biome. The right column shows actual land share."));
            mix.Children.Add(new DockPanel{Children={Docked(_swapMix,Dock.Right),_mixHeader}});
            _swapMix.Click+=(_,_)=>ShowNight.IsChecked=!Shown.Dark;
            foreach(var panel in _palettes)mix.Children.Add(panel);
            uint[] colors=[0,0,0x978783,0x98ac72,0x457e73,0x5c9980,0xc99758,0xe4c080,0x306340,0x79a557,
                0x475342,0x746073,0x326267,0x935f58,0x694783,0xbf4828];
            foreach(int k in Kinds)
            {
                var panel=_palettes[k<10?0:1];
                var label=FinePrint("");
                var swatch=new Border{Background=new SolidColorBrush(Color.FromUInt32(0xff000000u|colors[k])),
                    Width=12,Height=12,CornerRadius=new CornerRadius(3),Margin=new Thickness(0,0,6,0)};
                var share=_shares[k]=FinePrint("");
                var bar=new DockPanel{Children={Docked(swatch,Dock.Left),Docked(share,Dock.Right),label}};
                panel.Children.Add(bar);
                var dial=_weights[k]=new Slider{Name="BiomeWeight"+k,Minimum=0,Maximum=300,Value=100,
                    TickFrequency=5,SmallChange=5,LargeChange=25,Height=23,IsSnapToTickEnabled=true};
                void Caption()=>label.Text=Continent.Biome(k,DarkCollection.SelectedIndex==0)+"  ·  "+(dial.Value==0?"Off":$"{(int)dial.Value}%");
                Caption();
                DarkCollection.SelectionChanged+=(_,_)=>Caption();
                dial.ValueChanged+=(_,e)=>{
                    if(!_adjusting && dial.Value==0 && Kinds.Where(i=>(i<10)==(k<10)).All(i=>_weights[i].Value==0))
                    {
                        dial.Value=Math.Max(5,e.OldValue);
                        _mixHeader.Text="Keep one biome";
                        return;
                    }
                    Caption();Later();
                };
                panel.Children.Add(dial);
            }
            var restoreMix=SmallButton("Reset this world’s weights");
            restoreMix.Click+=(_,_)=>ChangeTogether(()=>{
                foreach(int k in Kinds)if((k>=10)==Shown.Dark)_weights[k].Value=100;
            },preview);
            mix.Children.Add(restoreMix);
            mix.Children.Add(FinePrint("Keep at least one biome per world. Population settings follow the dominant biome of each region."));
            PresetPage(library,preview,book);
            return outer;
        }

        private void ChangeTogether(Action change,Action preview,bool keepHeld=true)
        {
            ClearSliderQueue();
            _adjusting=true;
            var held=WorldLocks.Values.Where(v=>keepHeld && v.Hold.IsChecked==true).Select(v=>(v.Dial,v.Dial.Value)).ToArray();
            try
            {
                change();
                foreach(var (dial,value) in held)dial.Value=value;
            }
            finally{_adjusting=false;}
            preview();
        }
        private void ReportLandscape()
        {
            var a=Shown;
            var counts=new int[16];
            int land=0,hills=0,highest=0,total=a.Width*a.Height;
            for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)
            {
                if(a.Water.Contains(new(x,y)))continue;
                land++;counts[a.Soil[y,x]]++;
                if(a.Rise[y,x]>0){hills++;highest=Math.Max(highest,a.Rise[y,x]);}
            }
            _heightReport.Text=$"{100d*hills/Math.Max(1,land):0}% hilly  ·  Peak level {highest}  ·  Ramps {a.Ramps.Count/2}";
            _landReport.Text=$"{(a.Dark?"Dark":"Light")}  ·  {100d*land/total:0}% land  ·  {100d*hills/Math.Max(1,land):0}% hilly\n"+
                $"{a.Springs} river sources  ·  {a.Links.Count} road links";
            _mixHeader.Text=a.Dark?"Dark World":"Light World";
            _swapMix.Content=a.Dark?"View Light":"View Dark";
            _swapMix.IsVisible=Night!=null;
            _palettes[0].IsVisible=!a.Dark;_palettes[1].IsVisible=a.Dark;
            foreach(int k in Kinds)_shares[k].Text=counts[k]==0?"—":$"{100d*counts[k]/Math.Max(1,land):0.#}%";
        }
    }
}
