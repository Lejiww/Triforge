using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private bool Generating=>Style=="Wilderness";
        private bool UsingBiome=>Generating || Style=="Biome brush";
        private readonly TextBlock _drawTitle=Head("Draw");
        private StackPanel _sketchRow,_biomePanel,_genPanel;
        private static ComboBox Options(params string[] values)=>new(){ ItemsSource=values,SelectedIndex=0,
            MaxDropDownHeight=350,HorizontalAlignment=HorizontalAlignment.Stretch };
        internal readonly ComboBox Climate=Options("Mixed woodland","Birch forest","Cherry grove","Ancient forest","Marshland","Rocky uplands","Dry scrub","Flower meadow","Dark World · Skull Woods","Dark World · Death Mountain","Dark World · Misery Mire","Dark World · Crystal fen","Volcanic badlands");
        internal readonly ComboBox Species=Options("Birch","Cherry blossom","Ancient oak","Woodland tree","Bushes","Wildflowers","Ferns","Vines","Moss","Boulders","Lily pads","Cattails","Dirty grass","Dry dirt","Rocky ground","Gravel","Sand","Mud","Swamp water","Crystal growth","Magenta spring","Pink spectral flowers","Blue spectral flowers","Crystal seams","Giant mushrooms","Veined stones","Jewel bushes","Biome trees","Biome bushes","Biome stones","Cliff growth","Saplings","Lava pool");
        internal readonly CheckBox ReplaceCover=new(){Content="Replace grass and flowers",IsChecked=true};
        internal readonly CheckBox ClosePlanting=new(){Content="Allow closer planting"};
        private string _plantReason;
        internal readonly ComboBox GrovePicker=Options("Match terrain");
        internal readonly ComboBox Scope=Options("Trees, plants and ground","Plants only","Trees only","Ground only","Bushes, stones and cliffs");
        private readonly RadioButton _whole=new(){Content="Whole map",IsChecked=true,GroupName="WildernessArea"};
        internal readonly RadioButton _drawnArea=new(){Content="Drawn area",GroupName="WildernessArea"};
        internal readonly NumericUpDown WildSeed=new(){ Minimum=0,Maximum=9999999,Value=1842,Increment=1,FormatString="0",Width=126 };
        internal Button Improve,GenerateLand;
        private readonly Slider[] _levels=new Slider[7];
        internal Slider YoungTrees=>_levels[5];
        internal Slider TreeSpacing=>_levels[6];
        private readonly TextBlock[] _readings=new TextBlock[7];
        private readonly string[] _names=["Trees","Plants","Wetlands","Bare ground","Patch size","Saplings","Tree spacing"];
        private readonly int[][] _defaults=[
            [63,58,30,31,56],[73,63,18,21,64],[61,74,17,22,62],[90,64,25,34,75],
            [32,85,77,40,52],[25,36,14,79,67],[18,24,4,81,62],[17,93,22,12,55],
            [78,47,14,28,64],[48,31,6,63,48],[29,73,62,46,61],[49,82,58,49,62],[13,15,54,39,53]];
        private bool _updating,_refineMode;
        private int _scopeLabels;
        private void EnterBiome()
        {
            if(Style=="Biome brush" && (Species.SelectedIndex<4 || Species.SelectedIndex is 19 or 24 or 27) && _size.Value<9)_size.Value=9;
            if(!Generating)return;
            _updating=true;
            CreateHills.IsChecked=OverwriteHeight.IsChecked=OverwriteTerrain.IsChecked=false;
            AutoLinks.IsChecked=AutoFalls.IsChecked=SpanSaved.IsChecked=false;
            _updating=false;
            _previewWater=null;
            // Copied areas and hand-painted fields often have no editor marks.
            // Never treat their existing terrain as an unsaved generator preview.
            _refineMode=_w.Painted.Cast<int>().Any(id=>id!=52) ||
                _w._decor.Depth.TryGetValue(_w.DepthKey,out var marks) && marks.Values.Any(m=>m.Terrain!=null);
            _plantPass=_treePass=_soilPass=_seamPass=0;
        }
        private int _treePass,_plantPass,_soilPass,_seamPass;
        private readonly TextBlock _mode=Muted("");
        private HashSet<PixelPoint> _previewWater;
        private int Level(int i)=>(int)_levels[i].Value;
        private StackPanel BiomeTools()
        {
            GenerateLand=ActionButton("Generate",()=>{_refineMode=false;_treePass=_plantPass=_soilPass=_seamPass=0;Settings();Refresh();});
            Improve=ActionButton("Refine",()=>{
                _updating=true;
                CreateHills.IsChecked=OverwriteHeight.IsChecked=OverwriteTerrain.IsChecked=false;
                AutoLinks.IsChecked=AutoFalls.IsChecked=SpanSaved.IsChecked=false;
                _updating=false;
                _refineMode=true;
                if(Scope.SelectedIndex is 0 or 1)_plantPass++;
                if(Scope.SelectedIndex is 0 or 2)_treePass++;
                if(Scope.SelectedIndex is 0 or 3)_soilPass++;
                if(Scope.SelectedIndex is 0 or 4)_seamPass++;
                Settings();Refresh();
            });
            var shuffle=ActionButton("New seed",()=>WildSeed.Value=Random.Shared.Next(10000000));
            WildSeed.ShowButtonSpinner=false;
            _genPanel=new StackPanel {Spacing=3,Children={Head("Biome"),Climate,
                Row(new TextBlock {Text="Seed",VerticalAlignment=VerticalAlignment.Center},WildSeed,shuffle),Row(_whole,_drawnArea)}};
            foreach(int i in new[]{0,5,6,1,2,3,4})
            {
                var s=_levels[i]=new Slider{Minimum=0,Maximum=100,Value=i==5?(ClassicDark && Climate.SelectedIndex>=8?0:YoungDefault(Climate.SelectedIndex)):i==6?GapDefault(Climate.SelectedIndex):_defaults[Climate.SelectedIndex][i],TickFrequency=1,IsSnapToTickEnabled=true,Height=36,MinHeight=0};
                if(i==5)ToolTip.SetTip(s,"Chance to plant a young tree or a small fen cap.");
                if(i==6)ToolTip.SetTip(s,"Move left to let nearby crowns overlap. The gap between the trunks stays walkable.");
                var label=_readings[i]=Muted("");label.Width=126;label.VerticalAlignment=VerticalAlignment.Center;
                _genPanel.Children.Add(new DockPanel{Children={Docked(label,Dock.Left),s}});
                s.ValueChanged+=(_,_)=>{if(!_updating){Settings();Refresh();}};
            }
            _genPanel.Children.Add(LayerOptions());
            _genPanel.Children.Add(Row(GenerateLand,Improve));
            _genPanel.Children.Add(Head("Refine selection"));
            _genPanel.Children.Add(Scope);
            _genPanel.Children.Add(_mode);
            GrovePicker.ItemsSource=Climate.Items.Cast<string>().Prepend("Match terrain").ToArray();
            GrovePicker.SelectedIndex=0;
            ReplaceCover.IsCheckedChanged+=(_,_)=>Refresh();
            ClosePlanting.IsCheckedChanged+=(_,_)=>Refresh();
            ToolTip.SetTip(ReplaceCover,"Replace only generated, walkable ground cover under a new plant. Tiles drawn by hand, roads and buildings stay.");
            ToolTip.SetTip(ClosePlanting,"Allow planting beside rocks and banks. Keep paths, events and narrow crossings clear.");
            GrovePicker.SelectionChanged+=(_,_)=>{if(GrovePicker.SelectedIndex>=0){Settings();Refresh();}};
            _biomePanel=new StackPanel{Spacing=3,Children={Species,GrovePicker,ReplaceCover,ClosePlanting,_genPanel}};
            Climate.SelectionChanged+=(_,_)=>{
                if(Climate.SelectedIndex<0)return;
                _updating=true;
                int labels=Climate.SelectedIndex switch {11=>2,>=9=>1,_=>0};
                if(_scopeLabels!=labels)
                {
                    _scopeLabels=labels;
                    int prev=Scope.SelectedIndex;
                    Scope.ItemsSource=labels switch {
                        2=>new[]{"All fen features","Blooms only","Boulders and mushrooms","Ground only","Shards, stones and bushes"},
                        1=>new[]{"All biome features","Blooms only","Trees and crystals","Ground only","Bushes, stones and cliffs"},
                        _=>new[]{"Trees, plants and ground","Plants only","Trees only","Ground only","Bushes, stones and cliffs"}};
                    Scope.SelectedIndex=prev;
                }
                _levels[5].Value=ClassicDark && Climate.SelectedIndex>=8?0:YoungDefault(Climate.SelectedIndex);
                _levels[6].Value=GapDefault(Climate.SelectedIndex);
                for(int i=0;i<5;i++)_levels[i].Value=_defaults[Climate.SelectedIndex][i];
                _updating=false;Settings();Refresh();
            };
            WildSeed.ValueChanged+=(_,_)=>{if(!_updating){_treePass=_plantPass=_soilPass=_seamPass=0;Settings();Refresh();}};
            _whole.IsCheckedChanged+=(_,_)=>{Settings();if(!_dragging)Refresh();};
            Scope.SelectionChanged+=(_,_)=>{if(_updating)return;Settings();if(_refineMode)Refresh();};
            Species.SelectionChanged+=(_,_)=>{if(Species.SelectedIndex==31)_size.Value=3;else if((Species.SelectedIndex<4 || Species.SelectedIndex is 19 or 24 or 27) && _size.Value<9)_size.Value=9;Settings();Refresh();};
            return _biomePanel;
        }
        private void BiomeSettings()
        {
            _shuffle.IsVisible=!Generating;
            _biomePanel.IsVisible=UsingBiome;
            _genPanel.IsVisible=Generating;
            Species.IsVisible=!Generating;
            GrovePicker.IsVisible=!Generating && Species.SelectedIndex is >=27 and <=31;
            ReplaceCover.IsVisible=ClosePlanting.IsVisible=UsingBiome && !Generating && Species.SelectedIndex is >=19 and <=29 or 31;
            if(UsingBiome)_protect.IsVisible=false;
            bool whole=Generating && _whole.IsChecked==true;
            _sketchRow.IsVisible=_drawTitle.IsVisible=Shape.IsVisible=!whole && !Polishing;
            _note.IsVisible=!Generating;
            _help.IsVisible=!whole;
            if(!UsingBiome)return;
            if(!Generating)
            {
                if(Species.SelectedIndex is >=12 and <=17 or 20 or 32)_density.IsVisible=_amount.IsVisible=_shuffle.IsVisible=false;
                _note.Text=Species.SelectedIndex switch{
                    10 or 11=>"Draw over water. Cattails grow at the bank.",
                    7=>"Draw over a hill to hang vines down its face, or over flat ground for trailing plants.",
                    <4=>"Draw an area large enough for the whole tree. Try a width of 9.",
                    >=12 and <=17=>"Draw it under plants and along banks. Paths keep their shape.",
                    19=>ClassicDark?"A whole Skull Woods tree. Its two roots stop Link; he walks behind its top.":"Grow solid crystal boulders with small shards on ground and cliff faces.",
                    23=>ClassicDark?"Big dark boulders.":"Grow clusters directly from soil and cliff faces. Small shards leave the ground walkable.",
                    24=>ClassicDark?"Scatter sprouts.":"Draw a patch for giant mushrooms. Only the stems block movement.",
                    25=>ClassicDark?"Place an authentic liftable skull.":"Place small, liftable rocks. The usual glove rules apply.",
                    26=>"Place jewel bushes to cut or throw.",
                    27=>"Choose a biome or follow the ground. A tree needs a patch of at least 4 × 5 tiles.",
                    28=>"Cut or lift a local shrub. Click once for one, or brush an area.",
                    29=>"Place a throwable stone. The usual glove rules apply.",
                    31=>"Click to plant a 3 x 3 sapling or drag to scatter. Only the trunk blocks movement.",
                    30=>"Draw over the face of a cliff or hill. Ramps and crossings stay clear.",
                    20=>ClassicDark?"Draw Dark World water. Link swims in it.":"Sticky poison drains magic first, then hearts. Heal to cure it or leave the pool for four seconds.",
                    32=>ClassicDark?"Draw Dark World water. For lava set Dark World to Extended.":"Molten lava burns on contact. Dry banks and bridges are safe.",
                    21 or 22=>"Draw swaying flowers on dry ground. A single cell plants one flower.",
                    18=>"Draw a shallow marsh with irregular banks and water plants.",
                    _=>"Draw open ground. Existing objects, events and paths stay in place."};
                return;
            }
            LayerHelp();
            UpdateSky();
            if(whole)_dimensions.IsVisible=_size.IsVisible=false;
            _amount.IsVisible=_density.IsVisible=false;
            _shuffle.IsVisible=false;
            for(int i=0;i<_levels.Length;i++)
            {
                string label=i==5 && Climate.SelectedIndex==11?"Small caps":Climate.SelectedIndex<8 || i>=5?_names[i]:i switch {
                    0 when Climate.SelectedIndex==8=>"Trees",0 when Climate.SelectedIndex==11=>"Growth",0=>"Trees + rock",1=>"Blooms",2 when Climate.SelectedIndex==12=>"Lava",2=>"Springs",3=>"Veins",_=>_names[i]};
                _readings[i].Text=label+"  "+Level(i)+"%";
                _levels[i].IsEnabled=!_refineMode || i switch {0=>Scope.SelectedIndex is 0 or 2 || Climate.SelectedIndex==11 && Scope.SelectedIndex==4,
                    1=>Scope.SelectedIndex is 0 or 1 || Climate.SelectedIndex!=11 && Scope.SelectedIndex==4,
                    2=>false,3=>Scope.SelectedIndex is 0 or 3,5 or 6=>Scope.SelectedIndex is 0 or 2,_=>true};
            }
            _mode.Text=_refineMode?"Refine keeps water and paths. Choose Generate to unlock water, or change the selection to unlock other sliders.":
                "Generate previews a new landscape. Refine keeps the water and paths in place.";
        }
        private double Region(double x,double y,int salt)
        {
            int ax=(int)Math.Floor(x),ay=(int)Math.Floor(y);
            double u=x-ax,v=y-ay;
            u*=u*(3-2*u);v*=v*(3-2*v);
            return ((Noise(ax,ay,salt)*(1-u)+Noise(ax+1,ay,salt)*u)*(1-v)
                +(Noise(ax,ay+1,salt)*(1-u)+Noise(ax+1,ay+1,salt)*u)*v)/10000;
        }
        private void PlanBiome()
        {
            _plantReason=null;
            bool all=Generating && _whole.IsChecked==true;
            if(!all && _mask.Count==0)return;
            if(_propsOnMap==null)FindProps();
            var oldSeed=_seed;
            try
            {
                if(Generating)_seed=(int)(WildSeed.Value??0);
                if(!Generating && Species.SelectedIndex is >=27 and <=31)LocalBrush();
                else if(DarkMode)MakeDarkLand(all);
                else if(!Generating && Species.SelectedIndex is >=12 and <=17)
                    PaintRegions(_mask.ToDictionary(p=>p,p=>20+Species.SelectedIndex));
                else MakeWilderness(all);
                if(Generating && _refineMode && _previewWater==null && Scope.SelectedIndex is 0 or 3)
                    RefineGround(all);
            }
            finally{_seed=oldSeed;}
        }
    }
}
