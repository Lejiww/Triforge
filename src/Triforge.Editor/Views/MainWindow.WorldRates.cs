using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed record WorldRequest(int Biome,int Seed,bool Village,bool Cave,bool Dungeon,int Enemies,bool Residents,int BandSize=3)
    {
        internal bool Any=>Village || Cave || Dungeon || Enemies>0;
        internal bool Interiors=>Village || Cave || Dungeon;
        internal bool Flag(int i)=>i switch {0=>Village,1=>Cave,2=>Dungeon,3=>Enemies>0,_=>false};
    }

    internal sealed partial class ContinentWindow
    {
        internal readonly CheckBox Populate=new(){Content="Populate world"};
        internal readonly CheckBox Residents=new(){Content="Villagers and shops",IsChecked=false};
        internal static readonly int[] Kinds=[9,8,2,3,4,5,6,7,10,11,12,13,14,15];
        private int _offset;
        private int Slot=>_offset+Math.Max(0,Biomes.SelectedIndex);
        private readonly int[] _lastChoice=[0,0];
        private Action _loadBiome;
        internal readonly ComboBox Biomes=new(){ItemsSource=Kinds.Take(8).Select(Continent.Biome).ToArray(),
            SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch};
        internal readonly Slider[] Rates=new Slider[4];
        internal WorldRequest[] Requests;
        internal readonly Slider WorldBandSize=new(){Minimum=1,Maximum=5,Value=3,TickFrequency=1,IsSnapToTickEnabled=true,Height=25};
        private readonly TextBlock _selection=new(){FontSize=12,TextWrapping=TextWrapping.Wrap};
        private bool _loadingRates;
        // Columns are village, cave, dungeon, outdoor enemies.
        private static int[][] Defaults()=>Kinds.Select(_=>new int[4]).ToArray();
        private int[][] _chances=Defaults();

        private Control PopulationOptions(Action update,Action replan)
        {
            var stack=new StackPanel{Spacing=7,Margin=new Thickness(0,0,9,0)};
            TextBlock Note(string s)=>new(){Text=s,FontSize=12,TextWrapping=TextWrapping.Wrap};
            var edit=new StackPanel{Spacing=5};
            stack.Children.Add(new TextBlock{Text="Population",Classes={"title"},FontSize=16});
            stack.Children.Add(Populate);
            var help=Note("Optional. Each map uses its main land biome. Switch previews to edit the other world.");
            stack.Children.Add(help);
            stack.Children.Add(edit);
            edit.Children.Add(Biomes);edit.Children.Add(_selection);
            string[] labels=["Villages","Caves","Dungeons","Enemy density"];
            for(int j=0;j<4;j++)
            {
                int index=j;
                var label=Note("");
                var s=Rates[index]=new Slider{Minimum=0,Maximum=100,TickFrequency=index==3?10:1,
                    IsSnapToTickEnabled=true,Height=25,Name="WorldRate"+index};
                void Caption()=>label.Text=labels[index]+"  ·  "+(index==3?$"{(int)s.Value/10} per map":$"{(int)s.Value}%");
                s.ValueChanged+=(_,_)=>
                {
                    Caption();
                    if(_loadingRates || Biomes.SelectedIndex<0)return;
                    _chances[Slot][index]=(int)Math.Round(s.Value);
                    update();
                };
                Caption();edit.Children.Add(label);edit.Children.Add(s);
            }
            var bandLabel=Note("Enemies per roaming band · 3");
            edit.Children.Add(bandLabel);edit.Children.Add(WorldBandSize);
            edit.Children.Add(Note("The game's own enemies, as they fit the land. They stand on free ground, away from the ways in and out."));
            WorldBandSize.ValueChanged+=(_,_)=>{bandLabel.Text=$"Enemies per roaming band · {(int)WorldBandSize.Value}";update();};
            edit.Children.Add(Residents);
            var all=new Button{Content="Copy to all",Name="AllWorldRates"};
            var reset=new Button{Content="Defaults",Name="DefaultWorldRates"};
            edit.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,Spacing=7,Children={all,reset}});
            edit.Children.Add(Note("Chances apply per map. Enemy density counts regular outdoor sites. Copy to all sets every biome in both worlds. Only accessible sites are used."));
            void Load(bool redraw=true)
            {
                if(Biomes.SelectedIndex<0)return;
                _loadingRates=true;
                for(int i=0;i<4;i++)Rates[i].Value=_chances[Slot][i];
                _loadingRates=false;
                edit.IsVisible=Populate.IsChecked==true;
                help.IsVisible=!edit.IsVisible;
                if(redraw)update();
            }
            _loadBiome=()=>Load(false);
            all.Click+=(_,_)=>{for(int k=0;k<Kinds.Length;k++)_chances[k]=(int[])_chances[Slot].Clone();update();};
            reset.Click+=(_,_)=>{_chances=Defaults();Load();};
            Populate.IsCheckedChanged+=(_,_)=>Load();
            Residents.IsCheckedChanged+=(_,_)=>update();
            Biomes.SelectionChanged+=(_,_)=>{if(!_loadingRates)Load();};
            Load();
            return stack;
        }

        private static int RegionAt(Image map,Point point,Continent land)
        {
            double s=Math.Min(map.Bounds.Width/land.Width,map.Bounds.Height/land.Height);
            if(s<=0)return -1;
            int x=(int)Math.Floor((point.X-map.Bounds.Width/2)/s+land.Width*.5);
            int y=(int)Math.Floor((point.Y-map.Bounds.Height/2)/s+land.Height*.5);
            return land.At(x,y);
        }

        private void SelectBiome(Image map,Point point)
        {
            if(Busy || Shown==null)return;
            int n=RegionAt(map,point,Shown);
            if(Requests==null)return;
            if(n>=0)
            {
                _showPopulation();
                Biomes.SelectedIndex=Array.IndexOf(Kinds,Requests[n].Biome)-_offset;
            }
        }

        private WorldRequest[] _displayed;
        private string PlannedSummary()=>
            $"{(Shown.Dark?"Dark":"Light")} plan   ·   {WorldCount(_displayed.Count(r=>r.Village),"village")}   ·   "+
            $"{WorldCount(_displayed.Count(r=>r.Cave),"cave")}   ·   {WorldCount(_displayed.Count(r=>r.Dungeon),"dungeon")}   ·   "+
            $"{WorldCount(Requests.Sum(r=>r.Enemies),"enemy")}";

        private void PreviewPopulation(Picture pic)
        {
            var land=Shown;
            if(land.Dark!=(_offset==8))
            {
                _loadingRates=true;
                _lastChoice[_offset/8]=Math.Max(0,Biomes.SelectedIndex);
                _offset=land.Dark?8:0;
                Biomes.ItemsSource=Kinds.Skip(_offset).Take(land.Dark?Kinds.Length-_offset:8).Select(Continent.Biome).ToArray();
                Biomes.SelectedIndex=_lastChoice[_offset/8];
                _loadingRates=false;
                _loadBiome();
            }
            Requests=RequestsFor(land);
            _displayed=Requests;
            int selected=Kinds[Slot];
            int[] climates=Enumerable.Range(0,land.Hubs.Length).Select(land.ClimateOf).ToArray();
            int count=climates.Count(k=>k==selected);
            _selection.Text=count==0?"Absent from this layout":$"{count} of {climates.Length} maps  ·  outlined in gold";
            if(Requests!=null)
                for(int n=0;n<Requests.Length;n++)Badge(pic,land.Origin(n),land.Wide(n)*5,land.Tall(n)*5,_displayed[n],climates[n]==selected);
        }
        internal WorldRequest[] RequestsFor(Continent land)
        {
            if(Populate.IsChecked!=true || land==null)return null;
            var jobs=new WorldRequest[land.Hubs.Length];
            for(int n=0;n<jobs.Length;n++)
            {
                int kind=land.ClimateOf(n);
                var rates=_chances[Math.Max(0,Array.IndexOf(Kinds,kind))];
                int seed=new Random(unchecked(land.Seed*1009+n*7919+kind*313)).Next(1,999999);
                var roll=new Random(seed);
                // Independent rolls keep previously chosen sites stable as another slider moves.
                bool Pick(int column)=>roll.Next(100)<rates[column];
                jobs[n]=new(kind,seed,Pick(0),Pick(1),Pick(2),(int)Math.Round(rates[3]/10d),Residents.IsChecked==true,(int)WorldBandSize.Value);
            }
            return jobs;
        }

        private static readonly int[][] Letters=[
            [17,17,17,17,17,10,4],[14,17,16,16,16,17,14],[30,17,17,17,17,17,30],
            [31,16,16,30,16,16,31],[17,27,21,21,17,17,17]];
        private static readonly uint[] Inks=[0xffd68a,0xa0e9ff,0xe8b3ff,0xff8b79,0xffc34b];
        private static void Badge(Picture pic,PixelPoint origin,int width,int height,WorldRequest request,bool selected)
        {
            void Dot(int x,int y,uint c)
            {
                int i=((origin.Y*5+y)*pic.Width+origin.X*5+x)*4;
                pic.Bgra[i]=(byte)c;pic.Bgra[i+1]=(byte)(c>>8);pic.Bgra[i+2]=(byte)(c>>16);
            }
            if(selected)for(int j=1;j<=2;j++)
            {
                for(int i=1;i<width-1;i++){Dot(i,j,0xffd38b);Dot(i,height-1-j,0xffd38b);}
                for(int i=1;i<height-1;i++){Dot(j,i,0xffd38b);Dot(width-1-j,i,0xffd38b);}
            }
            int x=6;
            for(int k=0;k<4;k++)if(request.Flag(k))
            {
                for(int i=0;i<18;i++)for(int j=0;j<20;j++)
                {
                    if((i is 0 or 17) && (j is 0 or 19))continue;
                    bool lit=i>=4 && i<14 && j>=3 && j<17 && (Letters[k][(j-3)/2]&(16>>((i-4)/2)))!=0;
                    Dot(x+i,6+j,lit?Inks[k]:0x231826u);
                }
                x+=19;
            }
        }
    }
}
