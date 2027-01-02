using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Triforge.Modding;
using Triforge.Editor.Engine;
using A=Triforge.Modding.AtmosphereKind;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Terrain presets and regional ground IDs have different numbering.
    // A private mix of the saved seed and field index leaves placement, rewards
    // and the gameplay random stream untouched.
    internal static class BiomeSkies
    {
        private readonly record struct Sky(A Kind,int Amount,int Wind,int Speed,A Companion);
        private static readonly Sky[] Climates=[
            new(A.Leaves,42,30,85,A.Fog),       // mixed woodland
            new(A.Leaves,58,45,95,A.Stardust),  // birch
            new(A.Blossoms,66,28,80,A.Magic),
            new(A.Spores,53,10,70,A.Leaves),    // ancient forest
            new(A.Fog,42,12,70,A.Spores),
            new(A.Dust,43,60,116,A.Fog),
            new(A.Dust,64,48,98,A.Embers),
            new(A.Blossoms,32,17,77,A.Stardust),
            new(A.Spores,58,10,78,A.Fog),       // Skull Woods
            new(A.Embers,65,34,115,A.Dust),
            new(A.Fog,54,17,69,A.Spores),
            new(A.Magic,52,12,86,A.Stardust),
            new(A.Embers,78,27,113,A.Fog),      // volcanic badlands
        ];

        internal static FieldOverlay Climate(int climate,int seed,bool dark=false,bool classic=false)
        {
            if((uint)climate>=Climates.Length)return null;
            if(classic && climate>=8)return new(A.None,0,0,0){FromBiome=true};
            return Roll(Climates[climate],seed,climate,0,dark || climate is >=8 and <=11);
        }

        internal static FieldOverlay Region(int ground,int seed,int index,bool dark,bool classic=false)
        {
            if(dark && classic)return new(A.None,0,0,0){FromBiome=true};
            Sky sky=ground switch {
                2=>Climates[5],3=>new(A.Leaves,27,62,115,A.Fog),4=>Climates[4],
                5=>new(A.Spores,46,22,87,A.Fog),6=>Climates[6],
                7=>new(A.Fog,25,48,84,A.Dust),8=>Climates[0],9=>Climates[7],
                10=>Climates[8],11=>Climates[9],12=>Climates[10],
                13=>new(A.Stardust,55,22,76,A.Magic),14=>Climates[11],15=>Climates[12],
                _=>dark?Climates[8]:Climates[0]};
            return Roll(sky,seed,ground,index,dark);
        }

        private static FieldOverlay Roll(Sky s,int seed,int id,int index,bool dark)
        {
            uint key=unchecked((uint)seed*0x9e3779b9u ^ (uint)(index+1)*0x7feb352du ^
                (uint)(id+1)*0x846ca68bu ^ (dark?0x36a9e51bu:0x72b513edu));
            int Pick(uint salt,int n)
            {
                uint x=unchecked(key+salt*0x9e3779b9u);
                x=unchecked((x^(x>>16))*0x7feb352du);
                x=unchecked((x^(x>>15))*0x846ca68bu);
                return (int)((x^(x>>16))%(uint)n);
            }
            var odd=Pick(1,2)==0?A.Wisps:A.UpwardRain;
            bool pair=dark && Pick(2,2)==0;
            bool strange=Pick(3,10)<(dark?2:1);
            // A lone anomaly replaces the usual sky. In a double sky the local
            // effect remains recognizable, with a quieter second layer behind it.
            var primary=!pair && strange?odd:s.Kind;
            int amount=primary==A.Wisps?54:primary==A.UpwardRain?49:s.Amount;
            int wind=(Pick(4,2)==0?-1:1)*(s.Wind+Pick(5,11)-5);
            return new(primary,amount,wind,s.Speed+Pick(6,11)-5){
                FromBiome=true,Second=pair?(strange?odd:s.Companion):A.None,
                SecondAmount=pair?28+Pick(7,10):0};
        }
    }

    internal sealed partial class ContinentWindow
    {
        private (Continent,int) _skyTip;
        private void SkyTip(Image map,Point mouse)
        {
            var land=Shown;
            if(land==null || Busy)return;
            int n=RegionAt(map,mouse,land);
            if(_skyTip==(land,n))return;
            _skyTip=(land,n);
            ToolTip.SetTip(map,n<0?null:land.Name(n)+$"   ·   {land.Wide(n)} × {land.Tall(n)}\n"+OverlayEditor.Label(
                BiomeSkies.Region(land.ClimateOf(n),land.Seed,n,land.Dark,land.Geography.ClassicDark)));
        }
    }

    internal sealed partial class ShapeWindow
    {
        internal readonly CheckBox MatchSky=new(){Content="Biome effects",FontSize=13};
        private readonly TextBlock _skyText=Muted("");
        private bool WholeSky=>Studio?(!Sliders.TryGetValue("Coverage",out var coverage) || coverage.Value>=100):
            Generating && !_refineMode && _whole.IsChecked==true;
        private FieldOverlay SkyForSeed()=>BiomeSkies.Climate(Climate.SelectedIndex,(int)(WildSeed.Value??0),
            _w._decor.WorldPairs?.Any(p=>p.Dark==_w._open.Id)==true,ClassicDark);
        internal FieldOverlay PlannedSky=>_w._open.Kind==MapKind.Field && WholeSky && MatchSky.IsChecked==true &&
            Output.Count>0?SkyForSeed():null;
        private Control SkyOptions()
        {
            var chosen=_w._open?.Kind==MapKind.Field?_w._project.Map(_w._open.Id)?.Overlay:null;
            MatchSky.IsChecked=false;
            ToolTip.SetTip(MatchSky,"Light and air of the whole map as this biome has them. Off: they stay as they are. Rain and snow are independent.");
            _skyText.TextWrapping=TextWrapping.Wrap;
            MatchSky.IsCheckedChanged+=(_,_)=>UpdateSky();
            Climate.SelectionChanged+=(_,_)=>UpdateSky();
            WildSeed.ValueChanged+=(_,_)=>UpdateSky();
            UpdateSky();
            return new StackPanel{Spacing=0,Children={MatchSky,_skyText}};
        }
        private void UpdateSky()
        {
            if(!Studio && !Generating)return;
            MatchSky.IsEnabled=WholeSky;
            _skyText.Text=!WholeSky?"Partial generation and Refine keep the current sky.":
                MatchSky.IsChecked==true?OverlayEditor.Label(SkyForSeed()):"Keep current screen effects";
        }

        // Only use a flat pocket with an open bypass on every side. Existing
        // seas and rivers keep their native behavior, as do roads and portals.
        private readonly HashSet<PixelPoint> _poolMargin=new();
        private void BiomePools(Continent plan)
        {
            _poolMargin.Clear();
            if(ClassicDark)return; // Use only planned waterways in Classic.
            var cells=new HashSet<PixelPoint>();
            for(int n=0;n<plan.Hubs.Length;n++)
            {
                var origin=plan.Origin(n);
                int left=Math.Clamp(plan.Wide(n)*plan.Tall(n)/470,1,3);
                foreach(var p in plan.Cells(n).Where(q=>plan.Soil[q.Y,q.X] is 14 or 15)
                    .OrderBy(q=>Noise(q.X,q.Y,1877)))
                {
                    int kind=plan.Soil[p.Y,p.X];
                    int w=2+Noise(p.X,p.Y,1879)%3,h=2+Noise(p.X,p.Y,1881)%2;
                    if(p.X<=origin.X || p.Y<=origin.Y || p.X+w>=origin.X+plan.Wide(n) ||
                        p.Y+h>=origin.Y+plan.Tall(n))continue;
                    bool free=true;
                    for(int y=-1;y<=h && free;y++)for(int x=-1;x<=w;x++)
                    {
                        var q=new PixelPoint(p.X+x,p.Y+y);
                        if(_poolMargin.Contains(q) || plan.Reserve.Contains(q) || plan.Road.Contains(q) ||
                            Output[q] is not {Terrain:"wild:soil",Rise:0,Detail:<0} ||
                            (uint)x<w && (uint)y<h && plan.Soil[q.Y,q.X]!=kind)
                        {free=false;break;}
                    }
                    if(!free)continue;
                    for(int y=-1;y<=h;y++)for(int x=-1;x<=w;x++)
                    {
                        var q=new PixelPoint(p.X+x,p.Y+y);
                        _poolMargin.Add(q);
                        if((uint)x<w && (uint)y<h && !(w>2 && x==w-1 && y==0))cells.Add(q);
                    }
                    if(--left==0)break;
                }
            }
            if(cells.Count==0)return;
            var shape=new Contour((x,y)=>cells.Contains(new(x,y)),true);
            foreach(var p in cells)
            {
                var m=Output[p];
                bool lava=m.Biome==15;
                int id=Variant(SpringTile(p,shape,GroundPixels(m.Tile),out int surface,lava));
                Output[p]=m with{Terrain="dark:pool",Under=m.Tile,Detail=id,Surface=surface,Plant=PoolKind(lava),WaterArt=true};
            }
        }
    }
}
